"""Moro's design sheets (SAN-344).

  python moro_proof.py render <folder> [--half] [Clip or Clip:3,5 ...]    exposures of these clips at full size (or half), without the drawings between them
  python moro_proof.py sheets <folder>                         Screenshots/review/act3-sprites/moro-design.png and moro-close.png out of what is there

render runs this same file inside Blender: render.py with --draft's exposures. The current that is drawn over the pictures here is a sketch of the effect, not a sprite.
"""
import json
import os
import subprocess
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
DRAWN = ('Idle:0','Idle@circuit:0','Kneel:4','Kneel@circuit:4','moro.grounded:3','moro.layTheLine:3,5','moro.longSpan:5,6','moro.shortCircuit:4,8')       # what the sheets show


def inside():
    """In Blender. A clip may be asked for as Clip:3,5: only those exposures are drawn."""
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    full = '--half' not in sys.argv
    if not full:
        sys.argv.remove('--half')
    swaps = [("if key == 'Idle' and n == 0 and not half",'if False and not half')]
    if full:
        swaps.append(("half = draft or '--tween' in args",'half = False'))
    only = {}
    for i,a in enumerate(sys.argv):
        if ':' in a and i>sys.argv.index('--') and '\\' not in a and '/' not in a:
            name, ks = a.split(':')
            only[name] = [int(k) for k in ks.split(',')]
            sys.argv[i] = name
    swaps.append(("if not measure and not pose_only and (","if not measure and not pose_only and (key not in ONLY or k in ONLY[key]) and ("))
    for old,new in swaps:
        assert old in code, old
        code = code.replace(old,new)
    sys.argv.append('--draft')
    names = {'__name__':'__main__','__file__':str(path),'ONLY':only}
    exec(compile(code,str(path),'exec'),names)
    from characters import moro_parts
    lines = {}
    who = names['CLIPS']
    for clip,k,now,side,points,copper,lamp,bells in moro_parts.LOG:
        name = next((n for n,c in who.items() if c is clip),None)
        lines.setdefault(name,{})[f'{k} {side}'] = dict(points=points,copper=copper,lamp=lamp,bells=bells)
    for name,found in lines.items():
        if name:
            (Path(os.environ['KAGE_OUT'])/f'{name}.lines').write_text(json.dumps(found))


def render(out, clips, who='Moro'):
    from akari_proof import BLENDER
    run = subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',__file__,'--','--character',who,*clips],
                         env={**os.environ,'KAGE_OUT':str(out)},capture_output=True,text=True,encoding='utf-8',errors='replace')
    if run.returncode:
        lines = (run.stdout+run.stderr).splitlines()
        first = next((i for i,l in enumerate(lines) if 'Traceback' in l),max(0,len(lines)-30))
        raise SystemExit('\n'.join(lines[first:first+45]))


# ---- the sheets, outside Blender -----------------------------------------------------------------------------------
PX = 768*1.07*1.44/172*.5       # pixels to a millimetre of his at the scale of the game (384 to a cell)
METRE = 49.24/1.44*PX           # and to a metre of the street
CORE, LIVE, GLOW, WARN = (255,255,255), (186,250,222), (30,150,116), (96,54,16)


def picture(out, clip, k=0):
    from PIL import Image
    return Image.open(Path(out)/f'{clip}_{k:02d}.png').convert('RGBA')


def lines(out, clip, k=0):
    return {key.split()[1]:v for key,v in json.loads((Path(out)/f'{clip}.lines').read_text()).items() if key.split()[0]==str(k)}


def jagged(points, seed, wide):
    """A run of current along points (px): bent to and fro, the ends where they are."""
    import numpy as np
    rng = np.random.default_rng(seed)
    p = np.array(points,float)
    run = np.r_[0,np.cumsum(np.hypot(*np.diff(p,axis=0).T))]
    n = max(3,int(run[-1]/13))
    at = np.linspace(0,run[-1],n)
    q = np.stack([np.interp(at,run,p[:,i]) for i in (0,1)],1)
    way = np.gradient(q,axis=0)
    way /= np.maximum(1e-6,np.hypot(*way.T))[:,None]
    off = rng.uniform(-1,1,n)*wide*np.minimum(1,np.minimum(np.arange(n),np.arange(n)[::-1])/1.5)
    return [tuple(v) for v in q+np.stack([-way[:,1],way[:,0]],1)*off[:,None]]


