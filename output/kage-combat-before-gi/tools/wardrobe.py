"""Armour built from the catalogue in parts.py, on the shared Mixamo skeleton.

Everything here is optional, and it mixes with the soft parts of cloth.py that Kage wears: a character can
have plates over a kosode, a robe under a sode, or no plates at all.

Shapes are flat cut-outs in the picture plane, like Kage's head and legs, fixed to bones or hung on
chains. The cuirass wraps the trunk, so its lacing turns with the body. Millimetres, as in costume.py.

A character module gives:
  paint   {name: sRGB}. The catalogue uses the names in characters/order_ironclad.py
  px      millimetres per painting pixel
  head    pieces and plates over the skull, back to front. A piece named GLOWING_EYE carries the eye
  throat  pieces fixed to the neck
  trunk   cuirass: rows, lace count, and (half width, front, back) of the waist, chest and shoulders
  limbs   thigh, shin, boot, sleeve, forearm, hand: lists of pieces
  sode    the shoulder plate
  hung    [dict(kind plate or piece, part, angle round the waist, root px, axis px, length px, ...)]
  belt    rope paths, knot and tassel
  soft    parts of cloth.py: torso, sleeves, sash, trousers (True), robe (dict: length, whorls). dye maps their
          paint names to the character's. sleeves replace the sleeve, forearm and hand pieces of limbs
  tails   scarves, ponytails, cloak ties: the fields over cloth.KAGE_SCARF, plus root (a bone), a layer from
          NEAR or FAR in place of depth, and dye
  locks   [(root, tip, half width)] in painting px. Head pieces marked hair=True bend with them
"""
import math
from contextlib import contextmanager
import parts
from mathutils import Vector as V
from cloth import SOFT_PAINT, SoftParts, lock_weights
from costume import Y, Z, grow, sample

NOMINAL = .8*1.07       # Kage's ink times his size: divide by a fighter's size for the same width on screen
JOINTS = dict(head=(800,330), neck=(800,335), hips=(880,560), shoulder=(905,330), elbow=(955,485), wrist=(842,556),
              grip=(800,580), thigh=(858,590), knee=(672,732), ankle=(728,888))
# Lowest reach of the body round each bone, for lying down, mm.
BULK = (('Hips',9.5),('Spine1',11),('Head',8.5),('LeftForeArm',4),('RightForeArm',4),('LeftLeg',6),('RightLeg',6),
        ('LeftHand',3),('RightHand',3))
# Distance of every layer from the hips toward the camera, mm. Depth is free in a side view.
NEAR = dict(leg=7, boot=12, robe=14.5, cloth=17, plate=21, belt=26, throat=29, arm=33, sode=38, head=44, tail=41, fore=58, weapon=63, hand=66)
FAR = dict(tail=-36, leg=-28, boot=-24, robe=-21.5, cloth=-33, plate=-20, arm=-18, sode=-15, fore=-11, weapon=-8.5, hand=-7)
STEP = .1               # between the layers of one piece


def turned(v, a):
    c, s = math.cos(a), math.sin(a)
    return v[0]*c-v[1]*s, v[0]*s+v[1]*c


def softened(points, rounds=2):
    """Catmull-Rom midpoints round a closed outline. Corners sharper than 65 degrees stay sharp."""
    sharp = []
    n = len(points)
    for i,p in enumerate(points):
        a, b = points[i-1], points[(i+1)%n]
        u, v = (p[0]-a[0],p[1]-a[1]), (b[0]-p[0],b[1]-p[1])
        sharp.append(abs(math.atan2(u[0]*v[1]-u[1]*v[0],u[0]*v[0]+u[1]*v[1]))>math.radians(65))
    for _ in range(rounds):
        out, keep, n = [], [], len(points)
        for i,p in enumerate(points):
            q = points[(i+1)%n]
            a = tuple(2*s-t for s,t in zip(p,q)) if sharp[i] else points[i-1]
            b = tuple(2*t-s for s,t in zip(p,q)) if sharp[(i+1)%n] else points[(i+2)%n]
            out += [p, tuple((s+t)*.5625-(u+v)*.0625 for s,t,u,v in zip(p,q,a,b))]
            keep += [sharp[i],False]
        points, sharp = out, keep
    return points


def aim(v):
    """Angle of a world vector in the picture plane, 0 forward and 90 degrees up."""
    return math.atan2(v.z,-v.y)


