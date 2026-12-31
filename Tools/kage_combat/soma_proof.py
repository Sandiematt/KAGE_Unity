"""Soma's design sheets (SAN-346).

  python soma_proof.py render <folder> [Clip or Clip:3,5 ...]   those exposures of these clips at full size, without the drawings between them. All that the sheets need by default
  python soma_proof.py others <folder>              Moro and Nagi as they stand, for the line-up, as long as their sheets are not in the project
  python soma_proof.py look <folder> <out.png> Clip:k ...     those exposures side by side on Act III's sky, to work on them
  python soma_proof.py sheets <folder>              Screenshots/review/act3-sprites/soma-design.png and soma-close.png out of what is there

render runs this same file inside Blender: render.py with --draft's exposures and the full resolution.
"""
import json
import os
import subprocess
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
CLIPS = ['Idle:0','Idle@two:0','Kneel@two:4','soma.nothing:3','soma.plumbLine:4,8','soma.heldBreath:4,9','soma.swallow:4,7,10,11','soma.emptyScabbard:4,6,9,12']
SKY, SUN, RIDGES, GROUND = ((210,174,79),(235,212,136),(246,234,184)), (255,251,234), ((220,194,122),(196,165,90)), (74,58,20)


def inside():
    """In Blender."""
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    only = {}
    for i,a in enumerate(sys.argv):
        if ':' in a and i>sys.argv.index('--') and '\\' not in a and '/' not in a:
            name, ks = a.split(':')
            only[name] = [int(k) for k in ks.split(',')]
            sys.argv[i] = name
    for old,new in (("half = draft or '--tween' in args",'half = False'),("if key == 'Idle' and n == 0 and not half",'if False and not half'),
                    ("if not measure and not pose_only and (","if not measure and not pose_only and (key not in ONLY or k in ONLY[key]) and (")):
        assert old in code, old
        code = code.replace(old,new)
    sys.argv.append('--draft')
    # A stance is looked at in four drawings, not in thirty-two.
    sys.path.insert(0,str(here))
    import characters
    for clip in characters.pick(list(sys.argv))['clips'].values():
        if clip.get('pendulum'):
            clip['frames'] = clip['frames'][:1]*2+clip['frames'][8:9]*2
            clip.update({name:clip[name][:4] for name in ('blade','off_blade') if name in clip})
    exec(compile(code,str(path),'exec'),{'__name__':'__main__','__file__':str(path),'ONLY':only})


def render(out, clips, who='Soma'):
    from akari_proof import BLENDER
    run = subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',__file__,'--','--character',who,*(clips or CLIPS)],
                         env={**os.environ,'KAGE_OUT':str(out)},capture_output=True,text=True,encoding='utf-8',errors='replace')
    if run.returncode:
        raise SystemExit(run.stdout[-3000:]+run.stderr[-2000:])


