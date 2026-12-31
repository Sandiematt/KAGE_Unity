"""Draws the cloth of Shizune's coat: shizune_coat.png and shizune_sleeve.png beside this file. Run it with Python, not Blender: python shizune_cloth.py

The coat is one piece, laid flat. Across: 0 is her right front edge (the one we see), .5 the middle of her back, 1 the left front edge. Down: 0 the neck, 1 the hem.
The sleeve: across from the shoulder (0) to its mouth (1), down from the arm (0) to the lower edge (1). Both of its sides carry the same drawing.
Straw gold lined with umber. Ginkgo leaves fall over the lower part, more of them the nearer the hem: the tree of the school's yard.
"""
from math import cos, pi, radians, sin
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw

STRAW, PALE, DEEP, OCHRE = (217,184,92), (246,227,158), (190,152,66), (168,118,38)
UMBER, UMBERLIT, UMBERDARK, GOLD = (74,45,25), (112,74,44), (45,27,16), (240,206,118)
OVER = 3        # drawn this much larger, then shrunk


class Cloth:
    """A sheet. mm across and down of the real cloth, where a leaf should keep its shape."""
    def __init__(self, wide, tall, across, down):
        self.size, self.mm = (wide,tall), (across,down)
        self.im = Image.new('RGB',(wide*OVER,tall*OVER),STRAW)
        self.pen = ImageDraw.Draw(self.im)

    def at(self, u, v):
        return u*self.size[0]*OVER, v*self.size[1]*OVER

    def place(self, u, v, x, y):
        """A point x, y mm from u, v."""
        across = self.mm[0](v) if callable(self.mm[0]) else self.mm[0]
        return self.at(u+x/across,v+y/self.mm[1])

    def band(self, u0, v0, u1, v1, paint):
        self.pen.rectangle([self.at(u0,v0),self.at(u1,v1)],fill=paint)

    def leaf(self, u, v, size, turn, fill, line=UMBER, veins=True):
        """A ginkgo leaf: a fan with a cleft, on a bent stem. turn: degrees its stem points round from straight down."""
        c, s = cos(radians(turn)), sin(radians(turn))
        put = lambda x,y: self.place(u,v,(x*c-y*s)*size,(x*s+y*c)*size)
        rim = []
        for i in range(41):
            a = radians(-66+132*i/40)
            r = 1.0+.045*cos(a*9)+.03*sin(a*17)-.34*max(0,1-abs(a)/.12)
            rim.append((r*sin(a),-r*cos(a)))
        side = [(-.62,-.22),(-.30,-.06),(0,.10),(.30,-.06),(.62,-.22)]
        shape = [put(*p) for p in rim+side[::-1]]
        width = round(size*self.size[1]*OVER/self.mm[1]*.075)
        self.pen.polygon(shape,fill=fill)
        self.pen.line(shape+shape[:2],fill=line,width=width,joint='curve')
        stem = [put(.0+.22*t*t,.10+.95*t) for t in (i/8 for i in range(9))]
        self.pen.line(stem,fill=line,width=round(width*1.5),joint='curve')
        if veins:
            for a in (-46,-23,24,47):
                a = radians(a)
                self.pen.line([put(.12*sin(a),-.05),put(.74*sin(a),-.74*cos(a))],fill=line,width=max(1,round(width*.55)))

    def save(self, name):
        self.im.resize(self.size,Image.Resampling.LANCZOS).save(Path(__file__).with_name(name))


def coat():
    cloth = Cloth(2048,1024,lambda v: 42+88*max(0,(v-.30)/.70)**1.1,76.)
    # The seams of its panels, a shade deeper, and a double line of stitches down the back.
    for u in (.17,.335,.665,.83):
        cloth.band(u-.0011,.10,u+.0011,.90,DEEP)
    cloth.band(.4985,.04,.5015,.90,DEEP)
    pick = Random(11)
    # (across, down, mm, turn, fill). The near half is u below .5.
    leaves = [(.105,.845,5.0,28,PALE),(.165,.795,4.0,-40,OCHRE),(.235,.848,5.4,12,PALE),(.30,.80,4.2,64,PALE),(.355,.852,5.2,-24,OCHRE),(.42,.80,4.6,30,PALE),(.475,.85,5.4,-52,PALE),
              (.13,.712,3.4,70,PALE),(.215,.725,3.4,-18,PALE),(.285,.70,3.2,-60,OCHRE),(.385,.722,3.8,14,PALE),(.45,.70,3.2,80,OCHRE),(.185,.63,2.7,34,PALE),(.335,.618,2.8,-32,PALE),(.425,.60,2.6,20,PALE),
              (.265,.55,2.2,58,PALE),(.40,.515,2.0,-46,PALE)]
    for u,v,size,turn,fill in leaves:
        for way in (0,1):
            du, dv, dt = (0,0,0) if not way else (pick.uniform(-.02,.02),pick.uniform(-.02,.015),pick.uniform(-30,30))
            cloth.leaf(1-u+du if way else u,v+dv,size,(-turn if way else turn)+dt,fill)
    # The hem: umber, a gold line in it, and a thin umber line over it.
    cloth.band(0,.916,1,1,UMBER)
    cloth.band(0,.934,1,.944,GOLD)
    cloth.band(0,.896,1,.903,UMBER)
    # Both front edges, under the collar band.
    for a,b in ((0,.012),(.988,1)):
        cloth.band(a,0,b,1,UMBER)
    cloth.save('shizune_coat.png')


def sleeve():
    cloth = Cloth(1024,1024,24.,20.)
    cloth.band(.30,.02,.304,.98,DEEP)
    for u,v,size,turn,fill in ((.72,.80,3.7,26,PALE),(.47,.83,3.0,-38,OCHRE),(.60,.60,2.4,70,PALE),(.80,.55,2.0,-30,PALE),(.36,.68,2.0,20,PALE)):
        cloth.leaf(u,v,size,turn,fill)
    # The mouth and the lower edge.
    cloth.band(.885,0,1,1,UMBER)
    cloth.band(.905,0,.925,1,GOLD)
    cloth.band(.855,0,.866,1,UMBER)
    cloth.save('shizune_sleeve.png')


if __name__=='__main__':
    coat()
    sleeve()
