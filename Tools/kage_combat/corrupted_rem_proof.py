"""Corrupted Rem's design sheets: one rig, three phases, drawn by render.py with KAGE's own camera, light and cell. No clip, no blow and no sheet of the game is made here.

  (Keep the folder out of Temp: Unity empties that when its editor closes. output/corrupted-rem-proof is a good place.)
  python corrupted_rem_proof.py render <folder> [View ...] [--size N] [--focus PLACE] [--kits a,b] [--plain]
        N: how many times the cell's 768 pixels (1 by default, 2 or 3 for a close look). PLACE: head, chest, left, right (his hands), belt, feet, or y,z,width in mm of the picture.
        --kits body,head draws with those modules alone. --plain leaves the strong contour out
  python corrupted_rem_proof.py look <folder> <out.png> View ...            those views side by side on the paper of his pictures
  python corrupted_rem_proof.py beside <folder> <out.png> <View> <picture> [--crop l,t,r,b]      a view beside a picture of his, at the same height
  python corrupted_rem_proof.py sheets <folder>                              the five sheets for the owner, out of the views that are there (corrupted_rem_sheets.py)

A view is phase@way: 1@front 1@threequarter 1@profile 1@back 1@combat, and the same for 2 and 3. 2@combat+wisps and 3@combat+halo have the layer that the game would draw by itself.
For the stress sheet: raised, lunge, turned, such as 3@lunge. The same file runs inside Blender. Blender runs wait for one of three places on this computer, all workers together.
"""
import os
import sys
import time
from pathlib import Path

here = Path(__file__).resolve().parent
TURNS = dict(front=90,threequarter=45,profile=0,back=-90)
SOURCE = 'Great Sword Pack/great sword idle'
PLACES = dict(head=(0,78,26), chest=(0,62,34), left=(None,None,30), right=(None,None,30), belt=(0,44,34), feet=(0,10,36))
LAYERS = dict(wisps='wisps', halo='halo')


def arms(right, left, weight=1.):
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


# How far his arms stand out from straight down in the owner's front pictures, degrees: (upper arm, forearm) of the right one and of the left one
OUT = {1:((30,9),(26,14)), 2:((34,23),(21,26.6)), 3:((40,45),(41,42))}


def standing(way, phase=1):
    """Upright as on his own sheet, way degrees toward the camera, arms a little out. 90 is the front, -90 the back."""
    from math import cos, radians, sin
    side = sin(radians(way))
    def hang(out, side_):         # the angle in the picture of an arm that hangs out degrees from straight down, to his own side
        return -90+out*side*side_
    return dict(stance_yaw=way,chest_yaw=way,head_yaw=way,toes=(way,way),stand=dict(front=3.8*abs(side)+.3,back=3.8*abs(side)+.3,reach=.997,flat=True,splay=(-way,way) if way>=0 else (way,-way)),nod=0,
                point={**arms(*((hang(up,s)-4*cos(radians(way)),hang(low,s)+10*cos(radians(way))) for (up,low),s in zip(OUT[phase],(-1,1)))),
                       'LeftUpLeg':(-90+13*side,.8),'RightUpLeg':(-90-13*side,.8),'LeftLeg':(-90+5*side,.5),'RightLeg':(-90-5*side,.5)})


def hovering(way):
    """Phase III hangs a hand over the deck, toes down, arms fallen open like a puppet's."""
    from math import cos, radians, sin
    side, ahead = sin(radians(way)), cos(radians(way))
    hang = lambda out, side_: -90+out*side*side_
    return dict(stance_yaw=way,chest_yaw=way,head_yaw=way,toes=(way,way),nod=3,ground=[6.5]*4,
                point={**arms((hang(OUT[3][0][0],-1)-38*ahead,hang(OUT[3][0][1],-1)-12*ahead),(hang(OUT[3][1][0],1)+30*ahead,hang(OUT[3][1][1],1)+54*ahead)),'RightUpLeg':(-90-5*side-4*ahead,.95),'RightLeg':(-90-2*side-20*ahead,.95),
                       'LeftUpLeg':(-90+5*side+12*ahead,.95),'LeftLeg':(-90+2*side-8*ahead,.95),'RightFoot':(-62 if ahead>.5 else -88,.95),'LeftFoot':(-58 if ahead>.5 else -88,.95)})


