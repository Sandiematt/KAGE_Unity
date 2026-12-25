"""The Hollow Ward's models and costume: a plank mask with a slot for its eyes, a cowl under a gate's roof, a door leaf on each shoulder, a bound chest,
a sacred rope with three paper seals, four square curtains, one long torn tail, and a bare staff. Needs Blender. Millimetres, upright: +X its left,
-Y ahead, +Z up.

More clip fields than moves.py has, read here as Kuroe's are (kuroe_parts.py):
  slide    mm the staff has run forward through its right hand. One value, or one per exposure
  hands    'both' (the left hand takes the staff wherever it can reach it) or 'right'. One value, or one per exposure
  palm     True holds the empty left hand open
"""
from math import asin, atan2, cos, exp, pi, radians, sin, tau
import bpy
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z, sample, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.hollow_parts import torn_cloth
from characters.hollow_ward import BUTT, TIP
from characters.kuroe_parts import KuroeCostume, keyed

LEAF, WIDE = 20.5, 9.2          # a door leaf: how far it hangs, and half its width
# The four curtains under the rope: degrees round from ahead (the near side is negative), half their width in degrees, length.
CURTAINS = ((-37,34,22.5), (-117,37,25), (41,34,20.6), (124,37,24))
# Each hangs in folds, and its hem has worn: how far each of its columns stands out (mm), and the share of its length that is left.
FOLDS = (0,.95,-.55,.35,1.15,-.7,.25,1.0,-.6,.8,0)
WORN = ((.78,.9,.97,1,.95,.98,1,.96,1,.94,.97), (.98,.93,1,.96,1,.9,.97,1,.95,.86,.74), (1,.95,.98,.92,1,.97,.9,1,.96,1,.93), (.95,1,.93,.98,1,.94,1,.9,.97,1,.96))


def square(a, w, front, back, e=.62):
    """A point of a rounded square, a radians round from ahead."""
    s, c = sin(a), cos(a)
    return w*abs(s)**e*(1 if s>0 else -1), -(front if c>0 else back)*abs(c)**e*(1 if c>0 else -1)


def board(solid, at, runs, n0, n1, tones=('plank_dark','plank_lit','plank','plank_dark','plank_dark','plank_dark'), bevel=.4):
    """A plank or a strap. runs is [(along, top, bottom)]; at(along, down, out) gives its place. It has a bevelled face and a back."""
    solid.loft([[at(a,d,n) for d,n in ((top,n0),(top,n1-bevel),(top+bevel,n1),(low-bevel,n1),(low,n1-bevel),(low,n0))] for a,top,low in runs],
               lambda i,j: tones[j])


# ---- head --------------------------------------------------------------------------------------------------------
PLAN = [(0,-10.1), (4.0,-9.9), (6.1,-7.3), (6.3,-1.6)]         # half of the mask from above: front, corner, cheek, ear


def pane(sign, u, z, lift=0.):
    """A point of the plank mask: u runs from the nose (0) over the corner (1 to 2) to the ear (3)."""
    i = min(2,int(u))
    (x0,y0),(x1,y1) = PLAN[i],PLAN[i+1]
    t = u-i
    turn = lambda k: V((PLAN[k+1][1]-PLAN[k][1],-(PLAN[k+1][0]-PLAN[k][0]))).normalized()
    a, b = turn(i), turn(min(2,i+1)) if t>.5 else turn(max(0,i-1))
    n = (a*(1-abs(t-.5))+b*abs(t-.5)).normalized()
    narrow = .95+.05*min(1,max(0,(z+2)/6))
    return V((sign*(x0+(x1-x0)*t+n.x*lift)*narrow,(y0+(y1-y0)*t+n.y*lift)*narrow,z))


def door_mask():
    """A shut door for a face. The dark behind it shows in one slot, and the eyes in the dark."""
    face, eyes = Solid(), Solid()
    # What is behind the door.
    face.loft([[V((*square(tau*i/20,w,f,b,.8),z)) for i in range(20)] for z,w,f,b in ((-1.6,4.8,8.0,3),(2,6.0,8.9,5),(8,6.4,9.1,7),(11.5,6.2,8.6,7),(12.4,4,6,5))],
              lambda i,j: 'ink')
    low = lambda u: keyed([(0,4.1),(1,4.3),(2,4.9),(3,6.0)],u)[0]
    high = lambda u: keyed([(0,6.2),(1,6.8),(2,8.1),(3,9.6)],u)[0]
    def sheet(sign, us, bottom, top, lift, tones):
        face.loft([[pane(sign,u,z,d) for z,d in ((bottom(u),-.6),(bottom(u),lift-.25),(bottom(u)+.35,lift),(top(u)-.35,lift),(top(u),lift-.25),(top(u),-.6))]
                   for u in us],lambda i,j: tones[j])
    wood = ('plank_dark','plank','visor','plank_lit','plank_dark','plank_dark')
    iron = ('ink','iron','iron','iron_lit','iron','ink')
    row = [.32,.7,1,1.4,2,2.3,2.62]
    for sign in (-1,1):
        sheet(sign,row,lambda u:-2.4,low,.7,wood)
        sheet(sign,row,high,lambda u:11.5,.7,wood)
        # The posts it is hung on, at the nose and at the ear, and the iron across both boards.
        for u0,u1 in ((0,.3),(2.62,3)):
            sheet(sign,[u0,(u0+u1)/2,u1],lambda u:-2.6,lambda u:11.6,1.0,('plank_dark','plank','visor','plank_lit','plank_dark','plank_dark'))
        for z in (.0,9.8):
            sheet(sign,[0,.5,1,1.5,2,2.5,3],lambda u:z,lambda u:z+1.5,1.35,iron)
        eyes.loft([[pane(sign,u,z,d) for z,d in ((lo,-.35),(lo,.12),(hi,.12),(hi,-.35))] for u,lo,hi in
                   ((.55,4.75,5.0),(1.0,4.8,6.0),(1.7,5.1,6.95),(2.15,5.55,7.45),(2.5,7.0,7.5))],lambda i,j: 'white')
    # One crack, through the boards of the side it shows, from the lintel to the jaw.
    crack = [pane(-1,u,z,.95) for u,z in ((1.75,11.6),(1.5,11.3),(1.95,10.9),(1.62,9.4),(1.86,8.0))]
    eyes.cord(crack,[.14,.48,.36,.5,.26],'hot',n=6)
    crack = [pane(-1,u,z,.95) for u,z in ((1.8,4.6),(2.05,3.2),(1.7,1.9),(1.95,-.4),(1.86,-2.3))]
    eyes.cord(crack,[.26,.48,.34,.42,.08],'hot',n=6)
    eyes.cord([pane(-1,u,z,.95) for u,z in ((1.95,10.9),(2.3,10.2),(2.42,9.6))],[.24,.2,.04],'glow',n=6)
    return face, eyes


