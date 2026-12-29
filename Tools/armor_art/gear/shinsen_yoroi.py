"""Shinsen Armor: a shrine warrior's white haori over black, dan-dara teeth, three silver eaves on the near shoulder.

Units are mm. Everything but the plates of the hands is modelled in bind space, from the hips: +x his left, -y ahead, +z up.

A whole outfit (Gear.undress): under the haori indigo travelling trousers with one row of the crimson teeth where they are tied below the knee, white wrapped
shins, white split-toed socks in dark sandals, and a white sash with a silver cord. The scarf keeps his crimson, the colour of the teeth.
"""
from math import asin
from gearkit import *
import outfit as wear

# The whites are always unlit: which plane is snow and which is fold is painted on, so there are two whites and never a third, and no edge of the light
# crawls over the facets from one drawing to the next. The metal takes the light.
PAINT = dict(
    snow='#f2eee8', fold='#b9b4c4', deep='#8b859c', lining='#3d0c15',
    crimson='#c41a2c', scarlet='#dc2b3d', wine='#7a1218',
    silver='#a9aec0', glint='#f8f9fd', steel='#666b80',
    lacquer='#1b1922', lacquerlit='#34313e', ink='#0a080c',
    indigo='#28304f', indigolit='#3e4a75', indigodeep='#171c33', boot='#8f8b9c')

# The joints in the upright bind pose, from the hips (his right side; the left one mirrors x).
SPINE = [(0.,0.),(.77,4.42),(1.67,9.59),(2.71,15.49),(3.87,22.12)]      # y, z of Hips, Spine, Spine1, Spine2, Neck
SHOULDER, ELBOW, WRIST = (6.81,3.79,16.23), (13.15,3.93,7.74), (20.32,3.58,-.8)


def lerp(a, b, t):
    return a+(b-a)*t


def table(rows, t):
    """A row of numbers between two stations of a table, held at both ends."""
    if t<=rows[0][0]:
        return rows[0][1:]
    for a,b in zip(rows,rows[1:]):
        if t<=b[0]:
            k = (t-a[0])/(b[0]-a[0])
            return tuple(lerp(p,q,k) for p,q in zip(a[1:],b[1:]))
    return rows[-1][1:]


def ramp(t, a, b):
    return max(0.,min(1.,(t-a)/(b-a)))


def swell(t, power):
    return (1 if t>=0 else -1)*abs(t)**power


def shell(solid, at, us, section, tones, loop=False):
    """A curved plate with thickness: at(u, v, r) swept over us, section a closed run of (v, r) from the top, over the face, to the back."""
    solid.loft([[at(u,v,r) for v,r in section] for u in us],tones,loop)


def patch(solid, at, left, right, paint, r=.14, deep=-.3):
    """A flat piece that lies on a surface, between two runs of (u, v): a fold, a tooth, a band."""
    solid.loft([[at(*a,r),at(*b,r),at(*b,deep),at(*a,deep)] for a,b in zip(left,right)],[paint]*len(left))


def run(a, b, n):
    return [tuple(lerp(p,q,i/n) for p,q in zip(a,b)) for i in range(n+1)]


# ---- the trunk ----------------------------------------------------------------
def trunk_weights():
    """His spine bends the coat: each joint holds the cloth at its own height."""
    knots = [(1.5,'Hips'),(4.4,'Spine'),(9.6,'Spine1'),(15.2,'Spine2')]
    def hat(i):
        def weight(p):
            z, here = p.z, knots[i][0]
            if z<=here:
                return 1. if i==0 else ramp(z,knots[i-1][0],here)
            return 1. if i==len(knots)-1 else 1-ramp(z,here,knots[i+1][0])
        return weight
    return {name:hat(i) for i,(_,name) in enumerate(knots)}


POWER = .72         # below 1 a garment is boxy: its near face stays near up to the chest


