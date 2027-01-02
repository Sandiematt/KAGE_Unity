"""Rem's head, all three phases: face and neck, eyes, grin and cracks, the headband with its moon, knot and two streamers, the hair, and the Hollow mask. Needs Blender.

The face is one unlit black, so that all there is of it is its outline: brow, nose, closed mouth and chin as his side view has them. What lies on it (eyes, grin, veins) is cut out flat and laid a tenth
of a millimetre over it. His hair is in corrupted_rem_head_hair.py, the mask in corrupted_rem_head_mask.py.
"""
import json
from pathlib import Path
import numpy as np
from mathutils import Quaternion
from characters.corrupted_rem_cut import sheet, tube
from characters.corrupted_rem_head_hair import HAIR, LEAN, NAPE_EDGE, NAPE_LINES, nape_place, upright
from characters.corrupted_rem_head_tools import Ribbon, along, decal, disc, filled, moon, pressed, rounded, smooth, stroke, swollen, unit, within
from characters.corrupted_rem_parts import BEHIND

INK = .46           # mm of contour round hair and streamers: these have sharp ends, which a grown hull would blunt

# His face by height: half its width, the line of his profile without the nose, the nose's share, the back of his skull
WIDE = [(72.98,.22),(73.15,.5),(73.5,1.0),(74.0,1.75),(74.5,2.42),(75.0,2.8),(76.0,3.05),(77.0,3.15),(78.5,3.2),(80.0,3.2),(81.2,3.05),(82.2,2.6),(83.0,1.8),(83.5,.9),(83.7,.1)]
AHEAD = [(72.98,-3.72),(73.2,-3.92),(73.9,-4.12),(74.45,-4.4),(74.75,-4.36),(75.1,-4.5),(75.5,-4.5),(76.1,-4.55),(77.4,-4.75),(78.0,-5.05),(78.6,-5.2),(80.0,-5.2),(81.2,-5.0),(82.2,-4.3),(83.0,-3.0),(83.5,-1.6),(83.7,-.4)]
NOSE = [(72,0),(75.2,0),(75.55,.3),(76.0,.95),(76.25,.85),(77.0,.38),(77.7,.1),(78.2,0),(90,0)]
NAPE = [(72.98,-2.5),(73.15,-2.1),(73.5,-1.4),(74.0,.4),(74.5,2.2),(75.5,3.6),(77,4.3),(79,4.7),(81,4.5),(82.2,3.6),(83.0,2.2),(83.5,.9),(83.7,-.2)]
MIDDLE = [(72.95,-2.9),(73.5,-2.0),(74.0,-1.2),(74.5,-.9),(90,-.8)]
SQUARE = 2.45       # 2 is an ellipse; more makes his cheeks flatter and his temples fuller
NECK = [(65.3,3.6,-2.0,3.6),(67.0,3.1,-1.9,3.4),(69.0,2.6,-1.6,3.2),(71.5,2.4,-1.35,3.0),(74.5,2.4,-1.2,2.95),(76.5,2.3,-1.0,2.9)]     # z, half width, front, back


def face(x, z, out=0.):
    """y of his face at x, z, as seen from ahead. out: of a shell that much outside it."""
    x, z = np.asarray(x,float), np.asarray(z,float)
    w, mid = along(z,WIDE)+out, along(z,MIDDLE)
    u = np.clip(np.abs(x)/w,0,.985)
    return mid-(mid-along(z,AHEAD)+out)*(1-u**SQUARE)**(1/SQUARE)-along(z,NOSE)*np.exp(-(x/.5)**2)


def neck(x, z):
    z = np.asarray(z,float)
    t = np.array(NECK)
    w, a, b = (np.interp(z,t[:,0],t[:,k]) for k in (1,2,3))
    return (a+b)/2-(b-a)/2*np.sqrt(np.clip(1-(np.asarray(x)/w)**2,.03,1))


