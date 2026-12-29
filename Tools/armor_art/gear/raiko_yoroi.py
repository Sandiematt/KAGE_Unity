"""Raiko Armor: a storm lord in obsidian and gold.

The silhouette is a hawk with raised wings. Each shoulder guard is four long lames that start at the chest, wrap the
deltoid and sweep back and up into gold points. Under them a deep-chested do with the storm wheel on its right front
(it faces the camera in his stance and his guard), pointed kusazuri, slim kote and suneate with a gold ridge, and a
short split mantle behind the hips. Millimetres, each piece in the upright frame of its own joint: +X his left,
-Y ahead, +Z up. The right side is modelled, the left one mirrored.
A whole outfit (Gear.undress): under the plates close black silk with a gold welt down each leg, a broad belt with gold lips and the storm's bolt for a
clasp, three rows of gilded lames on each thigh, a hawk's beak over each knee, and boots of the same iron. His scarf is storm gold.
"""
from gearkit import *
import outfit as wear

PAINT = dict(
    deep='#0f0d14', iron='#2b2834', sheen='#474357', night='#14121a',
    gold='#d9a441', pale='#ffe08a', bronze='#7a5520', bolt='#fff3c4',
    coat='#1d1a24', coatlit='#34303f', lining='#33240f', liningedge='#4d3818',
    silk='#f0b93e', silkmid='#c78a24', silkshade='#7d5014', silkdeep='#472c0a', boot='#38343f')
RIM = '#ffd66e'


def mix(a, b, t):
    return a+(b-a)*t


def table(rows, t):
    """Smooth reading of (t, value, ...) rows."""
    for (a,*p),(b,*q) in zip(rows,rows[1:]):
        if t<=b:
            f = max(0,(t-a)/(b-a))
            return [mix(u,w,f) for u,w in zip(p,q)]
    return list(rows[-1][1:])


# ---- shoulder: the storm wing ------------------------------------------------

# front y, tip y, height at the front, rise of the tip, widest half width, how far out of the joint, lean of its face, splay, how far it goes with the elbow
LAMES = [(-3.6,23.0, 4.0,17.5,3.4,4.4,36,1.2,0),
         (-5.6,20.6, 0.4,12.0,3.1,4.4,23,1.0,.12),
         (-5.4,16.6,-3.5,5.6,2.9,4.3,21,.8,.30),
         (-4.6,11.8,-7.3,.8,2.65,4.2,19,.6,.48)]
WIDTH = [(0,.42),(.05,.72),(.16,.95),(.42,1.),(.66,.86),(.84,.54),(.94,.25),(1,.03)]
FAR_RISE = 2.5
LIP = .54           # mm, the gold edge


def lame(solid, spec):
    front, tip, base, rise, half, out, lean, splay, _ = spec
    n = 18

    def centre(s):
        y = mix(front,tip,s)
        wrap = 1-.42*max(0,min(1,-y/6.2))**2
        return V((-(out*wrap+splay*max(0,s-.3)**2*2), y, base+rise*max(0,(s-.18)/.82)**1.75))
    rings = []
    for i in range(n+1):
        s = i/n
        c = centre(s)
        along = (centre(min(1,s+.02))-centre(max(0,s-.02))).normalized()
        face = -X-along*(-X).dot(along)
        face.normalize()
        up = along.cross(face).normalized()
        a = radians(lean)
        up, face = up*cos(a)-face*sin(a), face*cos(a)+up*sin(a)
        w = max(.05,half*table(WIDTH,s)[0])
        lip = min(LIP,w*.8)
        thick = min(1,.25+w/2)
        section = [(w,.0),(w-min(.55,w*.4),.42*thick),(w*.02,.66*thick),(-w+lip,.5*thick),
                   (-w+lip,.72*thick),(-w+.06,.66*thick),(-w,.2*thick),(-w+.06,-.38*thick),
                   (-w+lip,-.4*thick),(w-.12,-.38*thick)]
        ring = []
        for v,h in section:
            ring.append(c+up*v+face*h)
        rings.append(ring)

    def tone(i, j):
        if i>=n-3:
            return ('pale!','pale!','gold!','gold!','gold!','bronze!','bronze!','gold!','gold!','bronze!')[j]
        return ('sheen^','iron','night','bronze!','gold!','bronze!','bronze!','gold!','iron','night')[j]
    solid.loft(rings,tone)


