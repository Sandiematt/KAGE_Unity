"""Draft strips of Corrupted Rem's clips, to judge poses before anything is drawn at full size.

  py Tools/kage_combat/corrupted_rem_strip.py FOLDER [Clip ...] [--again]      about 20 s a clip, two clips beside one another; without names the clips that changed since their last draft

FOLDER gets the drafts (half size, one drawing an exposure) and strip-<Clip>.png: every exposure with the frame of the move it begins on. Live frames of a blow have a coloured frame, pale or magenta, and a cross
where the contract says it lands (the game's claw covers up to .95 m from the hand). He faces right, the line is the deck, a tick is a metre. --again makes the strips anew out of the drafts that are there.
Blender waits for one of three places on this computer, all workers together.
"""
import hashlib
import json
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path.insert(0,str(here))
sys.dont_write_bytecode = True
from characters import corrupted_rem
from characters.corrupted_rem_contract import MOVES
from characters.corrupted_rem_lines import exposures

WIDE = corrupted_rem.CHARACTER['canvas']
METRE = corrupted_rem.METRE/(172/corrupted_rem.CHARACTER['size'])         # of a cell


def move_of(key):
    return next((t[key.split('@')[0]] for t in MOVES.values() if key.split('@')[0] in t),None)


def strip(folder, key):
    from PIL import Image, ImageDraw, ImageFont
    font = ImageFont.truetype('arial.ttf',15)
    clip, move = json.loads((folder/f'{key}.json').read_text()), move_of(key)
    drawings, at = clip['drawings'], exposures(move)[0] if move else None
    pictures = [Image.open(folder/f'{key}_{i:02d}.png').convert('RGBA') for i in sorted(set(drawings))]
    boxes = [p.getchannel('A').getbbox() or (0,0,1,1) for p in pictures]
    l, t, r, b = min(x[0] for x in boxes), min(x[1] for x in boxes), max(x[2] for x in boxes), max(x[3] for x in boxes)
    side = pictures[0].width/WIDE                       # pixels of one cell
    ox, oy = pictures[0].width/2, pictures[0].height*.85
    metre = side*METRE
    marks = [(ox+h[5]*metre,oy-h[6]*metre) for h in (move['hits'] if move else ())]
    l, r, t, b = int(min([l]+[m[0]-12 for m in marks]))-6, int(max([r]+[m[0]+12 for m in marks]))+6, int(min([t]+[m[1]-12 for m in marks]))-6, int(max(b,oy))+8
    w, h = r-l, b-t+18
    columns = max(1,min(len(drawings),2400//w))
    sheet = Image.new('RGB',(columns*w,-(-len(drawings)//columns)*h),(222,205,240))
    d = ImageDraw.Draw(sheet)
    for n,i in enumerate(drawings):
        x, y = n%columns*w, n//columns*h
        d.line((x,y+18+oy-t,x+w,y+18+oy-t),fill=(150,120,190),width=2)
        for m in range(-3,5):
            px = x+ox-l+m*metre
            if x<px<x+w:
                d.line((px,y+18+oy-t,px,y+18+oy-t+6),fill=(90,60,130))
        sheet.paste(pictures[i],(x-l,y+18-t),pictures[i]) if (x-l>=0 and y+18-t>=0) else sheet.paste(pictures[i].crop((l,t,r,b)),(x,y+18),pictures[i].crop((l,t,r,b)))
        begins = round(at[n],1) if at else clip['images'][i].get('sourceFrame',n)
        d.text((x+4,y+1),f'{n}: f{begins:g}',fill=(40,15,60),font=font)
        if move:
            end = at[n+1] if n+1<len(at) else move['total']
            for j,hit in enumerate(move['hits']):
                if hit[0]<end and hit[1]+1>begins:
                    colour = (255,40,200) if j in move['doom'] else (255,255,255)
                    d.rectangle((x+1,y+1,x+w-2,y+h-2),outline=colour,width=3)
                    px, py = x+marks[j][0]-l, y+18+marks[j][1]-t
                    d.line((px-9,py,px+9,py),fill=colour,width=3)
                    d.line((px,py-9,px,py+9),fill=colour,width=3)
        d.line((x+w-1,y,x+w-1,y+h),fill=(200,180,225))
    out = folder/f'strip-{key}.png'
    sheet.save(out)
    print(f'{out.as_posix()}  {len(set(drawings))} drawings, {sheet.width} x {sheet.height}')


def mark(key):
    return hashlib.sha1(repr(corrupted_rem.CLIPS[key]).encode()).hexdigest()


def draft(folder, key):
    from takashi_proof import blender
    log = folder/f'log-{key}.txt'
    for old in folder.glob(f'{key}_[0-9][0-9].png'):
        old.unlink()
    if blender(here/'render.py',['--character','CorruptedRem','--draft',key],dict(KAGE_OUT=str(folder.resolve())),log):
        print(f'{key} FAILED\n'+log.read_text(encoding='utf-8',errors='replace')[-2500:])
        return
    (folder/f'{key}.mark').write_text(mark(key))
    log.unlink()
    strip(folder,key)


if __name__=='__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    folder, keys = Path(args[0]), args[1:]
    folder.mkdir(parents=True,exist_ok=True)
    unknown = [k for k in keys if k not in corrupted_rem.CLIPS]
    assert not unknown, f'in no table: {unknown}'
    if '--again' in sys.argv:
        for key in keys or [k for k in corrupted_rem.CLIPS if (folder/f'{k}.json').exists()]:
            strip(folder,key)
    else:
        changed = lambda key: not (folder/f'{key}.mark').exists() or (folder/f'{key}.mark').read_text()!=mark(key)
        with ThreadPoolExecutor(2) as pool:
            list(pool.map(lambda key: draft(folder,key),keys or [k for k in corrupted_rem.CLIPS if changed(k)]))
