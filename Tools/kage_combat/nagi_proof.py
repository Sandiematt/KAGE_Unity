"""Nagi's design sheets (SAN-345).

  python nagi_proof.py render <folder> [Clip ...]   every exposure of these clips at full size, without the drawings between them. All that the sheets need by default
  python nagi_proof.py sheets <folder>              Screenshots/review/act3-sprites/nagi-design.png and nagi-close.png out of what is there

Gonryu and Shizune stand in the line-up out of their own proof renders (OTHERS), as long as their sheets are not in the project.

render runs this same file inside Blender: render.py with --draft's exposures and the full resolution.
"""
import json
import os
import subprocess
import sys
from math import cos, hypot, pi, sin, tau
from pathlib import Path

here = Path(__file__).resolve().parent
CLIPS = ['Idle','Idle@hush','Kneel','nagi.vow','nagi.tollLow','nagi.toll','nagi.tollHigh','nagi.eveningBell','nagi.deadCalm']
SKY, SUN, RIDGES, GROUND, WORDS = ((210,174,79),(235,212,136),(246,234,184)), (255,251,234), ((220,194,122),(196,165,90)), (74,58,20), (60,42,14)


def inside():
    """In Blender."""
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    for old,new in (("half = draft or '--tween' in args",'half = False'),("if key == 'Idle' and n == 0 and not half",'if False and not half')):
        assert old in code, old
        code = code.replace(old,new)
    sys.argv.append('--draft')
    # A stance is looked at in four drawings, not in thirty-two.
    sys.path.insert(0,str(here))
    from characters import nagi
    for clip in nagi.CLIPS.values():
        if clip.get('pendulum'):
            clip['frames'] = clip['frames'][:1]*2+clip['frames'][8:9]*2
    exec(compile(code,str(path),'exec'),{'__name__':'__main__','__file__':str(path)})


def render(out, clips):
    from akari_proof import BLENDER
    run = subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',__file__,'--','--character','Nagi',*(clips or CLIPS)],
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


OTHERS = {'Gonryu':'D:/kage_renders/gonryu/f/Idle', 'Shizune':'D:/kage_shizune_work/a/Idle'}
DRAFTS = {'Shizune':1.}      # drawn at half size already
M = 384/3.264           # pixels to a metre of the street on the design sheet
INK, VERD, LIT = (22,52,46), (74,156,132), (232,248,236)      # the ink, the body and the core of a ring


class Brush:
    """Lines whose breadth swells and thins, on a layer three times too large."""
    def __init__(self, size):
        from PIL import Image, ImageDraw
        self.size = size
        self.im = Image.new('RGBA',(size[0]*3,size[1]*3))
        self.pen = ImageDraw.Draw(self.im)

    def stroke(self, points, wide, paint, alpha=255):
        """wide: a number of pixels, or a function of how far along the line, 0 to 1."""
        n = len(points)
        left, right = [], []
        for i,(x,y) in enumerate(points):
            (a,b), (c,d) = points[max(0,i-1)], points[min(n-1,i+1)]
            long = hypot(c-a,d-b) or 1
            w = (wide(i/(n-1)) if callable(wide) else wide)*1.5
            nx, ny = -(d-b)/long*w, (c-a)/long*w
            left.append((x*3+nx,y*3+ny)); right.append((x*3-nx,y*3-ny))
        # Piece by piece, so that a line that closes on itself keeps its hole.
        for i in range(n-1):
            self.pen.polygon([left[i],left[i+1],right[i+1],right[i]],fill=(*paint,alpha))

    def onto(self, sheet):
        from PIL import Image
        sheet.alpha_composite(self.im.resize(self.size,Image.Resampling.LANCZOS))


def oval(x, y, rx, ry, turn=0., a0=0., a1=tau, n=120):
    c, s = cos(turn), sin(turn)
    return [(x+rx*cos(a)*c-ry*sin(a)*s,y+rx*cos(a)*s+ry*sin(a)*c) for a in (a0+(a1-a0)*i/n for i in range(n+1))]


