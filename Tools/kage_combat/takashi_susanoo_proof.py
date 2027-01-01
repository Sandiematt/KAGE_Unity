"""The Susanoo's pieces: rendered, packed, and put together as the game does it.

  python takashi_susanoo_proof.py render <folder> [piece ...]     the pieces (characters/takashi_susanoo_parts.py), each to a picture of its own. All by default
  python takashi_susanoo_proof.py pack <folder>                   Assets/Kage/Art/Sprites/Susanoo/takashi_susanoo.png and .json out of them, and their .meta files where there are none
  python takashi_susanoo_proof.py look <folder> <out.png>         the puppet out of the atlas with Takashi in it, on Act III's sky. Takashi: takashi_proof.py render <folder> susanoo
  python takashi_susanoo_proof.py trace <folder> <out.png> <susanoo.png>      the pieces where they were traced, beside the owner's picture
  python takashi_susanoo_proof.py sheets <folder>                 Screenshots/review/act3-sprites/takashi-susanoo-parts.png

assembled() is the puppet as TakashiSusanooView builds it: what is in the JSON and nothing else. All of its places are mm of Takashi's model, from the point on the deck
under the middle of his hips, x ahead and y up. A piece has its pivot on its bone. This same file runs inside Blender for the renders.
"""
import json
import os
import subprocess
import sys
import uuid
from math import cos, radians, sin
from pathlib import Path
import numpy as np

here = Path(__file__).resolve().parent
root = here.parents[1]
sys.path.insert(0,str(here))
from characters.takashi_susanoo_parts import BONES, DECK, MM, PIECES

ART = root/'Assets/Kage/Art/Sprites/Susanoo'
SIZE, GAP = 2048, 4
# How large each piece is drawn against the others. What is broad and soft, or lies behind Takashi or faint before him, needs less.
SHARE = {'susanoo_torso_back':.62,'susanoo_torso_front_fill':.62,'susanoo_sword':.86,'susanoo_flame_skirt':.80}
SWORD = 2.45                        # the wave blade against the one of Takashi's size
GRIPS = dict(near=-58.,far=-30.)      # how far a closed hand is turned in its wrist, with what it holds
SWORD_AIM = -80.                    # the way the blade leaves the closed hand, degrees clockwise from straight ahead
DEFAULT_FILL = .45
CLEAR = (866,806), (150,222), .12   # where Takashi stands the lacquer before him is thinner: its middle, its reach (pixels of the owner's picture), and what is left there
# What is drawn with what: (piece, bone, group, order in the group, hand it needs: side and kind)
PARTS = [
    ('susanoo_torso_back','ChestCore','back',0,''), ('susanoo_pauldron_far_under','PauldronL','back',1,''),
    ('susanoo_hand_fist_far','WristL','back',2,'far fist'), ('susanoo_hand_open','WristL','back',2,'far open'),
    ('susanoo_forearm_far','ElbowL','back',3,''), ('susanoo_sword','WeaponGrip','back',4,'far grip'), ('susanoo_hand_grip','WristL','back',5,'far grip'),
    ('susanoo_upper_arm_far','ShoulderL','back',6,''), ('susanoo_pauldron_far','PauldronL','back',7,''),
    ('susanoo_head','Neck','back',8,''), ('susanoo_hair','Hair','back',9,''),
    ('susanoo_torso_front_fill','ChestCore','front',0,''), ('susanoo_torso_front_lines','ChestCore','front',1,''), ('susanoo_flame_skirt','Skirt','front',2,''),
    ('susanoo_pauldron_near_under','PauldronR','front',3,''),
    ('susanoo_hand_fist','WristR','front',4,'near fist'), ('susanoo_hand_open','WristR','front',4,'near open'),
    ('susanoo_forearm','ElbowR','front',5,''),
    ('susanoo_upper_arm','ShoulderR','front',6,''), ('susanoo_pauldron_near','PauldronR','front',7,''), ('susanoo_sword','WeaponGrip','front',8,'near grip'), ('susanoo_hand_grip','WristR','front',9,'near grip')]