def combat(phase):
    """How the game would show him: three quarters toward us, weight down, the claw ahead of him."""
    if phase==1:
        return dict(stance_yaw=52,chest_yaw=58,head_yaw=16,nod=3,toes=(24,8),stand=dict(front=11.5,back=12.5,reach=.988,flat=True,splay=(18,44)),bend=dict(Hips=-5,Spine=-9),point=arms((-132,-104),(-44,12)),wind=.42)
    if phase==2:
        return dict(stance_yaw=52,chest_yaw=56,head_yaw=18,nod=9,toes=(30,8),stand=dict(front=13,back=14,reach=.972,flat=True,splay=(14,46)),bend=dict(Hips=-3,Spine=-4),point=arms((-140,-96),(-46,-6)),wind=.5)
    return dict(stance_yaw=52,chest_yaw=60,head_yaw=24,nod=9,toes=(38,26),ground=[6.5]*4,bend=dict(Hips=-4,Spine=-10),wind=.6,
                point={**arms((-134,-96),(-34,-4)),'RightUpLeg':(-100,.95),'RightLeg':(-122,.95),'RightFoot':(-74,.9),'LeftUpLeg':(-66,.95),'LeftLeg':(-104,.95),'LeftFoot':(-64,.9)})


def strained(name, phase):
    """Poses that would tear a bad joint."""
    if name=='raised':
        found = dict(stance_yaw=52,chest_yaw=44,head_yaw=14,nod=-8,toes=(24,8),stand=dict(front=11,back=12,reach=.98,flat=True,splay=(18,44)),point=arms((112,96),(66,84)),wind=.4)
    elif name=='lunge':
        found = dict(stance_yaw=34,chest_yaw=18,head_yaw=6,nod=10,toes=(34,4),stand=dict(front=25,back=25,reach=.93,flat=True,splay=(8,40)),bend=dict(Spine=14,Spine1=8),point=arms((-170,-154),(-8,4)),wind=.75)
    else:
        found = dict(stance_yaw=-140,chest_yaw=-118,head_yaw=-96,nod=2,toes=(-130,-130),stand=dict(front=11,back=12,reach=.98,flat=True,splay=(20,30)),bend=dict(Hips=-4,Spine=-8),point=arms((-44,-12),(-130,-100)),wind=.3)
    return found


STRAIGHT = dict(Hips=-9,Spine=-13)        # the idle these poses come from leans forward: his sheets show him upright


def clip(view):
    """The one-pose clip of a view."""
    main, _, layer = view.partition('+')
    phase, _, way = main.partition('@')
    phase = int(phase)
    if way in TURNS:
        pose = dict(hovering(TURNS[way]) if phase==3 else standing(TURNS[way],phase),bend=STRAIGHT)
    else:
        pose = combat(phase) if way=='combat' else strained(way,phase)
    if phase<3:
        pose = dict(dict(palm=(-.45,-.9,0)),**pose)         # the back of his gloved hand faces ahead and out, as in his front picture
    return dict(dict(source=SOURCE,frames=[1,1,9,9],loop=True,pendulum=True,fps=12,cancel=0,calm=.2,phase=phase,layers=(LAYERS[layer],) if layer else (),wind=.3),**pose)


def inside():
    """In Blender: one drawing of each view, by render.py itself."""
    import json
    at = sys.argv.index('--')+1
    views, size, focus = sys.argv[at:], float(os.environ.get('KAGE_SIZE','1')), json.loads(os.environ.get('KAGE_FOCUS','null'))
    sys.path.insert(0,str(here))
    import characters
    from characters import corrupted_rem_parts
    corrupted_rem_parts.RemCostume.OUTLINE = os.environ.get('KAGE_PLAIN')!='1'
    if views==['kage']:
        # Kage himself for the lineup, with his hair on: his own sheets are drawn without it, because the game lays it over them
        import contract
        who = characters.load('Kage')
        contract.layered = lambda _: False
        who = {**who,'clips':{'Idle':dict(who['clips']['Idle'])}}
        views = ['Idle']
    else:
        clips = {v:clip(v) for v in views}
        who = None
    who = who or dict(characters.FOE,id='CorruptedRem',size=1.07,canvas=1.3,rate=45,stance=None,out='corrupted-rem-proof',dest='Roster/CorruptedRem',manifest='corrupted_rem_anims.json',clips=clips,
               dress=('characters.corrupted_rem_parts','RemCostume'),weapon=None,paint={},kit=None,anchors=False)
    characters.pick = lambda args: who
    sys.argv[at:] = [*views,'--draft']
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    for old,new in (("half = draft or '--tween' in args",'half = False'),("if key == 'Idle' and n == 0 and not half",'if False and not half'),
                    ("if not measure and not pose_only and (","if not measure and not pose_only and k == 0 and ("),
                    ("                        s.render.filepath = str(shot[0])\n","                        s.render.filepath = str(out/(key+'.png'))\n                        frame_shot(costume)\n")):
        assert old in code, old
        code = code.replace(old,new)
    def frame_shot(costume):
        import bpy
        s = bpy.context.scene
        if who['id']=='Kage':
            return
        s.render.resolution_percentage = round(100*size)
        if not focus:
            return
        y, z, wide = focus
        if y is None or isinstance(y,str):
            p = costume.joint(('Left' if y is None or y=='left' else 'Right')+'Hand')
            y, z = p[1]-3, p[2]-4
        cam, cell = s.camera, s.camera.data.ortho_scale*1000
        s.render.resolution_x = s.render.resolution_y = round(768*1.3)
        cam.data.ortho_scale = wide/1000
        cam.location.y, cam.location.z = y/1000, z/1000
    exec(compile(code,str(path),'exec'),{'__name__':'__main__','__file__':str(path),'frame_shot':frame_shot})


