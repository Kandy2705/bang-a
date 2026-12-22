// Character generator: chibi animals, thick outline, 3 poses + avatar.
const OL = '#3a2530';
const SW = 8;
const st = (w = SW) => `stroke="${OL}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;

const C = {
  fox:     { fur: '#f5893a', light: '#fff4e6', inner: '#ffd2b0', paw: '#f5893a', ears: 'pointed', muzzle: 'foxmask', tail: 'fox', shirt: '#f5893a' },
  cat:     { fur: '#fffaf4', light: '#ffffff', inner: '#ffbfcc', paw: '#fffaf4', ears: 'pointed', muzzle: 'none', tail: 'thin', shirt: '#ffd36b', whisk: true },
  penguin: { fur: '#33406e', light: '#ffffff', inner: '#33406e', paw: '#33406e', ears: 'none', muzzle: 'penguin', beak: '#ffb238', tail: 'none', shirt: '#4a8ff0', belly: '#ffffff', feet: '#ffb238' },
  bear:    { fur: '#b06c3d', light: '#efcb9f', inner: '#efcb9f', paw: '#b06c3d', ears: 'round', muzzle: 'snout', tail: 'none', shirt: '#8a5a3a', belly: '#efcb9f' },
  bunny:   { fur: '#fff3f6', light: '#ffffff', inner: '#ffb3c6', paw: '#fff3f6', ears: 'bunny', muzzle: 'none', tail: 'puff', shirt: '#ff9fc0' },
  dog:     { fur: '#f2b25e', light: '#fff3df', inner: '#9a5a30', paw: '#f2b25e', ears: 'floppy', earCol: '#9a5a30', muzzle: 'snout', tail: 'wag', shirt: '#e8913a', belly: '#fff3df' },
  duck:    { fur: '#ffd84a', light: '#fff2a8', inner: '#ffd84a', paw: '#ffd84a', ears: 'tuft', muzzle: 'bill', beak: '#ff9a2e', tail: 'none', shirt: '#ffc928', feet: '#ff9a2e' },
  panda:   { fur: '#ffffff', light: '#ffffff', inner: '#3a3540', paw: '#3a3540', ears: 'round', earCol: '#3a3540', muzzle: 'panda', tail: 'none', shirt: '#5bc9a0', limbs: '#3a3540' },
  pig:     { fur: '#ffb6c4', light: '#ffd3dc', inner: '#ff8fa6', paw: '#ffb6c4', ears: 'pig', muzzle: 'pig', tail: 'curl', shirt: '#ff8fa6' },
  frog:    { fur: '#7fd36a', light: '#e4f7b0', inner: '#7fd36a', paw: '#7fd36a', ears: 'frog', muzzle: 'none', tail: 'none', shirt: '#5cbf4a', belly: '#e4f7b0' },
  mouse:   { fur: '#bdb7cf', light: '#f2eff8', inner: '#ffb3c6', paw: '#bdb7cf', ears: 'mouse', muzzle: 'none', tail: 'mouse', shirt: '#9d95b8', belly: '#f2eff8' },
  monkey:  { fur: '#9c6340', light: '#f4d2a8', inner: '#f4d2a8', paw: '#f4d2a8', ears: 'side', muzzle: 'monkey', tail: 'monkey', shirt: '#9c6340', belly: '#f4d2a8' },
  tiger:   { fur: '#ffa53a', light: '#fff4e6', inner: '#ffd2b0', paw: '#ffa53a', ears: 'roundpt', muzzle: 'snout', tail: 'tiger', shirt: '#ff8a1f', stripes: true, belly: '#fff4e6' },
  boy:     { fur: '#ffd6b3', light: '#ffd6b3', inner: '#f5b58f', paw: '#ffd6b3', ears: 'human', hair: '#4a3328', hairStyle: 'boy', muzzle: 'none', tail: 'none', shirt: '#4f9dff', body: '#4f9dff', feet: '#3a5a9a' },
  girl:    { fur: '#ffd6b3', light: '#ffd6b3', inner: '#f5b58f', paw: '#ffd6b3', ears: 'human', hair: '#7a4330', hairStyle: 'girl', muzzle: 'none', tail: 'none', shirt: '#ff86b4', body: '#ff86b4', feet: '#c2557f' },
};
// Same order as GameplayConfig.Characters / NetMsg.CharacterNames
const ORDER = ['boy', 'bunny', 'fox', 'duck', 'cat', 'bear', 'panda', 'pig', 'frog', 'dog', 'mouse', 'penguin', 'monkey', 'tiger', 'girl'];

const HX = 200, HY = 168, HRX = 106, HRY = 96;

function ears(c) {
  const f = c.earCol || c.fur, inn = c.inner;
  const mirror = (s) => `${s}<g transform="translate(400,0) scale(-1,1)">${s}</g>`;
  switch (c.ears) {
    case 'pointed': return mirror(`<path d="M104 118 Q96 52 112 26 Q150 52 176 86 Z" fill="${f}" ${st()}/><path d="M118 102 Q114 64 120 48 Q144 66 158 88 Z" fill="${inn}"/>`);
    case 'roundpt': return mirror(`<path d="M106 116 Q98 58 128 46 Q160 50 172 88 Z" fill="${f}" ${st()}/><path d="M120 100 Q118 70 132 64 Q150 66 156 90 Z" fill="${inn}"/>`);
    case 'round': return mirror(`<circle cx="118" cy="88" r="34" fill="${f}" ${st()}/>${c.earCol ? '' : `<circle cx="120" cy="91" r="18" fill="${inn}"/>`}`);
    case 'mouse': return mirror(`<circle cx="104" cy="96" r="48" fill="${f}" ${st()}/><circle cx="106" cy="100" r="30" fill="${inn}"/>`);
    case 'bunny': return mirror(`<g transform="rotate(-14 160 100)"><ellipse cx="160" cy="44" rx="27" ry="64" fill="${f}" ${st()}/><ellipse cx="160" cy="50" rx="13" ry="46" fill="${inn}"/></g>`);
    case 'pig': return mirror(`<path d="M112 110 Q104 66 122 54 Q150 66 168 88 Z" fill="${f}" ${st()}/><path d="M122 98 Q120 76 128 70 Q146 78 154 90 Z" fill="${inn}"/>`);
    case 'side': return mirror(`<circle cx="92" cy="170" r="30" fill="${c.fur}" ${st()}/><circle cx="94" cy="170" r="16" fill="${inn}"/>`);
    case 'human': return mirror(`<ellipse cx="96" cy="176" rx="18" ry="22" fill="${c.fur}" ${st()}/>`);
    case 'frog': return mirror(`<circle cx="148" cy="96" r="40" fill="${c.fur}" ${st()}/>`);
    default: return '';
  }
}
function earsFront(c) { // floppy ears drawn over head
  if (c.ears !== 'floppy') return '';
  const e = `<path d="M118 100 Q78 104 74 160 Q74 206 102 214 Q122 204 130 160 Z" fill="${c.earCol}" ${st()}/>`;
  return e + `<g transform="translate(400,0) scale(-1,1)">${e}</g>`;
}
function headTop(c) {
  if (c.ears === 'tuft') return `<path d="M196 78 Q186 46 204 40 Q198 58 214 50 Q212 70 206 80" fill="${c.fur}" ${st(7)}/>`;
  return '';
}
function headFill(c) {
  let s = '';
  if (c.muzzle === 'foxmask') s += `<path d="M${HX - HRX + 6} ${HY + 8} Q${HX - 40} ${HY - 6} ${HX} ${HY + 22} Q${HX + 40} ${HY - 6} ${HX + HRX - 6} ${HY + 8} Q${HX + 80} ${HY + HRY - 4} ${HX} ${HY + HRY - 2} Q${HX - 80} ${HY + HRY - 4} ${HX - HRX + 6} ${HY + 8} Z" fill="${c.light}"/>`;
  if (c.muzzle === 'penguin') s += `<path d="M${HX} ${HY - 40} Q${HX - 30} ${HY - 76} ${HX - 68} ${HY - 50} Q${HX - 104} ${HY - 10} ${HX - 86} ${HY + 44} Q${HX - 50} ${HY + 92} ${HX} ${HY + 92} Q${HX + 50} ${HY + 92} ${HX + 86} ${HY + 44} Q${HX + 104} ${HY - 10} ${HX + 68} ${HY - 50} Q${HX + 30} ${HY - 76} ${HX} ${HY - 40} Z" fill="${c.light}"/>`;
  if (c.muzzle === 'monkey') s += `<path d="M${HX} ${HY - 20} Q${HX - 28} ${HY - 58} ${HX - 62} ${HY - 36} Q${HX - 94} ${HY - 4} ${HX - 78} ${HY + 44} Q${HX - 44} ${HY + 90} ${HX} ${HY + 90} Q${HX + 44} ${HY + 90} ${HX + 78} ${HY + 44} Q${HX + 94} ${HY - 4} ${HX + 62} ${HY - 36} Q${HX + 28} ${HY - 58} ${HX} ${HY - 20} Z" fill="${c.light}"/>`;
  if (c.muzzle === 'snout') s += `<ellipse cx="${HX}" cy="${HY + 44}" rx="50" ry="36" fill="${c.light}"/>`;
  if (c.muzzle === 'panda') s += `<ellipse cx="${HX - 42}" cy="${HY + 6}" rx="24" ry="30" transform="rotate(25 ${HX - 42} ${HY + 6})" fill="#3a3540"/><ellipse cx="${HX + 42}" cy="${HY + 6}" rx="24" ry="30" transform="rotate(-25 ${HX + 42} ${HY + 6})" fill="#3a3540"/>`;
  if (c.stripes) s += [[-1], [1]].map(([d]) => `<path d="M${HX + d * 104} ${HY - 10} q${-d * 26} 6 ${-d * 34} 14 M${HX + d * 100} ${HY + 22} q${-d * 22} 2 ${-d * 30} 8" fill="none" ${st(7)}/>`).join('') + `<path d="M${HX - 14} ${HY - 92} q14 22 28 0 M${HX} ${HY - 92} v18" fill="none" ${st(7)}/>`;
  if (c.ears === 'frog') s += `<ellipse cx="${HX}" cy="${HY + 52}" rx="62" ry="30" fill="${c.light}"/>`;
  return s;
}
function hair(c) {
  if (c.hairStyle === 'boy') return `<path d="M${HX - HRX - 4} ${HY + 6} Q${HX - 118} ${HY - 104} ${HX} ${HY - 104} Q${HX + 118} ${HY - 104} ${HX + HRX + 4} ${HY + 6} Q${HX + 92} ${HY - 34} ${HX + 60} ${HY - 40} L${HX + 48} ${HY - 20} L${HX + 26} ${HY - 44} L${HX + 2} ${HY - 22} L${HX - 22} ${HY - 46} L${HX - 44} ${HY - 22} L${HX - 62} ${HY - 42} Q${HX - 92} ${HY - 34} ${HX - HRX - 4} ${HY + 6} Z" fill="${c.hair}" ${st()}/><path d="M${HX - 6} ${HY - 104} q10 -26 30 -26 q-8 10 -6 24" fill="${c.hair}" ${st()}/>`;
  if (c.hairStyle === 'girl') return `<circle cx="${HX - 104}" cy="${HY - 58}" r="34" fill="${c.hair}" ${st()}/><circle cx="${HX + 104}" cy="${HY - 58}" r="34" fill="${c.hair}" ${st()}/><path d="M${HX - HRX - 6} ${HY + 30} Q${HX - 124} ${HY - 106} ${HX} ${HY - 104} Q${HX + 124} ${HY - 106} ${HX + HRX + 6} ${HY + 30} Q${HX + 96} ${HY - 30} ${HX + 40} ${HY - 50} Q${HX + 10} ${HY - 30} ${HX - 10} ${HY - 52} Q${HX - 40} ${HY - 26} ${HX - 70} ${HY - 44} Q${HX - 96} ${HY - 20} ${HX - HRX - 6} ${HY + 30} Z" fill="${c.hair}" ${st()}/><path d="M${HX + 60} ${HY - 98} l-22 -14 v28 z M${HX + 60} ${HY - 98} l22 -14 v28 z" fill="#ff5f9a" ${st(6)}/><circle cx="${HX + 60}" cy="${HY - 98}" r="7" fill="#ff5f9a" ${st(5)}/>`;
  return '';
}
function face(c, pose) {
  const ex = 40, ey = HY + 10;
  const dark = c.muzzle === 'panda';
  let s = '';
  // blush
  s += `<ellipse cx="${HX - 68}" cy="${ey + 30}" rx="17" ry="10" fill="#ff7f9e" opacity="${pose === 'shout' ? 0.75 : 0.55}"/><ellipse cx="${HX + 68}" cy="${ey + 30}" rx="17" ry="10" fill="#ff7f9e" opacity="${pose === 'shout' ? 0.75 : 0.55}"/>`;
  const fy = c.ears === 'frog' ? HY - 72 : ey; // frog eyes on the bumps
  const fx = c.ears === 'frog' ? 52 : ex;
  if (c.ears === 'frog') s += `<circle cx="${HX - fx}" cy="${fy}" r="22" fill="#fff"/><circle cx="${HX + fx}" cy="${fy}" r="22" fill="#fff"/>`;
  const ec = dark ? '#ffffff' : OL;
  if (pose === 'shout') {
    s += `<path d="M${HX - fx - 16} ${fy - 13} L${HX - fx + 10} ${fy} L${HX - fx - 16} ${fy + 13}" fill="none" stroke="${ec}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`;
    s += `<path d="M${HX + fx + 16} ${fy - 13} L${HX + fx - 10} ${fy} L${HX + fx + 16} ${fy + 13}" fill="none" stroke="${ec}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>`;
  } else {
    for (const d of [-1, 1]) {
      s += `<ellipse cx="${HX + d * fx}" cy="${fy}" rx="13" ry="17" fill="${dark ? '#1c1a22' : OL}" ${dark ? 'stroke="#fff" stroke-width="3"' : ''}/><circle cx="${HX + d * fx - 4}" cy="${fy - 7}" r="5.5" fill="#fff"/><circle cx="${HX + d * fx + 5}" cy="${fy + 6}" r="2.5" fill="#fff"/>`;
    }
    if (pose === 'gun') s += `<path d="M${HX - fx - 16} ${fy - 30} L${HX - fx + 12} ${fy - 22} M${HX + fx + 16} ${fy - 30} L${HX + fx - 12} ${fy - 22}" stroke="${ec}" stroke-width="7" stroke-linecap="round"/>`;
  }
  // nose / mouth
  const my = HY + 46;
  if (c.muzzle === 'bill') {
    s += pose === 'shout'
      ? `<path d="M${HX - 40} ${my - 12} Q${HX} ${my - 30} ${HX + 40} ${my - 12} Q${HX + 30} ${my} ${HX} ${my}Q${HX - 30} ${my} ${HX - 40} ${my - 12}Z" fill="${c.beak}" ${st(6)}/><path d="M${HX - 30} ${my + 4} Q${HX} ${my + 54} ${HX + 30} ${my + 4} Z" fill="#c9442f" ${st(6)}/><path d="M${HX - 30} ${my + 4} Q${HX} ${my + 54} ${HX + 30} ${my + 4} Z" fill="${c.beak}" ${st(6)} transform="translate(0,4) scale(1,0.55) translate(0,${my * 0.8})" opacity="0"/>`
      : `<path d="M${HX - 40} ${my - 10} Q${HX} ${my - 30} ${HX + 40} ${my - 10} Q${HX + 30} ${my + 14} ${HX} ${my + 14} Q${HX - 30} ${my + 14} ${HX - 40} ${my - 10} Z" fill="${c.beak}" ${st(6)}/><path d="M${HX - 30} ${my + 1} Q${HX} ${my + 8} ${HX + 30} ${my + 1}" fill="none" ${st(4)}/>`;
    return s;
  }
  if (c.muzzle === 'penguin') {
    s += pose === 'shout'
      ? `<path d="M${HX - 22} ${my - 18} L${HX + 22} ${my - 18} L${HX} ${my - 2} Z" fill="${c.beak}" ${st(6)}/><path d="M${HX - 26} ${my + 2} Q${HX} ${my + 50} ${HX + 26} ${my + 2} Z" fill="#c9442f" ${st(6)}/>`
      : `<path d="M${HX - 22} ${my - 16} Q${HX} ${my - 24} ${HX + 22} ${my - 16} L${HX} ${my + 8} Z" fill="${c.beak}" ${st(6)}/>`;
    return s;
  }
  if (c.muzzle === 'pig') s += `<ellipse cx="${HX}" cy="${my - 8}" rx="28" ry="19" fill="${c.inner}" ${st(6)}/><ellipse cx="${HX - 9}" cy="${my - 8}" rx="4" ry="6" fill="${OL}"/><ellipse cx="${HX + 9}" cy="${my - 8}" rx="4" ry="6" fill="${OL}"/>`;
  else if (c.ears !== 'human' && c.ears !== 'frog') s += `<path d="M${HX - 11} ${my - 18} Q${HX} ${my - 22} ${HX + 11} ${my - 18} Q${HX + 8} ${my - 8} ${HX} ${my - 6} Q${HX - 8} ${my - 8} ${HX - 11} ${my - 18} Z" fill="${OL}" ${st(4)}/>`;
  const mY = c.muzzle === 'pig' ? my + 18 : my;
  if (pose === 'sit') s += `<path d="M${HX - 16} ${mY - 2} Q${HX - 8} ${mY + 10} ${HX} ${mY - 2} Q${HX + 8} ${mY + 10} ${HX + 16} ${mY - 2}" fill="none" ${st(5)}/>`;
  if (pose === 'gun') s += `<path d="M${HX - 20} ${mY - 2} Q${HX} ${mY + 4} ${HX + 20} ${mY - 4} Q${HX + 12} ${mY + 24} ${HX - 2} ${mY + 22} Q${HX - 16} ${mY + 18} ${HX - 20} ${mY - 2} Z" fill="#c9442f" ${st(5)}/><path d="M${HX - 8} ${mY + 18} Q${HX + 2} ${mY + 10} ${HX + 10} ${mY + 18}" fill="#ff8a9a"/>`;
  if (pose === 'shout') s += `<path d="M${HX - 26} ${mY - 2} Q${HX} ${mY - 10} ${HX + 26} ${mY - 2} Q${HX + 30} ${mY + 44} ${HX} ${mY + 46} Q${HX - 30} ${mY + 44} ${HX - 26} ${mY - 2} Z" fill="#c9442f" ${st(6)}/><path d="M${HX - 16} ${mY + 38} Q${HX} ${mY + 22} ${HX + 16} ${mY + 38} Q${HX} ${mY + 46} ${HX - 16} ${mY + 38} Z" fill="#ff8a9a"/>`;
  if (c.whisk) s += `<path d="M${HX - 74} ${my - 6} l-26 -4 M${HX - 74} ${my + 4} l-24 6 M${HX + 74} ${my - 6} l26 -4 M${HX + 74} ${my + 4} l24 6" ${st(4)} fill="none"/>`;
  return s;
}
function tail(c) {
  const t = c.tail;
  if (t === 'fox') return `<path d="M250 340 Q330 350 342 280 Q352 222 312 206 Q330 250 300 282 Q280 300 246 300 Z" fill="${c.fur}" ${st()}/><path d="M312 206 Q352 222 342 262 Q330 252 324 236 Q318 220 312 206 Z" fill="${c.light}" ${st(6)}/>`;
  if (t === 'thin' || t === 'tiger') return `<path d="M252 340 Q318 352 322 300 Q324 268 302 258" fill="none" stroke="${OL}" stroke-width="30" stroke-linecap="round"/><path d="M252 340 Q318 352 322 300 Q324 268 302 258" fill="none" stroke="${c.fur}" stroke-width="16" stroke-linecap="round"/>` + (t === 'tiger' ? `<path d="M300 343 l10 -12 M318 318 l-14 -6 M318 290 l-14 2" ${st(6)}/>` : '');
  if (t === 'wag') return `<path d="M256 330 Q300 330 306 290" fill="none" stroke="${OL}" stroke-width="32" stroke-linecap="round"/><path d="M256 330 Q300 330 306 290" fill="none" stroke="${c.fur}" stroke-width="18" stroke-linecap="round"/>`;
  if (t === 'monkey') return `<path d="M254 344 Q330 350 330 290 Q330 250 300 254 Q280 260 290 280" fill="none" stroke="${OL}" stroke-width="28" stroke-linecap="round"/><path d="M254 344 Q330 350 330 290 Q330 250 300 254 Q280 260 290 280" fill="none" stroke="${c.fur}" stroke-width="14" stroke-linecap="round"/>`;
  if (t === 'mouse') return `<path d="M254 348 Q326 356 320 300 Q316 270 296 280" fill="none" stroke="${OL}" stroke-width="18" stroke-linecap="round"/><path d="M254 348 Q326 356 320 300 Q316 270 296 280" fill="none" stroke="#ffb3c6" stroke-width="7" stroke-linecap="round"/>`;
  if (t === 'curl') return `<path d="M262 330 q26 -4 24 -20 q-2 -14 -14 -8 q-8 8 4 14 q14 4 22 -10" fill="none" ${st(7)}/>`;
  if (t === 'puff') return `<circle cx="268" cy="336" r="20" fill="${c.light}" ${st()}/>`;
  return '';
}
function body(c) {
  const b = c.body || c.fur;
  let s = `<path d="M200 248 Q272 248 278 316 Q282 366 200 368 Q118 366 122 316 Q128 248 200 248 Z" fill="${b}" ${st()}/>`;
  if (c.belly) s += `<ellipse cx="200" cy="322" rx="46" ry="38" fill="${c.belly}"/>`;
  else if (!c.body && c.light !== c.fur) s += `<ellipse cx="200" cy="322" rx="46" ry="38" fill="${c.light}"/>`;
  if (c.body) s += `<path d="M176 252 Q200 270 224 252" fill="none" ${st(6)}/>`; // collar
  return s;
}
function feet(c) {
  const f = c.feet || c.limbs || c.fur;
  return `<ellipse cx="160" cy="366" rx="30" ry="20" fill="${f}" ${st()}/><ellipse cx="240" cy="366" rx="30" ry="20" fill="${f}" ${st()}/>`;
}
function arm(c, x1, y1, x2, y2) {
  const col = c.limbs || (c.body || c.fur);
  const paw = c.limbs || c.paw;
  return `<line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${OL}" stroke-width="46" stroke-linecap="round"/><line x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}" stroke="${col}" stroke-width="30" stroke-linecap="round"/><circle cx="${x2}" cy="${y2}" r="20" fill="${paw}" ${st()}/>`;
}
function gun(x, y) {
  return `<g transform="translate(${x},${y}) scale(1.2)">
    <path d="M-6 6 L-12 40 Q-12 50 -2 50 L12 50 Q18 50 18 42 L20 10 Z" fill="#2f6fd6" ${st(7)}/>
    <rect x="-24" y="-22" width="82" height="34" rx="14" fill="#4f9bff" ${st(7)}/>
    <rect x="52" y="-17" width="26" height="24" rx="8" fill="#ffc83a" ${st(7)}/>
    <rect x="-4" y="-34" width="28" height="14" rx="6" fill="#ffc83a" ${st(6)}/>
    <path d="M-12 -12 h48" stroke="#b9dcff" stroke-width="6" stroke-linecap="round"/>
    <circle cx="66" cy="-5" r="4" fill="${OL}"/>
  </g>`;
}
// pose: sit | gun | shout
function character(id, pose) {
  const c = C[id];
  let s = '';
  s += tail(c);
  if (pose === 'shout') s += arm(c, 150, 272, 70, 124) + arm(c, 250, 272, 330, 124);
  s += body(c);
  s += feet(c);
  if (pose === 'sit') s += arm(c, 138, 290, 132, 330) + arm(c, 262, 290, 268, 330);
  if (pose === 'gun') s += arm(c, 138, 290, 132, 330);
  s += ears(c);
  s += headTop(c);
  s += `<ellipse cx="${HX}" cy="${HY}" rx="${HRX}" ry="${HRY}" fill="${c.fur}" ${st()}/>`;
  s += headFill(c);
  s += hair(c);
  s += earsFront(c);
  s += face(c, pose);
  if (pose === 'gun') s += arm(c, 262, 288, 294, 284) + gun(294, 276);
  return s;
}
function charSvg(id, pose, size = 512) {
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 400 400">${character(id, pose)}</svg>`;
}
function avatarSvg(id, size = 192) {
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="50 0 300 300">${character(id, 'sit')}</svg>`;
}
module.exports = { C, ORDER, character, charSvg, avatarSvg, gun, OL, st };
