"""What a whole outfit is cut from: a trunk, sleeves, trousers, belts, greaves, boots and skirts that lie where Kage's old dress was drawn.

An armour that takes the old dress off (Gear.undress) has to dress all of him: what it leaves open is a hole. These parts close him up from the neck to the
boots. Each follows the joints of the drawing and stretches between them, because the drawing shortens a limb that comes toward the camera.

Places along a limb: 0 at its root, 1 at the elbow or the knee, 2 at the wrist or the ankle. Radii in mm. Every function takes the Gear first and a paint, a
list of paints, one a band, or a function of (band, facet).
"""
from gearkit import *

N = 16                      # facets round a limb
AT = {k:V(p) for k,p in BIND.items()}


def clamp(v, low=0., high=1.):
    return max(low,min(high,v))


def ease(t):
    t = clamp(t)
    return t*t*(3-2*t)


def joint(g, name, at, turn):
    """A joint of the armour's own, made once."""
    if name not in [b['name'] for b in g.virtual]:
        g.bone(name,at=at,turn=turn)
    return name


def painted(tones, i, j):
    return tones(i,j) if callable(tones) else tones if isinstance(tones,str) else tones[i]


# ---- legs ------------------------------------------------------------------
HIP, KNEE, ANKLE = AT['RightUpLeg'].z, AT['RightLeg'].z, AT['RightFoot'].z


def down(t):
    """The height of a place along the leg, mm from the hips."""
    return mix(HIP,KNEE,t) if t<=1 else mix(KNEE,ANKLE,t-1)


def leg_weights(g, side, bend=3.4):
    """Shares for a leg: it stretches to the drawn knee and the drawn ankle, and bends softly over the knee."""
    knee = joint(g,'Knee'+side[0],side+'Leg',(side+'UpLeg',side+'UpLeg',0))
    ankle = joint(g,'Ankle'+side[0],side+'Foot',(side+'Leg',side+'Leg',0))
    low = lambda p: ease((KNEE-p.z)/(2*bend)+.5)
    a = lambda p: clamp((HIP-p.z)/(HIP-KNEE))
    b = lambda p: clamp((KNEE-p.z)/(KNEE-ANKLE))
    return {side+'UpLeg':lambda p: (1-a(p))*(1-low(p)), knee:lambda p: a(p)*(1-low(p)), side+'Leg':lambda p: (1-b(p))*low(p), ankle:lambda p: b(p)*low(p)}


def on_leg(t, a, front, back, half, lift=0.):
    """A point round the leg: a from straight ahead, a quarter turn negative is the near side of the right one."""
    c = cos(a)
    return V((sin(a)*(half+lift),-c*((front if c>0 else back)+lift),down(t)))


def leg(g, name, stations, tones, side=None, line=.6, n=N, hollow=.9, inside='seam!', bend=3.4):
    """A trouser leg, a greave or a stocking. stations: (t, ahead, behind, half depth). Both sides unless one is named."""
    for s in ((side,) if side else ('Right','Left')):
        solid, first, last = g.solid(), stations[0], stations[-1]
        rows, bands = list(stations), len(stations)-1
        inner = lambda st,sign: (st[0]+sign*.06,*(max(.3,r-hollow) for r in st[1:4]))
        rows = [inner(first,1),*rows,inner(last,-1)]

        def tone(i, j, flip=s=='Left'):
            k = (n-1-j)%n if flip else j            # facet 0 is ahead on both, and the count runs to the near side
            if i==0 or i==bands+1:
                return inside
            return painted(tones,i-1,k)
        solid.loft([[on_leg(t,-tau*j/n,f,b,h) for j in range(n)] for t,f,b,h in rows],tone)
        g.skin(f'{name} {s[0]}',solid,leg_weights(g,s,bend),line=line)


def loose(g, name, base, lit, shade, full=6.6, end=1.2, cuff=None, line=.6):
    """Loose trousers that blouse over a tight band at end: broad folds painted on, no pleats. full: how far they stand out at their widest, mm."""
    cuff = cuff or shade
    k = end/1.2
    rows = [(0,5.4,5.5,4.3),(.22*k,5.9,5.9,4.5),(.5*k,full*.96,full*.95,4.6),(.78*k,full,full,4.6),(1.0*k,full*.95,full,4.4),(1.12*k,full*.80,full*.86,4.0),(1.18*k,3.7,3.8,3.5),
            (1.2*k,3.9,4.0,3.6),(1.29*k,3.7,3.8,3.4)]

    def tone(i, j):
        if i>=6:
            return cuff
        return lit if j in (2,3) and i<5 else shade if j in (5,6,11) or i==5 or (j==9 and i>1) else base
    leg(g,name,rows,tone,line=line)