def wing(g):
    """The lames, each a piece of its own: the lower ones go part of the way with the elbow, so they ride on the sleeve and slide over one another when
    the arm comes up."""
    for side,letter,sign in (('Right','R',1),('Left','L',-1)):
        shoulder = g.place(side+'Arm')
        # The elbow of the bind pose is out to the side. A lame is modelled where it hangs over an arm that is down.
        hanging = V((0,0,-10.6))-(g.place(side+'ForeArm')-shoulder)
        for k,(front,tip,base,rise,*rest) in enumerate(LAMES):
            plate, follow = g.solid(), rest[-1]
            # The far wing is raised a little more, so that it shows over the near one.
            lame(plate,(front,tip,base,rise+FAR_RISE*(sign<0),*rest))
            plate.vertices = [shoulder-hanging*follow+V((p.x*sign,p.y,p.z)) for p in plate.vertices]
            g.skin(f'Sode {k} {letter}',plate,{'Sode'+letter:1-follow,'SodeElbow'+letter:follow} if follow else {'Sode'+letter:1})


# ---- trunk ---------------------------------------------------------------------

# height above the joint, half width, front, back. His blade lies 9.5 mm nearer than the spine in his stance and his guard: nothing here may reach that,
# whichever way he turns. The waist is narrow enough to go under the obi.
TRUNK = [(-5.6,4.9,5.3,5.3),(-3.4,5.4,6.0,5.7),(-.6,6.7,7.5,6.9),(3,7.2,8.1,7.5),(6,7.2,7.9,7.6),(8.5,6.5,6.6,7.1),(10.2,5.2,5.0,6.0)]


def trunk(z, extra, a):
    w, f, b = table(TRUNK,z)
    c = cos(a)
    keel = .5*max(0,1-abs(a)/.34) if c>0 else 0
    return V(((w+extra)*sin(a), -((f if c>0 else b)+extra+keel)*c, z))


def cuirass(g):
    do = g.solid()
    n = 24
    angles = [tau*j/n for j in range(n)]
    angles = [a if a<=pi else a-tau for a in angles]

    def shell(rows, tones):
        do.loft([[trunk(z,e,a) for a in angles] for z,e in rows],tones)
    # The waist goes under the obi. Two lames, then the breast. Each lame's lower edge stands out over the one below it.
    shell([(-5.6,-.6),(-5.6,.1),(-3.0,.0),(-2.9,-.6)],['deep','night','deep'])
    shell([(-3.5,-.6),(-3.5,.5),(-3.2,.52),(-.9,.05),(-.8,-.6)],['deep','sheen','iron','deep'])
    shell([(-1.3,-.6),(-1.3,.58),(-.75,.62),(-.7,.38),(2.9,.42),(6.4,.4),(8.7,.3),(8.75,.62),(9.3,.55),(9.6,-.4)],
          lambda i,j: ('deep','gold!','bronze!','night','sheen' if j in (n-1,n-2,n-3) else 'iron','sheen','bronze!','gold!','deep')[i])
    # A ridge down the back.
    do.loft([[trunk(z,e,a) for a,e in ((pi-.09,.3),(pi-.04,1.05),(-pi+.04,1.05),(-pi+.09,.3))] for z in (.3,4,8.2)],['gold!','gold!'])
    return do


MON_AT, MON_Z = -46, 2.9      # degrees to his right of straight ahead, mm above the joint


def mon(g):
    a = radians(MON_AT)
    out = radial(a)
    out = (out*cos(radians(3))+Z*sin(radians(3))).normalized()
    side = Z.cross(out).normalized()
    up = out.cross(side)
    at = trunk(MON_Z,.45,a)
    boss, art = g.solid(), g.solid()
    boss.profile(at,side,up,[(-2.3,3.9,3.9),(-.35,4.55,4.55),(.1,4.55,4.55),(.42,4.2,4.2),(.42,3.78,3.78),(.12,3.6,3.6)],
                 ['bronze','gold','gold!','pale!','deep!'],n=24)
    art.ring(at+out*.16,side,up,2.75,.17,'bronze!')
    for k in range(8):
        b = tau*(k+.5)/8
        art.profile(at+(side*cos(b)+up*sin(b))*2.75,side,up,[(.1,.74,.74),(.42,.74,.74),(.55,.5,.5)],['gold*','pale*'],n=8)
    for tri in ([(.75,2.05),(-1.15,-.3),(.45,-.3)],[(-.75,-2.05),(1.15,.3),(-.45,.3)]):
        art.loft([[at+side*x+up*y+out*h for x,y in tri] for h in (.1,.62)],['bolt*'])
    return boss, art


