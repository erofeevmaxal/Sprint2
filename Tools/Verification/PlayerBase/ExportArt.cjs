const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const sharp = require('C:/Users/Michael/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');

const folder = path.resolve(__dirname, '../../../CodeWars2/Assets/Game/WorldObjects/PlayerBase');
const source = fs.readFileSync(path.join(folder, 'Blue.svg'), 'utf8');
const palettes = {
  Blue: {},
  Neutral: { '#89acee': '#8098ba', '#7388e6': '#586f95', '#b5cdf6': '#b1c3dd' },
  Red: { '#89acee': '#ed9195', '#7388e6': '#d35e68', '#b5cdf6': '#f6c3bf' },
};

async function main() {
  for (const [name, colors] of Object.entries(palettes)) {
    const svg = source.replace(/#[0-9a-f]{6}/g, color => colors[color] ?? color);
    if (name !== 'Blue') fs.writeFileSync(path.join(folder, name + '.svg'), svg);
    await sharp(Buffer.from(svg), { density: 288 }).resize(256, 256).png()
      .toFile(path.join(folder, name + '.png'));

    for (const extension of ['svg', 'png']) {
      const metaPath = path.join(folder, `${name}.${extension}.meta`);
      if (fs.existsSync(metaPath)) continue;
      const guid = crypto.randomBytes(16).toString('hex');
      const meta = extension === 'png'
        ? fs.readFileSync(path.join(folder, '../StationaryPOI/Generator/Neutral.png.meta'), 'utf8')
          .replace(/^guid: .*$/m, `guid: ${guid}`)
          .replace(/spritePixelsToUnits: .*/, 'spritePixelsToUnits: 112')
        : `fileFormatVersion: 2\nguid: ${guid}\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`;
      fs.writeFileSync(metaPath, meta);
    }
  }
  const artifacts = path.join(__dirname, 'Artifacts');
  fs.mkdirSync(artifacts, { recursive: true });
  await sharp({ create: { width: 768, height: 256, channels: 4, background: '#202b3d' } })
    .composite(['Neutral', 'Blue', 'Red'].map((name, index) => ({
      input: path.join(folder, name + '.png'), left: index * 256, top: 0,
    }))).png().toFile(path.join(artifacts, 'FactoryPreview.png'));
  console.log('Exported three transparent factory sprites, 256 x 256.');
}

main().catch(error => { console.error(error); process.exitCode = 1; });