# ---- in Blender ----------------------------------------------------------------------------------------------------
def inside():
    import bpy
    from characters import takashi_susanoo_parts as S
    out, scale, *names = sys.argv[sys.argv.index('--')+1:]
    out, scale = Path(out), float(scale)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.world = bpy.data.worlds.new('none')
    for name in ('BLENDER_EEVEE','BLENDER_EEVEE_NEXT'):
        try:
            s.render.engine = name
            break
        except TypeError:
            pass
    s.eevee.taa_render_samples = 24
    s.render.film_transparent = True
    s.render.image_settings.file_format = 'PNG'
    s.render.image_settings.color_mode = 'RGBA'
    s.render.filter_size = 1.2
    s.view_settings.view_transform = 'Standard'
    s.render.dither_intensity = 0
    cam = s.camera = bpy.data.objects.new('camera',bpy.data.cameras.new('camera'))
    s.collection.objects.link(cam)
    cam.data.type, cam.data.clip_end, cam.rotation_euler = 'ORTHO', 1000, (np.pi/2,0,0)
    paints = S.materials()

    def frame(lo, hi, px):
        """Looks at a box (x, z) with px pixels a unit. Returns its upper left corner in the picture."""
        w, h = (int(np.ceil((b-a)*px/2))*2+8 for a,b in zip(lo,hi))
        s.render.resolution_x, s.render.resolution_y = w, h
        cam.data.ortho_scale = max(w,h)/px
        cam.location = ((lo[0]+hi[0])/2,-500,(lo[1]+hi[1])/2)
        return (lo[0]+hi[0])/2-w/2/px, (lo[1]+hi[1])/2+h/2/px

    def shoot(name, opacity, keep=1.):
        for kind,m in paints.items():
            m.node_tree.nodes['opacity'].outputs[0].default_value = opacity
            m.node_tree.nodes['keep'].outputs[0].default_value = keep if kind in ('fill','flatfill') else 1
        s.render.filepath = str(out/name)
        bpy.ops.render.render(write_still=True)

    for name in names:
        for ob in [o for o in s.collection.objects if o.type=='MESH']:
            bpy.data.objects.remove(ob)
        if name=='susanoo_sword':
            lo, hi = blade(S)
            px = scale*SHARE[name]*SWORD/S.MM*10
            corner = frame(lo,hi,px)
            s.render.filepath = str(out/f'{name}.png')
            bpy.ops.render.render(write_still=True)
            (out/f'{name}.json').write_text(json.dumps(dict(corner=corner,px=px,sword=True)))
            continue
        made = S.build(name,paints)
        box = np.array([tuple(v.co)[::2] for ob,_ in made for v in ob.data.vertices])
        runs = [(name,SHARE.get(name,1.))] if name!='susanoo_torso_front' else [(name+'_fill',SHARE[name+'_fill']),(name+'_lines',1.)]
        for piece,share in runs:
            fill, lines = piece.endswith('_fill'), piece.endswith('_lines')
            px = scale*share*100
            corner = frame(box.min(0),box.max(0),px)
            for ob,gold in made:
                ob.hide_render = fill and gold
            shoot(piece+'.png',0)
            shoot(piece+'.opacity.png',1,0 if lines else 1)
            if not lines:
                for ob,_ in made:
                    ob.hide_render = False
                shoot(piece+'.gold.png',1,0)
            (out/f'{piece}.json').write_text(json.dumps(dict(corner=[corner[0]*100,-corner[1]*100],px=px/100)))


