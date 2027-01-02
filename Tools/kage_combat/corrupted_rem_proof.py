"""Corrupted Rem beside the owner's pictures, and his moves as strips.

  py corrupted_rem_proof.py render <folder> [View ...]          views at full size, several Blenders side by side (as many as kage_blender.py lets in). All by default
  py corrupted_rem_proof.py sheets <folder>                     Screenshots/review/act4-rem/rem-*.png out of what is there: each stance beside the picture it is held to, at the same size
  py corrupted_rem_proof.py poses <folder> Clip ... [--fine]    every exposure of clips as the rig has it, without a picture: <folder>/<Clip>.json. A minute for some 150 exposures.
                                                                --fine: every drawing the game gets, with those between the exposures
  py corrupted_rem_proof.py flicker <folder> Clip ...           where a part goes from one drawing to another and back within a few drawings, in what poses --fine wrote
  py corrupted_rem_proof.py strip <folder> <out.png> Clip[:every][:from-to] ... [--mm 8] [--cols 8] [--box -52,-4,62,112]     those exposures by the quick view (corrupted_rem_view.py), a row for each clip

A view is one of his stances (family, siphon, hollow), the empty-handed stance of hollow-rem.png (empty), or an upright turn of him for the design sheet: side, front, threequarter, back.
empty and the turns are in no clip of his. This same file runs inside Blender: render.py at the full resolution, one picture a view.
"""
import os
import subprocess
import sys
import time
from pathlib import Path

here = Path(__file__).resolve().parent
ROOT = here.parents[1]
REVIEW = ROOT/'Screenshots/review/act4-rem'
STANCES = dict(family='Idle',siphon='Idle@siphon',hollow='Idle@hollow')
VIEWS = ['family','siphon','hollow','empty','side','front','threequarter','back']
MOVES = ['lunge','cut','kick','run']       # moments of a fight, for the eye alone: no clip of his is made of them
# the sheets: views, and the part of each that is shown, mm ahead of his hips and over the deck (ahead, up, ahead, up)
SHEETS = {'rem-side':(('family',),(-26,-4,34,99),13), 'rem-wide':(('empty',),(-34,-4,38,82),16), 'rem-head-side':(('family',),(-20,64,20,98),24), 'rem-head-wide':(('empty',),(-32,46,16,80),24),
          'rem-turns':(('back','front'),(-26,-4,26,99),11)}
BESIDE = dict(family='side',empty='wide',back='back',front='front')