def ring(sheet, height, x, floor, way=1):
    """A ring of the bell on its way. Three heights, three shapes: flat on the deck, upright at the breast, leaning like a brow overhead. It is sound: thin, open and
    without a body, with the two before it still fading behind. Akari's are iron."""
    rx, ry, up, turn = dict(low=(.50,.115,.16,0.),mid=(.155,.44,1.19,0.),high=(.44,.15,1.84,-.30*way))[height]
    brush = Brush(sheet.size)
    for k in (3,2,1,0):
        size, fade = 1-.17*k, (255,165,105,60)[k]
        cx, cy = x-way*k*(.30 if height!='low' else .40)*M, floor-up*M*(1 if height!='low' else 1-.12*k)
        line = oval(cx,cy,rx*size*M,ry*size*M,turn)
        # Heavier on the side it is going to.
        swell = lambda t, lean=turn: .55+.45*cos(tau*t+(0 if way>0 else pi)-lean)
        if k<2:
            brush.stroke(line,lambda t: (5.5+7.5*swell(t))*size,INK,fade)
        brush.stroke(line,lambda t: (3.+6.*swell(t))*size,VERD,fade)
        if k==0:
            brush.stroke(line,lambda t: .8+3.0*swell(t),LIT,255)
    if height=='low':
        # It runs on the deck as on water.
        for k in range(3):
            a = x+way*(.62+.13*k)*M
            brush.stroke([(a+way*6*sin(pi*t/8),floor-4-26*(1-.25*k)*sin(pi*t/8)) for t in range(9)],lambda t: 3.2*sin(pi*t),INK,210-50*k)
    brush.onto(sheet)


def hush(sheet, x0, x1, floor):
    """The silent part of the arena. Its edge stands on the deck as one drawn line on each side; within it the water lies level, outside it runs in waves."""
    from PIL import Image
    from PIL import ImageDraw
    veil = Image.new('RGBA',sheet.size)
    pen = ImageDraw.Draw(veil)
    top = 2.7*M         # it has no roof: it thins out over the heads
    for i in range(round(floor-top),floor):
        pen.line([(x0,i),(x1,i)],fill=(196,214,200,round(120*max(0,(i-floor+top)/top)**1.2)))
    sheet.alpha_composite(veil)
    brush = Brush(sheet.size)
    for x,way in ((x0,1),(x1,-1)):
        line = [(x+way*5*sin(t/40*5),floor-2-t/40*2.55*M) for t in range(41)]
        brush.stroke(line,lambda t: 9*(1-t)**.7+.6,INK,235)
        brush.stroke(line,lambda t: 4.4*(1-t)**.7+.2,VERD,255)
        for k in range(5):      # and beside it the breath that stops there
            h = floor-(.35+.42*k)*M
            brush.stroke([(x-way*(8+t*3.2),h-5*sin(t*.55+k)*min(1,t/7)) for t in range(19)],lambda t: 3.2*(1-t)*min(1,t*6),INK,130)
    for k,h in enumerate((8,15,22)):
        brush.stroke([(x0+14+22*k,floor+h),(( x0+x1)/2,floor+h),(x1-14-22*k,floor+h)],lambda t: 2.6*sin(pi*min(1,max(0,t)))**.4+.4,VERD,235-60*k)
        for a,b in ((0,x0-10),(x1+10,sheet.width)):
            line = [(x,floor+h+2.6*sin(x/11+k*1.7)) for x in range(round(a),round(b),3)]
            brush.stroke(line,2.0,(150,118,52),200-50*k)
    brush.stroke([(x0,floor),(x1,floor)],5,VERD,255)
    brush.onto(sheet)


def noise(sheet, x, floor, loud):
    """What Nagi hears, for whoever plays without sound: rings on the deck round Kage's feet, more and wider the louder he is."""
    brush = Brush(sheet.size)
    for k in range(3 if loud else 1):
        r = (.30+.27*k)*M if loud else .17*M
        brush.stroke(oval(x,floor-3,r,r*.20),(4.6-k) if loud else 1.8,INK,230-45*k if loud else 120)
        if loud:
            brush.stroke(oval(x,floor-3,r,r*.20),2.0-.4*k,(236,92,52),255-50*k)
    brush.onto(sheet)