def skull():
    """Head and neck as closed meshes."""
    zs = np.unique(np.concatenate([np.linspace(72.98,83.7,64),[z for z,_ in WIDE]]))
    a = np.linspace(0,2*np.pi,49)[:-1]
    front = np.cos(a)>=0
    rings = []
    for z in zs:
        w, mid, back = along(z,WIDE), along(z,MIDDLE), along(z,NAPE)
        x = w*np.sign(np.sin(a))*np.abs(np.sin(a))**(2/SQUARE)
        x = np.where(front,x,w*np.sin(a))
        y = np.where(front,mid-(mid-along(z,AHEAD))*np.abs(np.cos(a))**(2/SQUARE)-along(z,NOSE)*np.exp(-(x/.5)**2),mid+(back-mid)*np.abs(np.cos(a)))
        rings.append(np.c_[x,y,np.full(len(a),z)])
    def skin(rings):
        k = len(rings[0])
        return np.concatenate(rings), [(i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j) for i in range(len(rings)-1) for j in range(k)]+[tuple(range(k-1,-1,-1)),tuple(range((len(rings)-1)*k,len(rings)*k))]
    t = np.array(NECK)
    throat = []
    for z in np.linspace(65.3,76.5,16):
        w, f, b = (np.interp(z,t[:,0],t[:,k]) for k in (1,2,3))
        throat.append(np.c_[w*np.sin(a),(f+b)/2-(b-f)/2*np.cos(a),np.full(len(a),z)])
    return skin(rings), skin(throat)


KNOT = {1:(-4.95,1.2,79.2),2:(-4.95,1.2,79.2),3:(-4.7,3.3,79.9)}       # in phase 3 it sits behind the flange of the mask
TOWARD = {1:.6,2:1.,3:.8}
ROOT = (-3.7,4.0,78.55), (-3.6,3.9,78.2)       # where the two streamers come out from under the knot


# The band: an oval that stands a little off the head, lower behind than ahead
def band(a, up, off=None):
    """A point of the band. a: radians round his head from the middle of his forehead to his right. up: -1 its lower edge, 1 its upper."""
    off = band.off if off is None else off
    a, up = np.asarray(a,float), np.asarray(up,float)
    s, c = np.sin(a), np.cos(a)
    e = 2/2.3
    x = -(3.2+off)*np.sign(s)*np.abs(s)**e
    y = -.3-(4.95+off)*np.sign(c)*np.abs(c)**e
    low = 78.72-.62*(1-c)/2*1.6+.0*s
    tall = 2.45-.5*(1-c)/2
    return np.stack([x,y,low+tall*(up+1)/2],-1)


band.off = .2


