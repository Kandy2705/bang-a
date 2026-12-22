// Xuất PNG cho 15 nhân vật vào Assets/Game/Bundles/Gameplay/Arts/Atlas/Characters/ và một bảng xem trước.
// Chạy: node render.mjs <thư mục project>   (cần Playwright: npm i -g playwright && npx playwright install chromium)
// PLAYWRIGHT: đường dẫn tới gói playwright nếu cài toàn cục, ví dụ $(npm root -g)/playwright/index.js
const pw = await import(process.env.PLAYWRIGHT ?? 'playwright');
const chromium = pw.chromium ?? pw.default.chromium;
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { CHARACTERS, charSVG, handColor } from './chars.mjs';

const project = resolve(process.argv[2] ?? '../..');
const out = join(project, 'Assets/Game/Bundles/Gameplay/Arts/Atlas/Characters');
mkdirSync(out, { recursive: true });

const browser = await chromium.launch();
const page = await browser.newPage({ deviceScaleFactor: 1 });
await page.setContent(`<html><body style="margin:0;background:transparent"><div id="c" style="width:320px;height:320px"></div></body></html>`);
for (const p of CHARACTERS) {
  for (const yell of [false, true]) {
    await page.$eval('#c', (el, svg) => el.innerHTML = svg, charSVG(p, yell));
    const file = join(out, `char_${p.id}_${yell ? 'yell' : 'normal'}.png`);
    await (await page.$('#c')).screenshot({ path: file, omitBackground: true });
  }
}
// bảng xem trước (không đưa vào Unity)
const cells = CHARACTERS.map(p => `<div style="text-align:center;font:700 14px sans-serif;color:#fff">
  <div style="display:flex">${charSVG(p, false, p.id + 'pn').replace('width="320" height="320"', 'width="150" height="150"')}${charSVG(p, true, p.id + 'py').replace('width="320" height="320"', 'width="150" height="150"')}</div>
  ${p.name} <span style="display:inline-block;width:12px;height:12px;border-radius:6px;background:${handColor(p)};border:2px solid #241d38"></span></div>`).join('');
await page.setViewportSize({ width: 1600, height: 1000 });
await page.setContent(`<body style="margin:0;background:#1d3a8a;display:grid;grid-template-columns:repeat(5,1fr);gap:4px;padding:10px;width:1580px">${cells}</body>`);
await page.screenshot({ path: process.argv[3] ?? '/tmp/chars_sheet.png', fullPage: true });
await browser.close();
writeFileSync(join(project, 'Tools/CharGen/characters.json'), JSON.stringify(CHARACTERS.map(p => ({ ...p, hand: handColor(p) })), null, 2));
console.log('Đã xuất', CHARACTERS.length * 2, 'hình vào', out);
