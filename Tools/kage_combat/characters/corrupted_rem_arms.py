"""Corrupted Rem's arms: what grows from phase to phase. Needs Blender.

  Phase 1   left arm from below the biceps: dark skin, plates standing off at the outer side, a forked pale fissure, the violet ring, a small hand with claws
  Phase 2   the whole left arm: feathered shoulder armour with its eye, sinewy arm with a long vein, rows of feather plates, the ring broken and askew, a hand of scythes, flecks of ink
  Phase 3   both arms of void-flesh, broken cuffs, two hands of sickles, his left the heavier

Everything is traced from the owner's pictures (corrupted_rem_arms_traced.py) on one plane for each limb. That plane looks midway between the front view and the camera of the game, so that both see
the drawn shape almost flat on: a = along the limb, p = outward, away from his body, n = toward whoever looks.

HANDS. The clip fields left and right say what the fingers do: 'open', 'hook', 'fist', 'point', or ('open','hook',.4) for something between. Without the field a hanging arm has its hand open, and an arm
that reaches out is hooked.
"""
import numpy as np
from characters.corrupted_rem_arms_shapes import Surface, along, blade, bone, cuff, diamond, leaf, loft, spine, turned, unit, vein
from characters.corrupted_rem_arms_traced import CROPS, CUFFS, FLECKS, P1, P2, P3L, P3R, SHARDS, SHOULDER
from characters.corrupted_rem_cut import join

# where the cameras stand, seen from a limb at rest: (front view, the game's view). Measured in the poses of corrupted_rem_proof.py
SEEN = dict(LeftArm=((.39,-.79,.47),(.07,-.99,.10)), LeftForeArm=((.35,-.74,.57),(-.30,-.95,.04)), RightArm=((-.55,-.61,.57),(-.65,-.12,.75)), RightForeArm=((-.41,-.60,.69),(-.70,-.11,.71)))
OVER = 1.1, 1.3              # mm the armour sits further out and further forward than it is drawn, so that it lies over the edge of the shawl and its eye clears the cowl in the game's view
EYE = np.array([.19,-.84,.50]), np.array([.93,.24,.11])         # the plane of the shoulder armour: toward the looker, and across to his left

# degrees for each joint of a finger from the knuckle: (across the palm toward the little finger, into the palm). wrist: (toward the little finger, back, roll)
POSES = {
    1: dict(open=dict(wrist=(4,6,-26), thumb=((-4,4),(4,8),(8,12)), index=((-4,8),(-11,12),(-20,8)), middle=((0,5),(-11,12),(-22,8)), ring=((6,2),(-13,12),(-22,8))),
            hook=dict(wrist=(24,8,0), thumb=((-22,0),(4,4),(6,8)), index=((0,-16),(-18,2),(-26,4)), middle=((38,-20),(-32,0),(-32,2)), ring=((94,-24),(-42,0),(-30,0)))),
    2: dict(open=dict(wrist=(12,20,0), thumb=((-12,0),(0,0),(4,0)), index=((-5,0),(-3,0),(-9,0)), middle=((3,0),(-3,0),(-11,0)), ring=((14,0),(-4,0),(-10,0))),
            hook=dict(wrist=(18,8,0), thumb=((-32,0),(8,6),(10,10)), index=((-2,-14),(-10,4),(-12,8)), middle=((24,-18),(-16,4),(-20,8)), ring=((70,-22),(-30,6),(-30,4)))),
    3: dict(open=dict(wrist=(10,22,0), thumb=((-8,0),(0,0),(4,0)), index=((-5,0),(-3,0),(-9,0)), middle=((2,0),(-3,0),(-12,0)), ring=((10,0),(-3,0),(-11,0)), pinky=((21,0),(-3,0),(-8,0))),
            hook=dict(wrist=(14,8,0), thumb=((-24,0),(6,6),(10,10)), index=((-2,-10),(-8,4),(-10,8)), middle=((18,-12),(-12,4),(-14,8)), ring=((38,-14),(-18,4),(-20,6)), pinky=((64,-16),(-26,4),(-26,4)))),
}
INK = .28            # mm: the strong contour lies outside the edge that was traced, so a finger is made that much thinner on either side
def fist(one, two, three):
    """Each finger rolled in by these degrees at its three joints, the thumb over them. A long blade does not fold into the palm: it lies back under the wrist."""
    roll = lambda side: ((side,one),(0,two),(0,three))
    return dict(wrist=(4,0,0), thumb=((14,20),(26,26),(24,20)), index=roll(-2), middle=roll(0), ring=roll(2), pinky=roll(5))


