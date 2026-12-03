# Programación segura — `mercadolibre-client`

Aplicación web MVC en ASP.NET Core 8.0 para el proyecto final de Programación Segura.

---

## Despliegue en producción (`VM-Frontend`)

El despliegue se realiza de forma nativa en una máquina virtual Ubuntu Server independiente (**VM-Frontend**) usando Vagrant + VirtualBox, ASP.NET Core Runtime 8.0 + `systemd`, Apache2 (solo HTTPS en el puerto `443` con certificado autofirmado) y `ufw`.

Sustituye estos marcadores por los valores reales de tu red durante el proceso:
- `<IP_BACKEND>`: IP de **VM-Backend** en red puente (ej. `192.168.1.102`).
- `<IP_FRONTEND>`: IP de **VM-Frontend** en red puente (ej. `192.168.1.103`).

---

### 1. Preparar `Vagrantfile` y levantar `VM-Frontend`

En el equipo que alojará `VM-Frontend`, dentro de la carpeta del repositorio, crea tu `Vagrantfile` local copiando la plantilla (está ignorado en `.gitignore`):

```bash
cp Vagrantfile.example Vagrantfile
```

Edita `Vagrantfile` para ajustar la IP de red puente (`config.vm.network "public_network", ip: "<IP_FRONTEND>"` o sin `, ip: ...` para recibirla por DHCP). La línea de provisión ya viene apuntando a:

```ruby
config.vm.provision "shell", path: "deploy/frontend/provision-frontend.sh", privileged: false
```

Levanta la VM y entra por SSH:

```bash
vagrant up
vagrant ssh
ip -4 addr show
```

El script `deploy/frontend/provision-frontend.sh` deja instalados y activos `aspnetcore-runtime-8.0`, `apache2`, `openssl`, `ca-certificates`, `curl`, `net-tools` y crea la carpeta `~/mercadolibre-client`.

---

### 2. Instalar el certificado público de `VM-Backend` en el almacén de confianza

Para que `.NET` (`HttpClient`) valide TLS contra `https://<IP_BACKEND>` sin desactivar la verificación de certificados en código:

1. En **`VM-Backend`**, imprime el certificado público (**nunca** copies el `.key`):
   ```bash
   cat /etc/ssl/certs/apache-selfsigned.crt
   ```
2. En **`VM-Frontend`**, guarda el bloque completo (`-----BEGIN CERTIFICATE-----` hasta `-----END CERTIFICATE-----`) y actualiza los certificados del sistema:
   ```bash
   sudo nano /usr/local/share/ca-certificates/mercadolibre-backend.crt
   sudo update-ca-certificates
   ```
   *(La salida debe mostrar `1 added`.)*
3. Comprueba la confianza TLS **sin usar `-k`** (debe responder HTTP `200` sin errores de certificado):
   ```bash
   curl -I https://<IP_BACKEND>/api/productos
   ```

---

### 3. Publicar la aplicación para Linux x64 (en tu equipo de desarrollo)

En tu equipo de desarrollo (Windows PowerShell), dentro de `mercadolibre-client`:

```powershell
Copy-Item appsettings.Production.json.example appsettings.Production.json
```

Edita `appsettings.Production.json` y coloca la IP real de `VM-Backend` en `URLWebAPI` (conservando `Urls` en loopback y `UrlWebAPIPublica` vacío para servir imágenes desde el mismo origen HTTPS del frontend):

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Urls": "http://127.0.0.1:3000",
  "URLWebAPI": "https://<IP_BACKEND>",
  "UrlWebAPIPublica": ""
}
```

Genera la publicación para Linux x64:

```powershell
dotnet publish -c Release -r linux-x64 --no-self-contained
```

---

### 4. Copiar la publicación a `VM-Frontend` y registrar el servicio `systemd`

#### 4.1 Copiar los archivos publicados

Dentro de **`VM-Frontend`** (si levantaste Vagrant desde la misma carpeta del repo, la publicación ya está accesible en `/vagrant`; si no, transfiere `bin\Release\net8.0\linux-x64\publish\` por Bitvise SFTP / `scp` hacia `~/mercadolibre-client/`):

```bash
cp -r /vagrant/bin/Release/net8.0/linux-x64/publish/. ~/mercadolibre-client/
chmod 600 ~/mercadolibre-client/appsettings.Production.json
```

#### 4.2 Prueba rápida manual de Kestrel

```bash
cd ~/mercadolibre-client
ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://127.0.0.1:3000 dotnet mercadolibre-client.dll
```

Verifica que imprima `Now listening on: http://127.0.0.1:3000` y detén con `Ctrl+C`.