def current(sheet, runs, power=1.):
    """Lay runs of current over a picture: (points, seed, how far it strays, how thick). White at heart, the green of his glaze round it, a dark edge so that it stands on a pale sky."""
    from PIL import Image, ImageDraw, ImageFilter
    big = 2
    glow, edge, live, core = (Image.new('L',(sheet.width*big,sheet.height*big)) for _ in range(4))
    for points,seed,stray,thick in runs:
        p = [(x*big,y*big) for x,y in jagged(points,seed,stray)]
        for layer,more in ((glow,10),(edge,3.4),(live,1.9),(core,0)):
            ImageDraw.Draw(layer).line(p,fill=255,width=max(1,round((thick+more)*big)),joint='curve')
    size = sheet.size
    small = lambda im: im.resize(size,Image.Resampling.LANCZOS)
    for layer,paint,share in ((small(glow.filter(ImageFilter.GaussianBlur(9*big))),(150,246,206),.55*power),(small(edge),GLOW,1),(small(live),LIVE,1),(small(core),CORE,1)):
        sheet.paste(Image.new('RGBA',size,(*paint,255)),mask=layer.point(lambda v: int(v*min(1,share))))


def glow_at(sheet, x, y, r, paint=(196,255,230), power=170):
    from PIL import Image, ImageDraw, ImageFilter
    mask = Image.new('L',sheet.size)
    ImageDraw.Draw(mask).ellipse([x-r,y-r,x+r,y+r],fill=power)
    sheet.paste(Image.new('RGBA',sheet.size,(*paint,255)),mask=mask.filter(ImageFilter.GaussianBlur(r*.5)))


