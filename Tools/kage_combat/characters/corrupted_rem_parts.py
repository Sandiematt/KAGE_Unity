"""Corrupted Rem, put together: one skeleton, one size, three phases. Needs Blender.

He is the owner's Phase 1 rig (assets/corrupted_rem/phase1.npz, made by corrupted_rem_prepare.py). KAGE's master body is posed by render.py as for everybody else; settle() lays that pose on
Rem's own bones, and everything of his hangs on those. The clip field phase (1, 2 or 3) chooses who stands there. The phases share the lower body and differ in what the kits make of the rest.

KITS. Each part of him is a module of its own with a class Kit:

  class Kit:
      def __init__(self, rem):        makes the meshes of rem.phase, once. Called when that phase is first drawn
      def move(self, draw):           every simulated step. Run the chains (rem.hang) here; lay cloth meshes (piece.lay) only if draw

SPACE. Millimetres, upright: +X his left, -Y ahead, +Z up, in his rest pose: arms out at an A, soles on z 0, hair to z 87. rem.rest[bone] is where a joint is there (numpy). Model everything in that
pose, where it sits on him there, and say what it hangs on. The host poses it for every drawing.

The camera looks along +X from his right side, so he faces right in the picture. Smaller world x is nearer. Front, back and three-quarter views are made by turning him, never the camera.
"""
import importlib
import os
from pathlib import Path
import bpy
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import Costume, X
from characters.corrupted_rem_ink import INNER, OUTER, Paints, normals

ASSETS = Path(__file__).resolve().parents[1]/'assets/corrupted_rem'
MODULES = ('corrupted_rem_body','corrupted_rem_head','corrupted_rem_shawl','corrupted_rem_arms','corrupted_rem_void','corrupted_rem_sash','corrupted_rem_spirits')
BEHIND = 90.                    # mm the contour is drawn behind him
# Which joint a bone points at, where the two skeletons rest a little differently
AIM = dict(LeftShoulder='LeftArm',LeftArm='LeftForeArm',LeftForeArm='LeftHand',RightShoulder='RightArm',RightArm='RightForeArm',RightForeArm='RightHand',
           LeftUpLeg='LeftLeg',LeftLeg='LeftFoot',RightUpLeg='RightLeg',RightLeg='RightFoot')


class Piece:
    """One mesh of his. bind: how it is posed (see RemCostume.part). lay(points) puts it where the points are, already posed, mm."""
    def __init__(self, rem, name, ob, twin, rest, weights, soft, thick, count):
        self.rem, self.name, self.ob, self.twin, self.rest, self.weights, self.soft, self.thick, self.count = rem, name, ob, twin, rest, weights, soft, thick, count
        self.phase, self.layer, self.shown = rem.phase, None, True

    def show(self, yes=True):
        """Whether it is in the drawing, as long as its phase and its layer are."""
        self.shown = yes

    def lay(self, points, soft=None):
        points = np.asarray(points,float)
        if self.thick is not None:
            faces, half = self.thick
            n = normals(points,faces)
            points = np.concatenate([points+n*half,points-n*half])
        self.ob.data.vertices.foreach_set('co',points.astype(np.float32).ravel())
        if soft is not None:
            self.ob.data.attributes['soft'].data.foreach_set('vector',np.asarray(soft,np.float32).ravel())
        self.ob.data.update()

    def tone(self, values):
        """-1 to 1 by point: how much it leans to the shade or to the light band, whatever the light does."""
        values = np.broadcast_to(np.asarray(values,np.float32),(len(self.ob.data.vertices) if self.thick is None else self.count,))
        if self.thick is not None:
            values = np.concatenate([values,values])
        data = self.ob.data
        at = data.attributes.get('tone') or data.attributes.new('tone','FLOAT','POINT')
        at.data.foreach_set('value',np.ascontiguousarray(values,np.float32))


