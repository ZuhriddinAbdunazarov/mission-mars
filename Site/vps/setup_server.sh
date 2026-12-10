#!/usr/bin/env bash
# Run this ONCE on the new server (Ubuntu), logged in over SSH:  bash setup_server.sh
# It installs the Caddy web server from Caddy's official package source and makes the folder for the game.
set -euo pipefail
sudo apt-get update
sudo apt-get install -y debian-keyring debian-archive-keyring apt-transport-https curl gpg
curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/gpg.key' | sudo gpg --dearmor -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
curl -1sLf 'https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt' | sudo tee /etc/apt/sources.list.d/caddy-stable.list
sudo apt-get update
sudo apt-get install -y caddy
sudo mkdir -p /var/www/missionmars
sudo chown -R "$USER":"$USER" /var/www/missionmars
# let the web through the firewall (if the firewall is on)
if command -v ufw >/dev/null && sudo ufw status | grep -q active; then sudo ufw allow 80,443/tcp; fi
echo "Done. Now copy the Caddyfile (with your domain) to /etc/caddy/Caddyfile and run: sudo systemctl reload caddy"
