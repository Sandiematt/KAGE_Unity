"""Corrupted Rem's ivory shawl in his three phases, and the gold clasp, whole and broken. Needs Blender."""
import numpy as np
from characters.corrupted_rem_cut import catmull, join
from characters import corrupted_rem_shawl_clasp as clasp
from characters import corrupted_rem_shawl_shapes as S
from characters.corrupted_rem_shawl_ribbons import ribbons
from characters.corrupted_rem_shawl_cloth import Cloth, curve, cut, over, tips

CHEST = 'Spine2'
# ---- the cowl: three rolls round the neck, one under the other, each from the clasp over his left shoulder, behind him and over his right shoulder back to the clasp ---------------------------
# share of the way round; the rim of the collar; the foot of the upper, the middle and the lower roll
RINGS = [
    (0,   (-2.,-7.6,68.7),  (-1.8,-8.,68.3),  (-1.8,-7.9,67.6),(-1.6,-7.8,66.9)),
    (.1,  (.9,-7.,70.2),    (1.,-7.7,68.7),   (1.9,-7.8,67.5), (2.7,-7.6,66.4)),
    (.22, (3.9,-4.6,71.6),  (4.1,-5.6,70.),   (5.5,-5.6,69.),  (5.4,-6.,67.8)),
    (.33, (5.6,-.8,72.),    (5.7,-.9,70.5),   (6.7,-.9,69.8),  (7.,-.9,68.9)),
    (.45, (4.7,3.6,72.3),   (5.,4.2,71.3),    (5.8,4.9,70.1),  (5.9,5.5,68.3)),
    (.56, (1.5,5.5,73.),    (1.6,6.5,70.6),   (2.2,7.2,69.5),  (1.7,8.2,65.7)),
    (.68, (-3.,5.3,73.5),   (-3.2,6.4,70.5),  (-3.9,7.1,69.6), (-3.8,6.6,69.2)),
    (.78, (-5.6,2.8,73.2),  (-6.3,3.,71.7),   (-7.6,3.6,70.7), (-9.7,4.3,69.)),
    (.87, (-5.,-1.6,72.9),  (-6.3,-2.,71.5),  (-7.6,-2.3,71.),(-10.1,-2.1,69.)),
    (.94, (-2.4,-4.6,71.7), (-4.3,-5.6,70.6), (-5.6,-5.9,70.1),(-7.2,-6.2,69.1)),
    (1,   (1.1,-6.3,70.),   (-2.6,-7.3,69.3), (-3.2,-7.4,69.),(-3.6,-7.4,68.4)),
]
BELLY = (.35,.5,.6)            # mm a roll stands out between its edges
SET, NAPE = 10., np.array([0,3.5,69.5])         # degrees the cowl stands up in front, turned about the nape: RINGS, CLASP and the upper ends of CAPE and STRIPS are given without it
ROLL = (40.,6.)                 # mm of the flat piece a roll is cut from: along it, and from the inside of its crest over it to the foot

