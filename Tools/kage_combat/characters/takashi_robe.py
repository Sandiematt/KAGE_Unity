"""What Takashi wears under the cloak: the kosode with its gold lapel, its wide sleeves, the gloves, the obi with the braided knot and its tassels, the pleated hakama, the bound shins
and the sandals. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

The hakama is one bell and not two legs: simulated cords hang all round him from the obi to mid-shin, every one of the same length, so the hem is lowest in the middle and rises where
his feet stand wide. The knife pleats are folded into the sheet that lies on those cords: each has a pressed edge toward the front, lies over the next one, and leaves a strip of shadow
where it goes under. Its drawing (takashi_robe_hakama.png) is made by takashi_robe_cloth.py. A dark second skin inside it closes it below, and the legs stand in that.
"""
from math import acos, atan2, cos, degrees, exp, hypot, pi, radians, sin, tau
import bpy
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from parts import radial
from wardrobe import SIDES, axes
from characters.kuroe_parts import keyed
from characters.raikon_parts import RaikonCostume, Shape, catmull, shine
from characters.shizune_parts import HAND, INNER, Screen, ShizuneCostume
from characters.soma_parts import over, rounded

HUNG = .98                      # the height on his trunk the hakama hangs from, under the obi
OBI = 1.08, 2.05                # the obi, from and to
LONG = 39.                      # mm of hakama from the obi to the hem
HEM = 3.2                       # and how near the hem comes to the deck
CORDS, LINKS, ROWS = 24, 6, 26
CORD = .17                      # where on the obi the gold cord goes round, 0 its lower edge to 1 its upper one
SEAM = 5.                       # degrees on each side of the middle of his front (and back) that the deep middle fold takes
FRONT, PANEL, BACK = 4, (90.,148.), 1       # on each side of him: pleats before, the broad plain panel over the thigh that has the crest, from and to, and pleats behind
# Across one pleat, from its pressed edge to where it goes under the next one: where, how far it stands out (0 to 1), how light it is.
PLEAT = [(-.07,.10,-1.), (-.085,.92,.55), (-.04,1.,.72), (.015,.98,.70), (.03,.97,.12), (.10,.92,.09), (.18,.87,.06), (.27,.80,.05), (.36,.72,.03), (.45,.64,.02), (.55,.56,.01), (.66,.48,.0), (.74,.42,-.02), (.75,.38,-.48), (.825,.20,-.52), (.835,.10,-1.), (.88,.02,-1.), (.93,.0,-1.)]
PLAIN = [(-.03,.10,-1.), (-.035,.92,.45), (-.01,1.,.30), (.02,1.,.12), (.2,.95,.06), (.4,.9,.04), (.6,.84,.04), (.80,.70,.02), (.90,.5,-.3), (.91,.2,-1.), (.98,.0,-1.)]
KNOT = -3.                      # degrees from his front at which the knot is tied
TWIST = 27.                     # most degrees the hakama and the knot are turned toward us where he stands half turned, as the owner's picture has them. None from the front, side or back
GLOVE = dict(grip=1.1/HAND,fist=1.45,loose=1.28,palm=1.2)     # his hands against Soma's: large
ARM_ROOM = 9.                   # mm of depth the far arm has between his clothes and the sword
WRAP = 98.                      # the smooth front of the kosode's skirt reaches this far round his right side


