#!/usr/bin/env bash
# Run ONCE on the server (Ubuntu), as the admin user:  bash setup_server.sh
# Installs the Caddy web server (official package source) as the shared front door for ALL projects on this server:
# the main Caddyfile only imports one small file per project from /etc/caddy/sites/.
set -euo pipefail
if ! command -v caddy >/dev/null; then
  sudo apt-get update
  sudo apt-get install -y debian-keyring debian-archive-keyring apt-transport-https curl gpg
  curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | sudo gpg --dearmor --yes -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
  curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' | sudo tee /etc/apt/sources.list.d/caddy-stable.list >/dev/null
  sudo apt-get update
  sudo apt-get install -y caddy
fi
sudo mkdir -p /etc/caddy/sites /var/www/missionmars
sudo chown -R "$USER":"$(id -gn)" /var/www/missionmars
# the main Caddyfile: just "load every project's file" (the old one is kept as a backup)
if ! grep -q "import /etc/caddy/sites/\*.caddy" /etc/caddy/Caddyfile 2>/dev/null; then
  [ -f /etc/caddy/Caddyfile ] && sudo cp /etc/caddy/Caddyfile /etc/caddy/Caddyfile.backup
  echo 'import /etc/caddy/sites/*.caddy' | sudo tee /etc/caddy/Caddyfile >/dev/null
fi
sudo cp "$(dirname "$0")/missionmars.caddy" /etc/caddy/sites/missionmars.caddy
# let the web through the firewall (if the firewall is on)
if command -v ufw >/dev/null && sudo ufw status | grep -q "Status: active"; then sudo ufw allow 80/tcp; sudo ufw allow 443/tcp; fi
sudo caddy validate --config /etc/caddy/Caddyfile
sudo systemctl enable --now caddy
sudo systemctl reload caddy
echo "Caddy is ready. Mission Mars folder: /var/www/missionmars"
