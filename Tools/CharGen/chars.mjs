// Bộ 15 nhân vật của Bằng Á, vẽ theo đúng nét của mockup đã duyệt (mockups/effects.html, hàm charSVG).
// Mỗi nhân vật có 2 hình: mặt thường và mặt hét "Á". Tay vẽ riêng (char_hand.png) và tô theo màu HandColor.
// Khung hình: viewBox -80 -100 160 160 (nhân vật cỡ S = 120 đơn vị, tâm ở (0,0)), xuất PNG 320×320.
export const INK = '#241d38';

export const CHARACTERS = [
  { id: 'boy',     name: 'Bi',       type: 'boy',     c: '#8FD3FF', h: '#FFE1C6', pat: 'stripes' },
  { id: 'bunny',   name: 'Thỏ',      type: 'bunny',   c: '#FFB3C7', h: '#FFF6F8', pat: 'dots' },
  { id: 'fox',     name: 'Cáo',      type: 'fox',     c: '#B5F2B0', h: '#FFB27A', pat: 'stripes' },
  { id: 'duck',    name: 'Vịt',      type: 'duck',    c: '#FFD59E', h: '#FFE873', pat: 'sailor' },
  { id: 'cat',     name: 'Mèo',      type: 'cat',     c: '#CDB8FF', h: '#DCD5EE', pat: 'bell' },
  { id: 'bear',    name: 'Gấu',      type: 'bear',    c: '#FFF29E', h: '#D9A77C', pat: 'scarf' },
  { id: 'panda',   name: 'Gấu Trúc', type: 'panda',   c: '#9EE7E0', h: '#FFFFFF', pat: 'bow' },
  { id: 'pig',     name: 'Heo',      type: 'pig',     c: '#A8C8FF', h: '#FFC4D0', pat: 'overall' },
  { id: 'frog',    name: 'Ếch',      type: 'frog',    c: '#FFC9A8', h: '#9BE08F', pat: 'dots' },
  { id: 'dog',     name: 'Cún',      type: 'dog',     c: '#FFA8A8', h: '#F2D3A8', pat: 'scarf' },
  { id: 'mouse',   name: 'Chuột',    type: 'mouse',   c: '#D7F7A0', h: '#CBD0DC', pat: 'stripes' },
  { id: 'penguin', name: 'Cánh Cụt', type: 'penguin', c: '#FF9FD6', h: '#4A5677', pat: 'bow' },
  { id: 'monkey',  name: 'Khỉ',      type: 'monkey',  c: '#FFCF8A', h: '#B07A55', pat: 'overall' },
  { id: 'tiger',   name: 'Hổ',       type: 'tiger',   c: '#E2C8FF', h: '#FFB347', pat: 'bell' },
  { id: 'girl',    name: 'Na',       type: 'girl',    c: '#FF8FAB', h: '#FFE1C6', pat: 'sailor' },
];

/* ---------- màu ---------- */
function rgb(hex) { const n = parseInt(hex.slice(1), 16); return [n >> 16, (n >> 8) & 255, n & 255]; }
export function shade(hex, f) { const [r, g, b] = rgb(hex); return `rgb(${Math.round(r * f)},${Math.round(g * f)},${Math.round(b * f)})`; }
export function tint(hex, f) { const ch = v => Math.round(v + (255 - v) * f); const [r, g, b] = rgb(hex); return `rgb(${ch(r)},${ch(g)},${ch(b)})`; }

/** Màu tay: màu da/lông, riêng gấu trúc và cánh cụt lấy màu đậm cho dễ thấy. */
export function handColor(p) {
  if (p.type === 'panda') return '#3A3A48';
  if (p.type === 'penguin') return '#4A5677';
  if (p.type === 'frog') return '#9BE08F';
  return p.h;
}

