"""Draws Soma's cloth: soma_hakama.png, soma_kosode.png and soma_sleeve.png beside this file. Run it with Python, not Blender: python soma_cloth.py

There is no pattern on it. What there is to see is use and care: pleats pressed so often that they are lines, the creases of a garment folded away along the same lines
every night, a knee and an elbow mended with small even stitches, and a hem that has walked the same stair for years.
One leg of the hakama, laid flat: across from the middle of its inner side (0) past the front (.17) and the outside (.5) to the back (.83) and round to the inside again (1),
down from the belt (0) to the hem (1). The kosode: once round the trunk from the back (0) past his right side (.25), the front (.5) and his left; down from the neck.
The sleeve: across from the shoulder (0) to its mouth (1), down from the arm (0) to its lower edge (1).
"""
import sys
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent))
from characters.soma import PLEATS

GOLD, WORN, SHADE, DEEP = (210,172,68), (222,186,86), (168,128,42), (112,82,24)      # as it is where the light falls: the tones of the figure bring it down to his old gold, (184,144,42)
LOW, LOWWORN = (207,168,65), (219,182,82)        # the hakama is a hair deeper than the kosode
LEMON, THREAD = (234,212,106), (250,228,140)
OVER = 3


class Cloth:
    def __init__(self, wide, tall, paint):
        self.size = wide, tall
        self.im = Image.new('RGB',(wide*OVER,tall*OVER),paint)
        self.pen = ImageDraw.Draw(self.im)

    def at(self, u, v):
        return u*self.size[0]*OVER, v*self.size[1]*OVER

    def line(self, points, wide, paint):
        self.pen.line([self.at(*p) for p in points],fill=paint,width=max(1,round(wide*OVER)),joint='curve')

    def wedge(self, u, v0, v1, w0, w1, paint, lean=0.):
        """A line that swells: from w0 to w1 pixels broad."""
        (x,y0), (x1,y1) = self.at(u,v0), self.at(u+lean,v1)
        self.pen.polygon([(x-w0*OVER/2,y0),(x+w0*OVER/2,y0),(x1+w1*OVER/2,y1),(x1-w1*OVER/2,y1)],fill=paint)

    def stitches(self, a, b, count, wide, paint, part=.56):
        """A running stitch from a to b."""
        for i in range(count):
            s, t = (i+.5-part/2)/count, (i+.5+part/2)/count
            self.line([(a[0]+(b[0]-a[0])*k,a[1]+(b[1]-a[1])*k) for k in (s,t)],wide,paint)

    def patch(self, u0, v0, u1, v1, rows, count, paint, thread):
        """A mended place: a piece of the same cloth laid on, held with rows of small stitches, each row half a stitch on from the last."""
        pick = Random(5)
        rim = [(u0,v0),(u1,v0+.012),(u1-.006,v1),(u0+.006,v1-.010)]
        self.pen.polygon([self.at(*p) for p in rim],fill=paint)
        self.line(rim+rim[:2],3.0,DEEP)
        for r in range(rows):
            v = v0+(v1-v0)*(r+.75)/(rows+.5)
            off = (u1-u0)/count*.5*(r%2)
            self.stitches((u0+.008+off,v+pick.uniform(-.002,.002)),(u1-.012+off*.4,v+.006),count,4.2,thread)

    def worn(self, u, v, ru, rv, paint, strength=150):
        """A place that rubbing has made paler, without an edge."""
        mask = Image.new('L',self.im.size)
        (x,y), (a,b) = self.at(u,v), self.at(ru,rv)
        ImageDraw.Draw(mask).ellipse([x-a,y-b,x+a,y+b],fill=strength)
        small = mask.resize((self.size[0]//2,self.size[1]//2)).filter(ImageFilter.GaussianBlur(min(ru*self.size[0],rv*self.size[1])*.22))
        self.im.paste(Image.new('RGB',self.im.size,paint),mask=small.resize(self.im.size,Image.Resampling.BICUBIC))
        self.pen = ImageDraw.Draw(self.im)

    def save(self, name):
        self.im.resize(self.size,Image.Resampling.LANCZOS).save(Path(__file__).with_name(name))


def hakama():
    cloth = Cloth(1536,1024,LOW)
    # Paler where the knee and the seat rub, and toward the hem.
    cloth.worn(.25,.46,.07,.10,LOWWORN,170)
    cloth.worn(.5,1.02,.6,.10,LOWWORN,150)
    # The nightly folds, straight across.
    for v in (.345,.665):
        cloth.line([(0,v),(1,v)],2.2,SHADE)
        cloth.line([(0,v+.006),(1,v+.006)],1.6,LOWWORN)
    for k,u in enumerate(PLEATS):
        cloth.wedge(u,.0,1.,5.,12.,DEEP)
        cloth.wedge(u+.0085,.03,1.,2.,5.,LOWWORN)
    cloth.patch(.365,.60,.455,.735,5,6,(216,178,76),THREAD)
    # The hem: turned up once, and sewn.
    cloth.line([(0,.944),(1,.944)],3.4,SHADE)
    cloth.stitches((0,.930),(1,.930),58,3.6,THREAD,.5)
    cloth.line([(0,.992),(1,.992)],8,DEEP)
    cloth.save('soma_hakama.png')


def kosode():
    cloth = Cloth(1536,768,GOLD)
    cloth.worn(.25,.12,.10,.10,WORN,150)
    cloth.worn(.75,.12,.10,.10,WORN,150)
    # The seam down the back, the one under each arm, and the crease of its fold.
    for u in (.004,.996,.27,.73):
        cloth.line([(u,.0),(u,1)],3.4,SHADE)
    cloth.line([(0,.46),(1,.46)],2.2,SHADE)
    cloth.line([(0,.472),(1,.472)],1.6,WORN)
    cloth.save('soma_kosode.png')


def sleeve():
    cloth = Cloth(768,512,GOLD)
    cloth.line([(.20,0),(.20,1)],3.6,SHADE)
    cloth.worn(.60,.18,.16,.22,WORN,150)
    cloth.line([(.955,0),(.955,1)],3.2,SHADE)
    cloth.stitches((.925,.02),(.925,.98),16,3.6,THREAD,.5)
    cloth.line([(.993,0),(.993,1)],7,DEEP)
    cloth.save('soma_sleeve.png')


if __name__=='__main__':
    hakama()
    kosode()
    sleeve()
