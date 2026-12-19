#!/usr/bin/env bash
# Netlify keeps ONLY the website (home page, book, data explorer). The game lives on our own server:
# the PLAY buttons and every old /game/ link go to https://missionmars.space/game/
# (saves Netlify credits; the link the judges got, spacefrontier01.netlify.app, keeps working).
# Run after Site/build_web.sh:  bash Site/assemble_netlify_light.sh   -> Build/NetlifyLight (deploy this folder to Netlify)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; SRC="$ROOT/Build/Netlify"; OUT="$ROOT/Build/NetlifyLight"
GAME="https://missionmars.space/game/"
[ -f "$SRC/index.html" ] || { echo "No Build/Netlify: run bash Site/build_web.sh first"; exit 1; }
rm -rf "$OUT"; mkdir -p "$OUT"
for f in "$SRC"/* "$SRC"/_headers; do n="$(basename "$f")"; [ "$n" = game ] && continue; cp -r "$f" "$OUT/"; done
sed -i "s|href=\"game/\"|href=\"$GAME\"|g" "$OUT/index.html"
# live NASA data: Netlify passes the questions on to our own server (the program in Site/vps/missionmars-api.service)
# the game's HANDBOOK button opens /book/ here: send it to the new storybook on our server
BOOK="https://missionmars.space/book/"
printf '%s\n' "/explorer/api/*  https://missionmars.space/explorer/api/:splat  200!" "/game    $GAME  301!" "/game/*  $GAME:splat  301!" "/book    $BOOK  301!" "/book/   $BOOK  301!" "/book/index.html  $BOOK  301!" > "$OUT/_redirects"
echo "Build/NetlifyLight: $(du -sh "$OUT" | cut -f1), play links: $(grep -c "$GAME" "$OUT/index.html")"