def blade(S):
    """The wave blade of takashi_weapons.py in its own paints, seen from its side: tenths of its mm. Returns the box it fills."""
    import bpy
    from characters.takashi import PAINT, TONES, UNLIT
    from characters.takashi_weapons import wave_blade
    solid = wave_blade()
    v = np.array([tuple(p) for p in solid.vertices])/10
    mesh = bpy.data.meshes.new('blade')
    mesh.from_pydata(v.tolist(),[],solid.faces)
    names = sorted(set(solid.colors))
    for paint in names:
        m = bpy.data.materials.new(paint)
        m.use_nodes = True
        tree = m.node_tree
        tree.nodes.clear()
        new, link = tree.nodes.new, tree.links.new
        glow, out = new('ShaderNodeEmission'), new('ShaderNodeOutputMaterial')
        link(glow.outputs[0],out.inputs[0])
        rgb = lambda c: (*S.linear(np.array(c)/255),1)
        if paint in UNLIT or paint not in TONES:
            glow.inputs[0].default_value = rgb(PAINT[paint])
        else:
            deep, shade, light = TONES[paint]
            own, face, dot = new('ShaderNodeAttribute'), new('ShaderNodeNewGeometry'), new('ShaderNodeVectorMath')
            own.attribute_name = 'tone'
            dot.operation = 'DOT_PRODUCT'
            dot.inputs[1].default_value = (-.35,-.62,.70)
            link(face.outputs['Normal'],dot.inputs[0])
            a, b, ramp = new('ShaderNodeMath'), new('ShaderNodeMath'), new('ShaderNodeValToRGB')
            a.operation = b.operation = 'MULTIPLY_ADD'
            link(own.outputs['Fac'],a.inputs[0])
            a.inputs[1].default_value, a.inputs[2].default_value = .46, .36
            link(dot.outputs['Value'],b.inputs[0])
            b.inputs[1].default_value = .26
            link(a.outputs[0],b.inputs[2])
            link(b.outputs[0],ramp.inputs[0])
            marks = ramp.color_ramp.elements
            marks[0].position, marks[0].color, marks[1].position, marks[1].color = .215, rgb(deep), .775, rgb(light)
            for at,c in ((.235,shade),(.415,shade),(.435,PAINT[paint]),(.755,PAINT[paint])):
                marks.new(at).color = rgb(c)
            link(ramp.outputs[0],glow.inputs[0])
        mesh.materials.append(m)
    ink = bpy.data.materials.new('ink')
    ink.use_nodes = True
    ink.use_backface_culling = True
    tree = ink.node_tree
    tree.nodes.clear()
    glow, out = tree.nodes.new('ShaderNodeEmission'), tree.nodes.new('ShaderNodeOutputMaterial')
    glow.inputs[0].default_value = (*S.linear(np.array((38,10,12))/255),1)
    tree.links.new(glow.outputs[0],out.inputs[0])
    mesh.materials.append(ink)
    mesh.polygons.foreach_set('material_index',[names.index(c) for c in solid.colors])
    mesh.attributes.new('tone','FLOAT','POINT').data.foreach_set('value',np.asarray(solid.tones,'f4'))
    ob = bpy.data.objects.new('blade',mesh)
    bpy.context.collection.objects.link(ob)
    group = ob.vertex_groups.new(name='ink')
    for i,w in enumerate(solid.ink):
        group.add([i],float(w),'REPLACE')
    mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
    mesh.set_sharp_from_angle(angle=radians(34))
    hull = ob.modifiers.new('ink','SOLIDIFY')
    hull.thickness, hull.offset, hull.use_flip_normals, hull.use_rim = .024, 1, True, False
    hull.material_offset = len(names)
    hull.vertex_group = 'ink'
    lo, hi = v.min(0)[[0,2]]-.03, v.max(0)[[0,2]]+.03
    return lo, hi


# ---- outside it ----------------------------------------------------------------------------------------------------
def names():
    return [*PIECES,'susanoo_sword']


def files():
    return [n for p in names() for n in ([p+'_fill',p+'_lines'] if p=='susanoo_torso_front' else [p])]


def render(out, pieces, scale=None):
    from takashi_proof import blender
    out = Path(out)
    out.mkdir(parents=True,exist_ok=True)
    scale = scale or (float((out/'scale.txt').read_text()) if (out/'scale.txt').exists() else 1.2)
    (out/'scale.txt').write_text(str(scale))
    from concurrent.futures import ThreadPoolExecutor
    asked = pieces or names()
    parts = [asked[i::2] for i in range(2) if asked[i::2]]
    def one(i):
        return blender(__file__,[str(out),str(scale),*parts[i]],{},out/f'log{i}.txt')
    with ThreadPoolExecutor(2) as pool:
        codes = list(pool.map(one,range(len(parts))))
    for i,code in enumerate(codes):
        if code:
            print((out/f'log{i}.txt').read_text(encoding='utf-8',errors='replace')[-3500:])
    if any(codes):
        raise SystemExit(1)


def halo(im, px):
    """A faint golden light round the blade."""
    from PIL import Image, ImageFilter
    r = round(3.2*px)
    big = Image.new('RGBA',(im.width+4*r,im.height+4*r))
    big.paste(im,(2*r,2*r))
    a = big.getchannel('A').filter(ImageFilter.GaussianBlur(r*.72)).point(lambda v: min(255,round(v*.62)))
    light = Image.new('RGBA',big.size,(255,196,62,0))
    light.putalpha(a)
    light.alpha_composite(big)
    return light, 2*r


