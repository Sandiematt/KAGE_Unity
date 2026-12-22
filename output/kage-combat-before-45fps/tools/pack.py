"""Check Blender output, draw contact strips, then write Unity strips with --export.

python pack.py [--export] [--name proof] [Clip ...]

Contact strips go to <out>/<name>.png and <out>/<name>-faces.png. KAGE_OUT as in render.py.
"""
import json
import os
import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
from moves import CLIPS

root = here.parents[1]
frames = Path(os.environ.get('KAGE_OUT') or root/'Temp/kage-render')
dest = root/'Assets/Kage/Art/Sprites/KageCombat'
args = sys.argv[1:]
export = '--export' in args
name = args.pop(args.index('--name')+1) if '--name' in args else 'proof'
wanted = [a for a in args if not a.startswith('--')] or list(CLIPS)
missing = [k for k in wanted if not (frames/f'{k}.json').exists()]
if missing:
    print('Not rendered:', *missing)
clips = [json.loads((frames/f'{k}.json').read_text()) for k in wanted if k not in missing]
if export:
    assert not missing and len(clips)==len(CLIPS), 'Export needs every clip.'
    dest.mkdir(exist_ok=True, parents=True)

W, H, LABEL = 330, 330, 16
columns = max(c['frameCount'] for c in clips)
proof = Image.new('RGB',(columns*W,len(clips)*H),'#f1dfbf')
heads = Image.new('RGB',(columns*210,len(clips)*180),'#b9a98e')
draw, labels = ImageDraw.Draw(proof), ImageDraw.Draw(heads)
problems = 0


def warn(*what):
    global problems
    problems += 1
    print('CHECK', *what)


for row,clip in enumerate(clips):
    key, cell = clip['id'], clip['cellWidth']
    strip = Image.new('RGBA',(cell*clip['frameCount'],cell)) if export else None
    for i,sample in enumerate(clip['frames']):
        f = sample['sourceFrame']
        im = Image.open(frames/f'{key}_{f}.png').convert('RGBA')
        size = im.width
        box = im.getbbox()
        if not box or min(box[:2])<=0 or max(box[2:])>=size:
            warn(key,f,'touches the cell edge',box)
        for label in ('Blade_Hilt','Blade_Tip','contact','pivot'):
            if not all(0<=v<=1 for v in sample[label]):
                warn(key,f,label,'outside the cell',sample[label])
        if export:
            assert size==cell, (key,'is a draft render')
            strip.paste(im,(i*cell,0))
        eye, grounded = sample.pop('eye'), sample.pop('grounded')
        x, y = i*W, row*H
        draw.line((x,y+H*.85,x+W-1,y+H*.85),'#b38269')
        small = im.resize((W,H),Image.Resampling.LANCZOS)
        proof.paste(small,(x,y),small)
        mark = ' STRIKE' if i in clip['strikes'] else ''
        draw.text((x+6,y+4),f'{key} [{i}] src {f}{mark}','#a01020' if mark else '#442b30')
        if mark:
            cx, cy = x+sample['contact'][0]*W, y+(1-sample['contact'][1])*H
            draw.ellipse((cx-4,cy-4,cx+4,cy+4),outline='#0070d0',width=2)
            if sample['contact'][0] < .56:
                warn(key,f,'strike contact is not in front of Kage',sample['contact'])
        ex, ey = round(eye[0]*size), round((1-eye[1])*size)
        r = size/512
        close = im.crop(tuple(round(v) for v in (ex-78*r,ey-54*r,ex+27*r,ey+36*r))).resize((210,180),Image.Resampling.LANCZOS)
        heads.paste(close,(i*210,row*180),close)
        labels.text((i*210+4,row*180+3),f'{key} {f}','#201018')
        n = round(8*r)
        whites = sum(min(im.getpixel((u,v)))>220 for u in range(max(0,ex-n),min(size,ex+n)) for v in range(max(0,ey-n),min(size,ey+n)))
        if whites<4*r*r:
            warn(key,f,'eye is covered',whites)
        # Ignore sparse subpixel coverage around the inverted hull.
        solid = im.getchannel('A').point(lambda a: 255 if a>=128 else 0).getbbox()
        if grounded and abs(size-solid[3]-size*.15)>2*r:
            warn(key,f,'ground is off by',round(size-solid[3]-size*.15,1))
    if export:
        strip.save(dest/clip['fileName'])

proof.save(frames/f'{name}.png')
heads.save(frames/f'{name}-faces.png')
print(f'{len(clips)} clips, {problems} checks to look at ->', frames/f'{name}.png')
if export:
    (dest/'kage_combat_anims.json').write_text(json.dumps(dict(clips=clips),indent=2))
