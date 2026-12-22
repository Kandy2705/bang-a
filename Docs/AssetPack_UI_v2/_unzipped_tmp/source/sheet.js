const { ORDER, character } = require('./chars');
const { render } = require('./render');
let s = '';
ORDER.forEach((id, i) => ['sit','gun','shout'].forEach((p, j) => {
  const x = (i % 5) * 3 * 200 + j * 200, y = Math.floor(i / 5) * 200;
  s += `<g transform="translate(${x},${y}) scale(0.5)">${character(id, p)}</g>`;
}));
render(`<svg xmlns="http://www.w3.org/2000/svg" width="3000" height="600"><rect width="3000" height="600" fill="#5b4a8a"/>${s}</svg>`, '/tmp/sheet.png');
