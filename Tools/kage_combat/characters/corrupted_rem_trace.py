"""Traces the parts of Corrupted Rem from the owner's pictures. Plain Python (numpy, Pillow), not Blender:

  py corrupted_rem_trace.py coat legs        builds corrupted_rem_coat.png and .json out of PATTERNS in corrupted_rem_coat.py, and the same for the legs
  py corrupted_rem_trace.py --check coat     beside that, writes what the parts give when they are laid together again next to the picture: <KAGE_OUT>/trace-coat-side.png

A pattern is a dict:
  name, picture   what it is called, and the picture it is traced from: side, wide, back (hollow-rem.png), front (hollow-rem-front.png) or parts (hollow-rem-parts.png)
  outline         a polygon round it, in the picture's own pixels. It may run through the paper: the paper is cut away by itself
  tones           the few flat tones its paint is read down to (TONE). Fewer are better: two for a cloth and the ink, rarely a third. 'dusk>slate': read as the one, painted as the other
  under           [(polygon, tone)]: what goes on beneath its neighbours, where the picture shows something else. So no gap opens when one of them moves
  over            the same, laid on top of what is there: to take out a thing of a neighbour's that lies over it
  paint           as over, but only where the part is: its outline stays
  middle          for a part that turns with the chest: the line down it that moves across when he turns (the edge of the lapel, or his spine), from the belt up
  line            for a part that hangs or bends by itself: the line it was painted along, from its root to its end
  torn            True for a torn hem: the paper also shows in slits and holes that the outside does not reach
  speck           a spot smaller than so many pixels goes to what lies round it
"""
import importlib
import json
import os
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
REFERENCE = HERE.parents[2]/'docs/reference'
FINE = 2.6          # how much finer a part is drawn than the picture it comes from
PICTURE = dict(side='hollow-rem.png',wide='hollow-rem.png',back='hollow-rem.png',front='hollow-rem-front.png',parts='hollow-rem-parts.png')

# His flat tones, sampled from the pictures. ink is every line and the deepest shade: a cloth is ink and its paint, as Takashi's are, and has a light only where the painting has one.
TONE = dict(
    ink=(17,12,17), coat=(74,62,74), coatlit=(92,79,92), cloth=(93,81,95), clothlit=(106,93,107), wrap=(82,70,83), slate=(116,106,143), slatedeep=(68,60,90), slatelit=(134,125,163),
    violet=(139,82,148), violetdeep=(70,36,80), violetlit=(184,120,192), linen=(208,188,190), linendeep=(160,138,146), linenlit=(228,213,212),
    wood=(110,96,108), wooddeep=(70,58,69), rim=(152,134,142), rimlit=(198,180,184), obi=(108,94,120), obideep=(62,52,70), hair=(50,39,48), strand=(196,168,178), white=(250,248,250),
    dusk=(104,90,122), gold=(200,150,70), golddeep=(120,80,34), goldlit=(245,208,120), steel=(190,186,202), steeldeep=(120,116,134), steellit=(236,234,242), iron=(45,43,54), ironlit=(72,69,84), glow=(160,70,235))


# ---- out of the paper ----------------------------------------------------------------------------------------------
def blur(a, r):
    k = np.exp(-.5*(np.arange(-3*r,3*r+1)/r)**2)
    k /= k.sum()
    n = len(k)//2
    for axis in (0,1):
        p = np.pad(a,[(n,n) if i==axis else (0,0) for i in range(a.ndim)],'edge')
        out = np.zeros_like(a,dtype=float)
        for i,w in enumerate(k):
            out += w*np.take(p,np.arange(i,i+a.shape[axis]),axis)
        a = out
    return a


def pieces(mask):
    """The connected pieces of a mask (four neighbours): a number for each, 0 outside."""
    lab, parent, before = np.zeros(mask.shape,int), [0], []
    def find(a):
        while parent[a]!=a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    for y,row in enumerate(mask):
        edge = np.diff(np.concatenate([[0],row.astype(np.int8),[0]]))
        now = []
        for a,b in zip(np.where(edge==1)[0],np.where(edge==-1)[0]):
            own = 0
            for c,d,l in before:
                if c<b and d>a:
                    r = find(l)
                    if own:
                        parent[max(own,r)] = min(own,r)
                        own = min(own,r)
                    else:
                        own = r
            if not own:
                parent.append(len(parent))
                own = len(parent)-1
            now.append((a,b,own))
            lab[y,a:b] = own
        before = now
    return np.array([find(i) for i in range(len(parent))])[lab]


