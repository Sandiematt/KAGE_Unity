"""Takashi's design sheets.

  python takashi_proof.py render <folder> [View ...]        views at full size, several Blenders side by side. All by default
  python takashi_proof.py look <folder> <out.png> View ...  those views side by side on Act III's sky, to work on them. Add --big for twice the size, --black for the outline alone
  python takashi_proof.py beside <folder> <out.png> <View> <picture>      a view beside the owner's picture of the same stance, at the same size
  python takashi_proof.py tall <folder> [View]              how tall he is drawn, in a cell of 384, against the nine tenths of Raikon that were asked for
  python takashi_proof.py sheets <folder>                   Screenshots/review/act3-sprites/takashi-*.png out of what is there

A view is a stance (sheathed, drawn, susanoo, domain), or a turn of one: sheathed@front, sheathed@threequarter, sheathed@profile, sheathed@back, drawn@back and so on. The turns are
for the design sheet alone: no clip of his has them. This same file runs inside Blender: render.py at the full resolution, one picture a view.
"""
import json
import os
import subprocess
import sys
import time
from pathlib import Path

here = Path(__file__).resolve().parent
STANCES = dict(sheathed='Idle',drawn='Idle@drawn',susanoo='Idle@susanoo',domain='Idle@domain')
TURNS = dict(front=(90,7.5),threequarter=(45,7.),profile=(0,4.5),back=(-90,7.5),backquarter=(-45,7.))      # degrees toward the camera, and how far apart his feet are
VIEWS = ['sheathed','drawn','susanoo','domain','sheathed@front','sheathed@threequarter','sheathed@profile','sheathed@back']
SLOTS = 3               # Blenders at once on this computer, all its workers together: each takes some hundreds of MB of a small card


def standing(way, apart, point):
    """Upright for the design sheet, way degrees toward the camera: the combat stance stays spread across the picture however he is turned. apart: mm from the hips to each ankle."""
    left = -70 if way>=0 else -110          # his left foot is on the right of the picture, unless his back is to us
    return dict(stance_yaw=way,chest_yaw=way,head_yaw=way,toes=(way+14,way-14) if abs(way)>20 else (8,0),stand=dict(front=apart,back=apart,reach=.995,flat=True,splay=(way,way)),
                point={**point,'LeftUpLeg':(left,1.),'RightUpLeg':(-180-left,1.),'LeftLeg':(-90,.5),'RightLeg':(-90,.5)})


def inside():
    """In Blender: one drawing of each view asked for, by render.py itself."""
    at = sys.argv.index('--')+1
    views = sys.argv[at:]
    sys.path.insert(0,str(here))
    import characters
    from characters import takashi
    clips = takashi.CHARACTER['clips']
    for view in views:
        stance, _, turn = view.partition('@')
        clip = dict(clips[STANCES[stance]])
        if turn:
            clip.update(standing(*TURNS[turn],clip['point']))
        clip['frames'] = clip['frames'][:1]*2+clip['frames'][8:9]*2
        if 'blade' in clip:
            clip['blade'] = clip['blade'][:4]
        clips[view] = clip
    sys.argv[at:] = ['--character','Takashi',*views,'--draft']
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    for old,new in (("half = draft or '--tween' in args",'half = False'),("if key == 'Idle' and n == 0 and not half",'if False and not half'),
                    ("if not measure and not pose_only and (","if not measure and not pose_only and k == 0 and (")):
        assert old in code, old
        code = code.replace(old,new)
    exec(compile(code,str(path),'exec'),{'__name__':'__main__','__file__':str(path)})


def blender(script, args, env, log):
    """Run one Blender when one of the SLOTS of this computer is free, whoever else is at work. Returns its exit code."""
    import msvcrt
    import tempfile
    from akari_proof import BLENDER
    places = Path(tempfile.gettempdir())/'kage_blender_slots'
    places.mkdir(exist_ok=True)
    while True:
        for i in range(SLOTS):
            place = open(places/f'{i}.lock','a+')
            try:
                place.seek(0)
                msvcrt.locking(place.fileno(),msvcrt.LK_NBLCK,1)
            except OSError:
                place.close()
                continue
            try:
                with open(log,'w',encoding='utf-8') as out:
                    return subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',str(script),'--',*args],env={**os.environ,**env},stdout=out,stderr=out).returncode
            finally:
                place.seek(0)
                msvcrt.locking(place.fileno(),msvcrt.LK_UNLCK,1)
                place.close()
        time.sleep(.3)


