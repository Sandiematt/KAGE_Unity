"""Stick-figure strips of motion takes, so that a source frame can be picked without opening an FBX.

  py Tools/kage_combat/take_strips.py OUT "D:/GAME DEV/Combat Library/Capoeira/bencao.fbx" ...     about a second a take

OUT gets <take>.png (24 frames across the take, numbered as a clip table numbers them: 30 a second, the first is 1) and info.json: how far each foot and hand gets
ahead of the hips and over the deck, the frames nothing touches the deck in, and the travel. Metres of the game's skeleton at body scale 1. She faces right. The
right limbs, nearer to the camera, are red (arm) and brown (leg), the left ones blue and grey. The black line past the head is the bone of the crown.
"""
import json, math, subprocess, sys, tempfile
from pathlib import Path

JOINTS = ['Hips','Spine2','Neck','Head','HeadTop_End','LeftArm','LeftForeArm','LeftHand','RightArm','RightForeArm','RightHand','LeftUpLeg','LeftLeg','LeftFoot','LeftToeBase','RightUpLeg','RightLeg','RightFoot','RightToeBase']
CHAINS = [(['Hips','Spine2','Neck','Head','HeadTop_End'],(20,20,20),5), (['Spine2','LeftArm','LeftForeArm','LeftHand'],(40,90,210),3), (['Hips','LeftUpLeg','LeftLeg','LeftFoot','LeftToeBase'],(110,130,150),4),
          (['Hips','RightUpLeg','RightLeg','RightFoot','RightToeBase'],(150,95,40),4), (['Spine2','RightArm','RightForeArm','RightHand'],(205,40,40),3)]
BLENDER = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
FPS, HIPS = 30, .93     # how high the hips of the game's skeleton stand, metres


def dump(out, files):
    import bpy
    data = {}
    for file in files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=file,use_image_search=False)
        rig, s = next(o for o in bpy.data.objects if o.type=='ARMATURE'), bpy.context.scene
        world, frames = rig.matrix_world, []
        if rig.animation_data and rig.animation_data.action:
            k = FPS/(s.render.fps/s.render.fps_base)
            for i in range(round((rig.animation_data.action.frame_range[1]-1)*k)+1):
                t = 1+i/k
                s.frame_set(int(t),subframe=t-int(t))
                frames.append({j:[round(c,4) for c in world@rig.pose.bones['mixamorig:'+j].head] for j in JOINTS if 'mixamorig:'+j in rig.pose.bones})
        data[Path(file).stem] = dict(hips=(world@rig.data.bones['mixamorig:Hips'].head_local).z,frames=frames)
    Path(out).write_text(json.dumps(data))


def draw(out, data):
    from PIL import Image, ImageDraw, ImageFont
    font, info = ImageFont.truetype('arial.ttf',13), {}
    for name,take in data.items():
        if not take['frames']:
            continue
        k = HIPS/take['hips']
        poses = [{j:(-p[1]*k,p[2]*k) for j,p in f.items()} for f in take['frames']]
        n, start = len(poses), poses[0]['Hips'][0]
        m = min(24,n) if n>2 else 1
        shown = sorted({round(i*(n-1)/max(1,m-1)) for i in range(m)})
        w, h, cols, scale = 150, 178, 12, 75
        im = Image.new('RGB',(w*min(cols,max(3,len(shown))),h*math.ceil(len(shown)/cols)+20),(240,238,235))
        d = ImageDraw.Draw(im)
        d.text((4,2),f"{name}   frames {n}   travel {poses[-1]['Hips'][0]-start:+.2f} m",fill=(0,0,0),font=font)
        for q,i in enumerate(shown):
            cx, cy, pose = (q%cols)*w+w//2, 20+(q//cols+1)*h-22, poses[i]
            at = lambda j: (cx+(pose[j][0]-pose['Hips'][0])*scale,cy-pose[j][1]*scale)
            d.line((cx-w//2+4,cy,cx+w//2-4,cy),fill=(190,185,180))
            for chain,color,width in CHAINS:
                d.line([at(j) for j in chain if j in pose],fill=color,width=width)
            d.text((cx-w//2+4,cy+4),f"f{i+1}  x{pose['Hips'][0]-start:+.2f}",fill=(60,60,60),font=font)
        im.save(out/f'{name}.png')
        ahead = lambda i,j: round(poses[i][j][0]-poses[i]['Hips'][0],2)
        far = {j:max(range(n),key=lambda i:ahead(i,j)) for j in ('LeftFoot','RightFoot','LeftHand','RightHand')}
        high = {j:max(range(n),key=lambda i:poses[i][j][1]) for j in far}
        air = [i+1 for i in range(n) if min(poses[i][j][1] for j in ('LeftToeBase','RightToeBase','LeftFoot','RightFoot','LeftHand','RightHand'))>.12]
        spot = lambda i,j: dict(frame=i+1,ahead=ahead(i,j),up=round(poses[i][j][1],2))
        info[name] = dict(frames=n,travel=round(poses[-1]['Hips'][0]-start,2),off_the_deck=[air[0],air[-1]] if air else None,
                          furthest={j:spot(i,j) for j,i in far.items()},highest={j:spot(i,j) for j,i in high.items()})
    (out/'info.json').write_text(json.dumps(info,indent=1))
    print(f'{len(info)} strips in {out}')


if __name__=='__main__':
    if '--' in sys.argv:
        dump(*(lambda a: (a[0],a[1:]))(sys.argv[sys.argv.index('--')+1:]))
    else:
        out, files = Path(sys.argv[1]), sys.argv[2:]
        out.mkdir(parents=True,exist_ok=True)
        with tempfile.TemporaryDirectory() as tmp:
            subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',__file__,'--',f'{tmp}/takes.json',*files],check=True,stdout=subprocess.DEVNULL)
            draw(out,json.loads(Path(tmp,'takes.json').read_text()))