def body(rows, half):
    """The surface of a garment round the trunk. rows: height, half width, front, back. half(z): how far its front stands open to each side, mm.
    u 0 is the right front edge, .5 the back, 1 the left front edge.
    """
    power = POWER
    def at(u, z, r):
        w, front, back = table(rows,z)
        open_ = turn_to(half(z),w)
        a = -(open_+u*(tau-2*open_))
        s, c = swell(sin(a),power), swell(cos(a),power)
        y, = table([(h,y) for y,h in SPINE],z)
        return V(((w+r)*s, y-((front if c>0 else back)+r)*c, z))
    return at


def turn_to(x, w):
    """The angle from straight ahead at which a garment of half width w is x mm to the side."""
    return asin(min(.98,max(0.,x/w)**(1/POWER)))


COAT = [(4.3,5.2,5.4,5.4),(5.2,7.4,7.0,7.3),(6.8,8.4,7.9,8.4),(9.6,8.2,7.6,8.1),(12.6,8.3,7.8,8.3),(15.6,8.2,7.9,8.5),(18.2,7.8,7.2,8.2),(20.0,6.8,5.6,7.0),(21.4,5.0,3.7,5.0)]
UNDER = [(3.6,5.0,4.8,5.0),(5.0,6.0,5.7,6.0),(8.6,6.5,6.2,6.4),(12.,6.8,6.4,6.6),(15.6,6.8,6.4,6.7),(18.6,6.2,5.4,6.2),(20.4,4.4,3.4,4.4)]


def opening(z):
    """Half the gap between the two front edges, mm: straight lines from the scarf to the obi."""
    return lerp(4.7,2.9,ramp(z,5,18))


def coat():
    at = body(COAT,opening)
    solid = Solid()
    heights = [z for z,*_ in COAT]
    outer = [(z,0) for z in heights[::-1]]
    inner = [(z,-.6) for z in heights]
    n = 30
    us = [0,.012,.05,.075]+[lerp(.075,.925,i/(n-6)) for i in range(1,n-6)]+[.925,.95,.988,1]
    faces = len(outer)-1
    def tone(i,j):
        # The face runs down from the neck; the second half of the ring is the inside.
        if j>=faces:
            return 'lining!' if j>faces else 'fold!'
        if i in (2,len(us)-4):
            return 'ink!'
        return ('fold!' if j==faces-1 else 'snow!')+('^' if j==0 else '')
    shell(solid,at,us,outer+inner,tone)
    art = Solid()
    # The folds: broad wedges that rise from the belt, where the obi gathers the cloth, and one from each armpit.
    for u,wide,top,lean in ((.135,.050,13.5,.030),(.290,.060,15.8,.046),(.445,.110,13.5,.053),(.650,.060,15.8,-.042),(.815,.050,13.5,-.026)):
        # A step at every height where the coat bends, or the wedge would dip under it there.
        steps = [4.7]+[z for z in heights if 4.7<z<top-.4]+[top]
        share = [(z-4.7)/(top-4.7) for z in steps]
        patch(art,at,[(u+lean*k,z) for k,z in zip(share,steps)],[(lerp(u+wide,u+lean+.004,k),z) for k,z in zip(share,steps)],'fold!')
    return solid, art


def under():
    """The black armour in the opening: three lames, each with one light edge."""
    at = body(UNDER,lambda z: 0)
    solid = Solid()
    outer, tones = [(20.4,0)], []
    for top,low in ((20.4,15.9),(15.9,12.1),(12.1,8.3),(8.3,3.6)):
        outer += [(top-.35,.0),(low+1.1,.12),(low+.75,.62),(low+.2,.62)] if low>4 else [(low,0)]
        tones += ['lacquer','lacquer','lacquerlit','lacquerlit^','ink'][-5 if low>4 else -2:]
    inner = [(z,-.8) for z in (3.6,12.,20.4)]
    n = 26
    names = {}
    def tone(i,j):
        if j>=len(outer)-1:
            return 'ink'
        z, r = outer[j]
        low, reach = outer[j+1]
        return 'ink' if reach<r else 'lacquerlit^' if reach>r+.3 else 'lacquerlit!' if r>.5 else 'lacquer'
    shell(solid,at,[i/n for i in range(n)],outer+inner,tone,loop=True)
    return solid