def views():
    """What each view asks of render.py, over his own Idle."""
    from characters import corrupted_rem as rem
    idle = {k:v for k,v in rem.CLIPS['Idle'].items() if k not in ('blade','hold','slide')}
    def turned(way, apart, near, far, **more):
        ahead = -70 if way>=0 else -110         # his left foot is on the right of the picture, unless his back is to us
        return dict(idle,stance_yaw=way,chest_yaw=way,head_yaw=way,nod=0,wind=.3,hands='right',toes=(way+14,way-14) if abs(way)>20 else (8,0),
                    stand=dict(front=apart,back=apart,reach=.998,flat=True,splay=(way,way)),
                    point={**rem.arms(near,far),'LeftUpLeg':(ahead,1.),'RightUpLeg':(-180-ahead,1.),'LeftLeg':(-90,.5),'RightLeg':(-90,.5)},**more)
    out = {name:rem.CLIPS[key] for name,key in STANCES.items()}
    out['empty'] = dict(idle,stance_yaw=52,chest_yaw=50,stand=dict(front=22,back=25,reach=.865,flat=True,splay=(8,60)),toes=(75,8),
                        point=rem.arms((-148,-10),(-9,16)),
                        left='open',right='fist',hands='right',wind=.62,nod=0,bend=dict(Spine=-16))
    fight = dict(idle,hands='right',left='loose',blade=[10]*32)
    out['lunge'] = dict(fight,stand=dict(front=27,back=24,reach=.93,flat=True,splay=(10,20)),point=rem.arms((20,10),(-150,-120)),stance_yaw=10,chest_yaw=5,wind=.9)
    out['cut'] = dict(fight,blade=[150]*32,stand=dict(front=17,back=18,reach=.95,flat=True,splay=(10,30)),point=rem.arms((70,130),(40,110)),hands='both',stance_yaw=30,chest_yaw=40,wind=.5)
    out['kick'] = dict(fight,blade=[-30]*32,point={**rem.arms((-100,-40),(-60,20)),'LeftUpLeg':(20,1.),'LeftLeg':(0,1.),'RightUpLeg':(-95,1.),'RightLeg':(-92,1.)},stand=None,wind=.7,bend=dict(Spine=-14))
    out['run'] = dict(source='Pro Sword and Shield Pack/sword and shield run',frames=[1,5],loop=True,cancel=0,period=16,hands='right',left='fist',right='fist',blade=[190,190],wind=1.1,bend=dict(Spine=10))
    out['side'] = turned(20,6,(-96,-78),(-84,-70),left='loose',right='loose')
    out['front'] = turned(90,9,(-132,-128),(-48,-52),left='open',right='open')
    out['threequarter'] = turned(45,7.5,(-112,-100),(-70,-62),left='loose',right='loose')
    out['back'] = turned(-90,8,(-76,-86),(-104,-94),left='loose',right='loose')
    return out


def cut(clip):
    """A clip of two exposures: the first of the clip, and one to close the loop with."""
    def two(v):
        return [v[0],v[8]] if isinstance(v,list) and len(v)==32 else tuple(two(x) for x in v) if isinstance(v,tuple) else {k:two(x) for k,x in v.items()} if isinstance(v,dict) else v
    return {k:v for k,v in two(clip).items() if k!='pendulum'}


def inside():
    """In Blender: one drawing of each view asked for, by render.py itself."""
    at = sys.argv.index('--')+1
    asked = sys.argv[at:]
    sys.path.insert(0,str(here))
    sys.dont_write_bytecode = True
    if '--fine' in asked:
        # As --measure, but with every drawing of the finished clip.
        sys.argv[at:] = ['--character','CorruptedRem',*(a for a in asked if a!='--fine'),'--measure']
        path = here/'render.py'
        code = path.read_text(encoding='utf-8')
        old = "draft = '--draft' in args or measure"
        assert old in code, old
        exec(compile(code.replace(old,"draft = False"),str(path),'exec'),{'__name__':'__main__','__file__':str(path)})
        return
    from characters import corrupted_rem
    clips = corrupted_rem.CHARACTER['clips']
    clips.update({name:cut(clip) for name,clip in views().items()})
    sys.argv[at:] = ['--character','CorruptedRem',*asked,'--draft']
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    for old,new in (("half = draft or '--tween' in args",'half = False'),("if key == 'Idle' and n == 0 and not half",'if False and not half'),
                    ("if not measure and not pose_only and (","if not measure and not pose_only and k == 0 and (")):
        assert old in code, old
        code = code.replace(old,new)
    exec(compile(code,str(path),'exec'),{'__name__':'__main__','__file__':str(path)})


