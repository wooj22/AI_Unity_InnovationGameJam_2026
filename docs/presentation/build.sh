#!/usr/bin/env bash
# slides/*.html + deck.css -> presentation.html (그림 포함 단독 파일) -> presentation.pdf
# 실행: bash docs/presentation/build.sh  (레포 루트에서)
set -euo pipefail
cd "$(dirname "$0")"

ORDER="cover intro play-loop play-combat play-enemies play-feel innovation ai-tools ai-harness ai-notion ai-bg ai-teddy ai-bugs ai-sound ai-sim ai-verify numbers end"

{
cat <<'HEAD'
<!DOCTYPE html>
<html lang="ko"><head><meta charset="utf-8"><title>Nightmare Teddy 발표 자료</title>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Do+Hyeon&family=Noto+Sans+KR:wght@400;700&display=swap">
<style>
HEAD
cat deck.css
cat <<'TAIL'
/* 단독 HTML·PDF용 */
@page { size:1920px 1080px; margin:0; }
html, body { margin:0; background:#0E0816; }
section { width:1920px; height:1080px; box-sizing:border-box; position:relative; overflow:hidden; break-after:page; }
section * { animation:none !important; }
aside { display:none; }
x-shape { display:block; flex:0 0 auto; clip-path:polygon(0 30%,55% 30%,55% 0,100% 50%,55% 100%,55% 70%,0 70%); }
</style></head><body>
TAIL
for id in $ORDER; do cat "slides/$id.html"; echo; done
echo '</body></html>'
} | sed \
 -e 's#/_blob/72c82335aa15b956aeee8d9e149b132b#images/castle.png#g' \
 -e 's#/_blob/85fe684da29b67fad66cd1d05b7c0454#images/teddy.png#g' \
 -e 's#/_blob/9f9aaabddc79cce2d72035f964c3fc68#images/bg_after.png#g' \
 -e 's#/_blob/09d3b8e089f8ba1db9edef9412482bab#images/bg_before.png#g' \
 -e 's#/_blob/f235f0a4ce019128f722f35037410360#images/teddy_brown.png#g' \
 -e 's#/_blob/2f0bcfb4f58cb6c606c282f6eb0fceb7#images/teddy_pink.png#g' \
 -e 's#/_blob/178b38728de60587d152d8d145955ee2#images/gate_closed.png#g' \
 -e 's#/_blob/6ac76abea3cceba444f171bb281f3353#images/gate_mid.png#g' \
 -e 's#/_blob/ab40d0438cdabd2c83eab6c66b828b0d#images/gate_open.png#g' \
 -e 's#/_blob/968b2e77294158517d13b374a0f33bb1#images/boss_hit.png#g' \
 -e 's#/_blob/7d47cac577439e2395f452439a4702ad#images/boss_room.png#g' \
 -e 's#/_blob/da306ef1e42729d0c86b6027875fdc5e#images/rail8.png#g' \
 -e 's#/_blob/8e8d5fa7900811a7bf95b18a9cdd7e0f#images/reload_hud.png#g' \
 -e 's#/_blob/8d5b9a9474b7de441f2b23a6c23bed96#images/boss_dirs.png#g' \
 -e 's#/_blob/d77147802dcb84b36c61c796eed3502e#images/enemies.png#g' \
 > presentation.html

if grep -q '/_blob/' presentation.html; then echo "매핑 안 된 이미지가 있음" >&2; exit 1; fi

EDGE="/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"
"$EDGE" --headless --disable-gpu --no-pdf-header-footer --virtual-time-budget=8000 \
  --print-to-pdf="$(cygpath -w "$PWD")\\presentation.pdf" "file:///$(cygpath -m "$PWD")/presentation.html"
echo "만듦: presentation.html, presentation.pdf"
