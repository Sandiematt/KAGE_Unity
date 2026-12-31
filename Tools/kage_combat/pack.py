"""Check Blender output, draw contact strips, then write Unity strips with --export.

python pack.py [--character Kage] [--export [--merge]] [--exposures] [--anchors] [--name proof] [Clip ...]
python pack.py --character OrderIronclad --moves
python pack.py --character KageOnikiri --relayer [--into folder] [--poses] Clip ...
python pack.py --character KageShizuka --relayer --like Kage Clip ...

--merge exports the named clips into the manifest that is there. Every other clip keeps its sheet and its entry,
whose moves alone follow the table. Use it to add clips without redrawing approved ones.
--relayer pastes the full-size bald pictures of the named clips over the sheets of the set that is there, each in the place its manifest gives it, and adds
their depth sheets (Depth/<Clip>.png), the poses and the points for effects (layers.py). Nothing else of the set changes. A clip whose drawings are not
those of the manifest is refused. --into writes the result to a folder of its own instead, with only these clips in its manifest and pose file.
--poses with it leaves the sheets alone and takes only the joints and points of render.py --pose-only. --like Kage first
makes the loose pictures of a set that differs from Kage's in sword and scabbard alone out of his (layers.reword), and pastes the clips that are whole.
What is left for Blender is in like_rest.json of the render folder: render.py --approved --rest draws it, then the same command again. It reads the two
approved sets from --old (D:/kage_renders/old), copies of their folders from before anything was pasted, and --relayer keeps the pixels of its own. An --export of a set with layers does all of it for its clips too.
--exposures leaves the in-betweens off the contact strips, for a sheet small enough to keep.
--anchors draws the points for effects (contract.py, ANCHORS) on the contact strips, on cells twice the size: a dot, or a cross where his body hides it.
A fighter with a <game>_reach.json beside this file (Raikon and Act II's own) has every strike held to its hit point: the gap is printed for each hit window, one
over .45 m is a check to look at, and the strike's picture shows the hit point in orange next to the drawn contact in blue.
--moves only copies each clip's moves list from the character file into the exported manifest. It needs no render.
A character with borrow shows clips of another set, the lender: the manifest names them and their moves here, and the game
takes their timing and sheets from the lender's folder. Nothing of them is rendered or packed again.
KAGE_DEST overrides the export folder. Contact strips go to <out>/<name>.png and <out>/<name>-faces.png. KAGE_OUT as in render.py.
"""
import json
import os
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
import characters
import contract
import layers
import played
import stance

root = here.parents[1]
args = sys.argv[1:]
who = characters.pick(args)
CLIPS = who['clips']
frames = Path(os.environ.get('KAGE_OUT') or root/'Temp'/who['out'])
dest = Path(os.environ.get('KAGE_DEST') or root/'Assets/Kage/Art/Sprites'/who.get('dest',''))
export = '--export' in args
merge = '--merge' in args
layered = contract.layered(who)
assert not export or who.get('dest'), who['id']+' is a sample: it has no dest to export to'
FIELDS = (*contract.ANCHORS,contract.HEAD_ANCHOR)      # what the game reads off the drawing on show


def lend(library):
    """Name the clips borrowed from another set, with the moves they show in this one."""
    if not who.get('borrow'):
        return
    lender = next((dest.parent/who['lender']).glob('*_anims.json'))
    lent = {c['id'] for c in json.loads(lender.read_text())['clips']}
    missing = [k for k in who['borrow'] if k not in lent]
    assert not missing, (who['lender'], 'has no', missing)
    library['lender'] = who['lender']
    library['borrowed'] = [dict(id=k,moves=list(moves)) for k,moves in who['borrow'].items()]