def bloom(a, gold, px, much=1.):
    """The light of the gold on the lacquer beside it, whichever plate that is on."""
    from PIL import Image, ImageFilter
    lit = np.asarray(gold.convert('RGB'),float)[...,0]*np.asarray(gold.getchannel('A'),float)/255
    near, far = (np.asarray(Image.fromarray(lit.astype('uint8')).filter(ImageFilter.GaussianBlur(r*px)),float)/255 for r in (3.5,17))
    share = np.clip((near*.66+far*.95)*(1-lit/255),0,.72)[...,None]*much
    colour = a[...,:3]*(1-share)+np.array([255.,122,12])*share*(.55+.45*a[...,:3].max(-1,keepdims=True)/255)
    return np.dstack([colour,a[...,3]]).round().astype('uint8')


def piece(out, name):
    """A rendered piece with its opacity in its alpha, cut to what is there. Returns the picture, where its upper left corner is (pixels of the owner's picture), and its own pixels to one of those."""
    from PIL import Image
    out = Path(out)
    place = json.loads((out/f'{name}.json').read_text())
    im = Image.open(out/f'{name}.png').convert('RGBA')
    px = place['px']
    if place.get('sword'):
        # Sizes of the sword: tenths of its own mm, before SWORD.
        im, r = halo(im,px/10/SWORD*MM)
        corner, px = np.array([place['corner'][0]-r/px,-place['corner'][1]-r/px])*10*SWORD/MM, px/10/SWORD*MM
    else:
        opaque = np.asarray(Image.open(out/f'{name}.opacity.png').convert('RGB'),float)[...,0]
        a = np.asarray(im).copy()
        a[...,3] = np.round(a[...,3]*opaque/255)
        if not name.endswith('_lines'):
            a = bloom(a,Image.open(out/f'{name}.gold.png').convert('RGBA'),px,.62 if name=='susanoo_head' else 1.)
        im, corner = Image.fromarray(a,'RGBA'), np.array(place['corner'])
    if name=='susanoo_torso_front_fill':
        a = np.asarray(im).copy()
        y, x = np.mgrid[:im.height,:im.width]
        far = np.hypot((corner[0]+x/px-CLEAR[0][0])/CLEAR[1][0],(corner[1]+y/px-CLEAR[0][1])/CLEAR[1][1])
        t = np.clip((far-.72)/.55,0,1)
        a[...,3] = np.round(a[...,3]*(CLEAR[2]+(1-CLEAR[2])*t*t*(3-2*t)))
        im = Image.fromarray(a,'RGBA')
    box = im.getchannel('A').point(lambda v: 255*(v>2)).getbbox()
    return im.crop(box), corner+np.array(box[:2])/px, px


def bled(a, times=4):
    """Colour carried out under the clear pixels beside an edge, so that no dark fringe comes in when it is sampled between pixels."""
    a = a.astype(float)
    known, colour = a[...,3]>3, a[...,:3].copy()
    colour[~known] = 0
    for _ in range(times):
        total, count = np.zeros_like(colour), np.zeros(known.shape)
        for dy,dx in ((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,-1),(1,-1),(-1,1)):
            k, c = np.roll(known,(dy,dx),(0,1)), np.roll(colour,(dy,dx),(0,1))
            total += c*k[...,None]
            count += k
        new = ~known&(count>0)
        colour[new] = total[new]/count[new][:,None]
        known |= new
    return np.dstack([colour,a[...,3]]).round().astype('uint8')


def skyline(sizes, side):
    """Places for boxes on a square: the largest first, or else the best of some hundreds of other orders. None: they do not fit."""
    import random
    dice, order = random.Random(7), sorted(sizes,key=lambda n: (-max(sizes[n]),-min(sizes[n])))
    for _ in range(3000):
        found = stacked(sizes,order,side)
        if found:
            return found
        order = sorted(sizes,key=lambda n: -max(sizes[n])*dice.uniform(.55,1.5))
    return None