export function charSVG(p, yell, uid = p.id + (yell ? 'y' : 'n')) {
  const s = `stroke="${INK}" stroke-width="5" stroke-linejoin="round"`;
  const s3 = `stroke="${INK}" stroke-width="3.5" stroke-linejoin="round" stroke-linecap="round"`;
  const H = p.h, Hd = shade(p.h, .8), C = p.c, Cd = shade(p.c, .82);
  const hg = `hg${uid}`, bg = `bg${uid}`, cp = `cp${uid}`, hc = `hc${uid}`;
  let back = '', face = '', top = '', muzzle = '', shirtDeco = '', front = '';
  let beak = false, eyesUp = 0, headFill = `url(#${hg})`;

  switch (p.type) {
    case 'boy':
      back = `<path d="M-33 -6 C-40 -30 -30 -46 -6 -48 C20 -50 38 -34 33 -6 Z" fill="#6B4234" ${s}/>`;
      top = `<path d="M-34 -10 C-36 -38 -14 -48 4 -46 C24 -44 38 -30 34 -10 C30 -20 22 -24 14 -20 C10 -28 0 -30 -6 -22 C-14 -28 -26 -24 -34 -10Z" fill="#7A4C3B" ${s}/>
             <path d="M-20 -36 C-14 -42 -4 -44 4 -42" fill="none" stroke="#A26B55" stroke-width="4" stroke-linecap="round"/>
             <path d="M4 -46 C0 -60 16 -62 13 -52" fill="none" ${s3}/>`;
      break;
    case 'girl':
      back = `<circle cx="-36" cy="-6" r="13" fill="#3B2A35" ${s}/><circle cx="36" cy="-6" r="13" fill="#3B2A35" ${s}/>
              <path d="M-33 -4 C-40 -30 -30 -46 -6 -48 C20 -50 38 -34 33 -4 Z" fill="#3B2A35" ${s}/>`;
      top = `<path d="M-34 -8 C-36 -38 -14 -48 2 -46 C22 -46 38 -32 34 -8 C30 -24 16 -30 4 -26 C-8 -32 -26 -26 -34 -8Z" fill="#4A3542" ${s}/>
             <path d="M-18 -38 C-12 -42 -4 -44 4 -43" fill="none" stroke="#6E5263" stroke-width="4" stroke-linecap="round"/>
             <g transform="translate(20 -40) rotate(18)"><path d="M0 0 L-11 -8 L-11 8Z M0 0 L11 -8 L11 8Z" fill="#FF5A8A" ${s3}/><circle r="4" fill="#FFB3C7" ${s3}/></g>`;
      break;
    case 'bunny':
      back = `<g transform="rotate(-14 -14 -40)"><ellipse cx="-14" cy="-58" rx="11" ry="27" fill="${H}" ${s}/><ellipse cx="-14" cy="-58" rx="5" ry="18" fill="#FFB3C7"/></g>
              <g transform="rotate(10 14 -40)"><ellipse cx="14" cy="-58" rx="11" ry="27" fill="${H}" ${s}/><ellipse cx="14" cy="-58" rx="5" ry="18" fill="#FFB3C7"/></g>`;
      top = `<g transform="translate(-20 -36) rotate(-20)"><path d="M0 0 L-12 -8 L-12 8Z M0 0 L12 -8 L12 8Z" fill="#FFE14D" ${s3}/><circle r="4" fill="#FFB800" ${s3}/></g>`;
      muzzle = `<path d="M-3 4 L3 4 L0 7.5Z" fill="#FF8FAB" ${s3}/>`;
      break;
    case 'fox':
      back = `<polygon points="-34,-18 -40,-62 -6,-40" fill="${H}" ${s}/><polygon points="34,-18 40,-62 6,-40" fill="${H}" ${s}/>
              <polygon points="-31,-28 -36,-54 -16,-40" fill="#FFF1E0"/><polygon points="31,-28 36,-54 16,-40" fill="#FFF1E0"/>
              <polygon points="-39,-52 -40,-62 -32,-56" fill="#5B3A2E"/><polygon points="39,-52 40,-62 32,-56" fill="#5B3A2E"/>`;
      face = `<path d="M-32 0 Q-18 -2 -8 8 Q0 4 8 8 Q18 -2 32 0 Q28 22 0 26 Q-28 22 -32 0Z" fill="#FFF6EC"/>`;
      top = `<path d="M-6 -40 L0 -32 L6 -40" fill="none" stroke="${Hd}" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"/>`;
      muzzle = `<ellipse cx="0" cy="4" rx="4.5" ry="3.2" fill="${INK}"/>`;
      break;
    case 'duck':
      top = `<path d="M-2 -40 C-8 -56 6 -60 4 -50 C10 -58 18 -50 8 -42" fill="${H}" ${s}/>`;
      beak = true;
      break;
    case 'cat':
      back = `<polygon points="-34,-16 -38,-58 -6,-38" fill="${H}" ${s}/><polygon points="34,-16 38,-58 6,-38" fill="${H}" ${s}/>
              <polygon points="-30,-24 -33,-48 -14,-36" fill="#FFB3C7"/><polygon points="30,-24 33,-48 14,-36" fill="#FFB3C7"/>`;
      top = `<g stroke="${Hd}" stroke-width="4" stroke-linecap="round"><line x1="0" y1="-40" x2="0" y2="-30"/><line x1="-8" y1="-39" x2="-6" y2="-31"/><line x1="8" y1="-39" x2="6" y2="-31"/></g>
             <g stroke="${INK}" stroke-width="2.2" stroke-linecap="round" opacity=".8"><line x1="-20" y1="6" x2="-36" y2="3"/><line x1="-20" y1="10" x2="-36" y2="12"/><line x1="20" y1="6" x2="36" y2="3"/><line x1="20" y1="10" x2="36" y2="12"/></g>`;
      muzzle = `<path d="M-3.5 3 L3.5 3 L0 6.5Z" fill="#FF8FAB" ${s3}/>`;
      break;
    case 'bear':
      back = `<circle cx="-27" cy="-34" r="13" fill="${H}" ${s}/><circle cx="27" cy="-34" r="13" fill="${H}" ${s}/>
              <circle cx="-27" cy="-34" r="6" fill="#F3D3B5"/><circle cx="27" cy="-34" r="6" fill="#F3D3B5"/>`;
      face = `<ellipse cx="0" cy="9" rx="15" ry="11" fill="#F6DCC2" ${s3}/>`;
      muzzle = `<ellipse cx="0" cy="4" rx="5" ry="3.5" fill="${INK}"/>`;
      top = `<path d="M12 -38 q6 -10 14 -6 q-4 8 -14 6z" fill="#7ED6A0" ${s3}/>`;
      break;
    case 'panda':
      back = `<circle cx="-27" cy="-33" r="12" fill="#3A3A48" ${s}/><circle cx="27" cy="-33" r="12" fill="#3A3A48" ${s}/>`;
      face = `<ellipse cx="-13" cy="-5" rx="10" ry="12" transform="rotate(25 -13 -5)" fill="#3A3A48"/>
              <ellipse cx="13" cy="-5" rx="10" ry="12" transform="rotate(-25 13 -5)" fill="#3A3A48"/>`;
      muzzle = `<ellipse cx="0" cy="4" rx="5" ry="3.5" fill="${INK}"/>`;
      top = `<path d="M-4 -40 q4 -12 10 -4" fill="none" stroke="#7ED6A0" stroke-width="4" stroke-linecap="round"/><ellipse cx="8" cy="-44" rx="6" ry="3" transform="rotate(-30 8 -44)" fill="#7ED6A0" ${s3}/>`;
      break;
    case 'pig':
      back = `<path d="M-30 -22 L-36 -50 L-12 -36Z" fill="${H}" ${s}/><path d="M30 -22 L36 -50 L12 -36Z" fill="${H}" ${s}/>`;
      muzzle = `<ellipse cx="0" cy="8" rx="12" ry="8.5" fill="#FF9DB5" ${s3}/><ellipse cx="-4" cy="8" rx="2" ry="3" fill="${INK}"/><ellipse cx="4" cy="8" rx="2" ry="3" fill="${INK}"/>`;
      top = `<path d="M-30 -24 q-8 2 -10 10" fill="none" stroke="${Hd}" stroke-width="3" stroke-linecap="round"/>`;
      break;
    case 'frog':
      back = `<circle cx="-18" cy="-32" r="14" fill="${H}" ${s}/><circle cx="18" cy="-32" r="14" fill="${H}" ${s}/>
              <circle cx="-18" cy="-33" r="8" fill="#fff"/><circle cx="18" cy="-33" r="8" fill="#fff"/>`;
      face = `<path d="M-26 12 Q0 26 26 12" fill="none" stroke="${shade(H, .75)}" stroke-width="3" stroke-linecap="round"/>`;
      top = `<circle cx="-16" cy="-34" r="4.2" fill="${INK}"/><circle cx="20" cy="-34" r="4.2" fill="${INK}"/><circle cx="-14.5" cy="-35.5" r="1.6" fill="#fff"/><circle cx="21.5" cy="-35.5" r="1.6" fill="#fff"/>`;
      eyesUp = 4;
      break;
    case 'dog':
      back = `<path d="M-28 -32 C-46 -34 -50 -4 -40 8 C-34 0 -30 -14 -24 -20Z" fill="#B07A55" ${s}/>
              <path d="M28 -32 C46 -34 50 -4 40 8 C34 0 30 -14 24 -20Z" fill="#B07A55" ${s}/>`;
      face = `<ellipse cx="13" cy="-7" rx="10" ry="11" fill="#FFF1E0" opacity=".9"/><ellipse cx="0" cy="10" rx="13" ry="9" fill="#FFF6EC" ${s3}/>`;
      muzzle = `<ellipse cx="0" cy="4" rx="5.5" ry="4" fill="${INK}"/>`;
      break;
    case 'mouse':
      back = `<circle cx="-29" cy="-30" r="17" fill="${H}" ${s}/><circle cx="29" cy="-30" r="17" fill="${H}" ${s}/>
              <circle cx="-29" cy="-30" r="10" fill="#FFB3C7"/><circle cx="29" cy="-30" r="10" fill="#FFB3C7"/>`;
      muzzle = `<circle cx="0" cy="4" r="4" fill="#FF8FAB" ${s3}/>`;
      top = `<g stroke="${INK}" stroke-width="2.2" stroke-linecap="round" opacity=".8"><line x1="-14" y1="8" x2="-32" y2="4"/><line x1="-14" y1="11" x2="-32" y2="13"/><line x1="14" y1="8" x2="32" y2="4"/><line x1="14" y1="11" x2="32" y2="13"/></g>`;
      break;
    case 'penguin':
      face = `<path d="M-28 4 C-30 -20 -14 -24 0 -12 C14 -24 30 -20 28 4 C24 24 -24 24 -28 4Z" fill="#FFFFFF"/>`;
      top = `<path d="M-8 -40 q8 -10 16 0" fill="none" stroke="#7D8AB0" stroke-width="4" stroke-linecap="round"/>`;
      beak = true;
      break;
    case 'monkey':
      back = `<circle cx="-34" cy="-6" r="11" fill="${H}" ${s}/><circle cx="34" cy="-6" r="11" fill="${H}" ${s}/>
              <circle cx="-34" cy="-6" r="5.5" fill="#F6DCC2"/><circle cx="34" cy="-6" r="5.5" fill="#F6DCC2"/>`;
      face = `<path d="M-26 -2 C-26 -22 -8 -22 0 -12 C8 -22 26 -22 26 -2 C30 22 -30 22 -26 -2Z" fill="#F6DCC2" ${s3}/>`;
      muzzle = `<ellipse cx="-3" cy="5" rx="1.6" ry="2" fill="${INK}"/><ellipse cx="3" cy="5" rx="1.6" ry="2" fill="${INK}"/>`;
      top = `<path d="M-4 -40 C-6 -50 6 -52 4 -44" fill="none" ${s3}/>`;
      break;
    case 'tiger':
      back = `<circle cx="-27" cy="-32" r="12" fill="${H}" ${s}/><circle cx="27" cy="-32" r="12" fill="${H}" ${s}/>
              <circle cx="-27" cy="-32" r="6" fill="#FFF1E0"/><circle cx="27" cy="-32" r="6" fill="#FFF1E0"/>`;
      face = `<ellipse cx="0" cy="10" rx="16" ry="11" fill="#FFF6EC"/>`;
      top = `<g fill="${INK}" opacity=".85"><path d="M-6 -41 L0 -30 L6 -41Z"/><path d="M-34 -12 L-22 -8 L-34 -4Z"/><path d="M34 -12 L22 -8 L34 -4Z"/><path d="M-33 4 L-23 6 L-32 10Z"/><path d="M33 4 L23 6 L32 10Z"/></g>`;
      muzzle = `<path d="M-4 3 L4 3 L0 7Z" fill="#FF8FAB" ${s3}/>`;
      break;
  }
  const isCat = p.type === 'cat' || p.type === 'tiger';

  // ---------- áo ----------
  if (p.pat === 'stripes') shirtDeco = `<g clip-path="url(#${cp})" stroke="#fff" stroke-width="4" opacity=".75"><line x1="-40" y1="26" x2="40" y2="26"/><line x1="-40" y1="36" x2="40" y2="36"/><line x1="-40" y1="46" x2="40" y2="46"/></g>`;
  if (p.pat === 'dots') shirtDeco = `<g clip-path="url(#${cp})" fill="#fff" opacity=".85">${[[-18, 30], [0, 40], [18, 30], [-10, 48], [12, 48], [-24, 42], [24, 42]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="3"/>`).join('')}</g>`;
  if (p.pat === 'sailor') shirtDeco = `<path d="M-22 14 L0 34 L22 14 L18 30 L0 44 L-18 30Z" fill="#fff" ${s3}/><path d="M-5 34 L0 46 L5 34Z" fill="#FF5A6A" ${s3}/>`;
  if (p.pat === 'bell') shirtDeco = `<path d="M-22 20 Q0 30 22 20" fill="none" stroke="#FF5A6A" stroke-width="6" stroke-linecap="round"/><circle cx="0" cy="30" r="6" fill="#FFD23F" ${s3}/><line x1="0" y1="31" x2="0" y2="35" stroke="${INK}" stroke-width="2"/>`;
  if (p.pat === 'scarf') shirtDeco = `<path d="M-26 18 Q0 32 26 18 L24 26 Q0 40 -24 26Z" fill="#FF8FA3" ${s3}/><path d="M12 28 L18 46 L8 44Z" fill="#FF8FA3" ${s3}/>`;
  if (p.pat === 'bow') shirtDeco = `<path d="M0 24 L-13 16 L-13 32Z M0 24 L13 16 L13 32Z" fill="#FF5A6A" ${s3}/><circle cx="0" cy="24" r="4" fill="#FFD23F" ${s3}/>`;
  if (p.pat === 'overall') shirtDeco = `<g clip-path="url(#${cp})"><rect x="-30" y="34" width="60" height="24" fill="#5B8DEF"/><rect x="-16" y="14" width="6" height="24" fill="#5B8DEF"/><rect x="10" y="14" width="6" height="24" fill="#5B8DEF"/></g><circle cx="-13" cy="34" r="2.6" fill="#FFD23F" ${s3}/><circle cx="13" cy="34" r="2.6" fill="#FFD23F" ${s3}/>`;

  const ey = -5 - eyesUp;
  const eyesN = `
        <path d="M-17 ${ey - 11} Q-12 ${ey - 14} -7 ${ey - 11}" fill="none" stroke="${INK}" stroke-width="2.6" stroke-linecap="round"/>
        <path d="M17 ${ey - 11} Q12 ${ey - 14} 7 ${ey - 11}" fill="none" stroke="${INK}" stroke-width="2.6" stroke-linecap="round"/>
        <ellipse cx="-12" cy="${ey}" rx="6" ry="7.5" fill="${INK}"/><ellipse cx="12" cy="${ey}" rx="6" ry="7.5" fill="${INK}"/>
        <circle cx="-9.8" cy="${ey - 3}" r="2.7" fill="#fff"/><circle cx="14.2" cy="${ey - 3}" r="2.7" fill="#fff"/>
        <circle cx="-13.5" cy="${ey + 3}" r="1.2" fill="#fff"/><circle cx="10.5" cy="${ey + 3}" r="1.2" fill="#fff"/>`;
  // mắt trên nền tối (gấu trúc) cần viền sáng để còn thấy
  const eyeRing = p.type === 'panda' ? `<ellipse cx="-12" cy="${ey}" rx="7.5" ry="9" fill="#fff"/><ellipse cx="12" cy="${ey}" rx="7.5" ry="9" fill="#fff"/>` : '';
  const yellCol = p.type === 'panda' ? '#fff' : INK;
  const eyesY = `
      <g fill="none" stroke="${yellCol}" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round">
        <path d="M-19 ${ey - 6} L-9 ${ey} L-19 ${ey + 6}"/><path d="M19 ${ey - 6} L9 ${ey} L19 ${ey + 6}"/>
        <path d="M-18 ${ey - 14} L-8 ${ey - 11}" stroke-width="3"/><path d="M18 ${ey - 14} L8 ${ey - 11}" stroke-width="3"/>
      </g>
      <path d="M29 -26 q4 6 0 9 q-4 -3 0 -9z" fill="#9EE7FF" stroke="${INK}" stroke-width="2.5"/>`;

  let mouthN, mouthO;
  if (beak) {
    mouthN = `<ellipse cx="0" cy="9" rx="14" ry="7" fill="#FF9F43" ${s3}/><circle cx="-4" cy="7" r="1.4" fill="${INK}"/><circle cx="4" cy="7" r="1.4" fill="${INK}"/>`;
    mouthO = `<ellipse cx="0" cy="13" rx="10" ry="9" fill="#5a1f2e" ${s3}/><ellipse cx="0" cy="4" rx="14" ry="5.5" fill="#FF9F43" ${s3}/><ellipse cx="0" cy="23" rx="11" ry="4" fill="#FF9F43" ${s3}/>`;
  } else if (p.type === 'pig') {
    mouthN = `<path d="M-6 19 Q0 24 6 19" fill="none" ${s3}/>`;
    mouthO = `<path d="M-8 17 Q0 14 8 17 Q9 30 0 31 Q-9 30 -8 17Z" fill="#5a1f2e" ${s3}/>`;
  } else if (p.type === 'frog') {
    mouthN = `<path d="M-16 6 Q0 18 16 6" fill="none" ${s3}/>`;
    mouthO = `<path d="M-16 4 Q0 0 16 4 Q14 26 0 27 Q-14 26 -16 4Z" fill="#5a1f2e" ${s3}/><ellipse cx="0" cy="21" rx="7" ry="4" fill="#FF6B81"/>`;
  } else {
    mouthN = isCat ? `<path d="M-7 8 Q-3.5 13 0 8 Q3.5 13 7 8" fill="none" ${s3}/>` : `<path d="M-6 9 Q0 15 6 9" fill="none" ${s3}/>`;
    mouthO = `<path d="M-9 8 Q0 4 9 8 Q10 24 0 25 Q-10 24 -9 8Z" fill="#5a1f2e" ${s3}/><ellipse cx="0" cy="20" rx="5" ry="3.5" fill="#FF6B81"/>`;
  }

  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-80 -100 160 160" width="320" height="320">
    <defs>
      <radialGradient id="${hg}" cx="38%" cy="30%" r="75%"><stop offset="0" stop-color="${tint(H, .45)}"/><stop offset=".55" stop-color="${H}"/><stop offset="1" stop-color="${shade(H, .86)}"/></radialGradient>
      <radialGradient id="${bg}" cx="40%" cy="20%" r="80%"><stop offset="0" stop-color="${tint(C, .35)}"/><stop offset=".6" stop-color="${C}"/><stop offset="1" stop-color="${Cd}"/></radialGradient>
      <clipPath id="${cp}"><ellipse cx="0" cy="34" rx="29" ry="19"/></clipPath>
    </defs>
    <ellipse cx="0" cy="34" rx="31" ry="20" fill="url(#${bg})" ${s}/>
    ${shirtDeco}
    <g transform="translate(0 -6)">
      ${back}
      <circle r="35" fill="${headFill}" ${s}/>
      ${face}
      <path d="M-24 -18 A28 28 0 0 1 -8 -29" fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" opacity=".6"/>
      ${top}
      ${yell ? eyesY : eyeRing + eyesN}
      <ellipse cx="-22" cy="5" rx="6.5" ry="4" fill="#FF8FAB" opacity=".7"/><ellipse cx="22" cy="5" rx="6.5" ry="4" fill="#FF8FAB" opacity=".7"/>
      ${muzzle}
      ${yell ? mouthO : mouthN}
      ${front}
    </g>
  </svg>`;
}
