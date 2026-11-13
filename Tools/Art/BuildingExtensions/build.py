"""Run from repository root: python Tools/Art/BuildingExtensions/build.py"""
import json
from pathlib import Path
import uuid

from PIL import Image, ImageDraw, ImageFont

from drawing import SIZE, COLORS
from weapons import mortar, laser
from utilities import lighthouse

ROOT = Path(__file__).resolve().parents[3]
OUTPUT = ROOT / 'CodeWars2/Assets/Art/Buildings'
PREVIEW = Path(__file__).parent / 'Preview.png'
BUILDINGS = {'Mortar': mortar, 'Lighthouse': lighthouse, 'LaserCannon': laser}


def stable_id(name):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'CodeWars2/BuildingExtensions/' + name)


def write_meta(name, names):
    # Match the existing building importer settings; all cells share an assembly origin.
    template = (OUTPUT / 'CannonParts.png.meta').read_text()
    header = template.split('  spriteSheet:')[0]
    old_guid = header.split('guid: ')[1].splitlines()[0]
    header = header.replace(old_guid, stable_id(name).hex)
    header = header.replace('spritePixelsToUnits: 183.33334', 'spritePixelsToUnits: 173.33333')
    text = header + '  spriteSheet:\n    serializedVersion: 2\n    sprites:\n'
    ids = {}
    for row, color in enumerate(COLORS):
        for col, part_name in enumerate(names):
            sprite_name = f'{name}_{part_name}_{color}'
            identity = stable_id(sprite_name)
            ids[sprite_name] = identity.int % (2**62) + 1
            text += f'''    - serializedVersion: 2
      name: {sprite_name}
      rect:
        serializedVersion: 2
        x: {col * SIZE}
        y: {(2-row) * SIZE}
        width: {SIZE}
        height: {SIZE}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {identity.hex}
      internalID: {ids[sprite_name]}
      vertices: []
      indices:
      edges: []
      weights: []
'''
    text += '''    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable:
'''
    text += ''.join(f'      {key}: {value}\n' for key, value in ids.items())
    text += '  mipmapLimitGroupName:\n  pSDRemoveMatte: 0\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
    (OUTPUT / f'{name}Parts.png.meta').write_text(text, encoding='utf-8')


def main():
    preview = Image.new('RGB', (SIZE * len(BUILDINGS), 1280), '#202938')
    draw = ImageDraw.Draw(preview)
    font_path = 'C:/Windows/Fonts/segoeui.ttf'
    title_font = ImageFont.truetype(font_path, 29)
    small_font = ImageFont.truetype(font_path, 17)
    draw.text((30,18), 'CODEWARS 2 / BUILDING PARTS', font=title_font, fill='#e1e8f3')
    draw.text((30,57), 'Neutral / Blue / Red', font=small_font, fill='#a7b6cf')
    manifest = {}
    for column, (name, build) in enumerate(BUILDINGS.items()):
        sheet = Image.new('RGBA', (SIZE*len(build(COLORS['Neutral'])), SIZE*3))
        for row, (color_name, color) in enumerate(COLORS.items()):
            parts = build(color)
            assembled = Image.new('RGBA', (SIZE,SIZE))
            for index, (part_name, sprite) in enumerate(parts):
                sheet.alpha_composite(sprite, (index*SIZE,row*SIZE))
                if part_name not in ('Flash', 'Charge'):
                    assembled.alpha_composite(sprite)
            preview.paste(assembled, (column*SIZE,100+row*SIZE), assembled)
        draw.text((column*SIZE+32,92), name, font=small_font, fill='#e1e8f3')
        sheet.save(OUTPUT / f'{name}Parts.png')
        names = [p[0] for p in parts]
        write_meta(name,names)
        manifest[name] = {'file': f'{name}Parts.png', 'columns': names,
                          'rows': list(COLORS), 'cellSize': SIZE,
                          'pivot': [0.5,0.5], 'pixelsPerUnit': 173.33333}
        print(f'{name}: {sheet.size}, {len(parts)*3} sprites')
    preview.save(PREVIEW)
    (Path(__file__).parent/'layout.json').write_text(json.dumps(manifest,indent=2)+'\n')


if __name__ == '__main__':
    main()
