"""Kage's costume and its secondary motion, in FBX millimetres. X is depth, -Y is forward, Z is up."""
import math
import bpy
import bmesh
import numpy as np
import head
from mathutils import Vector as V
import cloth
from cloth import SoftParts, lock_weights
from costume import X, Y, Z, grow

# Every ink contour is drawn at this fraction of its nominal width.
INK = .8
# Arc of each coat edge from the belt to the hem, mm: past the knee, above the boot.
COAT = 31.5
# True wears the empty scabbard while the blade is drawn, as the still image does.
EMPTY_SAYA = False

# Flat paint, sampled from the target design (sRGB).
PAINT = dict(
    seam=(4,3,3), face=(12,11,12), hair=(23,22,23), stroke=(34,32,34),
    gi=(31,28,29), gidark=(20,18,19), gilight=(46,42,43), skinny=(17,16,17),
    hak=(36,32,32), hakdark=(25,22,22),
    crimson=(176,17,35), scarlet=(204,27,43), wine=(122,9,24), deep=(82,5,16),
    rim=(206,24,42), rimdark=(150,13,30), trim=(212,32,44), silver=(196,202,212), gold=(206,146,58), goldlight=(245,205,112), white=(255,255,255))
# Trunk bones and how far the costume reaches below them, mm.
BULK = (('Hips',5.5),('Spine1',5.5),('Neck',3.5),('Head',4),('LeftForeArm',2.4),('RightForeArm',2.4),
        ('LeftLeg',4),('RightLeg',4),('LeftHand',2),('RightHand',2))
# Scabbard mouth on the near face of the belt: depth is free in a side view.
SAYA_AT, SAYA_AXIS = (-7.6,-2.6,1.4), (.0,.83,-.55)

# The head is a flat profile, drawn in head.py. (y, z) in mm from the skull bone, eye fixed.
HEAD_SCALE = 1/34   # mm per design pixel
HEAD_TILT = 0       # degrees, chin up
def head_point(p):
    f, h = (p[0]-head.EYE_AT[0])*HEAD_SCALE, (head.EYE_AT[1]-p[1])*HEAD_SCALE
    c, s = math.cos(math.radians(HEAD_TILT)), math.sin(math.radians(HEAD_TILT))
    return -4.2-(f*c-h*s), 3.7+f*s+h*c

HEAD_LAYERS = [('Hair ink',head.HEAD,-5.9,'seam'), ('Head',head.HEAD,-6.1,'seam'), ('Hair red',head.RED,-6.4,'scarlet'),
               ('Hair shade',head.SHADE,-6.6,'crimson'), ('Hair core',head.CORE,-6.8,'hair'),
               ('Hair strand',head.STRANDS,-7.0,'stroke'), ('Eye',head.EYE,-7.3,'white')]
HEAD_LAYERS = [(f'{name} {k}',[(head_point(p),lock_weights(p,head.LOCKS)) for p in shape],depth,paint)
               for name,shapes,depth,paint in HEAD_LAYERS for k,shape in enumerate(shapes)]


def trim_hem(body):
    # The Tripo bake fuses a skirt across the legs, bell sleeves and a hood.
    # Only the shins and boots are kept; the rest is cut here and rebuilt.
    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    remove = [v for v in mesh.verts if -(body.matrix_world @ v.co).y > .016]
    bmesh.ops.delete(mesh, geom=remove, context='VERTS')
    mesh.to_mesh(body.data)
    mesh.free()
    body.data.update()
    boots, cuffs = [], [[], []]
    for v in body.data.vertices:
        x, y, _ = (body.matrix_world @ v.co) * 1000
        if -y < 6:
            boots.append(v.index)
        if 12.5 < -y < 15.8:
            cuffs[int(x>0)].append(v.index)
    assert len(boots)>300 and all(cuffs), 'Unexpected bind mesh'
    return boots, cuffs