def exposure(out, clip, k):
    from PIL import Image
    entry = json.loads((Path(out)/f'{clip}.json').read_text())
    n, total = entry['frameCount'], len(entry['drawings'])
    starts = entry.get('starts') or [min(total-1,-(-i*total//n)) for i in range(n)]
    return Image.open(Path(out)/f"{clip}_{entry['drawings'][starts[k]]:02d}.png").convert('RGBA')


def scene(wide, tall, floor, sun):
    """Act III's sky behind the fights, small and plain: a sun, two low ridges, and the deck."""
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter
    t = np.linspace(0,1,floor)
    sky = np.stack([np.interp(t,[0,.55,1],[c[k] for c in SKY]) for k in range(3)],1)
    im = Image.fromarray(np.repeat(sky[:,None],wide,1).round().astype('uint8'),'RGB')
    glow = Image.new('L',im.size)
    x, y, r = sun
    ImageDraw.Draw(glow).ellipse([x-r*1.35,y-r*1.35,x+r*1.35,y+r*1.35],fill=70)
    im.paste(Image.new('RGB',im.size,SUN),mask=glow.filter(ImageFilter.GaussianBlur(r*.28)))
    big = Image.new('L',(im.width*2,im.height*2))
    ImageDraw.Draw(big).ellipse([2*(x-r),2*(y-r),2*(x+r),2*(y+r)],fill=235)
    im.paste(Image.new('RGB',im.size,SUN),mask=big.resize(im.size,Image.Resampling.LANCZOS))
    for k,(paint,high) in enumerate(zip(RIDGES,(64,34))):
        line = [(i,floor-high-(16*np.sin(i/170+k*2)+9*np.sin(i/61+k))) for i in range(0,wide+8,8)]
        shape = Image.new('L',(wide*2,floor*2))
        ImageDraw.Draw(shape).polygon([(2*x_,2*y_) for x_,y_ in [(0,floor),*line,(wide,floor)]],fill=255)
        im.paste(Image.new('RGB',im.size,paint),mask=shape.resize(im.size,Image.Resampling.LANCZOS))
    out = Image.new('RGB',(wide,tall),GROUND)
    out.paste(im,(0,0))
    return out.convert('RGBA')


def put(sheet, im, x, floor, scale=1.):
    """A picture on its feet, its hips over x."""
    from PIL import Image
    if scale!=1:
        im = im.convert('RGBa').resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS).convert('RGBA')
    left, top = round(x-im.width/2), round(floor-im.height*.85)
    cut = im.crop((max(0,-left),max(0,-top),im.width,im.height))
    sheet.alpha_composite(cut,(max(0,left),max(0,top)))


def approved(folder):
    """The first drawing of a fighter's stance out of the project's own sheets, 384 px a cell, on a picture tall enough for a naginata: the deck is at .85 of it."""
    from PIL import Image
    folder = here.parents[1]/'Assets/Kage/Art/Sprites'/folder
    entry = next(c for c in json.loads(next(folder.glob('*_anims.json')).read_text(encoding='utf-8'))['clips'] if c['id']=='Idle')
    page = Image.open(folder/entry['fileName']).convert('RGBA')
    (x,y,w,h), (ax,ay) = entry['images'][0]['rect'], entry['images'][0]['anchor']
    out = Image.new('RGBA',(700,700))
    out.alpha_composite(page.crop((x,page.height-y-h,x+w,page.height-y)),(round(350-ax*w),round(595-(1-ay)*h)))
    return out


def sheets(out):
    from akari_proof import words
    from PIL import Image, ImageDraw, ImageFont
    folder = here.parents[1]/'Screenshots/review/act3-sprites'
    light, dark = (246,234,184,255), (70,50,16,255)
    font = lambda size,bold=False: ImageFont.truetype('segoeuib.ttf' if bold else 'segoeui.ttf',size)
    one = lambda clip,k=0: exposure(out,clip,k)
    wide, bands = 2820, []

    def band(tall, sun, title, under=None):
        im = scene(wide,tall,tall-62,sun)
        pen = ImageDraw.Draw(im)
        pen.text((30,20),title,font=font(28,True),fill=dark)
        if under:
            pen.text((30,58),under,font=font(19),fill=dark)
        bands.append(im)
        return im, tall-62

    def stands(im, floor, picture, x, name=None, scale=.5):
        put(im,picture,x,floor,scale)
        if name:
            words(im,(x,floor+16),name,20,light)

    im, floor = band(600,(1400,220,112),'Soma, the Silent Blademaster','Act III, fifth sub-boss. All of this sheet is at the scale of the line-up below.')
    stands(im,floor,one('Idle'),760,'Phase 1, One Cut: the stance')
    stands(im,floor,one('Idle@two'),2040,'Phase 2, Two Breaths: the stance')

    # approved() cuts its pictures to 520 by 400 with the deck at 350. Longer weapons want more room.
    row = [(approved('KageCombat'),220,'Kage'),(approved('Roster/Sayo'),480,'Sayo'),(approved('Roster/Raikon'),790,'Raikon'),(approved('Roster/Gonryu'),1140,'Gonryu'),
           (approved('Roster/Shizune'),1450,'Shizune'),(exposure(Path(out).parent/'Moro','Idle',0),1790,'Moro'),(exposure(Path(out).parent/'Nagi','Idle',0),2130,'Nagi'),(one('Idle'),2385,'Soma, One Cut')]
    def others(im, floor, change=lambda p: p, named=True):
        for p,x,name in row:
            stands(im,floor,change(p),x,None,.5 if p.width>700 else 1)
            if named:
                words(im,(x,floor+16),name,20,light)
        stands(im,floor,change(one('Idle@two')),2640,'Two Breaths' if named else None)
    im, floor = band(560,(860,170,96),'Beside the others')
    others(im,floor)
    im, floor = band(470,(860,150,84),'By the outline alone')
    def black(p):
        flat = Image.new('RGBA',p.size,(30,22,10,255))
        flat.putalpha(p.getchannel('A'))
        return flat
    others(im,floor,black,False)

    im, floor = band(560,(920,190,96),'The lie and the truth','The hand goes to the grip in both. While he stands in one line nothing comes. When light shows between his feet, the cut is on its way.')
    stands(im,floor,one('soma.nothing',3),500,'Nothing: the feint. His feet stay together')
    stands(im,floor,one('soma.plumbLine',4),1330,'Plumb Line: the foot has moved')
    stands(im,floor,one('soma.plumbLine',8),2130,'It has come down. The blade stays there')

    im, floor = band(500,(1330,180,92),'Signature of phase 1: The Held Breath','He waits until everything else has stopped. One foot, one level cut, the longest he has.')
    stands(im,floor,one('soma.heldBreath',4),760,'The breath, held')
    stands(im,floor,one('soma.heldBreath',9),1880,'The cut')

    im, floor = band(620,(1430,210,104),'Signature of phase 2: The Swallow Turns','Down on the place where Kage stands. The blade stops over the deck, turns over, and goes back up the line it came by.')
    stands(im,floor,one('soma.swallow',4),400,'The first breath')
    stands(im,floor,one('soma.swallow',7),1080,'Down, to a hand over the deck')
    stands(im,floor,one('soma.swallow',10),1780,'The second breath')
    stands(im,floor,one('soma.swallow',11),2430,'and up through him')

    im, floor = band(600,(1560,170,96),'The phase change: The Empty Scabbard','Who throws his scabbard away does not mean to put the sword back.')
    stands(im,floor,one('soma.emptyScabbard',4),500,'It comes off his back')
    stands(im,floor,one('soma.emptyScabbard',6),1230,'and goes along the deck: jump it')
    stands(im,floor,one('soma.emptyScabbard',9),1840,'The cord ties back his sleeves')
    stands(im,floor,one('soma.emptyScabbard',12),2430,'The hand that never touched it draws')

    im, floor = band(400,(1840,150,80),'Beaten','Both knees, both hands empty. The odachi lies with its grip toward Kage.')
    stands(im,floor,one('Kneel@two',4),1410,'The kneel')

    whole = Image.new('RGB',(wide,sum(b.height for b in bands)))
    y = 0
    for b in bands:
        whole.paste(b.convert('RGB'),(0,y))
        y += b.height
    whole.save(folder/'soma-design.png')
    # Close: larger than in the game, both stances.
    im = scene(2300,1400,1330,(1010,400,215))
    put(im,one('Idle'),480,1330,1.42)
    put(im,one('Idle@two'),1570,1330,1.42)
    words(im,(480,1348),'One Cut',26,light)
    words(im,(1570,1348),'Two Breaths',26,light)
    im.convert('RGB').save(folder/'soma-close.png')


def look(out, to, names, scale=1.):
    wide = [exposure(out,*(n.split(':')[0],int(n.split(':')[1]))) for n in names]
    step = round(max(p.width for p in wide)*.62*scale)
    floor = round(max(p.height for p in wide)*.85*scale)
    im = scene(step*len(wide)+120,floor+50,floor,(step//2,floor//3,90))
    for i,p in enumerate(wide):
        put(im,p,60+step*(i+.5),floor,scale)
    im.convert('RGB').save(to)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    elif sys.argv[1]=='render':
        render(sys.argv[2],sys.argv[3:])
    elif sys.argv[1]=='others':
        for who in ('Moro','Nagi'):
            render(Path(sys.argv[2])/who,['Idle:0'],who)
    elif sys.argv[1]=='look':
        look(sys.argv[2],sys.argv[3],sys.argv[4:])
    else:
        sheets(sys.argv[2])
