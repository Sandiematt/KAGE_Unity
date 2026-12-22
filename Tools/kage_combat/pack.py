"""Check Blender output, draw contact strips, then write Unity strips with --export.

python pack.py [--character Kage] [--export] [--name proof] [Clip ...]

KAGE_DEST overrides the export folder. Contact strips go to <out>/<name>.png and <out>/<name>-faces.png. KAGE_OUT as in render.py.
"""
import json
import os
import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
import characters
import contract

root = here.parents[1]
args = sys.argv[1:]
who = characters.pick(args)
CLIPS = who['clips']
frames = Path(os.environ.get('KAGE_OUT') or root/'Temp'/who['out'])
dest = Path(os.environ.get('KAGE_DEST') or root/'Assets/Kage/Art/Sprites'/who['dest'])
export = '--export' in args
name = args.pop(args.index('--name')+1) if '--name' in args else 'proof'
wanted = [a for a in args if not a.startswith('--')] or list(CLIPS)
missing = [k for k in wanted if not (frames/f'{k}.json').exists()]
if missing:
    print('Not rendered:', *missing)
clips = [json.loads((frames/f'{k}.json').read_text()) for k in wanted if k not in missing]
# mix_sample has no game character, so the contract doesn't apply to it.
library = dict(id=who['id'],character=who.get('game',''),size=who['size'],clips=clips)
if export and who.get('game'):
    broken = contract.problems(who)
    assert not broken, broken
if export:
    assert not missing and len(clips)==len(CLIPS), 'Export needs every clip.'
    if who.get('game'):
        broken = contract.manifest_problems(library)
        assert not broken, broken
    dest.mkdir(exist_ok=True, parents=True)

SIZE, GAP, WIDTH = 220, 4, 8192   # proof cell, pixels between drawings (one BC7 block), widest sheet
order = [[k for k,d in enumerate(c['drawings']) if k==0 or d!=c['drawings'][k-1]] for c in clips]
columns = max(map(len,order))
proof = Image.new('RGB',(columns*SIZE,len(clips)*SIZE),'#f1dfbf')
heads = Image.new('RGB',(columns*105,len(clips)*90),'#b9a98e')
draw = ImageDraw.Draw(proof)
problems = 0


def warn(*what):
    global problems
    problems += 1
    print('CHECK', *what)


