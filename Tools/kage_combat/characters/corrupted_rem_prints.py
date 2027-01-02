"""Makes the sheets of Corrupted Rem's legs and coat out of the owner's pictures. Plain Python (numpy, Pillow, OpenCV), not Blender:

  py corrupted_rem_prints.py legs coat        corrupted_rem_legs.png and .json out of what corrupted_rem_legs.py says (PRINTS, STAMPS), and the same for the coat

A key is a part in one picture: its outline in the picture's pixels (it goes on under its neighbours), its tones (the first is the ground, the others lie on it as shapes with straight edges), under and
over (paint where the picture shows a neighbour). A print is unrolled on the net of its stance (corrupted_rem_net.py), a stamp keeps its shape.
"""
import importlib
import json
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import cv2
import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
K = 6               # a picture is traced so many times as fine as it is
FINE, OVER = 20, 2  # pixels of a print to a mm, and how much finer it is made
STAMP = 24          # pixels of a stamp to a mm
sys.path.insert(0,str(HERE.parent))
sys.dont_write_bytecode = True
from characters.corrupted_rem_net import HALF, REACH, Net, across, ribs, unit
from characters.corrupted_rem_trace import PICTURE, REFERENCE, TONE, feel, figure
from characters.corrupted_rem_flat import PLACE

kept = {}


def clean(mask, eps, speck):
    """A mask as polygons with straight edges, holes and all, drawn again."""
    found, tree = cv2.findContours(mask.astype(np.uint8),cv2.RETR_CCOMP,cv2.CHAIN_APPROX_NONE)
    out = np.zeros(mask.shape,np.uint8)
    for hole in (False,True):
        for c,t in zip(found,tree[0] if tree is not None else ()):
            if (t[3]>=0)==hole and cv2.contourArea(c)>=speck:
                p = cv2.approxPolyDP(c,eps,True)
                if len(p)>2:
                    cv2.fillPoly(out,[p],0 if hole else 1)
    return out>0


def polygon(points, box, shape):
    m = np.zeros(shape,np.uint8)
    cv2.fillPoly(m,[np.round(np.array([((x-box[0])*K,(y-box[1])*K) for x,y in points])).astype(np.int32)],1)
    return m>0


def traced(key):
    """A key read down to its tones: which tone each pixel has (-1 outside), K times as fine, the tones, and its box in the picture."""
    spots = [*key['outline'],*(p for group in (*key.get('under',()),*key.get('over',())) for p in group[0])]
    xs, ys = zip(*spots)
    wide, high = Image.open(REFERENCE/PICTURE[key['picture']]).size
    box = max(0,int(min(xs))-14), max(0,int(min(ys))-14), min(wide,int(max(xs))+15), min(high,int(max(ys))+15)
    torn, tones = key.get('torn',False), list(key['tones'])
    if (key['picture'],box,torn) not in kept:
        kept[key['picture'],box,torn] = figure(key['picture'],box,torn)
    rgba = kept[key['picture'],box,torn]
    size = (box[2]-box[0])*K, (box[3]-box[1])*K
    paint = cv2.resize((rgba[...,:3]*255).astype(np.float32),size,interpolation=cv2.INTER_CUBIC)
    cover = cv2.resize(rgba[...,3].astype(np.float32),size,interpolation=cv2.INTER_CUBIC)
    paint = cv2.bilateralFilter(cv2.GaussianBlur(paint,(0,0),1.1*K/2).clip(0,255).astype(np.uint8),9,18,9).astype(np.float32)
    seen = {**TONE,**SEEN_AS,**key.get('seen',{})}
    far = np.stack([((feel(paint)-feel(np.array(seen[t],float)))**2).sum(-1) for t in tones],-1)
    q = far.argmin(-1)
    there = (cover>.5)&polygon(key['outline'],box,q.shape)
    whole = clean(there,(.3 if torn else .55)*K,(1.5 if torn else 12.)*K*K)
    out = np.where(whole,0,-1)
    for i in range(1,len(tones)):
        out = np.where(clean((q==i)&there,key.get('eps',.55)*K,key.get('speck',2. if torn else 5.)*K*K)&whole,i,out)
    for group,top in ((key.get('under',()),False),(key.get('over',()),True)):
        for points,tone in group:
            if tone not in tones:
                tones.append(tone)
            here = polygon(points,box,out.shape)
            out = np.where(here if top else here&(out<0),tones.index(tone),out)
    return out, tones, box


