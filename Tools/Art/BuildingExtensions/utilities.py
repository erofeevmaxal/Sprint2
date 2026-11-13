from drawing import part, STEEL


def lighthouse(color):
    def base(c):
        c.metal((59,229,325,344), STEEL, 45)
        c.metal((82,244,302,321), color, 32)
        c.bolt(85,285)
        c.bolt(299,285)

    def tower(c):
        c.metal((125,125,259,292), color, 29)
        c.metal((118,225,266,251), STEEL, 10, rim=4)
        c.metal((157,255,227,297), STEEL, 13)
        c.vents(170,268,44,1)

    def lantern(c):
        c.metal((114,74,270,166), STEEL, 22)
        c.metal((130,89,254,148), (152,188,204), 14, rim=4)
        c.shape((145,101,239,134), (210,234,237), 9)
        for x in (153,222):
            c.shape((x,87,x+8,152), STEEL, 3)

    def cap(c):
        c.metal((106,56,278,90), color, 16)
        c.metal((111,150,273,176), color, 11, rim=4)
        c.metal((174,36,210,65), STEEL, 12, rim=4)

    def light(c):
        c.shape((164,101,220,138), (255,222,147), 10)
        c.shape((175,105,209,128), (255,249,218), 7)

    return [('Base',part(base)),('Tower',part(tower)),('Lantern',part(lantern)),
            ('Cap',part(cap)),('Light',part(light))]
