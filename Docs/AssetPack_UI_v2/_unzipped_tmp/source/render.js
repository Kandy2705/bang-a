const { Resvg } = require('@resvg/resvg-js');
const fs = require('fs'), path = require('path');
function render(svg, out) {
  const r = new Resvg(svg, { font: { fontFiles: [__dirname + '/fonts/Baloo2-ExtraBold.ttf'], loadSystemFonts: false, defaultFontFamily: 'Baloo 2' } });
  fs.mkdirSync(path.dirname(out), { recursive: true });
  fs.writeFileSync(out, r.render().asPng());
}
module.exports = { render };
