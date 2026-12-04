import { readFileSync, writeFileSync } from 'node:fs';
import { extname } from 'node:path';

const readText = (path) => readFileSync(path, 'utf8').replace(/^\uFEFF/, '');
const { order } = JSON.parse(readText('deck.json'));
if (!order?.length || new Set(order).size !== order.length) {
  throw new Error('deck.json must contain a nonempty order without duplicate IDs');
}

const images = {
  '72c82335aa15b956aeee8d9e149b132b': 'castle.png',
  '85fe684da29b67fad66cd1d05b7c0454': 'teddy.png',
  '9f9aaabddc79cce2d72035f964c3fc68': 'bg_after.png',
  '09d3b8e089f8ba1db9edef9412482bab': 'bg_before.png',
  'f235f0a4ce019128f722f35037410360': 'teddy_brown.png',
  '2f0bcfb4f58cb6c606c282f6eb0fceb7': 'teddy_pink.png',
  '178b38728de60587d152d8d145955ee2': 'gate_closed.png',
  '6ac76abea3cceba444f171bb281f3353': 'gate_mid.png',
  'ab40d0438cdabd2c83eab6c66b828b0d': 'gate_open.png',
  '968b2e77294158517d13b374a0f33bb1': 'boss_hit.png',
  '7d47cac577439e2395f452439a4702ad': 'boss_room.png',
  'da306ef1e42729d0c86b6027875fdc5e': 'rail8.png',
  '8e8d5fa7900811a7bf95b18a9cdd7e0f': 'reload_hud.png',
  '8d5b9a9474b7de441f2b23a6c23bed96': 'boss_dirs.png',
  'd77147802dcb84b36c61c796eed3502e': 'enemies.png',
};
const mimeTypes = { '.png': 'image/png', '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg' };
const fonts = [
  { family: 'Do Hyeon', file: 'DoHyeon-Regular.ttf', weights: '400' },
  { family: 'Noto Sans KR', file: 'NotoSansKR.ttf', weights: '100 900' },
].map(({ family, file, weights }) => {
  const data = readFileSync('fonts/' + file).toString('base64');
  return '@font-face { font-family:"' + family + '"; font-weight:' + weights + '; src:url(data:font/ttf;base64,' + data + ') format("truetype"); }';
});

const body = order.map((id) => {
  const path = 'slides/' + id + '.html';
  const html = readText(path);
  if (!html.includes('<section id="' + id + '"')) {
    throw new Error('Missing section ID ' + id + ' in ' + path);
  }
  return html.replace(/src="([^"]+)"/g, (_, source) => {
    let imagePath = source;
    if (source.startsWith('/_blob/')) {
      const name = images[source.slice(7)];
      if (!name) throw new Error('Unmapped slide image: ' + source);
      imagePath = 'images/' + name;
    }
    const mime = mimeTypes[extname(imagePath).toLowerCase()];
    if (!mime) throw new Error('Unsupported slide image: ' + imagePath);
    const data = readFileSync(imagePath).toString('base64');
    return 'src="data:' + mime + ';base64,' + data + '"';
  });
});

const html = [
  '<!DOCTYPE html>',
  '<html lang="ko"><head><meta charset="utf-8"><title>Nightmare Teddy 발표 자료</title>',
  '<style>',
  ...fonts,
  readText('deck.css'),
  '@page { size:1920px 1080px; margin:0; }',
  'html, body { margin:0; background:#0E0816; }',
  'section { width:1920px; height:1080px; box-sizing:border-box; position:relative; overflow:hidden; break-after:page; }',
  'section:last-of-type { break-after:auto; }',
  'section * { animation:none !important; }',
  'aside { display:none; }',
  'x-shape { display:block; flex:0 0 auto; clip-path:polygon(0 30%,55% 30%,55% 0,100% 50%,55% 100%,55% 70%,0 70%); }',
  '</style></head><body>',
  ...body,
  '</body></html>',
].join('\n');
writeFileSync('presentation.html', html + '\n');
