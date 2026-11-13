"""Append the Eyes child while preserving existing prefab edits."""
import json
import re

from prepare_spawn_prefabs import ROOT, POI, prefab, document

template = (POI / 'Beacon/Beacon.prefab').read_text(encoding='utf-8')
layout = json.loads((ROOT / 'Tools/Art/BuildingExtensions/layout.json').read_text())
for name in ('Mortar', 'LaserCannon'):
    path = POI / name / f'{name}.prefab'
    source = path.read_text(encoding='utf-8')
    generated = prefab(name, layout[name]['columns'], template)
    additions = ''.join(document(generated, id_) for id_ in (1051, 1052, 1053, 1054))
    if '  m_Name: Eyes\n' not in source:
        parent = document(source, 1012)
        updated = parent.replace('  m_Children:\n', '  m_Children:\n  - {fileID: 1052}\n')
        source = source.replace(parent, updated) + additions
        path.write_text(source, encoding='utf-8')
    ids = re.findall(r'^--- !u!\d+ &(\d+)', source, re.M)
    assert len(ids) == len(set(ids))
    assert set(re.findall(r'\{fileID: (\d+)\}', source)) <= set(ids) | {'0'}
    print(name, 'Eyes attached; local references valid')
