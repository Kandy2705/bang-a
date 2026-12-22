const { ORDER, charSvg, avatarSvg } = require('./chars');
const { out } = require('./ui');
const { render } = require('./render');
const fs = require('fs');
const ROOT = process.argv[2];
const CH = 'Gameplay/Arts/Atlas/Characters/';
for (const id of ORDER) {
  for (const p of ['sit', 'gun', 'shout']) out[CH + `char_${id}_${p}.png`] = { svg: charSvg(id, p, 512), use: `${id} tư thế ${p}` };
  out[CH + `char_${id}_avatar.png`] = { svg: avatarSvg(id, 192), use: `${id} avatar đầu` };
}
const manifest = [];
for (const [p, o] of Object.entries(out)) {
  render(o.svg, ROOT + '/' + p);
  manifest.push({ path: 'Assets/Game/Bundles/' + p, border: o.border || '', use: o.use || '' });
}
fs.writeFileSync(ROOT + '/manifest.json', JSON.stringify(manifest, null, 1));
console.log(manifest.length, 'files');