# What the brush left of a tone in the picture, where it is not what it is drawn with.
SEEN_AS = dict(ink=(22,16,22),slate=(122,112,150),violet=(139,86,148),linen=(200,180,184))


def reach(key, lab, box, places, ways):
    """How far the part goes behind and before its line at each rib, mm."""
    x0, deck, k = PLACE[key['picture']]
    out = []
    for p,w in zip(places,ways):
        n, two = across(unit(w)), []
        for sign in (-1,1):
            r = np.arange(0,17,.05)
            q = np.asarray(p)+n*sign*r[:,None]
            x, y = np.round((x0+q[:,0]*k-box[0])*K).astype(int), np.round((deck-q[:,1]*k-box[1])*K).astype(int)
            on = (x>=0)&(y>=0)&(x<lab.shape[1])&(y<lab.shape[0])
            hit = np.zeros(len(r),bool)
            hit[on] = lab[y[on],x[on]]>=0
            two.append(r[hit].max() if hit.any() else np.nan)
        out.append(two)
    out = np.array(out)
    for c in (0,1):
        bad = np.isnan(out[:,c])
        if bad.any():
            out[bad,c] = np.interp(np.where(bad)[0],np.where(~bad)[0],out[~bad,c])
    return np.maximum(out,1.2)


def canvas(long):
    """The places of a print's pixels on its net."""
    n, m = round(2*HALF*REACH*FINE)*OVER, round(long*FINE)*OVER
    gx, gy = np.meshgrid((np.arange(n)+.5)/n,(np.arange(m)+.5)/m)
    return np.stack([(gx.ravel()*2-1)*HALF*REACH,-gy.ravel()*long],1), (m,n)


def unrolled(key, lab, tones, box, net, long):
    """The tones of a key on its net: which one each pixel of the print has."""
    x0, deck, k = PLACE[key['picture']]
    p, shape = canvas(long)
    q = net(p)[:,:2]
    x, y = ((x0+q[:,0]*k-box[0])*K).astype(np.float32).reshape(shape), ((deck-q[:,1]*k-box[1])*K).astype(np.float32).reshape(shape)
    return cv2.remap((lab+1).astype(np.uint8),x-.5,y-.5,cv2.INTER_NEAREST,borderValue=0).astype(int)-1


def coloured(layers, cover, by):
    """RGBA of a print, made smaller by so much: flat paint, soft only within the pixel an edge runs through, and paint beyond its edge for what reads between two pixels."""
    im = np.zeros((*cover.shape,3),np.float32)
    for tone,mask in layers:
        im[mask] = TONE[tone] if isinstance(tone,str) else tone
    size = cover.shape[1]//by, cover.shape[0]//by
    a = cv2.resize(cover.astype(np.float32),size,interpolation=cv2.INTER_AREA)
    c = cv2.resize(im*cover[...,None],size,interpolation=cv2.INTER_AREA)/np.maximum(1e-4,a[...,None])
    known = (a>.05).astype(np.uint8)
    _, near = cv2.distanceTransformWithLabels(1-known,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)
    of = np.zeros((near.max()+1,3),np.float32)
    of[near[known>0]] = c[known>0]
    return np.dstack([np.where(known[...,None]>0,c,of[near]),a*255]).round().clip(0,255).astype(np.uint8)


