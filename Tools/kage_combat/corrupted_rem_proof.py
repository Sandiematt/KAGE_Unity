"""Corrupted Rem beside the owner's pictures.

  py corrupted_rem_proof.py render <folder> [View ...]      views at full size, several Blenders side by side (as many as kage_blender.py lets in). All by default
  py corrupted_rem_proof.py sheets <folder>                 Screenshots/review/act4-rem/rem-*.png out of what is there: each view beside the picture it is held to, at the same size
  py corrupted_rem_proof.py look <folder> <out.png> View ...     those views side by side, at the size of the game's own cells with --game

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
REFERENCE = ROOT/'docs/reference'
STANCES = dict(family='Idle',siphon='Idle@siphon',hollow='Idle@hollow')
VIEWS = ['family','siphon','hollow','empty','side','front','threequarter','back']
MOVES = ['lunge','cut','kick','run']       # moments of a fight, for the eye alone: no clip of his is made of them
TALL = 91.8             # mm of the files from his soles to the top of his tail, upright
# picture, the part of it that is shown, and where in it he stands: the top of his tail (of a figure at full height, which the crouched one is measured against too) and his soles
PICTURES = dict(
    family=('hollow-rem-zankyo.png',(0,78,590,960),85,944), back=('hollow-rem-zankyo.png',(520,85,815,960),85,944),
    empty=('hollow-rem.png',(820,160,1530,962),-56,948), front=('hollow-rem-front.png',(130,0,900,1536),12,1502))
PICTURES.update(side=PICTURES['family'],threequarter=PICTURES['front'],siphon=PICTURES['family'],hollow=PICTURES['family'])


def views():
    """What each view asks of render.py, over his own Idle."""
    from characters import corrupted_rem as rem
    idle = {k:v for k,v in rem.CLIPS['Idle'].items() if k not in ('blade','hold','slide')}
    def turned(way, apart, near, far, **more):
        ahead = -70 if way>=0 else -110         # his left foot is on the right of the picture, unless his back is to us
        return dict(idle,stance_yaw=way,chest_yaw=way,head_yaw=way,nod=0,wind=.05,hands='right',toes=(way+14,way-14) if abs(way)>20 else (8,0),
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


def blender(asked, out):
    """One Blender, when kage_blender.py has a place for it. Returns what it said if it failed."""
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
        run = subprocess.run([gate.BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',str(Path(__file__).resolve()),'--',*asked],env={**os.environ,'KAGE_OUT':str(out)},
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


def picture(out, view):
    from PIL import Image
    return Image.open(Path(out)/f'{view}_00.png').convert('RGBA')


def beside(out, view, to, zoom=2.4):
    """The owner's picture on the left, the drawing on the right, as large as it and on the same ground."""
    from PIL import Image
    sheet, box, top, feet = PICTURES[view]
    mine = picture(out,view)
    b = mine.getchannel('A').getbbox()
    deck = mine.height*.85                          # 768 px are 172 / 1.07 mm
    grow = 768/(172/1.07)*TALL/(feet-top)*zoom      # from a pixel of his picture to one of this sheet
    his = Image.open(REFERENCE/sheet).convert('RGB').crop(box)
    his = his.resize((round(his.width*grow),round(his.height*grow)),Image.Resampling.LANCZOS)
    mine = mine.crop((b[0]-10,b[1]-10,b[2]+10,b[3]+10))
    mine = mine.resize((round(mine.width*zoom),round(mine.height*zoom)),Image.Resampling.LANCZOS)
    up, high = (feet-box[1])*grow, (deck-b[1]+10)*zoom
    ground = max(up,high)+20
    low = max(his.height-up,mine.height-high,0)+20
    im = Image.new('RGB',(his.width+mine.width+90,round(ground+low)),(246,232,220) if 'front' not in sheet else (240,240,240))
    im.paste(his,(20,round(ground-up)))
    im.paste(mine,(his.width+60,round(ground-high)),mine)
    im.save(to)
    print(to,im.size)


def look(out, to, asked, game=False):
    """Views side by side on one ground. game: as large as a cell of 384 draws them."""
    from PIL import Image
    pictures = [picture(out,v) for v in asked]
    boxes = [p.getchannel('A').getbbox() for p in pictures]
    top, low = min(b[1] for b in boxes)-20, max(b[3] for b in boxes)+20
    im = Image.new('RGBA',(sum(b[2]-b[0]+50 for b in boxes),low-top),(236,226,214,255))
    x = 25
    for p,b in zip(pictures,boxes):
        im.alpha_composite(p.crop((b[0],top,b[2],low)),(x,0))
        x += b[2]-b[0]+50
    if game:
        im = im.resize((im.width//2,im.height//2),Image.Resampling.LANCZOS)
    im.convert('RGB').save(to)
    print(to,im.size)


def sheets(out):
    REVIEW.mkdir(parents=True,exist_ok=True)
    for view in VIEWS:
        beside(out,view,REVIEW/f'rem-{view}.png')
    look(out,REVIEW/'rem-stances.png',['family','siphon','hollow','empty'])
    look(out,REVIEW/'rem-game-size.png',VIEWS,True)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    else:
        what, folder, *rest = sys.argv[1:]
        if what=='render':
            render(folder,rest)
        elif what=='sheets':
            sheets(folder)
        else:
            look(folder,rest[0],[a for a in rest[1:] if not a.startswith('--')],'--game' in rest)
