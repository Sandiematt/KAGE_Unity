"""What lets gear be drawn on Kage: the bald sheets' depth sheets, the pose of his joints, and pasting new drawings over an approved sheet.

A set whose character file says layers=True (contract.layered) is drawn without hair. Beside each colour picture render.py leaves a depth picture and
the pose of his 18 joints, and pack.py turns them into
  Depth/<Clip>.png          half the size of the clip's sheet, same layout, 8-bit grey: 0 he is not there, else 1+round(254*(x+45)/90), x the depth in mm,
                            small is near. Its BOTTOM LEFT corner is the sheet's: at the right and at the top it is filled up with 0 to a multiple of 4
                            pixels, which BC4 needs. Depth pixel = sheet pixel / 2, both counted from the bottom left, as a rect is. Every value is one
                            real surface: nothing is averaged. Where a pixel of it spans two surfaces the nearer one counts, and wherever the colour
                            sheet has any paint there is a depth.
  <manifest>_pose.bytes     'KPOS', int32 version, bones, clips; for each clip its id (a byte of length and ASCII), int32 images, and for each image and
                            joint seven int16: x y z in 1/100 mm, then the quaternion x y z w times 32767

Only the standard library is imported at the top: this file runs in Blender and in plain Python.
"""
import json
import math
import os
import struct
import time
from contextlib import contextmanager
from pathlib import Path

BONES = ('Hips','Spine','Spine1','Spine2','Neck','Head','RightArm','RightForeArm','RightHand','LeftArm','LeftForeArm','LeftHand',
         'RightUpLeg','RightLeg','RightFoot','LeftUpLeg','LeftLeg','LeftFoot')
VERSION = 1
NEAR, SPAN = -45, 90        # mm: the depths a sheet can hold begin at NEAR, SPAN deep
SWITCH = 'kage_depth'       # custom property of the view layer: 1 while a depth picture is drawn
CLOSE = 4                   # how far two pixels of one paint may differ, of 255: same_paint()
SLACK = .002                # cells a pivot or a blade's tip may differ from the approved drawing's


# ---- in Blender ---------------------------------------------------------------
def joints(costume):
    """The 18 joints of the finished drawing as 126 whole numbers, as the pose file holds them.

    The place is where the drawing has the joint: the head on the drawn head, a hand or elbow where the depth shift or the haft of a weapon took it. The
    turn is the bone's from the upright frame. An upper arm or forearm that was moved leans on with its drawn ends, or a plate on it would leave the sleeve.
    A thigh is the drawn one, for the hakama is flat and the bones lie far to either side of it: it starts at the socket of the trouser leg, 4 mm behind its
    cloth, and points to the drawn knee in the picture plane. A shin is the drawn one too, .3 mm nearer than the ankle or the cuff, whichever is nearer,
    and points from the knee to the foot in the picture plane.
    """
    from mathutils import Quaternion, Vector
    from costume import Costume

    def place(name):
        at = costume.position(name)
        for side in ('Right','Left'):
            at.x += {side+'ForeArm':.6,side+'Hand':1.}.get(name,0)*costume.shift.get(side,0)
        return at

    def hang(turn, start, end):
        """The turn swung so that its leg points from start to end in the picture plane."""
        line, down = end-start, Vector((0,0,-1))
        line.x = 0
        return (turn @ down).rotation_difference(line if line.length>.3 else down) @ turn
    found = []
    for name in BONES:
        if name=='Head':
            at, turn = Vector(costume.skull), costume.head.to_quaternion()
        else:
            at, turn = place(name), costume.frame(name)
        if name.endswith('UpLeg'):
            j = ('RightUpLeg','LeftUpLeg').index(name)
            hip, up = costume.position('Hips'), costume.plane('Hips')[0]
            at = Vector((costume.depth[j]+4,hip.y-up.y*1.8,hip.z-up.z*1.8))
            turn = hang(turn,at,costume.position(name.replace('UpLeg','Leg')))
        elif name.endswith('Leg'):
            foot = costume.position(name.replace('Leg','Foot'))
            turn = hang(turn,at,foot)
            at.x = min(foot.x,foot.x+(at.x-foot.x)*.52)+.3        # .52 of the way up is the cuff: KageCostume.measure()
        elif name.endswith('Arm'):
            child = name.replace('ForeArm','Hand') if 'Fore' in name else name.replace('Arm','ForeArm')
            rigged = Costume.position(costume,child)-Costume.position(costume,name)
            drawn = place(child)-at
            if rigged.length>.1 and drawn.length>.1:
                turn = rigged.rotation_difference(drawn) @ turn
        turn = Quaternion(turn).normalized()
        if turn.w<0:
            turn.negate()
        found += [max(-32767,min(32767,round(v*100))) for v in at]+[round(v*32767) for v in (turn.x,turn.y,turn.z,turn.w)]
    return found