def around(a, by=1):
    out = a
    for _ in range(by):
        out = out|np.roll(out,1,0)|np.roll(out,-1,0)|np.roll(out,1,1)|np.roll(out,-1,1)
    return out


def figure(picture, box, torn=False, near=50, rim=2):
    """What is painted in box, RGBA 0 to 1, without the paper: its edge is as soft as it was painted, and no paper is left in its colour."""
    sheet = Image.open(REFERENCE/PICTURE[picture])
    if picture=='parts':
        a = np.asarray(sheet.convert('RGBA').crop(box)).astype(float)/255
        a[...,3] = np.clip((a[...,3]-.45)/.4,0,1)
        return a
    im = np.asarray(sheet.convert('RGB').crop(box)).astype(float)
    light, warm = im.mean(-1), im[...,0]-im[...,2]
    pure = (light>215)&(warm>14)&(warm<48) if picture!='front' else (light>228)&(np.abs(warm)<9)
    w = pure.astype(float)[...,None]
    there = blur(w,12)
    paper = blur(im*w,12)/np.maximum(1e-3,there)
    paper[there[...,0]<.02] = np.median(im[pure],axis=0) if pure.any() else (247,233,220)
    far = np.sqrt(((im-paper)**2).sum(-1))
    out = far<near
    if not torn:
        lab = pieces(out)
        edge = set(np.unique(np.concatenate([lab[0],lab[-1],lab[:,0],lab[:,-1]])))-{0}
        out &= np.isin(lab,list(edge))
    edge = around(out,rim)&~out
    edge |= ~out&(far<120)&around(out,rim+2)&(im[...,1]>im[...,2]-3)          # a mixture of paint and paper: no violet is that
    solid = ~out&~edge
    paint, known = np.where(solid[...,None],im,0.), solid.copy()
    for _ in range(7):
        total, count = np.zeros_like(paint), np.zeros(known.shape)
        for dy,dx in ((0,1),(0,-1),(1,0),(-1,0),(1,1),(1,-1),(-1,1),(-1,-1)):
            s = np.roll(known,(dy,dx),(0,1))
            total += np.roll(paint,(dy,dx),(0,1))*s[...,None]
            count += s
        new = ~known&(count>0)
        paint[new] = total[new]/count[new][:,None]
        known |= new
    # The line that closes a shape is darker than what it closes.
    near_ = np.stack([np.roll(im,(dy,dx),(0,1)) for dy in (-1,0,1) for dx in (-1,0,1)])
    dark = np.take_along_axis(near_,near_.mean(-1).argmin(0)[None,...,None],0)[0]
    paint = np.where((edge&(dark.mean(-1)<paint.mean(-1)-12))[...,None],dark,paint)
    v = paper-paint
    cover = np.clip(((paper-im)*v).sum(-1)/np.maximum(1,(v**2).sum(-1)),0,1)
    return np.dstack([np.where(solid[...,None],im,paint)/255,np.where(solid,1.,np.where(edge,cover,0.))])


# ---- down to flat tones --------------------------------------------------------------------------------------------
def feel(rgb):
    """Brightness tells the tones of one cloth apart, hue the cloths."""
    l = rgb@np.array((.3,.59,.11))
    return np.stack([l,(rgb[...,0]-rgb[...,1])*1.2,(rgb[...,2]-rgb[...,1])*1.2],-1)