def cords(z):
    """One haori cord from lapel to lapel, tied in the middle in one flat bold knot."""
    at = body(COAT,lambda _: 0)
    solid = Solid()
    reach = turn_to(opening(z)+.9,table(COAT,z)[0])
    def front(a, r, dz=0):
        # On the outside of the opening: a is the angle from straight ahead.
        return at((-a)%tau/tau,z+dz,r)
    # Both ends dive into the lapel.
    path = [front(lerp(-reach,reach,i/10),-1.3 if i in (0,10) else .35+.85*sin(pi*i/10),-.7*sin(pi*i/10)) for i in range(11)]
    solid.cord(path,.68,'crimson',n=8)
    heart = front(0,1.35,-.7)
    solid.loft([[heart+X*(x*k)-Y*d+Z*(h*k) for x,h in ((-2.1,0),(-1.35,1.25),(1.35,1.25),(2.1,0),(1.35,-1.25),(-1.35,-1.25))]
                for d,k in ((-.9,.8),(-.4,1),(.35,1),(.8,.62))],['crimson','crimson','scarlet'])
    return solid


# ---- the arms -----------------------------------------------------------------
def limb(side):
    """Shoulder, elbow and wrist of one side as vectors. side -1 is his right, the near one."""
    return [V((side*x,y,z)) for x,y,z in (SHOULDER,ELBOW,WRIST)]


SLEEVE = [(-.36,2.3,0),(-.12,3.3,0),(.08,3.8,0),(.35,4.4,.1),(.65,5.1,.5),(.92,5.9,1.1),(1.12,6.5,1.7)]     # share of the upper arm, radius, mm it hangs behind


def sleeve(side):
    """A bell to just past the elbow. Its mouth is cut on the slant: long behind the elbow, so it hangs under a raised arm."""
    s, e, _ = limb(side)
    length, axis = (e-s).length, (e-s).normalized()
    ahead = (-Y-axis*(-Y).dot(axis)).normalized()
    out = ahead.cross(axis)*(1 if ahead.cross(axis).x*side>0 else -1)
    def at(a, t, r):
        # a 0 is ahead, a quarter turn is outward, a half turn behind.
        behind = .5-.5*cos(a)
        t = t+(-.08+.46*behind**1.5)*ramp(t,.3,1.12)
        radius, sag = table(SLEEVE,t if t<1.12 else 1.12)
        return s+axis*(length*t)-ahead*sag+(ahead*cos(a)*(1+.10*behind)+out*sin(a))*(radius+r)
    solid = Solid()
    stations = [t for t,*_ in SLEEVE]
    hem = 1.12
    outer = [(t,0) for t in stations[:-1]]+[(1.0,.02),(hem,.05)]
    inner = [(hem,-.75),(.8,-.8),(.2,-.8),(-.36,-.8)]
    n = 20
    band = len(outer)-2
    def tone(i,j):
        if j<band:
            return 'fold!' if 8<=i<=11 else 'snow!'
        if j==band:
            return 'crimson!'
        return 'wine!' if j==band+1 else 'lining!'
    shell(solid,at,[tau*i/n for i in range(n)],outer+inner,tone,loop=True)
    art = Solid()
    # Dan-dara: seven teeth that rise out of the hem band.
    for k in range(7):
        a, w = tau*(k+.03)/7, tau/7*.94
        patch(art,at,run((a,1.03),(a+w*.5,.70),3),run((a+w,1.03),(a+w*.5+.01,.70),3),'crimson!',r=.18)
    # Folds from the shoulder into the hollow of the elbow.
    for a,w in ((.75,.5),(5.0,.5)):
        patch(art,at,run((a,.10),(a+.1,.68),5),run((a+w,.10),(a+w*.5+.12,.68),5),'fold!',r=.12)
    return solid, art