def even(box):
    """Grow a crop box by a transparent rim to whole BC7 blocks."""
    x0, y0, x1, y1 = box[0]-2, box[1]-2, box[2]+2, box[3]+2
    return max(0,x0), max(0,y0), max(0,x0)+-(-(x1-max(0,x0))//4)*4, max(0,y0)+-(-(y1-max(0,y0))//4)*4


def sheet(images):
    """Shelf-pack the crops, tallest first. Returns the sheet and a rect per image from the bottom left."""
    boxes = [even(im.getbbox()) for im in images]
    crops = [im.crop(b) for im,b in zip(images,boxes)]
    area = sum((c.width+GAP)*(c.height+GAP) for c in crops)
    limit = min(WIDTH, max(max(c.width for c in crops)+2*GAP, int((area*1.1)**.5)))
    spots, x, y, shelf, wide = {}, GAP, GAP, 0, 0
    for i in sorted(range(len(crops)), key=lambda i:-crops[i].height):
        c = crops[i]
        if x+c.width+GAP>limit and x>GAP:
            x, y, shelf = GAP, y+shelf+GAP, 0
        spots[i] = x, y
        x, shelf = x+c.width+GAP, max(shelf,c.height)
        wide = max(wide,x)
    width, height = wide, y+shelf+GAP
    page = Image.new('RGBA',(width,height))
    rects = []
    for i,c in enumerate(crops):
        x, y = spots[i]
        page.paste(c,(x,y))
        cell = images[i].width
        rects.append(dict(rect=[x,height-y-c.height,c.width,c.height],
                          # The feet inside the crop, 0 to 1. They may lie outside it.
                          anchor=[(cell*.5-boxes[i][0])/c.width, (boxes[i][3]-cell*.85)/c.height]))
    return page, rects


pixels = 0
for row,clip in enumerate(clips):
    key, cell = clip['id'], clip['cellWidth']
    pictures = [Image.open(frames/f'{key}_{i:02d}.png').convert('RGBA') for i in range(len(clip['images']))]
    total, count = len(clip['drawings']), clip['frameCount']
    keys = {-(-k*total//count):k for k in range(count)}
    for column,n in enumerate(order[row]):
        i = clip['drawings'][n]
        im, sample = pictures[i], clip['images'][i]
        x, y = column*SIZE, row*SIZE
        draw.line((x,y+SIZE*.85,x+SIZE-1,y+SIZE*.85),'#b38269')
        small = im.resize((SIZE,SIZE),Image.Resampling.LANCZOS)
        proof.paste(small,(x,y),small)
        k = keys.get(n)
        strike = k in clip['strikes']
        draw.text((x+4,y+2),f'{key} {n}'+(f' [{k}]' if k is not None else '')+(' STRIKE' if strike else ''),
                  '#a01020' if strike else '#442b30' if k is not None else '#9a8a80')
        if strike:
            cx, cy = x+sample['contact'][0]*SIZE, y+(1-sample['contact'][1])*SIZE
            draw.ellipse((cx-4,cy-4,cx+4,cy+4),outline='#0070d0',width=2)
            if sample['contact'][0] < who['front']:
                warn(key,n,'strike contact is not in front of the fighter',sample['contact'])
        size = im.width
        ex, ey, r = round(sample['eye'][0]*size), round((1-sample['eye'][1])*size), size/512
        close = im.crop(tuple(round(v) for v in (ex-78*r,ey-54*r,ex+27*r,ey+36*r))).resize((105,90),Image.Resampling.LANCZOS)
        heads.paste(close,(column*105,row*90),close)
    for i,(im,sample) in enumerate(zip(pictures,clip['images'])):
        size, box = im.width, im.getbbox()
        r = size/512
        if not box or min(box[:2])<=0 or max(box[2:])>=size:
            warn(key,i,'touches the cell edge',box)
        for label in ('Blade_Hilt','Blade_Tip','contact','pivot'):
            if not all(0<=v<=1 for v in sample[label]):
                warn(key,i,label,'outside the cell',sample[label])
        ex, ey = round(sample['eye'][0]*size), round((1-sample['eye'][1])*size)
        n = round(8*r)
        whites = sum(min(im.getpixel((u,v)))>220 for u in range(max(0,ex-n),min(size,ex+n)) for v in range(max(0,ey-n),min(size,ey+n)))
        if whites<4*r*r and sample.get('eyeFacing',True) and 'dies' not in CLIPS[key]:
            warn(key,i,'eye is covered',whites)
        # Ignore sparse subpixel coverage around the inverted hull.
        solid = im.getchannel('A').point(lambda a: 255 if a>=128 else 0).getbbox()
        if sample['grounded'] and abs(size-solid[3]-size*.15)>2*r:
            warn(key,i,'ground is off by',round(size-solid[3]-size*.15,1))
    if export:
        assert pictures[0].width==cell, (key,'is a draft render')
        page, rects = sheet(pictures)
        assert max(page.size)<=WIDTH, (key,page.size)
        pixels += page.width*page.height
        page.save(dest/clip['fileName'])
        for sample,rect in zip(clip['images'],rects):
            sample.update(rect)
    for sample in clip['images']+clip['frames']:
        sample.pop('eyeFacing',None)
        sample.pop('eye',None), sample.pop('grounded',None)

proof.save(frames/f'{name}.png')
heads.save(frames/f'{name}-faces.png')
print(f"{len(clips)} clips, {sum(len(c['images']) for c in clips)} drawings, {problems} checks to look at ->", frames/f'{name}.png')
if export:
    (dest/who['manifest']).write_text(json.dumps(library,separators=(',',':')))
    print(f'Sheets take {pixels/2**20:.0f} MB as BC7')