FIST = {1:fist(62,84,50), 2:fist(54,74,34), 3:fist(50,68,28)}
# One long finger out and the others rolled in: a hand that says where.
for _phase,_wrist in ((1,(6,4,-10)),(2,(8,4,0)),(3,(6,4,0))):
    POSES[_phase]['point'] = {**FIST[_phase], 'wrist':_wrist, 'index':((-2,2),(-2,2),(-6,2))}


class Limb:
    """One arm at rest and the same arm in the picture: where a pixel of the picture is on him."""
    def __init__(self, rem, side, traced):
        self.side, self.sign = side, 1. if side=='Left' else -1.
        crop, *joints = traced['bones']
        self.joints = [self.pixel(crop,p) for p in joints]
        self.scale = CROPS[crop][3]
        self.at = [rem.rest[side+n] for n in ('Arm','ForeArm','Hand')]
        self.frames = []
        for k,name in enumerate(('Arm','ForeArm')):
            a = unit(self.at[k+1]-self.at[k])
            n = sum(np.array(c)-a*(np.array(c)@a) for c in SEEN[side+name])
            n = unit(n)
            p = np.cross(n,a)
            self.frames.append((a,p*np.sign(p[0]*self.sign),n))
        self.names = [side+'Arm',side+'ForeArm',side+'Hand']
        self.grown = 1.

    @staticmethod
    def pixel(crop, p):
        x, y, k, _ = CROPS[crop]
        return np.array([x+p[0]/k,y+p[1]/k])

    def flat(self, crop, p, bone=1):
        """Millimetres along a bone from its upper joint and outward from it."""
        o, e = self.joints[bone], self.joints[bone+1]
        a = unit(e-o)
        out = np.array([-a[1],a[0]])
        out *= np.sign(out[0]*self.sign)
        q = (self.pixel(crop,p)-o)/self.scale
        return q@a, q@out

    def flat_(self, at, bone=1):
        """The same for a pixel of the picture itself."""
        crop = next(iter(CROPS))
        x, y, k, _ = CROPS[crop]
        return self.flat(crop,((at[0]-x)*k,(at[1]-y)*k),bone)

    def share(self, crop, p):
        """How much a place belongs to the forearm, 0 to 1, and how far it lies down the arm from the elbow."""
        t, _ = self.flat(crop,p,1)
        k = np.clip((t+1.9)/3.8,0,1)
        return k*k*(3-2*k), t

    def on(self, crop, p, n=0., bone=None):
        """A pixel of a crop as a place of his rest pose, n millimetres toward the looker."""
        k = bone if bone is not None else self.share(crop,p)[0]
        found = 0
        for b,w in ((0,1-k),(1,k)):
            if w:
                t, o = self.flat(crop,p,b)
                a, q, m = self.frames[b]
                found = found+w*(self.at[b]+a*t+q*o+m*n)
        return found

    def line(self, crop, points, n=0., bone=None):
        n = np.broadcast_to(np.asarray(n,float),(len(points),))
        return np.array([self.on(crop,p,h,bone) for p,h in zip(points,n)])

    def palm(self, crop, p, n=0.):
        """The same for the hand, which may be a little larger than it is drawn: a hand that is seen half from the side looks narrower."""
        t, o = self.flat(crop,p,1)
        a, q, m = self.frames[1]
        far = np.linalg.norm(self.at[2]-self.at[1])
        return self.at[2]+(a*(t-far)+q*o*1.1+m*n)*self.grown

    def palms(self, crop, points, n=0.):
        return np.array([self.palm(crop,p,h) for p,h in zip(points,np.broadcast_to(np.asarray(n,float),(len(points),)))])

    def toward(self, k):
        return unit(self.frames[0][2]*(1-k)+self.frames[1][2]*k)


