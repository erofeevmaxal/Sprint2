"""Author prefab assets from existing Beacon serialization when the Editor is unavailable."""
import json
import re
import uuid
from pathlib import Path


ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / 'CodeWars2/Assets'
POI = ASSETS / 'Game/WorldObjects/StationaryPOI'
POOLS = ASSETS / 'Game/Arena/Spawning/Pools'
ROOT_OBJECT = '6458687860808578516'
ROOT_TRANSFORM = '4083793556981877236'
KINDS = {'Mortar': 6, 'Lighthouse': 3, 'LaserCannon': 8}
PARENTS = {
    'Mortar': {'Barrel': 'Cradle', 'Muzzle': 'Barrel', 'Flash': 'Muzzle', 'Eyes': 'Cradle'},
    'Lighthouse': {'Cap': 'Lantern', 'Light': 'Lantern'},
    'LaserCannon': {'Emitter': 'Turret', 'Lens': 'Emitter', 'Charge': 'Emitter', 'Eyes': 'Turret'},
}


def guid(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'CodeWars2/StationaryPOI/' + name).hex


def children(ids):
    return '  m_Children:' + ''.join(f'\n  - {{fileID: {id_}}}' for id_ in ids) if ids else '  m_Children: []'


def document(source, id_):
    return next(doc for doc in re.split(r'(?=^--- !u!)', source, flags=re.M)
                if doc.splitlines()[0].endswith(f'&{id_}')).rstrip() + '\n'


def sprite_ref(sheet_guid, sprite_id):
    return f'{{fileID: {sprite_id}, guid: {sheet_guid}, type: 3}}'


def prefab(name, columns, template):
    meta = (ASSETS / 'Art/Buildings' / f'{name}Parts.png.meta').read_text()
    sheet_guid = re.search(r'^guid: (\w+)', meta, re.M)[1]
    sprite_ids = dict(re.findall(r'^      (\w+): (-?\d+)$', meta, re.M))
    hierarchy = PARENTS[name]
    transforms = {part: 1002 + 10*i for i, part in enumerate(columns)}
    root_docs = template[template.index(f'--- !u!1 &{ROOT_OBJECT}\n'):]
    root_docs = root_docs.replace('m_Name: Beacon', f'm_Name: {name}')
    root_docs = root_docs.replace('Building: 3', f'Building: {KINDS[name]}')
    directional = name in ('Mortar', 'LaserCannon')
    root_docs = root_docs.replace('HasDirection: 0', f'HasDirection: {int(directional)}')
    root_docs = re.sub(r'  m_Children:\n(?:  - .*\n)+',
                       children([transforms[p] for p in columns if p not in hierarchy]) + '\n', root_docs)

    part_ids = (4768414609656745826, 4960327039586588864, 8693318130278758958, 3667507378199969987)
    part_template = ''.join(document(template, id_) for id_ in part_ids)
    parts = []
    for index, part in enumerate(columns):
        t = transforms[part]
        entry = part_template
        for old, new in zip(part_ids, (t-1, t, t+1, t+2)):
            entry = entry.replace(str(old), str(new))
        entry = entry.replace('m_Name: Body', f'm_Name: {part}')
        entry = re.sub(r'  m_LocalPosition: .*', '  m_LocalPosition: {x: 0, y: 0, z: 0}', entry)
        entry = re.sub(r'  m_LocalScale: .*', '  m_LocalScale: {x: 1, y: 1, z: 1}', entry)
        if directional and part not in hierarchy:
            # SpawnOrientation treats local -Y as forward. Sheet art faces +Y.
            entry = re.sub(r'  m_LocalRotation: .*', '  m_LocalRotation: {x: 0, y: 0, z: 1, w: 0}', entry)
            entry = entry.replace('m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}',
                                  'm_LocalEulerAnglesHint: {x: 0, y: 0, z: 180}')
        parent = transforms[hierarchy[part]] if part in hierarchy else ROOT_TRANSFORM
        entry = re.sub(r'  m_Father: .*', f'  m_Father: {{fileID: {parent}}}', entry)
        entry = entry.replace('  m_Children: []', children([transforms[p] for p in columns if hierarchy.get(p) == part]))
        entry = re.sub(r'  m_SortingOrder: \d+', f'  m_SortingOrder: {index+1}', entry)
        entry = re.sub(r'  m_Size: .*', '  m_Size: {x: 2.2153847, y: 2.2153847}', entry)
        for field, color in (('m_Sprite', 'Neutral'), ('Neutral', 'Neutral'), ('Blue', 'Blue'), ('Red', 'Red')):
            reference = sprite_ref(sheet_guid, sprite_ids[f'{name}_{part}_{color}'])
            entry = re.sub(fr'^  {field}: .*', f'  {field}: {reference}', entry, flags=re.M)
        if part in ('Flash', 'Charge'):
            entry = entry.replace('m_Color: {r: 1, g: 1, b: 1, a: 1}', 'm_Color: {r: 1, g: 1, b: 1, a: 0}')
        parts.append(entry)
    return template.split('--- !u!', 1)[0] + root_docs + ''.join(parts)


def main():
    template = (POI / 'Beacon/Beacon.prefab').read_text(encoding='utf-8')
    layout = json.loads((ROOT / 'Tools/Art/BuildingExtensions/layout.json').read_text())
    for name, data in layout.items():
        path = POI / name
        serialized = prefab(name, data['columns'], template)
        path.mkdir(exist_ok=True)
        path.with_suffix('.meta').write_text(
            f'fileFormatVersion: 2\nguid: {guid(name + "/")}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n')
        (path / f'{name}.prefab').write_text(serialized, encoding='utf-8')
        (path / f'{name}.prefab.meta').write_text(
            f'fileFormatVersion: 2\nguid: {guid(name)}\nPrefabImporter:\n  externalObjects: {{}}\n')

    for pool in ('StationaryPoiPool', 'DefaultSpawnPool'):
        path = POOLS / f'{pool}.asset'
        contents = path.read_text(encoding='utf-8').rstrip() + '\n'
        for name in layout:
            entry = f'  - {{fileID: {ROOT_OBJECT}, guid: {guid(name)}, type: 3}}\n'
            if entry not in contents:
                contents += entry
        path.write_text(contents, encoding='utf-8')


if __name__ == '__main__':
    main()
