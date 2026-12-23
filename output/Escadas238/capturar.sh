#!/bin/sh
# Uso: capturar.sh <pasta de saida> [regex dos nomes] [hora, ex. 21]. Editor aberto em Freyja/ com a Ilha_Principal salva.
# Entra em Play Mode, fotografa as vistas de vistas.json (1280x800), grava medidas.tsv (draw calls) e sai.
set -e
aqui=$(cd "$(dirname "$0")" && pwd); proj="$aqui/../../Freyja"
mkdir -p "$1"; saida=$(cd "$1" && pwd); rm -f "$saida/medidas.tsv"
tmp=$(mktemp -t capturar238).cs
sed -e "s|__PASTA__|$saida|" -e "s@__FILTRO__@${2:-.}@" -e "s@__HORA__@${3:--1}@" "$aqui/capturar.cs" > "$tmp"
u() { unity command --project-path "$proj" --result-only "$@"; }
u editor.playmode start >/dev/null; sleep 8
u script.eval --file "$tmp"
n=0; while [ ! -f "$saida/medidas.tsv" ] && [ $n -lt 120 ]; do sleep 2; n=$((n+1)); done
u editor.playmode stop >/dev/null
rm -f "$tmp"; cat "$saida/medidas.tsv"