def render(out, views):
    """Each Blender draws a few of the views, and they run beside one another."""
    from concurrent.futures import ThreadPoolExecutor
    views = views or VIEWS
    count = min(SLOTS,-(-len(views)//2))
    began = time.time()
    Path(out).mkdir(parents=True,exist_ok=True)
    logs = [Path(out)/f'log{i}.txt' for i in range(count)]
    with ThreadPoolExecutor(count) as pool:
        codes = list(pool.map(lambda i: blender(__file__,views[i::count],{'KAGE_OUT':str(out)},logs[i]),range(count)))
    for code,log in zip(codes,logs):
        if code:
            print(log.read_text(encoding='utf-8',errors='replace')[-3500:])
    if any(codes):
        raise SystemExit(1)
    print(f'{len(views)} views in {time.time()-began:.0f} s')


def picture(out, view):
    from PIL import Image
    return Image.open(Path(out)/f'{view}_00.png').convert('RGBA')


def height(im, cell=384):
    """Pixels from the deck to the highest thing drawn, in a cell of 384. The deck is at .85 of a picture."""
    box = im.getchannel('A').point(lambda v: 255*(v>60)).getbbox()
    return (im.height*.85-box[1])*cell/768


def tall(out, view='sheathed'):
    sys.path.insert(0,str(here))
    from characters.takashi import RAIKON, TALL
    found = height(picture(out,view))
    print(f'{view}: {found:.1f} px, {found/RAIKON*100:.1f} % of Raikon\'s {RAIKON}. Asked for: {TALL:.1f}')


def look(out, to, views, scale=1., black=False):
    from PIL import Image
    from soma_proof import put, scene
    pictures = [picture(out,v) for v in views]
    boxes = [p.getchannel('A').getbbox() for p in pictures]
    left = [(p.width/2-b[0])*scale for p,b in zip(pictures,boxes)]
    right = [(b[2]-p.width/2)*scale for p,b in zip(pictures,boxes)]
    floor = round(max(p.height*.85-b[1] for p,b in zip(pictures,boxes))*scale)+60
    wide = round(sum(left)+sum(right)+60*(len(views)+1))
    im = scene(wide,floor+50,floor,(wide//2,floor//3,90))
    x = 60
    for p,l,r in zip(pictures,left,right):
        if black:
            flat = Image.new('RGBA',p.size,(30,22,10,255))
            flat.putalpha(p.getchannel('A'))
            p = flat
        put(im,p,x+l,floor,scale)
        x += l+r+60
    im.convert('RGB').save(to)
    print(to,im.size)


def beside(out, to, view, sheet, feet=988, top=18, middle=620):
    """A view beside the owner's picture of the same stance, at the same size and on the same ground. feet, top and middle: where he stands in that picture."""
    from PIL import Image
    mine = picture(out,view)
    size = height(mine,768)/(feet-top)*2
    his = Image.open(sheet).convert('RGBA')
    his = his.resize((round(his.width*size),round(his.height*size)),Image.Resampling.LANCZOS)
    mine = mine.resize((mine.width*2,mine.height*2),Image.Resampling.LANCZOS)
    box = mine.getchannel('A').getbbox()
    floor = round(feet*size)
    im = Image.new('RGBA',(his.width+box[2]-box[0]+60,his.height),(226,208,150,255))
    im.alpha_composite(his,(0,0))
    im.alpha_composite(mine.crop((box[0],max(0,round(mine.height*.85)-floor),box[2],min(mine.height,round(mine.height*.85)-floor+his.height))),(his.width+30,max(0,floor-round(mine.height*.85))))
    im.convert('RGB').save(to)
    print(to,im.size)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    else:
        what, folder, *rest = sys.argv[1:]
        flags = [a for a in rest if a.startswith('--')]
        rest = [a for a in rest if not a.startswith('--')]
        if what=='render':
            render(folder,rest)
        elif what=='look':
            look(folder,rest[0],rest[1:],2. if '--big' in flags else 1.,'--black' in flags)
        elif what=='beside':
            beside(folder,*rest)
        elif what=='tall':
            tall(folder,*rest)
        else:
            from takashi_sheets import sheets
            sheets(folder,*rest)