def wraps(g, name, first, last, wide, thin, turns, tones, line=.5, limb=None):
    """Cloth wound round the shin, or round the forearm with limb='arm': turns that lie over one another. tones: the lit edge, the cloth, the shade under the next."""
    rows, paint = [], []
    for k in range(turns):
        a, b = mix(first,last,k/turns), mix(first,last,(k+1)/turns)
        r, q = mix(wide,thin,k/turns), mix(wide,thin,(k+1)/turns)
        for t,rr,p in ((a,r+.28,tones[0]),(mix(a,b,.25),r+.34,tones[1]),(mix(a,b,.85),q+.04,tones[2])):
            rows.append((t,rr,rr) if limb=='arm' else (t,rr,rr,rr*.95))
            paint.append(p)
    rows.append((last,thin,thin) if limb=='arm' else (last,thin,thin,thin*.95))
    (arm if limb=='arm' else leg)(g,name,rows,paint,line=line)


def leg_plate(g, name, outline, radii, a=0., thick=.9, lift=.35, line=.5, only=None, bend=.6, **paint):
    """A plate on the leg: an outline of (mm across, place along the leg), over radii (ahead, behind, half depth). a: the middle, radians from ahead, toward the
    camera on his right leg and away on his left, so that the two are alike in a mirror."""
    for s in ((only,) if only else ('Right','Left')):
        front, back, half = radii if not callable(radii) else (0,0,0)
        solid, sign = g.solid(), -1 if s=='Right' else 1

        def at(u, v, r):
            f, b, h = radii(v/10) if callable(radii) else (front,back,half)
            return on_leg(v/10,sign*(a+u/max(f,h)),f,b,h,lift+r)
        solid.slab([(u,t*10) for u,t in outline],at,thick,grid=(2.4,0),**paint)
        g.skin(f'{name} {s[0]}',solid,leg_weights(g,s,bend),line=line)


def knees(g, name, outline, reach, thick=1., line=.5, a=radians(24), lean=.12, **paint):
    """A cap over each knee, fixed to the shin: an outline of (mm across, mm up from the knee), reach mm before the joint, turned a to the camera."""
    for s in ('Right','Left'):
        solid, sign = g.solid(), -1 if s=='Right' else 1
        ahead, across = V((sign*sin(a),-cos(a),0)), V((sign*cos(a),sin(a),0))
        solid.slab(outline,lambda u,v,r: across*u+Z*v+ahead*(reach+r-u*u*.075-v*v*lean*.1),thick,grid=(2.2,0),**paint)
        g.rigid(f'{name} {s[0]}',s+'Leg',solid,line=line)


def boots(g, name, tone, trim=None, line=.5):
    """A plate over the top of each boot, from the ankle to the toes."""
    for s in ('Right','Left'):
        solid = g.solid()
        rows = [(1.1,-.6,3.1,2.7),(-1.4,-1.0,3.25,2.6),(-4.2,-2.5,3.1,2.1),(-6.8,-3.6,2.7,1.5),(-8.9,-4.3,1.6,.8)]        # y, z of its middle, half width, height
        rings = [[V((w*sin(b),y,z+h*cos(b)-.2)) for b in [radians(d) for d in (-105,-70,-35,0,35,70,105)]]+[V((w*.8*sin(b),y,z+(h-.7)*cos(b)-.4)) for b in [radians(d) for d in (90,0,-90)]]
                 for y,z,w,h in rows]
        solid.loft(rings,lambda i,j: ('seam!' if j>6 else trim if trim and i==3 and j<6 else painted(tone,i,j)))
        g.rigid(f'{name} {s[0]}',s+'Foot',solid,line=line)


# ---- arms ------------------------------------------------------------------

def arm_weights(g, side, bend=2.6):
    # an armour that has used up its joints lets the forearm's own stand in at the elbow: g.stiff
    elbow = side+'ForeArm' if getattr(g,'stiff',False) else joint(g,'Elbow'+side[0],side+'ForeArm',(side+'Arm',side+'Arm',0))
    wrist = joint(g,'Wrist'+side[0],side+'Hand',(side+'ForeArm',side+'ForeArm',0))
    a, e, w = (AT[side+n] for n in ('Arm','ForeArm','Hand'))
    d1, l1, d2, l2 = (e-a).normalized(), (e-a).length, (w-e).normalized(), (w-e).length
    u = lambda p: clamp((p-a).dot(d1)/l1)
    v = lambda p: clamp((p-e).dot(d2)/l2)
    low = lambda p: ease((p-e).dot(d1)/(2*bend)+.5)
    share = {side+'Arm':lambda p: (1-u(p))*(1-low(p)), elbow:lambda p: u(p)*(1-low(p)), wrist:lambda p: v(p)*low(p)}
    fore = lambda p: (1-v(p))*low(p)
    share[side+'ForeArm'] = (lambda p: fore(p)+u(p)*(1-low(p))) if elbow==side+'ForeArm' else fore
    return share


