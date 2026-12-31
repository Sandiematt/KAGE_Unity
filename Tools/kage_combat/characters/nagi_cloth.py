"""Draws Nagi's cloth: nagi_robe.png, nagi_sleeve.png and nagi_kesa.png beside this file. Run it with Python, not Blender: python nagi_cloth.py

The robe goes all the way round. Across: 0 is the middle of the breast, .25 the right side (the one we see), .5 the back, .75 the left side. Down: 0 the neck, 1 the hem.
The sleeve: across from the shoulder (0) to its mouth (1), down from the arm (0) to the lower edge (1). Both of its sides carry the same drawing.
Nagi is the calm when the wind drops: waves break along the hem, flatten line by line above it, and at the knee the water lies still.
"""
from math import cos, pi, sin, tau
from pathlib import Path
from PIL import Image, ImageDraw

SAFFRON, PALE, DEEP, RUST = (224,154,26), (250,202,98), (190,114,18), (160,86,16)
SOOT, SOOTLIT, SOOTDARK, BRONZE, SEW = (38,46,42), (62,74,66), (24,30,28), (206,152,72), (150,142,104)
OVER = 3        # drawn this much larger, then shrunk


class Cloth:
    def __init__(self, wide, tall, paint):
        self.size = wide, tall
        self.im = Image.new('RGB',(wide*OVER,tall*OVER),paint)
        self.pen = ImageDraw.Draw(self.im)

    def at(self, u, v):
        return u*self.size[0]*OVER, v*self.size[1]*OVER

    def band(self, u0, v0, u1, v1, paint):
        self.pen.rectangle([self.at(u0,v0),self.at(u1,v1)],fill=paint)

    def line(self, points, paint, width):
        self.pen.line([self.at(*p) for p in points],fill=paint,width=max(1,round(width*OVER)),joint='curve')

    def sea(self, v0, v1, count, rows, line):
        """Waves as a drawn sea has them: rows of round scales, each row over the one behind it, three lines in every scale."""
        wide, tall = self.size[0]*OVER, self.size[1]*OVER
        rx = wide/count/2
        step = (v1-v0)*tall/rows
        ry = step*2.0
        for r in range(rows+2):
            y = v0*tall+step*(r+1)+step*.9
            for c in range(-1,count+1):
                x = (c+.5+.5*(r%2))*2*rx
                for k,(size,fill) in enumerate(((1.,DEEP),(.80,PALE),(.60,DEEP),(.40,PALE),(.20,DEEP))):
                    box = [x-rx*size,y-ry*size,x+rx*size,y+ry*size]
                    self.pen.ellipse(box,fill=fill,outline=RUST if k==0 else None,width=round(line*OVER))

    def swell(self, v, high, count, paint, width):
        """One line of the water: high is how much it still moves, as a share of the cloth."""
        self.line([(i/480,v+high*(abs(sin(pi*count*i/480))**1.6-.5)) for i in range(481)],paint,width)

    def save(self, name):
        self.im.resize(self.size,Image.Resampling.LANCZOS).save(Path(__file__).with_name(name))


def robe():
    cloth = Cloth(2048,1024,SAFFRON)
    for u in (.13,.37,.63,.87):
        cloth.band(u-.0010,.10,u+.0010,.80,DEEP)
    cloth.sea(.838,.93,30,3,2.2)
    cloth.band(0,.60,1,.838,SAFFRON)
    for u in (.13,.37,.63,.87):
        cloth.band(u-.0010,.60,u+.0010,.775,DEEP)
    # The sea lies down.
    for v,high,count,paint,width in ((.822,.022,30,RUST,5.5),(.800,.013,30,DEEP,4.5),(.778,.006,30,DEEP,3.6),(.754,0,1,DEEP,2.8)):
        cloth.swell(v,high,count,paint,width)
    cloth.band(0,.925,1,1,SOOT)
    cloth.band(0,.938,1,.946,BRONZE)
    # Its front edge, right under left.
    cloth.band(.030,0,.038,.93,SOOT)
    cloth.save('nagi_robe.png')


def sleeve():
    cloth = Cloth(1024,1024,SAFFRON)
    cloth.sea(.80,.93,9,3,2.0)
    cloth.band(0,.50,1,.80,SAFFRON)
    for v,high,paint,width in ((.782,.020,RUST,4.5),(.755,.010,DEEP,3.6),(.728,.0,DEEP,2.6)):
        cloth.swell(v,high,9,paint,width)
    cloth.band(0,.925,1,1,SOOT)
    cloth.band(0,.938,1,.947,BRONZE)
    cloth.band(.905,0,1,1,SOOT)
    cloth.band(.925,0,.938,.947,BRONZE)
    cloth.save('nagi_sleeve.png')


def kesa():
    """The surplice: soot, sewn together out of long and short pieces as such a cloth is, and bound at its edge."""
    cloth = Cloth(2048,1024,SOOT)
    count = 13
    for c in range(count):
        a, b = c/count, (c+1)/count
        cuts = [.0,.36,1.] if c%2 else [.0,.68,1.]
        for k,(v0,v1) in enumerate(zip(cuts,cuts[1:])):
            if (c+k)%3==0:
                cloth.band(a,v0,b,v1,(46,56,50))
            for v in (v0,):
                if v>0:
                    cloth.band(a,v-.012,b,v+.012,SOOTLIT)
                    cloth.line([(a,v-.012),(b,v-.012)],SEW,1.6)
                    cloth.line([(a,v+.012),(b,v+.012)],SEW,1.6)
        cloth.band(a-.006,0,a+.006,1,SOOTLIT)
        for s in (-.006,.006):
            cloth.line([(a+s,0),(a+s,1)],SEW,1.6)
    cloth.band(0,.90,1,1,SOOTLIT)
    cloth.band(0,.90,1,.910,BRONZE)
    cloth.save('nagi_kesa.png')


if __name__=='__main__':
    robe()
    sleeve()
    kesa()
