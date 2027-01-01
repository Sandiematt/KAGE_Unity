"""Takashi's design sheets, put together out of the pictures of takashi_proof.py. Run through it: python takashi_proof.py sheets <folder> [design | turnaround]

  takashi-design.png      everybody at the scale of the game on Act III's sky, from Kage to phase III; the same by the outline alone; and his four states, twice as large
  takashi-turnaround.png  him from the front, three quarters, the side and the back, and the two stances of phase I
takashi-weapons.png and takashi-susanoo-parts.png are made by takashi_weapons_proof.py and takashi_susanoo_proof.py.
"""
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path.insert(0,str(here))
from akari_proof import words
from soma_proof import approved, put, scene
from takashi_proof import height, picture

OUT = here.parents[1]/'Screenshots/review/act3-sprites'
LIGHT, DARK = (246,234,184,255), (70,50,16,255)
DECK = 62       # px of deck under a band


def font(size, bold=False):
    from PIL import ImageFont
    return ImageFont.truetype('segoeuib.ttf' if bold else 'segoeui.ttf',size)


def band(wide, tall, sun, title, under=None):
    from PIL import ImageDraw
    im = scene(wide,tall,tall-DECK,sun)
    pen = ImageDraw.Draw(im)
    pen.text((34,22),title,font=font(32,True),fill=DARK)
    if under:
        pen.text((34,66),under,font=font(21),fill=DARK)
    return im, tall-DECK


def at_hips(im, mark, x, floor, sheet, scale):
    """A picture put down by the point of it that is his hips over the deck."""
    from PIL import Image
    im = im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS)
    left, top = round(x-mark[0]*scale), round(floor-mark[1]*scale)
    sheet.alpha_composite(im.crop((max(0,-left),max(0,-top),im.width,min(im.height,sheet.height-top))),(max(0,left),max(0,top)))


def black(im):
    from PIL import Image
    flat = Image.new('RGBA',im.size,(30,22,10,255))
    flat.putalpha(im.getchannel('A').point(lambda a: 255 if a>110 else a))
    return flat


def stacked(bands, name):
    from PIL import Image
    whole = Image.new('RGB',(bands[0].width,sum(b.height for b in bands)))
    y = 0
    for b in bands:
        whole.paste(b.convert('RGB'),(0,y))
        y += b.height
    whole.save(OUT/name)
    print(OUT/name,whole.size)


def phase_two(out):
    """He inside his Susanoo, and where his hips are in that picture."""
    from takashi_susanoo_proof import assembled
    return assembled(picture(out,'susanoo'))


def design(out):
    from PIL import ImageDraw
    wide = 3900
    kage, soma, raikon = approved('KageCombat'), approved('Roster/Soma'), approved('Roster/Raikon')
    his = {view:picture(out,view) for view in ('sheathed','drawn','domain')}
    giant, mark = phase_two(out)
    share = height(his['sheathed'])/height_of(raikon)*100
    row = [(kage,170,'Kage'),(soma,420,'Soma'),(his['sheathed'],760,'Phase I, its start: the sword sheathed'),(his['drawn'],1290,'Phase I, its middle: the sword drawn'),
           (None,2290,'Phase II: inside the Susanoo, which holds the wave blade'),(his['domain'],3270,'Phase III: the domain awakened')]

    def everybody(im, floor, change, named):
        for p,x,name in row:
            if p is None:
                at_hips(change(giant),mark,x,floor,im,.5)
            else:
                put(im,change(p),x,floor,1 if p.width==700 else .5)
            if named:
                words(im,(x,floor+16),name,21,LIGHT)

    tall = round(max(mark[1]*.5,400))+DECK+120
    bands = []
    im, floor = band(wide,tall,(1900,300,150),'Takashi, the Master\'s Flow',f'The boss of Act III. Everybody at the scale of the game. He stands {share:.0f} % as tall as Raikon, from the deck to the tip of the hat.')
    everybody(im,floor,lambda p: p,True)
    bands.append(im)
    im, floor = band(wide,tall-50,(1900,280,140),'By the outline alone')
    everybody(im,floor,black,False)
    bands.append(im)
    im, floor = band(wide,560,(2900,230,110),'His height',f'Nine tenths of Raikon, hat and all: {height(his["sheathed"]):.0f} of his {height_of(raikon):.0f} pixels.')
    pen = ImageDraw.Draw(im)
    for part,name in ((1.,'Raikon'),(.9,'nine tenths')):
        y = round(floor-height_of(raikon)*part)
        for x in range(1180,2560,26):
            pen.line([(x,y),(x+14,y)],fill=DARK,width=2)
        pen.text((2580,y-15),name,font=font(20),fill=DARK)
    for p,x,name in ((kage,1330,'Kage'),(raikon,1690,'Raikon'),(his['sheathed'],2200,'Takashi')):
        put(im,p,x,floor,1 if p.width==700 else .5)
        words(im,(x,floor+16),name,21,LIGHT)
    bands.append(im)
    im, floor = band(wide,760,(1950,300,150),'Twice as large')
    for view,x,name in (('sheathed',560,'Sheathed: both hands free'),('drawn',1650,'Drawn: the ring-guard sword'),('domain',2880,'Domain: plates of light, a clasp that burns, the same sword on fire')):
        put(im,his[view],x,floor,1.)
        words(im,(x,floor+16),name,24,LIGHT)
    bands.append(im)
    stacked(bands,'takashi-design.png')


def height_of(im):
    """Pixels from the deck to the top of a picture of approved(): its deck is at 595 of 700."""
    return 595-im.getchannel('A').point(lambda v: 255*(v>60)).getbbox()[1]


def turnaround(out):
    wide = 3900
    bands = []
    im, floor = band(wide,820,(1950,330,170),'Takashi, turned','Upright, the sword in its scabbard at his left hip.')
    for view,x,name in (('sheathed@front',420,'Front'),('sheathed@threequarter',1130,'Three quarters'),('sheathed@profile',1950,'Side'),('sheathed@backquarter',2800,'Three quarters from behind'),('sheathed@back',3500,'Back')):
        put(im,picture(out,view),x,floor,1.)
        words(im,(x,floor+16),name,24,LIGHT)
    bands.append(im)
    im, floor = band(wide,800,(1950,330,170),'As he stands in the game','Hips 50 and chest 43 degrees toward us, the head in profile: Kage\'s stance, as everybody has it.')
    for view,x,name in (('sheathed',820,'Sheathed'),('drawn',2050,'Drawn'),('susanoo',3300,'Inside the Susanoo, without it')):
        put(im,picture(out,view),x,floor,1.)
        words(im,(x,floor+16),name,24,LIGHT)
    bands.append(im)
    stacked(bands,'takashi-turnaround.png')


def sheets(out, *which):
    for name in which or ('design','turnaround'):
        dict(design=design,turnaround=turnaround)[name](out)