def stacked(sizes, order, side):
    """Each box as low and as far left as it goes."""
    line, places = [(0,0,side)], {}         # x, y, width
    for name in order:
        w, h = sizes[name]
        best = None
        for i,(x,_,_) in enumerate(line):
            if x+w>side:
                break
            y, left, j = 0, w, i
            while left>0:
                y = max(y,line[j][1])
                left -= line[j][2]
                j += 1
            if y+h<=side and (best is None or (y+h,x)<best[:2]):
                best = y+h, x, y
        if best is None:
            return None
        top, x, y = best
        places[name] = x, y
        new = []
        for a,b,c in line:
            if a<x:
                new.append((a,b,min(c,x-a)))
            if a+c>x+w:
                start = max(a,x+w)
                new.append((start,b,a+c-start))
        new.append((x,top,w))
        line = sorted(new)
    return places


def pack(out):
    from PIL import Image
    cut = {n:piece(out,n) for n in files()}
    places = None
    sizes = {n:(im.width+GAP,im.height+GAP) for n,(im,_,_) in cut.items()}
    places = skyline(sizes,SIZE-GAP)
    full = sum(w*h for w,h in sizes.values())/SIZE**2
    print(f'{full*100:.0f} % of the atlas')
    if places is None:
        return False
    atlas = np.zeros((SIZE,SIZE,4),'uint8')
    sprites = []
    bone = lambda n: np.array(BONES[n][1],float)
    home = {p:b for p,b,*_ in PARTS}
    home['susanoo_hand_open'] = home['susanoo_hand_grip'] = 'WristR'
    for name,(im,corner,px) in cut.items():
        x, y = places[name][0]+GAP, places[name][1]+GAP
        atlas[y:y+im.height,x:x+im.width] = np.asarray(im)
        pivot = np.zeros(2) if name=='susanoo_sword' else bone(home[name])
        at = (pivot-corner)*px
        sprites.append(dict(name=name,x=x,y=SIZE-y-im.height,width=im.width,height=im.height,pivotX=round(at[0]/im.width,5),pivotY=round(1-at[1]/im.height,5),pixelsPerMm=round(px/MM,4)))
    ART.mkdir(parents=True,exist_ok=True)
    Image.fromarray(bled(atlas),'RGBA').save(ART/'takashi_susanoo.png',optimize=True)
    def rest(n):
        x, y = (bone(n)-DECK)*MM
        return dict(name=n,parent=BONES[n][0] or '',x=round(x,3),y=round(-y,3),turn=BONES[n][2])
    parts = [dict(sprite=p,bone=b,group=g,order=o,hand=h,turn=SWORD_AIM if p=='susanoo_sword' else GRIPS[h[:-5]] if p=='susanoo_hand_grip' else 0) for p,b,g,o,h in PARTS]
    data = dict(atlas='takashi_susanoo.png',size=SIZE,takashiMm=93.5,frontFillAlpha=DEFAULT_FILL,nearHand='grip',farHand='fist',groups=[dict(name='back',sortingOrder=-5),dict(name='front',sortingOrder=4)],
                bones=[rest(n) for n in BONES],sprites=sprites,parts=parts)
    (ART/'takashi_susanoo.json').write_text(json.dumps(data,indent=1)+'\n',encoding='utf-8',newline='\n')
    metas()
    for d in sprites:
        print(f"{d['name']:28} {d['width']:4} x {d['height']:4}   {d['pixelsPerMm']:.2f} px a mm")
    return True


def metas():
    """The importer settings of the other sprites, and a GUID of its own for each file that has none."""
    guid = lambda: uuid.uuid4().hex
    def write(path, text):
        if not path.exists():
            path.write_text(text,encoding='utf-8',newline='\n')
    beside = root/'Assets/Kage/Art/Sprites'
    swap = lambda path: __import__('re').sub(r'guid: \w+','guid: '+guid(),path.read_text(encoding='utf-8'),count=1)
    write(ART.with_name('Susanoo.meta'),swap(beside/'Roster.meta'))
    write(ART/'takashi_susanoo.json.meta',swap(beside/'Kage/kage_anims.json.meta'))
    import re
    text = swap(beside/'Kage/Kage_Hit.png.meta')
    text = re.sub(r'  internalIDToNameTable:\n.*?  externalObjects','  internalIDToNameTable: []\n  externalObjects',text,flags=re.S)
    text = re.sub(r'    sprites:\n.*?    outline: \[\]\n    customData','    sprites: []\n    outline: []\n    customData',text,flags=re.S)
    text = re.sub(r'    nameFileIdTable:\n.*?  mipmapLimit','    nameFileIdTable: {}\n  mipmapLimit',text,flags=re.S)
    text = text.replace('spriteMode: 2','spriteMode: 1').replace('spriteMeshType: 1','spriteMeshType: 0')
    write(ART/'takashi_susanoo.png.meta',text)