def gate_hood():
    """A square cowl that falls onto the shoulders."""
    hood = Solid()
    rings = []
    for j in range(27):
        a = 1.36+(tau-2.72)*j/26
        wave = .5*sin(j*1.7)
        rings.append([V((x,y+back,z)) for z,w,f,b,back in ((-5.4,9.6+wave,6,9.8+wave,1.0),(-4.6,9.8+wave,6.4,10.2+wave,.9),(-.5,8.7+wave*.5,6.8,10.2+wave*.5,.4),(4,8.2,7.4,9.2,.2),(9,7.8,7.6,8.6,0),
                                                           (11.7,7.3,7.4,8.2,0),(11.7,5,5,6,0),(4,6.9,5.6,7.4,.4),(-.5,8.2,5.4,9.0,.6),(-5,8.6,5,8.8,1.0))
                      for x,y in (square(a,w,f,b),)])
    hood.loft(rings,lambda i,j: 'deep' if i in (0,25) and 1<j<5 else ('rim','deep' if i%5==2 else 'mid','cloth' if i%4 else 'mid','cloth' if i%4 else 'mid','cloth','shadow','ink','ink','ink','ink')[j])
    return hood


def gate_roof():
    """The roof over the cowl: a ridge beam that turns up at both ends, and one short slope to each side."""
    hood = Solid()
    # The slopes, in courses of board. Their corners lift.
    front, back, courses = -16.4, 13.2, 11
    ends = []
    for k in range(courses+1):
        y = front+(back-front)*k/courses
        for end in (0,1) if 0<k<courses else (0,):
            ends.append((y,k,end))
    lift = lambda y: 2.5*abs((y-(front+back)/2)/((back-front)/2))**3
    def section(y, drop):
        up = lift(y)
        return [V((x,y,z+up*w-drop)) for x,z,w in ((-8.4,12.9,1.1),(-4.8,14.2,1),(0,16.4,1),(4.8,14.2,1),(8.4,12.9,1.1),(8.4,11.8,1.1),(4.8,13,1),(0,15.0,1),(-4.8,13,1),(-8.4,11.8,1.1))]
    hood.loft([section(y,.35*(1-end) if 0<k<courses else 0) for y,k,end in ends],
              lambda i,j: 'rim' if j==4 or j==9 else ('plank_dark','cloth')[i//2%2] if j in (0,1,2,3) else 'ink')
    # The ridge beam with its iron shoes.
    run = [(front-2.4,-1),(front+.8,-1),(front+5,-.6),(front+10,0),((front+back)/2+1,0),(back-8,.2),(back-4,.6),(back-.6,1),(back+2.4,1)]
    hood.loft([[V((x*2.2,y+z*lean*1.3,15.9+lift(y)*1.15+z*2.9)) for x,z in ((-.75,0),(-1,.62),(-1,1),(1,1),(1,.62),(.75,0))] for y,lean in run],
              lambda i,j: ('iron_lit' if j in (1,2,3) else 'iron') if i in (0,7) else ('plank','plank_lit','plank_lit','plank_lit','plank','ink')[j])
    return hood


def ward_boot():
    """A heavy square-toed boot."""
    shoe = Solid()
    shoe.profile(V(),X,Y,[(-5.4,4.1,7.9,3.2),(-5.1,4.35,8.1,3.2),(-4.1,4.3,8.0,3.2),(-3.8,4.05,7.6,3.2),(-1.9,4.0,7.0,2.7),(-.2,3.9,5.2,1.1),(1.6,3.8,4.3,.3),(3.0,3.9,4.2,.1)],
                 ['ink','wrap','cloth','mid','cloth','mid','lit'],bevel=.78)
    shoe.profile(V((0,-7.0,-2.7)),X,Y,[(-1.4,4.4,4.4,0),(.5,4.2,4.1,-.2),(1.5,3.4,3.2,-.5)],['plank_dark','plank'],bevel=.74)
    return shoe


# ---- the staff ---------------------------------------------------------------------------------------------------
def temple_staff():
    """A bare ash staff, eight-sided, bound seven times in violet, with an iron shoe at either end. +X from the right hand to its point."""
    w, r = Solid(), 1.0
    w.profile(V(),Y,Z,[(BUTT+2,r,r),(TIP-2,r,r)],lambda i,j: 'ash_lit' if j in (1,2) else 'ash',n=8)
    for x,way in ((BUTT,1),(TIP,-1)):
        run = [(0,.95),(.5,1.35),(3.0,1.35),(3.4,1.18),(4.0,1.18),(4.3,1.42),(5.0,1.42),(5.2,1.1)]
        run = [(x+way*h,s,s) for h,s in run]
        paint = ['steel','steel_dark','iron','deep','iron','steel_dark','iron']
        w.profile(V(),Y,Z,run if way>0 else run[::-1],paint if way>0 else paint[::-1],n=12)
    for x in (-24,-15.5,6.5,18.7,31.5,44.3,62):
        w.profile(V(),Y,Z,[(x-1.5,1.05,1.05),(x-1.4,1.26,1.26),(x-.35,1.26,1.26),(x-.3,1.34,1.34),(x+.3,1.34,1.34),(x+.35,1.26,1.26),(x+1.4,1.26,1.26),(x+1.5,1.05,1.05)],
                  ['deep','deep','deep','hot','deep','deep','deep'],n=12)
    return w


# ---- a door leaf -------------------------------------------------------------------------------------------------
def door_leaf(hinge, along, down, face):
    """Three planks on a rail, with two iron straps, where hang_leaf says."""
    at = lambda a,d,n: hinge+along*a+down*d+face*n
    door = Solid()
    # Boards. The hindmost has lost a corner.
    wood = ('plank_dark','plank_lit','plank','plank_dark','plank_dark','plank_dark')
    dark = ('plank_dark','plank_lit','plank_dark','plank_dark','plank_dark','plank')
    L, W = LEAF, WIDE
    board(door,at,[(-W,1,L-4.6),(-W+1.6,1,L-3.8),(-W+2.2,1,L-1.6),(-2.75,1,L-.8)],-.7,.8,wood)
    board(door,at,[(-2.45,1,L),(2.45,1,L)],-.7,.65,dark)
    board(door,at,[(2.75,1,L-.4),(W,1,L-.4)],-.7,.8,wood)
    iron = ('iron','iron_lit','iron','iron','iron','iron')
    for d in (4.0,L-6.6):
        board(door,at,[(-W-.35,d,d+2.1),(W+.35,d,d+2.1)],-1.15,1.3,iron,.35)
        for a in (-5.2,0,5.2):
            for way,n in ((1,1.2),(-1,-1.05)):
                door.profile(at(a,d+1.05,n),down.cross(face)*way,down,[(0,.62,.62),(.5,.42,.42)],['iron_lit'],n=8)
    # The rail it hangs from, longer than the leaf, its ends turned up like a gate's lintel.
    run = [-W-3,-W-1,-W/2,0,W/2,W+1,W+3]
    turn = lambda a: -1.5*(abs(a)/(W+3))**4
    door.loft([[at(a,d+turn(a),n) for d,n in ((-1.6,-1.5),(-1.6,1.5),(-1.2,1.9),(1.2,1.6),(1.2,-1.4),(-1.2,-1.9))] for a in run],
              lambda i,j: ('iron_lit' if j in (0,1) else 'iron') if i in (0,5) else ('plank_lit','plank_lit','plank','plank_dark','plank_dark','plank_dark')[j])
    # The seal pasted across the boards, and a pull-ring at the edge that opens.
    board(door,at,[(-1.5,6.7,L-7.4),(1.5,6.7,L-7.4)],.6,.95,('paper_shade',)*6,.1)
    for a,d0,d1 in ((0,7.4,10.4),(-.05,11.1,12.4)):
        board(door,at,[(a-.62,d0,d1),(a+.62,d0,d1)],.9,1.1,('deep',)*6,.05)
    door.ring(at(4.9,L*.52,1.35),along,down,1.35,.34,'steel_dark')
    return door


# ---- the costume -------------------------------------------------------------------------------------------------
class WardCostume(KuroeCostume):
    legs = 1.
    CREASED = ('Right leaf','Left leaf','Right bracer','Left bracer','Right greave','Left greave','Curtain','Shide','Tail')

    def __init__(self, rig, body, emission, who):
        ArmorCostume.__init__(self,rig,body,emission,who)
        # Its places along the rail, down the boards and out of the face.
        self.door = door_leaf(V(),X,Y,Z)
        self.leaf_shape = np.array([tuple(p) for p in self.door.vertices])
        # Boards and hanging cloth show their broad side, which lies on the edge between light and shade. Let the light have it, or they blotch.
        for name in ('visor','plank','plank_dark','plank_lit','mid','cloth'):
            tree = self.materials[self.paint[name]].node_tree
            next(n for n in tree.nodes if n.type=='VALTORGB').color_ramp.elements[1].position = .3

    def mesh(self, name, parent, vertices, faces, colors, line):
        """As Costume.mesh, but light: only the paints it shows, and its ink is worked out for the picture alone. The boots keep theirs: measure() reads it."""
        new = name not in self.parts
        ob = super().mesh(name,parent,vertices,faces,colors,line)
        if new:
            data = ob.data
            paint = np.empty(len(data.polygons),np.int32)
            data.polygons.foreach_get('material_index',paint)
            used, paint = np.unique(paint,return_inverse=True)
            kept = [data.materials[int(i)] for i in used]+[data.materials[-1]]
            data.materials.clear()
            for material in kept:
                data.materials.append(material)
            data.polygons.foreach_set('material_index',paint.astype(np.int32))
            for modifier in ob.modifiers:
                modifier.show_viewport = name.endswith('boot')
        return ob

    def articulated(self, name, parent, solid, line=.6):
        new = name not in self.parts
        ob = ArmorCostume.articulated(self,name,parent,solid,line)
        if new and not name.startswith(self.CREASED):
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
        return ob

    def lying(self):
        """How far over onto its back it is, 0 to 1."""
        spine = self.frame('Spine2')
        over = min(1,max(0,(.7-(spine@Z).z)/.5))*min(1,max(0,-(spine@Y).z*2))
        return over*over*(3-2*over)

    def measure(self):
        """Lying down, it rests on whatever is lowest: the roof on its head, a door leaf, a fist."""
        # On its back the roof is pushed forward over its brow, so that the head can lie down.
        spine, over = self.frame('Spine2'), self.lying()
        roof = self.parts['crest']
        if not hasattr(self,'roof_rest'):
            self.roof_rest = roof.rotation_quaternion.copy(), roof.location.copy()
        turn, at = self.roof_rest
        if over!=getattr(self,'pushed',0):
            push = Quaternion(X,radians(24*over))
            hinge = self.skull+V((0,-7,14.5))
            roof.rotation_quaternion = turn@push
            roof.location = at+turn@(hinge-push@hinge)*.1
            bpy.context.view_layer.update()
            self.pushed = over
        sole, body, calves = super().measure()
        if (self.frame('Spine2')@Z).z<.75:
            low = min((roof.matrix_world@v.co).z for v in roof.data.vertices)*1000
            for side in SIDES:
                hinge, *ways = self.hang_leaf(side,*(self.position(side+n) for n in ('Arm','ForeArm')),self.grip(side))
                low = min(low,hinge.z+float((self.leaf_shape@np.array([w.z for w in ways])).min()))
            low = min(low,*(self.grip(side).z-3.6 for side in SIDES))
            body = min(body,(low-.6*self.ink)*.001)
        return sole, body, calves

    def sway(self, frame, rate, phase=0):
        """A wave of the cloth, about rate radians a source frame. In a loop it takes a whole number of turns, so it meets itself at the seam."""
        spec = self.clip
        if spec.get('loop') and not spec.get('pendulum'):
            period = spec.get('period',max(spec['frames'])-min(spec['frames'])+1)
            rate = tau*max(1,round(rate*period/tau))/period
        return sin(frame*rate+phase)

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = self.sway(frame,.21)+.4*self.sway(frame,.49)
        self.curtains(frame,travel,wind,speed,spin,draw)
        self.seals(frame,travel,wind,speed,spin,draw)
        self.tail_cloth(frame,travel,wind,speed,spin,draw)
        if not draw:
            return
        self.stack = self.sections()
        self.trunk()
        self.rope()
        for side in SIDES:
            self.ward_leg(side)
        self.staff_and_arms(frame)
        self.mantle()
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3 and not self.eyes.hide_render
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+pane(near,1.9,6.3,.4)))*.001

    def anchors(self):
        """Hands and elbows where they are drawn: the left arm goes to the staff, not to where the bones have it."""
        return {k+side[0]:self.elbows[side][i]*.001 for side in SIDES for k,i in (('elbow',1),('hand',2))}

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a chest like a chest of drawers.
        return [(a+hips@V((0,0,-3)),hips,8.4,7.0,7.0), (a.lerp(b,.75),low,8.2,6.8,6.8), (c,mid,8.7,7.5,7.0),
                (d,high,9.9,8.4,7.6), (d.lerp(neck,.5),high,10.0,7.8,7.6), (d.lerp(neck,.84),high,7.8,5.9,6.4),
                (neck+high@V((0,0,.6)),high,4.6,4.2,4.6)]

    def at(self, k, deg, lift=0):
        return self.round_trunk(self.stack,k,radians(deg),lift)

    def trunk(self):
        body, n = Solid(), 28
        body.loft([[self.at(k/2,360*j/n) for j in range(n)] for k in range(13)],lambda i,j: 'cloth')
        # Bound round and round, each turn a hand's breadth over the last.
        for number,(k,lean) in enumerate(((1.75,.16),(2.35,-.14),(2.95,.15))):
            rows = ((-.27,-.4),(-.25,.55),(0,.95),(.22,.6),(.24,-.4))
            body.loft([[self.at(k+h+lean*sin(tau*j/n),360*j/n,r) for h,r in rows] for j in range(n)],
                      lambda i,j,number=number: ('shadow','bind','bind_dark','shadow','shadow')[j],loop=True)
        self.articulated('Wrap','Spine1',body)
        neck, head, s = self.position('Neck'), self.position('Head'), self.frame('Spine2')
        collar = Solid()
        collar.cord([neck-s@Z*3,neck+s@Z*1.0,neck.lerp(head,.6),head+self.frame('Head')@Z*.6],[7.8,8.4,7.2,5],lambda i,j: ('mid','cloth','shadow')[i],n=18)
        self.articulated('Cowl','Neck',collar)

    def mantle(self):
        """A stiff square-cut mantle. It lies over whatever the arms lift."""
        neck, s = self.position('Neck'), self.frame('Spine2')
        cape, n = Solid(), 36
        def ring(z, w, front, back, hem=0):
            out = []
            for j in range(n):
                a = tau*j/n
                x, y = square(a,w,front,back,.6)
                out.append(neck+s@V((x,y,z-hem*(1 if j%6 in (2,3) else 0))))
            return out
        rings = [ring(2.6,6.6,5.6,6.6),ring(2.2,9.0,7.2,8.6),ring(.2,12.6,8.8,10),ring(-3.6,13.6,10.6,10.8),ring(-8.2,13.8,11.4,11.2),ring(-9.6,13.8,11.6,11.2,1.1),
                 ring(-9.4,12.6,10.4,10.2,1.1),ring(-3,12,8.6,9.4)]
        arms = [(self.elbows[side][0],self.elbows[side][1],5.2) for side in SIDES]
        for k,row in enumerate(rings):
            for i,p in enumerate(row):
                for a,b,r in arms:
                    ab = b-a
                    t = min(1,max(0,(p-a).dot(ab)/ab.length_squared))
                    way = p-(a+ab*t)
                    r = r if k<6 else r-1.1
                    if way.length<r and t>0:
                        row[i] = p = p+way.normalized()*(r-way.length)
                for hinge,along,down,face in self.leaves.values():
                    # Under the rail and the boards, never through them.
                    q = p-hinge
                    if abs(q.dot(along))<WIDE+3.4 and -2.5<q.dot(down)<LEAF and q.dot(face)>-2.6:
                        row[i] = p = p-face*(q.dot(face)+2.6)
        cape.loft(rings,lambda i,j: ('mid','lit','mid','mid','rim','deep','shadow','shadow')[i] if j%12 not in (0,) else ('mid','mid','cloth','cloth','rim','deep','shadow','shadow')[i])
        self.articulated('Mantle','Spine2',cape)

    # ---- the door leaves ----
    def hang_leaf(self, side, shoulder, elbow, hand, staff=()):
        """Where a leaf hangs: its hinge, and the ways along its rail, down its boards and out of its face.

        It is plumb while the body is upright, whichever way the chest leans, and turns its face a little ahead. An arm that lifts pushes it out, and so
        does the staff when it runs behind it (staff: points of it, or none).
        """
        s = self.frame('Spine2')
        out, up, ahead = s@X*(-1 if side=='Right' else 1), s@Z, s@-Y
        hang = (-up*.4-Z*.9*max(0,up.z)).normalized()
        normal = out*.93+ahead*(.36 if side=='Right' else .12)
        normal = (normal-hang*normal.dot(hang)).normalized()
        along = hang.cross(normal).normalized()
        if along.dot(ahead)<0:
            along = -along
        # The deck pushes it up past the shoulder of a body that lies on its back.
        hinge = shoulder+out*4.6+up*5.2+ahead*(3.6*self.lying())
        def needed(p, r):
            """How far out the leaf has to swing to pass outside a ball."""
            p = p-hinge
            d, n = p.dot(hang), p.dot(normal)
            far = (d*d+n*n)**.5
            if abs(p.dot(along))>WIDE+1 or d<=2.5 or d>LEAF+3 or far<r+.1:
                return None
            return atan2(n,d)+asin(r/far), n
        swing = .04
        for a,b,r in ((shoulder,elbow,4.9),(elbow,hand,4.4)):
            for i in range(17):
                found = needed(a.lerp(b,i/16),r)
                swing = max(swing,found[0] if found else 0)
        crossed = [f for f in (needed(p,2.3) for p in staff) if f]
        if crossed:
            # Behind the leaf it lifts it. Well in front of it, it leaves it alone, and there is no jump between the two.
            inside = min(1,max(0,(3.5-sum(n for _,n in crossed)/len(crossed))/4))
            swing = max(swing,inside*min(.6,max(f for f,_ in crossed)))
        swing = min(1.3,swing)
        return hinge, along, hang*cos(swing)+normal*sin(swing), normal*cos(swing)-hang*sin(swing)

    def put_leaf(self, side):
        """The leaf is one rigid piece, built once: from then on it is only laid where it hangs."""
        name, hung = side+' leaf', self.leaves[side]
        points = np.array(hung[0])+self.leaf_shape@np.array(hung[1:])
        if name not in self.parts:
            door = Solid()
            door.vertices, door.faces, door.colors = [V(p) for p in points], self.door.faces, self.door.colors
            self.articulated(name,side+'Arm',door)
        self.lay(name,side+'Arm',points)

    def lay(self, name, parent, points):
        """Put the vertices of a part where points (n x 3, world mm) says, in one go."""
        ob = self.parts[name]
        mat = self.rig.matrix_world @ self.bone(parent).matrix
        turn, base = np.array(mat.to_quaternion().to_matrix()), np.array(mat.translation)*1000
        ob.data.vertices.foreach_set('co',((points-base)@turn).astype(np.float32).ravel())
        ob.data.update()

    def surface(self, name, parent, vertices, faces, colors, line=0, clamp=True):
        """As Costume.surface, without a loop over the vertices."""
        if clamp:
            return super().surface(name,parent,vertices,faces,colors,line,clamp)
        self.mesh(name,parent,vertices,faces,colors,line)
        self.lay(name,parent,np.array([c for p in vertices for c in p]).reshape(-1,3))
        return self.parts[name]

    # ---- the rope and what hangs from it ----
    def belt_at(self, a, out=0., up=0.):
        """A place on the rope, a radians round from ahead."""
        hip, q = self.position('Hips'), self.frame('Hips')
        return hip+q@V(((9.9+out)*sin(a),-(8.7+out)*cos(a),1.2+up))

    def rope(self):
        """Three strands laid into one, as thick as a wrist, and tied ahead on the side that shows. It rides on the hips as it was first laid."""
        if 'Rope' in self.parts:
            return
        q, rope = self.frame('Hips'), Solid()
        count, turns = 108, 10
        paint = lambda i,j: 'rope_lit' if j in (1,2) else 'rope_dark' if j in (5,6) else 'rope'
        for k in range(3):
            path = []
            for i in range(count):
                a = tau*i/count
                t = tau*(turns*i/count+k/3)
                path.append(self.belt_at(a,1.25*cos(t),1.45*sin(t)))
            rope.cord(path,1.45,paint,n=8,loop=True)
        a = radians(-26)
        root, out, up = self.belt_at(a,1.6), q@radial(a), q@Z
        across = up.cross(out)
        for lean in (-1,1):
            axis = (up+across*lean*.75).normalized()
            wide = axis.cross(out).normalized()
            rope.cord([root+out*(1.3*cos(t)+.6)+wide*(2.9*sin(t))+axis*(.9*sin(2*t)) for t in (tau*i/20 for i in range(20))],1.3,paint,n=8,loop=True)
        self.articulated('Rope','Hips',rope)

    def thighs(self):
        """Points down both thighs from the hips, each with the radius of the trousers there."""
        hip, inv = self.position('Hips'), self.frame('Hips').inverted()
        size, out = self.who['limbs']['thigh'], []
        for side in SIDES:
            top, knee = self.position(side+'UpLeg'), self.position(side+'Leg')
            out += [(inv@(top.lerp(knee,i/8)-hip),size*(1.05-.1*i/8)) for i in range(3,9)]
        return out

    def hanging(self, a, length, links, thighs, drape=.12):
        """The way cloth falls from the rope at an angle round it: out over a thigh that is raised, then straight down."""
        q, out = self.frame('Hips'), radial(a)
        swing, edge = drape, ((9.9*out.x)**2+(8.7*out.y)**2)**.5
        for p,r in thighs:
            reach = p.x*out.x+p.y*out.y
            aside = abs(p.x*out.y-p.y*out.x)
            if reach<1 or aside>8.5:
                continue
            r = (max(0,r*r-(max(0,aside-3))**2))**.5
            swing = max(swing,min(1.6,atan2(reach+r+.5-edge,max(1.5,1.2-p.z))))
        tilt = (q@Z).z
        way = q@(out*sin(swing)-Z*cos(swing))
        fall = (-Z).lerp(way,.18 if tilt>.35 else 1).normalized()
        thigh = (self.position('RightLeg')-self.position('RightUpLeg')).length
        path = [self.belt_at(a,.4,-1.2)]
        for i in range(links):
            t = (i+.5)/links*length
            bend = min(1,max(0,(t-thigh*.75)/6)) if swing>.4 else 0
            path.append(path[-1]+way.lerp(fall,bend).normalized()*(length/links))
        return path

    def curtains(self, frame, travel, wind, speed, spin, draw):
        """Four square curtains, slit where the legs need it. Each hangs on three simulated cords."""
        legs = [(self.position(s+a)+travel,self.position(s+b)+travel,r) for s in SIDES for a,b,r in (('UpLeg','Leg',6.4),('Leg','Foot',5.0))]
        links, thighs = 6, self.thighs()
        self.cloth_at = {}
        for number,(middle,half,length) in enumerate(CURTAINS):
            cords = []
            for c in (-1,0,1):
                a = radians(middle+half*c)
                guide = [p+travel for p in self.hanging(a,length,links,thighs)]
                force = V((0,.05+.05*wind+.2*speed,-.06+.05*self.sway(frame,.23,number+c*.8)))
                cords.append(self.solve(f'Curtain {number} {c}',guide,force,.42,.66,legs,1.4,leash=5.5))
            self.cloth_at[number] = cords
            if not draw:
                continue
            columns = len(FOLDS)
            sheet = []
            for i in range(columns):
                u = 2*i/(columns-1)-1
                weights = (u*(u-1)/2,1-u*u,u*(u+1)/2)
                path = smooth([sum((cord[m]*w for cord,w in zip(cords,weights)),V())-travel for m in range(links+1)])
                sheet.append([sample(path,k/(len(path)-1)*WORN[number][i]) for k in range(len(path))])
            rows, outward = len(sheet[0]), self.frame('Hips')@radial(radians(middle))
            rings = []
            for i in range(columns):
                a, b = sheet[max(0,i-1)], sheet[min(columns-1,i+1)]
                outer, inner = [], []
                for j in range(rows):
                    m = min(rows-2,max(1,j))
                    n = (b[j]-a[j]).cross(sheet[i][m+1]-sheet[i][m-1])
                    n = n.normalized() if n.length>.01 else outward
                    if n.dot(outward)<0 and j<4 or n.dot(outer_way if j else n)<0:
                        n = -n
                    outer_way = n
                    fold = FOLDS[i]*min(1,j/6)
                    p = sheet[i][j]+n*fold
                    outer.append(p+n*.45)
                    inner.append(p-n*.35)
                rings.append([V((p.x,p.y,max(low,p.z))) for p,low in [(p,1.3) for p in outer]+[(p,.8) for p in inner[::-1]]])
            def tone(i, j):
                if j>=rows-1:
                    return 'deep' if j==rows-1 else 'shadow'
                if j==rows-3:
                    return 'rim'
                if i in (0,columns-2):
                    return 'deep'
                return 'cloth' if FOLDS[i]+FOLDS[i+1]<.1 else 'mid'
            cloth = Solid()
            cloth.loft(rings,tone)
            self.articulated(f'Curtain {number}','Hips',cloth)

    def seals(self, frame, travel, wind, speed, spin, draw):
        """Three shide: white paper folded in a zigzag, that says nobody passes."""
        paper = Solid()
        q = self.frame('Hips')
        for index,(number,u,long) in enumerate(((0,-.42,13.),(1,.86,14.5),(2,-.8,12.))):
            middle, half, length = CURTAINS[number]
            a = radians(middle+half*u)
            out = q@radial(a)
            # Each lies on its curtain, and only the wind lifts it off.
            weights = (u*(u-1)/2,1-u*u,u*(u+1)/2)
            cloth = [sum((cord[m]*w for cord,w in zip(self.cloth_at[number],weights)),V()) for m in range(7)]
            guide = []
            for i in range(5):
                k = (1.2+i/4*long)/length*6
                m = min(5,int(k))
                on, across = cloth[m+1]-cloth[m], self.cloth_at[number][2][m]-self.cloth_at[number][0][m]
                n = across.cross(on)
                n = n.normalized() if n.length>.01 else out
                n = -n if n.dot(out)<0 else n
                guide.append(cloth[m].lerp(cloth[m+1],k-m)+n*(1.9+.35*i))
            path = self.solve(f'Shide {index}',guide,V((0,.05+.07*wind+.1*speed,-.1+.03*self.sway(frame,.31,index*2))),.5,.55,(),1.2)
            if not draw:
                continue
            # Never behind the cloth.
            path = [p+out*max(0,1.2-(p-g).dot(out)-1.9-.35*i)-travel for i,(p,g) in enumerate(zip(path,guide))]
            way = q@V((cos(a),sin(a),0))
            strip = []
            for off,t in ((0,.02),(1.9,.24),(-.7,.27),(1.9,.5),(-.7,.53),(1.9,.76),(-.7,.79),(1.6,1)):
                u = t*4
                k = min(3,int(u))
                p = path[k].lerp(path[k+1],u-k)+way*(off-.6)
                strip.append([p+way*w+out*d for w,d in ((-1.9,0),(1.9,0),(1.9,.55),(-1.9,.55))])
            paper.loft(strip,lambda i,j: ('paper','paper','paper_shade' if i%2 else 'paper','paper_shade')[j])
        if draw:
            self.articulated('Shide','Hips',paper)

    def tail_cloth(self, frame, travel, wind, speed, spin, draw):
        """One long torn tail from the back of the rope. It drags behind like a train and is lifted by a run."""
        q = self.frame('Hips')
        back = q@Y
        level = V((back.x*.25,max(.4,back.y),0)).normalized()
        lying = 1-min(1,max(0,((q@Z).z-.1)/.4))
        root = self.belt_at(pi,-.6,.6)
        guide, links, length = [root+travel], 11, 58
        spread = min(1,.72+.28*max(0,root.z)/36)
        for k in range(1,links+1):
            t = k/links
            wave = self.sway(frame,.22,-5*t)
            aim = level*(.62+.85*t+.7*speed+.14*wave)+Z*(-1.05+.62*t+.45*speed+.12*wave+.25*spin)*(1-.5*lying)
            p = guide[-1]+aim.normalized()*(length*spread/links)
            p.z = max(p.z,travel.z+3+2*t)
            guide.append(p)
        legs = [(self.position(s+a)+travel,self.position(s+b)+travel,r) for s in SIDES for a,b,r in (('UpLeg','Leg',6.8),('Leg','Foot',5.4))]
        chain = self.solve('Tail',guide,V((0,.16+.06*wind+.24*speed,-.12)),.27,.72,legs,2.6,leash=26)
        if not draw:
            return
        # A lunge that stops dead drives it into the hips, where it would crumple into shards. The more it is folded anywhere, the nearer it is drawn to the way
        # it hangs, and its folds are drawn out.
        reach = lambda path: [(b-a).length for a,b in zip(path,path[2:])]
        folded = 1-sum(min(1,a/max(1,b)) for a,b in zip(reach(chain),reach(guide)))/(links-1)
        out = min(1,max(0,(folded-.03)/.15))
        chain = [p.lerp(g,.92*out) for p,g in zip(chain,guide)]
        for _ in range(3):
            chain = [chain[0],*(b.lerp((a+c)/2,.6*out) for a,b,c in zip(chain,chain[1:],chain[2:])),chain[-1]]
        # A bend runs along it, the deeper the faster it is drawn, and it never stands out like a board.
        deep = 1.1+3.4*min(1,speed)
        path = []
        for i,p in enumerate(chain):
            t = i/links
            path.append(p-travel+Z*(deep*t*self.sway(frame,.27,-6.4*t)))
        path = smooth(path)
        # Close to the deck it lies down on its broad side.
        low = min(1,max(0,(root.z-12)/20))
        across = V((1,.62,.55*low))
        tail = torn_cloth(path,across,(5.6,8.6),(.86,.93,.7,1,.95,.62,.88,.8,.97),('cloth','mid','lit','rim'))
        under = torn_cloth([p+V((1.7,-.6,-1.3))*(.55+.45*i/len(path)) for i,p in enumerate(path)],across,(4.4,5.6),(.5,.74,.6,.82,.56),('deep','deep','rim','bright'))
        for name,cloth,sole in (('Tail long',tail,1.1),('Tail under',under,.7)):
            for p in cloth.vertices:
                if p.z<4:
                    # Pressed together on the boards, but each fold stays on the one below it.
                    p.y += .4*(4-p.z)
                    p.z = sole+(4-sole)*exp((p.z-4)/(4-sole))
            self.articulated(name,'Hips',cloth)

    # ---- limbs ----
    def ward_leg(self, side):
        """Wide dark trousers tied under the knee, then a greave of upright splints."""
        knee, ankle = self.position(side+'Leg'), self.position(side+'Foot')
        self.articulated(side+' hakama',side+'UpLeg',self.trousers_volume(side))
        size, length = self.who['limbs']['shin'], (ankle-knee).length
        u, v = axes(ankle-knee,self.frame(side+'Leg')@X)
        shin = Solid()
        shin.profile(knee,u,v,[(length*t,size*w,size*w*1.1) for t,w in
                     ((-.1,.6),(.0,1.0),(.1,1.1),(.14,1.1),(.16,1.2),(.24,1.2),(.26,1.04),(.62,.92),(.64,1.02),(.72,1.02),(.74,.9),(.95,.88),(1.06,.7))],
                     lambda i,j: ('cloth','mid','shadow','iron_lit','iron','iron_lit','plank' if j%2==0 else 'plank_dark','iron_lit','iron','iron_lit','plank' if j%2==0 else 'plank_dark','cloth')[i],bevel=.62)
        self.articulated(side+' greave',side+'Leg',shin)

    def staff_and_arms(self, frame):
        """The staff in both hands, each arm bent to where its hand has to be. As Kuroe's, but the left hand may also take it behind the right one."""
        held = self.held[0]
        blade, slide = V(), 0
        if held.at=='hand':
            blade, slide = self.level(held,self.at_frame('slide',0,frame))
            unit = self.rig.matrix_world.to_scale().x
            hand = (self.rig.matrix_world@self.bone('RightHand').matrix).to_quaternion()
            if not hasattr(held,'home'):
                held.home = held.rest.copy()
            held.rest = held.home+hand.inverted()@(blade*(slide/1000/unit))
        self.shaft = blade, slide
        right = self.grip('Right')
        both = held.at=='hand' and self.at_frame('hands','both',frame)=='both'
        self.elbows, self.leaves = {}, {}
        staff = [right+blade*(slide+BUTT+(TIP-BUTT)*i/48) for i in range(49)] if held.at=='hand' else ()
        for side in SIDES:
            shoulder, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
            wrist = self.position(side+'Hand')
            hand, haft = self.grip(side), None
            upper, lower = (elbow-shoulder).length, (hand-elbow).length
            if side=='Right':
                haft = blade if held.at=='hand' else None
            elif both:
                near, far = held.spec['hold']
                reach = (upper+lower)*.985
                want = (hand-right).dot(blade)
                spots = [near+(far-near)*i/24 for i in range(25)]
                spots = [d for d in spots if d<TIP+slide-7]+[-d for d in spots if -d>BUTT+slide+6]
                spots = [d for d in spots if (right+blade*d-shoulder).length<=reach]
                spot = min(spots,key=lambda d:abs(d-want)+(6 if d<0<want else 0),default=None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            elbow = self.bent(shoulder,elbow,hand,upper,lower)
            self.elbows[side] = shoulder, elbow, hand
            self.sleeve(side,shoulder,elbow,hand)
            self.glove(side,elbow,hand,haft)
            self.leaves[side] = self.hang_leaf(side,shoulder,elbow,hand,staff)
            self.put_leaf(side)

    def sleeve(self, side, shoulder, elbow, hand):
        limbs = self.who['limbs']
        upper, fore = Solid(), Solid()
        u, v = axes(elbow-shoulder,self.frame(side+'Arm')@Y)
        w, long = limbs['sleeve'], (elbow-shoulder).length
        upper.profile(shoulder,u,v,[(long*t,r*w,r*w) for t,r in ((-.3,.6),(-.08,1.0),(.3,1.08),(.55,1.0),(.58,1.1),(.7,1.08),(.73,.98),(1.0,.9),(1.18,.6))],
                      ['cloth','mid','cloth','shadow','rim','shadow','cloth','shadow'])
        self.articulated(side+' sleeve',side+'Arm',upper)
        u, v = axes(hand-elbow,self.frame(side+'ForeArm')@Y)
        w, long = limbs['forearm'], (hand-elbow).length
        fore.profile(elbow,u,v,[(long*t,r*w,r*w) for t,r in ((-.14,.6),(.02,.98),(.12,1.02),(.14,1.2),(.24,1.2),(.26,1.08),(.6,.98),(.62,1.1),(.72,1.08),(.74,.9),(.84,.86),(.92,.6))],
                     lambda i,j: ('cloth','shadow','iron_lit','iron','iron_lit','plank' if j%2==0 else 'plank_dark','iron_lit','iron','iron_lit','bind','bind_dark')[i],bevel=.62)
        self.articulated(side+' bracer',side+'ForeArm',fore)

    def glove(self, side, elbow, hand, haft):
        """A broad wrapped hand, shut round the staff or into a fist."""
        fore = (hand-elbow).normalized()
        solid = Solid()
        if haft is None:
            if side=='Left' and self.clip.get('palm'):
                self.palm(side,hand,fore)
                return
            back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
            back = back-fore*back.dot(fore)
            back = back.normalized() if back.length>.1 else fore.orthogonal().normalized()
            thumb = fore.cross(back)*(1 if side=='Left' else -1)
            solid.vertices = [hand+(fore*(p.x+.2)+back*p.y+thumb*p.z)*.86 for p in self.knuckles.vertices]
            solid.faces, solid.colors = self.knuckles.faces, ['bind' if c!='dark' else 'bind_dark' for c in self.knuckles.colors]
            name = ' fist'
        else:
            u, v = axes(haft,fore)
            solid.cord([hand-fore*3.4,hand-fore*1.2],[1.9,2.3],'skin_dark',n=12)
            for i in range(4):
                h = -2.7+i*1.7
                solid.cord([hand+haft*h+u*(cos(tau*k/14)*2.25)+v*(sin(tau*k/14)*2.15) for k in range(14)],.98,'bind' if i%3 else 'bind_dark',n=8,loop=True)
            solid.cord([hand+haft*3-fore*1.8,hand+haft*3.6+u*.5,hand+haft*3.2+u*2.1+v*1.1],[.95,1.05,.7],'bind',n=8)
            name = ' grip'
        self.show_hand(side,name,solid)
