#!/usr/bin/env bash
# Run from the repository root: bash docs/presentation/build.sh
set -euo pipefail
cd "$(dirname "$0")"

node build-html.mjs

EDGE="/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"
mkdir -p ../../Temp
profile="$(mktemp -d "$(cd ../../Temp && pwd)/presentation-edge.XXXXXX")"
pdf="$profile/presentation.pdf"
"$EDGE" --headless --disable-gpu --no-first-run --no-pdf-header-footer --virtual-time-budget=8000 \
  --user-data-dir="$(cygpath -w "$profile")" \
  --print-to-pdf="$(cygpath -w "$pdf")" "file:///$(cygpath -m "$PWD")/presentation.html"
for ((attempt = 0; attempt < 30; attempt++)); do
  if [[ -s "$pdf" ]] && tail -c 64 "$pdf" | grep -a -q '%%EOF'; then
    mv -- "$pdf" presentation.pdf
    echo "만듦: presentation.html, presentation.pdf"
    exit 0
  fi
  sleep 1
done
echo "Edge가 PDF 출력을 끝내지 못했습니다." >&2
exit 1