# ---- kusazuri -------------------------------------------------------------------

# On one thigh: top (x, y), hem (x, y), length, half width, turn of its face (degrees from straight ahead to the outside), how much of the thigh's swing
# it takes. The camera sees the outside of the near leg and the inside of the far one, so there is a set on both sides of each drawn thigh (CONTRACT 3).
# Shallow in x: seen from the side they lie between his trousers (4 mm nearer than the thigh's axis) and the tails of his obi (6.4 mm).
TONGUES = [((2.4,-3.6),(3.4,-7.2),14.2,3.6,45,.74),
           ((3.5, 0.1),(4.8,-0.3),16.0,4.1,90,.84),
           ((2.4, 3.6),(3.4, 7.0),14.2,3.6,136,.70)]


def tongue(panel, spec, sign):
    (x0,y0),(x1,y1),length,half,angle,_ = spec
    top, low = V((x0*sign,y0,.8)), V((x1*sign,y1,.8-length))
    out = radial(radians(angle)*sign)
    down = (low-top).normalized()
    side = down.cross(out).normalized()
    out = side.cross(down)

    def plate(rows, tones):
        rings = []
        for v,w,lift in rows:
            c = top+(low-top)*v+out*lift
            e = min(.5,w*.9)
            t = min(1,.3+w/2.2)
            rings.append([c+side*u+out*h for u,h in ((w,0),(w-.04,.25*t),(w-e,.3*t),(0,.7*t),(-w+e,.3*t),(-w+.04,.25*t),(-w,0),(-w+.2,-.35*t),(w-.2,-.35*t))])
        panel.loft(rings,tones)
    trim = lambda i, j: ('bronze!','gold!','sheen','night','gold!','bronze!','deep','iron','deep')[j]
    # The pointed lower plate, and the short plain one it hangs from.
    plate([(.3,half*.86,0),(.6,half*1.0,.05),(.72,half*.96,.05),(.87,half*.52,.03),(.955,half*.2,.0),(1,.04,0)],trim)
    plate([(.04,half*.66,0),(.2,half*.76,.2),(.4,half*.92,.5),(.43,half*.92,.35)],
          lambda i,j: 'night' if i==2 else ('night','iron','sheen','night','night','deep','deep','deep','deep')[j])


def hang(limb):
    """A share of a thigh's swing that grows from the belt down."""
    return lambda p: limb*max(0,min(1,(-p.z+.5)/9))


# ---- limbs ------------------------------------------------------------------------

def vambrace(g):
    """Along the forearm: from under the sleeve to the wrist, eight-sided, a gold ridge on the back of the arm."""
    axis = V((-.6432,-.0305,-.7651)).normalized()
    back = V((axis.z,0,-axis.x)).normalized()       # out and up, away from the palm
    across = back.cross(axis).normalized()
    kote = g.solid()
    shape = [(-7,1.0),(7,1.0),(48,.98),(95,.95),(140,.98),(180,1.0),(220,.98),(265,.95),(312,.98)]

    def rings(rows):
        out = []
        for t,r,ridge,slant in rows:
            ring = []
            for deg,k in shape:
                a = radians(deg)
                e = ridge if abs(deg)<10 else 0
                ring.append(axis*(t+slant*max(0,cos(a))**2)+(back*cos(a)+across*sin(a))*(r*k+e))
            out.append(ring)
        return out
    kote.loft(rings([(2.3,2.4,0,-.6),(2.35,3.0,.3,-.6),(2.95,3.0,.3,-.6),(3.0,2.8,.5,-.5),(5.7,2.7,.55,0),(8.0,2.45,.45,.4),
                     (8.05,2.7,.2,.4),(8.6,2.55,.2,.5),(8.65,1.9,0,.5)]),
              lambda i,j: ('deep','gold!','bronze!','iron','iron','bronze!','gold!','deep')[i] if i not in (3,4) else
              'gold!' if j==0 else ('sheen' if j in (1,8) else 'iron' if j in (2,7) else 'night'))
    return kote


SHIN = 18.7         # mm from the knee to the ankle


