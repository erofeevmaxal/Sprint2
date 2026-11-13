"""Compose a static preview using the saved prefab transforms and sprite cells."""
import re
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
canvas = Image.new('RGB', (840, 1260), '#202938')
for column, name in enumerate(('Mortar', 'LaserCannon')):
    path = ROOT / f'CodeWars2/Assets/Game/WorldObjects/StationaryPOI/{name}/{name}.prefab'
    source = path.read_text()
    transforms = {}
    for block in re.split(r'(?=^--- !u!)', source, flags=re.M):
        if not block.startswith('--- !u!4 '):
            continue
        id_ = re.search(r'&(\d+)', block)[1]
        def vector(field):
            return dict((key, float(value)) for key, value in re.findall(
                r'(\w): (-?[\d.]+)', re.search(field + r': (.*)', block)[1]))
        transforms[id_] = (vector('m_LocalPosition'), vector('m_LocalScale'),
                           vector('m_LocalRotation'), re.search(r'm_Father: \{fileID: (\d+)', block)[1])

    def world(id_):
        if id_ == '0':
            return 0, 0, 1, 1
        position, scale, rotation, parent = transforms[id_]
        x, y, sx, sy = world(parent)
        sign = -1 if abs(rotation['z']) > .9 else 1
        return x+position['x']*sx, y+position['y']*sy, sx*scale['x']*sign, sy*scale['y']*sign

    sheet = Image.open(ROOT / f'CodeWars2/Assets/Art/Buildings/{name}Parts.png')
    for row in range(3):
        for part in (0, 1, 2, 3, 5):
            sprite = sheet.crop((part*384, row*384, (part+1)*384, (row+1)*384))
            x, y, sx, sy = world(str(1002+10*part))
            sprite = sprite.resize((round(384*abs(sx)*.72), round(384*abs(sy)*.72)), Image.Resampling.LANCZOS)
            if sx < 0:
                sprite = sprite.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            if sy < 0:
                sprite = sprite.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
            px = round(column*420+210+x*173.33333*.72-sprite.width/2)
            py = round(row*420+210-y*173.33333*.72-sprite.height/2)
            canvas.paste(sprite, (px, py), sprite)
    ImageDraw.Draw(canvas).text((column*420+20, 12), name, fill='white')
output = Path(__file__).parent / 'Artifacts'
output.mkdir(exist_ok=True)
canvas.save(output / 'PrefabPreview.png')