def head_anchor(costume, uv, hidden):
    """Where the drawn head's frame is, its lean in the picture, whether something of his is drawn over it, and whether he faces the other way."""
    import dynamics
    from mathutils import Vector
    up = costume.head @ Vector((0,0,1))
    spots = [costume.skull+costume.head @ Vector((-7.2,*dynamics.head_point(p))) for p in ((954,766),(830,620),(880,880))]
    behind = sum(hidden(p/1000,.05) for p in spots)>=2
    return [*(round(v,4) for v in uv(costume.skull/1000)),round(math.degrees(math.atan2(up.y,up.z)),2),int(behind),0]


def add_switch(bpy):
    """Give every material a second face: its depth, shown while the view layer's SWITCH is 1. Culling stays, so contours keep their own depth."""
    bpy.context.view_layer[SWITCH] = 0.
    for m in bpy.data.materials:
        tree = m.node_tree
        end = tree and next((n for n in tree.nodes if n.type=='OUTPUT_MATERIAL' and n.is_active_output),None)
        if not end or not end.inputs['Surface'].links:
            continue
        def node(kind, **props):
            n = tree.nodes.new('ShaderNode'+kind)
            for k,v in props.items():
                setattr(n,k,v)
            return n
        switch = node('Attribute',attribute_type='VIEW_LAYER',attribute_name=SWITCH)
        split = node('SeparateXYZ')
        tree.links.new(node('NewGeometry').outputs['Position'],split.inputs[0])
        # (1+254*(x+45)/90)/255, so that eight bits hold 1+round(254*...)
        scaled = node('Math',operation='MULTIPLY_ADD',use_clamp=True)
        tree.links.new(split.outputs[0],scaled.inputs[0])
        scaled.inputs[1].default_value = 1000*254/SPAN/255
        scaled.inputs[2].default_value = (1-254*NEAR/SPAN)/255
        least = node('Math',operation='MAXIMUM')
        tree.links.new(scaled.outputs[0],least.inputs[0])
        least.inputs[1].default_value = 1/255
        paint, mix = node('Emission'), node('MixShader')
        tree.links.new(least.outputs[0],paint.inputs[0])
        tree.links.new(switch.outputs['Fac'],mix.inputs[0])
        tree.links.new(end.inputs['Surface'].links[0].from_socket,mix.inputs[1])
        tree.links.new(paint.outputs[0],mix.inputs[2])
        tree.links.new(mix.outputs[0],end.inputs['Surface'])


def draw_depth(bpy, costume, path):
    """The depth of the drawing that is posed now: the picture's own size, one sample in the middle of every pixel, no colour management.

    What the costume calls PAINTED is left out: only bodies have a depth. Its parts called Skull show in this picture alone.
    """
    s, layer = bpy.context.scene, bpy.context.view_layer
    first, inside = getattr(costume,'PAINTED',((),()))
    painted = [ob for name,ob in costume.parts.items() if not ob.hide_render and (name.startswith(first) or any(w in name for w in inside))]
    skull = [ob for name,ob in costume.parts.items() if name.startswith('Skull')]
    for ob in painted+skull:
        ob.hide_render = not ob.hide_render
    kept = s.eevee.taa_render_samples, s.render.filter_size, s.render.dither_intensity, s.view_settings.view_transform, s.render.filepath
    layer[SWITCH] = 1.
    s.eevee.taa_render_samples, s.render.filter_size, s.render.dither_intensity, s.view_settings.view_transform = 1, 0, 0, 'Raw'
    s.render.filepath = str(path)
    try:
        bpy.ops.render.render(write_still=True)
    finally:
        layer[SWITCH] = 0.
        s.eevee.taa_render_samples, s.render.filter_size, s.render.dither_intensity, s.view_settings.view_transform, s.render.filepath = kept
        for ob in painted+skull:
            ob.hide_render = not ob.hide_render