# ---- the cape: cords from under the cowl out to his right, as they lie when he stands with his arms down --------------------------------------------------------------------------------------
CAPE = [
    (0,(-3.5,-6.7,66.4),(-4.6,-6.8,64),(-5.9,-6.5,61),(-7.,-5.6,57.8),(-7.8,-4.1,54.5),(-8.1,-2.5,51.2),(-8.3,-1.4,47.8),(-8.4,-.8,44.4)),
    (.1,(-3.8,-6.8,66.9),(-5.6,-6.9,65.2),(-8.,-6.2,63),(-9.8,-4.8,60.4),(-10.2,-3.,57.2),(-9.8,-.8,54),(-9.6,.8,50.6),(-9.6,1.6,47.2)),
    (.15,(-3.9,-6.8,67.1),(-5.8,-6.8,65.6),(-8.7,-5.9,63.4),(-11.5,-4.2,60.9),(-13.7,-2.4,57.8),(-15.1,-.4,54.6),(-15.9,1.2,51),(-16.4,2.4,47.4)),
    (.2,(-4,-6.7,67.4),(-6,-6.5,66),(-9.2,-5.2,63.6),(-12,-3.2,61),(-14.6,-.4,58.2),(-16.6,2.6,55),(-17.9,5,51.3),(-18.6,6.6,47.6)),
    (.35,(-4.6,-6.1,68.1),(-7.5,-5.3,67.1),(-10.3,-3.6,66),(-12.5,-1.,63.8),(-14.7,1.8,61.4),(-16.8,4.2,58.8),(-18.3,6,56),(-19.2,7.4,52.6)),
    (.5,(-6.2,-.3,69.8),(-9.1,.4,68.8),(-12.0,1.2,67.3),(-13.2,2.2,64.7),(-16.7,4.2,61.8),(-19.5,6.3,58.8),(-21.2,7.9,55.3),(-21.8,9,51.8)),
    (.65,(-5.6,3.4,69.6),(-8.5,4.7,68.2),(-11.4,6.4,66.4),(-13,7.4,63.3),(-14.8,8.3,60),(-16.5,9,56.6),(-17.7,9.4,52.9),(-18.5,9.6,49.2)),
    (.8,(-2.7,6.2,69.4),(-5.3,7.3,67.4),(-7.8,8.4,65),(-9.8,8.8,62),(-11.3,9.2,58.7),(-12.4,9.4,55.2),(-13.2,9.4,51.6),(-13.8,9.4,48)),
    (.92,(1.4,6.8,69.4),(-.6,8.,66.4),(-2.6,8.4,63.3),(-4.6,8.7,60.4),(-6.2,8.8,57.4),(-7.4,8.8,54.2),(-8.2,8.7,50.8),(-8.8,8.5,47.4)),
    (1,(5.1,4.8,69.),(4.7,6.2,65.9),(3.8,7.2,62.8),(2.8,7.6,59.6),(1.8,7.8,56.4),(1,7.8,53.2),(.4,7.8,50),(0,7.8,46.8)),
]
# phase 2: the same cape, flung wider over the arm as long as no wind carries it
FLUNG = {
    .35: ((-4.6,-6.1,68.1),(-7.5,-5.3,67.1),(-10.6,-3.6,65.6),(-13.2,-1.2,63.6),(-15.9,1.2,61.6),(-18.3,3.4,59),(-19.8,5,55.8),(-20.6,6.2,52.4)),
    .5: ((-6.2,-.3,69.8),(-9.1,.4,68.8),(-12.,1.2,67.2),(-14.2,2.2,64.9),(-17.4,3.6,63.9),(-20.6,5,61.7),(-22.6,6.2,58.8),(-23.4,7,55.4)),
}
# ---- the torn strips under the clasp: cords on his chest, each from top to bottom -------------------------------------------------------------------------------------------------------------
STRIPS = [((-5.4,-6.9,66.8),(-6.9,-6.9,62.8),(-8.5,-6.1,59),(-10.2,-5.2,55.)), ((-3.2,-7.4,66.8),(-3.9,-7.5,62.8),(-5.3,-7.4,59),(-6.8,-7.,55.)),
          ((-2.,-7.5,66.8),(-2.2,-7.6,62.8),(-2.9,-7.7,59),(-3.5,-7.7,55.)), ((1.8,-7.4,66.8),(1.4,-7.5,62.8),(.3,-7.6,59),(-.8,-7.7,55.))]
# the gold: the middle of the ring, the way it looks, its turn and its size; on the cowl, and broken on his bare right clavicle
CLASP = {1: ((-2.9,-8.6,67.9),(-.42,-.88,.2),0,1.), 2: ((-2.9,-8.6,67.9),(-.42,-.88,.2),0,1.), 3: ((-5.1,-4.8,70.9),(-.42,-.82,.38),-14,.88)}
SIZE = (32.,30.)                # mm of the flat cape: across the cords, and down them
CORDS, KNOTS = 14, 11
LIFT = [(0,.1),(.15,.3),(.3,.5),(.45,.8),(.6,1.1),(.72,.95),(.84,.6),(.94,.3),(1,.15)]           # how much of the wind each cord takes


def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)


def raised(points, way=False):
    """Points of the cowl (or directions) brought up in front, so that its rim is close under his jaw though his chest leans a little when he stands."""
    c, s = np.cos(np.radians(SET)), np.sin(np.radians(SET))
    p = np.asarray(points,float)-(0 if way else NAPE)
    return np.stack([p[...,0],p[...,1]*c+p[...,2]*s,p[...,2]*c-p[...,1]*s],-1)+(0 if way else NAPE)


def drawn_cords(flung=False):
    """The cords of CAPE (or with FLUNG in it), evenly across and with KNOTS points evenly down each: (CORDS, KNOTS, 3)."""
    keys = np.array([[k[0],*np.ravel(FLUNG[k[0]] if flung and k[0] in FLUNG else k[1:])] for k in CAPE])
    rows = curve(keys,np.linspace(0,1,CORDS)).reshape(CORDS,-1,3)
    out = []
    for row in rows:
        fine = catmull(np.linspace(0,1,60),len(row))@row
        fine = np.concatenate([fine,fine[-1:]+(fine[-1]-fine[-4])/np.linalg.norm(fine[-1]-fine[-4])*np.linspace(.5,20,40)[:,None]])
        along = np.r_[0,np.cumsum(np.linalg.norm(np.diff(fine,axis=0),axis=1))]
        out.append(np.stack([np.interp(np.linspace(0,SIZE[1],KNOTS),along,fine[:,k]) for k in range(3)],1))
    out = np.array(out)
    return out+(raised(out[:,:1])-out[:,:1])*np.linspace(1,0,KNOTS)[None,:,None]**2