def blender(asked, out, **more):
    """One Blender, when kage_blender.py has a place for it. Returns what it said if it failed. more: environment"""
    sys.path.insert(0,str(here.parent))
    import kage_blender as gate
    gate.SLOTS = int(os.environ.get('KAGE_BLENDERS',3))
    (ROOT/'Logs').mkdir(exist_ok=True)
    while True:
        place = gate.slot() if gate.free()>gate.NEED else None
        if place:
            break
        time.sleep(1)
    with place:
        run = subprocess.run([gate.BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',str(Path(__file__).resolve()),'--',*asked],env={**os.environ,'KAGE_OUT':str(out),**more},
                             capture_output=True,text=True,encoding='utf-8',errors='replace')
    return (run.stdout+run.stderr)[-1500:] if run.returncode else ''


def render(out, asked):
    from concurrent.futures import ThreadPoolExecutor
    asked = asked or VIEWS
    Path(out).mkdir(parents=True,exist_ok=True)
    began, count = time.time(), min(3,len(asked))
    with ThreadPoolExecutor(count) as pool:
        said = list(pool.map(lambda i: blender(asked[i::count],out),range(count)))
    if any(said):
        raise SystemExit('\n'.join(said))
    print(f'{len(asked)} views in {time.time()-began:.0f} s')


def picture(out, view, k, box):
    """A view as Blender drew it: the part of it in box, k px to a mm, on paper."""
    from PIL import Image
    im = Image.open(Path(out)/f'{view}_00.png').convert('RGBA')
    mm, x, deck = 768/(172/1.07), im.width/2, im.height*.85
    im = im.transform((round((box[2]-box[0])*k),round((box[3]-box[1])*k)),Image.Transform.EXTENT,(x+box[0]*mm,deck-box[3]*mm,x+box[2]*mm,deck-box[1]*mm),Image.Resampling.BICUBIC)
    paper = Image.new('RGBA',im.size,(247,233,220,255))
    paper.alpha_composite(im)
    return paper.convert('RGB')


def row(tiles, to, gap=8):
    from PIL import Image
    im = Image.new('RGB',(sum(t.width+gap for t in tiles)-gap,max(t.height for t in tiles)),(120,40,40))
    x = 0
    for t in tiles:
        im.paste(t,(x,0))
        x += t.width+gap
    im.save(to)
    print(to,im.size)


def sheets(out):
    """His picture on the left, ours on the right, as large as it and on the same ground."""
    sys.path.insert(0,str(here))
    from PIL import Image
    from characters.corrupted_rem_view import painting
    REVIEW.mkdir(parents=True,exist_ok=True)
    for name,(shown,box,k) in SHEETS.items():
        row([t for v in shown for t in (painting(BESIDE[v],k,box),picture(out,v,k,box))],REVIEW/f'{name}.png')
    game = 384/(172/1.07)          # a cell of the game
    small = [t for v,box in (('family',(-26,-4,54,99)),('empty',(-34,-4,40,99))) for t in (painting(BESIDE[v],game,box),picture(out,v,game,box))]+[picture(out,v,game,(-40,-4,54,99)) for v in ('siphon','hollow')]
    row(small,REVIEW/'rem-game-size.png')


def poses(out, asked):
    """render.py --measure goes through every exposure and draws none. The costume writes down what the rig says of each (KAGE_POSES)."""
    import json
    from concurrent.futures import ThreadPoolExecutor
    out = Path(out).resolve()
    out.mkdir(parents=True,exist_ok=True)
    fine, asked = '--fine' in asked, [a for a in asked if a!='--fine']
    began, count = time.time(), min(3,len(asked))
    def go(i):
        raw = out/f'raw{i}-{os.getpid()}.txt'
        if fine:
            said = blender([*asked[i::count],'--fine'],out/'measured',KAGE_POSES=str(raw))
        else:
            run = subprocess.run(['py',str(here.parent/'kage_blender.py'),'--character','CorruptedRem',*asked[i::count],'--measure'],capture_output=True,text=True,encoding='utf-8',errors='replace',
                                 env={**os.environ,'KAGE_POSES':str(raw),'KAGE_BLENDERS':os.environ.get('KAGE_BLENDERS','3'),'KAGE_OUT':str(out/'measured')})
            said = (run.stdout+run.stderr)[-1500:] if run.returncode else ''
        found = {}
        for line in raw.read_text().splitlines() if raw.exists() else ():
            name, pose = json.loads(line)
            found.setdefault(name,[]).append(pose)
        for name,all_ in found.items():
            (out/f'{name}.json').write_text(json.dumps(all_))
        raw.unlink(missing_ok=True)
        return said
    with ThreadPoolExecutor(count) as pool:
        said = list(pool.map(go,range(count)))
    if any(said):
        raise SystemExit('\n'.join(said))
    print(f'{len(asked)} clips in {time.time()-began:.0f} s')


def exposure(asked):
    """One tile of a strip."""
    import json
    from PIL import Image, ImageDraw
    sys.path.insert(0,str(here))
    from characters.corrupted_rem_view import View
    global VIEW
    VIEW = globals().get('VIEW') or View()
    VIEW.worn = {}          # a tile knows of no other but by what Blender wrote of it
    folder, name, i, k, box = asked
    im = VIEW.picture(json.loads((Path(folder)/f'{name}.json').read_text())[i],k*1.6,box).resize((round((box[2]-box[0])*k),round((box[3]-box[1])*k)),Image.Resampling.LANCZOS)
    paper = Image.new('RGBA',im.size,(247,233,220,255))
    paper.alpha_composite(im)
    ImageDraw.Draw(paper).text((6,4),f'{name} {i}',fill=(150,40,40))
    return paper.convert('RGB')


def flicker(folder, asked, near=5):
    """Which drawing of each part is laid, drawing by drawing. A part that changes and is back within a few drawings flickers."""
    import json
    sys.path.insert(0,str(here))
    from characters.corrupted_rem_view import View
    view = View()
    for name in asked:
        before, rows = {}, [view.parts_laid(p) for p in json.loads((Path(folder)/f'{name}.json').read_text())]
        slots = sorted({s for r in rows for s in r})
        found = []
        for s in slots:
            line = [r.get(s) for r in rows]
            turns = [i for i in range(1,len(line)) if line[i]!=line[i-1]]
            found += [(a,s,line[a-1],line[a],b-a) for a,b in zip(turns,turns[1:]) if b-a<=near and line[b]==line[a-1]]
        print(name,len(rows),'drawings;',sum(sum(x!=y for x,y in zip(a.items(),b.items())) for a,b in zip(rows,rows[1:])),'changes;','no flicker' if not found else found)


def strip(folder, to, asked):
    import json
    from concurrent.futures import ProcessPoolExecutor
    from PIL import Image
    given = lambda flag, default: asked.pop(asked.index(flag)+1) if flag in asked else default
    k, cols, box = float(given('--mm',8)), int(given('--cols',99)), tuple(float(v) for v in given('--box','-52,-4,62,112').split(','))
    rows = []
    for a in (a for a in asked if not a.startswith('--')):
        name, *how = a.split(':')
        every, first, last = 1, 0, len(json.loads((Path(folder)/f'{name}.json').read_text()))-1
        for h in how:
            if '-' in h:
                first, last = (int(v) for v in h.split('-'))
            else:
                every = int(h)
        tiles = [(folder,name,i,k,box) for i in range(first,last+1,every)]
        rows += [tiles[i:i+cols] for i in range(0,len(tiles),cols)]
    with ProcessPoolExecutor(min(6,os.cpu_count() or 2)) as pool:
        drawn = [list(pool.map(exposure,r)) for r in rows]
    w, h = drawn[0][0].size
    im = Image.new('RGB',(w*max(len(r) for r in drawn),h*len(drawn)),(247,233,220))
    for y,r in enumerate(drawn):
        for x,t in enumerate(r):
            im.paste(t,(x*w,y*h))
    im.save(to)
    print(to,im.size)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    else:
        sys.dont_write_bytecode = True
        what, folder, *rest = sys.argv[1:]
        if what=='render':
            render(folder,rest)
        elif what=='sheets':
            sheets(folder)
        elif what=='poses':
            poses(folder,rest)
        elif what=='flicker':
            flicker(folder,rest)
        else:
            strip(folder,rest[0],rest[1:])
