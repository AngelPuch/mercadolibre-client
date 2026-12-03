using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using frontendnet;
using frontendnet.Middlewares;
using frontendnet.Models;
using frontendnet.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace mercadolibre_client.Tests;

public class FlujosMvcTests
{
    private static readonly Uri BaseApiUri = new("http://localhost:3000/");

    [Fact]
    public async Task FlujoCompleto_ClienteSeRegistraIniciaSesionCompra_Y_AdminVePedido()
    {
        // API simulada en memoria con estado compartido entre el flujo del cliente y el del administrador
        var fakeApi = new FakeStoreApiHandler();
        var authSpy = new RecordingAuthenticationService();
        var httpContext = CreateHttpContext(authSpy);
        var contextAccessor = new HttpContextAccessor { HttpContext = httpContext };
        var config = CreateConfiguration();

        var authService = new AuthClientService(CreateClient(fakeApi), contextAccessor);
        var carritoService = new CarritoClientService(CreateClient(fakeApi));
        var productosService = new ProductosClientService(CreateClient(fakeApi));
        var pedidosService = new PedidosClientService(CreateClient(fakeApi));

        // 1. Cliente nuevo se registra (F4 -> POST /api/registro)
        var authController = AttachControllerContext(new AuthController(authService), httpContext);
        var registroResult = await authController.RegistroAsync(new Registro
        {
            Nombre = "Cliente Prueba",
            Email = "cliente@uv.mx",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        });

        var registroRedirect = Assert.IsType<RedirectToActionResult>(registroResult);
        Assert.Equal("Index", registroRedirect.ActionName);
        Assert.NotNull(authController.TempData["MensajeExito"]);
        // Verifica lista blanca: solo nombre, email y password (sin ConfirmPassword ni rol)
        Assert.Equal(["email", "nombre", "password"], fakeApi.UltimoRegistroCampos.OrderBy(k => k).ToArray());

        // 2. Cliente inicia sesión (F2 -> POST /api/auth)
        var loginResult = await authController.IndexAsync(new Login
        {
            Email = "cliente@uv.mx",
            Password = "Password123!"
        });

        var loginRedirect = Assert.IsType<RedirectToActionResult>(loginResult);
        Assert.Equal("Index", loginRedirect.ActionName);
        Assert.Equal("Home", loginRedirect.ControllerName);
        Assert.Equal("Usuario", authSpy.LastSignedInPrincipal?.FindFirstValue(ClaimTypes.Role));

        // 3. Cliente agrega producto desde Comprar (F5 -> POST /api/carrito/items)
        var comprarController = AttachControllerContext(
            new ComprarController(productosService, carritoService, config),
            httpContext);

        var agregarResult = await comprarController.Agregar(
            new CarritoItemInput { ProductoId = 1, Cantidad = 2 },
            s: null);

        var agregarRedirect = Assert.IsType<RedirectToActionResult>(agregarResult);
        Assert.Equal("Index", agregarRedirect.ActionName);
        Assert.Equal("Producto agregado al carrito.", comprarController.TempData["MensajeExito"]);

        // 4. Cliente consulta su Carrito y confirma la compra (F5 + F6 -> POST /api/pedidos)
        var carritoController = AttachControllerContext(
            new CarritoController(carritoService, pedidosService, config),
            httpContext);

        var carritoViewAntes = Assert.IsType<ViewResult>(await carritoController.Index());
        var carritoAntes = Assert.IsType<Carrito>(carritoViewAntes.Model);
        Assert.Single(carritoAntes.Items);
        Assert.Equal(26160.00m, carritoAntes.Subtotal);

        var confirmarResult = await carritoController.Confirmar();
        var confirmarRedirect = Assert.IsType<RedirectToActionResult>(confirmarResult);
        Assert.Equal("Confirmacion", confirmarRedirect.ActionName);
        Assert.True(fakeApi.UltimoPedidoSinCuerpo);

        // Verifica resumen de confirmación y que el carrito quedó vacío
        var confirmacionView = Assert.IsType<ViewResult>(carritoController.Confirmacion());
        var pedidoConfirmado = Assert.IsType<Pedido>(confirmacionView.Model);
        Assert.Equal(1, pedidoConfirmado.PedidoId);
        Assert.Equal(26160.00m, pedidoConfirmado.Total);

        var carritoViewDespues = Assert.IsType<ViewResult>(await carritoController.Index());
        var carritoDespues = Assert.IsType<Carrito>(carritoViewDespues.Model);
        Assert.Empty(carritoDespues.Items);

        // 5. Administrador consulta Pedidos recibidos (F7 -> GET /api/pedidos)
        var adminContext = CreateHttpContext(authSpy, role: "Administrador", email: "admin@uv.mx", jwt: "jwt-admin");
        var pedidosController = AttachControllerContext(new PedidosController(pedidosService), adminContext);

        var pedidosView = Assert.IsType<ViewResult>(await pedidosController.Index());
        var listaPedidos = Assert.IsType<List<Pedido>>(pedidosView.Model);

        Assert.Single(listaPedidos);
        Assert.Equal(pedidoConfirmado.PedidoId, listaPedidos[0].PedidoId);
        Assert.Equal("cliente@uv.mx", listaPedidos[0].Usuario?.Email);
        Assert.Equal(26160.00m, listaPedidos[0].Total);
        Assert.Single(listaPedidos[0].Items);
        Assert.Equal(2, listaPedidos[0].Items[0].Cantidad);
    }