def on_arm(side, t, a, ahead, out, sag=0.):
    """A point round the arm. a: 0 ahead, a quarter turn is its outer side."""
    s, e, w = (AT[side+n] for n in ('Arm','ForeArm','Hand'))
    p, q = (s,e) if t<=1 else (e,w)
    axis, middle = (q-p).normalized(), p+(q-p)*(t if t<=1 else t-1)
    side_out = axis.cross(Y).normalized()
    if side_out.x*(1 if side=='Left' else -1)<0:
        side_out = -side_out
    return middle-Y*(cos(a)*ahead)+side_out*(sin(a)*out)-Z*sag


def arm(g, name, stations, tones, side=None, line=.6, n=14, hollow=.8, inside='seam!'):
    """A sleeve, or a cuff. stations: (t, ahead, out[, mm it hangs down]). facet 0 is ahead and the count runs round the outer side."""
    for s in ((side,) if side else ('Right','Left')):
        solid, bands = g.solid(), len(stations)-1
        full = [(*st,0.)[:4] for st in stations]
        inner = lambda st,sign: (st[0]+sign*.07,max(.3,st[1]-hollow),max(.3,st[2]-hollow),st[3])
        rows = [inner(full[0],1),*full,inner(full[-1],-1)]
        solid.loft([[on_arm(s,t,tau*j/n,f,o,sag) for j in range(n)] for t,f,o,sag in rows],
                   lambda i,j: inside if i in (0,bands+1) else painted(tones,i-1,j))
        g.skin(f'{name} {s[0]}',solid,arm_weights(g,s),line=line)


def arm_plate(g, name, outline, radius, a=pi/2, thick=.8, lift=.3, only=None, line=.5, **paint):
    """A plate on the arm: an outline of (mm round it, place along it) over a radius, a number or a function of the place."""
    for s in ((only,) if only else ('Right','Left')):
        solid = g.solid()

        def at(u, v, r):
            wide = radius(v/10) if callable(radius) else radius
            return on_arm(s,v/10,a+u/wide,wide+lift+r,wide+lift+r)
        solid.slab([(u,t*10) for u,t in outline],at,thick,grid=(2,0),**paint)
        g.skin(f'{name} {s[0]}',solid,arm_weights(g,s),line=line)


# ---- the trunk -------------------------------------------------------------
# height over the hips, half width, ahead, behind: a little inside of what the cuirasses are cut for
TRUNK = [(-4.5,4.3,4.6,4.8),(-1,4.9,5.4,5.5),(3,5.1,5.5,5.6),(7,5.8,6.0,5.9),(11,6.2,6.4,6.4),(15,6.4,6.6,6.9),(18,5.9,5.6,6.5),(20.4,4.5,3.9,4.9),(22.4,3.0,2.5,3.0)]
SPINE = [(-6,0.),(0,0.),(4.42,.77),(9.59,1.68),(15.49,2.71),(22.12,3.87),(26,4.4)]
STACK = [('Hips',0.),('Spine',4.425),('Spine1',9.587),('Spine2',15.486),('Neck',22.123)]


def trunk_weights():
    def share(k):
        z = STACK[k][1]
        low, high = STACK[k-1][1] if k else None, STACK[k+1][1] if k+1<len(STACK) else None

        def f(p):
            if p.z<z:
                return 1. if low is None else clamp((p.z-low)/(z-low))
            return 1. if high is None else clamp((high-p.z)/(high-z))
        return f
    return {name:share(k) for k,(name,_) in enumerate(STACK)}


def on_trunk(a, z, r=0., table=TRUNK):
    """A point round the trunk: a from straight ahead, negative toward the camera, z over the hips, r mm off it."""
    side, front, back = interp(table,z)
    y, = interp(SPINE,z)
    c = cos(a)
    return V((sin(a)*(side+r),y-c*((front if c>0 else back)+r),z))


def trunk(g, name, levels, tones, line=.6, n=20):
    """Cloth or plates round the trunk. levels: (height over the hips, mm off the body)."""
    solid, bands = g.solid(), len(levels)-1
    rows = [(levels[0][0]+.8,levels[0][1]-1.),*levels,(levels[-1][0]-.8,levels[-1][1]-1.)]
    solid.loft([[on_trunk(-tau*j/n,z,r) for j in range(n)] for z,r in rows],lambda i,j: 'seam!' if i in (0,bands+1) else painted(tones,i-1,j))
    g.skin(name,solid,trunk_weights(),line=line)