def sleeve_weights(name, side):
    s, e, _ = limb(side)
    length, axis = (e-s).length, (e-s).normalized()
    def along(p):
        return (p-s).dot(axis)/length
    collar = lambda p: .75*(1-ramp(along(p),-.40,.05))
    elbow = lambda p: ramp(along(p),.12,1.0)
    return {'Spine2':collar, name+'Arm':lambda p: (1-collar(p))*(1-elbow(p)), 'Elbow'+name[0]:elbow}


def kote(side):
    """The white plate of the forearm, and the cord that ties it at the wrist."""
    _, e, w = limb(side)
    length, axis = (w-e).length, (w-e).normalized()
    out = (V((side,0,0))-axis*axis.x*side).normalized()
    ahead = axis.cross(out)
    solid = Solid()
    outward = out.cross(ahead).dot(axis)>0
    u, v = (out,ahead) if outward else (ahead,out)
    # The facets that look back along the arm are its folded side.
    dark = (4,5,6) if outward else (2,3,4)
    def tone(i, j):
        return ('fold!' if j in dark else 'snow!')+('^' if i==0 else '')
    solid.profile(e,u,v,[(length*t,r,r) for t,r in ((.36,2.8),(.40,3.2),(.50,3.15),(.95,2.7))],tone,bevel=.55,hollow=.5,rim='fold!',deep=.7)
    solid.cord([e+axis*(length*.93)+(out*cos(a)+ahead*sin(a))*2.75 for a in (tau*i/12 for i in range(12))],.62,'crimson!',n=8,loop=True)
    return solid


def tekko(side):
    """A small plate over the back of the hand. It stops before the knuckles."""
    _, e, w = limb(side)
    axis = (w-e).normalized()
    out = (V((side,0,0))-axis*axis.x*side).normalized()
    ahead = axis.cross(out)
    solid = Solid()
    outline = [(-.4,-1.75),(1.5,-2.0),(2.5,-1.3),(2.9,0),(2.5,1.3),(1.5,2.0),(-.4,1.75)]
    solid.loft([[w+axis*(t*k)+ahead*(s*k)+out*h for t,s in outline] for h,k in ((2.3,1),(3.3,1),(3.75,.8))],['fold!','fold!'])
    solid.colors[-1] = 'snow!'
    return solid


# ---- the three eaves ------------------------------------------------------------
# Each tier: where it starts and ends down the arm, half width at top and lip, how far out it stands at the top, the shoulder and the lip.
TIERS = [(-1.5,3.2,3.4,6.0,3.6,6.3,7.0), (2.2,6.9,5.5,6.8,6.0,6.8,7.5), (5.9,10.5,6.3,7.7,6.4,7.2,8.0)]
WRAP = 1.05         # radians the plate bends round the shoulder, from its middle to a corner


def eave(k, side):
    """The surface of a tier: (u, v, r), u -1 at the front corner and 1 at the rear one, v down the plate."""
    top, low, narrow, wide, out0, out1, out2 = TIERS[k]
    s, e, _ = limb(side)
    down = (e-s).normalized()
    out = (V((side,0,0))-down*down.x*side).normalized()
    def at(u, v, r):
        a = u*WRAP
        half = lerp(narrow,wide,v**1.3)*(1 if u>0 else (.82,.93,1)[k])     # cut back in front, where the scarf hangs
        reach = table([(0,out0),(.40,out1),(1,out2)],v)[0]
        # The lip is one arc: lowest in the middle, its corners raised like the eaves of a shrine.
        rise = 1.25*abs(u)**2.6*v
        return s+down*(lerp(top,low,v)-rise)+Y*((half+r)*sin(a)/sin(WRAP)+.5)+out*(reach-half*.42*(1-cos(a))/(1-cos(WRAP))+r*cos(a))
    return at, down, out


def sode(k, side):
    at, _, _ = eave(k,side)
    solid = Solid()
    # The lip is flush with the plate: a step there would show its ink as a hairline from above.
    section = [(0,0),(.12,.2),(.40,.25),(.79,.32),(.97,.40),(1.0,.15),(.96,-.42),(.5,-.5),(0,-.5)]
    n = 16
    bright = (5-k,6-k)       # one stroke of light runs slantwise down all three
    def tone(i,j):
        if j==0:
            return 'silver^' if k==0 else 'steel'
        if j<3:
            return 'glint!' if i in bright else 'silver'
        return ('glint!','silver','steel','ink!','ink!','ink!')[j-3]
    shell(solid,at,[lerp(-1,1,i/n) for i in range(n+1)],section,tone)
    return solid