class KageCostume(SoftParts):
    coat_length = COAT
    whorls = True

    def __init__(self, rig, body, emission):
        super().__init__(rig,body,emission,PAINT,INK)
        self.boots, self.cuffs = trim_hem(body)

    def measure(self):
        """Lowest boot point, lowest body point (metres) and both calf cuffs (mm)."""
        ob = self.body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        n = len(self.body.data.vertices)
        # The second vertex bank is the Solidify contour, with the same ordering.
        assert len(ob.data.vertices)==2*n
        flat = np.empty(6*n,dtype=np.float32)
        ob.data.vertices.foreach_get('co',flat)
        mat = np.array(ob.matrix_world)
        points = flat.reshape(-1,3) @ mat[:3,:3].T + mat[:3,3]
        height = points[:,2].reshape(2,n)
        cuffs = [V(points[ids].mean(axis=0)*1000) for ids in self.cuffs]
        # The trunk is costume only, so its lowest point comes from the bones.
        trunk = min(self.position(name).z-r for name,r in BULK)/1000
        return float(height[:,self.boots].min()), min(float(height.min()), trunk), cuffs

    # ---- scabbard ---------------------------------------------------------
    def saya(self, hip):
        """Scabbard through the belt, rigid with the pelvis. Sheathed it carries the grip."""
        turn = self.frame('Hips')
        axis = turn@V(SAYA_AXIS).normalized()
        axis.x = 0
        if axis.length<.6:
            axis = axis.lerp(V(SAYA_AXIS).normalized(),1-axis.length/.6)
        axis.normalize()
        out = -X
        up = out.cross(axis)
        if up.z<0:
            up = -up
        mouth = turn@V((0,SAYA_AT[1],SAYA_AT[2]))
        mouth.x = SAYA_AT[0]
        # Distance along the scabbard, half height, half depth, paint of the run.
        hilt = [(-12.6,.85,.7,'gold'),(-12.2,1.05,.8,'gold'),(-11.3,.95,.75,'skinny'),(-9.6,.85,.66,'gilight'),
                (-9.0,.9,.68,'skinny'),(-7.3,.85,.66,'gilight'),(-6.7,.9,.68,'skinny'),(-5.0,.85,.66,'gilight'),
                (-4.4,.9,.68,'skinny'),(-2.7,.85,.66,'gilight'),(-2.1,.9,.68,'skinny'),(-.9,.95,.7,'gold'),
                (-.85,2.3,1.5,'goldlight'),(-.3,2.3,1.5,'gold'),(.3,2.3,1.5,'gold'),(.35,1.25,.95,'gold')]
        sheath = [(1.2,1.2,.9,'skinny'),(8,1.16,.86,'skinny'),(16,1.12,.84,'skinny'),(24,1.08,.8,'skinny'),
                  (28.4,1.06,.8,'gold'),(28.5,1.22,.92,'gold'),(30.8,1.1,.84,'goldlight'),(31.6,.6,.5,'gold')]
        def build(name, runs, shift):
            ring = [math.tau*(k+.5)/10 for k in range(10)]
            rings = []
            for d,r,depth,_ in runs:
                # It lies over the coat, which slopes toward the camera on its way down.
                centre = mouth+axis*d+up*(.0022*max(0,d)**2)-X*(.45*max(0,d))
                rings.append([hip+centre+up*(math.sin(a)*r)+out*(math.cos(a)*depth*.3) for a in ring])
            lift = max(0,.9-min(p.z for r in rings for p in r))
            def tone(i,j):
                paint = runs[i][3]
                # One specular line along the upper shoulder of the lacquer.
                return 'gilight' if paint=='skinny' and runs[i][1]<1.21 and runs[i][0]>=1 and j==1 else paint
            return self.loft(name,'Hips',[[p+Z*lift for p in r] for r in rings],tone,shift)
        if self.sheathed:
            build('Saya',hilt+sheath,.55)
        if EMPTY_SAYA:
            mouthpiece = [(-.2,1.2,.9,'gold'),(1.1,1.25,.95,'gold')]
            if not self.sheathed:
                build('Saya empty',mouthpiece+sheath,.55)
            if 'Saya empty' in self.parts:
                self.parts['Saya empty'].hide_render = self.sheathed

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
        # Each coat panel starts just in front of its thigh and slopes nearer the camera, to
        # pass in front of its own calf. x at the belt and at the hem. A low hand stays in front.
        def slope(top, calf):
            return top, top+(calf-top)/.65
        top = depth[near]-.9
        calf = min(top, cuffs[near].x-travel.x-3.4)
        leg = cuffs[near]-hip
        for side in ('Right','Left'):
            hand = self.position(side+'Hand')+travel
            low = min(1,(hip.z-hand.z)/COAT)
            if low>.2 and self.plane('Hips')[0].z>.3 and abs(hand.y-hip.y-leg.y*low)<10:
                calf = max(calf,min(top,top+(hand.x-travel.x+2.4-top)*.65/low))
        skirt = [None,None]
        skirt[near] = slope(top,calf)
        far = depth[1-near]-.9
        skirt[1-near] = slope(far,max(calf+1.8, cuffs[near].x-travel.x+2.8, min(far,cuffs[1-near].x-travel.x-3.4)))
        # That panel may slope away from the camera. Its leg stays behind all of it.
        depth[1-near] = max(depth[1-near],max(skirt[1-near])+1.1)
        for j,side in enumerate(('Right','Left')):
            a = hip + across*(j*2-1)*3.6 - Z*.5
            b = cuffs[j]
            knee = self.position(side+'Leg')+travel
            foot = self.position(side+'Foot')+travel
            limbs.append((a,knee,foot))
            legs.extend([(a,knee,6.0),(knee,b,5.5),(b,foot,3.2)])
            if draw:
                self.trousers(side, a-travel, knee-travel, b-travel, depth[j])
                end = b+(b-foot).normalized()*3
                self.gather(side, b-travel, foot-travel, knee-travel, min(b.x,end.x)-travel.x-2.5,
                            math.hypot(b.y-hip.y,b.z-hip.z)<15)
                self.arm(side)
        if draw:
            self.waist(hip-travel)
            self.torso()
            self.neck()
            self.saya(hip-travel)
            self.sash(hip-travel)
        self.coat(hip,travel,limbs,skirt,near,frame,wind,speed,spin,solve,draw)
        for tail in cloth.KAGE_SCARF:
            self.tail(tail,neck,travel,legs,frame,wind,speed,spin,draw)
        self.crown(skull,travel,solve,frame,wind,speed,draw)
        if draw:
            jaw = skull-travel+Z*2.6+self.head@V((0,.3,-2.8))
            self.collar(neck-travel,jaw)

    # ---- head and hair ----------------------------------------------------
    def crown(self, skull, travel, solve, frame, wind, speed, draw):
        """The head profile, held facing the camera. Each lock tip lags on its own chain."""
        drifts = []
        for j,(root,tip,_) in enumerate(head.LOCKS):
            root, tip = (V((0,*head_point(p))) for p in (root,tip))
            arm = tip-root
            guide = [skull+self.head@(root+arm*(i/4)) for i in range(5)]
            flex = min(1,arm.length/9)
            gust = .34*wind+.3*math.sin(frame*.29+j*.7)
            path = solve('Lock '+str(j),guide,V((0,.3+speed*.42,gust*.8+speed*.5))*flex,.36,.62)
            drift = self.head.inverted()@(path[-1]-guide[-1])
            drift.x = 0
            # At rest he keeps the drawn shape. The short brow locks would fold into the mass.
            limit = arm.length*(.05 if j<3 else .08+.11*min(1,speed))
            if drift.length>limit:
                drift *= limit/drift.length
            drifts.append((drift.y,drift.z))
        if not draw:
            return
        def world(p, depth):
            return skull-travel+Z*2.6+self.head@V((depth,p[0],p[1]))
        def flat(name, points, depth, paint):
            self.surface(name,'Head',[world(p,depth) for p in points],[tuple(range(len(points)))],[paint])
        # The neck runs from under the jaw into the scarf.
        flat('Nape',[(-2.4,.4),(1.5,1.2),(2.6,.6),(2.6,-5.2),(-2.2,-5.2)],-6.0,'hair')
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
        self.eye = world(head_point(head.EYE_AT),-7.3)*.001