#### 4.3 Crear y habilitar el servicio `systemd`

```bash
sudo cp /vagrant/deploy/frontend/mercadolibre-client.service.example /etc/systemd/system/mercadolibre-client.service
sudo nano /etc/systemd/system/mercadolibre-client.service
```

*(Si tu usuario Linux no es `vagrant`, sustituye `vagrant` en `User`, `WorkingDirectory` y `ExecStart`.)*

Habilita e inicia el servicio:

```bash
sudo systemctl daemon-reload
sudo systemctl enable mercadolibre-client.service
sudo systemctl start mercadolibre-client.service
sudo systemctl status mercadolibre-client.service
```

Comprueba que Kestrel escucha únicamente en loopback (`127.0.0.1:3000`):

```bash
sudo ss -tulnp | grep 3000
curl -I http://127.0.0.1:3000/
```

---

### 5. Configurar Apache2 como proxy inverso solo HTTPS (`443`)

```bash
sudo a2enmod ssl proxy proxy_http headers
sudo bash /vagrant/deploy/frontend/generar-certificado.sh <IP_FRONTEND>
sudo cp /vagrant/deploy/frontend/000-default-ssl.conf.example /etc/apache2/sites-available/000-default-ssl.conf
sudo nano /etc/apache2/sites-available/000-default-ssl.conf
```

En `/etc/apache2/sites-available/000-default-ssl.conf`, sustituye `192.168.1.103` en `ServerName` por la IP real de `VM-Frontend`.

Deshabilita completamente el puerto `80`:

```bash
sudo a2dissite 000-default.conf
sudo a2ensite 000-default-ssl.conf
sudo nano /etc/apache2/ports.conf   # comentar la línea: #Listen 80
sudo apache2ctl configtest
sudo systemctl restart apache2
```

---

### 6. Activar Firewall `ufw` en `VM-Frontend` (solo SSH y `443`)

```bash
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw allow OpenSSH
sudo ufw allow 'Apache Secure'
sudo ufw enable
sudo ufw status verbose
```

---

### 7. Verificación final (Checklist de rúbrica)

1. **Arranque automático tras reinicio (`sudo reboot now`):**
   ```bash
   sudo systemctl is-active apache2
   sudo systemctl is-active mercadolibre-client.service
   ```
   Ambos deben devolver `active`.
2. **Auditoría de puertos y firewall en `VM-Frontend`:**
   ```bash
   sudo netstat -tulnp
   sudo ss -tulnp
   sudo ufw status verbose
   ```
   - Puerto `80` ausente.
   - Puerto `3000` escuchando únicamente en `127.0.0.1:3000` (`dotnet`).
   - Puerto `443` escuchando en `apache2`.
   - `ufw` únicamente con `OpenSSH` y `Apache Secure`.
3. **Verificación externa desde Windows PowerShell:**
   ```powershell
   # Deben fallar (TcpTestSucceeded : False):
   Test-NetConnection -ComputerName <IP_FRONTEND> -Port 80
   Test-NetConnection -ComputerName <IP_FRONTEND> -Port 3000

   # Debe responder (TcpTestSucceeded : True):
   Test-NetConnection -ComputerName <IP_FRONTEND> -Port 443
   ```
4. **Prueba end-to-end en navegador (`https://<IP_FRONTEND>/`):**
   - Acepta el certificado autofirmado e inicia sesión.
   - Comprueba en DevTools → Application → Cookies que `.frontendnet` y `.AspNetCore.Antiforgery.*` tienen `HttpOnly`, `Secure` y `SameSite=Lax`.
   - Sube una imagen en `/Archivos`, asígnala a un producto y verifica que carga desde `https://<IP_FRONTEND>/api/archivos/{id}` sin errores de certificado.
   - Reinicia el API REST en `VM-Backend` (`pm2 restart mercadolibre-server`) y recarga el navegador: la sesión debe mantenerse activa.
