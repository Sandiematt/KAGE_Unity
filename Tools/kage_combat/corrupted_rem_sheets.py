"""The five sheets the owner decides on, put together from the views of corrupted_rem_proof.py. Plain Python with Pillow.

  python corrupted_rem_sheets.py views               the views they need, one line for each render command
  python corrupted_rem_proof.py sheets <folder>      proof-phase1.png, -phase2, -phase3, -lineup-384 and -stress in <folder>, from its subfolders big, cell and kage
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

here = Path(__file__).resolve().parent
PICTURES = here.parents[1]/'docs/reference'
PAPER, INK, SOFT = (254,246,240), (38,28,40), (120,104,118)
SKY = ((220,203,241),(158,128,201))         # Act IV's plain purple scene behind a fighter and its floor (ActLook.HollowPoint)
BIG = ['1@front','1@profile','1@back','1@combat','2@front','2@profile','2@combat','2@combat+wisps','3@front','3@front+halo','3@profile','3@combat','3@combat+halo']
STRESS = [f'{p}@{w}' for p in (1,2,3) for w in ('raised','lunge','turned')]
CELLS = ['1@combat','2@combat','3@combat']


def font(size, bold=False):
    return ImageFont.truetype('C:/Windows/Fonts/'+('segoeuib.ttf' if bold else 'segoeui.ttf'),size)


def cut(path, flat=PAPER):
    """A drawing without its empty margin, and where its deck is (the deck is at .85 of every picture)."""
    im = Image.open(path).convert('RGBA')
    box = im.getchannel('A').getbbox()
    return im.crop(box), round(im.height*.85)-box[1]


def row(sheet, items, x, floor, gap):
    """Drawings side by side on one deck, each with its name under it: (picture, deck line in it, name)."""
    d = ImageDraw.Draw(sheet)
    for im, deck, name in items:
        sheet.paste(im,(x,floor-deck),im if im.mode=='RGBA' else None)
        d.text((x+im.width//2,floor+50),name,font=font(34),fill=INK,anchor='ma')
        x += im.width+gap
    return x


def reference(name, tall, box=None):
    im = Image.open(PICTURES/name).convert('RGB')
    im = im.crop(box) if box else im
    return im.resize((round(im.width*tall/im.height),tall),Image.Resampling.LANCZOS)


def phase(folder, number, title, pictures, views):
    """His pictures on the left, ours on the right, figures at one height."""
    items = [(*cut(folder/'big'/f'{v}.png'),name) for v,name in views]
    refs = [(reference(name,round(tall)),label,sole) for name,label,tall,sole in pictures]
    up = max(max(deck for _,deck,_ in items),max(round(im.height*sole) for im,_,sole in refs))
    down = max(max(im.height-deck for im,deck,_ in items),max(round(im.height*(1-sole)) for im,_,sole in refs))
    gap, top = 90, 190
    wide = sum(im.width for im,_,_ in refs)+sum(im.width for im,_,_ in items)+gap*(len(refs)+len(items)+2)+60
    sheet = Image.new('RGB',(wide,top+up+down+130),PAPER)
    d = ImageDraw.Draw(sheet)
    d.text((70,50),title,font=font(64,True),fill=INK)
    floor, x = top+up, 70
    for im, label, sole in refs:
        sheet.paste(im,(x,floor-round(im.height*sole)))
        d.text((x+im.width//2,floor+50),label,font=font(34),fill=SOFT,anchor='ma')
        x += im.width+gap
    d.line([(x,top),(x,floor+down)],fill=(214,200,196),width=4)
    row(sheet,items,x+gap,floor,gap)
    sheet.save(folder/f'proof-phase{number}.png')
    print(f'proof-phase{number}.png',sheet.size)


def lineup(folder):
    """Kage and the three phases at exactly the size of the game's cells, on paper and on the act's purple, and the same pixels four times as large."""
    def cell(path):
        im = Image.open(path).convert('RGBA')
        # as optimize_sheets.py halves a sheet
        return im.resize((im.width//2,im.height//2),Image.Resampling.BOX)
    names = ['Kage','Phase 1','Phase 2','Phase 3']
    cells = [cell(next((folder/'kage').glob('*.png'))),*(cell(folder/'cell'/f'{v}.png') for v in CELLS)]
    boxes = [im.getchannel('A').getbbox() for im in cells]
    gap = 26
    def strip(k, sky):
        pad = 20
        high = max(round(im.height*.85)-b[1] for im,b in zip(cells,boxes))+2*pad+18
        wide = sum(b[2]-b[0] for b in boxes)+gap*3+2*pad
        out = Image.new('RGBA',(wide,high),(*(SKY[0] if sky else PAPER),255))
        floor = high-pad-18
        if sky:
            ImageDraw.Draw(out).rectangle([0,floor,wide,high],fill=(*SKY[1],255))
        x, places = pad, []
        for im,b in zip(cells,boxes):
            out.alpha_composite(im.crop(b),(x,floor-(round(im.height*.85)-b[1])))
            places.append((x+(b[2]-b[0])//2)*k)
            x += b[2]-b[0]+gap
        return out.resize((wide*k,high*k),Image.Resampling.NEAREST).convert('RGB'), places
    small = [strip(1,False)[0],strip(1,True)[0]]
    large, places = strip(3,True)
    wide = max(large.width+140,small[0].width*2+210)
    sheet = Image.new('RGB',(wide,170+small[0].height+170+large.height+110),PAPER)
    d = ImageDraw.Draw(sheet)
    d.text((70,50),'In the game: 384 px cells, the fighting camera',font=font(60,True),fill=INK)
    sheet.paste(small[0],(70,170))
    sheet.paste(small[1],(140+small[0].width,170))
    d.text((70,180+small[0].height),'Actual pixels, on paper and on Act IV\'s purple',font=font(30),fill=SOFT)
    y = 170+small[0].height+160
    sheet.paste(large,(70,y))
    for x,n in zip(places,names):
        d.text((70+x,y+large.height+24),n,font=font(38),fill=INK,anchor='ma')
    d.text((70,y-50),'The same pixels, three times as large',font=font(30),fill=SOFT)
    sheet.save(folder/'proof-lineup-384.png')
    print('proof-lineup-384.png',sheet.size)


def stress(folder):
    rows = [[(*cut(folder/'big'/f'{p}@{w}.png'),n) for w,n in (('raised','Arms raised'),('lunge','Crouched lunge'),('turned','Back turned'))] for p in (1,2,3)]
    gap = 120
    columns = [max(r[k][0].width for r in rows) for k in range(3)]
    highs = [(max(deck for _,deck,_ in r),max(im.height-deck for im,deck,_ in r)) for r in rows]
    sheet = Image.new('RGB',(sum(columns)+gap*4+220,200+sum(a+b+130 for a,b in highs)),PAPER)
    d = ImageDraw.Draw(sheet)
    d.text((70,50),'Hard poses: joints, cloth, shading',font=font(64,True),fill=INK)
    y = 190
    for p,(r,(up,down)) in enumerate(zip(rows,highs),1):
        d.text((70,y+up//2),f'Phase {p}',font=font(44,True),fill=INK)
        x = 300
        for (im,deck,name),w in zip(r,columns):
            sheet.paste(im,(x+(w-im.width)//2,y+up-deck),im)
            d.text((x+w//2,y+up+max(down,40)+14),name,font=font(32),fill=SOFT,anchor='ma')
            x += w+gap
        y += up+down+130
    sheet.save(folder/'proof-stress.png')
    print('proof-stress.png',sheet.size)


def sheets(folder):
    folder = Path(folder)
    tall = Image.open(folder/'big/1@front.png').height/1.3/768*(87.5*768/160.75)          # px his 87.5 mm have in our pictures
    of = lambda px, high: tall*high/px             # a picture of his in which the figure is px high, brought to our size
    phase(folder,1,'Phase 1: Base Corrupted Rem',[('corrupted-rem-ivory-front.png','Your picture, front',of(1485,1536),1497/1536),('corrupted-rem-ivory-turnaround.png','Your turnaround',of(995,1024),1005/1024)],
          [('1@front','Front'),('1@profile','Right profile'),('1@back','Back'),('1@combat','Fighting camera')])
    phase(folder,2,'Phase 2: Advancing Corruption',[('corrupted-rem-ivory-phase2.png','Your picture',of(1485,1536),1497/1536)],
          [('2@front','Front'),('2@profile','Right profile'),('2@combat','Fighting camera'),('2@combat+wisps','With the wisps')])
    phase(folder,3,'Phase 3: Hollow Eclipse Awakening',[('corrupted-rem-ivory-phase3.png','Your picture',of(1215,1536),1510/1536)],
          [('3@front+halo','Front, with the halo'),('3@front','Front'),('3@profile','Right profile'),('3@combat','Fighting camera'),('3@combat+halo','With the halo')])
    lineup(folder)
    stress(folder)


if __name__=='__main__':
    print('big  (--size 3):',*BIG,*STRESS)
    print('cell (--size 1):',*CELLS)