if '--moves' in args:
    broken = contract.problems(who)
    assert not broken, broken
    path = dest/who['manifest']
    library = json.loads(path.read_text())
    for clip in library['clips']:
        clip['moves'] = list(CLIPS[clip['id']].get('moves',()))
    lend(library)
    path.write_text(json.dumps(library,separators=(',',':')))
    print('Moves of',len(library['clips']),'clips ->',path)
    sys.exit()
if '--relayer' in args:
    into = Path(args.pop(args.index('--into')+1)) if '--into' in args else dest
    assert layered, who['id']+' keeps its hair: it has no layers'
    pure = '--poses' in args
    old = Path(args.pop(args.index('--old')+1)) if '--old' in args else Path('D:/kage_renders/old')
    model = characters.load(args.pop(args.index('--like')+1)) if '--like' in args else None
    named = [a for a in args if not a.startswith('--')] or list(CLIPS)
    if model:
        named = layers.reword(who,model,frames,frames.parent/model['id'],old,named,FIELDS)
        if not named:
            sys.exit(0)
    gone = [k for k in named if not (frames/f"{k}{'_pose' if pure else ''}.json").exists()]
    if gone:
        print('Not rendered:',*gone)
    sys.exit(1 if layers.relayer(who,frames,dest,into,[k for k in named if k not in gone],FIELDS,pure,old) or gone else 0)
name = args.pop(args.index('--name')+1) if '--name' in args else 'proof'
wanted = [a for a in args if not a.startswith('--')] or list(CLIPS)
missing = [k for k in wanted if not (frames/f'{k}.json').exists()]
if missing:
    print('Not rendered:', *missing)
clips = [json.loads((frames/f'{k}.json').read_text()) for k in wanted if k not in missing]
# mix_sample has no game character, so the contract doesn't apply to it.
library = dict(id=who['id'],character=who.get('game',''),size=who['size'],clips=clips)
if who.get('sub_boss'):
    library['subBoss'] = True
if who.get('game'):
    lacks = contract.incomplete(CLIPS,who.get('sub_boss'))
    print('INCOMPLETE: no '+', '.join(lacks)+' yet. The game uses Death for them.' if lacks else 'Every clip of the contract is there.')
    broken = contract.problems(who)
    assert not broken or not export, broken
    if broken:
        print('BROKEN:',*broken,sep='\n  ')


def merged():
    """The clips of the manifest that is there, with the new ones in it."""
    kept = {c['id']:c for c in json.loads((dest/who['manifest']).read_text())['clips']}
    for key,entry in kept.items():
        entry['moves'] = list(CLIPS[key].get('moves',()))
    kept.update((c['id'],c) for c in clips)
    return list(kept.values())


if export:
    assert not missing and (merge or len(clips)==len(CLIPS)), 'Export needs every clip.'
    if merge:
        library['clips'] = merged()
    lend(library)
    if who.get('game'):
        broken = contract.manifest_problems(library)
        assert not broken, broken
    dest.mkdir(exist_ok=True, parents=True)


