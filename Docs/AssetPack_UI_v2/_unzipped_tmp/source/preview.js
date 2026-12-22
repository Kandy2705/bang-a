// Compose the 6 screens from the generated PNGs to compare with the mockup.
const fs = require('fs');
const { render } = require('./render');
const { out } = require('./ui');
const R = process.argv[2]; // Bundles root
const OL = '#3a2530';
const FONT = `font-family="Baloo 2" font-weight="800"`;
const cache = {};
const uri = (p) => (cache[p] ||= 'data:image/png;base64,' + fs.readFileSync(R + '/' + p).toString('base64'));
const sizeOf = (p) => { const b = fs.readFileSync(R + '/' + p); return [b.readUInt32BE(16), b.readUInt32BE(20)]; };
const C = 'UI/Common/Arts/Common/', ON = 'UI/OnlineUI/Arts/Atlas/OnlineUI/', PL = 'UI/PlayUI/Arts/Atlas/PlayUI/', RS = 'UI/ResultUI/Arts/Atlas/ResultUI/', GP = 'Gameplay/Arts/Atlas/Gameplay/', CH = 'Gameplay/Arts/Atlas/Characters/';
const img = (p, x, y, w, h, extra = '') => { if (h == null) { const [iw, ih] = sizeOf(p); h = (w * ih) / iw; } return `<image href="${uri(p)}" x="${x}" y="${y}" width="${w}" height="${h}" preserveAspectRatio="none" ${extra}/>`; };
const imgC = (p, cx, cy, w, extra = '') => { const [iw, ih] = sizeOf(p); const h = (w * ih) / iw; return img(p, cx - w / 2, cy - h / 2, w, h, extra); };
function nine(p, x, y, w, h, s = 1) {
  const [iw, ih] = sizeOf(p);
  const key = Object.keys(out).find((k) => p.endsWith(k));
  const m = /L(\d+) R(\d+) T(\d+) B(\d+)/.exec(out[key].border);
  const [L, Rr, T, B] = m.slice(1).map(Number);
  const xs = [[0, L], [L, iw - Rr], [iw - Rr, iw]], ys = [[0, T], [T, ih - B], [ih - B, ih]];
  const dx = [[x, x + L * s], [x + L * s, x + w - Rr * s], [x + w - Rr * s, x + w]], dy = [[y, y + T * s], [y + T * s, y + h - B * s], [y + h - B * s, y + h]];
  let g = '';
  for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) {
    const [sx0, sx1] = xs[i], [sy0, sy1] = ys[j], [dx0, dx1] = dx[i], [dy0, dy1] = dy[j];
    g += `<svg x="${dx0}" y="${dy0}" width="${dx1 - dx0}" height="${dy1 - dy0}" viewBox="${sx0} ${sy0} ${sx1 - sx0} ${sy1 - sy0}" preserveAspectRatio="none"><image href="${uri(p)}" width="${iw}" height="${ih}"/></svg>`;
  }
  return g;
}
const txt = (t, x, y, fs, fill = '#fff', stroke = OL, sw = 10, anchor = 'middle') => `<text x="${x}" y="${y}" font-size="${fs}" text-anchor="${anchor}" ${FONT} fill="${fill}" ${stroke ? `stroke="${stroke}" stroke-width="${sw}" stroke-linejoin="round" paint-order="stroke"` : ''}>${t}</text>`;
function button(color, x, y, w, h, label, icon) {
  const dark = color === 'yellow';
  const tc = dark ? '#5a2d0c' : '#fff', so = dark ? null : '#2a1a40';
  let s = nine(C + `btn_${color}_9slice.png`, x, y, w, h, 0.9);
  const cy = y + (h - 12) / 2;
  if (icon) s += imgC(C + icon, x + 30 + h * 0.3, cy, h * 0.5);
  s += txt(label, icon ? x + (w + h * 0.6) / 2 + 14 : x + w / 2, cy + h * 0.15, h * 0.4, tc, so, 8);
  return s;
}
const screen = (body) => `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1920" height="1080">${body}</svg>`;
const ch = (id, pose, cx, cy, w, flip = false) => imgC(CH + `char_${id}_${pose}.png`, cx, cy, w, flip ? `transform="translate(${2 * cx},0) scale(-1,1)"` : '');

// 1. Home
let s1 = img('UI/OnlineUI/Arts/Textures/bg_home.png', 0, 0, 1920, 1080);
s1 += imgC(ON + 'logo_bang_a.png', 640, 190, 900);
s1 += imgC(C + 'btn_round_purple.png', 1710, 100, 110) + imgC(C + 'ico_gear.png', 1710, 96, 64) + imgC(C + 'btn_round_purple.png', 1840, 100, 110) + imgC(C + 'ico_question.png', 1840, 96, 64);
s1 += imgC(GP + 'fx_exclaim.png', 300, 420, 140) + imgC(GP + 'fx_exclaim.png', 1180, 470, 120) + imgC(GP + 'fx_sparkle_star.png', 120, 560, 70);
s1 += ch('bear', 'sit', 170, 860, 420) + ch('bunny', 'shout', 360, 770, 420) + ch('cat', 'shout', 960, 800, 480) + ch('penguin', 'sit', 1250, 880, 380) + ch('fox', 'gun', 640, 760, 560);
s1 += button('yellow', 1440, 400, 440, 160, 'Tạo phòng', 'ico_crown_gold.png') + button('purple', 1440, 600, 440, 160, 'Vào phòng', 'ico_door_enter.png');

