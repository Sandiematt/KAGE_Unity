"""Rem's waist sash and the ivory cord: a torn violet tail over his right thigh, one round his right side with a longer one under it, twin tails behind him, each with its white slashes, and the knot
with its two tassels. The same in all three phases; in phase III they rise and curl. Needs Blender.

Outlines and slashes are the owner's own, traced by corrupted_rem_sash_trace.py into corrupted_rem_sash.json. Each tail is one flat piece cut with all its tears, laid on a strip of simulated cords.
"""
import json
from pathlib import Path
import numpy as np
from characters.corrupted_rem_cut import catmull, drape, join, sheet, tube

DRAWN = json.loads(Path(__file__).with_name('corrupted_rem_sash.json').read_text())
CORDS, KNOTS = 4, 8             # cords across a tail, points down each
GAP = .55                       # mm a tail lies off the hakama
# how far the wind lifts each tail away behind him at full blow, degrees, and how much of it goes with the thigh it lies on
LIFT = dict(front=16,side=46,backleft=78,backright=60,front3=14,hip3=20,side3=52)
WITH = dict(front=.62,side=.45,backleft=.3,backright=.3,front3=.5,hip3=.1,side3=.3)
CELL = 1.1


class Hull:
    """What of his legs and hips stands nearest to the camera, and farthest from it, at each place of the picture, with slopes that run out past its rim."""
    def __init__(self, points, reach=9):
        y, z = points[:,1], points[:,2]
        self.base = np.array([y.min(),z.min()])-(reach+2)*CELL
        shape = np.ceil((np.array([y.max(),z.max()])-self.base)/CELL).astype(int)+reach+3
        at = tuple(((points[:,1:]-self.base)/CELL).round().astype(int).T)
        self.sides = {}
        for side in (-1,1):
            a = np.full(shape,1e4)
            np.minimum.at(a,at,-side*points[:,0])
            for _ in range(2):
                for axis in (0,1):
                    for way in (1,-1):
                        a = np.minimum(a,np.roll(a,way,axis)+.35)
            for _ in range(reach):
                for axis in (0,1):
                    for way in (1,-1):
                        a = np.minimum(a,np.roll(a,way,axis)+1.5*CELL)
            for _ in range(3):
                a = (a*2+np.roll(a,1,0)+np.roll(a,-1,0)+np.roll(a,1,1)+np.roll(a,-1,1))/6
            self.sides[side] = a

    def outside(self, points, side, gap):
        """Points moved along the camera's axis until they lie on that side of him (-1: toward us), however deep they were."""
        a = self.sides[side]
        at = np.clip((points[:,1:]-self.base)/CELL,0,np.array(a.shape)-1.001)
        i = at.astype(int)
        t = at-i
        limit = (a[i[:,0],i[:,1]]*(1-t[:,0])+a[i[:,0]+1,i[:,1]]*t[:,0])*(1-t[:,1])+(a[i[:,0],i[:,1]+1]*(1-t[:,0])+a[i[:,0]+1,i[:,1]+1]*t[:,0])*t[:,1]-gap
        out = points.copy()
        out[:,0] = -side*np.minimum(-side*points[:,0],limit)
        return out


