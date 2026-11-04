const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const sharp = require('C:/Users/Michael/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root = path.resolve(__dirname, '../../../CodeWars2');
const assets = path.join(root, 'Assets');
const art = path.join(assets, 'Art');
const game = path.join(assets, 'Game');
const guid = () => crypto.randomBytes(16).toString('hex');
const read = file => fs.readFileSync(file, 'utf8').replaceAll('\r\n', '\n');
const metaGuid = file => read(file + '.meta').match(/^guid: (\w+)/m)[1];
function files(dir) {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap(e =>
    e.isDirectory() ? files(path.join(dir, e.name)) : [path.join(dir, e.name)]);
}
function move(from, to) {
  fs.mkdirSync(path.dirname(to), { recursive: true });
  fs.renameSync(from, to);
  if (fs.existsSync(from + '.meta')) fs.renameSync(from + '.meta', to + '.meta');
}

async function main() {
  if (fs.existsSync(path.join(art, 'Buildings.png'))) throw Error('Migration already applied.');
  fs.mkdirSync(art, { recursive: true });
  const template = read(path.join(game, 'Robots/Art/Neutral/blink.png.meta'));
  const remaps = new Map();
  const manifest = {};
  async function sheet(name, columns, rows, cells) {
    const atlasGuid = guid();
    const sprites = [];
    const composites = [];
    for (let i = 0; i < cells.length; i++) {
      const cell = cells[i];
      const id = String(21300000 + i);
      const x = (i % columns) * 256;
      const top = Math.floor(i / columns) * 256;
      const y = rows * 256 - top - 256;
      let input = sharp(cell.file);
      if (cell.rect) input = input.extract(cell.rect);
      composites.push({ input: await input.png().toBuffer(), left: x, top });
      const oldGuid = metaGuid(cell.file);
      remaps.set(`${oldGuid}:${cell.oldId || '21300000'}`, { guid: atlasGuid, id });
      sprites.push(`    - serializedVersion: 2\n      name: ${cell.name}\n      rect:\n        serializedVersion: 2\n        x: ${x}\n        y: ${y}\n        width: 256\n        height: 256\n      alignment: 0\n      pivot: {x: 0.5, y: 0.5}\n      border: {x: 0, y: 0, z: 0, w: 0}\n      customData: \n      outline: []\n      physicsShape: []\n      tessellationDetail: -1\n      bones: []\n      spriteID: ${guid()}\n      internalID: ${id}\n      vertices: []\n      indices: \n      edges: []\n      weights: []`);
    }
    await sharp({ create: { width: columns * 256, height: rows * 256, channels: 4, background: '#00000000' } })
      .composite(composites).png().toFile(path.join(art, name + '.png'));
    const header = template.slice(0, template.indexOf('  spriteSheet:')).replace(/^guid: .*/m, `guid: ${atlasGuid}`);
    const table = cells.map((c, i) => `      ${c.name}: ${21300000 + i}`).join('\n');
    fs.writeFileSync(path.join(art, name + '.png.meta'), header + `  spriteSheet:\n    serializedVersion: 2\n    sprites:\n${sprites.join('\n')}\n    outline: []\n    customData: \n    physicsShape: []\n    bones: []\n    spriteID: ${guid()}\n    internalID: 0\n    vertices: []\n    indices: \n    edges: []\n    weights: []\n    secondaryTextures: []\n    nameFileIdTable:\n${table}\n  mipmapLimitGroupName: \n  pSDRemoveMatte: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
    manifest[name] = cells.map((c, i) => ({ name: c.name, column: i % columns, row: Math.floor(i / columns), fileID: String(21300000 + i) }));
  }

  const buildings = [];
  const robots = [];
  for (const color of ['Neutral', 'Blue', 'Red']) {
    for (const name of ['Beacon', 'Generator', 'Reservoir', 'Cannon', 'PlayerBase']) {
      const folder = name === 'PlayerBase' ? `WorldObjects/PlayerBase` : `WorldObjects/StationaryPOI/${name}`;
      const image = name === 'Cannon' && color === 'Blue' ? 'Cannon' : color;
      buildings.push({ name: `${name}_${color}`, file: path.join(game, folder, image + '.png') });
    }
    const folder = path.join(game, 'Robots/Art', color);
    robots.push({ name: `${color}_Idle`, file: path.join(folder, 'Idle.png') });
    const blink = path.join(folder, 'blink.png');
    const entries = [...read(blink + '.meta').matchAll(/name: (blink_\d+)[\s\S]*?\n        x: (\d+)\n        y: (\d+)[\s\S]*?internalID: (-?\d+)/g)];
    if (entries.length !== 12) throw Error('Expected 12 blink frames.');
    for (const e of entries) robots.push({ name: `${color}_${e[1]}`, file: blink, oldId: e[4], rect: { left: +e[2], top: 512 - +e[3] - 256, width: 256, height: 256 } });
    // Pad each palette to two complete rows.
    for (let i = 0; i < 3; i++) robots.push({ name: `${color}_Padding${i}`, file: path.join(folder, 'Idle.png') });
  }
  await sheet('Buildings', 5, 3, buildings);
  await sheet('Robots', 8, 6, robots);
  // Padding uses the same idle image but must not replace its first cell reference.
  for (let i = 0; i < 3; i++) {
    const color = ['Neutral', 'Blue', 'Red'][i];
    remaps.set(`${metaGuid(path.join(game, 'Robots/Art', color, 'Idle.png'))}:21300000`, { guid: metaGuid(path.join(art, 'Robots.png')), id: String(21300000 + i * 16) });
  }
  const pathChanges = [];
  for (const file of files(game)) {
    const relative = path.relative(game, file).replaceAll('\\', '/');
    if (file.endsWith('.meta')) continue;
    const ext = path.extname(file);
    let dest;
    if (['.png', '.svg'].includes(ext) && (relative.startsWith('Robots/Art/') || relative.startsWith('WorldObjects/'))) dest = path.join(art, 'Source~', relative);
    else if (['.png', '.svg'].includes(ext)) dest = path.join(art, 'UI', relative);
    else if (ext === '.mat') dest = path.join(art, 'Materials', relative);
    else if (ext === '.asset' && (relative.includes('/Meshes/') || relative === 'WorldObjects/PlayerBase/PlayerBase.asset')) dest = path.join(art, 'Meshes', relative);
    if (!dest) continue;
    pathChanges.push(['Assets/Game/' + relative, path.relative(root, dest).replaceAll('\\', '/')]);
    move(file, dest);
  }
  let references = 0;
  for (const file of files(assets)) {
    if (file.includes('Source~') || !/\.(prefab|unity|asset|mat|cs)$/.test(file)) continue;
    const original = read(file);
    let text = original.replace(/\{fileID: (-?\d+), guid: (\w+), type: (\d+)\}/g, (full, id, oldGuid, type) => {
      const target = remaps.get(`${oldGuid}:${id}`);
      if (!target) return full;
      references++;
      return `{fileID: ${target.id}, guid: ${target.guid}, type: ${type}}`;
    });
    for (const [from, to] of pathChanges) text = text.replaceAll(from, to);
    if (text !== original) fs.writeFileSync(file, text);
  }
  fs.writeFileSync(path.join(art, 'Layout.json'), JSON.stringify(manifest, null, 2) + '\n');
  fs.writeFileSync(path.join(art, 'README.md'), '# Игровой арт\n\nBuildings.png: сетка 5 × 3, клетки 256 × 256. Столбцы: Beacon, Generator, Reservoir, Cannon, PlayerBase. Ряды: Neutral, Blue, Red.\n\nRobots.png: сетка 8 × 6, клетки 256 × 256. На каждый цвет два ряда: Idle, 12 кадров blink, 3 запасные клетки. Порядок цветов: Neutral, Blue, Red.\n\nОба листа импортируются как Multiple, 128 pixels per unit. Имена и координаты перечислены в Layout.json.\n\nSource~ содержит оригиналы и прежние метаданные для редактирования. Unity не импортирует эту папку. UI, Materials и Meshes содержат остальной игровой арт; GUID сохранены при переносе.\n');
  console.log(`Created two sheets; migrated ${pathChanges.length} art files; remapped ${references} sprite references.`);
}
main().catch(e => { console.error(e); process.exitCode = 1; });

