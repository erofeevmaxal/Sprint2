"""Checks the exported files without launching Unity or entering Play Mode."""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / 'CodeWars2/Assets/Art/Buildings'
LAYOUT = ROOT / 'Tools/Art/BuildingExtensions/layout.json'
RESULTS = Path(__file__).parent / 'Artifacts'


def main():
    results = {}
    for name, layout in json.loads(LAYOUT.read_text()).items():
        path = ART / layout['file']
        image = Image.open(path)
        assert image.mode == 'RGBA', name
        count = len(layout['columns'])
        assert image.size == (384 * count, 1152), name
        meta = path.with_suffix('.png.meta').read_text()
        assert meta.count('      name: ') == count * 3, name
        for row, color in enumerate(layout['rows']):
            for column, part in enumerate(layout['columns']):
                cell = image.crop((column*384,row*384,(column+1)*384,(row+1)*384))
                alpha = cell.getchannel('A')
                bounds = alpha.getbbox()
                assert bounds and min(bounds[:2]) > 0 and max(bounds[2:]) < 384
                assert alpha.getextrema() == (0, 255)
                assert f'name: {name}_{part}_{color}\n' in meta
        results[name] = {'sprites': count * 3, 'transparent': True, 'cellsWithinBounds': True}
    RESULTS.mkdir(exist_ok=True)
    (RESULTS/'images.json').write_text(json.dumps(results,indent=2)+'\n')
    print(f'PASS: {len(results)} sheets, alpha, dimensions, cell bounds.')


if __name__ == '__main__':
    main()