class Tray:
    """Draws several posed drawings with one render call, colour and depth: a call costs nearly as much for an empty scene as for one fighter.

    add() freezes the drawing that is posed now into three meshes in world space (what both pictures show, the colour's own, the depth's own) and a copy
    of the skinned body, in a cell of its own beside the others. draw() renders the cells and writes the loose pictures. They are those of one call each
    but for Blender's dither, which strews the last bit of a picture by the place in it: here there is none, and same_paint() takes no notice of it.
    """
    SIDE = 2800     # pixels a tray may be wide, for a graphics card that five of these share

    def __init__(self, bpy, cam, body, costume, pixels, wide, folder):
        """pixels and wide are the size of one picture in pixels and metres."""
        self.bpy, self.cam, self.body, self.costume, self.pixels, self.wide = bpy, cam, body, costume, pixels, wide
        self.across = max(1,self.SIDE//pixels)
        self.cells, self.work = [], Path(folder)/f'tray-{os.getpid()}.tga'

    def full(self):
        return len(self.cells)==self.across**2

    def parts(self):
        """The objects this drawing shows in both pictures, in the colour alone and in the depth alone."""
        first, inside = getattr(self.costume,'PAINTED',((),()))
        painted = {ob for name,ob in self.costume.parts.items() if name.startswith(first) or any(w in name for w in inside)}
        skull = {ob for name,ob in self.costume.parts.items() if name.startswith('Skull')}
        shown = [ob for ob in self.bpy.context.scene.objects if ob.type=='MESH' and ob is not self.body and (not ob.hide_render or ob in skull)]
        return [[ob for ob in shown if ob not in painted and ob not in skull],[ob for ob in shown if ob in painted],[ob for ob in shown if ob in skull]]

    def merge(self, objects, graph, shift):
        """One mesh of many objects as the modifiers leave them, in world space."""
        import numpy as np
        bpy, slots = self.bpy, {}
        where, corners, starts, paints, vertices, loops = [], [], [], [], 0, 0
        for ob in objects:
            mesh, matrix = ob.evaluated_get(graph).data, np.array(ob.matrix_world)
            n, m, k = len(mesh.vertices), len(mesh.loops), len(mesh.polygons)
            co, corner, start, paint = np.empty(n*3,np.float32), np.empty(m,np.int32), np.empty(k,np.int32), np.empty(k,np.int32)
            mesh.vertices.foreach_get('co',co), mesh.loops.foreach_get('vertex_index',corner)
            mesh.polygons.foreach_get('loop_start',start), mesh.polygons.foreach_get('material_index',paint)
            own = np.array([slots.setdefault(s.material,len(slots)) for s in ob.material_slots],np.int32)
            where.append(co.reshape(-1,3)@matrix[:3,:3].T+matrix[:3,3]+shift)
            corners.append(corner+vertices), starts.append(start+loops), paints.append(own[np.clip(paint,0,len(own)-1)])
            vertices, loops = vertices+n, loops+m
        mesh = bpy.data.meshes.new('Tray')
        mesh.vertices.add(vertices), mesh.loops.add(loops), mesh.polygons.add(sum(map(len,starts)))
        mesh.vertices.foreach_set('co',np.concatenate(where).astype(np.float32).ravel())
        mesh.loops.foreach_set('vertex_index',np.concatenate(corners))
        mesh.polygons.foreach_set('loop_start',np.concatenate(starts))
        for m in slots:
            mesh.materials.append(m)
        mesh.polygons.foreach_set('material_index',np.concatenate(paints))
        mesh.update(calc_edges=True)
        mesh.shade_flat()
        return self.put(mesh)

    def put(self, mesh):
        ob = self.bpy.data.objects.new('Tray',mesh)
        self.bpy.context.scene.collection.objects.link(ob)
        ob.hide_render = True
        return ob

    def add(self, colour, depth):
        """Freeze the drawing that is posed now. colour and depth are the pictures to write, or None."""
        from mathutils import Matrix, Vector
        bpy, n = self.bpy, len(self.cells)
        graph = bpy.context.evaluated_depsgraph_get()
        middle = (self.across-1)/2
        shift = Vector((0,-(n%self.across-middle)*self.wide,(middle-n//self.across)*self.wide))
        both, painted, skull = (self.merge(obs,graph,tuple(shift)) if obs else None for obs in self.parts())
        body = None
        if not self.body.hide_render:
            body = self.put(bpy.data.meshes.new_from_object(self.body.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph))
            body.matrix_world = Matrix.Translation(shift) @ self.body.matrix_world
        self.cells.append(dict(colour=colour,depth=depth,both=[ob for ob in (both,body) if ob],painted=painted,skull=skull))
        if self.full():
            self.draw()

    def draw(self):
        """Render what is on the tray and clear it."""
        if not self.cells:
            return
        import numpy as np
        bpy, cells, self.cells = self.bpy, self.cells, []
        s, layer = bpy.context.scene, bpy.context.view_layer
        mine = [ob for c in cells for ob in (*c['both'],c['painted'],c['skull']) if ob]
        shown = [ob for ob in s.objects if not ob.hide_render and ob.type=='MESH']
        kept = (self.cam.data.ortho_scale,s.render.resolution_x,s.render.resolution_y,s.render.filepath,s.render.image_settings.file_format,
                s.eevee.taa_render_samples,s.render.filter_size,s.render.dither_intensity,s.view_settings.view_transform)
        for ob in shown:
            ob.hide_render = True
        self.cam.data.ortho_scale = self.wide*self.across
        s.render.resolution_x = s.render.resolution_y = size = self.pixels*self.across
        s.render.filepath, s.render.image_settings.file_format, s.render.dither_intensity = str(self.work), 'TARGA_RAW', 0
        try:
            for field, extra in (('colour','painted'),('depth','skull')):
                if not any(c[field] for c in cells):
                    continue
                for c in cells:
                    for ob in c['both']:
                        ob.hide_render = not c[field]
                    for name in ('painted','skull'):
                        if c[name]:
                            c[name].hide_render = name!=extra or not c[field]
                if field=='depth':
                    layer[SWITCH] = 1.
                    s.eevee.taa_render_samples, s.render.filter_size, s.view_settings.view_transform = 1, 0, 'Raw'
                bpy.ops.render.render(write_still=True)
                page = read_tga(self.work)
                assert page.shape==(size,size,4), (page.shape,size)
                for n,c in enumerate(cells):
                    if c[field]:
                        x, y = n%self.across*self.pixels, n//self.across*self.pixels
                        own = page[y:y+self.pixels,x:x+self.pixels]
                        write_png(c[field],own if field=='colour' else np.where(own[...,3]>127,own[...,0],0)[...,None])
        finally:
            layer[SWITCH] = 0.
            (self.cam.data.ortho_scale,s.render.resolution_x,s.render.resolution_y,s.render.filepath,s.render.image_settings.file_format,
             s.eevee.taa_render_samples,s.render.filter_size,s.render.dither_intensity,s.view_settings.view_transform) = kept
            for ob in shown:
                ob.hide_render = False
            meshes = [ob.data for ob in mine]
            bpy.data.batch_remove(mine)
            bpy.data.batch_remove(meshes)
            self.work.unlink(missing_ok=True)


def read_tga(path):
    """An uncompressed 32-bit TARGA as rows of RGBA from the top."""
    import numpy as np
    data = np.fromfile(path,np.uint8)
    assert data[2]==2 and data[16]==32, (path,'is not a plain 32-bit TARGA')
    wide, high = int(data[12])+256*int(data[13]), int(data[14])+256*int(data[15])
    at = 18+int(data[0])
    page = data[at:at+wide*high*4].reshape(high,wide,4)[...,[2,1,0,3]]
    return page if data[17]&32 else page[::-1]


def write_png(path, picture):
    """A picture of 1 (grey) or 4 channels (RGBA), 8 bits each. What is clear holds nothing."""
    import numpy as np
    import zlib
    high, wide, channels = picture.shape
    if channels==4:
        picture = np.where(picture[...,3:]>0,picture,0)
    rows = np.zeros((high,1+wide*channels),np.uint8)
    rows[:,1:] = picture.reshape(high,-1)
    def chunk(kind, data):
        return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data))
    Path(path).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',wide,high,8,{1:0,4:6}[channels],0,0,0))+
                           chunk(b'IDAT',zlib.compress(rows.tobytes(),3))+chunk(b'IEND',b''))


# ---- in plain Python ----------------------------------------------------------
def pose_path(folder, who):
    return Path(folder)/who['manifest'].replace('_anims.json','_pose.bytes')


def read_poses(path):
    """{clip id: [bytes of each image]} of a pose file, or nothing if there is none."""
    path = Path(path)
    if not path.exists():
        return {}
    data, found = path.read_bytes(), {}
    mark, version, bones, clips = struct.unpack_from('<4siii',data)
    assert mark==b'KPOS' and version==VERSION and bones==len(BONES), (path,'is another kind of pose file')
    at, size = 16, bones*14
    for _ in range(clips):
        n = data[at]
        key = data[at+1:at+1+n].decode('ascii')
        images, = struct.unpack_from('<i',data,at+1+n)
        at += 5+n
        found[key] = [data[at+k*size:at+(k+1)*size] for k in range(images)]
        at += images*size
    assert at==len(data), (path,'is cut off')
    return found


def write_poses(path, poses):
    out = [struct.pack('<4siii',b'KPOS',VERSION,len(BONES),len(poses))]
    for key,images in poses.items():
        name = key.encode('ascii')
        out += [bytes([len(name)]),name,struct.pack('<i',len(images)),*images]
    replace(path,b''.join(out))


def pose_bytes(images):
    """The poses of a rendered clip's images, as read_poses() gives them."""
    return [struct.pack(f'<{len(BONES)*7}h',*im['pose']) for im in images]


def replace(path, data):
    """Write a file whole or not at all: a reader never finds half of it."""
    path = Path(path)
    part = path.with_name(path.name+'.part')
    part.write_bytes(data)
    for left in range(20,-1,-1):
        try:
            os.replace(part,path)
            return
        except PermissionError:     # somebody reads it just now
            if not left:
                raise
            time.sleep(.25)


@contextmanager
def locked(folder):
    """One at a time over a set's manifest and pose file: two packs of one set may run beside each other. The lock lies outside the project."""
    import msvcrt
    import re
    import tempfile
    path = Path(tempfile.gettempdir())/('kage-pack-'+re.sub(r'\W+','_',str(Path(folder).resolve()))+'.lock')
    with open(path,'a+b') as f:
        until = time.time()+600
        while True:
            try:
                f.seek(0)
                msvcrt.locking(f.fileno(),msvcrt.LK_NBLCK,1)
                break
            except OSError:
                if time.time()>until:
                    raise
                time.sleep(.2)
        try:
            yield
        finally:
            f.seek(0)
            msvcrt.locking(f.fileno(),msvcrt.LK_UNLCK,1)


def crop_box(sample, size):
    """The part of a picture, size pixels wide, that a manifest entry's rect shows. It may reach beyond the picture."""
    w, h = sample['rect'][2:]
    left, low = size*.5-sample['anchor'][0]*w, size*.85+sample['anchor'][1]*h
    assert abs(left-round(left))<.02 and abs(low-round(low))<.02, ('the anchor lies between two pixels',left,low)
    return round(left), round(low)-h, round(left)+w, round(low)


def depth_page(pictures, samples, alpha):
    """The depth sheet of a clip: its full-size depth pictures laid out by the rects of samples. alpha is that of the colour sheet, an array."""
    import numpy as np
    wide, high = (-(-n//8)*8 for n in alpha.shape[::-1])
    painted = np.zeros((high,wide),np.uint8)
    painted[high-alpha.shape[0]:,:alpha.shape[1]] = alpha
    page = np.zeros_like(painted)
    for im,sample in zip(pictures,samples):
        x, y, w, h = sample['rect']
        page[high-y-h:high-y,x:x+w] = np.asarray(im.crop(crop_box(sample,im.width)).getchannel(0))
    def blocks(a):
        return a.reshape(a.shape[0]//2,2,a.shape[1]//2,2)
    small = np.where(page==0,999,page.astype(np.int16))
    small = blocks(small).min((1,3))
    painted = blocks(painted).max((1,3))>0
    # The soft rim of the colour reaches a pixel further than the middle of any surface, and a line painted on the cloth may reach past the cloth's edge:
    # such a pixel takes the depth it borders on.
    left = -1
    while True:
        bare = painted&(small==999)
        if bare.sum() in (0,left):
            break
        left = bare.sum()
        around = np.pad(small,1,constant_values=999)
        low = np.min([around[1+dy:1+dy+small.shape[0],1+dx:1+dx+small.shape[1]] for dy in (-1,0,1) for dx in (-1,0,1)],axis=0)
        small = np.where(bare,low,small)
    small = np.where(painted&(small<999),small,0).astype(np.uint8)
    return small, int((painted&(small==0)).sum())


def bc4(page):
    """Bytes a depth sheet takes in the game."""
    return -(-page.shape[0]//4)*-(-page.shape[1]//4)*8


def save_page(im, path):
    """A picture written whole or not at all."""
    import io
    out = io.BytesIO()
    im.save(out,'PNG')
    Path(path).parent.mkdir(parents=True,exist_ok=True)
    replace(path,out.getvalue())


def write_depth(folder, clip, samples, alpha, frames):
    """Depth/<Clip>.png of a clip from its loose depth pictures. Returns its BC4 bytes."""
    from PIL import Image
    pictures = []
    for i in range(len(samples)):
        with Image.open(Path(frames)/f"{clip}_{i:02d}_depth.png") as im:
            pictures.append(im.convert('RGB'))
    page, bare = depth_page(pictures,samples,alpha)
    if bare:
        print('CHECK',clip,'has paint with no depth in',bare,'places')
    save_page(Image.fromarray(page),Path(folder)/'Depth'/f'{clip}.png')
    return bc4(page)


def differs(old, new):
    """Why new drawings can't take the places of a manifest's, or None."""
    if len(old['images'])!=len(new['images']):
        return f"{len(new['images'])} pictures where the manifest has {len(old['images'])}"
    if old['drawings']!=new['drawings'] or old.get('starts')!=new.get('starts'):
        return 'other drawings or starts than the manifest'
    worst = max((abs(a-b),field,i) for i,(p,q) in enumerate(zip(old['images'],new['images'])) for field in ('pivot','Blade_Tip') for a,b in zip(p[field],q[field]))
    if worst[0]>SLACK:
        return f'{worst[1]} of picture {worst[2]} lies {worst[0]:.4f} of a cell from the manifest'
    if not all('pose' in im for im in new['images']):
        return 'no poses: it was rendered without layers'


# ---- a set that is another one with a different sword ----------------------------
def cell_of(page, sample, size):
    """A picture of a sheet back in its cell, as an array. What is clear holds nothing."""
    import numpy as np
    from PIL import Image
    x, y, w, h = sample['rect']
    im = Image.new('RGBA',(size,size))
    im.paste(page.crop((x,page.height-y-h,x+w,page.height-y)),crop_box(sample,size)[:2])
    a = np.asarray(im).copy()
    a[a[...,3]==0] = 0
    return a


def same_paint(old, new):
    """new with old's own pixel wherever the two show the same paint: Blender's dither and the odd edge apart, a drawing made again is the approved one."""
    import numpy as np
    a, b = old.astype(np.int16), new.astype(np.int16)
    ink = lambda c: c[...,:3]*(c[...,3:]/255)
    # what is clear now is clear, or a breath of the old hair's edge would stay
    same = (np.abs(ink(a)-ink(b)).max(-1)<=CLOSE)&(np.abs(a[...,3]-b[...,3])<=CLOSE)&((b[...,3]>0)|(a[...,3]==0))
    return np.where(same[...,None],old,new)


def nearest(values, known, asked):
    """values with every asked place filled from the nearest known one."""
    import numpy as np
    from scipy.ndimage import distance_transform_edt
    if not known.any() or not asked.any():
        return values
    y, x = distance_transform_edt(~known,return_distances=False,return_indices=True)
    out = values.copy()
    out[asked] = values[y[asked],x[asked]]
    return out


def resworded(own, other, bald, deep):
    """One bald drawing of a set whose drawings differ from another's in sword and scabbard alone.

    own and other are the two approved drawings with hair, bald and deep the other's new colour and depth. All are cells of one size. Returns the colour
    and the depth, or None where a sword lies on the hair: what is under it can't be told from these.
    """
    import numpy as np
    from scipy.ndimage import binary_dilation, binary_erosion
    swords, head = (own!=other).any(-1), (bald!=other).any(-1)
    if (binary_dilation(head,iterations=2)&swords).any():
        return None
    colour = np.where(head[...,None],bald,own)
    if not swords.any():
        return colour, deep
    # Every paint is flat. One that shows only where the two drawings differ is a sword's, and so is the ink round it. The rest is his body.
    def tones(a):
        return (a.astype(np.uint32)@np.array([1,256,65536,16777216],np.uint32)).astype(np.uint32)
    body = np.unique(tones(own)[~swords&(own[...,3]==255)])
    reach = np.nonzero(swords)
    y0, y1, x0, x1 = max(0,reach[0].min()-24), reach[0].max()+25, max(0,reach[1].min()-24), reach[1].max()+25
    part = np.s_[y0:y1,x0:x1]
    swords, own, other, depth = swords[part], own[part], other[part], deep[part].copy()
    def is_sword(a):
        t, solid = tones(a), swords&(a[...,3]==255)&(a[...,:3].max(-1)>8)
        found, counts = np.unique(t[solid],return_counts=True)
        paint = solid&np.isin(t,found[(counts>=6)&~np.isin(found,body)])
        return binary_dilation(paint,structure=np.ones((3,3),bool),iterations=RIM)&swords&(a[...,3]>0)
    mine, his = is_sword(own), is_sword(other)
    # The depth of a sword is that well inside the other's (its edge pixels may have his body's), and goes on from there. Where only the other's was, his
    # body goes on from beside it.
    for deep_in in (2,1,0):
        both = (binary_erosion(his,iterations=deep_in) if deep_in else his)&(depth>0)
        if both.any():
            break
    blade = nearest(depth,both,mine&~both)
    flesh = nearest(depth,~swords&(depth>0),swords&~mine&(own[...,3]>0)&his)
    depth = np.where(mine,blade,np.where(swords&(own[...,3]>0),flesh,np.where(swords,0,depth)))
    whole = deep.copy()
    whole[part] = depth
    return colour, whole


RIM = 3                     # pixels of ink round a sword
REST = 'like_rest.json'     # in the render folder: the pictures of each clip that Blender has to draw (render.py --rest)


def reword(who, model, frames, model_frames, old, wanted, points):
    """Write the loose bald pictures of a set from those of the set it was drawn after, whose sword alone differs.

    old holds both sets' folders as they were approved, with hair. Returns the clips that are ready to be pasted. For a picture whose sword crosses the hair,
    and a clip the model has not or has in another count of drawings, REST says what is left for render.py --rest.
    """
    import numpy as np
    from PIL import Image
    frames, model_frames, old = Path(frames), Path(model_frames), Path(old)
    frames.mkdir(parents=True,exist_ok=True)
    def clips_of(w):
        return {c['id']:c for c in json.loads((old/w['dest']/w['manifest']).read_text())['clips']}
    own, his = clips_of(who), clips_of(model)
    rest, ready = {}, []
    for key in wanted:
        a, b = own[key], his.get(key)
        source = model_frames/f'{key}.json'
        same = b and len(a['images'])==len(b['images']) and a['drawings']==b['drawings'] and a.get('starts')==b.get('starts') and \
            all(abs(u-v)<1e-6 for p,q in zip(a['images'],b['images']) for u,v in zip(p['pivot'],q['pivot']))
        if not same:
            rest[key] = list(range(len(a['images'])))
            print(key+': not the drawings of',model['id']+', all',len(a['images']),'for Blender')
        elif not source.exists():
            print(key+':',model['id'],'has not been rendered yet')
            continue
        else:
            new = json.loads(source.read_text())
            left = []
            with Image.open(old/who['dest']/a['fileName']) as p, Image.open(old/model['dest']/b['fileName']) as q:
                pages = p.convert('RGBA'), q.convert('RGBA')
            for i,(p,q) in enumerate(zip(a['images'],b['images'])):
                name = f'{key}_{i:02d}'
                with Image.open(model_frames/f'{name}.png') as im:
                    bald = np.asarray(im.convert('RGBA')).copy()
                bald[bald[...,3]==0] = 0
                with Image.open(model_frames/f'{name}_depth.png') as im:
                    deep = np.asarray(im.convert('RGB'))[...,0]
                size = bald.shape[0]
                other = cell_of(pages[1],q,size)
                made = resworded(cell_of(pages[0],p,size),other,same_paint(other,bald),deep)
                if made is None:
                    left.append(i)
                    continue
                Image.fromarray(made[0]).save(frames/f'{name}.png',compress_level=3)
                Image.fromarray(np.dstack([made[1]]*3)).save(frames/f'{name}_depth.png',compress_level=3)
            print(f'{key}: {len(a["images"])-len(left)} of {len(a["images"])} pictures made'+(f', for Blender: {left}' if left else ''),flush=True)
            if left:
                rest[key] = left
            else:
                (frames/f'{key}.json').write_text(json.dumps({**a,'images':[
                    {**{k:v for k,v in p.items() if k not in ('rect','anchor')},**{k:m[k] for k in (*points,'pose','eye') if k in m}} for p,m in zip(a['images'],new['images'])]}))
        if key in rest:
            # Blender writes the clip's own entry with the pictures it drew. Without it, or with others, the clip has to wait.
            drawn = frames/f'{key}.json'
            if not drawn.exists() or json.loads(drawn.read_text()).get('rest')!=rest[key]:
                continue
        ready.append(key)
    with locked(frames):
        there = json.loads((frames/REST).read_text()) if (frames/REST).exists() else {}
        there = {k:v for k,v in there.items() if k not in wanted}
        there.update(rest)
        replace(frames/REST,json.dumps(there).encode())
    print('left for Blender:',sum(map(len,rest.values())),'pictures in',len(rest),'clips:',*(k for k in rest if k not in ready))
    return ready


def relayer(who, frames, home, dest, wanted, points, only_poses=False, old=None):
    """Paste bald full-size drawings over the sheets of an approved set, rect by rect, with their depth sheets and poses.

    home holds the set as it is. dest takes the result, and is home itself unless --into names another folder. points are the manifest's fields for effects.
    old may hold a copy of the set's folder as it was approved: outside the head its own pixels are kept, however often a clip is pasted.
    only_poses leaves the sheets alone and takes the poses and points of render.py --pose-only (<Clip>_pose.json).
    Returns the clips that were refused.
    """
    import numpy as np
    from PIL import Image
    frames, home, dest, old_sheets = Path(frames), Path(home), Path(dest), Path(old) if old else None
    library = json.loads((home/who['manifest']).read_text())
    known = {c['id']:c for c in library['clips']}
    dest.mkdir(parents=True,exist_ok=True)
    refused, done, poses, colour, depth = [], {}, {}, 0, 0
    for key in wanted:
        if key not in known:
            refused.append(key)
            print('REFUSED',key+': the manifest has no such clip')
            continue
        old, new = known[key], json.loads((frames/f"{key}{'_pose' if only_poses else ''}.json").read_text())
        why = differs(old,new)
        if only_poses and not why:
            poses[key] = pose_bytes(new['images'])
            done[key] = [{f:im[f] for f in points if f in im} for im in new['images']]
            print('poses of',key)
            continue
        with Image.open(home/old['fileName']) as im:
            size = im.size
        pictures = []
        for i in range(0 if why else len(new['images'])):
            with Image.open(frames/f'{key}_{i:02d}.png') as im:
                pictures.append(im.convert('RGBA'))
        lost = 0
        page = Image.new('RGBA',size)
        first = old_sheets/who['dest']/old['fileName'] if old_sheets else home
        with Image.open(first if first.is_file() else home/old['fileName']) as im:
            before = im.convert('RGBA')
        assert before.size==size, (key,'has another size in',old_sheets)
        for i,(im,sample) in enumerate(zip(pictures,old['images']) if not why else ()):
            x, y, w, h = sample['rect']
            box = crop_box(sample,im.width)
            spot = x, size[1]-y-h
            own = same_paint(np.asarray(before.crop((*spot,x+w,spot[1]+h))),np.asarray(im.crop(box)))
            page.paste(Image.fromarray(own),spot)
            seen = im.getbbox()
            if seen and (seen[0]<box[0] or seen[1]<box[1] or seen[2]>box[2] or seen[3]>box[3]):
                solid = np.asarray(im.getchannel('A')).copy()
                solid[max(0,box[1]):box[3],max(0,box[0]):box[2]] = 0
                lost = max(lost,int((solid>=128).sum()))
        if lost>12:
            why = f'up to {lost} painted pixels of a picture lie outside its place on the sheet'
        if why:
            refused.append(key)
            print('REFUSED',key+':',why)
            continue
        # The depth sheet first: a colour sheet without hair and without depth would show him bald.
        flat = write_depth(dest,key,old['images'],np.asarray(page.getchannel('A')),frames)
        save_page(page,dest/old['fileName'])
        colour, depth = colour+size[0]*size[1], depth+flat
        poses[key] = pose_bytes(new['images'])
        done[key] = [{f:im[f] for f in points if f in im} for im in new['images']]
        print(f"relayered {key}: {len(pictures)} pictures, sheet {size[0]}x{size[1]}, depth {flat/2**20:.2f} MB as BC4",flush=True)
    if done:
        with locked(dest):
            there = dest/who['manifest']
            if dest.resolve()!=home.resolve():
                # a folder of its own holds only the clips that were pasted into it
                kept = json.loads(there.read_text())['clips'] if there.exists() else []
                fresh = {c['id']:c for c in kept}
                fresh.update((k,known[k]) for k in done)
                library = {k:v for k,v in library.items() if k not in ('lender','borrowed')}
                library['clips'] = [fresh[c['id']] for c in known.values() if c['id'] in fresh]
            else:
                library = json.loads(there.read_text())
            for clip in library['clips']:
                for sample,more in zip(clip['images'],done.get(clip['id'],())):
                    sample.update(more)
            keep_poses(dest,who,poses,[c['id'] for c in library['clips']])
            replace(there,json.dumps(library,separators=(',',':')).encode())
    print(f'{len(done)} clips relayered into {dest}: sheets {colour/2**20:.1f} MB as BC7, depth {depth/2**20:.1f} MB as BC4')
    if refused:
        print('REFUSED:',*refused)
    return refused


def keep_poses(folder, who, poses, order):
    """Put clips into a set's pose file, in the manifest's order. Call it inside locked()."""
    path = pose_path(folder,who)
    merged = {**read_poses(path),**poses}
    write_poses(path,{k:merged[k] for k in order if k in merged})