class Kit:
    def __init__(self, rem):
        self.rem, self.hands, self.tied, self.loose, self.cuffs = rem, [], [], [], []
        if rem.phase==1:
            self.arm('Left','P1',P1,('chitin','chitin_dark'),'rim',1.28)
        elif rem.phase==2:
            self.shoulder(self.arm('Left','P2',P2,('chitin','chitin_dark'),None,1.))
        else:
            self.arm('Left','P3L',P3L,('void','void_dark'),None,1.)
            self.arm('Right','P3R',P3R,('void','void_dark'),None,1.)

    # ---- an arm ------------------------------------------------------------------------------------------------------
    def weights(self, shares, limb):
        r = self.rem
        w = np.zeros((len(shares),len(r.bones)))
        w[:,r.index[limb.names[0]]], w[:,r.index[limb.names[1]]] = 1-np.asarray(shares), shares
        return w

    @staticmethod
    def thin(piece, ink):
        """The strong contour grows thin toward the tips, so that a tooth stays a tooth in a small picture."""
        ob = piece.twin or piece.ob
        if ob.modifiers:
            group = ob.vertex_groups.new(name='ink')
            for v in np.unique(np.round(ink,2)):
                group.add([int(i) for i in np.nonzero(np.round(ink,2)==v)[0]],float(v),'REPLACE')
            ob.modifiers['Ink contour'].vertex_group = 'ink'

    def solid(self, name, solids, bind, **more):
        p, f, paints = join(*solids)
        piece = self.rem.part(name,p,f,paints,bind,smooth=0,**more)
        self.thin(piece,np.concatenate([m[3] if len(m)>3 else np.ones(len(m[0])) for m in solids]))
        return piece, p

    def arm(self, side, key, t, paints, rim, grown):
        limb = Limb(self.rem,side,t)
        limb.grown = grown
        light, dark = paints
        # the arm itself
        crop, rings = t['core']
        made, shares = [], []
        for i,(a,b,deep) in enumerate(rings):
            k = np.mean([limb.share(crop,p)[0] for p in (a,b)])
            a, b = limb.on(crop,a,0,k), limb.on(crop,b,0,k)
            c, h, n = (a+b)/2, (b-a)/2, limb.toward(k)*np.linalg.norm(b-a)/2*deep
            h = h*(1-INK/np.linalg.norm(h))
            tilt = 13 if i%2 else -11
            made.append(np.stack([c+h*np.cos(x)+n*np.clip(np.sin(x)*1.22,-1,1) for x in np.radians([0,46+tilt,128+tilt,180,232-tilt,310-tilt])]))
            shares += [k]*6
        core = loft(made,(light,light,dark,dark,light,light),dark)
        self.solid(side+' arm',[core],self.weights(shares,limb),tone=.25)
        # its plates, and the same once more on the far side
        solids, weights = [], []
        crop, leaves = t['leaves']
        for back in (False,True):
            for a,b,(root,tip),ridge,lit in leaves:
                k, _ = limb.share(crop,a[0])
                up, q = limb.toward(k), limb.frames[0][1]*(1-k)+limb.frames[1][1]*k
                rise = np.linspace(0,1,8)
                edges = []
                for e in (a,b):
                    flat = along([np.array(limb.flat(crop,p,1 if k>.5 else 0)) for p in e],8)
                    bone = int(k>.5)
                    f = limb.frames[bone]
                    flat[:,1] *= (1. if self.rem.phase==1 else 1.08)+.12*rise          # seen half from the side a tooth looks shorter: it is longer
                    past = np.abs(flat[-1,1])>1.9
                    flat[:,1] += np.sign(flat[-1,1])*past*rise**2*(.95 if self.rem.phase==1 else .6)
                    edges.append(limb.at[bone]+np.outer(flat[:,0],f[0])+np.outer(flat[:,1],f[1]))
                n = root+(tip-root)*rise**1.25
                ea, eb = edges
                if back:
                    up, n = -up, n*.96
                ea, eb = ea+np.outer(n,up), eb+np.outer(n,up)
                first = (eb-ea).mean(0)@q>0
                made = leaf(*((ea,eb) if first else (eb,ea)),up,ridge,light,dark,rim,'' if back else lit if first else dict(a='b',b='a').get(lit,''),edge=.34 if rim else .2)
                solids.append(made)
                weights.append(self.weights([k]*len(made[0]),limb))
        self.solid(side+' plates',solids,np.concatenate(weights),tone=.2)
        crop, folds = t['folds']
        self.lines(side+' folds',Surface(core),self.weights(shares,limb),[(np.array([limb.on(crop,p) for p in points]),wide,limb.toward(np.mean([limb.share(crop,p)[0] for p in points]))) for points,*wide in folds],dark)
        # veins on what is there now, tied to it
        crop, veins = t['veins']
        ground, held = Surface(core,*solids), np.concatenate([self.weights(shares,limb),*weights])
        self.lines(side+' veins',ground,held,[(np.array([limb.on(crop,p) for p in points]),wide,way*limb.toward(np.mean([limb.share(crop,p)[0] for p in points]))) for way in (1,-1) for points,*wide in veins])
        self.hand(limb,t,light,dark)
        self.ring(limb,key)
        self.flecks(limb,key,t)
        return limb

    def lines(self, name, ground, held, veins, paint='vein'):
        made = [vein(path,wide,ground,n,**(dict(above=-.02,flat=.16) if paint!='vein' else {})) for path,wide,n in veins]
        made = [m for m in made if m]
        p, f, _ = join(*[m[0] for m in made])
        piece = self.rem.part(name,p,f,paint,None,line=.2 if paint=='vein' else 0,outer=0,hull='glow',smooth=0)
        self.thin(piece,np.concatenate([m[0][3] for m in made]))
        tris, share, off = (np.concatenate([m[1][k] for m in made]) for k in range(3))
        self.tied.append((piece,ground.points,held,tris,share,off,np.einsum('nk,nkb->nb',share,held[tris])))

    # ---- a hand ------------------------------------------------------------------------------------------------------
    def hand(self, limb, t, light, dark):
        r = self.rem
        a, p, n = limb.frames[1]
        solids, owners, lines, line_owners = [], [], [], []
        def add(made, owner):
            solids.append(made)
            owners.extend([owner]*len(made[0]))
        crop, rings = t['palm']
        mm = CROPS[crop][2]*limb.scale/limb.grown
        made = []
        for u,v,deep in rings:
            u, v = limb.palm(crop,u), limb.palm(crop,v)
            c, h = (u+v)/2, (v-u)/2
            m = n*np.linalg.norm(h)*deep
            made.append(np.stack([c+h*np.cos(x)+m*np.clip(np.sin(x)*1.2,-1,1) for x in np.radians([0,50,130,180,230,310])]))
        add(loft(made,light,dark),0)
        crop, struts = t['struts']
        for points,wide,high in struts:
            add(spine(along(limb.palms(crop,points,high),5),np.interp(np.linspace(0,1,5),np.linspace(0,1,len(wide)),wide)/mm/2,n,light,dark,p)[0],0)
            if r.phase==3:                 # the sinews of the inside of the hand
                add(spine(along(limb.palms(crop,points,-.55*np.abs(np.array(high))),5),np.interp(np.linspace(0,1,5),np.linspace(0,1,len(wide)),wide)/mm/2*.9,-n,light,dark,p)[0],0)
        palm = Surface(*solids)
        crop, digits = t['digits']
        joints, owner = {}, 1
        shine = dict(glint='rim',strip=.2) if r.phase==1 else {}
        for name,(points,wide,high,mid) in digits.items():
            j, w = limb.palms(crop,points,high), np.maximum(np.array(wide)/mm/2-(.18 if r.phase==2 else INK),.34)
            outer = -p if name=='thumb' else p
            ridges, bellies = [], []
            for k in range(2):
                made, ridge = bone(j[k],j[k+1],w[k],w[k+1],n,light,dark,outer,**shine)
                add(made,owner+k)
                ridges.append(ridge)
                bellies.append(made[0].reshape(-1,len(made[0])//6,3)[:,-2])
            made, ridge = blade(j[2],limb.palm(crop,mid,high[2]*.62+high[3]*.38),j[3],w[2],n,light,dark,outer,**(dict(glint='penumbra') if r.phase==3 else shine))
            add(made,owner+2)
            ridges.append(ridge)
            found_ = self.seams(ridges,w,n,outer)
            if r.phase==3:
                bellies.append(made[0][:-1].reshape(len(ridge)-1,-1,3)[:,-2])
                found_ = [one+two for one,two in zip(found_,self.seams(bellies,w*.9,-n,outer))]
            for k,found in enumerate(found_):
                for s in found:
                    lines.append(s)
                    line_owners.extend([owner+k]*len(s[0]))
            joints[name] = (owner,j[:3])
            owner += 3
        crop, veins = t['handveins']
        for way in (1,-1):
            for points,*wide in veins:
                made = vein(limb.palms(crop,points),wide if way>0 or r.phase==3 else [*wide[:2],.05],palm,way*n,above=.06)
                if not made:
                    continue
                made = made[0]
                lines.append(made)
                line_owners.extend([0]*len(made[0]))
        solids = [(*s[:3],np.asarray(s[3])*(1. if k==0 else .74)) for k,s in enumerate(solids)]
        flesh, q = self.solid(limb.side+' hand',solids,None,tone=.2,line=.38)
        pale = join(*lines)
        self.hands.append(dict(limb=limb,joints=joints,flesh=(flesh,q,np.array(owners)),
                               pale=(r.part(limb.side+' seams',pale[0],pale[1],pale[2],None,line=.14,outer=0,hull='glow' if r.phase>1 else 'line',smooth=0),pale[0],np.array(line_owners))))

    # ---- the cuff and what flew off ------------------------------------------------------------------------------------
    def ring(self, limb, key):
        r = self.rem
        a, p, n = limb.frames[1]
        crop, at, half, high, band, arc, tilt, turn = CUFFS[key]
        mm = CROPS[crop][2]*limb.scale
        made = cuff((half-band)/mm,high/mm,band/mm,arc,n=20 if arc[1]-arc[0]>=360 else 15,depth=.94,jag=.45)
        stand = turned(n,turn*limb.sign)@turned(p,tilt*np.sign(np.cross(p,a)@n))@np.stack([p,n,a],1)
        middle = limb.on(crop,at,0,1)
        name = limb.side+'ForeArm'
        if key=='P1':
            r.part('ring',made[0]@stand.T+middle,made[1],made[2],name,smooth=0,tone=.15)
            return
        piece = r.part(limb.side+' cuff',made[0],made[1],made[2],None,smooth=0,tone=.15)
        self.cuffs.append((piece,made[0],stand,middle,a,p,name,float(len(self.cuffs))))
        crop, shards = SHARDS[key]
        solids = []
        for k,(at,looks,radius,arc,wide) in enumerate(shards):
            x = np.radians(looks)
            o, e = limb.joints[1], limb.joints[2]
            way = np.array([np.cos(x),np.sin(x)])
            along_, out = unit(e-o), np.array([-unit(e-o)[1],unit(e-o)[0]])
            out = out*np.sign(out[0]*limb.sign)
            u = a*(way@along_)+p*(way@out)
            v = np.cross(n,u)
            radius, wide = radius/mm*1.1, wide/mm*1.15
            made = cuff(radius-wide/2,wide*1.25,wide,(-arc/2,arc/2),n=max(2,round(arc/22)),paints=('ringdark','ringlight','ring','ring'),jag=.5)
            points = (made[0]-[radius,0,0])@np.stack([u,v,n],1).T@turned(u,18*(-1)**k).T
            f, q = limb.flat(crop,at)
            self.loose.append((len(solids),limb.at[1]+a*f+p*(q+np.sign(q)*1.5)+n*(1.1,.4,.9,.6)[k%4],name))
            solids.append((points,made[1],made[2]))
        self.float(limb.side+' shards',solids,1.2,outer=.34)

    def flecks(self, limb, key, t):
        if key not in FLECKS:
            return
        solids = []
        for k,(at,half,wide,lean) in enumerate(FLECKS[key]):
            bone = 1 if limb.flat_(at,1)[0]>0 else 0
            a, p, n = limb.frames[bone]
            x = np.radians(lean)
            up, side = -a*np.cos(x)+p*np.sin(x)*limb.sign, p*np.cos(x)+a*np.sin(x)*limb.sign
            solids.append(diamond((0,0,0),up,side,n,half/limb.scale*1.15,wide/limb.scale*1.2,'black' if key=='P2' else 'penumbra'))
            f, o = limb.flat_(at,bone)
            self.loose.append((len(solids)-1,limb.at[bone]+a*f+p*np.sign(o)*max(abs(o)*1.15+.8,4.2)+n*(.6 if k%2 else -.6),limb.names[bone]))
        self.float(limb.side+' flecks',solids,2.2,outer=.3,line=.12)

    def float(self, name, solids, reach, **more):
        """Loose solids, each round its own middle: they hang in the air by the arm and follow it a little late."""
        p, f, paints = join(*solids)
        piece = self.rem.part(name,p,f,paints,None,smooth=0,**more)
        owner = np.repeat(np.arange(len(solids)),[len(s[0]) for s in solids])
        mine, self.loose = self.loose, []
        self.drifting = getattr(self,'drifting',[])+[(name,piece,p,owner,[(place,bone) for _,place,bone in mine],reach)]

    def drift(self, draw):
        """The floating pieces: each bobs on its own beat and lags behind the limb."""
        r = self.rem
        for name,piece,points,owner,places,reach in getattr(self,'drifting',[]):
            side = name.split()[0]
            arm = [(r.joint(side+'Arm'),r.joint(side+'ForeArm'),2.9),(r.joint(side+'ForeArm'),r.joint(side+'Hand'),2.9)]
            laid = np.empty_like(points) if draw else None
            for k,(place,bone) in enumerate(places):
                root = r.joint(bone)
                there = r.put(bone,place[None])[0]
                beat = r.now*.17+k*2.1
                there = there+np.array([0,.22*np.sin(beat*.8),.34*np.sin(beat)])
                held = r.hang(f'{name} {k}',[root,there],(0,0,0),.34,.62,arm)[-1]
                off = held-there
                far = np.linalg.norm(off)
                if far>reach:
                    held = there+off*reach/far
                for p,q,_ in arm:                          # and never through the arm, however that bends
                    t = np.clip((held-p)@(q-p)/max((q-p)@(q-p),1e-9),0,1)
                    out = held-p-t*(q-p)
                    size = max(np.linalg.norm(out),1e-6)
                    if size<3.5:
                        held = held+out*(3.5/size-1)
                if draw:
                    mine = owner==k
                    turn = r.turned(bone)@turned((.3,.2,.9),9*np.sin(beat*.7))
                    laid[mine] = points[mine]@turn.T+held
            if draw:
                piece.lay(laid)

    def seams(self, ridges, w, n, outer):
        """The lines down the ridges of one finger: a thin light edge in phase 1, a pale seam in phase 2, a vein that forks at each knuckle in phase 3. For each bone a list of solids."""
        phase = self.rem.phase
        if phase==1:
            return [[],[],[]]           # there a thin light facet beside the ridge does it
        paint, wide = {2:('vein',.15),3:('vein',.27)}[phase]
        out = []
        for k,ridge in enumerate(ridges):
            line = ridge[1:-1] if k<2 else ridge[1:-2]
            size = np.linspace(wide,wide*(.9 if k<2 else .35),len(line))
            path = line+n*.05
            found = []
            dense = along(path,2*len(path))
            d = np.gradient(dense,axis=0)
            d /= np.linalg.norm(d,axis=1,keepdims=True)
            s = np.cross(d,n)
            s /= np.linalg.norm(s,axis=1,keepdims=True)
            x = np.arange(6)*np.pi/3
            z = np.interp(np.linspace(0,1,len(dense)),np.linspace(0,1,len(size)),size)[:,None,None]/2
            found.append(loft(dense[:,None]+z*(np.cos(x)[None,:,None]*s[:,None]+.6*np.sin(x)[None,:,None]*n),paint))
            if phase==3:
                head = ridge[1]
                for way in (1,-1):
                    corner = head+s[0]*w[k]*.70*way-n*w[k]*.30-d[0]*w[k]*.12
                    fork = along([head+d[0]*w[k]*.35,head+(corner-head)*.55+d[0]*w[k]*.1,corner],5)+n*.05
                    found.append(loft(np.stack([q+wide*h*(np.cos(x)[:,None]*unit(np.cross(s[0]*way,n))+.6*np.sin(x)[:,None]*n) for q,h in zip(fork,(.5,.46,.38,.26,.05))]),paint))
            out.append(found)
        return out

    def posed(self, hand, name):
        """A matrix and a shift for each bone of a hand in a pose, in his rest pose."""
        limb = hand['limb']
        a, p, n = limb.frames[1]
        pose = self.angles(name)
        q = pose.get('wrist',(0,0,0))
        # positive across: toward the little finger, which lies outward on either hand
        across = -limb.sign if np.cross(n,a)@p*limb.sign<0 else limb.sign
        spin = np.sign(np.cross(n,a)@p)
        wrist = turned(n,spin*q[0])@turned(p,-np.sign(np.cross(p,a)@n)*-q[1])@turned(a,q[2])
        out = [(wrist,limb.at[2]-wrist@limb.at[2])]
        for finger,(first,joints) in hand['joints'].items():
            m, t = out[0]
            bends = pose.get(finger,((0,0),)*3)
            for k in range(3):
                d = unit((joints[k+1] if k<2 else joints[2]+(joints[2]-joints[1]))-joints[k])
                into = np.cross(d,-n)
                turn = turned(n,spin*bends[k][0])@turned(into,bends[k][1])
                m, t = m@turn, t+m@(joints[k]-turn@joints[k])
                out.append((m,t))
        return np.array([x[0] for x in out]), np.array([x[1] for x in out])

    def angles(self, name):
        if isinstance(name,tuple):
            one, two, k = name
            one, two = self.angles(one), self.angles(two)
            keys = set(one)|set(two)
            none = lambda key: (0,0,0) if key=='wrist' else ((0,0),)*3
            return {key:(np.array(one.get(key,none(key)))*(1-k)+np.array(two.get(key,none(key)))*k).tolist() for key in keys}
        return FIST[self.rem.phase] if name=='fist' else POSES[self.rem.phase][name]

    def grip(self, limb):
        """What the fingers do if the clip does not say: open on a hanging arm, hooked on one that reaches."""
        r = self.rem
        down = -(r.turned(limb.side+'Hand')@limb.frames[1][0])[2]
        k = float(np.clip((.93-down)/.3,0,1))
        return r.read('left' if limb.side=='Left' else 'right',('open','hook',k*k*(3-2*k)))

    # ---- the shoulder of phase 2 ---------------------------------------------------------------------------------------
    def shoulder(self, limb):
        r = self.rem
        n, across = unit(EYE[0]), EYE[1]
        u = unit(across-n*(across@n))
        v = np.cross(n,u)
        v = v*np.sign(v[2])
        crop, zero = SHOULDER['at']
        mm = CROPS[crop][2]*limb.scale
        def on(p, high=0.):
            x, y = (p[0]-350)*1.2+350-zero[0], (p[1]-370)*1.2+370-zero[1]
            return limb.at[0]+u*(x/mm+OVER[0])-v*y/mm+n*(high+OVER[1])
        light, dark = 'chitin', 'chitin_dark'
        bind = {'LeftShoulder':.45,'LeftArm':.55}
        # the round of the shoulder under the feathers
        c, rings = on((345,390),-.5), []
        for z,wide in ((-3.3,.35),(-2.4,.78),(-.6,1.),(1.2,.95),(2.5,.68),(3.1,.25)):
            x = np.radians(np.arange(8)*45+(14 if len(rings)%2 else -8))
            rings.append(c+n*z+wide*(2.7*np.cos(x)[:,None]*u+2.6*np.sin(x)[:,None]*v))
        solids = [loft(rings,light,dark)]
        crop, leaves = SHOULDER['leaves']
        for back in (False,True):
            for a,b,(root,tip),ridge,_ in leaves:
                if back and tip>1.5:
                    continue
                high = root+(tip-root)*np.linspace(0,1,8)**1.3
                up = n
                if back:
                    high, up = -high*.95, -n
                ea, eb = (along([on(p) for p in e],8)+np.outer(high,n) for e in (a,b))
                low = (ea-eb).mean(0)@v<0          # the dark strip lies on the lower edge
                solids.append(leaf(*((ea,eb) if low else (eb,ea)),up,ridge,light,dark))
        ground = Surface(*solids)
        # the eye: lids in two folds that come to a corner on either side, and a ball that is flat colour
        (at, size) = SHOULDER['eye']
        o, x = on(at,2.2), np.radians(np.arange(16)*22.5)
        size = size/mm
        def fold(wide, high, corner):
            e = 1+corner*np.abs(np.cos(x))**6
            return o+n*high+size*wide*((np.cos(x)*e)[:,None]*u+np.sin(x)[:,None]*v)
        lids = loft([fold(2.9,.1,.34),fold(2.6,1.05,.26),fold(2.1,1.45,.12),fold(1.95,1.2,.14),fold(1.6,1.62,.16),fold(1.34,1.25,.18),fold(1.2,.3,.1)],
                    lambda i,j:(light,dark,'penumbra',light,'penumbra','black')[i],dark)
        ball, rows = o+n*(-.35), 24
        y = np.arange(rows)*2*np.pi/rows
        reach = size*2.05
        angles, paints = (0,8,13,33,36,45,56,80), ('hole','iris','core','core','glow','haze','socket')
        points, faces, used = [ball+n*reach], [], []
        for i,q in enumerate(np.radians(angles[1:])):
            points += list(ball+reach*(np.cos(q)*n+np.sin(q)*(np.cos(y)[:,None]*u+np.sin(y)[:,None]*v)))
        for j in range(rows):
            faces.append((0,1+j,1+(j+1)%rows))
            used.append(paints[0])
            for i in range(len(angles)-2):
                faces.append((1+i*rows+j,1+(i+1)*rows+j,1+(i+1)*rows+(j+1)%rows,1+i*rows+(j+1)%rows))
                used.append(paints[i+1])
        self.solid('shoulder',[*solids,lids],bind,tone=.2)
        r.part('shoulder eye',np.array(points),faces,used,bind,line=0,outer=0,smooth=0)
        crop, veins = SHOULDER['veins']
        made = [vein(np.array([on(p) for p in points]),wide,ground,n,above=.1) for points,*wide in veins]
        made = [m[0] for m in made if m]
        p, f, _ = join(*made)
        self.thin(r.part('shoulder veins',p,f,'vein',bind,line=.2,outer=0,hull='glow',smooth=0),np.concatenate([m[3] for m in made]))

    def move(self, draw):
        self.drift(draw)
        if not draw:
            return
        r = self.rem
        for hand in self.hands:
            m, t = self.posed(hand,self.grip(hand['limb']))
            for piece,points,owner in (hand['flesh'],hand['pale']):
                piece.lay(r.put(hand['limb'].side+'Hand',np.einsum('nij,nj->ni',m[owner],points)+t[owner]))
        for piece,points,held,tris,share,off,weights in self.tied:
            there = r.skin(points,held)
            _, turned_ = r.skin(points[tris[:,0]],weights,off)
            piece.lay(np.einsum('nk,nkj->nj',share,there[tris])+turned_)
        for piece,points,stand,middle,a,p,bone,k in self.cuffs:
            beat = r.now*.13+k*1.9
            m = turned(a,4*np.sin(beat*.8))@turned(p,3*np.sin(beat))@stand
            piece.lay(r.put(bone,points@m.T+middle+a*.16*np.sin(beat)))