# ---- the puppet ----------------------------------------------------------------------------------------------------
def clockwise(degrees):
    """A turn clockwise as it is seen, for places with y up."""
    c, s = cos(radians(degrees)), sin(radians(degrees))
    return np.array([[c,s],[-s,c]])


def posed(data):
    """Where every bone is, in mm, and its turn: each goes with its parent."""
    rest = {b['name']:b for b in data['bones']}
    found = {}
    grip = next(((w,next(p['turn'] for p in data['parts'] if p['hand']==side+' grip' and p['bone']==w)) for side,w in (('near','WristR'),('far','WristL')) if data[side+'Hand']=='grip'),None)
    def bone(n):
        if n not in found:
            b = rest[n]
            own, turn = np.array([b['x'],b['y']]), clockwise(b['turn'])
            if b['parent']:
                p = rest[b['parent']]
                at, whole = bone(b['parent'])
                if n=='WeaponGrip' and grip:
                    # The weapon goes with the hand that is closed round a hilt, and turns in the wrist with it.
                    at, whole = bone(grip[0])
                    whole = whole@clockwise(grip[1])
                own, turn = at+whole@(own-np.array([p['x'],p['y']])), whole@turn
            found[n] = own, turn
        return found[n]
    return {n:bone(n) for n in rest}


def drawn(data, atlas, group, px, size, origin, fill=None, only=None):
    """A group of the puppet on a clear picture, px pixels a mm, its deck point at origin."""
    from PIL import Image
    im = Image.new('RGBA',size)
    sprites, bones = {s['name']:s for s in data['sprites']}, posed(data)
    for part in sorted((p for p in data['parts'] if p['group']==group),key=lambda p: p['order']):
        side, _, kind = part['hand'].partition(' ')
        if side and data[side+'Hand']!=kind or only and part['sprite'] not in only:
            continue
        if side=='far' and part['bone']=='WeaponGrip' and data['nearHand']=='grip':
            continue                    # there is one blade
        s = sprites[part['sprite']]
        x, y = s['x'], data['size']-s['y']-s['height']
        cut = atlas.crop((x-2,y-2,x+s['width']+2,y+s['height']+2)).convert('RGBa')
        at, turn = bones[part['bone']]
        turn = turn@clockwise(part['turn'])
        k = px/s['pixelsPerMm']
        # From a pixel of the picture back to a pixel of the sprite. A picture's y goes down.
        flip = np.diag([1,-1])
        m = flip@turn@flip*k
        if k<.8:
            # Shrunk first: an affine turn samples only the pixels beside a place.
            small = cut.resize((max(1,round(cut.width*k)),max(1,round(cut.height*k))),Image.Resampling.LANCZOS)
            m = m@np.diag([cut.width/small.width,cut.height/small.height])
            pivot = np.array([(s['pivotX']*s['width']+2)*small.width/cut.width,((1-s['pivotY'])*s['height']+2)*small.height/cut.height])
            cut = small
        else:
            pivot = np.array([s['pivotX']*s['width']+2,(1-s['pivotY'])*s['height']+2])
        back, where = np.linalg.inv(m), np.array(origin)+flip@at*px
        move = pivot-back@where
        layer = cut.transform(size,Image.Transform.AFFINE,(back[0,0],back[0,1],move[0],back[1,0],back[1,1],move[1]),Image.Resampling.BICUBIC).convert('RGBA')
        if part['sprite'].endswith('_fill'):
            a = data['frontFillAlpha'] if fill is None else fill
            layer.putalpha(layer.getchannel('A').point(lambda v: round(v*a)))
        im.alpha_composite(layer)
    return im


def read():
    from PIL import Image
    return json.loads((ART/'takashi_susanoo.json').read_text(encoding='utf-8')), Image.open(ART/'takashi_susanoo.png').convert('RGBA')


