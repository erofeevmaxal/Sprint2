const fs = require('node:fs');
const path = require('node:path');
const sharp = require('C:/Users/Michael/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const rig = require('./Source/rig.cjs');
const { pose } = require('./Source/motions.cjs');

const assets = path.resolve(__dirname, '../../../CodeWars2/Assets/Game');
const palettes = {
  Neutral: ['#8098ba', '#586f95', '#8199b8', '#627a9d', '#536783', '#a9bdd7', '#b1c3dd'],
  Red: ['#ed9195', '#d35e68', '#ed9b9b', '#cf626d', '#c85c68', '#f2b2b0', '#f6c3bf'],
};
const blue = ['#89acee', '#7388e6', '#88a9ed', '#6f86dd', '#6c80d5', '#a5c0f4', '#b5cdf6'];

function recolor(svg, name) {
  const map = Object.fromEntries(blue.map((value, i) => [value, palettes[name][i]]));
  Object.assign(map, name === 'Neutral'
    ? { '#8da9eb': '#8199b8', '#7287d8': '#627a9d', '#a8c0f2': '#a9bdd7', '#6276c4': '#536783' }
    : { '#8da9eb': '#ed9b9b', '#7287d8': '#cf626d', '#a8c0f2': '#f2b2b0', '#6276c4': '#b95260' });
  return svg.replace(/#[0-9a-f]{6}/gi, value => map[value.toLowerCase()] ?? value);
}

async function save(svg, folder, name, width = 256, height = 256) {
  fs.mkdirSync(folder, { recursive: true });
  fs.writeFileSync(path.join(folder, name + '.svg'), svg);
  await sharp(Buffer.from(svg), { density: 144 }).resize(width, height).png()
    .toFile(path.join(folder, name + '.png'));
}

async function main() {
  const cannon = fs.readFileSync(path.join(__dirname, 'Source/Cannon.svg'), 'utf8');
  const cannonFolder = path.join(assets, 'WorldObjects/StationaryPOI/Cannon');
  fs.writeFileSync(path.join(cannonFolder, 'Cannon.svg'), cannon);
  for (const name of ['Neutral', 'Red']) await save(recolor(cannon, name), cannonFolder, name);

  const robotFolder = path.join(assets, 'Robots/Art/Neutral');
  await save(recolor(rig.svg(rig.character()), 'Neutral'), robotFolder, 'Idle');
  const cells = Array.from({ length: 12 }, (_, i) =>
    `<g transform="translate(${(i % 8) * 160 + 80} ${Math.floor(i / 8) * 160 + 80})">${rig.character(pose('blink', i / 11))}</g>`);
  const sheet = rig.svg(cells.join(''), 2048, 512, '0 0 1280 320');
  await save(recolor(sheet, 'Neutral'), robotFolder, 'blink', 2048, 512);
  process.stdout.write('Exported red/neutral cannon sprites and neutral robot idle + 12 blink frames from native SVG sources. Eye and base colors are preserved.\n');
}

main().catch(error => { console.error(error); process.exitCode = 1; });
