"""Deterministic, supersampled painted-metal shapes; no image generation service."""
import numpy as np
from PIL import Image, ImageDraw

SIZE = 384
SCALE = 2
EDGE = (45, 57, 77)
STEEL = (95, 115, 146)
COLORS = {'Neutral': (113, 135, 165), 'Blue': (123, 150, 225), 'Red': (222, 114, 115)}


class Canvas:
    def __init__(self):
        self.image = Image.new('RGBA', (SIZE * SCALE, SIZE * SCALE))

    def shape(self, box, color, radius=20, ellipse=False, shade=True):
        coords = tuple(round(v * SCALE) for v in box)
        mask = Image.new('L', self.image.size)
        draw = ImageDraw.Draw(mask)
        if ellipse:
            draw.ellipse(coords, fill=255)
        else:
            draw.rounded_rectangle(coords, radius=radius * SCALE, fill=255)
        if shade:
            x0, y0, x1, y1 = box
            yy, xx = np.mgrid[:SIZE * SCALE, :SIZE * SCALE] / SCALE
            t = np.clip((yy-y0) / max(1, y1-y0), 0, 1)
            light = 19 * (1-t) - 17*t + 8*np.cos((xx-x0)/max(1, x1-x0)*np.pi)
            grain = 1.1*np.sin(xx*.043 + yy*.067)*np.sin(xx*.021-yy*.039)
            rgb = np.clip(np.array(color)[None, None, :] + (light+grain)[:, :, None], 0, 255).astype('uint8')
            layer = Image.fromarray(rgb).convert('RGBA')
        else:
            layer = Image.new('RGBA', self.image.size, (*color, 255))
        layer.putalpha(mask)
        self.image.alpha_composite(layer)

    def metal(self, box, color=STEEL, radius=26, ellipse=False, rim=6):
        self.shape(box, EDGE, radius, ellipse)
        x0, y0, x1, y1 = box
        self.shape((x0+rim, y0+rim, x1-rim, y1-rim), tuple(min(255, c+30) for c in color), max(2, radius-rim), ellipse)
        bevel = min(5, (x1-x0-2*rim)/5, (y1-y0-2*rim)/5)
        self.shape((x0+rim+bevel, y0+rim+bevel*1.6, x1-rim-bevel*.8, y1-rim-bevel*.5), color, max(2, radius-rim-bevel), ellipse)

    def bolt(self, x, y):
        self.shape((x-16,y-16,x+16,y+16), EDGE, ellipse=True)
        self.metal((x-8,y-9,x+8,y+7), (153,178,209), ellipse=True, rim=1)

    def vents(self, x, y, width, count=3):
        for i in range(count):
            self.shape((x,y+i*15,x+width,y+6+i*15), EDGE, 3)

    def finish(self):
        return self.image.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


def part(draw):
    canvas = Canvas()
    draw(canvas)
    return canvas.finish()


def mount(c, color):
    c.metal((36,48,348,344), STEEL, 53)
    c.metal((80,86,304,310), color, ellipse=True)
    for x in (68,316):
        for y in (80,312):
            c.bolt(x,y)