def crest(side):
    """A crimson sun with the shrine's twin peak, on the top eave."""
    at, _, _ = eave(0,side)
    middle, u, v = at(.06,.6,.25), at(.16,.6,.25)-at(-.04,.6,.25), at(.06,.5,.25)-at(.06,.7,.25)
    u = u.normalized()
    v = (v-u*v.dot(u)).normalized()
    face = u.cross(v)
    face = face if face.x*side>0 else -face
    solid = Solid()
    def disc(radius, a, b, paint):
        solid.loft([[middle+v*(radius*sin(t))+u*(radius*cos(t))+face*h for t in (tau*i/16 for i in range(16))] for h in (a,b)],paint)
    disc(1.95,-.8,.40,'ink!')
    disc(1.6,0,.56,'crimson!')
    peaks = [(-1.15,-.7),(-.45,.75),(.05,-.05),(.5,.5),(1.15,-.7)]
    solid.loft([[middle+v*b+u*a+face*h for a,b in peaks] for h in (.4,.72)],'glint!')
    return solid


# ---- the tails ------------------------------------------------------------------
def tail(g, name, front, back, base, folds, tooth, teeth):
    """A broad panel from under the obi to the knee: three lines of cloth, two or three folds, and the teeth along its hem."""
    middle = [tuple(lerp(p,q,.5) for p,q in zip(a,b)) for a,b in zip(front,back)]
    middle = [(x,y,z-.6*i/(len(front)-1)) for i,(x,y,z) in enumerate(middle)]
    chains = [front,middle,back]
    shapes = [(base,[(0,0),(1,0),(2,0),(2,1),(1,1),(0,1)],0)]
    for paint,outline in folds:
        shapes.append((paint,outline,.12))
    shapes.append((tooth,[(0,.90),(2,.90),(2,1),(0,1)],.24))
    for k in range(teeth):
        a, w = 2*k/teeth, 2/teeth
        shapes.append((tooth,[(a,.905),(a+w*.5,.765),(a+w,.905)],.24))
    g.cloth(name,root='Waist',chains=chains,shapes=shapes,line=.6,stiffness=.13,drag=.74,gravity=.07,wind=.05,lift=.30,wave=.06,waveHz=.7,
            leash=9,floor=True,legs=False)


