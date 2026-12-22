const { OL, gun } = require('./chars');
const FONT = `font-family="Baloo 2" font-weight="800"`;
const svg = (w, h, body, defs = '', vb) => `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${vb || `0 0 ${w} ${h}`}"><defs>${defs}</defs>${body}</svg>`;
const lg = (id, a, b, x2 = 0, y2 = 1) => `<linearGradient id="${id}" x1="0" y1="0" x2="${x2}" y2="${y2}"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient>`;
const rg = (id, stops) => `<radialGradient id="${id}" cx="0.5" cy="0.5" r="0.5">${stops.map(([o, c, a = 1]) => `<stop offset="${o}" stop-color="${c}" stop-opacity="${a}"/>`).join('')}</radialGradient>`;
const blur = (id, s) => `<filter id="${id}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="${s}"/></filter>`;
const S = (c = OL, w = 6) => `stroke="${c}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const out = {}; // relative path -> {svg, note}
const add = (p, s, meta = {}) => { out[p] = { svg: s, ...meta }; };

const COMMON = 'UI/Common/Arts/Common/';
const ONLINE = 'UI/OnlineUI/Arts/Atlas/OnlineUI/';
const ONLINE_TEX = 'UI/OnlineUI/Arts/Textures/';
const PLAY = 'UI/PlayUI/Arts/Atlas/PlayUI/';
const RESULT = 'UI/ResultUI/Arts/Atlas/ResultUI/';
const RESULT_TEX = 'UI/ResultUI/Arts/Textures/';
const GP = 'Gameplay/Arts/Atlas/Gameplay/';
const GP_TEX = 'Gameplay/Arts/Textures/';

// ---------- Buttons ----------
const BTN = {
  yellow: { top: '#ffe066', bot: '#ffb81c', lip: '#e08600', ol: '#b0560a' },
  purple: { top: '#9d8fff', bot: '#6c5ce7', lip: '#4a3cb8', ol: '#2f2580' },
  red:    { top: '#ff7a7a', bot: '#ea4848', lip: '#b52b3a', ol: '#7d1a28' },
  green:  { top: '#7fe38a', bot: '#3cc35a', lip: '#24914a', ol: '#14602e' },
};
function chunky(w, h, r, c, id) {
  const lip = 12;
  return `<rect x="4" y="4" width="${w - 8}" height="${h - 8}" rx="${r}" fill="${c.lip}" ${S(c.ol, 6)}/>
  <rect x="4" y="4" width="${w - 8}" height="${h - 8 - lip}" rx="${r}" fill="url(#${id})" ${S(c.ol, 6)}/>
  <rect x="${r * 0.55 + 4}" y="12" width="${w - 8 - r * 1.1}" height="${(h - lip) * 0.22}" rx="${(h - lip) * 0.11}" fill="#fff" opacity="0.45"/>`;
}
for (const [k, c] of Object.entries(BTN)) {
  add(COMMON + `btn_${k}_9slice.png`, svg(200, 120, chunky(200, 120, 44, c, 'g'), lg('g', c.top, c.bot)), { border: 'L48 R48 T40 B52', use: `Nút chữ nhật màu ${k}, co giãn 9 phần` });
}
function roundBtn(name, c, size = 128) {
  const lip = 10, r = size / 2 - 5;
  return svg(size, size, `<circle cx="${size / 2}" cy="${size / 2 + 1}" r="${r}" fill="${c.lip}" ${S(c.ol, 6)}/><circle cx="${size / 2}" cy="${size / 2 - lip / 2 + 1}" r="${r - lip / 2}" fill="url(#g)" ${S(c.ol, 6)}/><ellipse cx="${size / 2}" cy="${size * 0.28}" rx="${r * 0.55}" ry="${r * 0.2}" fill="#fff" opacity="0.4"/>`, lg('g', c.top, c.bot));
}
add(COMMON + 'btn_round_purple.png', roundBtn('p', BTN.purple), { use: 'Nút tròn tím: cài đặt, trợ giúp, quay lại (đặt icon trắng lên trên)' });
add(COMMON + 'btn_round_yellow.png', roundBtn('y', BTN.yellow));
add(COMMON + 'btn_round_dark.png', svg(128, 128, `<circle cx="64" cy="64" r="56" fill="#2c2552" fill-opacity="0.88" ${S('#8a80e0', 5)}/>`), { use: 'Nút tròn tối trong game (tạm dừng)' });
add(COMMON + 'btn_close.png', svg(112, 112, `<circle cx="56" cy="56" r="48" fill="#3b3570" ${S('#ffffff', 7)}/><path d="M38 38 L74 74 M74 38 L38 74" ${S('#ffffff', 12)}/>`), { use: 'Nút đóng (X) góc popup' });
add(PLAY + 'btn_shout_aa.png', svg(256, 256, `<circle cx="128" cy="134" r="116" fill="${BTN.yellow.lip}" ${S(BTN.yellow.ol, 7)}/><circle cx="128" cy="124" r="110" fill="url(#g)" ${S(BTN.yellow.ol, 7)}/><ellipse cx="128" cy="62" rx="64" ry="20" fill="#fff" opacity="0.45"/><text x="128" y="180" text-anchor="middle" font-size="150" ${FONT} fill="#ffffff" stroke="#3a2530" stroke-width="14" stroke-linejoin="round" paint-order="stroke">Á</text>`, lg('g', '#ffe066', '#ffb81c')), { use: 'Nút Á to góc dưới phải (đã có chữ)' });

// ---------- Panels / containers ----------
const panel = (w, h, r, fill, border, bw, ol, shadow = true) =>
  (shadow ? `<rect x="6" y="14" width="${w - 12}" height="${h - 18}" rx="${r}" fill="#000" opacity="0.22"/>` : '') +
  `<rect x="${4 + bw / 2}" y="${4 + bw / 2}" width="${w - 8 - bw}" height="${h - 14 - bw}" rx="${r}" fill="${fill}" stroke="${border}" stroke-width="${bw}"/>` +
  (ol ? `<rect x="4" y="4" width="${w - 8}" height="${h - 14}" rx="${r + bw / 2}" fill="none" stroke="${ol}" stroke-width="4"/>` : '');
add(COMMON + 'cont_panel_cream_9slice.png', svg(256, 256, panel(256, 256, 44, '#fff8ea', '#f6d79a', 10, '#c98a3a')), { border: 'L64 R64 T64 B72', use: 'Panel kem: popup kết quả lượt' });
add(COMMON + 'cont_panel_navy_9slice.png', svg(256, 256, panel(256, 256, 40, '#3a3470', '#8f86ea', 8, '#221d4a')), { border: 'L60 R60 T60 B68', use: 'Panel tím than: popup tạm dừng' });
add(COMMON + 'cont_panel_lavender_9slice.png', svg(256, 256, panel(256, 256, 40, '#ece8ff', '#ffffff', 8, '#a69be0')), { border: 'L60 R60 T60 B68', use: 'Panel tím nhạt: khung chọn nhân vật, danh sách người chơi' });
add(COMMON + 'cont_pill_dark_9slice.png', svg(160, 80, `<rect x="4" y="4" width="152" height="72" rx="36" fill="#2c2552" fill-opacity="0.88" stroke="#7d72d6" stroke-width="5"/>`), { border: 'L40 R40 T38 B38', use: 'Thanh tối bo tròn: mã phòng, đồng hồ, 3/8' });
add(COMMON + 'cont_tag_dark_9slice.png', svg(120, 56, `<rect x="2" y="2" width="116" height="52" rx="26" fill="#3d3577"/>`), { border: 'L28 R28 T26 B26', use: 'Nhãn tối nhỏ: "Chọn nhân vật"' });
add(COMMON + 'cont_name_tag_9slice.png', svg(96, 44, `<rect x="3" y="3" width="90" height="38" rx="19" fill="#3a3460" stroke="#ffffff" stroke-width="4"/>`), { border: 'L22 R22 T20 B20', use: 'Nhãn tên dưới nhân vật (Fox, Meo…)' });
add(COMMON + 'cont_avatar_frame.png', svg(128, 128, `<circle cx="64" cy="64" r="56" fill="#ffffff" ${S('#3a2530', 6)}/>`), { use: 'Khung tròn sau avatar nhân vật (danh sách, bảng điểm)' });
add(COMMON + 'cont_dim.png', svg(16, 16, `<rect width="16" height="16" fill="#1a1530"/>`), { use: 'Lớp phủ tối sau popup (đặt alpha 0.55)' });

// ---------- Icons ----------
function gearPath(cx, cy, ro, ri, n) {
  let d = '';
  for (let i = 0; i < n * 2; i++) {
    const a1 = (i / (n * 2)) * Math.PI * 2 - Math.PI / (n * 2) * 0.6, a2 = ((i + 1) / (n * 2)) * Math.PI * 2 - Math.PI / (n * 2) * 0.6;
    const r = i % 2 === 0 ? ro : ri;
    d += `${i === 0 ? 'M' : 'L'}${cx + r * Math.cos(a1)} ${cy + r * Math.sin(a1)} L${cx + r * Math.cos(a2)} ${cy + r * Math.sin(a2)} `;
  }
  return d + 'Z';
}
const W = '#ffffff';
const icon = (body, defs = '') => svg(96, 96, body, defs);
const ICONS = {
  ico_gear: `<path d="${gearPath(48, 48, 38, 29, 8)}" fill="${W}" ${S()}/><circle cx="48" cy="48" r="12" fill="#6c5ce7" ${S()}/>`,
  ico_question: `<text x="48" y="80" text-anchor="middle" font-size="86" ${FONT} fill="${W}" stroke="${OL}" stroke-width="10" stroke-linejoin="round" paint-order="stroke">?</text>`,
  ico_arrow_back: `<path d="M50 16 L16 48 L50 80 L50 62 L80 62 L80 34 L50 34 Z" fill="${W}" ${S()}/>`,
  ico_copy: `<rect x="30" y="12" width="48" height="56" rx="10" fill="none" ${S(W, 9)}/><rect x="16" y="28" width="48" height="56" rx="10" fill="#2c2552" ${S(W, 9)}/>`,
  ico_players: `<circle cx="62" cy="30" r="14" fill="${W}"/><path d="M40 78 Q40 50 62 50 Q84 50 84 78 Z" fill="${W}"/><circle cx="36" cy="34" r="16" fill="${W}" ${S('#2c2552', 5)}/><path d="M8 84 Q8 54 36 54 Q64 54 64 84 Z" fill="${W}" ${S('#2c2552', 5)}/>`,
  ico_lock: `<path d="M28 44 V32 Q28 12 48 12 Q68 12 68 32 V44" fill="none" stroke="#7d76a6" stroke-width="12" stroke-linecap="round"/><rect x="18" y="40" width="60" height="46" rx="12" fill="#a9a3cc" ${S('#7d76a6', 6)}/><circle cx="48" cy="60" r="6" fill="#7d76a6"/><rect x="45" y="60" width="6" height="14" rx="3" fill="#7d76a6"/>`,
  ico_check_badge: `<circle cx="48" cy="48" r="38" fill="#3cc35a" ${S(W, 7)}/><path d="M30 49 L43 62 L67 36" fill="none" ${S(W, 10)}/>`,
  ico_play: `<path d="M28 16 Q24 14 24 20 V76 Q24 82 30 79 L78 52 Q83 48 78 44 Z" fill="${W}" ${S()}/>`,
  ico_home: `<path d="M48 12 L8 46 H20 V84 H40 V62 H56 V84 H76 V46 H88 Z" fill="${W}" ${S()}/>`,
  ico_exit: `<rect x="14" y="10" width="44" height="76" rx="6" fill="${W}" ${S()}/><circle cx="48" cy="50" r="4" fill="${OL}"/><path d="M52 48 H86 M72 34 L86 48 L72 62" fill="none" ${S(OL, 14)}/><path d="M52 48 H86 M72 34 L86 48 L72 62" fill="none" ${S(W, 6)}/>`,
  ico_door_enter: `<rect x="38" y="10" width="44" height="76" rx="6" fill="${W}" ${S()}/><circle cx="48" cy="50" r="4" fill="${OL}"/><path d="M10 48 H44 M30 34 L44 48 L30 62" fill="none" ${S(OL, 14)}/><path d="M10 48 H44 M30 34 L44 48 L30 62" fill="none" ${S(W, 6)}/>`,
  ico_replay: `<path d="M74 54 A28 28 0 1 1 64 26" fill="none" ${S(OL, 20)}/><path d="M74 54 A28 28 0 1 1 64 26" fill="none" ${S(W, 10)}/><path d="M52 10 L80 22 L58 42 Z" fill="${W}" ${S()}/>`,
  ico_pause: `<rect x="22" y="16" width="18" height="64" rx="7" fill="${W}" ${S()}/><rect x="56" y="16" width="18" height="64" rx="7" fill="${W}" ${S()}/>`,
  ico_close: `<path d="M22 22 L74 74 M74 22 L22 74" ${S(OL, 22)}/><path d="M22 22 L74 74 M74 22 L22 74" ${S(W, 12)}/>`,
  ico_stopwatch: `<rect x="40" y="6" width="16" height="12" rx="4" fill="#ffc83a" ${S()}/><path d="M72 22 L80 14" ${S(OL, 12)}/><circle cx="48" cy="54" r="34" fill="#ffc83a" ${S()}/><circle cx="48" cy="54" r="24" fill="#fff4d0"/><path d="M48 54 V36 M48 54 L60 62" ${S(OL, 6)}/>`,
  ico_crown_gold: `<path d="M12 34 L30 52 L48 18 L66 52 L84 34 L78 76 H18 Z" fill="url(#gc)" ${S()}/><rect x="16" y="70" width="64" height="14" rx="5" fill="#f5a623" ${S()}/><circle cx="48" cy="18" r="6" fill="#ff6b8a" ${S(OL, 4)}/><circle cx="12" cy="34" r="5" fill="#ffe066" ${S(OL, 4)}/><circle cx="84" cy="34" r="5" fill="#ffe066" ${S(OL, 4)}/>`,
  ico_sparkle: `<path d="M48 4 Q54 42 92 48 Q54 54 48 92 Q42 54 4 48 Q42 42 48 4 Z" fill="#ffe066" ${S('#e8a200', 4)}/>`,
};
for (const [k, b] of Object.entries(ICONS)) add(COMMON + `${k}.png`, icon(b, lg('gc', '#ffe680', '#ffb81c')));
add(ONLINE + 'ico_lock_slot.png', icon(ICONS.ico_lock));

// ---------- Lobby (OnlineUI) ----------
add(ONLINE + 'cont_slot_9slice.png', svg(128, 128, `<rect x="5" y="5" width="118" height="118" rx="24" fill="#d8d0ff" stroke="#b2a6f0" stroke-width="6"/><rect x="14" y="12" width="100" height="22" rx="11" fill="#fff" opacity="0.35"/>`), { border: 'L32 R32 T32 B32', use: 'Ô nhân vật bình thường' });
add(ONLINE + 'cont_slot_selected_9slice.png', svg(128, 128, `<rect x="5" y="5" width="118" height="118" rx="24" fill="#ffe3b8" stroke="#ff9a2e" stroke-width="8"/><rect x="11" y="11" width="106" height="106" rx="19" fill="none" stroke="#fff3d6" stroke-width="4"/>`), { border: 'L32 R32 T32 B32', use: 'Ô nhân vật đang chọn (viền cam)' });
add(ONLINE + 'cont_slot_locked_9slice.png', svg(128, 128, `<rect x="5" y="5" width="118" height="118" rx="24" fill="#c7c1e0" stroke="#aaa3cc" stroke-width="6"/>`), { border: 'L32 R32 T32 B32', use: 'Ô trống/khóa (đặt ico_lock_slot giữa)' });
add(ONLINE + 'cont_slot_taken_9slice.png', svg(128, 128, `<rect x="5" y="5" width="118" height="118" rx="24" fill="#2c2552" fill-opacity="0.55"/>`), { border: 'L32 R32 T32 B32', use: 'Phủ lên ô nhân vật người khác đã lấy' });
add(ONLINE + 'cont_list_row_9slice.png', svg(160, 72, `<rect x="2" y="2" width="156" height="68" rx="20" fill="#ffffff" fill-opacity="0.75"/>`), { border: 'L24 R24 T24 B24', use: 'Dòng người chơi trong danh sách phòng' });
add(ONLINE + 'cont_input_9slice.png', svg(160, 88, `<rect x="4" y="4" width="152" height="80" rx="26" fill="#ffffff" stroke="#a69be0" stroke-width="6"/><rect x="10" y="10" width="140" height="10" rx="5" fill="#e3ddff"/>`), { border: 'L32 R32 T32 B32', use: 'Ô nhập tên / mã phòng' });

// Logo
const logo = () => {
  const t = (txt, x, y, fs) => `<text x="${x}" y="${y}" font-size="${fs}" ${FONT} fill="url(#lg)" stroke="${OL}" stroke-width="22" stroke-linejoin="round" paint-order="stroke">${txt}</text>
    <text x="${x}" y="${y}" font-size="${fs}" ${FONT} fill="none" stroke="#fff6c8" stroke-width="4" opacity="0.0">${txt}</text>`;
  return svg(1000, 400, `
    <g transform="rotate(-4 500 200)">
      <text x="70" y="300" font-size="230" ${FONT} fill="#a0451a" stroke="#a0451a" stroke-width="34" stroke-linejoin="round" transform="translate(0,14)">Bằng Á</text>
      ${t('Bằng Á', 70, 300, 230)}
      <text x="70" y="300" font-size="230" ${FONT} fill="url(#hl)" opacity="0.65">Bằng Á</text>
    </g>
    <g transform="translate(790,200) rotate(-18) scale(1.75)">${gun(0, 0)}</g>
    <path d="M60 60 Q66 92 96 98 Q66 104 60 136 Q54 104 24 98 Q54 92 60 60 Z" fill="#ffe066" ${S('#e8a200', 4)}/>
    <path d="M950 300 Q954 318 972 322 Q954 326 950 344 Q946 326 928 322 Q946 318 950 300 Z" fill="#ffffff" ${S('#e8a200', 3)}/>`,
    lg('lg', '#ffe680', '#ffae1a') + `<linearGradient id="hl" x1="0" y1="0" x2="0" y2="1"><stop offset="0.25" stop-color="#ffffff" stop-opacity="0.8"/><stop offset="0.5" stop-color="#ffffff" stop-opacity="0"/></linearGradient>`);
};
add(ONLINE + 'logo_bang_a.png', logo(), { use: 'Logo "Bằng Á" + súng, màn hình chính' });

// ---------- Play UI ----------
add(PLAY + 'cont_scoreboard_9slice.png', svg(128, 128, `<rect x="4" y="4" width="120" height="120" rx="26" fill="#241e48" fill-opacity="0.78" stroke="#6c62c4" stroke-width="4"/>`), { border: 'L32 R32 T32 B32', use: 'Bảng điểm bên trái' });
add(PLAY + 'cont_score_row_me_9slice.png', svg(96, 48, `<rect x="2" y="2" width="92" height="44" rx="14" fill="#ffd23f" fill-opacity="0.22" stroke="#ffd23f" stroke-width="3"/>`), { border: 'L18 R18 T18 B18', use: 'Tô sáng dòng điểm của người dẫn đầu/bản thân' });
const ribbon = () => svg(900, 200, `
  <path d="M110 80 L20 88 L58 130 L24 176 L150 170 Z" fill="#d98a1a" ${S('#8a4a10', 6)}/>
  <path d="M790 80 L880 88 L842 130 L876 176 L750 170 Z" fill="#d98a1a" ${S('#8a4a10', 6)}/>
  <path d="M110 80 L150 170 L170 148 Z M790 80 L750 170 L730 148 Z" fill="#a85f12"/>
  <path d="M100 52 Q450 0 800 52 L800 148 Q450 96 100 148 Z" fill="url(#rb)" ${S('#8a4a10', 7)}/>
  <path d="M120 66 Q450 18 780 66" fill="none" stroke="#fff6c8" stroke-width="6" opacity="0.7"/>`, lg('rb', '#ffe27a', '#f5a623'));
add(PLAY + 'cont_ribbon_gold.png', ribbon(), { use: 'Dải ruy băng vàng tiêu đề "Kết quả lượt này" (chữ TMP đặt lên, uốn nhẹ)' });
add(PLAY + 'cont_divider_dashed.png', svg(12, 200, `<path d="M6 8 V192" stroke="#d9c7a3" stroke-width="5" stroke-dasharray="14 10" stroke-linecap="round"/>`), { use: 'Vạch ngăn giữa các cột trong popup kết quả' });

// ---------- Result (win) ----------
function laurel(flip) {
  // quadratic stem from bottom (150,285) to top (70,30), control (20,190)
  const P = (t) => [(1 - t) ** 2 * 150 + 2 * (1 - t) * t * 20 + t * t * 70, (1 - t) ** 2 * 285 + 2 * (1 - t) * t * 190 + t * t * 30];
  let s = `<path d="M150 285 Q20 190 70 30" fill="none" ${S('#8a4a10', 7)}/>`;
  for (let i = 0; i < 7; i++) {
    const t = 0.1 + i * 0.13, [x, y] = P(t), [x2, y2] = P(t + 0.01);
    const ang = Math.atan2(y2 - y, x2 - x) * 180 / Math.PI;
    s += `<ellipse cx="${x}" cy="${y - 22}" rx="11" ry="24" transform="rotate(${ang + 60} ${x} ${y})" fill="url(#lf)" ${S('#8a4a10', 5)}/>`;
    s += `<ellipse cx="${x}" cy="${y - 22}" rx="11" ry="24" transform="rotate(${ang + 140} ${x} ${y})" fill="url(#lf)" ${S('#8a4a10', 5)}/>`;
  }
  s += `<ellipse cx="70" cy="22" rx="12" ry="22" fill="url(#lf)" ${S('#8a4a10', 5)}/>`;
  return svg(200, 300, `<g ${flip ? 'transform="translate(200,0) scale(-1,1)"' : ''}>${s}</g>`, lg('lf', '#ffe27a', '#f0a020'));
}
add(RESULT + 'fx_laurel_left.png', laurel(false), { use: 'Cành nguyệt quế trái cạnh tiêu đề thắng' });
add(RESULT + 'fx_laurel_right.png', laurel(true), { use: 'Cành nguyệt quế phải' });
add(RESULT + 'fx_crown_big.png', svg(256, 200, `<g transform="scale(2.6) translate(0,-8)">${ICONS.ico_crown_gold}</g>`, lg('gc', '#ffe680', '#ffb81c')), { use: 'Vương miện to trên tiêu đề thắng' });
add(RESULT + 'cont_subtitle_cream_9slice.png', svg(160, 64, `<rect x="4" y="4" width="152" height="56" rx="20" fill="#fff4dc" stroke="#d9a65a" stroke-width="5"/>`), { border: 'L28 R28 T28 B28', use: 'Nhãn kem "Chạm 15 điểm trước!"' });
add(RESULT + 'fx_confetti_rect.png', svg(48, 32, `<rect x="2" y="2" width="44" height="28" rx="4" fill="#fff"/>`), { use: 'Mảnh pháo giấy (trắng, tô màu khi sinh)' });
add(RESULT + 'fx_confetti_curl.png', svg(64, 40, `<path d="M6 30 Q16 4 30 20 Q44 36 58 10" fill="none" stroke="#fff" stroke-width="9" stroke-linecap="round"/>`), { use: 'Mảnh pháo giấy xoăn (trắng, tô màu)' });
add(RESULT + 'fx_confetti_dot.png', svg(32, 32, `<circle cx="16" cy="16" r="13" fill="#fff"/>`), { use: 'Chấm pháo giấy (trắng, tô màu)' });
let rays = '';
for (let i = 0; i < 18; i++) { const a = (i / 18) * Math.PI * 2, b = a + Math.PI / 36; rays += `<path d="M512 512 L${512 + 760 * Math.cos(a)} ${512 + 760 * Math.sin(a)} L${512 + 760 * Math.cos(b + Math.PI / 36)} ${512 + 760 * Math.sin(b + Math.PI / 36)} Z" fill="#ffffff"/>`; }
add(RESULT_TEX + 'fx_sunburst.png', svg(1024, 1024, `<g mask="url(#m)" opacity="0.45">${rays}</g>`, `<mask id="m"><rect width="1024" height="1024" fill="url(#rm)"/></mask>` + rg('rm', [[0, '#fff'], [0.35, '#fff'], [1, '#000']])), { use: 'Tia sáng xoay chậm sau người thắng' });

// ---------- Gameplay FX ----------
const starburst = (cx, cy, r1, r2, n, rot = 0) => {
  let d = '';
  for (let i = 0; i < n * 2; i++) { const a = (i / (n * 2)) * Math.PI * 2 + rot, r = i % 2 ? r2 : r1 * (0.9 + ((i * 37) % 7) / 30); d += `${i ? 'L' : 'M'}${cx + r * Math.cos(a)} ${cy + r * Math.sin(a) * 0.72} `; }
  return d + 'Z';
};
add(GP + 'fx_bang_text.png', svg(640, 400, `
  <path d="${starburst(320, 200, 300, 200, 14)}" fill="#ffd23f" ${S(OL, 8)}/>
  <path d="${starburst(320, 200, 230, 160, 14, 0.2)}" fill="#fff1a8"/>
  <g transform="rotate(-10 320 200)">
    <text x="320" y="252" text-anchor="middle" font-size="170" ${FONT} fill="#7a1d14" stroke="#7a1d14" stroke-width="30" stroke-linejoin="round" transform="translate(6,10)">BANG!</text>
    <text x="320" y="252" text-anchor="middle" font-size="170" ${FONT} fill="url(#bg)" stroke="${OL}" stroke-width="18" stroke-linejoin="round" paint-order="stroke">BANG!</text>
  </g>`, lg('bg', '#ff8a3a', '#e8322a')), { use: 'Chữ BANG! truyện tranh, bật ra ở người bắn' });
const aa = (c1, c2, dk, glow) => svg(256, 256, `
  <ellipse cx="128" cy="140" rx="96" ry="96" fill="${glow}" opacity="0.55" filter="url(#b)"/>
  <path d="M40 70 L62 92 M28 128 L56 128 M216 70 L194 92 M228 128 L200 128" ${S(dk, 14)}/><path d="M40 70 L62 92 M28 128 L56 128 M216 70 L194 92 M228 128 L200 128" ${S(c1, 6)}/>
  <text x="128" y="210" text-anchor="middle" font-size="200" ${FONT} fill="url(#ag)" stroke="${dk}" stroke-width="16" stroke-linejoin="round" paint-order="stroke">Á</text>`,
  lg('ag', c1, c2) + blur('b', 16));
add(GP + 'fx_aa_green.png', aa('#c6ff8a', '#3ccf4a', '#16692a', '#7dff6a'), { use: 'Chữ Á xanh trên đầu khi bấm đúng' });
add(GP + 'fx_aa_red.png', aa('#ffb0a0', '#ee3b3b', '#7d1a1a', '#ff5a5a'), { use: 'Chữ Á đỏ trên đầu khi bấm sai' });
const ring = (col, inner, glowC) => svg(384, 192, `
  <ellipse cx="192" cy="96" rx="168" ry="70" fill="none" stroke="${glowC}" stroke-width="30" opacity="0.6" filter="url(#b)"/>
  <ellipse cx="192" cy="96" rx="160" ry="64" fill="${col}" fill-opacity="0.25" stroke="${col}" stroke-width="14"/>
  <ellipse cx="192" cy="96" rx="160" ry="64" fill="none" stroke="${inner}" stroke-width="4"/>`, blur('b', 10));
add(GP + 'fx_ring_green.png', ring('#4ce06a', '#d8ffd0', '#7dff6a'), { use: 'Vòng xanh dưới chân (đúng)' });
add(GP + 'fx_ring_red.png', ring('#ff4b4b', '#ffd6d6', '#ff5a5a'), { use: 'Vòng đỏ dưới chân (sai)' });
add(GP + 'fx_ring_gold.png', ring('#ffc83a', '#fff3c0', '#ffd23f'), { use: 'Vòng vàng dưới chân người đang cầm súng' });
add(GP + 'fx_ring_seat.png', svg(384, 192, `<ellipse cx="192" cy="96" rx="160" ry="64" fill="#2a2250" fill-opacity="0.55" stroke="#8a7ee6" stroke-width="10"/>`), { use: 'Vòng ngồi bình thường (tím)' });
add(GP + 'fx_ring_me.png', svg(384, 192, `<ellipse cx="192" cy="96" rx="160" ry="64" fill="#2a2250" fill-opacity="0.55" stroke="#5ab4ff" stroke-width="10"/><ellipse cx="192" cy="96" rx="174" ry="76" fill="none" stroke="#5ab4ff" stroke-width="5" stroke-dasharray="18 14"/>`), { use: 'Vòng ngồi của chính mình (xanh dương)' });
const aura = (c) => svg(320, 400, `<ellipse cx="160" cy="220" rx="120" ry="160" fill="url(#ag)"/>`, rg('ag', [[0, c, 0.7], [0.6, c, 0.35], [1, c, 0]]));
add(GP + 'fx_aura_green.png', aura('#6cff5a'), { use: 'Hào quang xanh sau nhân vật' });
add(GP + 'fx_aura_red.png', aura('#ff4040'), { use: 'Hào quang đỏ sau nhân vật' });
add(GP + 'fx_exclaim.png', svg(128, 128, `<g transform="rotate(-14 64 64)"><rect x="32" y="12" width="20" height="66" rx="10" fill="#ffd23f" ${S()}/><circle cx="42" cy="100" r="11" fill="#ffd23f" ${S()}/></g><g transform="rotate(14 64 64)"><rect x="80" y="26" width="16" height="52" rx="8" fill="#ffd23f" ${S()}/><circle cx="88" cy="96" r="9" fill="#ffd23f" ${S()}/></g>`), { use: 'Dấu !! vàng (phấn khích, quanh nhân vật)' });
add(GP + 'fx_sparkle_star.png', icon(ICONS.ico_sparkle), { use: 'Ngôi sao lấp lánh' });
add(GP + 'gun_blaster.png', svg(256, 192, `<g transform="translate(60,72) scale(1.6)">${gun(0, 0)}</g>`), { use: 'Súng đồ chơi rời (nếu muốn gắn riêng)' });
add(GP + 'fx_motion_lines.png', svg(128, 128, `<path d="M20 30 L70 40 M14 64 L76 64 M20 98 L70 88" ${S('#ffffff', 10)}/>`), { use: 'Vệt chuyển động khi BANG' });

// ---------- Backgrounds ----------
function bgHome() {
  let b = `<rect width="1920" height="1080" fill="url(#sky)"/><circle cx="1500" cy="180" r="260" fill="url(#sun)"/>`;
  const cloud = (x, y, s) => `<g transform="translate(${x},${y}) scale(${s})" fill="#ffffff" opacity="0.9"><circle cx="0" cy="0" r="50"/><circle cx="55" cy="-20" r="65"/><circle cx="120" cy="0" r="50"/><rect x="0" y="0" width="120" height="50"/></g>`;
  b += cloud(200, 160, 1.2) + cloud(900, 120, 0.9) + cloud(1600, 260, 1);
  let x = 0, k = 0;
  while (x < 1920) { const w = 120 + ((k * 53) % 90), h = 260 + ((k * 97) % 260); b += `<rect x="${x}" y="${760 - h}" width="${w}" height="${h + 40}" rx="10" fill="#b9c6f2"/>`; for (let wy = 780 - h; wy < 720; wy += 46) for (let wx = x + 18; wx < x + w - 24; wx += 34) b += `<rect x="${wx}" y="${wy}" width="18" height="24" rx="4" fill="#dfe6ff"/>`; x += w + 14; k++; }
  x = -40; k = 0;
  const cols = ['#f3b7a0', '#a7d8c9', '#f5d58a', '#c3b2ee', '#f1a9bf'];
  while (x < 1920) { const w = 180 + ((k * 71) % 120), h = 180 + ((k * 43) % 160); const c = cols[k % 5]; b += `<rect x="${x}" y="${900 - h}" width="${w}" height="${h + 60}" rx="12" fill="${c}"/><path d="M${x - 10} ${900 - h} L${x + w / 2} ${860 - h} L${x + w + 10} ${900 - h} Z" fill="#8c6fc4"/>`; for (let wx = x + 24; wx < x + w - 40; wx += 60) b += `<rect x="${wx}" y="${930 - h}" width="34" height="40" rx="6" fill="#fff4dc"/>`; x += w + 30; k++; }
  const tree = (tx, ty, s) => `<g transform="translate(${tx},${ty}) scale(${s})"><rect x="-14" y="0" width="28" height="120" fill="#8a5a3a"/><circle cx="0" cy="-30" r="90" fill="#5fb85e"/><circle cx="-70" cy="10" r="70" fill="#4ea852"/><circle cx="70" cy="10" r="70" fill="#6cc66a"/></g>`;
  b += tree(80, 820, 1.4) + tree(1840, 800, 1.5) + tree(330, 900, 1) + tree(1600, 910, 0.9);
  b += `<rect y="960" width="1920" height="120" fill="#86c873"/>`;
  return svg(1920, 1080, `<g filter="url(#b)">${b}</g><rect width="1920" height="1080" fill="url(#vg)"/>`,
    lg('sky', '#7fc8ff', '#dff3ff') + rg('sun', [[0, '#fff6c8', 0.9], [1, '#fff6c8', 0]]) + blur('b', 5) + rg('vg', [[0.6, '#3a2a6a', 0], [1, '#3a2a6a', 0.35]]));
}
function room(dark) {
  // warm purple room interior used for lobby (front view)
  let b = `<rect width="1920" height="1080" fill="url(#wall)"/>`;
  b += `<circle cx="960" cy="380" r="700" fill="url(#warm)"/>`;
  const shelf = (x, y, w) => { let s = `<rect x="${x}" y="${y}" width="${w}" height="22" rx="6" fill="#9a6a52"/>`; for (let i = 0; i < w / 40 - 1; i++) { const h = 60 + ((i * 29) % 40); s += `<rect x="${x + 16 + i * 38}" y="${y - h}" width="30" height="${h}" rx="5" fill="${['#e98a8a', '#7fb8e8', '#f2cf6a', '#9ad49a', '#c4a0e8'][i % 5]}"/>`; } return s; };
  b += shelf(80, 300, 380) + shelf(80, 480, 380) + shelf(1460, 260, 380) + shelf(1460, 440, 380);
  b += `<rect x="760" y="120" width="400" height="300" rx="24" fill="#9fd4ff" stroke="#9a6a52" stroke-width="22"/><path d="M960 120 V420 M760 270 H1160" stroke="#9a6a52" stroke-width="14"/>`;
  const plant = (x, y, s) => `<g transform="translate(${x},${y}) scale(${s})"><path d="M0 0 Q-90 -120 -40 -230 Q-10 -120 0 0 M0 0 Q40 -160 120 -210 Q60 -100 0 0 M0 0 Q-150 -40 -170 -130 Q-70 -80 0 0 M0 0 Q140 -50 170 -120 Q90 -40 0 0" fill="#4fae5c"/><path d="M-60 0 H60 L44 110 H-44 Z" fill="#e38b5a"/></g>`;
  b += plant(160, 860, 1.4) + plant(1780, 880, 1.5);
  b += `<rect y="780" width="1920" height="300" fill="#7a5878"/><rect y="780" width="1920" height="16" fill="#5e4060"/>`;
  b += `<rect x="560" y="860" width="800" height="120" rx="30" fill="#b77c58"/><rect x="600" y="980" width="40" height="100" fill="#8a5a3a"/><rect x="1280" y="980" width="40" height="100" fill="#8a5a3a"/>`;
  b += `<g transform="translate(1250,180)"><path d="M-60 0 H60 L90 110 H-90 Z" fill="#ffd27a"/><rect x="-6" y="110" width="12" height="80" fill="#8a5a3a"/></g>`;
  return svg(1920, 1080, `<g filter="url(#b)">${b}</g><rect width="1920" height="1080" fill="url(#vg)"/>`,
    lg('wall', '#8a72c8', '#5b4796') + rg('warm', [[0, '#ffcf8a', 0.45], [1, '#ffcf8a', 0]]) + blur('b', 6) + rg('vg', [[0.55, '#24184a', 0], [1, '#24184a', dark ? 0.6 : 0.4]]));
}
function bgPlay() {
  let b = `<rect width="1920" height="1080" fill="#4a3d86"/>`;
  for (let y = 0; y < 1080; y += 90) b += `<rect y="${y}" width="1920" height="4" fill="#3f3376"/>`;
  b += `<ellipse cx="960" cy="560" rx="760" ry="430" fill="#3a2f70"/>`;
  b += `<ellipse cx="960" cy="560" rx="720" ry="400" fill="url(#rug)" stroke="#7a6cc8" stroke-width="10"/>`;
  b += `<ellipse cx="960" cy="560" rx="560" ry="300" fill="none" stroke="#8a7ee0" stroke-width="6" stroke-dasharray="26 22" opacity="0.6"/>`;
  b += `<ellipse cx="960" cy="560" rx="180" ry="100" fill="#4a3d90" opacity="0.6"/>`;
  // furniture around edges (top-down blobs)
  const box = (x, y, w, h, c) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="18" fill="${c}"/>`;
  b += box(40, 30, 420, 120, '#5c4a9a') + box(70, 50, 80, 80, '#7d5f9e') + box(170, 50, 80, 80, '#62609e') + box(270, 50, 80, 80, '#806aa0');
  b += box(1460, 30, 420, 120, '#5c4a9a') + box(1500, 50, 120, 80, '#5f7a8e') + box(1650, 50, 180, 80, '#6e5aa8');
  b += box(30, 860, 300, 190, '#6a5aa8') + box(60, 890, 110, 70, '#8c7ad0') + box(1640, 830, 250, 220, '#3a3060') + `<circle cx="1765" cy="940" r="70" fill="#2a2248"/><circle cx="1765" cy="940" r="34" fill="#5a4a9a"/>`;
  const plant = (x, y, s) => `<g transform="translate(${x},${y}) scale(${s})">${[0, 60, 120, 180, 240, 300].map((a) => `<ellipse cx="0" cy="-55" rx="28" ry="60" fill="#4fae5c" transform="rotate(${a})"/>`).join('')}<circle r="30" fill="#3d8f4a"/></g>`;
  b += plant(560, 90, 1) + plant(1360, 100, 0.9) + plant(1890, 520, 1.1) + plant(30, 520, 1.1) + plant(470, 1000, 0.9);
  b += `<g transform="translate(1520,420) rotate(18)"><rect x="-60" y="-34" width="120" height="68" rx="34" fill="#2e2850"/><circle cx="-30" cy="0" r="10" fill="#8a7ee0"/><circle cx="30" cy="-8" r="7" fill="#ff8a9a"/><circle cx="42" cy="8" r="7" fill="#7fe38a"/></g>`;
  return svg(1920, 1080, `<g filter="url(#b)">${b}</g><rect width="1920" height="1080" fill="url(#vg)"/>`,
    rg('rug', [[0, '#6b5cb8'], [1, '#55479e']]) + blur('b', 3) + rg('vg', [[0.55, '#140e30', 0], [1, '#140e30', 0.6]]));
}
function bgWin() {
  let b = `<rect width="1920" height="1080" fill="url(#g)"/>`;
  let crowd = '';
  for (let i = 0; i < 16; i++) {
    const x = 40 + i * 122 + ((i * 37) % 30), y = 900 + ((i * 53) % 90), s = 1 + ((i * 17) % 5) / 10;
    if (x > 640 && x < 1280 && y < 960) continue;
    const ear = i % 3 === 0 ? `<path d="M-50 -70 L-60 -140 L-10 -95 Z M50 -70 L60 -140 L10 -95 Z"/>` : i % 3 === 1 ? `<circle cx="-55" cy="-85" r="28"/><circle cx="55" cy="-85" r="28"/>` : `<ellipse cx="-30" cy="-140" rx="18" ry="50"/><ellipse cx="30" cy="-140" rx="18" ry="50"/>`;
    crowd += `<g transform="translate(${x},${y}) scale(${s})" fill="#6a3f8f">${ear}<ellipse cx="0" cy="-40" rx="78" ry="70"/><rect x="-70" y="0" width="140" height="200" rx="60"/><rect x="${i % 2 ? -110 : 70}" y="-160" width="38" height="150" rx="19" transform="rotate(${i % 2 ? -15 : 15})"/></g>`;
  }
  return svg(1920, 1080, b + `<g opacity="0.9" filter="url(#b)">${crowd}</g>`, rg('g', [[0, '#fff3b8'], [0.45, '#ffc65a'], [1, '#e8744a']]).replace('r="0.5"', 'r="0.75"') + blur('b', 4));
}
add(ONLINE_TEX + 'bg_home.png', bgHome(), { use: 'Nền màn hình chính (phố trời xanh, mờ nhẹ)' });
add(ONLINE_TEX + 'bg_lobby.png', room(false), { use: 'Nền phòng chờ (phòng ấm tím, mờ)' });
add(GP_TEX + 'bg_play_room.png', bgPlay(), { use: 'Nền trong game: sàn tím nhìn từ trên, thảm tròn' });
add(RESULT_TEX + 'bg_win.png', bgWin(), { use: 'Nền màn hình thắng: nắng vàng + đám đông bóng tím' });

module.exports = { out };