class Kit:
    def __init__(self, rem):
        self.rem = rem
        # what the cloth lies on: his hakama as it is drawn (the body kit is made before this one), or the sculpt where that kit is left out
        self.worn = [p for p in rem.pieces if p.phase==rem.phase and p.name.split()[0] in ('leg','koshi','cuff')]
        if self.worn:
            self.hull = np.concatenate([p.rest for p in self.worn])
        else:
            skin, _, weights, _, _ = rem.region('hakama','gi','sash')
            low = skin[:,2]<56
            self.hull, self.hull_weights = skin[low], weights[low]
        late = rem.phase==3
        drawn = {n:t for n,t in DRAWN.items() if n.startswith('back') or n.endswith('3')==late}
        self.paint = ('sashlit','sashlitdeep') if late else ('sash','sashdeep')
        self.tails = {name:self.strip(name,t) for name,t in drawn.items() if 'edges' in t}
        self.cloths = []
        for name,t in drawn.items():
            strip = self.tails[t['grid']]
            deeper = dict(under=.9,hip=-.35,under3=.9,hip3=-.35).get(name,0.)
            flat, faces = sheet(t['outline'],t['holes'],.95,t['folds'])
            self.cloths.append((rem.part('sash '+name,np.c_[flat[:,0],np.zeros(len(flat)),flat[:,1]],faces,self.toned(flat,faces,t['folds'],name),None,thick=.26,tone=.28),strip,self.place(strip,flat),deeper))
            marks = []
            for s in t['slashes']:
                f, g = sheet(s[0],s[1:],.5)
                marks.append((np.c_[f[:,0],np.zeros(len(f)),f[:,1]],g))
            if marks:
                p, f, _ = join(*marks)
                # the white lies on both sides of the cloth, so that it shows when a tail turns over
                for side in (1,-1):
                    self.cloths.append((rem.part(f'slashes {name} {side}',p,f,'slash',None,line=0,outer=0),strip,self.place(strip,p[:,[0,2]]),deeper,side))
        self.cord()

    # ---- the tails ----
    def toned(self, flat, faces, folds, name):
        """Dark where the owner painted a fold, light elsewhere: a paint for each face."""
        from characters.corrupted_rem_cut import inside
        rings = [np.array(f) for f in folds]
        return [self.paint[any(inside(flat[list(f)].mean(0),r) for r in rings)] for f in faces]

    def strip(self, name, t):
        """The cords of a tail: where they lie at rest, and how they hang on him."""
        left, right = (np.array(e) for e in t['edges'])
        down = np.linspace(0,1,KNOTS)
        a, b = catmull(down,len(left))@left, catmull(down,len(right))@right
        flat = np.array([a+(b-a)*u for u in np.linspace(0,1,CORDS)])            # cords, knots, (x, z)
        skin = self.hull
        rest = np.zeros((CORDS,KNOTS,3))
        for i in range(CORDS):
            for k in range(KNOTS):
                x, z = flat[i,k]
                near = np.hypot(skin[:,0]-x,skin[:,2]-z)<2.2
                y = (skin[near,1].min() if t['side']<0 else skin[near,1].max()) if near.any() else None
                rest[i,k] = x, np.nan if y is None else y+t['side']*GAP, z
        for i in range(CORDS):
            y = rest[i,:,1]
            bad = np.isnan(y)
            y[bad] = np.interp(np.flatnonzero(bad),np.flatnonzero(~bad),y[~bad]) if not bad.all() else 0
            if name in ('side','side3','hip3'):
                # from before his hip round his side, until it hangs behind him
                v = np.linspace(0,1,KNOTS)
                # it lies slantwise, its outer edge far behind the inner one, so that it is broad from the side as well as from the front
                y[:] = y[0]*(1-v)**1.6+(-.5+11.*(1-i/(CORDS-1)))*v**.75
            y[1:-1] = (y[:-2]+2*y[1:-1]+y[2:])/4
        hips = np.zeros(len(self.rem.bones))
        hips[self.rem.index['Hips']] = 1
        thigh = self.rem.near(rest.reshape(-1,3),('hakama',)).reshape(CORDS,KNOTS,-1)
        share = WITH[name]*np.clip(np.linspace(-.25,1.1,KNOTS),0,1)[None,:,None]
        return dict(name=name,flat=flat,rest=rest,weights=(hips*(1-share)+thigh*share).reshape(-1,len(hips)),side=t['side'],cords=None,phase=sum(map(ord,name)))

    @staticmethod
    def place(strip, flat):
        """Where on the strip (across, down) each point of a drawing lies."""
        fine = np.array([(u,v) for u in np.linspace(0,1,49) for v in np.linspace(0,1,121)])
        there = np.einsum('pi,pj,ijk->pk',catmull(fine[:,0],CORDS),catmull(fine[:,1],KNOTS),strip['flat'])
        out = np.empty((len(flat),2))
        for k,p in enumerate(flat):
            d = ((there-p)**2).sum(1)
            best = np.argpartition(d,4)[:4]
            w = 1/(d[best]+1e-4)
            out[k] = (fine[best]*w[:,None]).sum(0)/w.sum()
        return out

    def blown(self, strip):
        """Where the cords would hang in this drawing: on his hips and his thigh, lifted away behind him by the wind."""
        r = self.rem
        guide = r.skin(strip['rest'].reshape(-1,3),strip['weights']).reshape(CORDS,KNOTS,3)
        k = np.clip((r.wind-.3)/.2,0,1.15)
        rising = .35 if r.phase==3 else 0.
        # never past level with the ground: a tail that stands out straight reads as a stick
        angle = np.radians(min(74.,LIFT[strip['name']]*(k+rising)))
        v = np.linspace(0,1,KNOTS)
        sway = .07*np.sin(r.now*.23+strip['phase'])+.05*np.sin(r.now*.41+strip['phase']*2)
        out = guide.copy()
        # on the side of him that we do not see, phase III's long curl would show under his hem alone, like a third foot: there it is gathered up
        gather = 1-.5*np.clip((r.turned('Hips')@np.array([-1.,0,0]))[0]*2.5,0,1) if strip['name']=='side3' else 1.
        for j in range(1,KNOTS):
            step = (guide[:,j]-guide[:,j-1])*gather
            a = angle*min(1,v[j]*1.7)+(sway+.13*np.sin(v[j]*5.5+r.now*.2+strip['phase']))*(k*.9+rising*1.6)
            c, s = np.cos(a), np.sin(a)
            out[:,j] = out[:,j-1]+np.stack([step[:,0]*(1-.25*min(1,k)),step[:,1]*c-step[:,2]*s,step[:,1]*s+step[:,2]*c],1)
        # A tail that is blown level would be seen from its edge, as a stick. It twists as it rises and shows its breadth.
        u = np.linspace(-.5,.5,CORDS)            # its long outer edge below, so that the torn end reads as cloth and not as a beak
        for j in range(1,KNOTS):
            wide = np.linalg.norm(guide[-1,j]-guide[0,j])
            rise = np.sin(min(angle,np.radians(LIFT[strip['name']])*k)*min(1,v[j]*1.7))*min(1,v[j]*2.2)
            middle = out[:,j].mean(0)
            out[:,j] = middle+(out[:,j]-middle)*(1-.55*rise)
            out[:,j,2] += u*wide*.95*rise
        return out

    # ---- the ivory cord ----
    def cord(self):
        rem = self.rem
        at = lambda x,y,deep: np.array([(x-541)/16.97,deep,(1497-y)/16.97])
        def rope(path, radius, turns, steps=28, sides=10):
            """A laid cord: a round tube with the thin dark lines of its lay winding round it."""
            p = np.array([at(*q) for q in path])
            body = tube(p,lambda t: radius,sides=sides,steps=steps)
            line = catmull(np.linspace(0,1,90),len(p))@p
            along = np.gradient(line,axis=0)
            along /= np.linalg.norm(along,axis=1,keepdims=True)
            u = np.cross(along,[.13,1.,.2])
            u /= np.linalg.norm(u,axis=1,keepdims=True)
            w = np.cross(along,u)
            a = np.linspace(0,2*np.pi*turns,90)[:,None]
            lay = line+(u*np.cos(a)+w*np.sin(a))*radius*1.005
            return body, tube(lay,lambda t: .065,sides=4,steps=90)
        front = self.waist_front()
        d = front-1.0
        knot = [rope([(606,606,d+.35),(618,617,d+.2),(617,632,d+.1),(607,644,d+.1),(590,649,d+.25),(578,645,d+.4)],.56,4.5),
                rope([(590,614,d-.1),(577,606,d-.35),(564,613,d-.45),(559,626,d-.4),(564,640,d-.25),(577,649,d+.1)],.58,4.5),
                rope([(570,606,d+.2),(580,599,d-.45),(592,599,d-.75),(600,609,d-.75),(599,622,d-.45),(592,633,d+.1)],.60,4.)]
        p, f, c = join(*[(a[0],a[1],'rope') for a,_ in knot])
        rem.part('knot',p,f,c,'Hips',smooth=60)
        p, f, c = join(*[(b[0],b[1],'line') for _,b in knot])
        rem.part('knot lay',p,f,c,'Hips',line=0,outer=0)
        # two ends hang from it, each with a bound bead and a tassel
        self.ends = []
        for name,path,bead,tip,wide in (('near',[(584,626),(579,676),(577,727)],(577,739),(574,823),1.22),('far',[(602,650),(609,706),(616,768)],(616,780),(616,873),1.42)):
            line = np.array([at(x,y,d-.35 if name=='near' else d-.05) for x,y in path])
            b, t = at(*bead,d-.25), at(*tip,d-.1)
            guide = np.array([*(catmull(np.linspace(0,1,5),3)@line),b,b+(t-b)*.5,t])
            z0 = guide[0].copy()
            length = np.r_[0,np.cumsum(np.linalg.norm(np.diff(guide,axis=0),axis=1))]
            self.ends.append(dict(name=name,guide=guide,length=length,pieces=self.tassel(name,length,wide),root=z0))

    def tassel(self, name, length, wide):
        """One end, modelled straight down from its root along -z: laid cord, bead, and a skirt of threads cut flat at the bottom."""
        rem, out = self.rem, []
        down = lambda s: np.array([0,0,-s])
        cord_end, bead, tip = length[4], length[5], length[7]
        straight = np.array([down(s) for s in np.linspace(0,cord_end+.2,8)])
        out.append((rem.part('cord '+name,*tube(straight,lambda t: .47,sides=10,steps=14),'rope',None,smooth=60),None))
        a = np.linspace(0,2*np.pi*(cord_end/1.35),120)
        lay = np.c_[.475*np.cos(a),.475*np.sin(a),-np.linspace(0,cord_end,120)]
        out.append((rem.part('cord lay '+name,*tube(lay,lambda t: .06,sides=4,steps=120),'line',None,line=0,outer=0),None))
        rings = [(-.62,.55),(-.5,.74),(-.12,.78),(-.02,.66),(.08,.78),(.46,.74),(.6,.5)]
        p = np.concatenate([[(r*np.cos(k),r*np.sin(k),-(bead+s)) for k in np.linspace(0,2*np.pi,14,endpoint=False)] for s,r in rings])
        f = [(i*14+j,i*14+(j+1)%14,(i+1)*14+(j+1)%14,(i+1)*14+j) for i in range(len(rings)-1) for j in range(14)]+[tuple(range(13,-1,-1)),tuple(range(len(p)-14,len(p)))]
        out.append((rem.part('bead '+name,p,f,'rope',None,smooth=70),None))
        top, sides = bead+.5, 24
        rows = np.linspace(0,1,8)
        p = np.concatenate([[((.5+(wide-.5)*v**.8)*np.cos(k),(.5+(wide-.5)*v**.8)*np.sin(k),-(top+(tip-top)*v)) for k in np.linspace(0,2*np.pi,sides,endpoint=False)] for v in rows])
        f = [(i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j) for i in range(7) for j in range(sides)]+[tuple(range(sides-1,-1,-1)),tuple(range(len(p)-sides,len(p)))]
        out.append((rem.part('threads '+name,p,f,'rope',None,smooth=70),None))
        lines = []
        for j,k in enumerate(np.linspace(.2,2*np.pi+.2,9,endpoint=False)):
            v = np.linspace(.12 if j%2 else .02,1,8)
            q = np.c_[(.5+(wide-.5)*v**.8+.05)*np.cos(k),(.5+(wide-.5)*v**.8+.05)*np.sin(k),-(top+(tip-top)*v)]
            lines.append((*tube(q,[.03,.085,.1,.085],sides=4),'line'))
        p, f, c = join(*lines)
        out.append((rem.part('thread lines '+name,p,f,c,None,line=0,outer=0),None))
        return [(piece,read(piece)) for piece,_ in out]

    def waist_front(self):
        skin = self.hull
        here = (abs(skin[:,0]-2.9)<2.5)&(abs(skin[:,2]-49.)<2)
        return min(-7.6,float(np.percentile(skin[here,1],6))-.9) if here.any() else -7.6

    # ---- a step ----
    def move(self, draw):
        r = self.rem
        force = r.breeze(.55)
        if r.phase==3:
            force = force+np.array([0,.03,.16])
        bodies = r.limbs(8.6,3.9,7.5)
        for strip in self.tails.values():
            guide = self.blown(strip)
            strip['cords'] = np.array([r.hang(f'sash {strip["name"]} {i}',g,force,.34,.62,[] if strip['name'].startswith('front') else bodies[:3] if strip['name']=='backleft' else [bodies[0],*bodies[3:]]) for i,g in enumerate(guide)])
        for end in self.ends:
            # a hanging thing hangs: it turns about with his hips and does not lean with them
            turn = r.turned('Hips')
            way = np.arctan2(turn[0,1],turn[1,1])
            c, s = np.cos(way), np.sin(way)
            guide = r.put('Hips',end['guide'][:1])+(end['guide']-end['guide'][0])@np.array([[c,-s,0],[s,c,0],[0,0,1.]])
            if r.phase==3:
                guide = guide+np.array([0,1.2,.5])*np.linspace(0,1,len(guide))[:,None]**1.5
            knee = np.array([0.,-.25,0])*np.linspace(0,1,len(guide))[:,None]
            end['now'] = r.hang('tassel '+end['name'],guide+knee,r.breeze(.35)*[1,.5,1],.3,.66)
        if not draw:
            return
        hull = Hull(np.concatenate([r.skin(p.rest,p.weights) for p in self.worn]) if self.worn else r.skin(self.hull,self.hull_weights))
        back = r.turned('Hips')@np.array([0,1.,0])
        for strip in self.tails.values():
            # which side of him this tail is on, seen from the camera
            out = back*strip['side'] if strip['name'] not in ('side','side3','hip3') else r.turned('Hips')@np.array([-1.,0,0])
            strip['near'] = -1 if out[0]<-.12 else 1 if out[0]>.12 else 0
            strip['way'] = out
        for piece,strip,place,deeper,*side in self.cloths:
            p = drape(place,strip['cords'])
            near = strip['near']
            if near:
                p = hull.outside(p,near,GAP)
                p[:,0] += -near*deeper*.9
            else:
                p -= strip['way']*deeper*.8
            if side:
                n = self.across(strip,place)
                p += n*side[0]*.30
            piece.lay(p)
        for end in self.ends:
            self.hangs(end,hull)

    def across(self, strip, place):
        """The normals of a tail at these places."""
        e = .03
        u, v = place.copy(), place.copy()
        u[:,0] = np.clip(u[:,0]+e,0,1)
        v[:,1] = np.clip(v[:,1]+e,0,1)
        u0, v0 = place.copy(), place.copy()
        u0[:,0] = np.clip(u0[:,0]-e,0,1)
        v0[:,1] = np.clip(v0[:,1]-e,0,1)
        c = strip['cords']
        n = np.cross(drape(u,c)-drape(u0,c),drape(v,c)-drape(v0,c))
        return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)

    def hangs(self, end, hull):
        """Bend the straight model of a tassel along its chain."""
        line, length = end['now'].copy(), end['length']
        out = self.rem.turned('Hips')@np.array([0,-1.,0])
        if abs(out[0])>.12:
            line[1:] = hull.outside(line[1:],-1 if out[0]<0 else 1,1.35)
        fine = np.linspace(0,1,60)
        w = catmull(fine,len(line))
        path, far = w@line, w@length
        along = np.gradient(path,axis=0)
        along /= np.linalg.norm(along,axis=1,keepdims=True)
        ahead = np.array([0,-1.,0]) if abs(out[1])>.5 else out
        side = np.cross(along,ahead)
        side /= np.linalg.norm(side,axis=1,keepdims=True)
        front = np.cross(side,along)
        for piece,model in end['pieces']:
            s = np.clip(np.interp(-model[:,2],far,np.arange(60)),0,58.999)
            i = s.astype(int)
            t = (s-i)[:,None]
            mix = lambda a: a[i]*(1-t)+a[i+1]*t
            piece.lay(mix(path)+mix(side)*model[:,:1]+mix(front)*model[:,1:2])


def read(piece):
    p = np.empty(len(piece.ob.data.vertices)*3,np.float32)
    piece.ob.data.vertices.foreach_get('co',p)
    return p.reshape(-1,3).astype(float)