def flat(rgba, tones, speck):
    """The tone each pixel is nearest to, FINE times as fine, and the cover. How near each tone is, is read between the pixels: so an edge runs smoothly and a line one pixel wide stays."""
    h, w = rgba.shape[:2]
    size = round(w*FINE), round(h*FINE)
    far = ((feel(rgba[...,:3]*255)[...,None,:]-feel(np.array([TONE[t.split('>')[0]] for t in tones],float)))**2).sum(-1)
    near = np.exp(-np.sqrt(far)/9.)
    near /= near.sum(-1,keepdims=True)
    big = np.stack([np.asarray(Image.fromarray(near[...,i].astype(np.float32)).resize(size,Image.Resampling.BICUBIC)) for i in range(len(tones))],-1)
    big = blur(big,1)
    q = big.argmax(-1)
    for i in range(len(tones)):
        lab = pieces(q==i)
        small = (np.bincount(lab.ravel())<speck*FINE*FINE)[lab]&(lab>0)
        if small.any():
            other = big.copy()
            other[...,i] = -1
            q = np.where(small,other.argmax(-1),q)
    return q, np.clip(np.asarray(Image.fromarray(rgba[...,3].astype(np.float32)).resize(size,Image.Resampling.BICUBIC)),0,1)


def inside(points, box, shape):
    im = Image.new('L',(shape[1],shape[0]),0)
    ImageDraw.Draw(im).polygon([((x-box[0])*FINE,(y-box[1])*FINE) for x,y in points],fill=255)
    return np.asarray(im)>0


def traced(p):
    """A pattern, cut out and read down: RGBA 0 to 255, and its box in the picture."""
    under, over, tones = p.get('under',()), p.get('over',()), list(p['tones'])
    spots = [*p['outline'],*(q for points,_ in (*under,*over) for q in points)]
    xs, ys = zip(*spots)
    wide, high = Image.open(REFERENCE/PICTURE[p['picture']]).size
    box = max(0,int(min(xs))-14), max(0,int(min(ys))-14), min(wide,int(max(xs))+15), min(high,int(max(ys))+15)
    q, cover = flat(figure(p['picture'],box,p.get('torn',False)),tones,p.get('speck',7.))
    cover = cover*inside(p['outline'],box,q.shape)
    for group,how in ((p.get('paint',()),'paint'),(under,'under'),(over,'over')):
        for points,tone in group:
            if tone not in tones:
                tones.append(tone)
            here = inside(points,box,q.shape)
            here = here if how=='over' else here&(cover<.5) if how=='under' else here&(cover>.05)
            q, cover = np.where(here,tones.index(tone),q), cover if how=='paint' else np.where(here,1.,cover)
    ys, xs = np.where(cover>.02)
    y0, y1, x0, x1 = max(0,ys.min()-3), ys.max()+4, max(0,xs.min()-3), xs.max()+4
    q, cover = q[y0:y1,x0:x1], cover[y0:y1,x0:x1]
    colour = np.array([TONE[t.split('>')[-1]] for t in tones],np.uint8)[q]
    # Its paint goes on a little over its edge, so that the sheet can be read between its pixels.
    known = cover>.35
    for _ in range(6):
        for dy,dx in ((0,1),(0,-1),(1,0),(-1,0)):
            s = np.roll(known,(dy,dx),(0,1))&~known
            colour[s] = np.roll(colour,(dy,dx),(0,1))[s]
            known = known|s
    return np.dstack([colour,(cover*255).astype(np.uint8)]), (box[0]+x0/FINE,box[1]+y0/FINE)


def scale_of(p):
    from characters.corrupted_rem_flat import PLACE
    return p.get('scale') or PLACE[p['picture']][2]