def waraji():
    """A flat straw sandal with a gold edge under a dark split-toed sock. The cord comes up between the toes and parts over the instep. The origin is his ankle, the deck at -5.5."""
    shoe = Shape()
    n = 72
    def ring(z, wide, ahead, behind, square=2.3, off=0.):
        out = []
        for j in range(n):
            a = tau*j/n
            s, c = sin(a), cos(a)
            k = (abs(s)**square+abs(c)**square)**(-1/square)
            out.append(V((off+wide*(1+.10*max(0,c)-.06*max(0,-c))*s*k,-(ahead if c>0 else behind)*c*k,z)))
        return out
    straw = lambda q: np.tile(np.where(np.arange(n)%5==0,-.8,.08),len(q)//n)
    shoe.toned(lambda: shoe.loft([ring(-5.5,3.05,8.9,3.9),ring(-5.36,3.2,9.1,4.05),ring(-4.85,3.2,9.1,4.05),ring(-4.80,3.05,8.95,3.9)],lambda i,j: 'strap'),straw)
    shoe.toned(lambda: shoe.loft([ring(-4.95,3.2,9.1,4.05),ring(-4.85,3.34,9.24,4.2),ring(-4.45,3.34,9.24,4.2),ring(-4.32,3.16,9.05,4.0)],lambda i,j: 'gold'),straw)
    # The sock: the foot with its instep and heel, and before it two rounded toes with the cord between them.
    light = lambda q: np.clip(.22*(q[:,2]+2.9)-.12,-1,.5)
    shoe.toned(lambda: shoe.loft([ring(-4.5,2.45,5.7,3.0),ring(-4.0,2.72,6.1,3.25),ring(-3.1,2.75,5.9,3.35),ring(-2.0,2.55,4.9,3.2),ring(-.8,2.35,3.75,2.95),ring(.5,2.15,2.85,2.55),ring(1.5,1.95,2.3,2.15),ring(2.0,1.2,1.4,1.4)],
                                 lambda i,j: 'sock'),light)
    shine_ = lambda q: np.clip(.55*(q[:,2]+3.2),-.9,.8)
    for x,wide,long in ((-1.42,1.36,8.35),(1.46,1.34,8.1)):
        rows = []
        for t in np.linspace(0,1,9):
            k = (1-max(0,(t-.45)/.55)**2.4)**.5 if t<1 else .05
            high = (1.5-.40*t)*max(.05,k)
            c = V((x*(.80+.20*min(1,t*2)),-(3.4+(long-3.4)*t),-4.45+high*.92))
            rows.append([c+V((wide*k*sin(a),0,high*cos(a))) for a in (tau*j/16 for j in range(16))])
        shoe.toned(lambda: shoe.loft(rows,lambda i,j: 'sock'),shine_)
    for side in (-1,1):
        cord = smooth(smooth([V((.0*side,-7.0,-3.0)),V((.55*side,-6.5,-2.2)),V((1.55*side,-5.6,-1.5)),V((2.55*side,-4.2,-2.0)),V((3.05*side,-2.5,-4.2))]))
        shoe.toned(lambda: shoe.cord(cord,.36,'gold',n=8),lambda q: np.clip(.22*(q[:,2]+2.6),-.5,.25))
    # It goes on behind the instep: from the sole up round the heel to the ankle.
    for side in (-1,1):
        shoe.toned(lambda: shoe.cord(smooth([V((3.0*side,-.2,-4.3)),V((2.85*side,.9,-2.9)),V((2.35*side,1.9,-1.2)),V((1.4*side,2.6,-.1))]),.34,'strap',n=7),.1)
    # Two turns of it round the ankle.
    for z,r,tilt in ((.55,2.60,.45),(1.35,2.40,-.35)):
        shoe.toned(lambda: shoe.cord([V((r*sin(tau*i/22),-(r*1.14)*cos(tau*i/22)+.12,z+tilt*cos(tau*i/22))) for i in range(22)],.38,'strap',n=7,loop=True),.18)
    return shoe


def ease(t):
    t = np.clip(t,0,1)
    return t*t*(3-2*t)


def band(solid, path, outs, wide, paint, high=.34, tone=.15, wave=0.):
    """A flat strip along a line, lying on what is under it. outs: the way off the cloth at each point."""
    rings = []
    for i,(p,o) in enumerate(zip(path,outs)):
        on = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        u = o.cross(on).normalized()
        w = wide[i] if isinstance(wide,(list,np.ndarray)) else wide
        rings.append([p+u*(s*w/2)+o*d for s,d in ((-1,-.25),(-1,high*.8),(-.55,high),(.55,high),(1,high*.8),(1,-.25))])
    wash = np.array([[-.5,.0,.25,.2,-.15,-.6]]*len(rings))+tone-.15
    if wave:
        wash += wave*np.sin(np.arange(len(rings))*.9)[:,None]
    solid.toned(lambda: solid.loft(rings,lambda i,j: paint),np.clip(wash,-1,1))


def braid(solid, path, r, tone=.0, paint='gold'):
    """A twisted cord: its strands run round it as slanting light and shadow."""
    k = 9
    twist = lambda q: np.clip(tone+.34*np.sin(np.arange(len(q))//k*1.15+np.arange(len(q))%k*tau/k)-.05,-1,1)
    solid.toned(lambda: solid.cord(path,r,paint,n=k),twist)


class Robe:
    def begin(self):
        """Once, when the costume is built: the printed cloth of the hakama is a material of its own, before the ink, which must be the last."""
        cloth = self.materials[self.paint['plum']].copy()
        self.materials.insert(-1,cloth)
        self.paint['pleated'] = len(self.materials)-2
        whole, self.cel = self.cel, lambda material,_,deep,shade,light,says=None: ShizuneCostume.cel(material,(218,212,216),(44,38,44),(142,130,138),(255,250,250),says)
        self.printed(cloth,'takashi_robe_hakama.png','takashi_robe_hakama.png')
        del self.cel
        self.mouths = {}

    # ---- the hakama ----
    def columns(self):
        """Degrees from the front, how far out, how light and where in its pleat (0 to 1) each column of the sheet is: from the middle of his back round his right side."""
        half = [(0.,-.35,-1.,1.),(SEAM*.9,-.3,-1.,1.)]
        folds = [(SEAM+(PANEL[0]-SEAM)*i/FRONT,(PANEL[0]-SEAM)/FRONT,PLEAT) for i in range(FRONT)]+[(PANEL[0],PANEL[1]-PANEL[0],PLAIN)]
        folds += [(PANEL[1]+(180-SEAM-PANEL[1])*i/BACK,(180-SEAM-PANEL[1])/BACK,PLEAT) for i in range(BACK)]
        for start,wide,across in folds:
            half += [(start+wide*f,r,tone,f+.085) for f,r,tone in across]
        half += [(180-SEAM*.5,-.3,-1.,1.)]
        whole = [(-g,*rest) for g,*rest in reversed(half)]+[(g,*rest) for g,*rest in half[1:]]+[(180.,-.35,-1.,1.)]
        return [np.array(c) for c in zip(*whole)]

    def robe_legs(self, frame, travel, speed, spin, draw):
        """The hakama. Returns the points of it, for the depth map."""
        q, hip = self.frame('Hips'), self.position('Hips')
        speed = speed/(1+.8*abs(speed))
        blow, aloft = self.strength, self.fields['air']>.5
        ahead = q@-Y
        self.twist = -TWIST*max(0,sin(2*atan2(-ahead.x,-ahead.y)))
        size = self.who['limbs']['thigh']
        limbs, low = [], []
        for side in SIDES:
            top, knee, ankle = self.legs_now[side]
            limbs += [(top.lerp(knee,.15),knee,size*1.0),(knee,knee.lerp(ankle,.45),size*.95),(knee.lerp(ankle,.4),knee.lerp(ankle,.9),size*.86)]
            low.append(knee.lerp(ankle,.62))
        apart = low[1]-low[0]
        middle = (low[0]+low[1])/2
        # Down is where the legs go. That is straight down as long as both feet are near the deck. Round a raised leg, or on his back, the bell opens that way.
        # It opens along the picture: nobody looks into it.
        to = V((0,middle.y-hip.y,middle.z-hip.z-1e-3)).normalized()
        # Near a split, and with the one leg tucked up, that would be the way of the longer leg alone. Then it opens across both of them.
        ways_ = [V((0,p.y-hip.y,p.z-hip.z)).normalized() for p in low]
        wide = float(ease((degrees(ways_[0].angle(ways_[1],0))-95)/40))
        if wide>0:
            across = V((0,-apart.z,apart.y)).normalized()
            across = across if across.dot(ways_[0]+ways_[1])>0 else -across
            to = to.lerp(across,wide).normalized()
        tips = max(ease((degrees(acos(max(-1,min(1,-to.z))))-20)/25),ease((abs(apart.z)-9)/14))
        down = (-Z).lerp(to,float(tips)).normalized()
        apart = apart-down*apart.dot(down)
        apart.x *= 1-.6*float(tips)
        on = apart.normalized() if apart.length>4 else (q@X-down*(q@X).dot(down)).normalized()
        over_ = (-down).cross(on).normalized()
        middle = middle.lerp(hip,.35*(1-float(tips)))
        # Cords that reach far across are short: pulled over to our side by a leg, the near ones would end above the far ones, and show the inside.
        middle.x += (hip.x-middle.x)*float(tips)
        a = apart.length/2+8.2-3.6*float(tips)            # a foot that goes out comes out of it
        b = max(13.5,.60*a)
        t = np.linspace(0,1,LINKS+1)
        lines, ways = [], []
        # Bent double his thighs go past his belly. The bell is turned with them, or it would be inside out.
        bent = (q@Z).rotation_difference(-down)
        ring = q if bent.angle<.6 else bent@q
        belt = (self.at(HUNG,0,.9)+self.at(HUNG,180,.9)+self.at(HUNG,90,.9)+self.at(HUNG,-90,.9))/4
        for c in range(CORDS):
            deg = 360*c/CORDS-180
            out = ring@radial(radians(deg))
            out = (out-down*out.dot(down)).normalized()
            root = self.at(HUNG,deg,.9)
            if bent.angle>.8:
                # With his hips on end we would look into the belt: the cloth begins round the same place, turned as the bell is.
                root = root.lerp(belt+out*5.6,float(ease((bent.angle-.8)/.4)))
            end = middle+on*(a*out.dot(on))+over_*(b*out.dot(over_))
            far = end-root
            flat = (far-down*far.dot(down)).length
            reach = max(20.,LONG*LONG-flat*flat)**.5
            if down.z<-.5 and not aloft:
                # Low over the deck it is gathered up under him and does not lie round him in a flat ring.
                reach = min(reach,max(4.,(root.z-HEM)/-down.z))
            end += down*(reach-far.dot(down))
            line = np.array(tuple(root))*(1-t[:,None])+np.array(tuple(end))*t[:,None]
            line -= np.array(tuple(down))[None,:]*(.05*flat*4*t*(1-t))[:,None]                 # it springs out from the obi and then falls
            gust = (.3+1.3*min(1.,abs(blow)))*(self.wave(frame,.21,c*.5)+.4*self.wave(frame,.37,c*1.0))
            line[:,1] += t**1.6*(2.2*blow*max(.25,.5+.5*out.y)+4.*speed+gust)
            line += np.array(tuple(out))[None,:]*(t**1.6*7.*spin)[:,None]
            lines.append(line)
            ways.append(np.tile(np.array(tuple(out)),(LINKS+1,1)))
        need = np.array([np.minimum(over(line,way,limbs),22) for line,way in zip(lines,ways)])
        need[:,0] = 0
        # What a leg lifts, lifts the cloth beside it too: a broad curve and no lump.
        for _ in range(3):
            need = np.maximum(need,(np.roll(need,1,0)+np.roll(need,-1,0))/2*.94)
            need[:,1:-1] = np.maximum(need[:,1:-1],(need[:,:-2]+need[:,2:])/2*.94)
            need[:,-1] = np.maximum(need[:,-1],need[:,-2]*.80)
        bodies = [(p+travel,r+travel,s) for p,r,s in limbs]
        chains = []
        for c,(line,way) in enumerate(zip(lines,ways)):
            guide = [V(p)+travel for p in line+way*need[c][:,None]]
            chains.append(self.solve(f'Hakama {c}',guide,V((0,.02+.10*speed,-.05)),.34,.70,bodies,None if aloft else .8,leash=2.6))
        if not draw:
            return []
        p = np.array([[tuple(v) for v in chain] for chain in chains])-np.array(tuple(travel))
        degs, relief, light, part = self.columns()
        count = len(degs)
        if 'bell' not in self.weights:
            self.weights['bell'] = rounded(CORDS,CORDS*24)
            self.weights['bell smooth'] = rounded(CORDS,120)
            self.weights['fall'] = catmull(LINKS+1,ROWS)
        read = lambda w, rows: np.tensordot(rows,np.tensordot(w,p,axes=(1,0)),axes=(1,1)).transpose(1,0,2)
        def outward(grid):
            # Every cord hangs on its own side of him. However the bell lies, that is its outside.
            n = np.cross(np.roll(grid,-1,0)-np.roll(grid,1,0),np.gradient(grid,axis=1))
            n /= np.maximum(1e-6,np.linalg.norm(n,axis=2,keepdims=True))
            off = np.array([way[0] for way in ways])[np.round(np.arange(len(grid))*CORDS/len(grid)).astype(int)%CORDS]
            return n if (off[:,None,:]*n)[:,ROWS//2:].sum()>0 else -n
        even = read(self.weights['bell smooth'],self.weights['fall'])
        self.bell = even, outward(even)
        # The way off the cloth is read from the smooth bell, so that a fold does not turn it.
        hangs = (degs+self.twist+180)%360
        spot = hangs/360*120
        i = spot.astype(int)
        f = (spot-i)[:,None,None]
        way = self.bell[1][i%120]*(1-f)+self.bell[1][(i+1)%120]*f
        v = np.linspace(0,1,ROWS)
        # Where a pleat opens, its hem bends up: a sharp low corner at the pressed edge, and from there an arch to where it goes under.
        fine = self.weights['bell']
        spot = hangs/360*len(fine)
        i = spot.astype(int)%len(fine)
        f = (spot-spot.astype(int))[:,None]
        down = read(fine[i]*(1-f)+fine[(i+1)%len(fine)]*f,self.weights['fall'])
        rise = np.where(part<.84,.095*np.sin(pi/2*np.clip(part/.84,0,1))**.85,.095+.030*(part-.84)/.24)
        u = v[None,:]*(1-rise[:,None])*(ROWS-1)
        k = np.minimum(u.astype(int),ROWS-2)
        f = (u-k)[...,None]
        c = np.arange(count)[:,None]
        grid = down[c,k]*(1-f)+down[c,k+1]*f
        deep = (.35+2.3*v**.9)[None,:]
        outer = grid+way*(relief[:,None]*deep)[...,None]
        wash = np.clip(light[:,None]*np.where(light[:,None]>.3,np.clip(v*2.2-.25,0,1),1)-.42*np.exp(-(v/.10)**2)[None,:]-.25*(light[:,None]>-.5)*(np.cos(np.radians(degs))[:,None]<-.5),-1,1)
        inner = outer-way*.9
        rings = np.concatenate([outer.transpose(1,0,2),inner.transpose(1,0,2)[::-1][:5]])
        tone = np.concatenate([wash.T,np.full((5,count),-1.)])
        places = np.zeros((*tone.shape,3))
        places[...,0] = .5+degs[None,:]/360
        places[...,1] = np.concatenate([1-v,np.zeros(5)])[:,None]
        self.painted('Hakama','Hips',self.on_deck(rings,.6),lambda i,j: 'pleated' if i<ROWS-1 else 'seam',tone,places)
        # Its inside, and the dark that shows below each pleat where it opens.
        more = np.full(count,.992)
        u = np.linspace(.35,1,ROWS)[None,:]*more[:,None]*(ROWS-1)
        k = np.clip(u.astype(int),0,ROWS-2)
        f = (u-k)[...,None]
        long = down[c,k]*(1-f)+down[c,k+1]*f
        under = np.concatenate([long-way*1.0,(long-way*2.0)[:,::-1]],1).transpose(1,0,2)
        self.painted('Hakama inside','Hips',self.on_deck(under,.6),'plumline',-1.,None)
        self.wrap()
        self.clothes = Screen(np.concatenate([outer.reshape(-1,3),self.wall(np.linspace(.3,5.2,24),range(0,360,8),1.9).reshape(-1,3)]))
        return [outer]+self.far_arm()

    def far_arm(self):
        """With the sword drawn his far arm crosses the edge of the hakama: it is before his clothes, and the sword before the arm. So the sword is asked to leave this much depth there."""
        if self.held[0].at!='hand':
            return []
        joint, bend, fist = (self.position('Left'+n) for n in ('Arm','ForeArm','Hand'))
        spots = np.array([tuple(p+V((0,y,z))) for p in [joint.lerp(bend,t) for t in np.linspace(.2,1,8)]+[bend.lerp(fist,t) for t in np.linspace(0,1.5,14)]
                          for y in np.linspace(-6,6,10) for z in np.linspace(-6,6,10)])
        near = self.clothes.near[self.clothes.near<1e5]
        over_ = self.clothes.need(spots,True,0.)>0
        spots[:,0] = float((spots[over_,0]-self.clothes.need(spots,True,0.)[over_]).min() if over_.any() else near.min())-ARM_ROOM
        return [spots]

    def on_bell(self, deg, v, lift=0.):
        """A place on the smooth bell and the way off it: degrees from the front toward his left, and 0 at the obi to 1 at the hem."""
        g, n = self.bell
        s, r = ((deg+self.twist+180)/360*120)%120, min(ROWS-1.001,max(0,v*(ROWS-1)))
        i, k = int(s), int(r)
        f, e = s-i, r-k
        mix = lambda a: V(((a[i,k]*(1-f)+a[(i+1)%120,k]*f)*(1-e)+(a[i,k+1]*(1-f)+a[(i+1)%120,k+1]*f)*e).tolist())
        o = mix(n).normalized()
        return mix(g)+o*lift, o

    def wrap(self):
        """The front of the kosode below the obi: a smooth piece over the pleats of his right side. Its gold edge runs from the knot in a curve down to the trim on his thigh."""
        sheet, edge = Shape(), Shape()
        m, n = 30, 12
        foot = lambda t: .02+.60*(1-(1-t)**1.25)
        rows, tones, line, outs = [], [], [], []
        for i in range(m):
            t = i/(m-1)
            deg = KNOT-(WRAP+KNOT)*t
            row, tone = [], []
            for j in range(n):
                v = foot(t)*j/(n-1)
                row.append(self.on_bell(deg,v,1.15+2.1*v**.9)[0])
                # Long folds that run out from the knot, and the shadow of the obi.
                tone.append(.06-.95*exp(-(v/.07)**2)-.75*ease((sin(8.5*(j/(n-1))+2.2*t-.6)-.55)/.3)*ease(t*3)*(j<n-2))
            last = self.on_bell(deg,foot(t),-.2)[0]
            rows.append([self.on_bell(deg,0,-.4)[0]]+row+[last])
            tones.append([-1]+tone+[-.8])
            p, o = self.on_bell(deg,foot(t),1.30+2.1*foot(t)**.9)
            line.append(p); outs.append(o)
        sheet.toned(lambda: sheet.loft(rows,lambda i,j: 'plum'),np.clip(np.array(tones),-1,1))
        band(edge,line,outs,1.35,'gold',.36,.12)
        self.articulated('Wrap','Hips',sheet)
        self.articulated('Wrap edge','Hips',edge,INNER*.9)

    # ---- chains ----
    def robe_cloth(self, frame, travel, speed, spin, draw):
        """Sleeves and tassels: chains, solved on every step."""
        for side in SIDES:
            self.wide_sleeve(side,frame,travel,speed,spin,draw)
        self.knotted(frame,travel,speed,spin,draw)

    def wide_sleeve(self, side, frame, travel, speed, spin, draw):
        """A wide sleeve that ends over the forearm: a bag under the arm, open at its mouth. The side of the mouth toward us is cut back, so one looks into the dark of it."""
        shoulder, elbow, hand, haft = self.arms_now[side]
        if haft is not None:
            hand = V((elbow.x,hand.y,hand.z))       # however far he holds the sword out to us, his sleeve is seen from its side
        q, sign = self.frame('Spine2'), -1 if side=='Right' else 1
        fore = (hand-elbow).normalized()
        level = float(ease((1-abs(fore.z))/.42))        # 1: the forearm lies level and the bag hangs from it. 0: it hangs, and the sleeve is a plain tube round it
        inside = shoulder-q@X*(sign*3.2)+q@Z*.6
        mouth = elbow.lerp(hand,.64-.16*level)
        path = smooth(smooth([inside,shoulder+Z*.3,shoulder.lerp(elbow,.45),shoulder.lerp(elbow,.84),elbow.lerp(mouth,.14),elbow.lerp(mouth,.58),mouth]))
        arc = np.array([tuple(p) for p in path])
        far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(arc,axis=0),axis=1))])
        place = lambda t: np.array([np.interp(t*far[-1],far,arc[:,k]) for k in range(3)])
        raised = max(0,fore.z)
        hang = (-Z-fore*(-Z).dot(fore)*.75*(1-level)+Y*(.35+.33*level)*(1-raised)).normalized()
        deep, links = 5.0+12.5*level, 3
        guide = [mouth+travel]
        for i in range(links):
            t = (i+.5)/links
            gust = (.03+.16*self.strength)*self.wave(frame,.23,(0 if sign<0 else 1.6)-2.6*t)
            aim = hang.lerp(-Z,.3*t)+Y*((.16*self.strength+.5*speed)*t+gust*t)
            guide.append(guide[-1]+aim.normalized()*(deep/links))
        chain = self.solve(side+' sleeve bag',guide,V((0,.02+.16*speed,-.10)),.26,.74,(),.8,leash=5)
        if not draw:
            return
        bag = np.array([tuple(p-chain[0]) for p in chain])
        count, m, arch = 34, 12, 11
        drop = [(0,.03),(.2,.09),(.34,.22),(.48,.66),(.62,.98),(.80,1.06),(1,1.)]
        reach = [(0,4.3),(.14,4.5),(.4,4.0),(.62,3.35),(.82,3.35),(1,3.9)]
        ts = np.linspace(0,1,count)
        along = np.array([place(min(1,t+.05))-place(max(0,t-.05)) for t in ts])
        along /= np.maximum(1e-6,np.linalg.norm(along,axis=1,keepdims=True))
        way = bag[-1]/max(1e-6,np.linalg.norm(bag[-1]))
        n = np.cross(along[-1],way)
        n = n/np.linalg.norm(n) if np.linalg.norm(n)>.15 else np.array(tuple(X*sign))
        sides = []
        for o in along[::-1]:
            n = n-o*(n@o)
            n = n/max(1e-6,np.linalg.norm(n))
            sides.append(n)
        sides = np.array(sides[::-1])
        def ring(t, fat=0.):
            c = place(t)
            o, n = (np.array([np.interp(t,ts,arr[:,k]) for k in range(3)]) for arr in (along,sides))
            o, n = o/np.linalg.norm(o), n/np.linalg.norm(n)
            # From the elbow on it hangs square to us: a broad bag seen from its side.
            flat = np.array((1. if n[0]>=0 else -1.,0,0))
            n = n+(flat-n)*float(ease((t-.30)/.25))
            n = n-o*(n@o)
            n = n/np.linalg.norm(n)
            up = np.cross(o,n)
            d, r = keyed(drop,t)[0], keyed(reach,t)[0]+fat
            s = np.linspace(0,1,m)
            run = np.stack([np.interp(s*links,range(links+1),bag[:,k]) for k in range(3)],1)*d
            own = min(1,d/.5)
            run = run*own-up*(np.linalg.norm(run,axis=1)[:,None]*(1-own))
            # Round over the arm, soft below it, and never flat: a bag with air in it.
            half = np.maximum(.05,r*(1-s**2.6*.80)+.5*np.sin(pi*s)*d*(1+.4*sin(t*9+2)))[:,None]
            top = [c+(n*cos(w)+up*sin(w))*r for w in np.linspace(0,pi,arch+2)[1:-1]]
            got = np.concatenate([(c+run+n*half)[::-1],np.array(top),c+run-n*half])
            # The mouth is cut aslant: what is toward us lies back, and the lowest corner with it.
            slant = min(1,max(0,(t-.22)/.78))**1.15
            apart_ = (got[:,0]-c[0])/max(1.,r)
            lower = np.concatenate([s[::-1],np.zeros(arch),s])
            back = np.clip(-apart_,-.6,1.)*(.9+.7*level)*(1-.55*lower)+lower**1.3*(1.0+3.0*level)-np.clip(apart_*2,-1,1)*np.sin(pi*lower)*(.45+.75*(apart_<0))*level
            got = got-o[None,:]*(slant*back)[:,None]
            got[:,0] = c[0]+(got[:,0]-c[0])*(1-.50*ease((t-.35)/.25))         # nobody sees how deep it is, and a shallow one has room between his body and the cloak
            return got
        # The gold round the mouth stands a little proud of the cloth; inside it the cloth goes back into the dark.
        cloth = [t for t in ts if t<.80]
        edge = [.880,.884,.94,.994]
        within = [.985,.945,.72,.40,.03]
        rim, before = ring(edge[-1],.30), ring(.80)
        back_ = before-rim
        back_ /= np.maximum(1e-6,np.linalg.norm(back_,axis=1,keepdims=True))
        for _ in range(4):
            back_ = (np.roll(back_,1,0)+2*back_+np.roll(back_,-1,0))/4
        back_ /= np.maximum(1e-6,np.linalg.norm(back_,axis=1,keepdims=True))
        proud = lambda d, by: rim+back_*d+np.array((1.,0,0))*(np.sign(rim[:,:1]-rim[:,0].mean())*by)
        rings = [ring(t) for t in cloth]+[proud(2.15,-.15),proud(2.1,.22),proud(1.1,.26),rim]
        # Its dark inside fills the mouth and nothing beyond it, a little hollow.
        heart = rim.mean(0)
        rings += [heart+(rim-heart)*k+np.array((1.9*(1-k*k)-.45,0,0)) for k in within]
        every = np.array(cloth+edge+[1.]*len(within))
        # Its back edge is one full curve, from the elbow under the capelet round to the lowest corner of the mouth.
        from_, corner = ((r_[0]+r_[-1])/2 for r_ in (ring(.28),rim))
        bow = [from_,from_+np.array((0,12.,-2.6)),corner+np.array((0,7.0,6.6)),corner]
        reached = np.concatenate([np.linspace(1,0,m),np.zeros(arch),np.linspace(0,1,m)])[:,None]
        for i,t in enumerate(cloth):
            u = min(1,max(0,(t-.28)/.60))
            goal = bow[0]*(1-u)**3+bow[1]*3*u*(1-u)**2+bow[2]*3*u*u*(1-u)+bow[3]*u**3
            rings[i] = rings[i]+reached**1.1*((goal-(rings[i][0]+rings[i][-1])/2)*np.array((0,1,1))*float(ease(u*6))*level*(1-raised))
            rings[i][:,0] += 2.6*float(ease((t-.30)/.15))           # the bag lies behind the mouth, so that no fold of it is seen in there
        if self.front is not None:
            near = (side=='Right' and (q@X).x>-.2 or side=='Left' and (q@X).x<-.2) and (q@-Y).x<.85        # from straight behind both are beyond his back
            # With the sword drawn the far arm, held ahead of him, is before his clothes too: it crosses the edge of the hakama.
            front = near or self.held[0].at=='hand' and hand.y<self.position('Hips').y-4
            under = self.front if near or not front else self.clothes
            shift = np.array([under.need(np.asarray(r_),front).max() for r_ in rings])*np.clip((every-.18)/.30,0,1)
            for laid in filter(None,(self.sheet_of(name) for name in ('Cloak','Cloak turned front','Armholes') if near)):
                shift = np.maximum(shift,np.array([laid.need(np.asarray(r_),True,1.2).max() for r_ in rings])*np.clip((every-.12)/.20,0,1))
            shift[every>=.62] = shift[every>=.62].max()         # the mouth and its inside go together
            for _ in range(5):
                shift[1:-1] = np.maximum(shift[1:-1],(shift[:-2]+shift[2:])/2)
            shift = np.minimum(shift,70)*(-1 if front else 1)
            rings = [np.asarray(r_)+np.array((d,0,0)) for r_,d in zip(rings,shift)]
            if front and not near and self.steel is not None:
                # It gives way to the sword, as cloth does.
                sword = Screen(self.steel)
                rings = [r_+np.stack([sword.need(r_,False,1.1)]+[np.zeros(len(r_))]*2,1) for r_ in rings]
            joint, bent, fist, haft = self.arms_now[side]
            last = float(shift[len(cloth)+3])
            fist = fist+X*last if haft is None else fist
            if haft is None and front:
                spots = np.array([tuple(fist+V((2.5,y,z))) for y in (-3.5,0,3.5) for z in (-5.5,-2.5,0,2.5)])
                fist = fist-X*min(40,float(under.need(spots,True,.6).max()))
            # The forearm goes through the middle of the mouth, wherever the hand is.
            part = min(.8,(mouth-elbow).length/max(.1,(hand-elbow).length))
            bent = V(((mouth.x+last-part*fist.x)/(1-part),bent.y,bent.z))
            self.arms_now[side] = joint, bent, fist, haft
            self.mouths[side] = mouth.x+last
        s_ = np.concatenate([np.linspace(1,0,m),np.zeros(arch),np.linspace(0,1,m)])[None,:]
        t_ = every[:,None]
        # Folds: short ones in the bend of the elbow, long ones that fall from it into the bag.
        fan, far_ = np.arctan2(s_*.5,t_-.47), np.hypot(s_*.5,t_-.47)
        fold = np.zeros_like(fan)
        for a_,w_,reach_ in ((.42,.075,.34),(.95,.095,.46),(1.50,.10,.40),(2.15,.13,.30),(2.75,.10,.26)):
            fold += np.clip((far_-.03)/.05,0,1)*np.clip((reach_-far_)/.10,0,1)*(.55*np.exp(-((fan-a_-2.1*w_)/w_)**2)-1.15*np.exp(-((fan-a_)/w_)**2))
        over_ = np.concatenate([np.zeros(m),np.sin(np.linspace(0,pi,arch)),np.zeros(m)])[None,:]
        wash = fold+.38*over_**2*np.clip(t_*3-.4,0,1)-.06*s_+.14+1.0*(s_>.90)*np.clip(t_*4-1.2,0,1)
        a, b = len(cloth), len(cloth)+len(edge)
        wash[a:b] = np.array([-.7,-.30,-.18,-.25])[:,None]-.16*(s_>.82)
        wash[b:] = -1.
        wash[b] = -.35
        wash = np.clip(wash,-1,1)
        name = side+' sleeve'
        self.painted(name,side+'Arm',rings,lambda i,j: 'plum' if i<a else 'gold' if i<=b else 'plumline',wash)
        self.wash(self.parts[name],wash.ravel())

    def sheet_of(self, name):
        """The depth map of a part that is already laid, or None where it is not worn."""
        ob = self.parts.get(name)
        if ob is None or ob.hide_render:
            return None
        bpy.context.view_layer.update()
        p = np.empty(len(ob.data.vertices)*3,np.float32)
        ob.data.vertices.foreach_get('co',p)
        m = np.array(ob.matrix_world)
        p = (p.reshape(-1,3)@m[:3,:3].T+m[:3,3])*1000
        quads = np.array([tuple(f.vertices) for f in ob.data.polygons if len(f.vertices)==4])
        a, b, c, d = (p[quads[:,i]] for i in range(4))
        return Screen(np.concatenate([(a*(1-s)+b*s)*(1-t)+(d*(1-s)+c*s)*t for s in np.linspace(0,1,7) for t in np.linspace(0,1,4)]))

    def knotted(self, frame, travel, speed, spin, draw):
        """The gold cord's knot before the obi: two round loops that cross, and its two ends with a tassel each."""
        q = self.frame('Hips').slerp(self.frame('Spine'),.5)
        k, deg = OBI[0]+(OBI[1]-OBI[0])*CORD, KNOT+self.twist
        c, over_ = self.at(k,deg,3.0), self.at(k,deg,4.0)
        out = (over_-c).normalized()
        x = Z.cross(out).normalized()
        x = x if x.dot(q@X)>0 else -x
        z = out.cross(x)
        z = z if z.z>0 else -z
        chains = []
        for i,s in enumerate((-1,1)):
            root = c+x*(.95*s)-z*2.0+out*.5+travel
            guide = [root]
            for j in range(4):
                aim = -Z+out*(.30,.10,0,0)[j]+Y*((.9*speed+.35*self.strength*(.6+self.wave(frame,.3,i*1.3)))*(j+1)/4)
                guide.append(guide[-1]+aim.normalized()*((8.6+.9*i)/4))
            chains.append(self.solve(f'Obi tassel {i}',guide,V((0,.02+.15*speed,-.10)),.24,.78,(),1.,leash=4))
        if not draw:
            return
        knot = Shape()
        at = lambda u,w,d: c+x*u+z*w+out*d
        for s in (-1,1):
            # From its end up across the middle, round a loop, and back through the middle to the cord on the obi.
            run = [(-.95*s,-2.1,.45),(-.55*s,-1.1,.9 if s<0 else .45),(.35*s,.1,1.25 if s<0 else .5),(1.15*s,1.35,.75),(2.35*s,1.85,.55),(3.45*s,1.05,.45),(3.6*s,-.35,.45),(2.7*s,-1.35,.6),(1.55*s,-1.15,.55 if s<0 else 1.15),
                   (.55*s,-.15,.3 if s<0 else 1.35),(-.35*s,.95,.35),(-.7*s,1.5,.1)]
            braid(knot,smooth(smooth([at(*p) for p in run])),.60,.16)
        braid(knot,smooth([at(-.85,.55,.8),at(-.3,.95,1.55),at(.35,.95,1.6),at(.85,.5,.9)]),.5,.25)
        self.articulated('Obi knot','Hips',knot,INNER*.9)
        hung = Shape()
        for chain in chains:
            path = [p-travel for p in chain]
            if self.front is not None:
                spots = np.array([tuple(p) for p in path])
                step = self.front.need(spots,True,2.0)*np.clip(np.arange(len(path))/2.,0,1)*float((q@-Y).x<.35)
                path = [p-X*float(min(9,d)) for p,d in zip(path,step)]
            way = path[-1]-path[1]
            way = V((0,way.y,way.z)).normalized()           # it hangs square to us, so that one never looks into its end
            braid(hung,smooth(path[:3])+[path[2]+way*.3],.38,.05)
            self.tassel(hung,path[2],way,1.)
        self.articulated('Obi tassels','Hips',hung,INNER*.9)
        for name in ('Obi knot','Obi tassels'):
            self.parts[name].visible_shadow = False

    @staticmethod
    def tassel(solid, top, way, size=1.):
        """A wound head and a skirt of threads that opens a little."""
        u, v = axes(way,X)
        n = 16
        rows = [(-.1,.35),(.05,.72),(.45,.86),(.9,.80),(1.0,.62),(1.2,.66),(1.35,.98),(1.75,1.0),(1.9,.72),(2.5,.90),(4.2,1.14),(6.0,1.36),(6.2,1.28),(6.1,.4)]
        rings = [[top+way*(d*size)+(u*cos(tau*j/n)+v*sin(tau*j/n))*(r*size) for j in range(n)] for d,r in rows]
        tone = np.array([[(.05 if d<1.9 else .05-.85*(j%4==0)+.2*(j%4==2))-.35*(d in (1.0,1.2,1.9))-.9*(d==6.1) for j in range(n)] for d,r in rows])
        solid.toned(lambda: solid.loft(rings,lambda i,j: 'gold'),np.clip(tone,-1,1))

    # ---- once a picture ----
    def robe(self):
        """Trunk, obi, arms, hands and shins, for one picture."""
        self.breast()
        self.belt()
        for side in SIDES:
            self.gloved(side)
            self.shin(side)

    def breast(self):
        """The kosode, smooth over the breast and a little loose over the obi, its two fronts crossed, the left one over the right."""
        degs, ks = 180-np.arange(73)*5., np.linspace(.9,5.8,44)
        lift = np.interp(ks,[.9,1.9,2.2,2.5,3.3,4.5,5.8],[.3,.7,1.35,1.45,1.25,1.0,.55])[:,None]
        d, k = np.radians(degs)[None,:], ks[:,None]
        above = np.clip((k-OBI[1])/.25,0,1)
        # Folds that fan up out of the obi, and long ones from each armpit toward the crossing.
        up = -np.maximum(0,np.sin(d*6+.9+.6*np.sin(d*3)+(k-2.7)*.8))**5*np.exp(-((k-2.9)/.75)**2)
        slant = -np.maximum(0,np.sin(np.abs(d)*4.6-k*2.7+.4))**4*np.exp(-((k-3.6)/1.0)**2)*np.clip(np.abs(np.sin(d))*1.3-.15,0,1)
        tone = np.clip(.95*up+.80*slant+.06-.75*np.exp(-((k-OBI[1]-.08)/.16)**2),-1,1)
        self.painted('Kosode','Spine1',self.wall(ks,degs,lift+(.40*up+.35*slant)*above),'plum',tone)
        fronts = Shape()
        for sign,lift_ in ((-1,1.05),(1,1.45)):
            path = [(6.05,sign*183),(6.0,sign*150),(5.9,sign*112),(5.62,sign*74),(5.15,sign*45),(4.6,sign*26),(4.0,sign*8),(3.4,sign*-11),(2.9,sign*-27),(2.12,sign*-43)]
            path = smooth(smooth([V((k_,g/40,0)) for k_,g in (path if sign>0 else path[:-3])]))
            spots = [self.at(p.x,p.y*40,lift_) for p in path]
            outs = [(self.at(p.x,p.y*40,lift_+1)-s).normalized() for p,s in zip(path,spots)]
            # The dark collar, as broad as a hand, and on the upper front a thin gold line along its inner edge.
            rings = []
            for i,(p,o) in enumerate(zip(spots,outs)):
                on = (spots[min(len(spots)-1,i+1)]-spots[max(0,i-1)]).normalized()
                u = o.cross(on).normalized()*(-sign)
                rings.append([p-o*.6-u*.2,p+o*.16-u*.2,p+u*1.6+o*.24,p+u*3.2+o*.14,p+u*3.3-o*.7])
            fronts.toned(lambda: fronts.loft(rings,lambda i,j: 'plum'),np.array([[-.9,.0,.12,-.05,-1.]]*len(rings)))
            shown = len(path) if sign>0 else sum(abs(p.y*40)>96 for p in path)         # the under front shows its edge behind his neck alone
            band(fronts,[s+o*.15 for s,o in zip(spots,outs)][:shown],outs[:shown],.62,'gold',.28,-.42)
        self.articulated('Collars','Spine1',fronts)
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,1.3,2.4)))
        stations = [(neck-chest@Z*3.4+chest@Y*.2,4.6,4.3),(neck-chest@Z*2.0+chest@Y*.3,4.0,3.7),(neck-chest@Z*.6+chest@Y*.4,3.1,3.1),(neck.lerp(top,.35),2.7,2.85),(neck.lerp(top,.7),2.65,2.85),(top,2.9,3.1),(top+q@Z*2.4,3.1,3.5)]
        n = 26
        rings = [[tuple(c+chest@V((w*sin(a),-e*cos(a),0))) for a in (tau*j/n for j in range(n))] for c,w,e in stations]
        cords = np.array([[.95*exp(-((abs((360*j/n+180)%360-180)-(36+10*i))/12)**2)-.45 for j in range(n)] for i in range(7)])
        self.painted('Throat','Neck',rings,'skin',np.clip(cords,-1,1))

    def belt(self):
        """The obi: broad and dark, wound so that its turns show, with a gold edge above and below and the gold cord low round it."""
        degs = np.arange(60)*6.
        lo, hi = OBI
        ks = lo+(hi-lo)*np.array([-.12,0,.03,.34,.37,.40,.56,.59,.62,.97,1.,1.05])
        lifts = np.array([.5,1.75,1.95,2.0,1.72,1.95,1.9,1.62,1.85,1.75,1.55,.5])
        tone = np.array([-1,-.6,-.1,.12,-.9,-.05,.10,-.9,-.1,.05,-.4,-1])[:,None]+.18*np.sin(np.radians(degs)*7)[None,:]
        self.painted('Obi','Hips',self.wall(ks,degs,np.repeat(lifts[:,None],60,1)),'plum',np.clip(tone,-1,1))
        gold = Shape()
        def round_(k, lift, wide, tone):
            spots = [self.at(k,g,lift) for g in range(0,360,6)]
            outs = [(self.at(k,g,lift+1)-s).normalized() for g,s in zip(range(0,360,6),spots)]
            band(gold,spots+spots[:1],outs+outs[:1],wide,'gold',.36,tone)
        for k,wide in ((.02,.42),(.76,.46),(.94,.50)):
            round_(lo+(hi-lo)*k,1.9,wide,-.05)
        for off in (-.045,.045):
            braid(gold,[self.at(lo+(hi-lo)*(CORD+off*2.1),g,2.3) for g in range(0,366,6)],.38,-.08)
        self.articulated('Obi gold','Hips',gold,INNER*.9)

    def gloved(self, side):
        """The forearm in its dark under-sleeve, the gold band at the wrist, and the glove: one arm that grows slimmer to the wrist."""
        _, elbow, hand, haft = self.arms_now[side]
        low = (hand-elbow).normalized()
        pose = 'grip' if haft is not None else {'open':'palm'}.get(self.fields[side.lower()],self.fields[side.lower()])
        wrist = hand-low*2.5*HAND*GLOVE[pose]
        if haft is not None:
            # His wrist stands clear of the grip in the picture, however much the forearm comes toward us.
            flat = V((0,low.y,low.z)).normalized()
            wrist = hand-flat*5.4+Z*.7-X*.8
            low = (wrist-elbow).normalized()
        self.wrist_now = wrist
        slim = 2.05 if haft is not None else 1.16*GLOVE[pose]
        path = [elbow.lerp(wrist,t) for t in (.38,.44,.52,.62,.74,.86,.95)]+[wrist+low*.3]
        arm = Shape()
        fold = lambda q: np.clip(.1+.55*np.sin(np.arange(len(q))//18*2.4+np.arange(len(q))%18*.7)*(np.arange(len(q))%18>8)-.15,-1,1)
        arm.toned(lambda: arm.cord(path,[2.9,3.05,3.0,2.75,2.45,2.15,slim*1.04,slim],'glove',n=18),fold)
        # Flat to us inside the sleeve, so that it does not come through it.
        line = [sum((arm.vertices[i*18+j].x for j in range(18)),0)/18 for i in range(len(path))]
        line = [self.mouths.get(side,x) if i<2 else x for i,x in enumerate(line)]
        arm.vertices = [V((line[i//18]+(p.x-line[i//18])*(.38 if i//18<6 else .7),p.y,p.z)) for i,p in enumerate(arm.vertices)]
        self.articulated(side+' forearm',side+'ForeArm',arm)
        cuff = Shape()
        u, v = axes(low,X)
        rows = [(-.50,slim*.8),(-.46,slim+.14),(0,slim+.17),(.46,slim+.12),(.50,slim*.8)]
        c = wrist-low*.55
        cuff.toned(lambda: cuff.loft([[c+low*d+(u*cos(tau*j/20)+v*sin(tau*j/20))*r for j in range(20)] for d,r in rows],lambda i,j: 'gold'),
                   np.array([[t]*20 for t in (-.6,-.1,.05,-.1,-.6)]))
        self.articulated(side+' cuff',side+'ForeArm',cuff)
        self.parts[side+' cuff'].hide_render = haft is not None         # under the sleeve, where he holds the sword
        if haft is not None:
            self.gripping(side,hand,haft,low)
        else:
            RaikonCostume.hand(self,side,elbow,hand,haft,low)
        for pose in (' grip',' fist',' palm',' loose'):
            ob = self.parts.get(side+pose)
            if ob and not ob.hide_render:
                # A quiet light along what faces up: knuckles, the back of the hand, each finger.
                ways = np.empty(len(ob.data.vertices)*3)
                ob.data.vertices.foreach_get('normal',ways)
                up = ways.reshape(-1,3)@np.array(tuple(self.frame(side+'Hand').inverted()@(Z-X*.45).normalized()))
                self.wash(ob,np.clip(1.25*up-.78,-.30,.25) if pose==' grip' else np.clip(1.25*up-.34,-.7,.8))
        name = side+' hand plate'
        if name in self.parts:
            self.parts[name].hide_render = True

    def gripping(self, side, hand, haft, low):
        """His hand on the grip, as the owner's picture has it: the back of it toward us, four fingers that come over the grip and down, the thumb behind."""
        over_ = (-X+haft*haft.x).normalized()
        on = haft.cross(over_)
        on = on if on.z<0 else -on
        at = lambda u,d,o: hand+haft*u+on*d+over_*o
        solid = Shape()
        wrist = self.wrist_now
        rings = []
        for t,wide,deep in ((0,2.0,2.0),(.25,2.2,1.95),(.48,2.7,1.8),(.70,3.05,1.65),(.90,3.12,1.45),(1.04,3.0,1.15),(1.12,2.6,.6)):
            c = wrist.lerp(at(-.1,-1.55,1.0),t)
            e = ease(t*1.3)
            way = low.lerp(on,e).normalized()
            u = (haft-way*haft.dot(way))
            u = u.normalized() if u.length>.15 else on
            v = way.cross(u).normalized()
            rings.append([c+(u*(wide*cos(a))+v*(deep*sin(a)))*((abs(cos(a))**2.5+abs(sin(a))**2.5)**(-1/2.5)) for a in (tau*j/20 for j in range(20))])
        solid.loft(rings,lambda i,j: 'glovelit')
        for k,(u,rise,long,r) in enumerate(((2.30,-.10,1.0,.84),(.78,-.28,1.05,.88),(-.78,-.12,1.0,.85),(-2.22,.30,.84,.76))):
            path = [(-2.4,1.0),(-1.75,1.55),(-.95,1.95),(.1,2.12),(1.2,1.95),(2.1,1.35),(2.5,.45),(2.3,-.5),(1.6,-1.1),(.9,-1.2)]
            lean = -.16
            points = smooth([at(u+lean*(d+2),d*long+rise,o) for d,o in path])
            girth = np.interp(np.linspace(0,1,len(points)),[0,.12,.22,.36,.46,.60,.72,.9,1],[.80,.98,1.05,.95,1.02,.95,.98,.86,.5])*r
            solid.toned(lambda: solid.cord(points,girth.tolist(),'glovelit',n=14),0)
            # A small light on the knuckle and a fainter one on the joint.
            for d,o,wide in ((-1.15,1.90,.17),(1.1,2.0,.10)):
                spot = [at(u+lean*(d+2)+s*.36,d*long+rise-.18+.16*abs(s),o+r*1.02-.10*abs(s)) for s in (-1,-.4,.3,1)]
                shine(solid,spot,wide,'glovelit')
        thumb = smooth([at(2.1,-2.9,.9),at(2.9,-2.3,.2),at(3.1,-1.4,-.8),at(2.3,-.3,-1.7)])
        solid.cord(thumb,np.interp(np.linspace(0,1,len(thumb)),[0,.4,.8,1],[1.0,.95,.8,.4]).tolist(),'glovelit',n=12)
        self.hand_axes[side] = on, over_, haft, hand
        name = side+' grip'
        self.articulated(name,side+'Hand',solid)
        for pose in (' grip',' fist',' palm',' loose'):
            if side+pose in self.parts:
                self.parts[side+pose].hide_render = side+pose!=name

    def articulated(self, name, parent, solid, line=INNER):
        size = GLOVE.get(name.split()[-1])
        if size and name.split()[0] in SIDES and len(name.split())==2:
            c = self.arms_now[name.split()[0]][2]
            solid.vertices = [c+(p-c)*size for p in solid.vertices]
        return super().articulated(name,parent,solid,line)

    def shin(self, side):
        """From under the hakama to the ankle: dark cloth wound tight, and over it tan straps that cross."""
        top, knee, ankle = self.legs_now[side]
        low = (ankle-knee).normalized()
        long = (ankle-knee).length
        toe = radians(self.toes[side])
        ahead = V((-sin(toe),-cos(toe),0))
        ahead = (ahead-low*ahead.dot(low)).normalized()
        across = low.cross(ahead)
        girth = [(0,3.4),(.2,3.7),(.42,3.55),(.65,2.95),(.85,2.45),(.97,2.3),(1.05,2.25)]
        def at(t, a, lift=0.):
            r = keyed(girth,t)[0]
            calf = 1+.14*max(0,-cos(a))*ease((.8-t)/.5)
            o = ahead*cos(a)+across*sin(a)
            return knee+low*(long*t)+o*(r*calf+lift), o
        n, ts = 24, np.linspace(0,1.05,22)
        wash = np.array([[.02+.22*cos(a-.6)-.55*(ts[i]<.42) for a in (tau*j/n for j in range(n))] for i in range(22)])
        self.painted(side+' shin',side+'Leg',[[tuple(at(t,tau*j/n)[0]) for j in range(n)] for t in ts],'plum',np.clip(wash,-1,1))
        straps = Shape()
        first, last, turns = .34, .99, 2.9
        toward = atan2(-across.x,-ahead.x)          # they cross on the side that is seen, and behind it
        for way in (-1,1):
            spots = [at(first+(last-first)*i/90,toward+way*(tau*turns*i/90),-.02+.12*(way>0)) for i in range(91)]
            band(straps,[p for p,_ in spots],[o for _,o in spots],.72,'strap',.17,.12)
        self.articulated(side+' straps',side+'Leg',straps,INNER*.85)
