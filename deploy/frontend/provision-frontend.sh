#!/usr/bin/env bash
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

sudo apt-get update
if ! apt-cache show aspnetcore-runtime-8.0 >/dev/null 2>&1; then
  sudo apt-get install -y software-properties-common
  sudo add-apt-repository -y ppa:dotnet/backports
  sudo apt-get update
fi

sudo apt-get install -y aspnetcore-runtime-8.0 apache2 openssl ca-certificates curl net-tools
sudo systemctl enable --now apache2
dotnet --info

mkdir -p "$HOME/mercadolibre-client"

echo "=== VM-Frontend lista. Siguiente paso manual: instalar CA del backend, copiar publish/, configurar systemd, Apache 443 y ufw ==="