def greave(g):
    """Round the drawn shin, from the band of his hakama to the boot. In the frame of a drawn shin the leg runs straight down from the knee (CONTRACT 3).

    A kick shortens the leg in the picture or points it at the camera, so the lower end goes some of the way with the ankle. Not all of it: the ankle of a
    leg that slants away lies farther than his flat drawn shin, and the guard would sink into it. For the same reason it is deep across the leg, with a broad flat side.
    """
    knee, ankle = g.place('RightLeg'), g.place('RightFoot')
    shin, shares = g.solid(), {}
    arc = [-8,8,42,80,115,155,205,245,280,318]

    def ring(t, f, s, b, ridge, tip):
        points = []
        for deg in arc:
            a = radians(deg)
            c = cos(a)
            along = t-tip*max(0,c)**3
            share = .45*along/SHIN
            p = knee.lerp(ankle,share)+Z*(share*SHIN-along)-Y*(c*(f if c>0 else b)+(ridge if abs(deg)<10 else 0))-X*(s*max(-1,min(1,1.45*sin(a))))
            shares[near(p)] = share
            points.append(p)
        return points
    rows = [(8.7,3.8,4.1,3.6,0,2.4),(8.7,4.8,5.0,4.5,.2,2.4),(9.25,4.85,5.05,4.55,.2,2.4),(9.3,4.5,4.8,4.2,.5,2.3),(12.4,3.8,4.9,3.7,.55,.6),
            (15.0,3.3,5.0,3.3,.45,0),(15.05,3.65,5.3,3.6,.2,0),(15.6,3.7,5.3,3.65,.2,0),(15.65,2.8,4.5,2.8,0,0)]

    def tone(i, j):
        if i in (0,7):
            return 'deep'
        if i in (1,6):
            return 'gold!'
        if i in (2,5):
            return 'bronze!'
        return ('gold!','sheen','iron','iron','night','night','night','iron','iron','sheen')[j]
    shin.loft([ring(*r) for r in rows],tone)
    g.skin('Suneate R',shin,{'RightLeg':1,'AnkleR':lambda p: shares[near(p)]},line=.5)


def near(p):
    return round(p.x,3),round(p.y,3),round(p.z,3)


# ---- mantle -------------------------------------------------------------------------

def line(a, b, bow, n=8):
    """A chain from root to hem, bowed backwards."""
    a, b = V(a), V(b)
    return [tuple(a+(b-a)*(i/(n-1))+V((0,bow*sin(pi*i/(n-1)),0))) for i in range(n)]


def mantle(g):
    settings = dict(line=.6,stiffness=.15,drag=.72,gravity=.05,wind=.05,lift=.3,wave=.07,waveHz=.8,leash=8,floor=True,legs=False)
    # The far half shows its bronze lining, the near one its outside: two values, so the split reads.
    far = [line((2.6,3.6,.6),(2.6,11.5,-20.5),1.2),line((2.6,5.4,1.0),(2.6,17.5,-19.5),1.8),line((2.6,6.4,1.6),(2.6,23,-15.5),2.4)]
    near = [line((.6,1.8,.4),(.6,4.6,-22.5),.6),line((.6,4.2,.6),(.6,9.4,-24.5),1.2),line((.6,6.0,1.0),(.6,14.8,-21),1.8)]
    for name,chains,paint in (('Mantle far',far,('lining','liningedge')),('Mantle near',near,('coat','coatlit'))):
        hem = [(0,.72),(.6,.88),(1.12,1.0),(1.55,.88),(2,.70)]
        body = [(0,0),(1,0),(2,0)]+hem[::-1]
        inner = [(.1,.70),(.64,.835),(1.12,.945),(1.49,.835),(1.88,.675)]
        g.cloth(name,root='Hips',chains=chains,
                shapes=[('gold!',body,0),
                        (paint[0],[(.09,0),(1,0),(1.9,0)]+inner[::-1],.12),
                        (paint[1],[(1.02,.05),(1.5,.05),(1.47,.825),(1.12,.93)],.24)],
                **settings)


# ---------------------------------------------------------------------------------------