def first(clip, k):
    """The place in drawings where an exposure begins."""
    return clip['starts'][k] if 'starts' in clip else -(-k*len(clip['drawings'])//clip['frameCount'])


points = '--anchors' in args
SIZE, GAP = 440 if points else 220, 4   # proof cell, pixels between drawings (one BC7 block)
# Widest sheet. KAGE_SHEET allows a wider one for a set that goes through optimize_sheets.py before it is imported, which holds every sheet to 4096.
WIDTH = int(os.environ.get('KAGE_SHEET') or 8192)
order = [[k for k,d in enumerate(c['drawings']) if k==0 or d!=c['drawings'][k-1]] for c in clips]
if '--exposures' in args:
    order = [[n for n in row if any(first(c,k)==n for k in range(c['frameCount']))] for row,c in zip(order,clips)]
columns = max(map(len,order))
proof = Image.new('RGB',(columns*SIZE,len(clips)*SIZE),'#f1dfbf')
heads = Image.new('RGB',(columns*105,len(clips)*90),'#b9a98e')
draw = ImageDraw.Draw(proof)
problems = 0


def warn(*what):
    global problems
    problems += 1
    print('CHECK', *what)


reaches_file = here/f"{who.get('game')}_reach.json"
reaches = json.loads(reaches_file.read_text()) if reaches_file.exists() else None
# World metres of a sheet unit in the game: SpriteBridge.Draw(). Kage is 1.9 m there and 2.98 units on his sheets, at size 1.07.
METRES = 1.9/2.98*reaches['bodyScale']*1.07/who['size'] if reaches else None


def reach_report(clip):
    """Holds a clip's strikes to the hit points of the moves it shows. Returns the hit points to draw: {exposure: [(label, x, y in cells)]}."""
    marks = {}
    if not reaches:
        return marks
    named = list(CLIPS[clip['id']].get('moves',()))
    shows = [m for m in dict.fromkeys([clip['id']]+named) if m in reaches['moves']]
    for move in named:
        if move not in shows:
            warn(clip['id'],'names',move+', which is no move in his',reaches_file.name)
    if contract.is_attack(clip['id']) and not shows:
        warn(clip['id'],'shows no move in his',reaches_file.name)
    for move in shows:
        for n,(window,gap,k,at) in enumerate(played.hits(clip,reaches['moves'][move],METRES)):
            label = f"{move} {n+1} of {len(reaches['moves'][move]['hits'])}, frames {window['from']} to {window['to']}, {window['point']}"
            if gap is None:
                warn(label+':','no strike of',clip['id'],'is on show')
                continue
            print(f"reach {label}: {window['reach']:.2f} m ahead and {window['height']:.2f} up. "
                  f"Drawn {at[0]:.2f} and {at[1]:.2f} on exposure {k}: gap {gap:+.2f}, height {window['height']-at[1]:+.2f}")
            if abs(gap)>played.MAX_SLIDE:
                warn(label+':','the hit point lies',f'{abs(gap):.2f} m','beyond' if gap>0 else 'short of','the drawing')
            place = .5+window['reach']/5.12/METRES, .15+window['height']/5.12/METRES
            for shown in {k,*(s for s in clip['strikes'] if k in (s,s+1))}:
                marks.setdefault(shown,[]).append((window['point'],*place))
    return marks


COLOURS = dict(eyes='#ff2020', hands='#ff9000', feet='#00a040', knees='#30c0ff', elbows='#c040ff', guard='#ffe000', scabbard='#805020',
               chest='#ff60a0', hips='#ffffff', load='#20c020')


def draw_anchors(sample, spot):
    """The points for effects on one picture of the contact strip. spot turns cell coordinates into its pixels."""
    for field, names in contract.ANCHORS.items():
        found = sample.get(field) or ()
        for i,name in enumerate(names[:len(found)//3]):
            u, v, behind = found[3*i:3*i+3]
            x, y = spot(u,v)
            if behind:
                for w,c in ((4,'#000000'),(2,COLOURS[field])):
                    draw.line((x-4,y-4,x+4,y+4),c,w), draw.line((x-4,y+4,x+4,y-4),c,w)
            else:
                draw.ellipse((x-4,y-4,x+4,y+4),COLOURS[field],'#000000')
            draw.text((x+6,y-6),name if len(names)==1 else name[:-1]+' '+name[-1],COLOURS[field],stroke_width=1,stroke_fill='#000000')


def even(box):
    """Grow a crop box by a transparent rim to whole BC7 blocks."""
    x0, y0, x1, y1 = box[0]-2, box[1]-2, box[2]+2, box[3]+2
    return max(0,x0), max(0,y0), max(0,x0)+-(-(x1-max(0,x0))//4)*4, max(0,y0)+-(-(y1-max(0,y0))//4)*4


def stance_report(clip, drawings):
    """Average turn toward the camera over the drawings of a clip, next to Kage's."""
    found = [stance.average(a) for a in zip(*(clip['images'][i]['stance'] for i in drawings))]
    wanted = stance.KAGE.get(contract.base(clip['id']))
    print(f"stance {clip['id']:<18} hips {found[0]:6.1f}  chest {found[1]:6.1f}  head {found[2]:6.1f}"+
          (f"   Kage {'/'.join(map(str,wanted))}" if wanted else ''))
    return stance.off(who,clip['id'],found)


def shelves(crops, limit):
    """Place the crops on shelves no wider than limit, tallest first. Returns their spots and the size of the page."""
    spots, x, y, shelf, wide = {}, GAP, GAP, 0, 0
    for i in sorted(range(len(crops)), key=lambda i:-crops[i].height):
        c = crops[i]
        if x+c.width+GAP>limit and x>GAP:
            x, y, shelf = GAP, y+shelf+GAP, 0
        spots[i] = x, y
        x, shelf = x+c.width+GAP, max(shelf,c.height)
        wide = max(wide,x)
    return spots, wide, y+shelf+GAP


def sheet(images):
    """Shelf-pack the crops at the width that wastes least. Returns the sheet and a rect per image from the bottom left."""
    boxes = [even(im.getbbox()) for im in images]
    crops = [im.crop(b) for im,b in zip(images,boxes)]
    narrow = max(c.width for c in crops)+2*GAP
    pages = [shelves(crops,limit) for limit in range(narrow,WIDTH+1,16)]
    spots, width, height = min((p for p in pages if p[2]<=WIDTH), key=lambda p:(p[1]*p[2],max(p[1:])))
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


pixels = flat = 0
poses = {}
for row,clip in enumerate(clips):
    key, cell = clip['id'], clip['cellWidth']
    pictures = [Image.open(frames/f'{key}_{i:02d}.png').convert('RGBA') for i in range(len(clip['images']))]
    # The canvas may be wider than the cell. Everything in the manifest counts in cells.
    canvas = max(who['canvas'],CLIPS[key].get('canvas',0))
    middle, floor = .5-canvas/2, .15-.15*canvas
    if clip['images'][0].get('stance'):
        for part, found, wanted in stance_report(clip,clip['drawings']):
            warn(key,'stands',found,'degrees open at the',part,'and not',wanted)
            assert not export or not who.get('game'), (key,part,'is not in Kage\'s stance')
    if (who.get('anchors') or layered) and not all(im.get('hips') for im in clip['images']):
        warn(key,'was rendered without the points for effects')
        assert not export, (key,'has no points for effects')
    marks = reach_report(clip)
    count = clip['frameCount']
    keys = {first(clip,k):k for k in range(count)}
    for column,n in enumerate(order[row]):
        i = clip['drawings'][n]
        im, sample = pictures[i], clip['images'][i]
        x, y = column*SIZE, row*SIZE
        draw.line((x,y+SIZE*.85,x+SIZE-1,y+SIZE*.85),'#b38269')
        small = im.resize((SIZE,SIZE),Image.Resampling.LANCZOS)
        proof.paste(small,(x,y),small)
        k = keys.get(n)
        strike = k in clip['strikes']

        def spot(u, v):
            return x+(u-middle)/canvas*SIZE, y+(1-(v-floor)/canvas)*SIZE
        if points:
            draw_anchors(sample,spot)
        for label,u,v in marks.get(k,()):
            px, py = spot(u,v)
            draw.line((*spot(*sample['contact']),px,py),'#e06000')
            draw.line((px-5,py,px+5,py),'#e06000',2), draw.line((px,py-5,px,py+5),'#e06000',2)
            draw.text((px+7,py-5),label,'#e06000')
        draw.text((x+4,y+2),f'{key} {n}'+(f' [{k}]' if k is not None else '')+(' STRIKE' if strike else ''),
                  '#a01020' if strike else '#442b30' if k is not None else '#9a8a80')
        if strike:
            cx, cy = x+(sample['contact'][0]-middle)/canvas*SIZE, y+(1-(sample['contact'][1]-floor)/canvas)*SIZE
            draw.ellipse((cx-4,cy-4,cx+4,cy+4),outline='#0070d0',width=2)
            if sample['contact'][0] < who['front']:
                warn(key,n,'strike contact is not in front of the fighter',sample['contact'])
        size = im.width
        ex, ey = round((sample['eye'][0]-middle)/canvas*size), round((1-(sample['eye'][1]-floor)/canvas)*size)
        r = size/canvas/512
        close = im.crop(tuple(round(v) for v in (ex-78*r,ey-54*r,ex+27*r,ey+36*r))).resize((105,90),Image.Resampling.LANCZOS)
        heads.paste(close,(column*105,row*90),close)
    for i,(im,sample) in enumerate(zip(pictures,clip['images'])):
        size, box = im.width, im.getbbox()
        r = size/canvas/512
        if not box or min(box[:2])<=0 or max(box[2:])>=size:
            warn(key,i,'touches the cell edge',box)
        for label in ('Blade_Hilt','Blade_Tip','Off_Hilt','Off_Tip','contact','pivot'):
            u, v = sample.get(label,(.5,.5))
            if not (0<=(u-middle)/canvas<=1 and 0<=(v-floor)/canvas<=1):
                warn(key,i,label,'outside the cell',sample[label])
        ex, ey = round((sample['eye'][0]-middle)/canvas*size), round((1-(sample['eye'][1]-floor)/canvas)*size)
        n = round(8*r)
        whites = sum(min(im.getpixel((u,v)))>220 for u in range(max(0,ex-n),min(size,ex+n)) for v in range(max(0,ey-n),min(size,ey+n)))
        if whites<4*r*r and sample.get('eyeFacing',True) and 'dies' not in CLIPS[key]:
            warn(key,i,'eye is covered',whites)
        # Ignore sparse subpixel coverage around the inverted hull.
        solid = im.getchannel('A').point(lambda a: 255 if a>=128 else 0).getbbox()
        if sample['grounded'] and abs(size-solid[3]-size*.15)>2*r:
            warn(key,i,'ground is off by',round(size-solid[3]-size*.15,1))
    if export:
        assert pictures[0].width==round(cell*canvas), (key,'is a draft render')
        page, rects = sheet(pictures)
        assert max(page.size)<=WIDTH, (key,page.size)
        pixels += page.width*page.height
        page.save(dest/clip['fileName'])
        for sample,rect in zip(clip['images'],rects):
            sample.update(rect)
        if layered:
            flat += layers.write_depth(dest,key,clip['images'],np.asarray(page.getchannel('A')),frames)
            poses[key] = layers.pose_bytes(clip['images'])
    for sample in clip['images']+clip['frames']:
        sample.pop('eyeFacing',None)
        sample.pop('eye',None), sample.pop('grounded',None), sample.pop('stance',None), sample.pop('pose',None)
    for sample in clip['frames']:
        for field in FIELDS:
            sample.pop(field,None)      # the game reads them off the drawing on show, in images

proof.save(frames/f'{name}.png')
heads.save(frames/f'{name}-faces.png')
print(f"{len(clips)} clips, {sum(len(c['images']) for c in clips)} drawings, {problems} checks to look at ->", frames/f'{name}.png')
if export:
    with layers.locked(dest):
        if merge:
            library['clips'] = merged()     # another pack of this set may have written meanwhile
        if layered:
            layers.keep_poses(dest,who,poses,[c['id'] for c in library['clips']])
        layers.replace(dest/who['manifest'],json.dumps(library,separators=(',',':')).encode())
    print(f'Sheets take {pixels/2**20:.0f} MB as BC7'+(f', their depth {flat/2**20:.1f} MB as BC4' if layered else ''))