class Kit:
    def __init__(self, rem):
        self.rem, self.phase = rem, rem.phase
        self.off = band.off = .2 if self.phase<3 else .75        # in phase 3 it goes round the mask as well
        head, throat = skull()
        rem.part('face',*head,'black','Head',outer=.45)
        rem.part('neck',*throat,'black',self.collar(throat[0]),outer=.45)
        self.headband()
        self.hair()
        self.eyes()
        self.streamers()

    def collar(self, points):
        """Weights of his neck: the head's above, the chest's under the shawl."""
        z, w = points[:,2], np.zeros((len(points),len(self.rem.bones)))
        up, low = np.clip((z-71)/3.5,0,1), np.clip((68.6-z)/2.4,0,1)
        for bone,share in (('Head',up),('Spine2',low),('Neck',1-up-low)):
            w[:,self.rem.index[bone]] = share
        return w

    def flat(self, name, outline, depth, paint, lift=.12, holes=(), step=.3, bind='Head'):
        points, faces = decal(outline,depth,lift,holes,step)
        return self.rem.part(name,points,faces,paint,bind(points) if callable(bind) else bind,line=0,outer=0)

    # ---- the band ----
    def headband(self):
        a = np.linspace(0,2*np.pi,73)[:-1]
        n = len(a)
        ups = np.linspace(-1,1,7)
        rows = [band(a,np.full(n,u)) for u in ups]+[band(a,np.full(n,u),self.off-.55) for u in ups[::-1]]
        k = len(rows)
        points = np.concatenate(rows)
        faces = [(i*n+j,i*n+(j+1)%n,((i+1)%k)*n+(j+1)%n,((i+1)%k)*n+j) for i in range(k) for j in range(n)]
        ang = (a+np.pi)%(2*np.pi)-np.pi
        # light over his forehead, the hair's shade on both sides of it, and farther round light from above again: every edge a slanted one
        u, far = np.repeat(np.r_[ups,ups[::-1]],n), np.tile(np.abs(ang),k)
        tone = np.clip(np.maximum((.64-.10*u-far)*9,(u-np.maximum(-.3,1.25-(far-.95)*3.2))*4),-1,1)
        self.rem.part('band',points,faces,'violet','Head',tone=tone)
        # the knot on his right
        u, v = np.meshgrid(np.linspace(0,np.pi,13),np.linspace(0,2*np.pi,25)[:-1],indexing='ij')
        ball = np.stack([-np.cos(u)*.7,np.sin(u)*np.cos(v)*1.12,np.sin(u)*np.sin(v)*1.12],-1).reshape(-1,3)
        faces = [(i*24+j,i*24+(j+1)%24,(i+1)*24+(j+1)%24,(i+1)*24+j) for i in range(12) for j in range(24)]
        self.rem.part('knot',ball+KNOT[self.phase],faces,'violet','Head',tone=np.clip((ball[:,2]*.75-ball[:,1]*.5+.25)*4,-1,1))
        # the fold of cloth it ties, between the band and the knot
        points, faces = tube([KNOT[self.phase]+np.array(d) for d in ((2.35,-.3,-.1),(1.35,-.2,-.1),(.2,0,0))],[.8,.8,.66],sides=14,steps=8)
        self.rem.part('knot root',points,faces,'violet','Head',tone=np.clip((points[:,2]-79.15)*3,-1,1))
        # the folds its pull makes beside the knot
        knot = np.arctan2(-KNOT[self.phase][0]/3.4,-(KNOT[self.phase][1]+.3)/5.15)
        self.folds = []
        for i,(away,v0,v1,long) in enumerate(((-.36,.45,.30,.40),(-.36,-.20,-.05,.28),(.36,.35,.15,.40),(.36,-.35,-.2,.34))):
            s_ = np.sign(away)
            flat, faces = sheet(stroke([(knot+away,v0),(knot+away+s_*long*.5,(v0+v1)/2-.05),(knot+away+s_*long,v1)],[.14,.10,0]),(),.05)
            self.folds.append(self.rem.part(f'fold {i}',band(flat[:,0],flat[:,1],self.off+.14),faces,'bruise','Head',line=0,outer=0))
        # the moon: unlit, on the band, where move() slides it toward the eye that looks at him
        self.moon_flat, faces = sheet(moon((0,0),.86,turn=18),(),.12)
        self.moon = self.rem.part('moon',np.c_[self.moon_flat,self.moon_flat[:,:1]*0],faces,'white',None,line=0,outer=0)

    def lay_moon(self):
        turn = self.rem.turned('Head')
        toward = -(turn.T@np.array([1.,0,0]))           # where the camera stands, for his head
        for p in self.folds:
            p.show(toward[0]<-.45)
        yaw = np.arctan2(-toward[0],-toward[1])         # 0 when he looks at us, 90 degrees when we see his right side
        a0 = np.clip(yaw,0,np.pi/2)/(np.pi/2)*.62-.06 if -.3<yaw<2.2 else -.06
        fine = np.linspace(-1.2,1.6,400)
        edge = band(fine,np.zeros(400),self.off)[:,:2]
        far = np.r_[0,np.cumsum(np.linalg.norm(np.diff(edge,axis=0),axis=1))]
        far -= np.interp(a0,fine,far)
        a = np.interp(-self.moon_flat[:,0],far,fine)
        p = band(a,self.moon_flat[:,1]/1.22,self.off+.14)
        self.moon.lay(self.rem.put('Head',p))

    # ---- hair ----
    def hair(self):
        locks, self.mane = HAIR[self.phase](), None
        self.nape(-.4 if self.phase==2 else 0.)
        for name,paint in (('ivory','hair'),('black','forelock'),('gaps','line')):
            if not getattr(locks,name):
                continue
            points, faces, tone, ink = locks.made(name)
            loose = self.phase==3 and name=='ivory'
            piece = self.rem.part('hair '+name,points,faces,paint,None if loose else 'Head',tone=None if name=='gaps' else tone,smooth=60,outer=0,line=0 if name=='gaps' else .26)
            if name!='gaps':
                pressed(piece,ink)
                points, faces = locks.made(name,grow=INK)[:2]
                ink = self.behind('hair ink '+name,points,faces,None if loose else 'Head')
                if loose:
                    self.mane = [(p,np.array(q)) for p,q in ((piece,piece.rest),(ink,points)) if p]

    def nape(self, low=0.):
        """The hair under the band at his nape, one torn piece (NAPE_EDGE)."""
        to = lambda p: np.array([(np.radians(a)*4.1,z+(low if z<75.9 else 0)) for a,z in p])
        edge = rounded(to(NAPE_EDGE),sharp=55)
        flat, faces = sheet(edge,(),.3)
        under = edge[edge[:,1]<78.3]
        under = under[np.argsort(under[:,0])]
        deep = flat[:,1]-np.interp(flat[:,0],under[:,0],under[:,1])
        tone = np.clip((deep-.55-.35*np.clip(75.2+low-np.interp(flat[:,0],under[:,0],under[:,1]),0,2))*2.2,-1,1)
        self.rem.part('nape',nape_place(*flat.T),faces,'hair','Head',thick=.3,line=.26,outer=0,tone=tone)
        for k,(path,wide) in enumerate(NAPE_LINES):
            flat, faces = sheet(stroke(smooth(to(path),8),wide),(),.2)
            p = nape_place(*flat.T)
            out = unit((p-[0,-.3,0])*[1,1,0])
            self.rem.part(f'nape line {k}',p+out*.32,faces,'line','Head',line=0,outer=0)
        flat, faces = filled(swollen(edge,INK,2.2),[],.5)
        self.behind('nape ink',nape_place(*flat.T),faces)

    def sway(self, draw):
        """The mane leans with the wind and with his own movement, all of it as one, the more the higher: one cord up from his crown says how far."""
        rem = self.rem
        up = np.linspace(83.5,98.5,6)
        guide = rem.put('Head',np.c_[up*0,up*0-1.5,up])
        drift = rem.hang('mane',guide,rem.breeze(.85)*np.array([1,1,.15]),stiffness=.3)-guide
        if draw:
            for piece,rest in self.mane:
                piece.lay(rem.put('Head',rest)+np.stack([np.interp(rest[:,2],up,drift[:,k]) for k in range(3)],1))

    def behind(self, name, points, faces, bind='Head'):
        """Ink of his own shape behind the whole of him, where the contour goes, its tips as sharp as what it goes round."""
        if not self.rem.OUTLINE:
            return None
        piece = self.rem.part(name,points,faces,'line',bind,line=0,outer=0)
        piece.ob.location = (BEHIND/1000,0,0)
        return piece

    # ---- eyes, and what has broken open ----
    def eyes(self):
        self.round, self.slits, self.grin, self.shell = [], [], None, []
        if self.phase==3:
            self.hollow()
        elif self.phase==2:
            self.corrupted()
        else:
            self.narrow()

    def narrow(self):
        """The two white eyes of his own face."""
        top, low = smooth([(.78,77.14),(1.05,77.55),(1.55,77.87),(2.1,77.99),(2.75,78.1)],14), smooth([(2.75,78.1),(2.45,77.6),(1.95,77.27),(1.4,77.16),(.78,77.14)],14)
        almond = np.concatenate([top,low[1:-1]])
        self.slit('eye r',almond*[-1,1])
        self.slit('eye l',almond)

    def corrupted(self):
        """Phase 2: the right eye a slit, the left one wide and round, a crack from the headband through it to the neck, and the thin grin."""
        at = lambda path: np.stack(upright(*np.asarray(path,float).T),1)
        slit = at([(-2.72,75.68),(-2.0,75.36),(-1.2,75.1),(-.62,74.8),(-.15,74.4),(-.75,74.6),(-1.3,74.64),(-1.9,74.86),(-2.35,75.22)])
        self.slit('eye r',rounded(slit,sharp=50))
        # the left half of his face is a shade lighter than the right one, violet where the crack glows on it, and the crack itself a pale core with a violet edge
        half = [(.12,78.35),(.35,77.0),(.2,75.3),(.05,74.0),(.0,73.05),(.9,73.45),(1.7,74.05),(2.35,74.6),(2.72,75.2),(2.95,76.2),(3.02,77.2),(3.05,78.35)]
        bruise = [(2.45,78.35),(2.5,77.2),(2.35,76.4),(2.2,75.6),(2.05,74.7),(1.75,74.15),(2.3,74.6),(2.72,75.2),(2.95,76.2),(3.02,77.2),(3.05,78.35)]
        self.veined('crack',half,'half',bruise,[
            (at([(1.95,77.3),(2.02,77.05),(1.9,76.8),(2.1,76.2),(2.45,75.6),(2.6,75.1),(2.95,74.6),(2.95,74.0),(2.85,73.2),(2.6,72.5)]),[.3,.26,.3,.34,.3,.28,.3,.28,.24,.2]),
            (at([(2.93,74.55),(3.2,75.0),(3.5,75.65)]),[.26,.18,0]), (at([(2.6,75.0),(2.52,74.6),(2.5,74.1)]),[.22,.12,0]),
            (at([(1.32,75.3),(1.45,75.6),(1.66,75.9)]),[0,.16,.12]), (at([(3.02,76.35),(3.2,76.65),(3.38,77.1)]),[0,.14,0])],face)
        top = at([(1.25,80.0),(1.6,79.5),(1.78,79.0),(1.7,78.5),(1.95,77.95),(1.87,77.45)])
        self.veined('band crack',stroke(top,[0,.5,.55,.55,.6,.6]),'haze',None,[(top,[0,.17,.22,.24,.28,.26])],lambda x,z: self.brow(x),lift=.14)
        # down the neck and out to his left shoulder
        self.veined('neck crack',[(.2,74.6),(2.2,74.6),(2.25,72.5),(2.3,71),(2.6,69),(2.95,66.5),(-.2,66.5),(.1,69),(.3,71),(.2,72.6)],'black',[(.55,74.6),(2.2,74.6),(2.25,72.5),(2.3,71),(2.6,69),(2.95,66.5),(1.2,66.5),(.7,69.2),(.95,71.2),(.5,72.6)],[
            ([(1.72,74.6),(1.75,73.4),(1.66,72.6),(1.5,71.9),(1.15,71.1),(.95,70.4),(.55,69.4),(.3,68.2)],[.28,.28,.28,.3,.26,.24,.22,.16]),
            ([(1.5,71.95),(1.85,71.2),(1.75,70.5),(2.15,69.6),(2.2,68.8),(2.6,67.9),(2.72,66.6)],[.26,.24,.22,.24,.22,.22,.2]), ([(1.62,72.5),(1.95,72.9),(2.15,73.5)],[.2,.14,0])],neck,bind=self.collar)
        # the grin
        low = smooth(at([(-1.5,73.32),(-.95,72.68),(-.2,72.2),(.5,72.0),(1.1,72.02),(1.6,72.3),(2.1,72.9),(2.72,73.85)]),26)
        high = smooth(at([(2.72,73.85),(2.03,73.16),(1.5,72.72),(1.05,72.5),(.45,72.46),(-.25,72.62),(-.95,72.95),(-1.5,73.32)]),26)
        low, high = low+[0,.1], high[::-1]+[0,.1]
        self.grin = self.strip('grin',low,high,'corona',.34)
        self.wide_eye((1.88,77.38),[(.86,'glow',.9),(.74,'haze',.95),(.60,'white',1.06),(.2,'crack',1.1)],face,.4,side=(.72,77.25))

    def brow(self, x):
        """y of the headband over his forehead."""
        a = np.linspace(-1.3,1.3,200)
        p = band(a,a*0)
        return np.interp(x,p[::-1,0],p[::-1,1])

    def veined(self, name, outline, ground, bruise, veins, depth, lift=.2, bind='Head'):
        """A patch of skin with light breaking out of it, all in one sheet. ground, bruise: its two dark paints. veins: (path, widths) of the pale cores; each gets a violet edge."""
        cores, edges = [], []
        for path,wide in veins:
            wide = np.array(wide,float)
            cores.append(stroke(path,wide))
            edges.append(stroke(path,np.where(wide>0,wide+.26,0)))
        patch = [] if bruise is None else [np.asarray(bruise,float)]
        flat, faces = sheet(outline,(),.3,marks=[*patch,*edges,*cores])
        middle = flat[np.array(faces)].mean(1)
        paints = np.full(len(faces),ground,object)
        for paint,rings in (('bruise',patch),('haze',edges),('vein',cores)):
            for ring in rings:
                paints[within(middle,ring)] = paint
        points = np.c_[flat[:,0],depth(flat[:,0],flat[:,1])-lift,flat[:,1]]
        self.rem.part(name,points,faces,paints.tolist(),bind(points) if callable(bind) else bind,line=0,outer=0)

    def wide_eye(self, centre, rings, depth, out, least=-.1, side=None):
        """A round eye that stands a little out of his face and turns half toward whoever looks at him, so that it stays round from the side. rings: (radius, paint, tall) from the back to the front.
        least: how far it may look away before it is gone. side: where its middle is when we see him from the side, nearer to the nose."""
        places = []
        for x,z in (centre,side or centre):
            places.append((np.array([x,float(depth(x,z)),z]),unit([float(depth(x+.1,z)-depth(x-.1,z))/.2,-1.,0.])))
        x = centre[0]
        for k,(r,paint,tall) in enumerate(rings):
            flat = disc((0,0),r,tall=tall)
            piece = self.rem.part(f'round eye {x:.0f} {k}',np.c_[flat,flat[:,:1]*0],[tuple(range(len(flat)))],paint,None,line=0,outer=0)
            self.round.append((piece,flat,places,out+k*.14,least,.25 if side else 0.))

    def slit(self, name, outline):
        """A slit of an eye, which opens when he is turned to the side: lay_eyes()."""
        flat, faces = sheet(outline,(),.25)
        self.slits.append((self.rem.part(name,np.c_[flat,flat[:,:1]*0],faces,'white',None,line=0,outer=0),flat))

    def strip(self, name, low, high, paint, lift):
        """A band between two lines of as many points, for lay_eyes() to open."""
        n, rows = len(low), 5
        faces = [(i*n+j,i*n+j+1,(i+1)*n+j+1,(i+1)*n+j) for i in range(rows-1) for j in range(n-1)]
        piece = self.rem.part(name,np.zeros((n*rows,3))+np.c_[np.tile(low,(rows,1)),np.zeros(n*rows)],faces,paint,None,line=0,outer=0)
        return piece, low, high, np.linspace(0,1,rows), lift

    def lay_eyes(self):
        """From the side the face is narrow and the game small, so there his eyes open: the slits longer and higher, the round one nearer to his nose, the grin thicker. From ahead all is as drawn."""
        rem = self.rem
        bare = not self.shell or bool(rem.read('maskless',False))
        for piece in self.shell:
            piece.show(not bare)
        for piece,_ in self.slits:
            piece.show(bare)
        toward = -(rem.turned('Head').T@np.array([1.,0,0]))
        yaw = np.degrees(np.arctan2(abs(toward[0]),-toward[1]))
        k = np.clip((yaw-12)/32,0,1)
        k = k*k*(3-2*k)
        for piece,flat in self.slits:
            c = (flat.min(0)+flat.max(0))/2
            p = c+(flat-c)*([1+.30*k,1+.85*k] if c[0]<0 else [1,1+.3*k])+np.array([-np.sign(c[0])*.12,-.24])*k
            piece.lay(rem.put('Head',np.c_[p[:,0],face(p[:,0],p[:,1])-.16,p[:,1]]))
        if self.grin:
            piece, low, high, rows, lift = self.grin
            p = np.concatenate([low+(high-low)*t*(1+.75*k) for t in rows])
            piece.lay(rem.put('Head',np.c_[p[:,0],face(p[:,0],p[:,1])-lift,p[:,1]]))
        for piece,flat,places,out,least,grow in self.round:
            mid, slope = (a+(b-a)*k for a,b in zip(*places))
            piece.show(toward@slope>least and not (self.shell and bare))
            look = unit(slope+.9*toward*[1,1,0])
            across = unit(np.cross([0,0,1.],look))
            piece.lay(rem.put('Head',mid+look*out+(flat[:,:1]*across+flat[:,1:]*np.array([0,0,1.]))*(1+grow*k)))

    def hollow(self):
        """Phase 3: the mask, the dark behind it, its flanges, its shards and two points of light. Under it his own face with its two eyes, for a clip with maskless=True (or one for each exposure)."""
        from characters import corrupted_rem_head_mask as mask
        rem = self.rem
        before = len(rem.pieces)
        points, faces = mask.lining()
        rem.part('mask lining',points,faces,'hole','Head',line=0,outer=0)
        points, faces, paints = mask.shell()
        rem.part('mask',points,faces,paints,'Head',thick=.24,line=.1,outer=0)
        self.behind('mask ink',*mask.ink(INK))
        for side in (-1,1):
            for name,((points,faces,paints),ink) in zip(('flange','shard'),mask.plates(side,INK)):
                rem.part(f'mask {name} {side}',points,faces,paints,'Head',thick=.3,line=.22,outer=0)
                self.behind(f'mask {name} ink {side}',*ink)
            self.wide_eye((2.08*side,75.45),[(.56,'socket',1.),(.44,'iris',1.),(.27,'white',1.)],mask.depth,.12,.3)
        self.shell = rem.pieces[before:]
        self.narrow()

    # ---- streamers ----
    def streamers(self):
        drawn = json.loads((Path(__file__).parent/'corrupted_rem_head_streamers.json').read_text())[str(self.phase)]
        self.ribbons = []
        for k,one in enumerate(drawn):
            r = Ribbon(one['outline'],one['middle'],one['holes'])
            root = r.cord[0]
            d = r.cord-root
            r.guide = np.array(ROOT[k] if self.phase<3 else (-5.0,3.9,80.1-.3*k))+np.c_[d[:,0],-d[:,0]*.95,d[:,1]]
            r.uv, faces = r.cut()
            bins = np.linspace(0,1,15)
            half = np.interp(r.uv[:,1],bins,[np.abs(r.uv[np.abs(r.uv[:,1]-v)<.07,0]).max() for v in bins])
            # its shade: all of it by the knot, then a fold along the lower edge, and one more where it turns
            v = r.uv[:,1]
            reach = -1.1+1.9*np.exp(-(v/.10)**2)+1.05*np.exp(-((v-.33)/.13)**2)+.5*np.exp(-((v-.80)/.08)**2)
            sign = -1 if one.get('over') else 1
            tone = np.clip((sign*r.uv[:,0]/half-reach)*1.6,-1,1)
            zero = np.c_[v*0,v,v*0]
            r.cloth = self.rem.part(f'streamer {k}',zero,faces,'violet',None,thick=.16,outer=0,line=.14,tone=tone)
            r.ink_uv, faces = r.cut(INK*.86)
            r.ink = self.behind(f'streamer ink {k}',np.c_[r.ink_uv,r.ink_uv[:,:1]*0],faces,None)
            self.ribbons.append(r)

    def stream(self, draw):
        rem = self.rem
        out = rem.turned('Head')@np.array([-.70,-.70,.12])
        for k,r in enumerate(self.ribbons):
            cord = rem.hang(f'streamer {k}',rem.put('Head',r.guide),rem.breeze(.45)*np.array([1,1,.5]),stiffness=.34)
            if draw:
                r.cloth.lay(Ribbon.laid(r.uv,cord,out))
                if r.ink:
                    r.ink.lay(Ribbon.laid(r.ink_uv,cord,out))

    # ---- every drawing ----
    def carry(self):
        """How he carries his head, on top of what the clip says: phase 2 leans it to his right, as in the picture, and where his chest is turned further toward us than his head,
        the head goes part of the way after it (TOWARD), so that his eyes, the grin and the mask are seen from the fighting camera."""
        rem, share = self.rem, TOWARD[self.phase]
        at = rem.index['Head']
        yaw = lambda m: np.arctan2(m[0,1],m[1,1])
        more = (yaw(rem.turns[rem.index['Spine2']])-yaw(rem.turns[at])+np.pi)%(2*np.pi)-np.pi
        about = lambda axis, a: np.array(Quaternion(axis,a).to_matrix())
        lean = about((0,1,0),-LEAN*.9) if self.phase==2 else np.eye(3)
        rem.turns[at] = about((0,0,1),-np.clip(more,0,1.2)*share)@rem.turns[at]@lean       # never away from us: with his back half turned he still looks at Kage
        top = rem.index['HeadTop_End']
        rem.at[top] = rem.at[at]+rem.turns[at]@(rem.head_at[top]-rem.head_at[at])

    def move(self, draw):
        self.carry()
        self.stream(draw)
        if self.mane:
            self.sway(draw)
        if draw:
            self.lay_moon()
            self.lay_eyes()