def reach(data):
    """The box the puppet fills, mm: left, right, low, high."""
    bones, sprites, p = posed(data), {s['name']:s for s in data['sprites']}, []
    for part in data['parts']:
        side, _, kind = part['hand'].partition(' ')
        if side and data[side+'Hand']!=kind:
            continue
        s, (at,turn) = sprites[part['sprite']], bones[part['bone']]
        for u in (0,1):
            for v in (0,1):
                p.append(at+turn@clockwise(part['turn'])@(np.array([(u-s['pivotX'])*s['width'],(v-s['pivotY'])*s['height']])/s['pixelsPerMm']))
    p = np.array(p)
    return p[:,0].min(), p[:,0].max(), p[:,1].min(), p[:,1].max()


def assembled(inner, cell=768, change=None):
    """Takashi in his Susanoo, as the game draws them: the back group, he, the front group. inner: his picture, 768 px a cell, his hips in the middle of it and the deck at .85 of its
    height, or None. Returns the picture, at cell px a cell, and where in it the point on the deck under his hips is."""
    from PIL import Image
    from characters.takashi import MM as CELL_MM        # mm to a pixel of a cell of 384
    data, atlas = read()
    data.update(change or {})
    px = cell/384/CELL_MM
    left, right, low, high = (v*px for v in reach(data))
    if inner is not None:
        k = cell/768
        if k!=1:
            inner = inner.convert('RGBa').resize((round(inner.width*k),round(inner.height*k)),Image.Resampling.LANCZOS).convert('RGBA')
        left, right, low, high = min(left,-inner.width/2), max(right,inner.width/2), min(low,-inner.height*.15), max(high,inner.height*.85)
    origin = round(4-left), round(high+4)
    size = round(origin[0]+right+4), round(origin[1]-low+4)
    im = drawn(data,atlas,'back',px,size,origin)
    if inner is not None:
        im.alpha_composite(inner,(round(origin[0]-inner.width/2),round(origin[1]-inner.height*.85)))
    im.alpha_composite(drawn(data,atlas,'front',px,size,origin))
    box = im.getbbox()
    return im.crop(box), (origin[0]-box[0],origin[1]-box[1])


def takashi(out):
    from takashi_proof import picture
    return picture(out,'susanoo')


