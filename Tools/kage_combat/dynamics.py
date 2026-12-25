"""Kage's costume and its secondary motion, in FBX millimetres. X is depth, -Y is forward, Z is up."""
import math
import bpy
import bmesh
import numpy as np
import head
from mathutils import Vector as V
from cloth import SoftParts, lock_weights
from costume import X, Y, Z, grow, interp, lens, rounded, smooth

# Every ink contour is drawn at this fraction of its nominal width.
INK = .8
# True wears the empty scabbard while the blade is drawn, as the still image does.
EMPTY_SAYA = False

# Flat paint, sampled from the target design (sRGB). The gi is the darkest cloth, the hakama a step lighter.
PAINT = dict(
    seam=(4,3,3), face=(12,11,12), hair=(23,22,23), stroke=(34,32,34),
    gi=(31,27,28), gidark=(21,18,19), gilight=(47,41,42), skinny=(22,19,20),
    hak=(45,39,40), hakdark=(32,27,28), hakline=(11,9,10), glove=(25,22,23), knuckle=(46,41,42),
    crimson=(176,17,35), scarlet=(204,27,43), wine=(122,9,24), deep=(82,5,16),
    silver=(196,202,212), gold=(206,146,58), goldlight=(245,205,112), white=(255,255,255))
# Trunk bones and how far the costume reaches below them, mm.
BULK = (('Hips',5.5),('Spine1',5.5),('Neck',3.5),('Head',4),('LeftForeArm',2.4),('RightForeArm',2.4),
        ('LeftLeg',5),('RightLeg',5),('LeftHand',2),('RightHand',2))
# Scabbard mouth on the near face of the belt: depth is free in a side view.
SAYA_AT, SAYA_AXIS = (-7.6,-2.6,1.4), (.0,.83,-.55)
SAYA_LONG = 32.4     # mm from the mouth to the far end

# The two scarf tails, one above the other: wide in the middle, tapering to points. Fields as in cloth.KAGE_SCARF.
KAGE_TAILS = [
    dict(name='Scarf tail 0', frame='Spine2', at=(4.6,2.9), links=12, step=4.45, phase=0,
         droop=.02, sag=.9, curl=-.68, wave=.15, lift=.26, force=(.34,.04), stiff=.24, drag=.76, depth=-5.6,
         widths=[1.15,1.45,2.0,2.75,3.25,3.55,3.55,3.3,2.9,2.4,1.75,.95,.03],
         paint=('scarlet','crimson')),
    dict(name='Scarf tail 1', frame='Spine2', at=(4.4,-1.6), links=12, step=3.75, phase=.9,
         droop=.40, sag=.58, curl=-.82, wave=.13, lift=.42, force=(.34,.1), stiff=.24, drag=.76, depth=-5.3,
         widths=[1.1,1.45,2.0,2.7,3.25,3.5,3.4,3.05,2.6,2.0,1.4,.7,.03],
         paint=('crimson','wine'))]
# The two tails of the obi, hanging from the knot. (forward of the knot at the root, forward drift per link,
# mm per link, half widths root to end, paint, depth behind the other: enough for the front one's ink)
OBI_TAILS = [('Obi tail back', -1.25, -.11, 2.5, [.7,.85,1.0,1.15,1.3,1.4,1.45], ('crimson','wine'), .7),
             ('Obi tail front', .9, .05, 3.2, [.75,.95,1.15,1.35,1.55,1.65,1.7], ('scarlet','crimson'), 0)]

# Hakama: each leg is a bell. Where its hem turns in, as a share of the way from the hip to the band, and
# how far out from the leg that corner stands, mm: the outer side and the side that faces the other leg.
HEM_AT, HEM_OUT = (.87,.80), (8.4,8.8)
# Half widths of the shin, at the ankle and at the band, and of the band itself, mm.
SHIN, BAND = (1.9,2.45), 3.9

# The head is a flat profile, drawn in head.py. (y, z) in mm from the skull bone, eye fixed.
HEAD_SCALE = 1/37.5 # mm per design pixel
HEAD_TILT = -5      # degrees, chin up. Cancels the lift of the level head in Idle.
# A design point inside the back of the jaw: the neck runs up to it.
THROAT = (790,930)
def head_point(p):
    f, h = (p[0]-head.EYE_AT[0])*HEAD_SCALE, (head.EYE_AT[1]-p[1])*HEAD_SCALE
    c, s = math.cos(math.radians(HEAD_TILT)), math.sin(math.radians(HEAD_TILT))
    return -4.2-(f*c-h*s), 3.7+f*s+h*c

PAINT.update(head.HEAD_PAINT)
# Depths in mm, .15 apart: closer, and the depth buffer speckles.
HEAD_LAYERS = [('Hair ink',head.HEAD,-6.0,'seam'), ('Head',head.HEAD,-6.15,'seam'), ('Hair red',head.RED,-6.3,'scarlet'),
               ('Hair flank',head.SHADE,-6.45,'headdark'), ('Hair core',head.CORE,-6.6,'headshadow'),
               ('Hair plane',head.PLANES,-6.75,'hair'), ('Hair glint',head.GLINTS,-6.9,'stroke'),
               ('Hair strand',head.STRANDS,-7.05,'seam'), ('Eye',head.EYE,-7.2,'white')]
HEAD_LAYERS = [(f'{name} {k}',[(head_point(p),lock_weights(p,head.LOCKS)) for p in shape],depth,paint)
               for name,shapes,depth,paint in HEAD_LAYERS for k,shape in enumerate(shapes)]
# The head of a set drawn without hair, at the depths of the head with hair, so that the same things lie over it and under it. In the depth picture the
# Skull stands in for it: a millimetre further away, more than two steps of the depth sheet, so that hair drawn over it by depth never speckles.
BALD_LAYERS = [('Bald ink',head.BALD_HEAD,-6.0,'seam'), ('Bald',head.BALD_HEAD,-6.15,'seam'), ('Bald core',head.BALD_CORE,-6.6,'headshadow'),
               ('Skull ink',head.BALD_HEAD,-5.25,'seam'), ('Skull',head.BALD_HEAD,-5.4,'seam'), ('Skull core',head.BALD_CORE,-5.55,'headshadow'),
               ('Eye',head.EYE,-7.2,'white')]
BALD_LAYERS = [(f'{name} {k}',[head_point(p) for p in shape],depth,paint) for name,shapes,depth,paint in BALD_LAYERS for k,shape in enumerate(shapes)]
# The middle of the glove from the wrist along it, mm, as fist() draws it.
PALM_AT = 2.9