// 2. Lobby
let s2 = img('UI/OnlineUI/Arts/Textures/bg_lobby.png', 0, 0, 1920, 1080);
s2 += imgC(C + 'btn_round_purple.png', 100, 90, 120) + imgC(C + 'ico_arrow_back.png', 100, 86, 66);
s2 += nine(C + 'cont_pill_dark_9slice.png', 640, 40, 640, 110) + imgC(C + 'ico_crown_gold.png', 720, 92, 76) + txt('Phòng: A7K2', 950, 115, 64, '#fff', null) + imgC(C + 'ico_copy.png', 1200, 95, 62);
s2 += nine(C + 'cont_pill_dark_9slice.png', 1620, 40, 260, 100) + imgC(C + 'ico_players.png', 1690, 90, 62) + txt('3 / 8', 1800, 112, 58, '#fff', null);
s2 += nine(C + 'cont_panel_lavender_9slice.png', 120, 190, 1300, 560);
s2 += nine(C + 'cont_tag_dark_9slice.png', 600, 205, 340, 76) + txt('Chọn nhân vật', 770, 257, 40, '#fff', null);
const ids = ['fox', 'cat', 'penguin', 'bear', 'bunny', 'dog', 'duck', 'panda', 'pig', 'frog', 'mouse', 'monkey', 'tiger', 'boy', 'girl'];
for (let i = 0; i < 16; i++) {
  const x = 180 + (i % 8) * 150, y = 320 + Math.floor(i / 8) * 190;
  if (i === 15) { s2 += nine(ON + 'cont_slot_locked_9slice.png', x, y, 136, 160) + imgC(ON + 'ico_lock_slot.png', x + 68, y + 80, 70); continue; }
  s2 += nine(ON + (i === 0 ? 'cont_slot_selected_9slice.png' : 'cont_slot_9slice.png'), x, y, 136, 160);
  s2 += imgC(CH + `char_${ids[i]}_avatar.png`, x + 68, y + 76, 128);
  if (i === 1 || i === 2) s2 += nine(ON + 'cont_slot_taken_9slice.png', x, y, 136, 160, 1);
  if (i === 0) s2 += imgC(C + 'ico_check_badge.png', x + 120, y + 140, 58);
}
s2 += nine(C + 'cont_panel_lavender_9slice.png', 1480, 190, 400, 400);
[['fox', 'Fox', true], ['cat', 'Meo'], ['penguin', 'Pingu']].forEach(([id, n, host], i) => {
  const y = 230 + i * 110;
  s2 += nine(ON + 'cont_list_row_9slice.png', 1510, y, 340, 94) + imgC(C + 'cont_avatar_frame.png', 1570, y + 47, 80) + imgC(CH + `char_${id}_avatar.png`, 1570, y + 45, 84) + txt(n, 1630, y + 64, 46, '#3d3577', null, 0, 'start');
  if (host) s2 += imgC(C + 'ico_crown_gold.png', 1800, y + 45, 56);
});
s2 += button('yellow', 760, 800, 420, 150, 'Bắt đầu', 'ico_play.png');

// 3. Play
const seats = [
  ['fox', 'gun', 560, 470, 'gold'], ['cat', 'shout', 900, 330, 'green'], ['penguin', 'shout', 1300, 380, 'green'],
  ['dog', 'sit', 1500, 640, 'seat'], ['bear', 'sit', 1150, 860, 'me'], ['bunny', 'shout', 700, 820, 'red']];
const board = (dim) => {
  let s = img('Gameplay/Arts/Textures/bg_play_room.png', 0, 0, 1920, 1080);
  for (const [id, pose, x, y, ring] of seats) {
    if (ring === 'green' || ring === 'red') s += imgC(GP + `fx_aura_${ring}.png`, x, y - 60, 300);
    s += imgC(GP + `fx_ring_${ring}.png`, x, y + 110, 300);
    s += ch(id, pose, x, y, 300);
    if (ring === 'green' || ring === 'red') s += imgC(GP + `fx_aa_${ring}.png`, x, y - 190, 170);
  }
  s += imgC(GP + 'fx_bang_text.png', 600, 280, 340);
  s += nine(C + 'cont_pill_dark_9slice.png', 40, 30, 300, 100) + imgC(C + 'ico_stopwatch.png', 110, 78, 66) + txt('2.0s', 230, 102, 60, '#fff', null);
  s += imgC(C + 'btn_round_dark.png', 1840, 80, 110) + imgC(C + 'ico_pause.png', 1840, 80, 56);
  s += nine(PL + 'cont_scoreboard_9slice.png', 40, 360, 300, 400);
  [['fox', 'Fox', 2], ['cat', 'Meo', 0], ['penguin', 'Pingu', 0], ['dog', 'Doggo', 0], ['bear', 'Bear', 0], ['bunny', 'Bunny', 0]].forEach(([id, n, sc], i) => {
    const y = 380 + i * 62;
    if (i === 0) s += nine(PL + 'cont_score_row_me_9slice.png', 52, y, 276, 58);
    s += imgC(C + 'cont_avatar_frame.png', 92, y + 29, 50) + imgC(CH + `char_${id}_avatar.png`, 92, y + 28, 54) + txt(n, 130, y + 42, 34, i === 0 ? '#ffd23f' : '#fff', null, 0, 'start') + txt(String(sc), 310, y + 42, 34, i === 0 ? '#ffd23f' : '#fff', null, 0, 'end');
  });
  s += imgC(PL + 'btn_shout_aa.png', 1760, 900, 260);
  if (dim) s += `<rect width="1920" height="1080" fill="#1a1530" opacity="0.55"/>`;
  return s;
};
let s3 = board(false);