def look(out, to, cell=768, change=None):
    from soma_proof import scene
    im, (x,y) = assembled(takashi(out),cell,change)
    wide, floor = im.width+80, y+40
    bg = scene(wide,floor+max(50,im.height-y+20),floor,(wide*2//3,floor//3,round(cell*.3)))
    bg.alpha_composite(im,(40,40))
    bg.convert('RGB').save(to)
    print(to,bg.size)


def trace(out, to, picture, pieces=(), size=1.):
    """Every piece where it was traced, on a plain ground, beside the owner's picture."""
    from PIL import Image
    ground = (226,208,150,255)
    im = Image.new('RGBA',(1536,1024),ground)
    order = [p for g in ('back','front') for p,_,group,_,h in PARTS if group==g and 'open' not in h and 'grip' not in h]
    for name in (pieces or order):
        cut, corner, px = piece(out,name)
        cut = cut.convert('RGBa').resize((max(1,round(cut.width/px)),max(1,round(cut.height/px))),Image.Resampling.LANCZOS).convert('RGBA')
        im.alpha_composite(cut,(max(0,round(corner[0])),max(0,round(corner[1]))))
    his = Image.new('RGBA',im.size,ground)
    his.alpha_composite(Image.open(picture).convert('RGBA'))
    both = Image.new('RGB',(3072,1024))
    both.paste(im.convert('RGB'),(0,0))
    both.paste(his.convert('RGB'),(1536,0))
    both.save(to)
    print(to)


def sheets(out):
    """The proof: every piece with its name, he in it on Act III's sky with Kage before him, the same with its joints marked, and by outline alone."""
    from PIL import Image
    from akari_proof import words
    from soma_proof import approved, put, scene
    from characters.takashi import MM as CELL_MM
    wide, edge, ink = 2600, 40, (58,26,8)
    data, atlas = read()
    his, kage = takashi(out), approved('KageCombat').transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    bone = {}
    for p in data['parts']:
        bone.setdefault(p['sprite'],[]).append(p['bone'])
    # the pieces, all at one scale, in rows
    k, rows, row, x = 2.3, [], [], edge
    for s in sorted(data['sprites'],key=lambda s: -s['height']/s['pixelsPerMm']):
        cut = atlas.crop((s['x'],data['size']-s['y']-s['height'],s['x']+s['width'],data['size']-s['y']))
        f = k/s['pixelsPerMm']
        cut = cut.convert('RGBa').resize((round(s['width']*f),round(s['height']*f)),Image.Resampling.LANCZOS).convert('RGBA')
        room = max(cut.width,390)
        if x+room>wide-edge:
            rows.append(row)
            row, x = [], edge
        row.append((s,cut,x+room//2,f))
        x += room+30
    rows.append(row)
    heights = [max(c.height for _,c,_,_ in r)+96 for r in rows]
    top = 110
    parts = Image.new('RGBA',(wide,top+sum(heights)),(230,214,160,255))
    words(parts,(wide//2,22),"Takashi's Susanoo: its pieces out of the atlas, all at one scale. The cross is the pivot",38,ink)
    for r,h in zip(rows,heights):
        for s,cut,mid,f in r:
            left, up = mid-cut.width//2, top+h-96-cut.height
            parts.alpha_composite(cut,(left,up))
            if s['pivotY']<1.1:
                cross(parts,left+s['pivotX']*cut.width,up+(1-s['pivotY'])*cut.height,7)
            words(parts,(mid,top+h-90),s['name'].replace('susanoo_',''),25,ink)
            words(parts,(mid,top+h-58),f"{s['width']} x {s['height']} px, {s['pixelsPerMm']:.2f} px a mm, on {' or '.join(sorted(set(bone[s['name']])))}",18,ink)
        top += h
    # he in it, and Kage before him
    cell = 720
    im, (x,y) = assembled(his,cell)
    floor = y+80
    great = scene(wide,floor+110,floor,(wide*3//5,floor//3,210))
    great.alpha_composite(im,(edge,floor-y))
    put(great,kage,wide-310,floor,cell/384)
    words(great,(wide//2,floor+66),'Out of the atlas as the game draws it, Takashi inside at his true size, and Kage',30,(246,232,190))
    # the joints, and the outline
    cell, half = 430, wide//2
    im, (x,y) = assembled(his,cell)
    floor, at = y+50, ((half-im.width)//2,50)
    low = scene(wide,floor+90,floor,(half+half*3//5,floor//3,130))
    low.alpha_composite(im,at)
    px = cell/384/CELL_MM
    for n,((u,v),_) in posed(data).items():
        u, v = at[0]+x+u*px, at[1]+y-v*px
        cross(low,u,v,9)
        label(low,u+12,v+(26 if n=='WeaponGrip' else -12),n)
    dark = Image.new('RGBA',im.size,(44,18,8,255))
    dark.putalpha(im.getchannel('A').point(lambda v: min(255,v*2)))
    low.alpha_composite(dark,(half+at[0],at[1]))
    words(low,(half//2,floor+44),'The joints',28,(246,232,190))
    words(low,(half+half//2,floor+44),'By its outline alone',28,(246,232,190))
    sheet = Image.new('RGB',(wide,great.height+parts.height+low.height))
    down = 0
    for part in (great,low,parts):
        sheet.paste(part.convert('RGB'),(0,down))
        down += part.height
    to = root/'Screenshots/review/act3-sprites/takashi-susanoo-parts.png'
    to.parent.mkdir(parents=True,exist_ok=True)
    sheet.save(to)
    print(to,sheet.size)


def cross(im, x, y, r):
    from PIL import ImageDraw
    d = ImageDraw.Draw(im)
    for width,paint in ((6,(20,20,40)),(2,(90,240,255))):
        grow = 2 if width>2 else 0
        d.line([x-r-grow,y,x+r+grow,y],fill=paint,width=width)
        d.line([x,y-r-grow,x,y+r+grow],fill=paint,width=width)


def label(im, x, y, text):
    from PIL import ImageDraw, ImageFont
    try:
        font = ImageFont.truetype('segoeuib.ttf',19)
    except OSError:
        font = ImageFont.load_default(19)
    ImageDraw.Draw(im).text((x,y),text,font=font,fill=(200,250,255),stroke_width=3,stroke_fill=(20,20,40),anchor='ls')


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    else:
        what, folder, *rest = sys.argv[1:]
        if what=='render':
            render(folder,rest)
        elif what=='pack':
            if not pack(folder):
                raise SystemExit('They do not fit. Render them smaller: scale.txt in the folder, pixels to one of the owner\'s picture')
        elif what=='look':
            look(folder,*rest)
        elif what=='trace':
            trace(folder,*rest[:2],rest[2:])
        else:
            sheets(folder)