    [Fact]
    public void ControlDeAcceso_ControladoresProtegidosExigenRolCorrecto()
    {
        // Controladores exclusivos de Administrador
        Type[] adminControllers =
        [
            typeof(PedidosController),
            typeof(ProductosController),
            typeof(CategoriasController),
            typeof(UsuariosController),
            typeof(ArchivosController),
            typeof(BitacoraController)
        ];

        foreach (var controllerType in adminControllers)
        {
            var authorize = controllerType.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authorize);
            Assert.Equal("Administrador", authorize.Roles);
        }

        // Controladores exclusivos de Usuario (cliente)
        Type[] userControllers =
        [
            typeof(ComprarController),
            typeof(CarritoController)
        ];

        foreach (var controllerType in userControllers)
        {
            var authorize = controllerType.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authorize);
            Assert.Equal("Usuario", authorize.Roles);
        }

        // Perfil requiere sesión autenticada (cualquier rol)
        Assert.NotNull(typeof(PerfilController).GetCustomAttribute<AuthorizeAttribute>());

        // Login y Registro son públicos
        Assert.NotNull(typeof(AuthController).GetMethod(nameof(AuthController.Index))?.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.NotNull(typeof(AuthController).GetMethod(nameof(AuthController.Registro))?.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public async Task ControlDeAcceso_ApiResponde403_RedirigeAAccessDeniedSinCerrarSesion()
    {
        var forbiddenHandler = new StaticResponseHandler(HttpStatusCode.Forbidden, """{"mensaje":"Acceso denegado"}""");
        var httpContext = CreateHttpContext(new RecordingAuthenticationService(), role: "Usuario", email: "patito@uv.mx", jwt: "jwt-user");
        var config = CreateConfiguration();

        var pedidosController = AttachControllerContext(
            new PedidosController(new PedidosClientService(CreateClient(forbiddenHandler))),
            httpContext);
        var carritoController = AttachControllerContext(
            new CarritoController(
                new CarritoClientService(CreateClient(forbiddenHandler)),
                new PedidosClientService(CreateClient(forbiddenHandler)),
                config),
            httpContext);

        var pedidosRedirect = Assert.IsType<RedirectToActionResult>(await pedidosController.Index());
        Assert.Equal("AccessDenied", pedidosRedirect.ActionName);
        Assert.Equal("Home", pedidosRedirect.ControllerName);

        var carritoRedirect = Assert.IsType<RedirectToActionResult>(await carritoController.Index());
        Assert.Equal("AccessDenied", carritoRedirect.ActionName);
        Assert.Equal("Home", carritoRedirect.ControllerName);
    }

    [Fact]
    public async Task ExpiracionDeSesion_ApiResponde401_RedirigeASalir()
    {
        var unauthorizedHandler = new StaticResponseHandler(HttpStatusCode.Unauthorized, """{"mensaje":"jwt expired"}""");
        var httpContext = CreateHttpContext(new RecordingAuthenticationService(), role: "Administrador", email: "admin@uv.mx", jwt: "jwt-expirado");
        var config = CreateConfiguration();

        var pedidosController = AttachControllerContext(
            new PedidosController(new PedidosClientService(CreateClient(unauthorizedHandler))),
            httpContext);
        var carritoController = AttachControllerContext(
            new CarritoController(
                new CarritoClientService(CreateClient(unauthorizedHandler)),
                new PedidosClientService(CreateClient(unauthorizedHandler)),
                config),
            httpContext);
        var perfilController = AttachControllerContext(
            new PerfilController(new PerfilClientService(CreateClient(unauthorizedHandler))),
            httpContext);

        var pedidosRedirect = Assert.IsType<RedirectToActionResult>(await pedidosController.Index());
        Assert.Equal("Salir", pedidosRedirect.ActionName);
        Assert.Equal("Auth", pedidosRedirect.ControllerName);

        var confirmarRedirect = Assert.IsType<RedirectToActionResult>(await carritoController.Confirmar());
        Assert.Equal("Salir", confirmarRedirect.ActionName);
        Assert.Equal("Auth", confirmarRedirect.ControllerName);

        var perfilRedirect = Assert.IsType<RedirectToActionResult>(await perfilController.IndexAsync());
        Assert.Equal("Salir", perfilRedirect.ActionName);
        Assert.Equal("Auth", perfilRedirect.ControllerName);
    }

    [Fact]
    public async Task RenovacionDeSesion_SetAuthorization_ActualizaCookieYUsaNuevoJwtEnMismaPeticion()
    {
        var authSpy = new RecordingAuthenticationService();
        var httpContext = CreateHttpContext(authSpy, role: "Administrador", email: "admin@uv.mx", jwt: "jwt-viejo");
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        var sentAuthHeaders = new List<string?>();
        var callCount = 0;

        var terminalHandler = new DelegateHttpHandler((request, _) =>
        {
            callCount++;
            sentAuthHeaders.Add(request.Headers.Authorization?.ToString());

            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("[]", Encoding.UTF8, "application/json")
            };

            if (callCount == 1)
            {
                response.Headers.Add("Set-Authorization", "jwt-renovado");
            }

            return Task.FromResult(response);
        });

        var authService = new AuthClientService(CreateClient(terminalHandler), accessor);
        var refrescaHandler = new RefrescaTokenDelegatingHandler(authService, accessor)
        {
            InnerHandler = terminalHandler
        };
        var enviaBearerHandler = new EnviaBearerDelegatingHandler(accessor)
        {
            InnerHandler = refrescaHandler
        };

        using var client = new HttpClient(enviaBearerHandler) { BaseAddress = BaseApiUri };

        // Primera llamada: envía jwt-viejo y recibe Set-Authorization: jwt-renovado
        await client.GetAsync("api/pedidos");
        // Segunda llamada en el MISMO HttpContext: debe enviar automáticamente jwt-renovado
        await client.GetAsync("api/pedidos");

        Assert.Equal(1, authSpy.SignInCount);
        Assert.Equal("jwt-renovado", httpContext.Items["jwt"]);
        Assert.Equal("jwt-renovado", httpContext.User.FindFirstValue("jwt"));
        Assert.Equal(["Bearer jwt-viejo", "Bearer jwt-renovado"], sentAuthHeaders);
    }

    [Fact]
    public async Task ErroresDeApi_EnsureApiSuccessAsync_Y_AddApiErrors_MapeaErroresPorCampo()
    {
        // Caso 1: 400 con lista de errores por campo (formato express-validator)
        var badRequest = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent(
                """{"message":"Validation failed","errores":[{"path":"password","msg":"La contraseña es muy débil."}]}""",
                Encoding.UTF8,
                "application/json")
        };

        var ex400 = await Assert.ThrowsAsync<ApiException>(() => badRequest.EnsureApiSuccessAsync());
        var modelState400 = new ModelStateDictionary();
        modelState400.AddApiErrors(ex400);

        Assert.True(modelState400.ContainsKey("Password"));
        Assert.Equal("La contraseña es muy débil.", modelState400["Password"]!.Errors[0].ErrorMessage);

        // Caso 2: 409 correo duplicado con mensaje plano en español
        var conflict = new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = new StringContent(
                """{"mensaje":"El correo electrónico ya está registrado."}""",
                Encoding.UTF8,
                "application/json")
        };

        var ex409 = await Assert.ThrowsAsync<ApiException>(() => conflict.EnsureApiSuccessAsync());
        var modelState409 = new ModelStateDictionary();
        modelState409.AddApiErrors(ex409, "Email");

        Assert.True(modelState409.ContainsKey("Email"));
        Assert.Equal("El correo electrónico ya está registrado.", modelState409["Email"]!.Errors[0].ErrorMessage);
    }

    // --- Helpers de soporte para pruebas ---

    private static HttpClient CreateClient(HttpMessageHandler handler) =>
        new(handler) { BaseAddress = BaseApiUri };

    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["UrlWebAPI"] = "http://localhost:3000" })
            .Build();

    private static DefaultHttpContext CreateHttpContext(
        IAuthenticationService authService,
        string? role = null,
        string? email = null,
        string? jwt = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(authService);
        services.AddSingleton<ITempDataProvider, InMemoryTempDataProvider>();
        services.AddSingleton<IUrlHelperFactory, UrlHelperFactory>();

        var context = new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider()
        };

        if (!string.IsNullOrEmpty(role) && !string.IsNullOrEmpty(email))
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, email),
                new(ClaimTypes.GivenName, "Usuario Test"),
                new(ClaimTypes.Role, role),
                new("jwt", jwt ?? "jwt-test")
            };
            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Cookies"));
        }

        return context;
    }

    private static TController AttachControllerContext<TController>(TController controller, HttpContext httpContext)
        where TController : Controller
    {
        controller.ControllerContext = new ControllerContext(
            new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor()));
        controller.TempData = new TempDataDictionary(
            httpContext,
            httpContext.RequestServices.GetRequiredService<ITempDataProvider>());
        return controller;
    }

    private sealed class RecordingAuthenticationService : IAuthenticationService
    {
        public int SignInCount { get; private set; }
        public ClaimsPrincipal? LastSignedInPrincipal { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignInCount++;
            LastSignedInPrincipal = principal;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;
    }

    private sealed class InMemoryTempDataProvider : ITempDataProvider
    {
        private Dictionary<string, object?> _store = [];

        public IDictionary<string, object?> LoadTempData(HttpContext context) =>
            new Dictionary<string, object?>(_store);

        public void SaveTempData(HttpContext context, IDictionary<string, object?> values) =>
            _store = new Dictionary<string, object?>(values);
    }

    private sealed class DelegateHttpHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request, cancellationToken);
    }

    private sealed class StaticResponseHandler(HttpStatusCode statusCode, string jsonBody) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            });
    }

    private sealed class FakeStoreApiHandler : HttpMessageHandler
    {
        private readonly List<CarritoItem> _carrito = [];
        private readonly List<Pedido> _pedidos = [];
        private string _ultimoNombreRegistrado = string.Empty;
        private string _ultimoEmailRegistrado = string.Empty;

        public List<string> UltimoRegistroCampos { get; } = [];
        public bool UltimoPedidoSinCuerpo { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? string.Empty;
            var method = request.Method;

            if (method == HttpMethod.Post && path == "/api/registro")
            {
                var body = await request.Content!.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(body);
                UltimoRegistroCampos.Clear();
                foreach (var prop in doc.RootElement.EnumerateObject())
                    UltimoRegistroCampos.Add(prop.Name);

                _ultimoNombreRegistrado = doc.RootElement.GetProperty("nombre").GetString()!;
                _ultimoEmailRegistrado = doc.RootElement.GetProperty("email").GetString()!;

                return JsonResponse(HttpStatusCode.Created, new
                {
                    id = Guid.NewGuid().ToString(),
                    nombre = _ultimoNombreRegistrado,
                    email = _ultimoEmailRegistrado,
                    rol = "Usuario"
                });
            }

            if (method == HttpMethod.Post && path == "/api/auth")
            {
                return JsonResponse(HttpStatusCode.OK, new
                {
                    email = _ultimoEmailRegistrado,
                    nombre = _ultimoNombreRegistrado,
                    rol = "Usuario",
                    jwt = "jwt-cliente-nuevo"
                });
            }

            if (method == HttpMethod.Post && path == "/api/carrito/items")
            {
                var body = await request.Content!.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(body);
                var productoId = doc.RootElement.GetProperty("productoId").GetInt32();
                var cantidad = doc.RootElement.GetProperty("cantidad").GetInt32();
                const decimal precioUnitario = 13080.00m;

                _carrito.Add(new CarritoItem
                {
                    ProductoId = productoId,
                    Titulo = "Televisor Oled Smart Tv LG 42\" 4k Uhd",
                    Cantidad = cantidad,
                    PrecioUnitario = precioUnitario,
                    Subtotal = precioUnitario * cantidad
                });

                return JsonResponse(HttpStatusCode.Created, new { ok = true });
            }

            if (method == HttpMethod.Get && path == "/api/carrito")
            {
                var subtotal = _carrito.Sum(i => i.Subtotal);
                return JsonResponse(HttpStatusCode.OK, new
                {
                    items = _carrito.Select(i => new
                    {
                        productoId = i.ProductoId,
                        titulo = i.Titulo,
                        archivoId = i.ArchivoId,
                        cantidad = i.Cantidad,
                        precioUnitario = i.PrecioUnitario.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                        subtotal = i.Subtotal.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    }),
                    subtotal = subtotal.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                });
            }

            if (method == HttpMethod.Post && path == "/api/pedidos")
            {
                UltimoPedidoSinCuerpo = request.Content == null;
                var total = _carrito.Sum(i => i.Subtotal);
                var pedido = new Pedido
                {
                    PedidoId = _pedidos.Count + 1,
                    Fecha = DateTime.UtcNow,
                    Estado = "Confirmado",
                    Total = total,
                    Usuario = new PedidoUsuario
                    {
                        Nombre = _ultimoNombreRegistrado,
                        Email = _ultimoEmailRegistrado
                    },
                    Items = _carrito.Select(i => new PedidoItem
                    {
                        ProductoId = i.ProductoId,
                        Titulo = i.Titulo,
                        Cantidad = i.Cantidad,
                        PrecioUnitario = i.PrecioUnitario,
                        Subtotal = i.Subtotal
                    }).ToList()
                };

                _pedidos.Insert(0, pedido);
                _carrito.Clear();

                return JsonResponse(HttpStatusCode.Created, SerializePedido(pedido));
            }

            if (method == HttpMethod.Get && path == "/api/pedidos")
            {
                return JsonResponse(HttpStatusCode.OK, _pedidos.Select(SerializePedido));
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static object SerializePedido(Pedido p) => new
        {
            pedidoId = p.PedidoId,
            fecha = p.Fecha,
            estado = p.Estado,
            total = p.Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
            usuario = p.Usuario == null ? null : new { nombre = p.Usuario.Nombre, email = p.Usuario.Email },
            items = p.Items.Select(i => new
            {
                productoId = i.ProductoId,
                titulo = i.Titulo,
                cantidad = i.Cantidad,
                precioUnitario = i.PrecioUnitario.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                subtotal = i.Subtotal.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
            })
        };

        private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, object payload) =>
            new(statusCode)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            };
    }
}
