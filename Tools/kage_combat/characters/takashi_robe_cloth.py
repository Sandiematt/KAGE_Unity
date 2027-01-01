"""What is printed on Takashi's hakama: takashi_robe_hakama.png beside this file. Run it with Python, not Blender: python takashi_cloth.py robe

The hakama laid flat: across once round him, from the middle of his back (0) past his right side (.25), the front (.5) and his left (.75); down from the obi (0) to the hem (1).
Dark under the obi and worn paler toward the hem. On the outside of each thigh a gold trim, straight down, and behind it the wave crest.
"""
from math import cos, radians, sin
from random import Random
from PIL import Image, ImageChops, ImageDraw, ImageFilter
from characters.takashi_cloth import CREST, GOLD, INK, Cloth

TOP, LOW = (50,33,40), (92,65,66)       # in the light
TRIM = {-1:99., 1:104.}                 # degrees from the front at which the trim runs down his right side and his left: there it must not peep round the edge of him


def across(deg):
    """Where on the drawing a place lies, degrees from the front toward his left."""
    return .5+deg/360


def hakama():
    cloth = Cloth(2048,1024,TOP)
    wide, tall = cloth.im.size
    fade = Image.new('L',(1,tall))
    fade.putdata([round(255*min(1,max(0,(y/tall-.10)/.86))**1.15) for y in range(tall)])
    cloth.im.paste(Image.new('RGB',cloth.im.size,LOW),mask=fade.resize(cloth.im.size))
    # A faint weave, so that a broad pleat is cloth and not paint.
    pick = Random(7)
    weave = Image.new('L',(256,128))
    weave.putdata([128+pick.randint(-20,20) for _ in range(256*128)])
    weave = weave.filter(ImageFilter.GaussianBlur(.8)).resize(cloth.im.size,Image.Resampling.BICUBIC)
    soft = Image.merge('RGB',[weave.point(lambda v: round(255-abs(v-128)*1.1))]*3)
    cloth.im = ImageChops.multiply(cloth.im,soft)
    cloth.pen = ImageDraw.Draw(cloth.im)
    for side in (-1,1):
        u = across(side*TRIM[side])
        cloth.line([(u,0),(u,1)],29,INK)
        cloth.line([(u,0),(u,1)],21,GOLD)
        size = .098
        for broad,paint in ((33,INK),(24,GOLD)):
            for cx,cy,r,a0,a1 in CREST:
                run = []
                for i in range(41):
                    a = radians(a0+(a1-a0)*i/40)
                    x, y = cx+r*cos(a), cy+r*sin(a)
                    x = max(0,x)
                    run.append((u+side*(.011+size*x),.585+.285*y))
                cloth.line(run,broad,paint)
    cloth.save('takashi_robe_hakama.png')


PRINTS = [hakama]