class RemCostume(Costume):
    legs, shins = 1.034, .872           # his thigh and shin against the master's, so that render.py plants the feet he really has
    OUTLINE = True

    def __init__(self, rig, body, emission, who):
        self.rig, self.body, self.who = rig, body, who
        self.ink, self.parts, self.materials = 1., {}, [None]
        self.upright = Quaternion((1,0,0),-np.pi/2)
        self.sheathed, self.dye, self.weapon_yaw = False, {}, 0.
        d = self.data = dict(np.load(ASSETS/'phase1.npz',allow_pickle=False))
        self.bones = [str(b) for b in d['bones']]
        self.index = {b:i for i,b in enumerate(self.bones)}
        self.parent, self.head_at = d['parent'], d['head'].astype(float)
        self.rest = {b:self.head_at[i] for b,i in self.index.items()}
        self.paints = Paints()
        self.pieces, self.kits, self.building = [], {}, None
        self.turns = np.tile(np.eye(3),(len(self.bones),1,1))
        self.at = self.head_at.copy()
        self.arcs = self.fitted()
        self.phase, self.layers = 1, ()
        self.travel, self.now, self.speed, self.spin, self.wind = np.zeros(3), 0., 0., 0., 0.
        self.eye, self.eye_facing = V(), True
        self.only = [n for n in os.environ.get('KAGE_REM_KITS','').split(',') if n]
        self.reset()

    # ---- his bones --------------------------------------------------------------------------------------------------
    def fitted(self):
        """The turn from the way a limb rests in his own rig to the way it rests in the master's."""
        out = [Quaternion() for _ in self.bones]
        world = self.rig.matrix_world
        up = self.upright
        for name,child in AIM.items():
            a, b = (self.rig.data.bones['mixamorig:'+n].head_local for n in (name,child))
            his = up@((world@b)-(world@a))
            mine = V(self.rest[child]-self.rest[name])
            out[self.index[name]] = mine.rotation_difference(his)
        for side in ('Left','Right'):
            out[self.index[side+'Hand']] = out[self.index[side+'ForeArm']].copy()
        return out

    def settle(self):
        """Lay the pose of the master body on his own bones: the same turns, his own lengths."""
        for i,name in enumerate(self.bones):
            self.turns[i] = np.array((Costume.frame(self,name)@self.arcs[i]).to_matrix())
        self.legs_about()
        if self.clip.get('palm'):
            self.palm_about(np.array(self.clip['palm'],float))
        for i,name in enumerate(self.bones):
            p = self.parent[i]
            self.at[i] = np.array(Costume.position(self,name)) if p<0 else self.at[p]+self.turns[p]@(self.head_at[i]-self.head_at[p])

    def palm_about(self, out):
        """Turn his empty right hand about his forearm until its back faces out, given in the axes of his chest (-X his right, -Y ahead). The clip field palm; a take that grips a sword leaves it twisted."""
        hand, arm = self.index['RightHand'], self.index['RightForeArm']
        rest = self.head_at[hand]-self.head_at[arm]
        axis = self.turns[arm]@rest
        axis /= np.linalg.norm(axis)
        rest = rest/np.linalg.norm(rest)
        back = np.array([0,-.94,.34])
        back -= rest*(back@rest)
        want = self.turned('Spine2')@out
        want -= axis*(want@axis)
        want /= max(np.linalg.norm(want),1e-6)
        turn = np.stack([axis,want,np.cross(axis,want)],1)
        back /= np.linalg.norm(back)
        self.turns[hand] = turn@np.stack([rest,back,np.cross(rest,back)],1).T

    def legs_about(self):
        """Turn each leg about its own length, so that knee and foot point where the foot goes. render.py turns hips and chest toward the camera and leaves the legs as the take has them.
        The clip field toes (right, left) says where: degrees from straight ahead toward the camera, or one (degrees, share) for each exposure, whose rest is the take's own turn. Without it a foot points
        as the take has it."""
        toes, hips = self.clip.get('toes'), self.turned('Hips')
        if toes:
            toes = [v[min(self.exposure,len(v)-1)] if isinstance(v,list) else v for v in toes]
            toes = [v if isinstance(v,tuple) else (v,1.) for v in toes]
        for k,side in enumerate(('Right','Left')):
            thigh, shin, foot = (self.index[side+n] for n in ('UpLeg','Leg','Foot'))
            fore = self.turns[foot]@np.array([0,-1.,0])
            way = np.arctan2(-fore[0],-fore[1])
            share = toes[k][1] if toes else 0.
            if share:
                way = way+((np.radians(toes[k][0])-way+np.pi)%(2*np.pi)-np.pi)*share
            hip = np.arctan2(hips[0,1],hips[1,1])
            between = way+((hip-way+np.pi)%(2*np.pi)-np.pi)*.4
            for bone,child,yaw in ((thigh,shin,between),(shin,foot,way)):
                rest = self.head_at[child]-self.head_at[bone]
                axis = self.turns[bone]@rest
                down = V((0,0,-1))
                self.turns[bone] = np.array((down.rotation_difference(V(axis))@Quaternion((0,0,1),-yaw)@V(rest).rotation_difference(down)).to_matrix())
            if share:
                pitch = np.arcsin(np.clip(-fore[2],-1,1))
                turned = np.array((Quaternion((0,0,1),-way)@Quaternion((1,0,0),pitch)).to_matrix())
                for name in ('Foot','ToeBase','Toe_End'):
                    self.turns[self.index[side+name]] = turned

    def joint(self, name):
        """Where a joint is in this drawing, mm."""
        return self.at[self.index[name]].copy()

    def turned(self, name):
        """3x3: from his rest pose to this drawing, for what hangs on that bone."""
        return self.turns[self.index[name]].copy()

    def put(self, name, points):
        """Points of his rest pose, rigid on a bone, where they are in this drawing."""
        i = self.index[name]
        return (np.asarray(points,float)-self.head_at[i])@self.turns[i].T+self.at[i]

    def position(self, name):
        return V(self.joint(name)) if name in self.index else Costume.position(self,name)

    def skin(self, points, weights, soft=None):
        """Points of his rest pose, weighted to his bones (n, 25), in this drawing. Dual quaternions, so that a turned wrist or a bent elbow keeps its volume."""
        q = np.array([np.array(V4) for V4 in (quat(r) for r in self.turns)])
        t = self.at-np.einsum('bij,bj->bi',self.turns,self.head_at)
        dual = .5*mul(np.concatenate([np.zeros((len(t),1)),t],1),q)
        lead = q[np.argmax(weights,1)]
        sign = np.where(np.einsum('nj,bj->nb',lead,q)<0,-1.,1.)
        w = weights*sign
        a, b = w@q, w@dual
        size = np.linalg.norm(a,axis=1,keepdims=True)
        a, b = a/size, b/size
        b -= a*(a*b).sum(1,keepdims=True)
        conj = a*np.array([1,-1,-1,-1])
        move = 2*mul(b,conj)[:,1:]
        def spun(p):
            u = a[:,1:]
            return p+2*np.cross(u,np.cross(u,p)+a[:,:1]*p)
        out = spun(np.asarray(points,float))+move
        return out if soft is None else (out,spun(np.asarray(soft,float)))

    def region(self, *names, spread=0):
        """The Tripo sculpt of these regions (names of phase1.npz): points, faces, weights, uv by corner, smooth normals. spread: that many rings of faces more, to reach under a neighbour."""
        d = self.data
        known = list(d['names'])
        keep = np.isin(d['region'],[known.index(n) for n in names])
        for _ in range(spread):
            touched = np.zeros(len(d['v']),bool)
            touched[d['f'][keep]] = True
            keep |= touched[d['f']].any(1)
        used, back = np.unique(d['f'][keep],return_inverse=True)
        return d['v'][used].astype(float), back.reshape(-1,3), d['w'][used].astype(float), d['uv'][keep].reshape(-1,2), d['n'][used].astype(float)

    def near(self, points, regions=None):
        """Weights for points of his rest pose, taken from the nearest places of his own skin. regions: names of phase1.npz to look at."""
        d = self.data
        use = np.arange(len(d['v']))
        if regions is not None:
            names = list(d['names'])
            use = np.unique(d['f'][np.isin(d['region'],[names.index(r) for r in regions])])
        from mathutils.kdtree import KDTree
        tree = KDTree(len(use))
        for i,p in enumerate(d['v'][use]):
            tree.insert(p,i)
        tree.balance()
        out = np.zeros((len(points),len(self.bones)))
        for k,p in enumerate(np.asarray(points,float)):
            found = tree.find_n(p,4)
            share = np.array([1/(far+.05) for _,_,far in found])
            out[k] = (d['w'][use[[i for _,i,_ in found]]]*(share/share.sum())[:,None]).sum(0)
        return out/np.maximum(out.sum(1,keepdims=True),1e-9)

    # ---- his meshes -------------------------------------------------------------------------------------------------
    def part(self, name, points, faces, paint, bind='Spine2', line=INNER, outer=OUTER, hull='line', uv=None, soft=None, tone=None, smooth=35, thick=None, layer=None):
        """A mesh of this phase. Returns its Piece.

        points   (n,3) mm in his rest pose. faces: lists of indices, wound outward (they are made consistent for a closed mesh)
        paint    a name of corrupted_rem_ink.py, a material of rem.paints.printed, or a list with one for each face
        bind     what it hangs on: a bone, {bone: weight}, weights (n,25) as rem.near gives them, or None for cloth that the kit lays itself with piece.lay
        line     mm of ink round it inside the figure, 0 for none. outer: mm of the strong contour outside, 0 if it adds nothing to it. hull: the flat paint of both lines
        uv       (n,2) by point, or one list of (u,v) per face corner (sum of corners, 2)
        soft     normals to shade it by, (n,3): smooth ones give a clean edge between the two bands. smooth: or the angle under which neighbouring faces shade as one, degrees; 0 for facets
        tone     see Piece.tone
        thick    mm: for an open sheet. It gets a second side and a rim, so that the ink runs round its edge. Give and lay the points of the one side alone
        layer    a name: drawn only where the clip asks for it (layers=('wisps','halo'))
        """
        points = np.asarray(points,float)
        faces = [tuple(int(i) for i in f) for f in faces]
        count, sheet = len(points), None
        if thick is not None:
            tri = np.array([f[:3] for f in faces])
            n = normals(points,tri)
            sheet = tri, thick/2
            rim = {}
            for f in faces:
                for a,b in zip(f,f[1:]+f[:1]):
                    rim[(a,b)] = (b,a) not in rim and rim.get((a,b),True)
                    if (b,a) in rim:
                        rim[(a,b)] = rim[(b,a)] = False
            paints = paint if isinstance(paint,(list,tuple)) else [paint]*len(faces)
            owner = {(a,b):k for k,f in enumerate(faces) for a,b in zip(f,f[1:]+f[:1])}
            edge = [e for e,open_ in rim.items() if open_]
            paint = list(paints)+list(paints)+[paints[owner[e]] for e in edge]
            if uv is not None:
                uv = np.concatenate([uv,uv])
            faces = faces+[tuple(i+count for i in f[::-1]) for f in faces]+[(b,a,a+count,b+count) for a,b in edge]
            points = np.concatenate([points+n*thick/2,points-n*thick/2])
        me = bpy.data.meshes.new(f'{name} {self.phase}')
        me.from_pydata(points.tolist(),[],faces)
        paints = paint if isinstance(paint,(list,tuple)) else [paint]*len(faces)
        used = list(dict.fromkeys(paints))
        for p in used:
            me.materials.append(self.paints(p) if isinstance(p,str) else p)
        me.materials.append(self.paints.hull(hull))
        me.polygons.foreach_set('material_index',np.array([used.index(p) for p in paints],np.int32))
        if thick is None and line:
            import bmesh
            b = bmesh.new()
            b.from_mesh(me)
            if all(e.is_manifold for e in b.edges):
                bmesh.ops.recalc_face_normals(b,faces=b.faces)
                b.to_mesh(me)
            b.free()
        if uv is not None:
            uv = np.asarray(uv,np.float32)
            layer_ = me.uv_layers.new(name='UVMap')
            if len(uv)==len(points) and len(uv)!=len(me.loops):
                corner = np.empty(len(me.loops),np.int32)
                me.loops.foreach_get('vertex_index',corner)
                uv = uv[corner]
            layer_.data.foreach_set('uv',uv.ravel())
        me.polygons.foreach_set('use_smooth',np.ones(len(me.polygons),bool) if smooth else np.zeros(len(me.polygons),bool))
        if smooth and soft is None:
            me.set_sharp_from_angle(angle=np.radians(smooth))
        if soft is not None:
            me.attributes.new('soft','FLOAT_VECTOR','POINT').data.foreach_set('vector',np.asarray(soft,np.float32).ravel())
        ob = bpy.data.objects.new(me.name,me)
        twin = None
        for made,width in ((ob,line),(None,outer if self.OUTLINE else 0)):
            if made is None:
                if not width:
                    continue
                made = twin = bpy.data.objects.new(me.name+' contour',me)
                made.location = (BEHIND/1000,0,0)
            bpy.context.scene.collection.objects.link(made)
            made.scale = (.001,)*3
            if width:
                grown = made.modifiers.new('Ink contour','SOLIDIFY')
                grown.use_flip_normals, grown.use_rim, grown.material_offset, grown.thickness, grown.offset = True, False, 100, -width, -1
        weights = bind
        if isinstance(bind,str):
            bind = {bind:1.}
        if isinstance(bind,dict):
            weights = np.zeros((1,len(self.bones)))
            for b,w in bind.items():
                weights[0,self.index[b]] = w
            weights = np.repeat(weights,len(points),0)
        elif bind is not None:
            weights = np.asarray(bind,float)
            if thick is not None and len(weights)==count:
                weights = np.concatenate([weights,weights])
        piece = Piece(self,name,ob,twin,points,weights,None if soft is None else np.asarray(soft,float),sheet if bind is None else None,count)
        if tone is not None:
            if sheet and bind is not None:
                tone = np.tile(np.broadcast_to(np.asarray(tone,float),(count,)),2)
            piece.tone(tone)
        piece.layer = layer
        self.pieces.append(piece)
        return piece

    # ---- loose things -----------------------------------------------------------------------------------------------
    def hang(self, name, guide, force=(0,0,0), stiffness=.3, drag=.68, bodies=(), floor=.8):
        """One simulated cord. guide: where its points would be at rest in this drawing (the first is where it is tied), mm. Returns where they are. Call it on every step, drawn or not.
        bodies: capsules (a, b, radius) it may not enter, as rem.limbs() gives them."""
        t = V(self.travel)
        path = [V(p)+t for p in guide]
        held = self.solve(f'{self.phase} {name}',path,V(force),stiffness,drag,[(V(a)+t,V(b)+t,r) for a,b,r in bodies],floor)
        return np.array([tuple(p) for p in held])-self.travel

    def breeze(self, k=1.):
        """The force of the wind and of his own movement on a cord, mm a step: it blows from ahead of him, so loose things stream out behind."""
        sway = np.sin(self.now*.21)+.4*np.sin(self.now*.49)
        return np.array([.03*sway,.9*self.wind+.25*self.speed+.06*sway,.16*self.wind+.05*sway-.16])*k

    def limbs(self, thigh=6.2, shin=3.6, hips=8.):
        """His legs and hips as capsules."""
        out = [(self.joint('Hips')+np.array([0,0,2.]),self.joint('Hips')-np.array([0,0,4.]),hips)]
        for s in ('Left','Right'):
            a, b, c = (self.joint(s+n) for n in ('UpLeg','Leg','Foot'))
            out += [(a,b,thigh),(b,c,shin)]
        return out

    # ---- what render.py asks ----------------------------------------------------------------------------------------
    def read(self, field, default):
        value = self.clip.get(field,default)
        return value[min(self.exposure,len(value)-1)] if isinstance(value,list) else value

    def measure(self):
        """The lowest point of his sandals and of the whole of him, metres, and his calves."""
        self.settle()
        d = self.data
        if not hasattr(self,'feet'):
            names = list(d['names'])
            self.feet = np.unique(d['f'][d['region']==names.index('sandal')])
            kept = np.isin(d['region'],[names.index(n) for n in ('hakama','gi','shin','sandal','glove','wrap_r','face')])
            self.low = np.unique(d['f'][kept])[::5]
        sole = self.skin(d['v'][self.feet],d['w'][self.feet])[:,2].min()/1000
        body = min(sole,self.skin(d['v'][self.low],d['w'][self.low])[:,2].min()/1000)
        return sole, body, [V((self.joint(s+'Leg')*.45+self.joint(s+'Foot')*.55)) for s in ('Right','Left')]

    def step(self, frame, travel, cuffs, draw):
        self.settle()
        self.now, self.travel = frame, np.array(tuple(travel))
        self.phase = int(self.clip.get('phase',1))
        self.layers = tuple(self.clip.get('layers',()))
        self.wind = float(self.read('wind',.3))
        self.speed, self.spin = self.advance(V(self.joint('Hips')+self.travel),V(self.turned('Hips')@np.array([1.,0,0])))
        if self.phase not in self.kits:
            found = []
            for module in MODULES:
                if (Path(__file__).with_name(module+'.py')).exists() and (not self.only or module.split('_')[-1] in self.only):
                    found.append(importlib.import_module('characters.'+module).Kit(self))
            self.kits[self.phase] = found
        for kit in self.kits[self.phase]:
            kit.move(draw)
        self.eye = V(self.put('Head',[0,-6.,77.5])*.001)
        self.eye_facing = bool(self.turned('Head')[0,1]>-.3)
        if not draw:
            return
        for piece in self.pieces:
            there = piece.shown and piece.phase==self.phase and (piece.layer is None or piece.layer in self.layers)
            for ob in (piece.ob,piece.twin):
                if ob:
                    ob.hide_render = not there
            if there and piece.weights is not None:
                if piece.soft is None:
                    piece.lay(self.skin(piece.rest,piece.weights))
                else:
                    piece.lay(*self.skin(piece.rest,piece.weights,piece.soft))


def quat(r):
    from mathutils import Matrix
    return tuple(Matrix(r.tolist()).to_quaternion())


def mul(a, b):
    """Products of quaternions, w first."""
    w, v, s, u = a[...,:1], a[...,1:], b[...,:1], b[...,1:]
    return np.concatenate([w*s-(v*u).sum(-1,keepdims=True),w*u+s*v+np.cross(v,u)],-1)
