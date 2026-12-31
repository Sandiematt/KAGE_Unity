"""Gonryu's sheets for the game, from his full renders. Python with Pillow and NumPy; needs no Blender.

python Tools/kage_combat/gonryu_sheets.py RENDERS STAGE OUT [CELL]

RENDERS is the KAGE_OUT he was rendered into, STAGE the KAGE_DEST of a pack.py --export of them, OUT a folder for the result. CELL is how large a cell of 768 render pixels is in the
sheets. 384 is the half every other set has. His are 316: his bar is 3.7 m long, so his drawings are half as large again as anybody's, and with 384 they would take 260 MiB and not under 180.
Every clip carries the size of its own cell, so the game needs to know nothing about it (SpriteSheetImport).

The drawings are thinned as optimize_sheets.py does it, at 30 a second in his blows too and with every drawing of a strike. A drawing of a blow that looks like an earlier one of its clip
shows that one.
"""
import inspect
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import optimize_sheets as o

# The same choice of drawings, at 30 a second everywhere.
names = dict(vars(o))
source = inspect.getsource(o.select)
assert 'else 34' in source, 'optimize_sheets.py chooses otherwise now'
exec(source.replace('else 34','else 30'),names)
select = names['select']
SAND = (235,212,136,255)


def rates(shown):
    return sum(a!=b for a,b in zip(shown,shown[1:]))


def slot(c, e):
    """The first drawing of an exposure."""
    count, starts = c['frameCount'], c.get('starts')
    return len(c['drawings']) if e>=count else starts[e] if starts else e*len(c['drawings'])//count


def small(im):
    s, b = round(im.width/6), Image.new('RGBA',im.size,SAND)
    b.alpha_composite(im)
    return np.asarray(b.convert('RGB').resize((s,s),Image.BOX),dtype=np.int16)


def shared(c, pics):
    """Which drawing each one is shown by: itself, or an earlier one that nobody could tell from it. Never the one just before it, or the pose would stand still."""
    seen = [small(im) for im in pics]
    body = (np.abs(seen[0]-np.array(SAND[:3])).max(-1)>20).sum()
    by = list(range(len(pics)))
    struck = {c['drawings'][k] for s in c['strikes'] for k in range(slot(c,s),slot(c,s+2))}
    for i in range(2,len(pics)):
        if i in struck:
            continue
        for j in range(i-2,-1,-1):
            if by[j]==j and j!=by[i-1] and (np.abs(seen[i]-seen[j]).max(-1)>40).sum()<.015*body:
                trial = [j if a==i else a for a in by]
                if rates([trial[d] for d in c['drawings']])>=rates([by[d] for d in c['drawings']]):
                    by = trial
                break
    return by


def scaled(im, cell):
    """A picture at the sheet's scale, cut to what is drawn, and where his feet are in it."""
    w = round(im.width*cell/768)
    f = np.asarray(im,dtype=np.float32)/255
    f = np.concatenate([f[...,:3]*f[...,3:],f[...,3:]],-1)
    p = np.stack([np.asarray(Image.fromarray(f[...,k]).resize((w,w),Image.BOX if cell==384 else Image.HAMMING)) for k in range(4)],-1).clip(0,1)
    a = p[...,3:]
    p = np.concatenate([np.where(a>1/512,p[...,:3]/np.maximum(a,1/512),0),a],-1)
    r = Image.fromarray((p.clip(0,1)*255+.5).astype('uint8'))
    x0, y0, x1, y1 = r.getchannel('A').point(lambda v: 255 if v>2 else 0).getbbox()
    x0, y0, x1, y1 = x0-1, y0-1, x1+1, y1+1
    x1, y1 = x1+(x1-x0)%2, y1+(y1-y0)%2
    return r.crop((x0,y0,x1,y1)), [(w*.5-x0)/(x1-x0),(y1-w*.85)/(y1-y0)]


def one(job):
    c, cell, out, renders = job
    kept = select(c)
    pics = [Image.open(Path(renders)/f"{c['id']}_{i:02d}.png").convert('RGBA') for i in kept]
    images = [c['images'][i] for i in kept]
    if c['strikes'] and not c['loop']:
        by = shared(c,pics)
        used = sorted(set(by))
        at = {u:n for n,u in enumerate(used)}
        c['drawings'] = [at[by[d]] for d in c['drawings']]
        pics, images = [pics[u] for u in used], [images[u] for u in used]
    crops = [scaled(im,cell) for im in pics]
    size, rects = o.pack([k.size for k,_ in crops])
    page = Image.new('RGBA',size)
    for (k,anchor),rect,im in zip(crops,rects,images):
        page.paste(k,(rect[0],size[1]-rect[1]-rect[3]))
        im['rect'], im['anchor'] = list(rect), anchor
    c['images'], c['cellWidth'], c['cellHeight'], c['halfScale'] = images, cell, cell, True
    page.save(Path(out)/c['fileName'],compress_level=6)
    blocks = lambda n: -(-size[0]//n)*-(-size[1]//n)*16
    return c, blocks(4), blocks(6), size


def main():
    renders, stage, out = map(Path,sys.argv[1:4])
    cell = int(sys.argv[4]) if len(sys.argv)>4 else 316
    out.mkdir(parents=True,exist_ok=True)
    library = json.loads((stage/'gonryu_anims.json').read_text())
    with ProcessPoolExecutor(4) as pool:
        done = list(pool.map(one,[(c,cell,str(out),str(renders)) for c in library['clips']],chunksize=1))
    library['clips'] = [d[0] for d in done]
    (out/'gonryu_anims.json').write_text(json.dumps(library,separators=(',',':')))
    print(len(done),'clips',sum(len(d[0]['images']) for d in done),'images, BC7 %.1f MiB, ASTC 6x6 %.1f MiB'%(sum(d[1] for d in done)/2**20,sum(d[2] for d in done)/2**20),
          'largest side',max(max(d[3]) for d in done))


if __name__=='__main__':
    main()