def trunk_plate(g, name, outline, a=0., lift=.6, thick=.9, line=.5, grid=(2.4,0), **paint):
    """A plate on the trunk: an outline of (mm round it, height over the hips)."""
    solid = g.solid()
    solid.slab(outline,lambda u,v,r: on_trunk(a+u/7.,v,lift+r),thick,grid=grid,**paint)
    g.skin(name,solid,trunk_weights(),line=line)


def belt(g, name, levels, tones, line=.5, n=24):
    """A sash or a belt: levels of (height over the hips, mm off the body), wound round his waist where the obi was and as near the camera."""
    solid, bands = g.solid(), len(levels)-1
    rows = [(levels[0][0]+.4,levels[0][1]-1.4),*levels,(levels[-1][0]-.4,levels[-1][1]-1.4)]

    def at(a, z, r):
        c = cos(a)
        return V((sin(a)*(5.7+r),-c*((6.0 if c>0 else 6.1)+r)+.17*max(0,z),z))
    solid.loft([[at(-tau*j/n,z,r) for j in range(n)] for z,r in rows],lambda i,j: 'seam!' if i in (0,bands+1) else painted(tones,i-1,j))
    g.skin(name,solid,{'Hips':lambda p: 1-.5*clamp(p.z/5),'Spine':lambda p: .5*clamp(p.z/5)},line=line)


# ---- skirts ----------------------------------------------------------------

def skirt(g, name, side, panels, start=1.6, wide=5.6, deep=6.2, flare=.16, line=.5, follow=5.5, share=.92):
    """Plates that hang from the belt round one thigh and give way with it.

    panels: dicts with turn (degrees from ahead, negative toward the camera on the right side, mirrored on the left), outline (mm across, mm down), lift, and
    the paints of Solid.slab.
    """
    sign, thigh = (1 if side=='Right' else -1), side+'UpLeg'
    solid = g.solid()
    for p in panels:
        p = dict(p)
        a, lift = radians(p.pop('turn'))*sign, p.pop('lift',0.)
        outline, thick = p.pop('outline'), p.pop('thick',.7)

        def at(u, v, r):
            b = a+u*sign/6.6
            f = flare*v+lift+r
            return V((sin(b)*(wide+f),-cos(b)*(deep+f),start-v))
        solid.slab(outline,at,thick,grid=(3.4,6),**p)
    move = lambda p: share*clamp((start-1.5-p.z)/follow)
    g.skin(f'{name} {side[0]}',solid,{'Hips':lambda p: 1-move(p),thigh:move},line=line)


def torn(width, long, teeth, seed=0, depth=.25, top=0.):
    """The outline of a strip of torn cloth (mm across, mm down): teeth points along its hem, uneven, the same every time."""
    out = [(-width,top),(width,top)]
    for k in range(teeth*2-1):
        u = width*(1-2*(k+.5)/(teeth*2-1))
        r = (sin(seed*12.9898+k*78.233)*43758.5453)%1
        out.append((u,long*(1-(depth*(.55+.45*r) if k%2 else depth*.35*r))))
    return out


def blade(solid, path, wide, out, thick, tones, steps=12):
    """A curved horn, claw or feather: two planes that meet in a ridge, and a back. path: its spine, root to tip. wide: (t, half width) rows. out(p): the way it
    looks. tones(t, k): 0 the upper rim, 1 the upper plane, 2 the lower plane, 3 the lower rim, 4 and 5 the back."""
    points = [V(p) for p in path]

    def spot(t):
        u = clamp(t)*(len(points)-1)
        i = min(len(points)-2,int(u))
        f = u-i
        a, b, c, d = points[max(0,i-1)], points[i], points[i+1], points[min(len(points)-1,i+2)]
        return b*(1+f*f*(-2.5+1.5*f))+c*(f*(.5+f*(2-1.5*f)))+a*(f*(-.5+f*(1-.5*f)))+d*(f*f*(-.5+.5*f))
    rings = []
    for i in range(steps+1):
        t = i/steps
        p, along = spot(t), (spot(min(1,t+.03))-spot(max(0,t-.03))).normalized()
        low = V(out(p)).normalized().cross(along).normalized()
        n = along.cross(low).normalized()
        w = max(.06,interp(wide,t)[0])
        h, bevel = thick*clamp(w/.9,.2), min(.42,w*.3)
        rings.append([p+low*u+n*v for u,v in ((-w,-.1*h),(bevel-w,.62*h),(0,h),(w-bevel,.5*h),(w,-.1*h),(0,-.35*h))])
    solid.loft(rings,lambda i,j: tones((i+.5)/steps,j))
    return solid