def rolled(flat, k):
    """The flat strip of roll k laid round him: from under the edge above it (or from inside the collar) over its belly to its foot, tucked in."""
    at = curve([(r[0],*r[k+1],*r[k+2]) for r in RINGS],flat[:,0]/ROLL[0])
    top, foot = at[:,:3], at[:,3:]
    away = (top+foot)/2-np.array([0,.6,0.])
    away[:,2] = 0
    away = unit(away)
    up = np.array([0,0,1.])
    first = [top-away*1.9-up*2.8,top-away*.9-up*.3,top+away*.05] if not k else [top-away*1.1+up*.3,top-away*1.+up*.1,top-away*.85-up*.1]
    out = .5 if k<2 else .5+.9*np.clip((foot[:,1:2]-3)/2.5,0,1)*np.clip((foot[:,:1]+7)/2.5,0,1)                     # behind him the lowest one stands clear of the cape
    knots = np.stack([*first,top*.42+foot*.58+away*(BELLY[k]+(out-.5)*.7),foot+away*out,foot-away*1.1-up*.15],1)
    return raised(np.einsum('pk,pkc->pc',catmull(flat[:,1]/ROLL[1],6),knots))


class Kit:
    def __init__(self, rem):
        self.rem = rem
        self.gold()
        self.torn = ribbons(self) if rem.phase==3 else ()
        if rem.phase==3:
            return
        self.cowl()
        self.strips()
        self.still, self.blown = drawn_cords(rem.phase==2), drawn_cords()
        edge, holes, drawn = S.CAPES[rem.phase]
        flat, faces, paints = cut(edge,holes,drawn,.8,'tatter')
        self.cape = Cloth(rem,'cape',flat,faces,paints,thin=tips(edge,flat))

    def cowl(self):
        self.rolls = []
        for k in range(3):
            drawn = [(p,[(a*ROLL[0],b) for a,b in r]) for p,r in S.ROLLS[self.rem.phase][k]]
            flat, faces, paints = cut([(0,0),(ROLL[0],0),(ROLL[0],ROLL[1]),(0,ROLL[1])],(),drawn,.5)
            points = rolled(flat,k)
            self.rolls.append((Cloth(self.rem,f'roll {k}',flat,faces[:,::-1],paints,lambda p: 'line' if p=='line' else 'linen_fold',.25),points,self.held(points)))

    def strips(self):
        """Two torn ends of the knot hang under the clasp, and a flap beside them."""
        grid = np.array(STRIPS)
        def flat(ring):
            out = []
            for x,z in ring:
                v = np.clip((grid[0,0,2]-z)/(grid[0,0,2]-grid[0,-1,2]),0,1)
                line = (catmull([v],4)@grid)[:,0,0]
                out.append((np.interp(x,line,np.arange(4)/3)*6,v*12))
            return out
        self.hanging = []
        for k,(edge,drawn) in enumerate(S.STRIPS[self.rem.phase]):
            f, faces, paints = cut(flat(edge),(),[(p,flat(r)) for p,r in drawn],.6)
            self.hanging.append(Cloth(self.rem,f'strip {k}',f,faces[:,::-1],paints,'linen_fold',.25,line=.2,thin=tips(flat(edge),f)))

    def gold(self):
        rem = self.rem
        ring, loose, notches = clasp.broken() if rem.phase==3 else clasp.whole()
        middle, facing, turn, size = CLASP[rem.phase]
        if rem.phase<3:
            middle, facing = raised(middle), raised(facing,True)
        place = lambda p: clasp.stood(p,middle,facing,turn,size)
        self.clasp = []
        for name,pieces,line,outer in (('clasp bed',[clasp.bed(rem.phase)],0,0),('clasp ring',ring,.26,.6),('clasp drop',loose,.26,.6),('clasp notches',notches,0,0)):
            points, faces, paints = join(*pieces)
            points = place(points)
            self.clasp.append((rem.part(name,points,faces,paints,None,line=line,outer=outer,smooth=0),points))

    def held(self, points):
        """The cowl hangs on his chest; a little of it goes with the neck, and over the right shoulder with the arm."""
        rem = self.rem
        w = np.zeros((len(points),len(rem.bones)))
        arm = .35*np.clip((-points[:,0]-5.5)/4,0,1)
        neck = .25*np.clip((points[:,2]-70.5)/2.5,0,1)*(1-arm)
        w[:,rem.index['RightArm']], w[:,rem.index['Neck']], w[:,rem.index[CHEST]] = arm, neck, 1-arm-neck
        return w

    # ---- the cape in a drawing --------------------------------------------------------------------------------------
    def guides(self):
        """Where the cords would lie in this drawing by themselves: as they are drawn, turned with his chest, falling to the real ground and carried by the wind."""
        r = self.rem
        chest, turn = r.turned(CHEST), self.yaw()
        windy = np.clip((r.wind-.3)/.15+r.speed,0,1)
        hung = self.still*(1-windy)+self.blown*windy
        root = r.put(CHEST,hung[:,0])
        steps = np.diff(hung,axis=1)
        length = np.linalg.norm(steps,axis=2,keepdims=True)
        t = np.linspace(0,1,KNOTS-1)[None,:,None]
        way = unit(unit(steps@chest.T)*(1-t)**1.5+unit(steps@turn.T)*(1-(1-t)**1.5))
        gust = max(0,r.wind-.27)*6.5+r.speed*1.5
        gust = min(gust,1+(gust-1)*.15)*curve(LIFT,np.linspace(0,1,CORDS))[:,:,None]
        way = unit(way+np.array([0,1.,.25])*gust*np.clip(t*1.6-.1,0,1)+np.array([0,0,.55])*np.minimum(gust,1)*np.cos(2*np.pi*(t*1.15-.02)))
        return np.concatenate([root[:,None],root[:,None]+np.cumsum(way*length,1)],1)

    def yaw(self):
        """The way his chest looks, upright: a turn about the plumb line."""
        ahead = self.rem.turned(CHEST)@np.array([0,-1.,0])
        a = np.arctan2(ahead[0],-ahead[1])
        c, s = np.cos(a), np.sin(a)
        return np.array([[c,-s,0],[s,c,0],[0,0,1]])

    def bodies(self):
        r = self.rem
        arm, elbow, hand = (r.joint('Right'+n) for n in ('Arm','ForeArm','Hand'))
        along = unit(elbow-arm)
        put = lambda *p: r.put(CHEST,np.array(p,float))
        return [(arm-along*1.,arm+along*1.5,4.2),(arm,elbow,3.6),(elbow,hand,3.2),(put(-2.1,-1.1,55),put(-2.1,-1.1,65),6.4),(put(2.1,-1.1,55),put(2.1,-1.1,65),6.4),(put(-3,-.4,64),put(0,0,67.5),5.2)]

    def clear(self, points, room=.35):
        """No cloth inside his right arm: what is there lies on it."""
        r = self.rem
        for a,b,thick in ((r.joint('RightArm'),r.joint('RightForeArm'),3.1),(r.joint('RightForeArm'),r.joint('RightHand'),2.7)):
            along = b-a
            t = np.clip((points-a)@along/(along@along),0,1)
            out = points-a-t[:,None]*along
            far = np.linalg.norm(out,axis=1)
            points = points+out/np.maximum(far,1e-6)[:,None]*np.maximum(thick+room-far,0)[:,None]
        return points

    def move(self, draw):
        r = self.rem
        for thing in self.torn:
            thing.move(draw)
        if draw:
            for piece,points in self.clasp:
                piece.lay(r.put(CHEST,points))
        if self.torn:
            return
        guide, bodies, force = self.guides(), self.bodies(), r.breeze(.6)
        cords = np.array([r.hang(f'cape {k}',g,force,.3,.62,bodies) for k,g in enumerate(guide)])
        ends = []
        for k,c in enumerate(STRIPS):
            c = np.array(c)
            c += (raised(c[:1])-c[:1])*np.linspace(1,0,4)[:,None]
            guide = r.put(CHEST,catmull(np.linspace(0,1,6),4)@c)
            ends.append(r.hang(f'strip {k}',guide,r.breeze(.25),.34,.6,bodies[3:]))
        if not draw:
            return
        self.cape.lay(self.clear(over(self.cape.flat,cords,SIZE)))
        out = self.yaw()@np.array([0,-1.,0])
        for cloth,far in zip(self.hanging,(.4,2.,1.2)):
            cloth.lay(over(cloth.flat,ends,(6,12))+out*far)
        for cloth,points,weights in self.rolls:
            cloth.lay(r.skin(points,weights))
