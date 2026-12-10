#!/usr/bin/env bash
# Run on YOUR computer (Git Bash) after a web build:  bash Site/vps/upload.sh USER@SERVER_IP
# Copies the finished site (Build/Netlify: home page, game, book) to the server. Uses your SSH key (no password typed here).
set -euo pipefail
[ $# -eq 1 ] || { echo "usage: bash Site/vps/upload.sh user@server-ip"; exit 1; }
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -f "$ROOT/Build/Netlify/index.html" ] || { echo "No site in Build/Netlify: run bash Site/build_web.sh first"; exit 1; }
scp -r "$ROOT/Build/Netlify/." "$1:/var/www/missionmars/"
echo "Uploaded. Open the site address from missionmars.caddy to check."