class ArmorCostume(SoftParts):
    def __init__(self, rig, body, emission, who):
        super().__init__(rig,body,emission,{**SOFT_PAINT,**who['paint']},NOMINAL/who['size'])
        self.who = who = {'shoulder':(0,0),'skull':(0,0),**who}
        self.px = who['px']
        self.soft = who.get('soft',{})
        robe = self.soft.get('robe') or {}
        self.coat_length = robe.get('length',self.coat_length)
        self.whorls = robe.get('whorls',False)

    # ---- drawing ------------------------------------------------------------
    def rigid(self, origin, anchor, turn, depth, flip=1, scale=1):
        """Painting pixels to the world, fixed at a point and turned by an angle."""
        def place(p, lift=0):
            f, u = turned(((anchor[0]-p[0])*self.px*scale,(anchor[1]-p[1])*self.px*scale),turn)
            return V((depth-lift, origin.y-f*flip, origin.z+u))
        return place

    def between(self, a, b, pa, pb, depth, flip=1, least=.55):
        """Painting pixels to a limb: pa sits on joint a and pb on joint b. Foreshortens, but never to nothing."""
        d = b-a
        d.x = 0
        length = d.length
        along = V((0,d.y,d.z))/length if length>.8 else -Z
        drawn = math.hypot(pb[0]-pa[0],pb[1]-pa[1])
        axis = ((pa[0]-pb[0])/drawn,(pa[1]-pb[1])/drawn)
        ratio = min(1.3,max(least,length/(drawn*self.px)))
        middle = (a+b)*.5
        across = V((0,along.z,-along.y))        # along turned a quarter toward the front, in (forward, up)
        def place(p, lift=0):
            f, u = pa[0]-p[0], pa[1]-p[1]
            t, w = f*axis[0]+u*axis[1], -f*axis[1]+u*axis[0]
            q = middle+along*((t-drawn/2)*self.px*ratio)+across*(w*self.px*flip)
            return V((depth-lift,q.y,q.z))
        return place

    def bending(self, path, root, axis, length, depth, squash=1):
        """Painting pixels to a hanging sheet: axis is its direction in the painting, length its reach in px."""
        n = math.hypot(*axis)
        ax = (axis[0]/n,axis[1]/n)
        def place(p, lift=0):
            f, u = p[0]-root[0], p[1]-root[1]
            t, w = f*ax[0]+u*ax[1], f*ax[1]-u*ax[0]
            k = t/length
            tangent = sample(path,min(1,k)+.12)-sample(path,max(0,min(1,k))-.12)
            tangent.x = 0
            tangent = tangent.normalized() if tangent.length>.01 else -Z
            q = sample(path,k)+V((0,-tangent.z,tangent.y))*(w*self.px*squash)
            return V((depth-lift,q.y,q.z))
        return place

    def draw(self, name, piece, place, lift=0):
        """One piece as one mesh: ink, fill, marks and edge lights, each a little nearer the camera."""
        shape = [(float(x),float(y)) for x,y in piece['shape']]
        double = 1
        if piece['soft']:
            shape, double = softened(shape), 4
        verts, faces, colors = [], [], []
        def add(points, paint, level):
            faces.append(tuple(range(len(verts),len(verts)+len(points))))
            verts.extend(V((level.x,y,z)) for y,z in points)
            colors.append(paint)
        def flat(points):
            return [(q.y,q.z) for q in (place(p) for p in points)]
        def level(k):
            return place(shape[0],lift+k*STEP)
        outline = flat(shape)
        if piece['line']:
            add(grow(outline,piece['line']*self.ink),'seam',level(0))
        add(outline,piece['paint'],level(1))
        for paint,points in piece['marks']:
            add(flat(points),paint,level(2))
        n = len(shape)
        for a,b,width,paint in piece['rims']:
            run = [i%n for i in range(a*double,b*double+1)] if b>a else [a*double,(a*double+1)%n]
            if b>=len(piece['shape']):
                run = [i%n for i in range(a*double,n+1)]
            inner = grow(outline,-width*self.px)
            # Thin out at both ends, so the light reads as a brush stroke.
            for i,(u,v) in enumerate(zip(run,run[1:])):
                last = len(run)-1
                fade = lambda k: 1 if last<3 else min(1,.35+1.3*min(k,last-k)/last*2)
                mix = lambda k,s: tuple(o+(q-o)*s for o,q in zip(outline[k],inner[k]))
                add([outline[u],outline[v],mix(v,fade(i+1)),mix(u,fade(i))],paint,level(3))
        self.surface(name,'Hips',verts,faces,colors)

    @contextmanager
    def laid(self, pivot=0., scale=1., target=None, dye=None):
        """Draw soft parts in a character's paints, squeezed in depth and laid on one of its layers."""
        self.dye = {**self.soft.get('dye',{}),**(dye or {})}
        self.stack = None if target is None else (pivot,scale,target)
        try:
            yield
        finally:
            self.dye, self.stack = {}, None

    def sway(self, travel, frame, wind, speed):
        """Swing the hair locks. Returns how far each tip hangs from where it was drawn, in the world."""
        locks = self.who.get('locks',())
        if not locks:
            return []
        place = self.head_place(0,travel)[0]
        drifts = []
        for j,(root,tip,_) in enumerate(locks):
            guide = [place((root[0]+(tip[0]-root[0])*i/4,root[1]+(tip[1]-root[1])*i/4)) for i in range(5)]
            arm = (guide[-1]-guide[0]).length
            flex = min(1,arm/9)
            gust = .34*wind+.3*math.sin(frame*.29+j*.7)
            path = self.solve('Lock '+str(j),guide,V((0,.3+speed*.42,gust*.8+speed*.5))*flex,.36,.62)
            drift = path[-1]-guide[-1]
            limit = arm*(.08+.11*min(1,speed))
            if drift.length>limit:
                drift *= limit/drift.length
            drifts.append(drift)
        return drifts

    def paint_on(self, name, part, place, lift=0):
        """A plate, or a list of pieces, back to front. Returns how much depth it took."""
        if isinstance(part,dict):
            self.lames(name,part,place,lift)
            return 1.2
        for k,p in enumerate(part):
            self.draw(f'{name} {k}',p,place,lift+k*5*STEP)
        return len(part)*5*STEP

    def lames(self, name, plate, place, lift=0, columns=10):
        """Laced armour: every lame is a curved band with a lit lip, hairline joints and silk ties."""
        rows, sag = plate['rows'], plate['sag']
        verts, faces, colors = [], [], []
        def at(row, u, v):
            (ax,ay),(bx,by),(cx,cy),(dx,dy) = row
            x = (ax+(bx-ax)*u)*(1-v)+(dx+(cx-dx)*u)*v
            y = (ay+(by-ay)*u)*(1-v)+(dy+(cy-dy)*u)*v
            return x, y+sag*4*u*(1-u)
        def add(points, paint, level):
            faces.append(tuple(range(len(verts),len(verts)+len(points))))
            verts.extend(place(p,level) for p in points)
            colors.append(paint)
        def band(row, v0, v1, paint, level, u0=0., u1=1.):
            for i in range(columns):
                a, b = u0+(u1-u0)*i/columns, u0+(u1-u0)*(i+1)/columns
                add([at(row,a,v0),at(row,b,v0),at(row,b,v1),at(row,a,v1)],paint,level)
        ink = .6*self.ink/self.px
        for i,row in enumerate(rows):
            # An upper lame lies over the one below it.
            base = lift+(len(rows)-1-i)*.3
            (ax,ay),(bx,by),(cx,cy),(dx,dy) = row
            tall = math.hypot((ax+bx-cx-dx)/2,(ay+by-cy-dy)/2)
            wide = math.hypot((ax+dx-bx-cx)/2,(ay+dy-by-cy)/2)
            iu, iv = ink/wide, ink/tall
            band(row,-iv,1+iv,'seam',base,-iu,1+iu)
            band(row,0,1,'lacquer',base+.05)
            band(row,0,.24,'dark',base+.09)
            last = i==len(rows)-1
            if last and plate['hem']:
                band(row,1-13/tall,1,plate['hem'],base+.13)
                band(row,1-13/tall-1.6/tall,1-13/tall,'seam',base+.13)
            else:
                band(row,1-3.2/tall,1,plate['lip'],base+.13)
            for side,paint in ((0,plate['front']),(1,plate['back'])):
                if paint:
                    w = 4/wide
                    add([at(row,side,0),at(row,side,1),at(row,abs(side-w),1),at(row,abs(side-w),0)],paint,base+.16)
            n = plate['lace']
            tw, th = plate['size']
            for k in range(n):
                u = (k+.62)/(n+.2)
                if k:
                    j = k/n
                    add([at(row,j,.05),at(row,j+1.5/wide,.05),at(row,j+1.5/wide,.92),at(row,j,.92)],'seam',base+.1)
                x, y = at(row,u,.5)
                drop = -6 if last and plate['hem'] else 0
                def tie(g):
                    w, h = tw/2+g, th/2+g
                    return [(x-w-1.5,y-h+drop),(x+w-1.5,y-h+drop),(x+w+1.5,y+h+drop),(x-w+1.5,y+h+drop)]
                add(tie(1.7),'seam',base+.19)
                add(tie(0),'crimson',base+.22)
        self.surface(name,'Hips',verts,faces,colors)

    def rope(self, name, path, width, lift):
        """A twisted cord along world points."""
        verts, faces, colors = [], [], []
        n = max(4,round(sum((a-b).length for a,b in zip(path,path[1:]))/.55))
        n = self.counts.setdefault(name,n)
        half, ink = width/2, .55*self.ink
        def cross(t, w, level):
            tangent = sample(path,min(1,t+.03))-sample(path,max(0,t-.03))
            tangent.x = 0
            tangent = tangent.normalized() if tangent.length>.01 else -Z
            q = sample(path,t)+V((0,-tangent.z,tangent.y))*w
            return V((q.x-lift-level,q.y,q.z))
        def quad(points, paint):
            faces.append(tuple(range(len(verts),len(verts)+4)))
            verts.extend(points)
            colors.append(paint)
        for i in range(n):
            a, b = i/n, (i+1)/n
            swell = lambda t: half*(1+.1*abs(math.sin(t*n*math.pi/3)))
            quad([cross(a,-swell(a)-ink,0),cross(b,-swell(b)-ink,0),cross(b,swell(b)+ink,0),cross(a,swell(a)+ink,0)],'seam')
            quad([cross(a,-swell(a),.1),cross(b,-swell(b),.1),cross(b,swell(b),.1),cross(a,swell(a),.1)],'crimson')
            quad([cross(a,half*.35,.2),cross(b,half*.35,.2),cross(b,half*.8,.2),cross(a,half*.8,.2)],'rose' if i%3 else 'crimson')
            if i%3==0:
                quad([cross(a,-half,.3),cross(min(1,a+.4/n),-half,.3),cross(min(1,a+1.7/n),half,.3),cross(min(1,a+1.3/n),half,.3)],'wine')
        self.surface(name,'Hips',verts,faces,colors)

    # ---- the body -------------------------------------------------------------
    def reset(self):
        super().reset()
        self.counts = getattr(self,'counts',{})

    def leg(self, side):
        return [self.position(side+n) for n in ('UpLeg','Leg','Foot')]

    def boot(self, side):
        """Ankle, turn and facing of a boot, from the way the foot points."""
        ahead = self.frame(side+'Foot')@-Y
        flip = -1 if ahead.y>.25 else 1
        across = math.hypot(ahead.y,ahead.z)
        turn = math.atan2(ahead.z,abs(ahead.y)) if across>.35 else 0
        return self.position(side+'Foot'), turn, flip

    def sole(self, ankle, turn, flip):
        place = self.rigid(ankle,JOINTS['ankle'],turn,0,flip)
        return min(place(p).z for part in self.who['limbs']['boot'] for p in part['shape'])

    def stand(self, side):
        """boot(), moved up or down onto the deck when it is close to it."""
        ankle, turn, flip = self.boot(side)
        gap = self.sole(ankle,turn,flip)-.6*self.ink
        if gap<0 or self.clip.get('head')=='free' and gap<7:
            ankle = ankle-Z*gap
        return ankle, turn, flip

    def measure(self):
        """Lowest boot point, lowest body point (metres) and both calves (mm, right first)."""
        lows, flat = [], []
        for side in ('Right','Left'):
            spot = self.boot(side)
            lows.append(self.sole(*spot))
            flat.append(abs(spot[1]))
        # The flatter boot carries him. A lifted heel drives its long painted toe lower than the
        # source foot, so stand() raises that boot onto the deck instead.
        planted = lows[flat.index(min(flat))]
        if planted-min(lows)<4:
            lows = [planted]
        trunk = min(self.position(name).z-r for name,r in BULK)
        calves = [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in ('Right','Left')]
        rim = .6*self.ink       # the ink under the sole shows too
        return (min(lows)-rim)/1000, (min(trunk,*lows)-rim)/1000, calves

    def cuirass(self, depth):
        spec = self.who['trunk']
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        (w0,f0,b0), (w1,f1,b1), (w2,f2,b2) = spec['waist'], spec['chest'], spec['shoulders']
        stack = [(a+hips@V((0,0,-1)),hips,w0,f0,b0), (a.lerp(b,.8),low,w0*1.02,f0*1.02,b0*1.02), (c,mid,w1,f1,b1),
                 (d,high,w1*1.03,f1*1.03,b1*1.03), (d.lerp(neck,.62),high,w2,f2,b2), (neck.copy(),high,w2*.62,f2*.5,b2*.62)]
        def at(k, angle, lift=0, layer=0):
            i = min(len(stack)-2,int(k))
            t = max(0,k-i)
            (p,q,w,fr,bk),(p2,q2,w2_,fr2,bk2) = stack[i], stack[i+1]
            w, fr, bk = w+(w2_-w)*t, fr+(fr2-fr)*t, bk+(bk2-bk)*t
            co = math.cos(angle)
            q3 = q.slerp(q2,t)
            out = q3@V((math.sin(angle),-co,0))
            v = p.lerp(p2,t)+q3@V(((w+lift)*math.sin(angle),-((fr if co>0 else bk)+lift)*co,0))
            # Flattened in depth, so no arm or plate has to clear a round chest.
            return V((depth+out.x*4-layer*max(0,-out.x),v.y,v.z)), out
        n, rows = 32, spec['rows']
        verts, faces, colors = [], [], []
        def add(points, paint):
            faces.append(tuple(range(len(verts),len(verts)+len(points))))
            verts.extend(points)
            colors.append(paint)
        top = 4.75
        ring = [math.tau*j/n for j in range(n+1)]
        def band(k0, k1, tone, lift, layer):
            for j in range(n):
                quad = [at(k,g,lift,layer) for k,g in ((k0,ring[j]),(k0,ring[j+1]),(k1,ring[j+1]),(k1,ring[j]))]
                add([p for p,_ in quad], tone(quad[0][1].lerp(quad[1][1],.5)))
        # An under-robe shows at the neck. The plates lie over it.
        band(4.4,5,lambda o:'dark',0,0)
        for i in range(rows):
            k0, k1 = top*i/rows, top*(i+1)/rows
            shade = lambda o: 'dark' if o.y>.55 else 'lacquer'
            band(k0,k1,shade,.5,.3)
            band(k0,k0+.07,lambda o:'lit',.75,.6)
            band(k0-.07,k0,lambda o:'seam',.75,.65)
            count = spec['lace']
            for j in range(count):
                g = math.tau*(j+(.5 if i%2 else 0))/count
                m, dg, dk = (k0+k1)/2+.05, .055, .2*4.75/rows*1.2
                for grown,paint,layer in ((1.45,'seam',.9),(1,'crimson',1.2)):
                    add([at(m+s*dk*(1+(grown-1)*.35),g+t*dg*grown,1,layer)[0] for s,t in ((-1,-1),(-1,1),(1,1),(1,-1))],paint)
        # The outline of the trunk, kept behind everything on it.
        edge = [[],[]]
        for i in range(17):
            k = 5*i/16
            spots = [at(k,g,.5)[0] for g in ring[:-1]]
            spine = at(min(5,k+.3),0)[0]+at(min(5,k+.3),math.pi)[0]-at(max(0,k-.3),0)[0]-at(max(0,k-.3),math.pi)[0]
            side = V((0,spine.z,-spine.y))
            edge[0].append(min(spots,key=side.dot))
            edge[1].append(max(spots,key=side.dot))
        hull = grow([(p.y,p.z) for p in edge[0]+edge[1][::-1]],.6*self.ink)
        ob = self.surface('Cuirass','Hips',verts,faces,colors)
        index = [self.paint[c] for c in colors]
        ob.data.polygons.foreach_set('material_index',index)
        self.flat('Cuirass ink','Hips',hull,depth+5,'seam')
        self.flat('Cuirass core','Hips',[(p.y,p.z) for p in edge[0]+edge[1][::-1]],depth+4.8,'dark')

    def hang(self, item, hip, turn, thighs, frame, wind, speed, spin):
        """Swing one sheet from the waist. Returns how to draw it: (path, near, squash)."""
        a = math.radians(item['angle'])
        out = turn@V((math.sin(a),-math.cos(a),0))
        up, ahead = self.plane('Hips')
        reach = item.get('reach',9.5)
        root = hip+ahead*(-out.y*reach)+up*item.get('drop',-1)
        root.x = 0
        down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
        down = down.normalized() if down.length>.2 else -up
        fore = V((0,down.z,-down.y))
        front, back = max(0,*thighs), min(0,*thighs)
        f = -out.y
        push = front*f*item.get('push',.85) if f>.25 else back*-f*item.get('push',.85) if f<-.25 else (front+back)*.2
        lean = push+f*item.get('flare',.12)
        length, n = item['length']*self.px, item.get('links',4)
        guide = [root]
        for i in range(n):
            t = lean*(1-item.get('fall',.15)*i/n)
            guide.append(guide[-1]+(down*math.cos(t)+fore*math.sin(t))*(length/n))
        stiff = item.get('stiff',.5)
        flap = math.sin(frame*.25+item['angle'])
        force = V((0,(.05*wind+.3*speed+.15*spin)*(1-stiff),(-.08+.04*flap+.1*speed+.2*spin)*(1-stiff)))
        path = self.solve('Hung '+item['name'],guide,force,stiff,.62,(),1.4,item.get('leash',4))
        return path, out.x<.12, max(item.get('thin',.4),abs(out.x))

    def step(self, frame, travel, cuffs, draw):
        who, soft = self.who, self.soft
        self.now = frame
        hip = self.position('Hips')+travel
        across = (self.position('LeftUpLeg')-self.position('RightUpLeg')).normalized()
        speed, spin = self.advance(hip,across)
        wind = math.sin(frame*.21)+.4*math.sin(frame*.49)
        turn = self.frame('Hips')
        thighs = []
        for side in ('Right','Left'):
            top, knee, _ = self.leg(side)
            d = knee-top
            thighs.append(math.atan2(-d.y,max(.1,-d.z))*min(1,math.hypot(d.y,d.z)/9) if d.z<4 else 1.3*(-1 if d.y>0 else 1))
        hung = [(item,*self.hang(item,hip,turn,thighs,frame,wind,speed,spin)) for item in who.get('hung',())]
        # The tassel swings from the knot on the near side of the belt.
        belt = who.get('belt')
        up, ahead = self.plane('Hips')
        tilt = -math.atan2(-up.y,up.z)
        if belt:
            knot = self.rigid(hip,JOINTS['hips'],tilt,0)((905,574))
            guide = [knot]
            for i in range(6):
                guide.append(guide[-1]+V((0,.1*wind*.3,-1)).normalized()*(belt['drop']*self.px/6))
            tail = self.solve('Tassel',guide,V((0,.06*wind+.35*speed+.25*spin,-.1+.15*speed+.2*spin)),.34,.68,(),1.4)
        base = hip.x-travel.x
        near = lambda k: base-NEAR[k]
        far = lambda k: base-FAR[k]
        order = 0 if cuffs[0].x<cuffs[1].x else 1
        # ---- cloth and hair on chains, simulated whether or not this frame is drawn
        limbs3 = []
        for j,side in enumerate(('Right','Left')):
            _, knee, foot = self.leg(side)
            limbs3.append((hip+across*(j*2-1)*3.6-Z*.5,knee+travel,foot+travel))
        bodies = [c for top,knee,foot in limbs3 for c in ((top,knee,6.0),(knee,foot,5))]
        if soft.get('robe'):
            depth = [(near('robe'),)*2 if j==order else (far('robe'),)*2 for j in (0,1)]
            with self.laid():
                self.coat(hip,travel,limbs3,depth,order,frame,wind,speed,spin,self.solve,draw)
        for spec in who.get('tails',()):
            spot = self.position(spec['root'])+travel
            if spec['root']=='Head':
                spot += self.plane('Spine2')[0]*who['skull'][1]
            way = self.head_place(0)[2] if spec['root']=='Head' else 1
            layer = near(spec['layer']) if spec.get('near',True) else far(spec['layer'])
            with self.laid(dye=spec.get('dye')):
                self.tail({**spec,'depth':layer,'way':way},spot,travel,bodies,frame,wind,speed,spin,draw)
        self.drifts = self.sway(travel,frame,wind,speed)
        if not draw:
            return
        hip = hip-travel
        if who.get('trunk'):
            self.cuirass(base)
        elif soft.get('torso'):
            with self.laid(base,.35,base):
                self.torso()
                self.neck()
        if soft.get('sash'):
            with self.laid(base-9,1,near('belt')):
                self.sash(hip)
        # ---- legs. The nearer calf is cut in front.
        limbs = who['limbs']
        for j,side in enumerate(('Right','Left')):
            top, knee, _ = self.leg(side)
            put = near if j==order else far
            ahead_ = self.frame(side+'Leg')@-Y
            flip = -1 if ahead_.y>.35 else 1
            self.paint_on(side+' thigh',limbs['thigh'],self.between(top,knee,JOINTS['thigh'],JOINTS['knee'],put('leg'),flip))
            ankle, pitch, way = self.stand(side)
            self.paint_on(side+' boot',limbs['boot'],self.rigid(ankle,JOINTS['ankle'],pitch,put('boot')+2,way))
            self.paint_on(side+' shin',limbs['shin'],self.between(knee,ankle,JOINTS['knee'],JOINTS['ankle'],put('boot'),flip))
        # ---- waist
        for k,(item,path,close,squash) in enumerate(hung):
            put = near if close else far
            path = [V((0,p.y-travel.y,p.z)) for p in path]
            place = self.bending(path,item['root'],item['axis'],item['length'],put(item['layer'])-k*.5,squash)
            self.paint_on(item['name'],item['part'],place)
        if belt:
            self.girdle(belt,hip,tilt,near('belt'),[V((0,p.y-travel.y,p.z)) for p in tail])
        self.arms(near,far)
        if who.get('head'):
            self.helmet(near)

    def girdle(self, belt, hip, tilt, depth, tail):
        """Two rope cords, the knot, and the tassel that swings from it."""
        fixed = self.rigid(hip,JOINTS['hips'],tilt,depth)
        for k,cord in enumerate(belt['cords']):
            points = [fixed(p) for p in cord]
            smooth = [sample_curve(points,i/20) for i in range(21)]
            self.rope(f'Belt {k}',smooth,belt['width']*self.px,k*.5)
        tail = [V((depth-1.6,p.y,p.z)) for p in tail]
        self.rope('Belt tail',tail,belt['width']*.85*self.px,0)
        self.paint_on('Knot',belt['knot'],fixed,2.4)
        end = tail[-1]-tail[-3]
        swing = aim(end)+math.pi/2
        self.paint_on('Tassel skirt',belt['tassel'][0],self.rigid(tail[-1],(903,694),swing,depth-1.6),.6)
        self.paint_on('Tassel head',belt['tassel'][1],self.rigid(tail[-1],(903,694),swing,depth-1.6),1.4)

    def clear_deck(self, held):
        """Tip the weapon up just enough that no part of it goes through the floor."""
        points = [p for part in self.who['weapon']['parts'] for p in part['shape']]
        def low(degrees):
            s, c = math.sin(math.radians(degrees)), math.cos(math.radians(degrees))
            return held.z+self.px*min(x*s+y*c for x,y in points)
        turn = 1 if math.cos(math.radians(self.aim))>=0 else -1
        for _ in range(90):
            if low(self.aim)>=.7:
                break
            self.aim += turn

    def arms(self, near, far):
        who, limbs = self.who, self.who['limbs']
        chest = self.position('Spine1').x
        spots = {s:[self.position(s+n) for n in ('Arm','ForeArm','Hand')] for s in ('Right','Left')}
        up, ahead = self.plane('Spine2')
        for s in spots:
            spots[s][0] += ahead*who['shoulder'][0]+up*who['shoulder'][1]
        def grip(side):
            m = self.rig.matrix_world.to_quaternion()@self.bone(side+'Hand').matrix.to_quaternion()
            return spots[side][2]+m@V((0,2.15,.65)), m@Y
        held, _ = grip('Right')
        reach = {s:(p[1].x+p[2].x)/2-chest for s,p in spots.items()}
        rank = sorted(reach,key=reach.get)
        layer = {}
        for s in spots:
            layer[s] = (near,0) if reach[s]<1.5 or self.clip.get('hands')=='near' else (far,0)
        if layer['Right'][0] is near and layer['Left'][0] is near:
            layer[rank[1]] = (near,5)
        self.clear_deck(held)
        blade = V((0,-math.cos(math.radians(self.aim)),math.sin(math.radians(self.aim))))
        put, back = layer['Right']
        weapon = put('weapon')+back
        sleeves = self.soft.get('sleeves')
        if sleeves:
            weapon = put('fore')+back      # the glove of a soft sleeve closes round the grip
        self.weapon_shift = weapon-held.x
        for s in ('Right','Left'):
            shoulder, elbow, wrist = spots[s]
            put, back = layer[s]
            fist, way = grip(s)
            hand_depth = put('hand')+back
            if s=='Left' and (fist-held).length<who.get('two_hands',12):
                # Both hands on the haft: slide the rear one onto it, just in front.
                off = fist-held
                along = min(-6.5,off.dot(blade)) if off.dot(blade)<0 else max(6.5,off.dot(blade))
                fist = held+blade*along
                hand_depth = weapon-3
            # The hand follows the forearm, with some of its own bend.
            line = wrist-elbow
            line.x = way.x = 0
            if line.length<4:
                line = line.lerp(way*6,.7)
            point = (line.normalized()+way*.5) if line.length>.1 else way
            drawn = math.atan2(556-586,842-790)
            twist = aim(point)-drawn
            cuff = self.rigid(fist,JOINTS['grip'],twist,0)(JOINTS['wrist'])
            if sleeves:
                middle = (elbow.x+wrist.x)/2
                with self.laid(middle,.2,put('fore')+back):
                    self.arm(s)
            else:
                self.armoured_arm(s,shoulder,elbow,cuff,fist,twist,hand_depth,put,back)
            if not who.get('sode'):
                continue
            # The shoulder plate hangs, and rides up on a raised arm.
            arm = elbow-shoulder
            arm.x = 0
            hanging = (arm.normalized()*min(1,arm.length/8)*.75-Z*.55)
            swing = aim(hanging)+math.pi/2
            rest = who.get('sode_rest',.0)
            self.paint_on(s+' sode',who['sode'],self.rigid(shoulder,JOINTS['shoulder'],
                          max(-1.9,min(1.9,swing*.8))+rest,put('sode')+back,1,who.get('sode_scale',1)))

    def armoured_arm(self, s, shoulder, elbow, cuff, fist, twist, hand_depth, put, back):
        limbs = self.who['limbs']
        self.paint_on(s+' sleeve',limbs['sleeve'],self.between(shoulder,elbow,JOINTS['shoulder'],JOINTS['elbow'],put('arm')+back))
        self.paint_on(s+' forearm',limbs['forearm'],self.between(elbow,cuff,JOINTS['elbow'],JOINTS['wrist'],put('fore')+back,1,.6))
        self.paint_on(s+' hand',limbs['hand'],self.rigid(fist,JOINTS['grip'],twist,hand_depth))

    def helmet(self, near):
        who = self.who
        neck = self.position('Neck')
        up, ahead = self.plane('Spine2')
        depth = near('head')
        place, skull, _ = self.head_place(depth)
        if who.get('throat'):
            # The gorget sits between the chest and the helmet, and leans half as far as the chest.
            self.paint_on('Throat',who['throat'],self.rigid(neck.lerp(skull,.6)+ahead*1.5,JOINTS['neck'],-.5*math.atan2(-up.y,up.z),near('throat')))
        locks = who.get('locks',())
        # Painting px a lock's hold fades over, beyond its own width.
        def blown(p, lift=0):
            q = place(p,lift)
            for w,d in zip(lock_weights(p,locks,6),self.drifts):
                q = q+V((0,d.y,d.z))*w
            return q
        lift = 0
        for k,part in enumerate(who['head']):
            hair = isinstance(part,list) and any(piece.get('hair') for piece in part)
            lift += self.paint_on(f'Head {k}',part,blown if hair else place,lift)
            if part is parts.GLOWING_EYE:
                self.parts[f'Head {k} 0'].hide_render = self.now>=self.clip.get('dies',1e9)
        self.eye = place(who.get('eye',(713,267)),lift)*.001

    def head_place(self, depth, travel=V()):
        """Where painting pixels of the head go. Returns that, the skull and the way he faces."""
        who = self.who
        up, ahead = self.plane('Spine2')
        skull = self.position('Head')+up*who['skull'][1]+ahead*who['skull'][0]+travel
        for peak, lift in self.lifts:
            skull += Z*lift*math.exp(-((self.now-peak)/3.5)**2)
        facing = self.frame('Head')@-Y
        flip = -1 if facing.y>(.7 if self.clip.get('head')=='free' else .1) else 1
        lean = self.head@Z
        turn = -math.atan2(-lean.y,lean.z)*flip
        most = math.radians(who.get('bow',60))
        return self.rigid(skull,JOINTS['head'],max(-most,min(most,turn)),depth,flip), skull, flip


def sample_curve(points, t):
    """Catmull-Rom through a few points."""
    u = t*(len(points)-1)
    i = min(len(points)-2,int(u))
    f = u-i
    a, b, c, d = (points[max(0,min(len(points)-1,i+k))] for k in (-1,0,1,2))
    return (b*2+(c-a)*f+(a*2-b*5+c*4-d)*f*f+(b*3-a-c*3+d)*f**3)*.5