def sheet(name, laid, out):
    """Lays the prints into one sheet: laid is (name, RGBA, what is to be known of it)."""
    width = 2048
    laid = sorted(laid,key=lambda t: -t[1].shape[0])
    x = y = 4
    row, spots = 0, []
    for _,im,_ in laid:
        if x+im.shape[1]+4>width:
            x, y, row = 4, y+row+6, 0
        spots.append((x,y))
        x += im.shape[1]+6
        row = max(row,im.shape[0])
    height = -(-(y+row+4)//64)*64
    page, table = np.zeros((height,width,4),np.uint8), {}
    for (part,im,d),(x,y) in zip(laid,spots):
        h, w = im.shape[:2]
        page[y:y+h,x:x+w] = im
        table[part] = dict(d,uv=[round(x/width,6),round(1-(y+h)/height,6),round((x+w)/width,6),round(1-y/height,6)],px=[x,y,w,h])
    Image.fromarray(page).save(out/f'corrupted_rem_{name}.png',optimize=True)
    (out/f'corrupted_rem_{name}.json').write_text(json.dumps(table,separators=(',',':')).replace('},"','},\n"')+'\n',encoding='utf-8',newline='\n')
    print(name,len(table),'parts',page.shape,(out/f'corrupted_rem_{name}.png').stat().st_size//1024,'KB')


def stamp(key):
    """A part that keeps its shape, cut out of its picture."""
    lab, tones, box = traced(key)
    k = PLACE[key['picture']][2]
    size = max(1,round(lab.shape[1]/K/k*STAMP)), max(1,round(lab.shape[0]/K/k*STAMP))
    a = cv2.resize((lab>=0).astype(np.float32),size,interpolation=cv2.INTER_AREA)
    im = np.zeros((*lab.shape,3),np.float32)
    for i,t in enumerate(tones):
        im[lab==i] = TONE[t]
    c = cv2.resize(im*(lab>=0)[...,None],size,interpolation=cv2.INTER_AREA)/np.maximum(1e-4,a[...,None])
    known = (a>.05).astype(np.uint8)
    _, near = cv2.distanceTransformWithLabels(1-known,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)
    of = np.zeros((near.max()+1,3),np.float32)
    of[near[known>0]] = c[known>0]
    rgba = np.dstack([np.where(known[...,None]>0,c,of[near]),a*255]).round().clip(0,255).astype(np.uint8)
    px, py = key.get('at') or key['outline'][0]
    return rgba, dict(picture=key['picture'],left=round((box[0]-px)/k,3),top=round((py-box[1])/k,3),wide=round(lab.shape[1]/K/k,3),high=round(lab.shape[0]/K/k,3),at=[round(px/k,3),round(py/k,3)],line=[])


def build(name, out=HERE):
    module = importlib.import_module('characters.corrupted_rem_'+name)
    TONE.update(getattr(module,'TONES',{}))
    x0, deck, k = PLACE['side']
    flat = dict(picture='side',left=-HALF*REACH,top=0.,wide=2*HALF*REACH,at=[x0/k,deck/k],line=[])

    def made(item):
        part, key = item
        lab, tones, box = traced(key)
        places, ways, steps, long = module.painted(key)
        wide = reach(key,lab,box,places,ways) if 'on' not in key else reach(key['on'],*(traced(key['on'])[i] for i in (0,2)),places,ways)
        if key.get('more'):
            wide[:,1] += module.OUT
        q = unrolled(key,lab,tones,box,Net(steps,*ribs(places,ways,wide)),long)
        if 'taut' in key:
            (from_,to), (rows,columns) = key['taut'], q.shape
            q[int(from_/long*rows):int(to/long*rows),:int((1-1/REACH)/2*columns)] = -1
        return part, coloured([(t,q==i) for i,t in enumerate(tones)],q>=0,OVER), dict(flat,high=long,reach=[[round(float(v),3) for v in r] for r in wide])

    with ThreadPoolExecutor(6) as pool:
        plain = [(part,np.full((12,round(2*HALF*REACH*12/10),4),(*TONE[tone],255),np.uint8),dict(flat,left=-HALF,wide=2*HALF,high=10.)) for part,tone in getattr(module,'PLAIN',{}).items()]
        sheet(name,[*plain,*pool.map(made,module.PRINTS.items()),*((part,*m) for part,m in zip(module.STAMPS,pool.map(stamp,module.STAMPS.values())))],out)


if __name__=='__main__':
    for name in sys.argv[1:] or ['legs','coat']:
        build(name)