def sheets(out):
    from akari_proof import approved, words
    from PIL import Image, ImageDraw, ImageFont, ImageOps
    folder = here.parents[1]/'Screenshots/review/act3-sprites'
    light, dark = (246,234,184,255), (70,50,16,255)
    font = lambda size,bold=False: ImageFont.truetype('segoeuib.ttf' if bold else 'segoeui.ttf',size)
    one = lambda clip,k=0: exposure(out,clip,k)
    wide, bands = 2080, []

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

    def kage(im, floor, clip, n, x, up=0., flip=True):
        """Kage out of his own sheet: 520 by 400 with the deck at 350."""
        p = approved('KageCombat',clip,n)
        p = ImageOps.mirror(p) if flip else p
        y = round(floor-350-up*M)
        im.alpha_composite(p.crop((0,max(0,-y),520,400)),(round(x-260),max(0,y)))

    im, floor = band(590,(1010,220,110),'Nagi, the Stilled Bell','Act III, fourth sub-boss. All of this sheet is at the scale of the line-up below.')
    stands(im,floor,one('Idle'),250,'Phase 1, The Toll: the stance')
    stands(im,floor,one('nagi.vow',4),800,'The hood falls, the bell goes down')
    stands(im,floor,one('Idle@hush'),1330,'Phase 2, The Hush: the stance')
    stands(im,floor,one('Kneel',4),1830,'Beaten')

    im, floor = band(590,(1040,200,96),'Three rings, three heights','Where the bell hangs is where the ring goes. Each one is a shape of its own.')
    for k,(clip,height,name) in enumerate((('nagi.tollLow','low','Along the floor: jump it'),('nagi.toll','mid','At the breast: parry it, and it goes back'),('nagi.tollHigh','high','Overhead: duck'))):
        x = 10+672*k
        stands(im,floor,one(clip,3),x+150)
        ring(im,height,x+392,floor)
        kage(im,floor,*(('Jump',5,x+565,.62),('Parry',2,x+560,0.),('Crouch',-1,x+565,0.))[k])
        words(im,(x+345,floor+16),name,20,light)

    im, floor = band(600,(1040,190,100),'The signature of each phase, at its widest')
    stands(im,floor,one('nagi.eveningBell',6),200)
    stands(im,floor,one('nagi.eveningBell',8),600,'Evening Bell, The Toll')
    stands(im,floor,one('nagi.deadCalm',6),1290)
    stands(im,floor,one('nagi.deadCalm',8),1640,'Dead Calm, The Hush')

    im, floor = band(590,(560,200,100),'The edge of the hush','Within it the bell is seen and not heard. The rings at his feet are what Nagi hears.')
    x0, x1 = 620, 620+round(7*M)
    hush(im,x0,x1,floor)
    noise(im,x0+150,floor,False)
    noise(im,x1-130,floor,True)
    kage(im,floor,'Walk',2,x0+150,flip=False)
    stands(im,floor,one('Idle@hush'),x0+440)
    kage(im,floor,'Run',3,x1-130)
    kage(im,floor,'Idle',0,250,flip=False)
    for x,name in ((250,'Outside'),(x0+150,'He walks: lost'),(x0+440,'Nagi listens'),(x1-130,'He runs: found')):
        words(im,(x,floor+30),name,20,light)

    im, floor = band(560,(1130,170,96),'Beside the others')
    row = [('KageCombat','Kage',150),('Roster/OrderGuard','Fortress Guard',400)]
    for f,name,x in row:
        im.alpha_composite(approved(f),(x-260,floor-350))
        words(im,(x,floor+16),name,20,light)
    x = 745
    for name,where in OTHERS.items():
        p = Path(where)
        entry = json.loads(p.with_suffix('.json').read_text())
        stands(im,floor,Image.open(p.parent/f"{p.name}_{entry['drawings'][0]:02d}.png").convert('RGBA'),x,name,DRAFTS.get(name,.5))
        x += 400
    stands(im,floor,one('Idle'),1480,'Nagi, The Toll')
    stands(im,floor,one('Idle@hush'),1870,'Nagi, The Hush')
    whole = Image.new('RGB',(wide,sum(b.height for b in bands)))
    y = 0
    for b in bands:
        whole.paste(b.convert('RGB'),(0,y))
        y += b.height
    whole.save(folder/'nagi-design.png')
    # Close: larger than in the game, both stances.
    im = scene(2000,1130,1060,(1010,330,200))
    put(im,one('Idle'),440,1060,1.22)
    put(im,one('Idle@hush'),1400,1060,1.22)
    words(im,(440,1078),'The Toll',26,light)
    words(im,(1400,1078),'The Hush',26,light)
    im.convert('RGB').save(folder/'nagi-close.png')


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    elif sys.argv[1]=='render':
        render(sys.argv[2],sys.argv[3:])
    else:
        sheets(sys.argv[2])
