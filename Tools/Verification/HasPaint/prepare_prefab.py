import json
from pathlib import Path
from uuid import uuid4


root = Path(__file__).resolve().parents[3]
prefabs = root / 'CodeWars2/Assets/Game/Programming/Blocks/Prefabs'
target = prefabs / 'Block_unit_has_paint.prefab'
meta = target.with_suffix('.prefab.meta')

if not target.exists():
    source = (prefabs / 'Block_unit_source_connected.prefab').read_text(encoding='utf-8')
    lines = source.replace('Block_unit_source_connected', 'Block_unit_has_paint').splitlines()
    for index, line in enumerate(lines):
        if line.startswith('  m_Text:'):
            lines[index] = '  m_Text: ' + json.dumps('У меня есть\nкраска?', ensure_ascii=True)
    target.write_text('\n'.join(lines) + '\n', encoding='utf-8')
    meta.write_text('fileFormatVersion: 2\nguid: ' + uuid4().hex + '\nPrefabImporter:\n'
                    '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')

guid = next(line.split(': ')[1] for line in meta.read_text().splitlines() if line.startswith('guid:'))
settings = root / 'CodeWars2/Assets/ThirdParty/UBlockly/UserData/Resources/BlockResSettings.asset'
text = settings.read_text(encoding='utf-8')
if 'IndexName: unit_has_paint' not in text:
    entry = ('  - IndexName: unit_has_paint\n    ResName: Block_unit_has_paint\n'
             '    Prefab: {fileID: 565177953316009894, guid: ' + guid + ', type: 3}\n')
    text = text.replace('  - IndexName: unit_source_connected\n', entry + '  - IndexName: unit_source_connected\n')
    settings.write_text(text, encoding='utf-8')

print('Saved has-paint prefab and registered its reference.')
