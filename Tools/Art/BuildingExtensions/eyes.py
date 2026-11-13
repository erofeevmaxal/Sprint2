"""Standalone eye proposals. Run from the repository root; no prefab changes."""
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

from drawing import COLORS

OUTPUT = Path(__file__).parent / 'EyeProposals'
SCALE = 3
SIZE = (320, 140)


def eyes(kind, color):
    image = Image.new('RGBA', (SIZE[0]*SCALE, SIZE[1]*SCALE))
    draw = ImageDraw.Draw(image)

    def curve(start, control, end):
        points = []
        for step in range(25):
            t = step / 24
            points.append(((1-t)**2*start[0] + 2*(1-t)*t*control[0] + t*t*end[0],
                           (1-t)**2*start[1] + 2*(1-t)*t*control[1] + t*t*end[1]))
        return points

    for index, x in enumerate((24, 186)):
        # The housing overhang hides the upper eye. Only its forward underside
        # is visible in the top-down view, as in CannonParts.
        top = curve((8, 43), (44, 58), (102, 57))
        depth = 15 if kind == 'Mortar' else 32
        bottom = curve((102, 57+depth*.55), (96, 57+depth), (77, 57+depth))
        bottom += curve((77, 57+depth), (28, 59+depth), (18, 48+depth))
        bottom += curve((18, 48+depth), (9, 42+depth), (8, 43))
        points = top + bottom

        def mapped(points):
            return [((x+(110-px if index else px))*SCALE, py*SCALE) for px,py in points]

        draw.polygon(mapped(points), fill='#edf1f5')
        draw.line(mapped(points + [points[0]]), fill='#2d394d',
                  width=6*SCALE, joint='curve')
        lower = curve((26, 51+depth), (47, 57+depth), (78, 54+depth))
        draw.line(mapped(lower), fill='#cad4df', width=3*SCALE, joint='curve')

        # Flatten the pupils against the forward edge to preserve the overhead view.
        pupil = Image.new('RGBA', image.size)
        pupil_draw = ImageDraw.Draw(pupil)
        center_x = x + (110-65 if index else 65)
        pupil_top = 57 if kind == 'Mortar' else 69
        pupil_bottom = 75 if kind == 'Mortar' else 94
        pupil_draw.ellipse(((center_x-15)*SCALE, pupil_top*SCALE,
                            (center_x+15)*SCALE, pupil_bottom*SCALE), fill='#1d293b')
        mask = Image.new('L', image.size)
        ImageDraw.Draw(mask).polygon(mapped(points), fill=255)
        pupil.putalpha(ImageChops.multiply(pupil.getchannel('A'), mask))
        image.alpha_composite(pupil)
        draw = ImageDraw.Draw(image)
        draw.line(mapped(points + [points[0]]), fill='#2d394d',
                  width=6*SCALE, joint='curve')
        draw.line(mapped(top), fill='#2d394d', width=10*SCALE, joint='curve')
        edge = [(px,py-5) for px,py in top]
        draw.line(mapped(edge), fill=color, width=7*SCALE, joint='curve')

    return image.resize(SIZE, Image.Resampling.LANCZOS)


def main():
    OUTPUT.mkdir(exist_ok=True)
    preview = Image.new('RGB', (1000, 630), '#202938')
    draw = ImageDraw.Draw(preview)
    font = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 27)
    small = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 19)
    draw.text((34, 20), 'Глаза сверху — взгляд по направлению ствола ↓', font=font, fill='#e4eaf5')
    for column, (kind, title, caption) in enumerate((
            ('LaserCannon', 'ЛАЗЕР', 'Из-под края корпуса'),
            ('Mortar', 'МОРТИРА', 'Узкий расслабленный прищур'))):
        x = column*500
        draw.text((x+40, 82), title, font=font, fill='#dbe4f2')
        draw.text((x+40, 122), caption, font=small, fill='#a7b6cf')
        for row, (palette, color) in enumerate(COLORS.items()):
            sprite = eyes(kind, color)
            sprite.save(OUTPUT / f'{kind}Eyes_{palette}.png')
            preview.paste(sprite, (x+90, 160+row*145), sprite)
    preview.save(OUTPUT / 'Preview.png')


if __name__ == '__main__':
    main()
