#!/usr/bin/env bash
# Junta a página 3D e as regras e casos do MysteryWeb numa pasta servível. Uso: montar.sh <destino>
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:?informe a pasta de destino}"
mkdir -p "$out"/{src,rules,data,vendor,models,audio}
cp "$here"/index.html "$here"/styles.css "$out"/
cp "$here"/src/*.mjs "$out"/src/
cp "$here"/audio/*.mp3 "$out"/audio/
cp "$here"/vendor/* "$out"/vendor/
node -e '
const {readdirSync, readFileSync, writeFileSync} = require("fs"), [from, to] = process.argv.slice(1);
for (const f of readdirSync(from)) writeFileSync(`${to}/${f.replace(".glb", ".json")}`, JSON.stringify({glb: readFileSync(`${from}/${f}`).toString("base64")}));
' "$here/models" "$out/models"
cp "$here"/../MysteryWeb/src/{investigation,day,guidance,session-log}.mjs "$out"/rules/
cp "$here"/../MysteryWeb/data/case-dia{1,2,3}.json "$out"/data/