def render(out, views, size=1., focus=None, kits='', plain=False):
    """Each Blender draws a few of the views, and they run beside one another."""
    import json
    from concurrent.futures import ThreadPoolExecutor
    from takashi_proof import SLOTS, blender
    if focus:
        focus = [float(t) for t in focus.split(',')] if ',' in focus else [focus,0,PLACES[focus][2]] if focus in ('left','right') else list(PLACES[focus])
    count = min(SLOTS,-(-len(views)//2))
    began = time.time()
    Path(out).mkdir(parents=True,exist_ok=True)
    env = dict(KAGE_OUT=str(Path(out).resolve()),KAGE_SIZE=str(size),KAGE_FOCUS=json.dumps(focus),KAGE_REM_KITS=kits,KAGE_PLAIN='1' if plain else '')
    logs = [Path(out)/f'log{i}_{os.getpid()}.txt' for i in range(count)]
    with ThreadPoolExecutor(count) as pool:
        codes = list(pool.map(lambda i: blender(__file__,views[i::count],env,logs[i]),range(count)))
    for code,log in zip(codes,logs):
        if code:
            print(log.read_text(encoding='utf-8',errors='replace')[-3500:])
        else:
            log.unlink()
    if any(codes):
        raise SystemExit(1)
    print(f'{len(views)} views in {time.time()-began:.0f} s')


PAPER = (254,246,240,255)


def on_paper(im, paper=PAPER):
    from PIL import Image
    back = Image.new('RGBA',im.size,paper)
    back.alpha_composite(im.convert('RGBA'))
    return back


def look(out, to, views):
    from PIL import Image
    pictures = [Image.open(Path(out)/f'{v}.png').convert('RGBA') for v in views]
    boxes = [p.getchannel('A').getbbox() for p in pictures]
    gap = max(p.height for p in pictures)//60
    top, low = max(0,min(b[1] for b in boxes)-gap), max(b[3] for b in boxes)+gap
    pictures = [on_paper(p.crop((b[0]-gap,top,b[2]+gap,low))) for p,b in zip(pictures,boxes)]
    wide = Image.new('RGBA',(sum(p.width for p in pictures),pictures[0].height),PAPER)
    x = 0
    for p in pictures:
        wide.paste(p,(x,0))
        x += p.width
    wide.convert('RGB').save(to)
    print(to,wide.size)


def beside(out, to, view, picture, crop=None):
    """A view beside a picture, both cut to what is in them and brought to the same height."""
    from PIL import Image
    mine = Image.open(Path(out)/f'{view}.png').convert('RGBA')
    mine = on_paper(mine.crop(mine.getchannel('A').getbbox()))
    his = Image.open(picture).convert('RGBA')
    his = on_paper(his.crop(crop) if crop else his)
    tall = max(900,mine.height)
    both = [p.resize((round(p.width*tall/p.height),tall),Image.Resampling.LANCZOS) for p in (his,mine)]
    wide = Image.new('RGBA',(sum(p.width for p in both)+30,tall),PAPER)
    wide.paste(both[0],(0,0))
    wide.paste(both[1],(both[0].width+30,0))
    wide.convert('RGB').save(to)
    print(to,wide.size)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    else:
        sys.path.insert(0,str(here))
        what, folder, *rest = sys.argv[1:]
        found = {}
        for flag in ('--size','--focus','--kits','--crop'):
            if flag in rest:
                at = rest.index(flag)
                found[flag[2:]] = rest[at+1]
                del rest[at:at+2]
        plain = '--plain' in rest
        rest = [a for a in rest if a!='--plain']
        if what=='render':
            render(folder,rest,float(found.get('size',1)),found.get('focus'),found.get('kits',''),plain)
        elif what=='look':
            look(folder,rest[0],rest[1:])
        elif what=='beside':
            beside(folder,*rest,crop=tuple(int(t) for t in found['crop'].split(',')) if 'crop' in found else None)
        else:
            from corrupted_rem_sheets import sheets
            sheets(folder)