def dress(g):
    wear.trunk(g,'Silk',[(-5,0),(-1,0),(3,0),(7,-.5),(11,-.6),(15,-.5),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'coatlit' if j==3 else 'coat')
    wear.arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.1,3.1),(.6,3.2,3.2),(1,2.8,2.8),(1.35,2.4,2.4),(1.86,1.9,1.9)],lambda i,j: 'gold!' if i in (3,) and False else 'coatlit' if j==5 else 'coat')
    wear.leg(g,'Hose',[(0,5.2,5.3,4.3),(.25,5.7,5.6,4.4),(.6,5.0,5.0,4.0),(1,3.9,3.7,3.5),(1.3,3.1,3.4,3.1),(1.6,2.7,2.9,2.7),(1.94,2.4,2.5,2.4)],
             lambda i,j: 'gold!' if j==4 and i>0 else 'coatlit' if j==2 else 'night' if j in (6,7) else 'coat')
    wear.belt(g,'Belt',[(5.8,.1),(5.5,.8),(4.9,.95),(4.5,.7),(-.2,.8),(-.6,1.05),(-1.2,.9),(-1.5,.1)],['pale^','gold','bronze','iron','pale^','gold','bronze'])
    s = g.solid()
    a = radians(-36)
    out, along = V((sin(a),-cos(a),0)), V((cos(a),sin(a),0))
    middle = V((sin(a)*6.5,-cos(a)*6.8,2.2))
    s.slab([(1.7,5.0),(-2.4,.7),(-.2,.4),(-1.5,-4.8),(2.7,.9),(.6,1.3)],lambda u,v,r: middle+along*u+Z*v+out*r,1.1,'gold',bevel=.4,edge=lambda du,dv: 'pale^' if dv>0 else 'bronze',side='bronze')
    g.skin('Clasp',s,{'Hips':1.},line=.45)
    # Three rows of lames on the front and the near side of each thigh, gold along the lower edge.
    thigh = lambda t: (mix(5.8,4.4,wear.clamp(t/.95)),)*2+(mix(4.5,3.7,wear.clamp(t/.95)),)
    for k,(t0,t1,w) in enumerate(((.18,.44,4.6),(.40,.66,4.3),(.62,.90,3.8))):
        wear.leg_plate(g,f'Haidate {k}',[(-w,t0),(w,t0),(w,t1-.05),(w*.3,t1),(0,t1+.045),(-w*.3,t1),(-w,t1-.05)],thigh,a=radians(38),thick=.8,lift=.85-.22*k,line=.45,
                       bevel=.55,paint='iron',edge=lambda du,dv: 'gold' if dv>.3 else 'sheen^' if dv<-.3 else 'bronze',side='deep')
    wear.knees(g,'Beak',[(0,5.6),(2.2,4.2),(3.3,1.2),(2.0,-1.8),(0,-5.6),(-2.0,-1.8),(-3.3,1.2),(-2.2,4.2)],3.8,thick=1.4,paint='gold',bevel=.9,
               edge=lambda du,dv: 'pale^' if dv>-.2 else 'bronze',side='bronze')
    wear.boots(g,'Boot',lambda i,j: 'iron' if j in (1,2) else 'night','gold')


def build():
    g = Gear('raiko_yoroi',rim=RIM,paint=PAINT)
    g.undress(scarf=('silk','silkmid','silkshade','silkdeep'),boots='boot')
    g.bone('Chest',at='Spine1',turn=('Spine1','Spine2',.5))
    # The head is drawn level and in profile whatever the trunk does, so a wing that turns with it stays a raised wing in the picture. Turned with the
    # chest it hides behind the scarf in his stance (43 degrees) and stands up before his eye when he leans into a run (48).
    for side,letter in (('Right','R'),('Left','L')):
        g.bone('Sode'+letter,at=side+'Arm',turn=('Head','Head',0))
        g.bone('SodeElbow'+letter,at=side+'ForeArm',turn=('Head','Head',0))
        g.bone('Wrist'+letter,at=side+'Hand',turn=(side+'ForeArm',side+'ForeArm',0))
        g.bone('Ankle'+letter,at=side+'Foot',turn=(side+'Leg',side+'Leg',0))
    g.rigid('Do','Chest',cuirass(g))
    boss, art = mon(g)
    g.rigid('Mon boss','Chest',boss,line=.45)
    g.rigid('Mon','Chest',art,line=0)
    wing(g)
    for k,spec in enumerate(TONGUES):
        for sign,face in ((-1,'outside'),(1,'inside')):
            panel = g.solid()
            tongue(panel,spec,sign)
            g.skin(f'Kusazuri {k} {face} R',panel,{'Hips':1,'RightUpLeg':hang(spec[5])},line=.5)
            g.mirror(f'Kusazuri {k} {face} R',f'Kusazuri {k} {face} L')
    # The hand is drawn nearer the camera than the elbow: the guard goes with both.
    elbow, reach = g.place('RightForeArm'), g.place('RightHand')-g.place('RightForeArm')
    kote = vambrace(g).translate(elbow)
    g.skin('Kote R',kote,{'RightForeArm':1,'WristR':lambda p: max(0,min(1,(p-elbow).dot(reach)/reach.dot(reach)))},line=.5)
    g.mirror('Kote R','Kote L')
    greave(g)
    g.mirror('Suneate R','Suneate L')
    mantle(g)
    dress(g)
    return g