// 4. Turn result
let s4 = board(true);
s4 += nine(C + 'cont_panel_cream_9slice.png', 360, 180, 1200, 780);
s4 += imgC(PL + 'cont_ribbon_gold.png', 960, 200, 900) + `<path id="arc" d="M660 228 Q960 170 1260 228" fill="none"/>` + `<text font-size="64" ${FONT} fill="#5a2d0c" text-anchor="middle"><textPath href="#arc" startOffset="50%">Kết quả lượt này</textPath></text>`;
[['fox', 'Fox', '+2', '#3cc35a'], ['cat', 'Meo', '-1', '#ea4848'], ['penguin', 'Pingu', '-1', '#ea4848']].forEach(([id, n, d, col], i) => {
  const x = 600 + i * 360;
  s4 += imgC(CH + `char_${id}_sit.png`, x, 470, 300) + nine(C + 'cont_name_tag_9slice.png', x - 80, 590, 160, 60) + txt(n, x, 632, 36, '#fff', null) + txt(d, x, 740, 100, col, '#fff', 14);
  if (i) s4 += img(PL + 'cont_divider_dashed.png', x - 186, 360, 12, 400);
});
s4 += imgC(GP + 'fx_sparkle_star.png', 420, 480, 60) + imgC(GP + 'fx_sparkle_star.png', 1500, 560, 60);
s4 += button('yellow', 760, 790, 400, 140, 'OK');

// 5. Win
let s5 = img('UI/ResultUI/Arts/Textures/bg_win.png', 0, 0, 1920, 1080) + imgC('UI/ResultUI/Arts/Textures/fx_sunburst.png', 960, 560, 1900);
const conf = ['#ff6b8a', '#5ab4ff', '#7fe38a', '#ffd23f', '#b18cff'];
for (let i = 0; i < 26; i++) { const x = (i * 331) % 1900, y = (i * 197) % 1000, c = conf[i % 5], p = ['fx_confetti_rect', 'fx_confetti_curl', 'fx_confetti_dot'][i % 3]; s5 += `<g transform="rotate(${(i * 47) % 360} ${x} ${y})"><mask id="m${i}">${imgC(RS + p + '.png', x, y, 64)}</mask><rect x="${x - 60}" y="${y - 60}" width="120" height="120" fill="${c}" mask="url(#m${i})"/></g>`; }
s5 += imgC(RS + 'fx_crown_big.png', 960, 110, 170) + imgC(RS + 'fx_laurel_left.png', 420, 240, 170) + imgC(RS + 'fx_laurel_right.png', 1500, 240, 170);
s5 += txt('Fox đã thắng!', 960, 290, 140, 'url(#tg)', OL, 20) + `<defs><linearGradient id="tg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffe680"/><stop offset="1" stop-color="#ffae1a"/></linearGradient></defs>`;
s5 += ch('fox', 'gun', 960, 600, 560);
s5 += nine(RS + 'cont_subtitle_cream_9slice.png', 660, 800, 600, 84) + txt('Chạm 15 điểm trước!', 960, 857, 46, '#5a2d0c', null);
s5 += button('yellow', 540, 910, 400, 140, 'Chơi lại', 'ico_replay.png') + button('purple', 980, 910, 440, 140, 'Về phòng chờ', 'ico_home.png');

// 6. Pause
let s6 = board(true);
s6 += nine(C + 'cont_panel_navy_9slice.png', 620, 140, 680, 820);
s6 += imgC(C + 'btn_close.png', 1290, 160, 110);
s6 += imgC(C + 'ico_pause.png', 790, 266, 84) + txt('Tạm dừng', 1000, 294, 76, '#fff', null);
s6 += button('yellow', 700, 380, 520, 150, 'Tiếp tục', 'ico_play.png') + button('purple', 700, 570, 520, 150, 'Về phòng chờ', 'ico_home.png') + button('red', 700, 760, 520, 150, 'Thoát phòng', 'ico_exit.png');

const shots = [s1, s2, s3, s4, s5, s6];
shots.forEach((b, i) => render(screen(b), `/tmp/prev/screen_${i + 1}.png`));
console.log('ok');
