from PIL import Image

from drawing import EDGE, SIZE, STEEL, mount, part
from eyes import eyes


def mounted_eyes(kind, color, left, top, width):
    result = Image.new('RGBA', (SIZE, SIZE))
    pair = eyes(kind, color).rotate(180)
    for source_x, target_x in ((0, left), (160, SIZE-left-width)):
        eye = pair.crop((source_x, 0, source_x+160, pair.height))
        eye = eye.crop(eye.getbbox())
        height = round(eye.height * width / eye.width)
        eye = eye.resize((width, height), Image.Resampling.LANCZOS)
        result.alpha_composite(eye, (target_x, top))
    return result


def mortar(color):
    def cradle(c):
        c.metal((101,182,283,290), STEEL, 39)
        c.metal((70,143,314,267), color, 35)
        c.metal((89,174,149,253), STEEL, 19, rim=4)
        c.metal((235,174,295,253), STEEL, 19, rim=4)
        c.vents(103,202,28,2)
        c.vents(253,202,28,2)
        c.vents(159,270,66,1)

    def barrel(c):
        c.metal((135,95,249,247), STEEL, 27)
        c.metal((148,111,236,227), color, 20, rim=4)
        c.metal((129,189,255,225), STEEL, 12, rim=4)
        c.shape((157,150,165,181), (174,190,210), 4)

    def muzzle(c):
        c.metal((111,57,273,154), STEEL, ellipse=True)
        c.metal((109,43,275,143), color, ellipse=True)
        c.shape((125,57,259,130), EDGE, ellipse=True)
        c.shape((134,63,250,124), (23,29,41), ellipse=True)
        c.shape((145,96,239,121), (44,54,72), ellipse=True)
        c.shape((154,104,230,118), (28,35,49), ellipse=True)

    def flash(c):
        c.shape((145,70,239,115), (246,173,87), ellipse=True)
        c.shape((163,77,221,107), (255,235,181), ellipse=True)

    return [('Mount',part(lambda c: mount(c,color))), ('Cradle',part(cradle)),
            ('Barrel',part(barrel)), ('Muzzle',part(muzzle)), ('Flash',part(flash)),
            ('Eyes', mounted_eyes('Mortar', color, 76, 125, 65))]


def laser(color):
    def turret(c):
        c.metal((112,165,272,294), STEEL, 30)
        c.metal((77,136,307,255), color, 31)
        for x in (96, 244):
            c.metal((x,180,x+44,238), STEEL, 12, rim=4)
            c.vents(x+9,194,26,2)
        c.vents(161,259,62,2)

    def emitter(c):
        c.metal((130,51,254,120), STEEL, 20)
        c.metal((143,80,241,242), STEEL, 25)
        c.shape((161,89,223,220), (29,42,57), 14)
        c.shape((176,97,208,209), (35,93,106), 12)
        c.shape((186,101,198,196), (85,194,205), 5)
        for x in (139, 216):
            c.metal((x,81,x+29,220), color, 12, rim=4)
            c.shape((x+10,109,x+19,146), (165,226,233), 4)
        c.metal((157,203,227,246), color, 13, rim=4)

    def lens(c):
        c.metal((141,44,243,89), (61,142,160), 17, rim=5)
        c.shape((154,54,230,77), (83,202,214), 9)
        c.shape((168,57,216,65), (213,250,249), 4)

    def charge(c):
        c.shape((176,89,208,208), (133,235,239), 11)
        c.shape((185,94,199,203), (229,255,254), 6)

    return [('Mount',part(lambda c: mount(c,color))), ('Turret',part(turret)),
            ('Emitter',part(emitter)), ('Lens',part(lens)), ('Charge',part(charge)),
            ('Eyes', mounted_eyes('LaserCannon', color, 79, 113, 65))]