def sheets(out):
    from akari_proof import approved, words
    from shizune_proof import put, scene
    from PIL import Image, ImageDraw
    folder = here.parents[1]/'Screenshots/review/act3-sprites'
    light, dark, wide, bands = (246,234,184,255), (60,42,14,255), 1900, []

    def band(tall, sun, title, under=''):
        im = scene(wide,tall,tall-62,sun)
        for y,text,size in ((26,title,26),(60,under,18)):
            if text:
                left(im,(28,y),text,size,dark)
        bands.append(im)
        return im, tall-62

    def left(im, at, text, size, paint):
        from PIL import ImageFont
        ImageDraw.Draw(im).text(at,text,font=ImageFont.truetype('segoeuib.ttf' if size>20 else 'segoeui.ttf',size),fill=paint)

    def stand(im, clip, k, x, floor, name=None, scale=.5):
        put(im,picture(out,clip,k),x,floor,scale)
        if name:
            words(im,(x,floor+16),name,20,light)
        return lambda p,s=scale*2: (x+p[0]*PX*s,floor-p[1]*PX*s)

    def kage(im, x, floor, flip=True, clip='Idle', n=0):
        from PIL import ImageOps
        p = approved('KageCombat',clip,n)
        im.alpha_composite(ImageOps.mirror(p) if flip else p,(round(x-260),floor-350))

    def along(at, found, a=0., b=1.):
        pts = found['points']+[found['copper']]
        n = len(pts)
        return [at(p) for p in pts[round(a*(n-1)):round(b*(n-1))+1]]

    # 1. The two stances.
    im, floor = band(640,(880,230,95),'Moro, the Conduit Warden','Act III, third sub-boss. All of this sheet is at the scale of the line-up below.')
    stand(im,'Idle',0,470,floor,'Phase 1: Live Line')
    at = stand(im,'Idle@circuit',0,1240,floor,'Phase 2: Short Circuit')
    l = lines(out,'Idle@circuit')
    current(im,[(along(at,l['Left'],.84,.99),3,8,1.),(along(at,l['Right'],.84,.99),5,8,1.)],.7)

    # 2. Beside the others.
    im, floor = band(560,(1240,130,64),'Beside the others')
    for x,f,name in ((150,'KageCombat','Kage'),(360,'Roster/OrderGuard','Fortress Guard'),(590,'Roster/Kasane','Kasane')):
        im.alpha_composite(approved(f),(x-260,floor-350))
        words(im,(x,floor+16),name,20,light)
    put(im,Image.open(Path(out)/'gonryu/Idle_00.png').convert('RGBA'),960,floor,.5)
    words(im,(960,floor+16),'Gonryu',20,light)
    stand(im,'Idle',0,1530,floor,'Moro')

    # 3. A line laid live.
    im, floor = band(560,(880,170,75),'Lay the Line','He lays it out along the deck. The stretch warns first, then it bites. Never the whole road.')
    at = stand(im,'moro.layTheLine',3,430,floor,'Down and back: the tell')
    a = 430+1.45*METRE
    d = ImageDraw.Draw(im)
    for k in range(9):
        px = a+k*1.5*METRE/9
        d.rounded_rectangle([px+2,floor-9,px+13,floor-3],3,fill=(*LIVE,255),outline=(*GLOW,255),width=2)
    words(im,(a+.75*METRE,floor+16),'It warns',20,light)
    x = 1230
    at = stand(im,'moro.layTheLine',5,x,floor)
    a, b = x+1.45*METRE, x+2.95*METRE
    glow_at(im,(a+b)/2,floor-3,60,power=90)
    current(im,[([(a,floor-3),(b,floor-3)],1,4,2.2),([(a+10,floor-22),(b-16,floor-22)],8,8,1.1),(along(at,lines(out,'moro.layTheLine',5)['Right'],.05,.6),11,9,1.)])
    for k,(s,t) in enumerate(((.12,34),(.34,52),(.55,30),(.76,58),(.93,32))):
        px = a+(b-a)*s
        current(im,[([(px,floor-6),(px+5,floor-t*.5),(px-3,floor-t)],20+k,6,.8)],.4)
    kage(im,b+118,floor)
    words(im,((a+b)/2,floor+16),'Live',20,light)
    words(im,(b+118,floor+16),'Safe: beyond it',20,light)

    # 4. Its signature.
    im, floor = band(640,(1790,150,65),'Signature of phase 1: Long Span','Overhead, and all of the line. Come in under his arm, or roll through before it is down.')
    stand(im,'moro.longSpan',5,520,floor,'His whole back bends')
    at = stand(im,'moro.longSpan',6,1130,floor,'It comes over him, 2.9 m wide')
    current(im,[(along(at,lines(out,'moro.longSpan',6)['Right'],.05,.99),4,12,1.)])

    # 5. Grounded.
    im, floor = band(600,(330,170,75),'He strikes his own line','Kage has put the live stretch between them. The lash comes down across it, and the current goes home.')
    x = 760
    at = stand(im,'moro.grounded',3,x,floor,'Grounded: open for two seconds')
    l = lines(out,'moro.grounded',3)
    a, b = x+1.7*METRE, x+3.1*METRE
    tall, short = (at(p) for p in l['Right']['bells'])
    lamp = at(l['Right']['lamp'])
    glow_at(im,*lamp,46,power=150)
    glow_at(im,(a+b)/2,floor-3,60,power=80)
    current(im,[(along(at,l['Right']),2,13,1.6),([(a,floor-5),(b,floor-5)],1,5,2.2),([at(l['Right']['points'][0]),(x+6,floor-215),(x-58,floor-235),tall],6,15,1.8),([(x-10,floor-215),(x+20,floor-300),lamp],9,14,1.6),
                ([tall,(tall[0]-20,tall[1]+22),short],12,10,1.4),([(x+2,floor-200),(x+46,floor-262),(x+66,floor-350)],14,12,1.4)])
    kage(im,b+96,floor)

    # 6. Short Circuit.
    im, floor = band(640,(1790,150,65),'Signature of phase 2: Short Circuit','A copper on either side of Kage, and the current has one way home: through him.')
    stand(im,'moro.shortCircuit',4,520,floor,'Both arms go back')
    at = stand(im,'moro.shortCircuit',8,1060,floor)
    l = lines(out,'moro.shortCircuit',8)
    near, far = (at(l[s]['copper']) for s in ('Right','Left'))
    kage(im,(near[0]+far[0])/2+6,floor)
    y = floor-92
    current(im,[(along(at,l['Right'],.0,.98),3,11,1.),(along(at,l['Left'],.0,.98),7,12,1.),([near,(near[0]+26,floor-46),(near[0]+58,y),(far[0]-40,y-14),(far[0]-14,floor-50),far],5,12,2.6),
                ([near,(near[0]+44,floor-18),(far[0]-44,floor-22),far],9,9,1.6)])
    words(im,((near[0]+far[0])/2,floor+16),'Get out from between them, or jump',20,light)

    # 7. Beaten.
    im, floor = band(500,(880,150,70),'Beaten','The lantern is out.')
    stand(im,'Kneel',4,480,floor,'In phase 1')
    stand(im,'Kneel@circuit',4,1240,floor,'In phase 2')

    whole = Image.new('RGB',(wide,sum(b.height for b in bands)))
    y = 0
    for b in bands:
        whole.paste(b.convert('RGB'),(0,y))
        y += b.height
    whole.save(folder/'moro-design.png')
    # Close: two and a half times the size of a sheet.
    im = scene(3000,1330,1250,(1400,330,190))
    for clip,x,name in (('Idle',760,'Live Line'),('Idle@circuit',2170,'Short Circuit')):
        put(im,picture(out,clip),x,1250,1.2)
        words(im,(x+60,1268),name,28,light)
    im.convert('RGB').save(folder/'moro-close.png')


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    elif sys.argv[1]=='render':
        render(sys.argv[2],sys.argv[3:] or list(DRAWN))
        if not sys.argv[3:]:
            render(Path(sys.argv[2])/'gonryu',['Idle:0'],'Gonryu')          # until his sheets are in the project
    else:
        sheets(sys.argv[2])