def trim_hem(body):
    # The Tripo bake fuses a skirt across the legs, bell sleeves and a hood.
    # Only the boots and their collars are kept; the rest is cut here and rebuilt, the shins too:
    # the bake's shins carry the ridges of its old wraps, which show as torn edges under the hakama.
    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    remove = [v for v in mesh.verts if -(body.matrix_world @ v.co).y > .0078]
    bmesh.ops.delete(mesh, geom=remove, context='VERTS')
    mesh.to_mesh(body.data)
    mesh.free()
    body.data.update()
    boots = [v.index for v in body.data.vertices if -(body.matrix_world @ v.co).y*1000 < 6]
    assert len(boots)>300, 'Unexpected bind mesh'
    return boots


class KageCostume(SoftParts):
    # The rig's thighs, drawn longer, so a wide stance keeps the hips at their height (render.py).
    legs = 1.27
    # The sword at his hip: the grip and the scabbard as runs of (mm along it from the mouth, half height, half depth, paint of the run), and the
    # line of light on the lacquer. A katana of another design has its own (characters/kage_blades_parts.py).
    HILT = [(-13.2,.8,.65,'gold'),(-12.8,1.0,.8,'gold'),(-11.7,.98,.78,'gold'),(-11.6,.82,.65,'skinny'),
            (-1.2,.82,.65,'skinny'),(-.9,.95,.7,'gold'),(-.85,2.3,1.5,'goldlight'),(-.3,2.3,1.5,'gold'),
            (.3,2.3,1.5,'gold'),(.35,1.25,.95,'gold')]
    SHEATH = [(1.2,1.2,.9,'skinny'),(8,1.16,.86,'skinny'),(16,1.12,.84,'skinny'),(24,1.08,.8,'skinny'),
              (29.2,1.06,.8,'gold'),(29.3,1.22,.92,'gold'),(31.6,1.14,.86,'goldlight'),(32.4,.7,.55,'gold')]
    SHEEN = 'gilight'
    falls = False       # True in the clips of a fall, where a weapon rests on the deck (render.py)
    layers = False      # True for a set that is drawn bald, its hair and armour being gear of their own (render.py, contract.layered)
    # Parts that may hang or whip across him without hiding a point for effects.
    LOOSE = ('Link ','Chain weight','Tide silk','Blade tassel')
    # Flat lines painted on the cloth: how their names begin, or what they hold. Each lies on one plane before the nearest end of its limb, up to 14 mm before
    # the cloth itself as he leans, so the depth picture leaves them out and holds the gi, the sleeve, the trouser or the shin under them. And the bald
    # head, for which it has the skull (BALD_LAYERS).
    PAINTED = ('Lapel','Under lapel','Gi fold','Bald'), (' sleeve fold',' hakama pleat',' hakama shade',' hakama tuck',' gather line',' lace ')
    guard = 3.9         # mm from the axis of his flat katana to the edge of its guard: what it lies on

    def __init__(self, rig, body, emission):
        super().__init__(rig,body,emission,PAINT,INK)
        self.boots = trim_hem(body)
        across = lambda bone: (rig.matrix_world @ rig.data.bones['mixamorig:'+bone].head_local).x
        side = across('RightFoot')-across('LeftFoot')
        self.right_boot = {i for i in self.boots if ((body.matrix_world @ body.data.vertices[i].co).x-(across('RightFoot')+across('LeftFoot'))/2)*side>0}
        self.shift = {}          # side to mm its forearm and hand are drawn nearer the camera
        self.depth = [0,0]       # how near each trouser leg is drawn, right then left
        self.palms = {}          # side to the middle of its drawn glove, on its near face
        self.skull = self.mouth = V()   # where the drawn head's frame is, and the mouth of the scabbard

    def measure(self):
        """Lowest boot point, lowest body point (metres) and both calf cuffs, right then left (mm)."""
        ob = self.body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        n = len(self.body.data.vertices)
        # The second vertex bank is the Solidify contour, with the same ordering.
        assert len(ob.data.vertices)==2*n
        flat = np.empty(6*n,dtype=np.float32)
        ob.data.vertices.foreach_get('co',flat)
        mat = np.array(ob.matrix_world)
        points = flat.reshape(-1,3) @ mat[:3,:3].T + mat[:3,3]
        height = points[:,2].reshape(2,n)
        # The hakama is banded just over half way up each shin.
        cuffs = [self.position(side+'Foot').lerp(self.position(side+'Leg'),.52) for side in ('Right','Left')]
        # The trunk is costume only, so its lowest point comes from the bones.
        trunk = min(self.position(name).z-r for name,r in BULK)/1000
        self.skin_now = points.reshape(2,n,3)
        return float(height[:,self.boots].min()), min(float(height.min()), trunk), cuffs

    def heels(self):
        """The lowest point of the right boot and of the left, in the pose of the last measure() (world, metres)."""
        found = []
        for right in (True,False):
            spots = self.skin_now[:,[i for i in self.boots if (i in self.right_boot)==right]].reshape(-1,3)
            found.append(V(spots[spots[:,2].argmin()].tolist()))
        return found

    def ribbon_ink(self, name, outline, x, line=.6):
        """A band of ink round a closed outline, just behind depth x. Folding over itself is harmless."""
        n = len(outline)
        rim = grow(outline,line*self.ink)
        self.surface(name+' ink','Hips',[V((x+.3,y,z)) for y,z in outline+rim],
                     [(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],['seam']*n)

    def band(self, name, left, right, x, paint, line=0):
        """Quads between two runs of (y, z) points of one length, with an optional ink contour."""
        n = len(left)
        self.surface(name,'Hips',[V((x,y,z)) for y,z in left+right],
                     [(i,i+1,n+i+1,n+i) for i in range(n-1)],[paint]*(n-1))
        if line:
            self.ribbon_ink(name,left+right[::-1],x,line)

    def stroke(self, name, points, width, x, paint):
        """A thin line through (y, z) points."""
        sides = [[],[]]
        for i,p in enumerate(points):
            a, b = points[max(0,i-1)], points[min(len(points)-1,i+1)]
            dy, dz = b[0]-a[0], b[1]-a[1]
            d = math.hypot(dy,dz) or 1
            for side,s in zip(sides,(.5,-.5)):
                side.append((p[0]-dz/d*width*s, p[1]+dy/d*width*s))
        self.band(name,*sides,x,paint)

    # ---- trunk ------------------------------------------------------------
    def torso(self):
        """The gi: a fitted top with a V wrap collar, its seams dark and thin."""
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back.
        stack = [(a+hips@V((0,0,1.0)),hips,6.6,5.4,5.6), (a.lerp(b,.8),low,7.0,5.6,5.9),
                 (c,mid,7.1,6.2,6.1), (d,high,7.8,7.0,7.3), (d.lerp(neck,.55),high,7.8,6.1,7.4),
                 (d.lerp(neck,.86),high,5.8,4.0,5.4), (neck.copy(),high,3.4,2.4,2.8)]
        def at(k, angle):
            i = min(len(stack)-2,int(k))
            f = k-i
            (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = stack[i], stack[i+1]
            w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
            c = math.cos(angle)
            off = V((w*math.sin(angle), -(fr if c>0 else bk)*c, 0))
            return p.lerp(p2,f)+q.slerp(q2,f)@off
        n = 24
        def thin(p, k):
            p.x = stack[int(k)][0].x+(p.x-stack[int(k)][0].x)*.6
            return p
        rings = [[thin(at(k,math.tau*j/n),k) for j in range(n)] for k in range(len(stack))]
        def tone(i,j):
            deg = (j+.5)*360/n
            return 'gidark' if 140<deg<220 else 'gi'
        self.loft('Gi','Hips',rings,tone,.6)

        # The collar, drawn in the picture plane on the near side. u is up the trunk, f forward.
        near = min(a.x,d.x)-5.2
        ahead = self.plane('Spine1')[1]
        def point(u, f):
            """u 0 at the belt, 1 at the neck. f mm forward of the spine, in the picture."""
            chain = [a, b, c, d, neck]
            k = min(3,int(u*4))
            p = chain[k].lerp(chain[k+1],u*4-k)+ahead*f
            return (p.y,p.z)
        def line(points):
            return smooth([V((0,*point(*q))) for q in points])
        def yz(points):
            return [(p.y,p.z) for p in line(points)]
        # The over lapel crosses from behind the neck to the front of the belt.
        outer = [(1.0,-3.4),(.84,-1.2),(.62,1.6),(.42,3.8),(.22,4.8),(.06,5.2)]
        inner = [(1.0,-1.2),(.88,.8),(.68,3.6),(.48,5.8),(.27,6.6),(.1,6.8)]
        self.band('Lapel',yz(outer),yz(inner),near,'gilight')
        self.stroke('Lapel seam',yz(outer),.5,near-.15,'seam')
        self.stroke('Lapel edge',yz(inner),.42,near-.15,'seam')
        # The under lapel drops from the front of the throat and tucks beneath it.
        self.stroke('Under lapel',yz([(.98,2.6),(.88,4.6),(.76,6.0),(.6,5.2),(.5,4.2)]),.45,near-.1,'seam')
        # Cloth folds.
        for k,(p0,p1,p2,w) in enumerate((
                ((.78,-4.6),(.6,-3.2),(.5,-.6),.34), ((.3,-4.8),(.2,-2.0),(.1,-.2),.3),
                ((.44,-4.0),(.38,-2.6),(.36,-.6),.26))):
            self.flat('Gi fold '+str(k),'Hips',lens(point(*p0),point(*p1),point(*p2),w),near,'gidark')

    # ---- arms and hands ---------------------------------------------------
    def arm(self, side):
        """A short loose sleeve to the elbow over a tight forearm and a gloved fist."""
        s, e, w = (self.position(side+n) for n in ('Arm','ForeArm','Hand'))
        shift = self.shift.get(side,0)
        e, w = e+X*shift*.6, w+X*shift
        ring = [math.tau*j/16 for j in range(16)]
        under = lambda j: abs((j+.5)*22.5-300)<34
        self.loft(side+' forearm','Hips',self.tube([s.lerp(e,.5),e,w],
                  [(0,2.0),(.45,2.15),(.62,2.25),(.8,1.95),(1,1.55)],ring),lambda i,j:'skinny',.55)
        # A thin line where the glove starts.
        self.loft(side+' wrist','Hips',self.tube([e,w],[(.74,1.93),(.84,1.82)],ring,steps=2),
                  lambda i,j:'knuckle',.4)
        self.fist(side,w)
        # The sleeve flares toward its open hem, at the elbow. It hangs a little below the arm there,
        # and slides back toward the shoulder when the arm is raised.
        raised = min(1,max(0,(max(e.z,w.z)-s.z)/8))
        hem = e.lerp(w,.08).lerp(s.lerp(e,.62),raised)-Z*.9*(1-raised)
        path = [s,e.lerp(s,.5*raised)-Z*.5*(1-raised),hem]
        slim = 1-.22*raised
        self.loft(side+' sleeve','Hips',self.tube(path,[(t,r*slim) for t,r in
                  ((-.1,1.3),(.02,2.7),(.2,3.1),(.5,3.3),(.75,3.8),(.93,4.15),(1,4.2))],ring,steps=14),
                  lambda i,j:'gidark' if under(j) else 'gi',.6)
        # The dark inside of the hem.
        self.loft(side+' sleeve mouth','Hips',self.tube(path,[(.955,3.2*slim),(1.012,3.25*slim)],ring,steps=2),
                  lambda i,j:'hakline',.2)
        d = (e-s).normalized()
        across = X.cross(d)
        across = across.normalized() if across.length>.3 else Z
        x = min(s.x,e.x)-4.4
        def yz(t, side_):
            p = s.lerp(e,t*(1-.35*raised))+across*side_*slim
            return (p.y,p.z)
        self.flat(side+' sleeve fold','Hips',lens(yz(.12,.3),yz(.5,-.5),yz(.9,-2.2),.26),x,'gidark')

    def fist(self, side, wrist):
        """A closed glove in profile: the knuckles, three finger creases and the thumb laid over them."""
        turn = self.rig.matrix_world.to_3x3()
        along = turn@self.bone(side+'Hand').vector
        along.x = 0
        elbow = self.position(side+'ForeArm')
        fore = wrist-elbow
        fore.x = 0
        along = along.normalized()*min(1,along.length*200) if along.length>1e-5 else V((0,0,-1))
        along = along+(fore.normalized() if fore.length>1 else V((0,0,-1)))*.6
        along = along.normalized() if along.length>.1 else V((0,0,-1))
        across = V((0,-along.z,along.y))
        # The thumb side of the palm: the rig has no finger bones, so it is read off the hand's own axis.
        thumb = (turn@self.bone(side+'Hand').matrix.to_3x3()).col[0].normalized()*(1 if side=='Right' else -1)
        lean = across.dot(thumb)+across.dot(V((0,-.6,.8)))*.45
        if lean<0:
            across = -across
        x = wrist.x-2.3
        self.palms[side] = V((x,*(wrist+along*PALM_AT).yz))
        def yz(t, s):
            p = wrist+along*t*1.16+across*s*1.14
            return (p.y,p.z)
        outline = [yz(*p) for p in ((-.4,-1.55),(.7,-2.0),(2.0,-2.4),(3.3,-2.55),(4.4,-2.15),(4.9,-1.35),(4.55,-.75),
                                    (5.15,-.25),(5.05,.55),(4.6,.85),(4.95,1.45),(4.3,2.2),(3.0,2.45),(1.6,2.35),
                                    (.4,1.85),(-.4,1.5))]
        self.cut_cloth(side+' fist',rounded(outline),x,'glove',.6)
        for k,(a,b) in enumerate(((-.75,-.95),(.7,.55))):
            self.stroke(f'{side} finger {k}',[yz(2.6,a*.7),yz(3.6,a),yz(4.75,b)],.34,x-.15,'seam')
        for k,(t,s) in enumerate(((3.9,-1.6),(4.25,-.1),(3.9,1.4))):
            self.flat(f'{side} knuckle {k}','Hips',lens(yz(t-.7,s),yz(t,s+.1),yz(t+.55,s),.3),x-.12,'knuckle')
        shape = [yz(*p) for p in ((.4,.8),(1.6,1.0),(2.7,.75),(3.6,.9),(3.5,1.75),(2.4,2.35),(1.1,2.3),(.3,1.7))]
        self.cut_cloth(side+' thumb',rounded(shape),x-.5,'glove',.34)
        self.flat(side+' thumb light','Hips',lens(yz(1.0,1.7),yz(2.1,1.9),yz(3.1,1.45),.3),x-.65,'knuckle')

    def lead_arms(self, trunk):
        """A sword hand on the near side is drawn in front of the obi, and takes the sword with it.

        The pose flattens that arm into the picture, which would otherwise sink the blade into the trunk.
        """
        right, left = (self.position(side+'Hand') for side in ('Right','Left'))
        # A hand raised to the face stays where it is, or it would cover the eye.
        low = right.z<self.position('Neck').z-3
        push = min(0,trunk-9.5-right.x) if low and right.x<trunk+4.5 else 0
        self.shift = dict(Right=push)
        # A second hand on the grip comes forward with it.
        if push and math.hypot(left.y-right.y,left.z-right.z)<9:
            self.shift['Left'] = min(0,right.x+push-.3-left.x)
        self.weapon_shift = push

    # ---- hakama -----------------------------------------------------------
    def hakama(self, hip, limbs, depth):
        """Wide pleated trousers. Each leg is a bell from the waist that tucks in to a band below the knee.

        limbs is (knee, cuff, foot) of each leg, depth their places toward the camera. An unbent leg is
        cut in straight lines. A bent one rounds over its knee.
        """
        up, ahead = self.plane('Hips')
        flat = lambda p: V((0,p.y,p.z))
        hip = flat(hip)
        legs = [[flat(p) for p in limb] for limb in limbs]
        sockets = [hip-up*1.8 for _ in legs]
        def turn(v):
            return v.normalized() if v.length>.3 else V((0,0,-1))
        thighs = [turn(k-h) for h,(k,_,_) in zip(sockets,legs)]
        # The crotch hangs between the thighs, higher as they part.
        mid = thighs[0]+thighs[1]
        mid = mid.normalized() if mid.length>.45 else (mid-up*(.45-mid.length)*3).normalized()
        apart = math.acos(max(-1,min(1,thighs[0].dot(thighs[1]))))
        drop = interp([(0,16),(1.0,20),(1.6,19),(2.4,10),(3.2,6)],apart)[0]
        reach = min((k-h).length+(c-k).length for h,(k,c,_) in zip(sockets,legs))
        crotch = hip+mid*min(drop,reach*.55)
        # Which leg takes the front of the waist.
        lead = max(-1,min(1,((legs[0][1]-legs[1][1]).dot(ahead))/10))
        runs = []
        for j,(knee,cuff,foot) in enumerate(legs):
            top = sockets[j]
            first, second = (knee-top).length, (cuff-knee).length
            total = max(.1,first+second)
            def along(u):
                d = max(0,min(1,u))*total
                if d<first:
                    return top.lerp(knee,d/max(.1,first))
                return knee.lerp(cuff,(d-first)/max(.1,second))
            def centre(u):
                # A bent knee is rounded off, so the cloth drapes over it in one curve.
                r = min(u,1-u,.22)
                return along(u) if r<=0 else (along(u-r)+along(u)+along(u+r)+along(u-r*.5)+along(u+r*.5))*.2
            def normal(u):
                d = along(u+.17)-along(u-.17)
                d = d.normalized() if d.length>.2 else V((0,0,-1))
                return V((0,-d.z,d.y))
            # The side that faces the other leg.
            inner = 1 if normal(.6).dot(legs[1-j][0]-knee)>0 else -1
            # A leg that reaches toward the camera must not turn into a balloon.
            full = min(1,.55+total/75)
            bent = min(1,max(0,(1-turn(knee-top).dot(turn(cuff-knee)))*2.2-.2))
            def edge(u, side, width):
                n = normal(u)*side*inner
                w = width*full
                # Cloth sags under a level leg and lies close along the top of it.
                level = abs(n.z)*abs(turn(along(u+.1)-along(u-.1)).y)
                w *= 1-.26*level if n.z>0 else 1+.16*level
                p = centre(u)+n*w
                p.z = max(.9,p.z)
                return p
            front = lead*(1 if j==0 else -1)
            waist = hip+ahead*(6.0*front+(.3 if j==0 else -.3))+up*1.2
            waist_in = hip-ahead*(2.2*front)+up*1.2
            # The corners of the hem, then the two ends of the band.
            # A bent leg's corner is softer, so the knee reads round.
            out, inn = (edge(HEM_AT[j_],(-1,1)[j_],HEM_OUT[j_]*(1-.18*bent)) for j_ in (0,1))
            shin = turn(cuff-knee)
            across = V((0,-shin.z,shin.y))
            if across.dot(normal(1))*inner<0:
                across = -across
            ends = [cuff-shin*.9+across*s*(BAND-.3) for s in (-1,1)]
            def lerp_run(share, side, hem):
                """A point of one edge: straight from waist to hem, or round the leg where it is bent."""
                u = share*HEM_AT[0 if side<0 else 1]
                start = waist if side<0 else crotch
                line = start.lerp(hem,share if side<0 else (u-.3)/(HEM_AT[1]-.3))
                wide = HEM_OUT[side>0]*(1-.18*bent)
                return line.lerp(edge(u,side,interp([(0,4),(.3,5.4),(.6,7.0),(.87,wide)],u)[0]),.04+.96*bent)
            outer = [waist]+[lerp_run(t,-1,out) for t in (.14,.28,.42,.56,.7,.85)]+[out]
            first_in = waist_in.lerp(crotch,.5)
            inside = [waist_in,first_in,crotch]+[lerp_run(t,1,inn) for t in (.55,.68,.8,.92)]+[inn]
            # Corners are cut off a bent leg until its knee is round, and left crisp on a straight one.
            # Cutting never overshoots, so no holes. A mesh keeps its point count, so every leg is cut.
            k = .02+.23*min(1,max(0,(bent-.1)*3))
            def cut(run):
                return run[:1]+[p.lerp(q,t) for p,q in zip(run,run[1:]) for t in (k,1-k)]+run[-1:]
            outer, inside = cut(cut(outer)), cut(cut(inside))
            outer, inside = outer+[ends[0]], inside+[ends[1]]
            runs.append((outer,inside,ends,bent,total,(cuff-top).length))
        yz = lambda run: [(p.y,p.z) for p in run]
        # The seat and belly of the trousers, behind both legs.
        front = 0 if lead>=0 else 1
        fore, aft = runs[front][0], runs[1-front][0]
        third = lambda run: run[len(run)*2//3].lerp(crotch,.35)
        seat = [hip-ahead*5.6+up*1.4, hip+ahead*5.6+up*1.4, third(fore), crotch, third(aft)]
        x = max(depth)+.2
        self.flat('Hakama seat','Hips',yz(seat),x,'hak')
        self.ribbon_ink('Hakama seat',yz(seat),x+.1,.6)
        for j,(outer,inside,ends,bent,total,straight) in enumerate(runs):
            name, x = ('Right','Left')[j]+' hakama', depth[j]
            self.band(name,yz(outer),yz(inside),x,'hak',.62)
            for part,ob in self.parts.items():
                if part.startswith((name+' pleat',name+' shade',name+' tuck')):
                    ob.hide_render = True
            def show(part):
                self.parts[part].hide_render = False
            waist, waist_in = outer[0], inside[0]
            out, inn = outer[-2], inside[-2]
            # The tuck under the hem, in shade.
            self.flat(name+' tuck','Hips',yz([inn,out,ends[0],ends[1]]),x-.1,'hakdark')
            show(name+' tuck')
            # Long pleats fan from the waist to the hem, then turn in to the band.
            half = len(outer)//2
            def pleat(f):
                a, c = waist_in.lerp(waist,f), inn.lerp(out,f)
                b = (a+c)*.5
                if bent>0:
                    b = b.lerp(inside[half].lerp(outer[half],f)*2-b,bent)
                return [a*(1-t)**2+b*2*t*(1-t)+c*t*t for t in (i/10 for i in range(11))]
            sharp = total<24 or straight<.6*total
            for k,f in enumerate((.17,.39,.62,.84)):
                if sharp and k in (1,3):
                    continue
                run = pleat(f)
                tip = ends[1].lerp(ends[0],.2+.6*f)
                if k%2==0:
                    self.band(f'{name} shade {k}',yz(run),yz(pleat(f+.12)),x-.14,'hakdark')
                    show(f'{name} shade {k}')
                self.stroke(f'{name} pleat {k}',yz(run+[tip]),.36,x-.24,'hakline')
                show(f'{name} pleat {k}')

    def gather(self, side, cuff, foot, knee, depth):
        """The dark band that closes a leg round the calf."""
        axis = foot-cuff
        axis.x = 0
        if axis.length<2:
            axis = cuff-knee
            axis.x = 0
        axis = axis.normalized() if axis.length>.3 else V((0,0,-1))
        n = V((0,-axis.z,axis.y))
        outline = [cuff+axis*t+n*w for t,w in ((-1.3,BAND-.4),(-.9,BAND),(.7,BAND-.1),(1.0,BAND-.5),
                                              (1.0,.5-BAND),(.7,.1-BAND),(-.9,-BAND),(-1.3,.4-BAND))]
        self.cut_cloth(side+' gather',[(p.y,p.z) for p in outline],depth,'hakdark',.6)
        line = [cuff+axis*-.2+n*w for w in (BAND-.5,0,.5-BAND)]
        self.stroke(side+' gather line',[(p.y,p.z) for p in line],.3,depth-.2,'hak')
        # Seen end on, the band is a disc.
        flat = foot-cuff
        flat.x = 0
        ring = [(cuff.y+2.9*math.cos(a), cuff.z+2.9*math.sin(a)) for a in (math.tau*i/12 for i in range(12))]
        for part in (side+' gather cap ink',side+' gather cap'):
            if part in self.parts:
                self.parts[part].hide_render = flat.length>=3
        if flat.length<3:
            self.cut_cloth(side+' gather cap',ring,depth+.1,'hakdark',.55)

    def shin(self, side, cuff, foot, x):
        """A clean tapered shin from inside the boot to under the band, and the tape crossed up it."""
        axis = cuff-foot
        axis.x = 0
        length = axis.length
        d = axis/length if length>.3 else V((0,0,1))
        n = V((0,-d.z,d.y))
        def width(t):
            return SHIN[0]+(SHIN[1]-SHIN[0])*min(1,t/max(1,length))
        def yz(t, s):
            p = foot+d*t+n*s
            return (p.y,p.z)
        outline = [yz(t,width(t)) for t in (-.2,length*.5,length+.4)]+[yz(t,-width(t)) for t in (length+.4,length*.5,-.2)]
        self.cut_cloth(side+' shin',outline,x,'skinny',.55)
        names = [f'{side} lace {k}' for k in range(6)]
        for name in names:
            for part in (name,name+' ink'):
                if part in self.parts:
                    self.parts[part].hide_render = length<5
        if length<5:
            return
        # Three crossings between the collar of the boot and the band, every strap inside the shin's outline.
        # Each strap climbs a little further than the gap to the next, so their ends lie over one another.
        start, step = 1.4, (length-2.4)/3.3
        for k in range(6):
            t, s = start+step*(k//2), 1 if k%2 else -1
            a, b = yz(t,-s*(width(t)-.34)), yz(t+step*1.3,s*(width(t+step*1.3)-.34))
            self.stroke(names[k],[a,b],.6,x-.3-.04*k,'crimson')
            self.ribbon_ink(names[k],self.quad(a,b,.6),x-.3-.04*k+.01,.22)

    def quad(self, a, b, width):
        dy, dz = b[0]-a[0], b[1]-a[1]
        d = math.hypot(dy,dz) or 1
        oy, oz = -dz/d*width/2, dy/d*width/2
        return [(a[0]+oy,a[1]+oz),(b[0]+oy,b[1]+oz),(b[0]-oy,b[1]-oz),(a[0]-oy,a[1]-oz)]

    # ---- obi --------------------------------------------------------------
    def knot_at(self, hip):
        up, ahead = self.plane('Hips')
        return hip+ahead*3.4+up*.3

    def sash(self, hip):
        """The obi: a wide crimson wrap in overlapping bands and a compact knot at the front."""
        up, ahead = self.plane('Hips')
        def yz(f, h):
            p = hip+ahead*f+up*h
            return (p.y,p.z)
        x = min(hip.x-5.8,self.over)
        wrap = [(-5.9,-1.6),(-6.4,.6),(-5.9,2.4),(-6.3,3.4),(-5.7,5.0),(-2,5.2),(2,4.9),(5.9,4.7),(6.5,2.9),
                (6.0,2.0),(6.5,.6),(5.9,-1.6),(2,-2.1),(-2,-2.2)]
        self.cut_cloth('Obi',[yz(*p) for p in wrap],x,'crimson',.6)
        # Three bands: each lit along its top, a fold line under it.
        for k,(h,tilt) in enumerate(((3.3,.3),(1.2,-.5),(-.9,.35))):
            self.flat(f'Obi lit {k}','Hips',[yz(f,h+tilt*f/6+t) for f,t in
                      ((-5.6,.3),(-2,.1),(2,.1),(5.7,.3),(5.7,1.25),(2,1.35),(-2,1.35),(-5.6,1.05))],x-.2,'scarlet')
            if k<2:
                self.stroke(f'Obi line {k}',[yz(f,h-.45+tilt*f/6-.3*(1-(f/6)**2)) for f in (-6.1,-3,0,3,6.2)],
                            .42,x-.35,'seam')
        # Folds across the upper band, gathered toward the knot.
        for k,(a,b,c) in enumerate((((-5.6,4.7),(-2.8,3.5),(-.2,3.2)),((-3.4,5.0),(-1.4,4.2),(.4,4.0)),
                                    ((5.8,4.3),(4.6,3.3),(3.4,3.0)))):
            self.flat(f'Obi fold {k}','Hips',lens(yz(*a),yz(*b),yz(*c),.34),x-.45,'deep')
        self.flat('Obi crease','Hips',lens(yz(-5.4,.1),yz(-2.6,-.9),yz(1.0,-.4),.34),x-.3,'deep')
        k = self.knot_at(hip)
        def around(f, h):
            p = k+ahead*f+up*h
            return (p.y,p.z)
        def oval(f, h, rf, rh, lean=0):
            return [around(f+rf*math.cos(a)-lean*rh*math.sin(a), h+rh*math.sin(a)+lean*rf*math.cos(a))
                    for a in (math.tau*i/16 for i in range(16))]
        # A small loop each side, its hollow in shade, and the round knot over both.
        # The back one droops, or the sword guard would hide it.
        for name,side,drop in (('back',-1,-1.3),('front',1,.35)):
            self.cut_cloth('Obi loop '+name,oval(side*3.4,drop,2.1,1.55,side*.3),x-.7,'crimson',.45)
            self.flat('Obi loop hollow '+name,'Hips',oval(side*3.7,drop+.15,1.05,.6,side*.3),x-.9,'deep')
        self.cut_cloth('Obi knot',oval(0,0,2.4,1.95),x-1.1,'scarlet',.5)
        # Two turns of cloth side by side, as the knot is wound.
        for i,(p0,p1,p2) in enumerate((((-.9,1.8),(-.1,0),(-.8,-1.8)),((.8,1.85),(1.6,0),(.9,-1.75)))):
            self.stroke(f'Obi knot line {i}',[around(*p0),around((p0[0]+p1[0]*3)/4+.1,p1[1]+.9),around(*p1),
                                              around((p2[0]+p1[0]*3)/4+.1,p1[1]-.9),around(*p2)],.4,x-1.35,'deep')

    def obi_tails(self, hip, travel, frame, wind, speed, x, draw):
        """Two cloth tails hanging from the knot, each on its own chain. They lie over the hakama."""
        up, ahead = self.plane('Hips')
        for j,(name,off,lean,step,widths,paints,behind) in enumerate(OBI_TAILS):
            root = self.knot_at(hip)+ahead*off-up*1.0
            guide = [root]
            n = len(widths)-1
            for k in range(1,n+1):
                t = k/n
                sway = .07*math.sin(frame*.3-4*t+j*1.7)
                guide.append(guide[-1]+V((0,-lean-speed*.1*t+sway*t,-1)).normalized()*step)
            guide = self.grounded(guide,1,1.6)
            path = self.solve(name,guide,V((0,.05*wind+.3*speed,.16*speed-.05)),.13,.72,(),1.0)
            if not draw:
                continue
            path = smooth([V((0,p.y-travel.y,p.z-travel.z)) for p in path])
            widths = smooth(widths)
            sides = [[],[]]
            for i,(p,w) in enumerate(zip(path,widths)):
                d = path[min(i+1,len(path)-1)]-path[max(0,i-1)]
                d = d.normalized() if d.length>.05 else V((0,0,-1))
                across = V((0,-d.z,d.y))
                # The end is cut square and on the slant: one corner longer than the other.
                slant = d*(w*.75) if i==len(path)-1 else V()
                for side,s,extra in ((sides[0],-1,slant),(sides[1],1,-slant*.6)):
                    q = p+across*w*s+extra
                    side.append((q.y,max(.9,q.z)))
            left, right = sides
            depth = x+behind
            self.band(name,left,right,depth,paints[0],.6)
            mix = lambda f: [((1-f)*a[0]+f*b[0],(1-f)*a[1]+f*b[1]) for a,b in zip(left,right)]
            self.band(name+' shade',mix(0),mix(.36),depth-.12,paints[1])
            self.stroke(name+' fold',mix(.62)[1:-3],.3,depth-.2,'deep')

    # ---- scarf ------------------------------------------------------------
    def ribbon(self, name, parent, path, widths, bright, shade, line, square=False):
        """A scarf tail: lit above, shaded below, and one long fold that bows once from root to tip."""
        path = [path[0]]+[(a+2*b+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        verts, faces, colors = [], [], []
        profile = [(-1,0),(-.62,.3),(-.2,.42),(-.08,.44),(.5,.4),(1,0),(0,-.3)]
        paint = [shade,shade,'deep',bright,bright,shade,shade]
        n, last = len(profile), len(path)-1
        for i,(p,w) in enumerate(zip(path,widths)):
            tangent = (path[min(i+1,last)]-path[max(0,i-1)]).normalized()
            across = X.cross(tangent)
            side = across.normalized() if across.length>.3 else Z
            if side.z<0:
                side = -side
            bow = math.sin(math.pi*i/last)
            for a,b in profile:
                if 0>a>-.5:
                    a += .34*bow
                verts.append(p+side*a*w-X*b)
            if i:
                for j in range(n):
                    a, b = (i-1)*n+j, (i-1)*n+(j+1)%n
                    faces.append((a,b,b+n,a+n))
                    colors.append(paint[j])
        faces += [tuple(range(n-1,-1,-1)), tuple(range(len(verts)-n,len(verts)))]
        colors += [shade,shade]
        self.surface(name,parent,verts,faces,colors,line)

    # ---- scarf wrap -------------------------------------------------------
    def neck(self, throat):
        """From the trunk into the back of the jaw, so no paper shows between the head and the scarf."""
        a = self.position('Neck')
        ring = [math.tau*j/12 for j in range(12)]
        self.loft('Neck','Hips',self.tube([a,a.lerp(throat,.5),throat],[(0,2.4),(.5,2.1),(1,2.1)],ring,steps=4),
                  lambda i,j:'face',.55)

    def collar(self, neck, jaw):
        """The thick scarf: two wraps round the neck, the upper one lapping over the lower."""
        up, ahead = self.plane('Spine2')
        lean = jaw-neck
        tilt = max(-.35,min(.35,lean.dot(ahead)/max(3,lean.dot(up))*.35))
        x = neck.x-8.5
        def at(f, h):
            p = neck+ahead*(f+h*tilt-1.2)+up*h
            return (p.y,p.z)
        lower = [(-5.4,1.0),(-5.2,-1.2),(-3.4,-2.8),(-.8,-3.3),(1.6,-4.1),(3.8,-4.8),(5.6,-4.4),(6.4,-3.0),(5.6,-1.6),
                 (4.6,-.9),(3.4,-.4),(.4,.5),(-3.0,1.8),(-4.8,2.1)]
        upper = [(-5.7,2.0),(-4.6,.3),(-2.2,-.5),(.4,-.6),(2.6,-1.6),(4.8,-2.2),(6.2,-1.2),(5.8,.5),(4.0,1.2),(3.2,2.1),
                 (.4,2.8),(-2.6,3.6),(-4.8,3.7),(-5.9,3.1)]
        # Low enough that the whole chin and a little neck show above it.
        lift = -.8
        for name,shape,depth,paint in (('Wrap lower',lower,x,'crimson'),('Wrap upper',upper,x-.8,'scarlet')):
            self.cut_cloth(name,rounded([at(f,h+lift) for f,h in shape]),depth,paint,.6)
        def fold(name, p0, p1, p2, width, depth, paint):
            self.flat(name,'Hips',lens(*(at(f,h+lift) for f,h in (p0,p1,p2)),width),depth,paint)
        # One broad shadow under each roll and one crease running into it.
        fold('Wrap light lower',(-3.0,-.8),(1.6,-2.3),(5.6,-2.8),.7,x-.2,'scarlet')
        fold('Wrap shade lower',(-4.8,-1.0),(-.8,-3.4),(5.4,-4.3),.75,x-.3,'wine')
        fold('Wrap crease lower',(1.4,-1.2),(3.2,-2.0),(4.2,-3.4),.24,x-.4,'deep')
        fold('Wrap shade upper',(-4.8,1.0),(-.8,-.1),(5.4,-1.6),.7,x-1.0,'crimson')
        fold('Wrap crease upper',(-4.6,3.0),(-1.4,.9),(2.4,.4),.3,x-1.1,'deep')

    # ---- scabbard ---------------------------------------------------------
    def hilt_extras(self, place, x):
        """More on the sheathed sword, for a design that has it: parts named 'Hip ...'. place(mm along it, mm up from it), x the depth of it."""

    def saya(self, hip):
        """Scabbard through the belt, rigid with the pelvis. Sheathed it carries the grip."""
        turn = self.frame('Hips')
        axis = turn@V(SAYA_AXIS).normalized()
        axis.x = 0
        if axis.length<.6:
            axis = axis.lerp(V(SAYA_AXIS).normalized(),1-axis.length/.6)
        axis.normalize()
        mouth = turn@V((0,SAYA_AT[1],SAYA_AT[2]))
        mouth.x = SAYA_AT[0]
        # Its far end can't go through the deck. As he goes over onto his back the deck levers it flat under him, instead of the hilt
        # standing up out of him like a stake.
        lowest = max(-.98,min(.98,(1.6-(hip.z+mouth.z))/SAYA_LONG))
        if axis.z<lowest and turn.to_matrix().col[2].z<.75 and not self.clip.get('saya_free'):
            # Between behind him and under his legs it swings round through the depth of the picture, so it never jumps across.
            flat = math.sqrt(1-lowest**2)
            ahead = max(-flat,min(flat,axis.y*1.6))
            axis = V((math.sqrt(max(0,flat**2-ahead**2)),ahead,lowest))
        self.mouth = hip+mouth
        out = -X
        up = out.cross(axis).normalized()
        if up.z<0:
            up = -up
        hilt, sheath = self.HILT, self.SHEATH
        def build(name, runs, shift):
            ring = [math.tau*(k+.5)/10 for k in range(10)]
            rings = []
            for d,r,depth,_ in runs:
                # It lies over the hakama, which fills out below the belt.
                centre = mouth+axis*d+up*(.0022*max(0,d)**2)-X*(.3*max(0,d))
                rings.append([hip+centre+up*(math.sin(a)*r)+out*(math.cos(a)*depth*.3) for a in ring])
            lift = max(0,.9-min(p.z for r in rings for p in r))
            def tone(i,j):
                paint = runs[i][3]
                # One specular line along the upper shoulder of the lacquer.
                return self.SHEEN if paint in ('skinny','lacquer') and runs[i][0]>=1 and j==1 else paint
            self.loft(name,'Hips',[[p+Z*lift for p in r] for r in rings],tone,shift)
            return lift
        if self.sheathed:
            lift = build('Saya',hilt+sheath,.55)
            self.hilt_extras(lambda d, h: hip+mouth+axis*d+up*(h+.0022*max(0,d)**2)+Z*lift, hip.x+mouth.x)
        for part,ob in self.parts.items():
            if part.startswith('Hip '):
                ob.hide_render = not self.sheathed
        if EMPTY_SAYA or self.clip.get('saya'):
            mouthpiece = [(-.2,1.2,.9,'gold'),(1.1,1.25,.95,'gold')]
            if not self.sheathed:
                build('Saya empty',mouthpiece+sheath,.55)
        if 'Saya empty' in self.parts:
            self.parts['Saya empty'].hide_render = self.sheathed or not (EMPTY_SAYA or self.clip.get('saya'))

    def step(self, frame, travel, cuffs, draw):
        # Use source-space motion, including horizontal displacement removed at render.
        hip = self.position('Hips') + travel
        skull = self.position('Head') + travel
        # Open the chin away from the raised near shoulder in the two tucked
        # moves. Ease through the accent across source frames, before lag.
        for peak, lift in self.lifts:
            skull += Z*lift*math.exp(-((frame-peak)/3.5)**2)
        neck = self.position('Neck') + travel
        across = (self.position('LeftUpLeg')-self.position('RightUpLeg')).normalized()
        speed, spin = self.advance(hip,across)
        wind = math.sin(frame*.21)+.4*math.sin(frame*.49)

        solve = self.solve
        legs, limbs = [], []
        cuffs = [c+travel for c in cuffs]
        # Depth of each flat leg: the nearer one is cut in front, so one contour
        # separates the two. A hand resting on a leg pushes that leg back behind it.
        near = 0 if cuffs[0].x<cuffs[1].x else 1
        depth = [hip.x-travel.x-(3.7 if j==near else 2.0) for j in (0,1)]
        for hand in (self.position(side+'Hand')+travel for side in ('Right','Left')):
            for j,side in enumerate(('Right','Left')):
                knee = self.position(side+'Leg')+travel
                for spot in (knee, knee.lerp(hip,.4), knee.lerp(cuffs[j],.5)):
                    if math.hypot(hand.y-spot.y,hand.z-spot.z)<9 and hand.x<spot.x+4:
                        depth[j] = max(depth[j],hand.x-travel.x+3)
        depth[1-near] = max(depth[1-near],depth[near]+1.7)
        # A far foot lifted across the near leg is still behind it: that leg is brought in front of its boot.
        far = ('Right','Left')[1-near]
        foot = self.position(far+'Foot')+travel
        knee = self.position(('Right','Left')[near]+'Leg')+travel
        if any(math.hypot(foot.y-p.y,foot.z-p.z)<9 for p in (knee,knee.lerp(hip,.5),knee.lerp(cuffs[near],.5))):
            depth[near] = min(depth[near],min(foot.x,cuffs[1-near].x)-travel.x-3.4)
        self.depth = depth
        if draw:
            self.lead_arms((hip-travel).x)
        for j,side in enumerate(('Right','Left')):
            a = hip + across*(j*2-1)*3.6 - Z*.5
            b = cuffs[j]
            knee = self.position(side+'Leg')+travel
            foot = self.position(side+'Foot')+travel
            limbs.append((knee-travel,b-travel,foot-travel))
            legs.extend([(a,knee,6.0),(knee,b,5.5),(b,foot,3.2)])
            if draw:
                self.shin(side, b-travel, foot-travel, min(b.x,foot.x)-travel.x-2.0)
                end = b+(b-foot).normalized()*3
                self.gather(side, b-travel, foot-travel, knee-travel, min(min(b.x,end.x)-travel.x-2.5,depth[j]-.4))
                self.arm(side)
        if draw:
            self.over = min(depth)-.5     # the obi lies over both legs
            self.hakama(hip-travel,limbs,depth)
            self.torso()
            self.neck(skull-travel+Z*2.6+self.head@V((0,*head_point(THROAT))))
            self.saya(hip-travel)
            self.sash(hip-travel)
        front = min(hip.x-travel.x-6.1, min(depth)-.8)
        self.obi_tails(hip,travel,frame,wind,speed,front,draw)
        for tail in KAGE_TAILS:
            self.tail(tail,neck,travel,legs,frame,wind,speed,spin,draw)
        self.crown(skull,travel,solve,frame,wind,speed,draw)
        if draw:
            jaw = skull-travel+Z*2.6+self.head@V((0,.3,-2.8))
            self.collar(neck-travel,jaw)

    # ---- head and hair ----------------------------------------------------
    def bald(self):
        """The head without hair, on the drawn skull. Nothing of it bends."""
        def world(p, depth):
            return self.skull+self.head@V((depth,p[0],p[1]))
        for name,points,depth,paint in BALD_LAYERS:
            if ' ink' in name:
                n, rim = len(points), grow(points,-.12)+grow(points,.2)
                self.surface(name,'Head',[world(p,depth) for p in rim],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],[paint]*n)
            else:
                self.surface(name,'Head',[world(p,depth) for p in points],[tuple(range(len(points)))],[paint])
            self.parts[name].hide_render = name.startswith('Skull')
        self.eye = world(head_point(head.EYE_AT),-7.2)*.001

    def anchors(self):
        """The points for effects that the drawing knows better than the bones: his hands and elbows where they are drawn, and the scabbard's mouth."""
        found = {'eyes':self.eye, 'scabbard':self.mouth/1000}
        for short, side in (('R','Right'),('L','Left')):
            found['hand'+short] = self.palms[side]/1000
            found['elbow'+short] = (self.position(side+'ForeArm')+X*self.shift.get(side,0)*.6)/1000
        return found

    def crown(self, skull, travel, solve, frame, wind, speed, draw):
        """The head profile, held facing the camera. Each lock tip lags on its own chain."""
        self.skull = skull-travel+Z*2.6
        if self.layers:
            if draw:
                self.bald()
            return
        drifts = []
        for j,(root,tip,_) in enumerate(head.LOCKS):
            root, tip = (V((0,*head_point(p))) for p in (root,tip))
            arm = tip-root
            guide = [skull+self.head@(root+arm*(i/4)) for i in range(5)]
            flex = min(1,arm.length/9)
            gust = .34*wind+.3*math.sin(frame*.29+j*.7)
            path = solve('Lock '+str(j),guide,V((0,speed*.55,gust*.8+speed*.45))*flex,.36,.62)
            drift = self.head.inverted()@(path[-1]-guide[-1])
            # A lock only swings about its root, so a spike never shortens or folds into its neighbour.
            # Speed lays the spikes back toward the wind. The forehead tufts (j<3) barely move.
            arm.x = drift.x = 0
            side = V((0,-arm.z,arm.y)).normalized()
            fast = min(1,speed*1.4)
            sweep = 0 if j<3 else (.06 if j==3 else .14)*fast
            most = .035 if j<3 else .065+.17*fast
            turn = drift.dot(side)/arm.length+math.atan2(-arm.z,arm.y)*sweep
            turn = max(-most,min(most,turn))
            drift = side*(turn*arm.length)+arm*(0 if j<3 else .05*fast)
            drifts.append((drift.y,drift.z))
        if not draw:
            return
        def world(p, depth):
            return skull-travel+Z*2.6+self.head@V((depth,p[0],p[1]))
        def flat(name, points, depth, paint):
            self.surface(name,'Head',[world(p,depth) for p in points],[tuple(range(len(points)))],[paint])
        for name,points,depth,paint in HEAD_LAYERS:
            # Every layer bends by the same field, so nothing slides or tears.
            bent = [(y+sum(w*d[0] for w,d in zip(ws,drifts)), z+sum(w*d[1] for w,d in zip(ws,drifts)))
                    for (y,z),ws in points]
            if not name.startswith('Hair ink'):
                flat(name,bent,depth,paint)
                continue
            # The design carries its own ink edge. This rim brings it to the width of the other
            # contours. Quads, since a filled outline this jagged would close its valleys.
            n, rim = len(bent), grow(bent,-.12)+grow(bent,.2)
            self.surface(name,'Head',[world(p,depth) for p in rim],
                         [(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],[paint]*n)
        self.eye = world(head_point(head.EYE_AT),-7.2)*.001