def dress(g):
    wear.trunk(g,'Shirt',[(-5,0),(-1,0),(3,0),(7,-.4),(11,-.6),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'indigo' if i<4 else 'lacquerlit' if j==3 else 'lacquer')
    wear.arm(g,'Under sleeve',[(-.12,2.2,2.2),(.05,2.7,2.7),(.6,2.6,2.6),(1,2.4,2.4),(1.35,2.2,2.2),(1.86,1.8,1.8)],'lacquer')
    wear.loose(g,'Trousers','indigo','indigolit','indigodeep',full=6.4,end=1.14,cuff='snow!')
    # the teeth along the hem of the trousers
    hem = lambda t: (mix(6.4,6.2,wear.clamp((t-.7)/.25)),)*2+(4.5,)
    for k in range(6):
        a = radians(-150+60*k)
        wear.leg_plate(g,f'Tooth {k}',[(-3.1,.975),(0,.76),(3.1,.975)],hem,a=a,thick=.18,lift=.12,line=0,paint='crimson!')
    wear.wraps(g,'Kyahan',1.24,1.93,3.4,2.5,4,('snow!','snow!','fold!'))
    wear.belt(g,'Sash',[(5.4,.1),(5.1,.7),(3.9,1.0),(3.5,.75),(3.1,.95),(1.9,1.1),(1.5,.8),(1.2,1.0),(-.9,.85),(-1.2,.1)],
              ['snow!','snow!','fold!','silver','glint^','steel','snow!','snow!','fold!'])
    wear.boots(g,'Tabi',lambda i,j: 'snow!' if j<4 else 'fold!','lacquer')


def build():
    g = Gear('shinsen_yoroi',rim='#ff5a62',paint=PAINT)
    g.undress(boots='boot')
    spine = trunk_weights()
    for name,side in (('Right',-1),('Left',1)):
        n = name[0]
        g.bone('Elbow'+n,at=name+'ForeArm',turn=(name+'Arm',name+'ForeArm',.3))
        g.bone('Wrist'+n,at=name+'Hand',turn=(name+'ForeArm',name+'Hand',.15))
    # The eaves follow the arm by most of its turn, the lower the more, so they open like a fan and it can go up.
    for k,share in enumerate((.66,.74,.82)):
        g.bone(f'Eave{k}',at='RightArm',turn=('Spine2','RightArm',share))
    g.bone('EaveLow',at='RightForeArm',turn=('Spine2','RightArm',.82))
    # The flat hakama never turns to the camera, and his head never by more than 12 degrees: the tails hang at the hips and turn with the head.
    # All the way: a share of it goes astray where his hips spin right round (AirDiveSlash).
    g.bone('Waist',at='Hips',turn=('Head','Head',0))

    dress(g)
    g.skin('Under armour',under(),spine)
    cloth, folds = coat()
    g.skin('Coat',cloth,spine)
    g.skin('Coat folds',folds,spine,line=0)
    for i,z in enumerate((14.0,9.4)):
        g.skin(f'Cord {i}',cords(z),spine,line=.5)
    for name,side in (('Right',-1),('Left',1)):
        n = name[0]
        cloth, teeth = sleeve(side)
        g.skin(name+' sleeve',cloth,sleeve_weights(name,side))
        g.skin(name+' teeth',teeth,sleeve_weights(name,side),line=0)
        _, e, w = limb(side)
        span = (w-e).length
        def far(p, e=e, axis=(w-e).normalized(), span=span):
            return ramp((p-e).dot(axis)/span,.1,.95)
        g.skin(name+' kote',kote(side),{name+'ForeArm':lambda p, far=far: 1-far(p), 'Wrist'+n:far},line=.55)
        g.skin(name+' tekko',tekko(side),{name+'Hand':1},line=.5)
    for k in (2,1,0):
        share = (.10,.42,.72)[k]
        g.skin(f'Eave {k}',sode(k,-1),{f'Eave{k}':1-share,'EaveLow':share})
    g.skin('Crest',crest(-1),{'Eave0':.9,'EaveLow':.1},line=0)

    # Over the trousers (3.7 nearer than the hips) and over the ends of the obi too (6.3), which blow back under it. It begins behind them, so both show
    # while he stands, and the rear line leans to the camera to stay clear of the thigh when he turns.
    white = [('fold',[(.34,.06),(.44,.06),(.86,1),(.40,1)]), ('fold',[(1.18,.05),(1.30,.05),(1.62,1),(1.26,1)])]
    tail(g,'Near tail',[(-5.4,.1,-1.6),(-6.9,.5,-7),(-7.0,1.0,-13),(-7.0,1.5,-19),(-7.0,2.0,-25)],
         [(-5.6,5.9,-.9),(-7.1,8.4,-7),(-7.4,11.0,-13),(-7.7,13.6,-19.3),(-8.0,16.6,-26)],'snow',white,'crimson',5)
    dark = [('deep',[(.5,.06),(.62,.06),(1.05,1),(.55,1)])]
    tail(g,'Far tail',[(4.6,.5,-1.2),(4.6,1.4,-7),(4.6,2.4,-13),(4.6,3.4,-19),(4.6,4.4,-24.5)],
         [(4.6,5.6,-.6),(4.6,9.6,-6.5),(4.6,13.6,-12.3),(4.6,17.4,-18.2),(4.6,20.8,-24.4)],'fold',dark,'wine',4)
    return g
