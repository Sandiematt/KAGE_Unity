"""Validate Blender output, generate contact sheets, then pack with --export."""
from pathlib import Path
import json
import sys
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
frames = root/'Temp/kage-render'
dest = root/'Assets/Kage/Art/Sprites/KageCombat'
order = ['Horizontal','Shield','SwordFight','Thrust','Air','Boxing','Martelo','Chapa','Stride','Roll']
clips = [json.loads((frames/f'{key}.json').read_text()) for key in order if (frames/f'{key}.json').exists()]
data = dict(clips=clips)
export = '--export' in sys.argv
if export:
    assert len(clips) == 10
    dest.mkdir(exist_ok=True, parents=True)
columns = max(len(set(f['sourceFrame'] for f in c['frames'])) for c in clips)
proof = Image.new('RGB',(columns*360,len(clips)*348),'#f1dfbf')
heads = Image.new('RGB',(columns*210,len(clips)*180),'#443e52')
draw = ImageDraw.Draw(proof)
labels = ImageDraw.Draw(heads)
strips = {}
for row,clip in enumerate(clips):
    strip = Image.new('RGBA',(512*clip['frameCount'],512))
    seen = set()
    for i,sample in enumerate(clip['frames']):
        f = sample['sourceFrame']
        im = Image.open(frames/f"{clip['id']}_{f}.png").convert('RGBA')
        box = im.getbbox()
        assert im.size==(512,512) and box and min(box[:2])>0 and max(box[2:])<512, (clip['id'],f,box)
        for label in ('Blade_Hilt','Blade_Tip','contact','pivot'):
            assert all(0<=v<=1 for v in sample[label])
        strip.paste(im,(i*512,0))
        eye = sample.pop('eye')
        height = sample.pop('bootZ')
        if f in seen:
            continue
        col = len(seen)
        seen.add(f)
        x,y = col*360,row*348
        draw.line((x,y+314,x+359,y+314),'#b38269')
        thumbnail = im.crop((16,16,496,480)).resize((360,348),Image.Resampling.LANCZOS)
        proof.paste(thumbnail,(x,y),thumbnail)
        draw.text((x+8,y+8),f"{clip['id']}  /  {f}",'#442b30')
        ex,ey = round(eye[0]*512),round((1-eye[1])*512)
        close = im.crop((ex-78,ey-54,ex+27,ey+36)).resize((210,180),Image.Resampling.LANCZOS)
        heads.paste(close,(col*210,row*180),close)
        labels.text((col*210+4,row*180+3),f"{clip['id']}  {f}",'#fffafa')
        whites = sum(min(im.getpixel((x,y)))>220 for x in range(ex-7,ex+8) for y in range(ey-7,ey+8))
        if whites<4:
            print('Check eye occlusion', clip['id'], f, whites)
        # Ignore sparse subpixel AA coverage around the inverted hull.
        solid = im.getchannel('A').point(lambda a: 255 if a>=128 else 0).getbbox()
        if abs(height)<1e-6 and abs(512-solid[3]-76.8)>1:
            print('Check ground',clip['id'],f,512-solid[3])
    strips[clip['fileName']] = strip

proof.save(frames/'proof.png')
heads.save(frames/'faces.png')
if export:
    for name, strip in strips.items():
        strip.save(dest/name)
    (dest/'kage_combat_anims.json').write_text(json.dumps(data,indent=2))