def build(name, out=HERE):
    """Lays the parts of a module into one sheet."""
    module = importlib.import_module('characters.corrupted_rem_'+name)
    laid = []
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(min(6,os.cpu_count() or 2)) as pool:
        cut_out = list(pool.map(traced,module.PATTERNS))
    for p,(rgba,(x0,y0)) in zip(module.PATTERNS,cut_out):
        k = scale_of(p)
        px, py = p.get('pivot') or p['outline'][0]
        mm = lambda q: [round((q[0]-px)/k,3),round((py-q[1])/k,3)]
        # The edges of a part that turns with the chest, row by row: how far ahead its first and its last paint are.
        rows = []
        if 'middle' in p:
            for j in range(4,rgba.shape[0]-4,8):
                on = np.where(rgba[j,:,3]>127)[0]
                if len(on):
                    rows.append([round((py-y0-j/FINE)/k,3),round((x0+on[0]/FINE-px)/k,3),round((x0+on[-1]/FINE-px)/k,3)])
        laid.append((p,rgba,dict(picture=p.get('stands',p['picture']),left=round((x0-px)/k,3),top=round((py-y0)/k,3),wide=round(rgba.shape[1]/FINE/k,3),high=round(rgba.shape[0]/FINE/k,3),
                                 at=[round(px/k,3),round(py/k,3)],line=[mm(q) for q in p.get('line',())],**(dict(middle=[mm(q) for q in p['middle']],rows=rows) if 'middle' in p else {}))))
    width = 2048 if max(r.shape[1] for _,r,_ in laid)<2030 else 4096
    laid.sort(key=lambda t: -t[1].shape[0])
    x = y = 6
    row, spots = 0, []
    for _,rgba,_ in laid:
        if x+rgba.shape[1]+8>width:
            x, y, row = 6, y+row+10, 0
        spots.append((x,y))
        x += rgba.shape[1]+10
        row = max(row,rgba.shape[0])
    height = -(-(y+row+6)//64)*64
    sheet, table = np.zeros((height,width,4),np.uint8), {}
    for (p,rgba,d),(x,y) in zip(laid,spots):
        h, w = rgba.shape[:2]
        sheet[y:y+h,x:x+w] = rgba
        table[p['name']] = dict(d,uv=[round(x/width,6),round(1-(y+h)/height,6),round((x+w)/width,6),round(1-y/height,6)],px=[x,y,w,h])
    Image.fromarray(sheet).save(out/f'corrupted_rem_{name}.png',optimize=True)
    (out/f'corrupted_rem_{name}.json').write_text(json.dumps(table,indent=0),encoding='utf-8',newline='\n')
    print(name,len(table),'parts',sheet.shape)
    return {p['name']:(p,cut) for p,cut in zip(module.PATTERNS,cut_out)}


def check(name, made, picture, to):
    """The parts of one picture laid together again, in the order of PATTERNS, beside the picture."""
    parts = [(p,cut) for p,cut in made.values() if p['picture']==picture]
    order = [p['name'] for p in importlib.import_module('characters.corrupted_rem_'+name).PATTERNS]
    parts.sort(key=lambda t: order.index(t[0]['name']))
    x0, y0 = min(a[1][0] for _,a in parts), min(a[1][1] for _,a in parts)
    x1, y1 = (max(a[1][i]+a[0].shape[1-i]/FINE for _,a in parts) for i in (0,1))
    again = np.full((int((y1-y0)*FINE)+2,int((x1-x0)*FINE)+2,3),(247,233,220),np.uint8)
    for _,(rgba,(x,y)) in parts:
        i, j = round((y-y0)*FINE), round((x-x0)*FINE)
        spot = again[i:i+rgba.shape[0],j:j+rgba.shape[1]]
        spot[:] = np.where(rgba[:spot.shape[0],:spot.shape[1],3:]>127,rgba[:spot.shape[0],:spot.shape[1],:3],spot)
    his = Image.open(REFERENCE/PICTURE[picture]).convert('RGB').crop((int(x0),int(y0),int(x1),int(y1))).resize((again.shape[1],again.shape[0]),Image.Resampling.LANCZOS)
    im = Image.new('RGB',(again.shape[1]*2,again.shape[0]))
    im.paste(his,(0,0))
    im.paste(Image.fromarray(again),(again.shape[1],0))
    im.save(to)
    print(to,im.size)


if __name__=='__main__':
    sys.path.insert(0,str(HERE.parent))
    sys.dont_write_bytecode = True
    names = [a for a in sys.argv[1:] if not a.startswith('--')] or ['head','trunk','sword']          # the coat and the legs are built by corrupted_rem_prints.py
    for name in names:
        made = build(name)
        if '--check' in sys.argv:
            out = Path(os.environ.get('KAGE_OUT','D:/GAME DEV/KAGE/rem_work/paint'))
            for picture in dict.fromkeys(p['picture'] for p,_ in made.values()):
                check(name,made,picture,out/f'trace-{name}-{picture}.png')
