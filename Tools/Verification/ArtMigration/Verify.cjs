const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const sharp = require('C:/Users/Michael/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/sharp');
const root = path.resolve(__dirname, '../../../CodeWars2/Assets');
function walk(dir) {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap(e => e.name.endsWith('~') ? [] : e.isDirectory() ? walk(path.join(dir, e.name)) : [path.join(dir, e.name)]);
}
async function main() {
  // Ensure every newly authored folder and document has stable Unity metadata.
  function metas(dir) {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      if (e.name.endsWith('~') || e.name.endsWith('.meta')) continue;
      const p = path.join(dir, e.name);
      if (!fs.existsSync(p + '.meta')) fs.writeFileSync(p + '.meta', `fileFormatVersion: 2\nguid: ${crypto.randomBytes(16).toString('hex')}\n${e.isDirectory() ? 'folderAsset: yes\n' : ''}DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
      if (e.isDirectory()) metas(p);
    }
  }
  const art = path.join(root, 'Art');
  if (!fs.existsSync(art + '.meta')) fs.writeFileSync(art + '.meta', `fileFormatVersion: 2\nguid: ${crypto.randomBytes(16).toString('hex')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n`);
  metas(art);
  const active = walk(root);
  const retired = new Set();
  function old(dir) {
    for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
      const p = path.join(dir, e.name);
      if (e.isDirectory()) old(p);
      else if (e.name.endsWith('.meta')) retired.add(fs.readFileSync(p, 'utf8').match(/^guid: (\w+)/m)[1]);
    }
  }
  old(path.join(art, 'Source~'));
  for (const p of active.filter(p => /\.(prefab|unity|mat|asset)$/.test(p))) {
    for (const m of fs.readFileSync(p, 'utf8').matchAll(/guid: (\w+)/g)) if (retired.has(m[1])) throw Error('Retired sprite reference in ' + p);
  }
  for (const name of ['Buildings', 'Robots']) {
    const p = path.join(art, name + '.png');
    const image = await sharp(p).metadata();
    const meta = fs.readFileSync(p + '.meta', 'utf8');
    const count = [...meta.matchAll(/      name: /g)].length;
    if (count !== (name === 'Buildings' ? 15 : 48)) throw Error('Wrong sprite count.');
    console.log(`${name}: ${image.width} x ${image.height}, ${count} cells.`);
  }
  console.log('No serialized references to retired textures. Art metadata present.');
}
main().catch(e => { console.error(e); process.exitCode = 1; });
