"""Yurei Armor (Legendary): what is left of a warrior who would not lie down.

A whole outfit (Gear.undress): the old dress is gone and there is a ghost in its place. Midnight cloth close to the body, and on it bone: a rib cage over a
blue-white soul that burns in his chest, a horned death mask on the near shoulder, splints, knee caps and boots. Round all of it hangs a shroud, torn to
strips, pale at the shoulder and burning blue where it ends. A white grave rope holds it at the waist. His scarf is the same pale cloth.
Millimetres. a is an angle round the body: 0 ahead, a quarter turn negative the near side.
"""
from outfit import *

PAINT = dict(
    night='#1b2745', nightlit='#33466f', nightdeep='#10172b', ink='#040303',
    bone='#e9eeea', bonelit='#ffffff', boneshade='#a9bccb', bonedeep='#5d7591',
    veil='#c6def0', veillit='#eef9ff', veilshade='#86acd0', veildeep='#4d6f9f', veildark='#2b426e',
    soul='#8fe9ff', hot='#f2ffff', souldeep='#2f8fd6', boot='#8da6c2')
RIM = '#dff6ff'


def bony(t, k):
    return ('bonelit^','bone','boneshade','bonedeep','bonedeep','boneshade')[k]


def edge(du, dv):
    return 'bonelit^' if dv>-.2 else 'boneshade'


def noise(a, b=0):
    return (sin(a*12.9898+b*78.233)*43758.5453)%1


# ---- the body ----------------------------------------------------------------

def body(g):
    trunk(g,'Under',[(-5,0),(-1,0),(3,0),(7,0),(11,0),(15,0),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'nightlit' if j in (3,4) and i>2 else 'night')
    leg(g,'Leggings',[(0,5.0,5.0,4.2),(.22,5.1,5.1,4.2),(.6,4.4,4.4,3.7),(1,3.7,3.5,3.4),(1.3,3.0,3.3,3.0),(1.6,2.6,2.8,2.6),(1.94,2.3,2.4,2.3)],
        lambda i,j: 'nightlit' if j==2 else 'night')
    arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.1,3.1),(.5,3.1,3.1),(1,2.6,2.6),(1.4,2.4,2.4),(1.86,1.9,1.9)],lambda i,j: 'nightlit' if j in (5,) else 'night')


def ribs(g):
    """Five pairs of ribs from the breastbone round to the back, thick ahead and pointed behind, and the soul that burns between them."""
    for sign in (-1,1):
        solid = g.solid()
        for k,(z,reach,wide) in enumerate(((16.2,14.5,1.0),(13.6,16.5,1.05),(11.0,16.5,1.02),(8.5,14.5,.92),(6.3,11.0,.78))):
            rings = []
            for i in range(9):
                t = i/8
                u, h, w = sign*mix(1.4,reach,t), mix(z,z-3.1+.35*k,t**1.5)+1.0*sin(pi*t), wide*(1-.85*t**2.4)
                rings.append([on_trunk(u/7.,h+dz*w,lift) for dz,lift in ((1,.55),(.62,1.55),(-.45,1.7),(-1,.6),(0,.1))])
            solid.loft(rings,lambda i,j: ('bonelit^','bone','boneshade','bonedeep','bonedeep')[j])
        g.skin('Ribs '+('R' if sign<0 else 'L'),solid,trunk_weights(),line=.42)
    trunk_plate(g,'Breastbone',[(-1.5,18.0),(1.5,18.0),(1.9,15.6),(1.2,13.2),(1.4,9.4),(.9,7.0),(0,4.9),(-.9,7.0),(-1.4,9.4),(-1.2,13.2),(-1.9,15.6)],lift=.8,thick=1.5,
                line=.42,bevel=.5,paint='bone',edge=edge,side='bonedeep')
    soul = g.solid()
    for grow_,lift,paint in ((1,.0,'souldeep*'),(.72,.2,'soul*'),(.40,.4,'hot*')):
        flame = [(0,15.7),(1.0,13.9),(1.35,12.4),(.9,11.0),(0,10.3),(-.9,11.0),(-1.35,12.4),(-.75,13.6)]
        soul.slab([(u*grow_*1.12,12.4+(z-12.4)*grow_) for u,z in flame],lambda u,v,r,l=lift: on_trunk(u/7.,v,2.4+l+r),.18,paint)
    g.skin('Soul',soul,trunk_weights(),line=.35)


def rope(g):
    """The grave rope: two thick white cords wound round him, a knot, and folded papers that hang from it."""
    belt(g,'Rope',[(5.5,.0),(5.2,.75),(4.0,1.05),(3.0,.7),(2.75,.35),(2.5,.85),(1.2,1.2),(.1,.8),(-.15,.4),(-.4,.8),(-1.2,.7),(-1.5,0)],
         ['veil^','veilshade','veildeep','veildark','veillit^','veil','veilshade','veildark','veilshade','veildeep','veildark'],line=.5,n=20)
    for name,at,r in (('Knot a',(-4.2,-6.3,2.6),1.9),('Knot b',(-5.2,-5.2,.7),1.55)):
        ball = g.solid()
        c = V(at)
        ball.loft([[c+V((r*sin(b)*cos(tau*k/9)*.8,r*sin(b)*sin(tau*k/9),r*cos(b))) for k in range(9)] for b in (.25,.8,1.35,1.9,2.45,2.9)],['veillit','veillit','veil','veil','veilshade'])
        g.rigid(name,'Hips',ball,line=.45)


def shoulders(g):
    """The death mask of the man this was, on the near shoulder: it keeps its face to the camera whichever way his chest turns, and rises with the arm."""
    g.bone('SodeR',at='RightArm',turn=('Spine2','Head',.72))
    look, lean = radians(20), radians(-6)
    ahead, up, out = V((-sin(look),-cos(look),0)), V((sin(lean),0,cos(lean))), V((-cos(look),sin(look),.05))
    here = AT['RightArm']

    def at(p, q, r, depth=2.6):         # no nearer: a raised blade passes 5.9 mm before the shoulder
        return here+ahead*(p-1.6)+up*(q-.8)+out*(depth+r-(p*p+q*q*.6)/34)
    mask = g.solid()
    # two plates under it, the lower the longer, that fall over the arm like hair
    for k,(drop,wide,paint) in enumerate(((-11.6,5.0,'boneshade'),(-8.8,5.7,'bone'))):
        strands = [(-wide,-1),(-wide*1.06,drop*.62),(-wide*.74,drop*.9),(-wide*.52,drop*.66),(-wide*.2,drop),(wide*.12,drop*.7),(wide*.42,drop*.94),(wide*.66,drop*.62),(wide*.92,drop*.7),(wide,-1)]
        mask.slab(strands,lambda p,q,r,k=k: at(p,q,r,1.0+.7*k),.9,paint,bevel=.55,edge=lambda du,dv: 'bonelit^' if du<0 else 'bonedeep',side='bonedeep')
    face = [(0,6.6),(3.0,6.0),(5.2,3.9),(5.7,1.2),(4.5,-1.2),(4.7,-3.0),(3.0,-5.6),(1.0,-6.9),(-1.6,-6.2),(-3.4,-4.4),(-4.6,-1.6),(-5.6,.8),(-5.3,3.6),(-3.2,5.9)]
    mask.slab(face,lambda p,q,r: at(p,q,r,2.5),1.35,'bone',bevel=.95,edge=lambda du,dv: 'bonelit^' if dv>0 or du<-.6 else 'boneshade',side='bonedeep')
    # eyes, the hole of the nose, teeth
    for shape,paint,lift in (([(1.0,1.6),(4.6,2.7),(4.4,.2),(2.4,-.6),(1.1,.2)],'ink!',.0),([(-.6,1.5),(-4.4,2.9),(-4.2,.4),(-2.4,-.5),(-.8,.1)],'ink!',.0),
                             ([(1.7,1.2),(3.9,1.9),(3.5,.4),(2.4,.1)],'soul*',.14),([(-1.3,1.1),(-3.6,2.0),(-3.3,.5),(-2.2,.1)],'soul*',.14),
                             ([(2.2,1.0),(3.2,1.3),(2.9,.6)],'hot*',.28),([(-1.8,1.0),(-2.9,1.35),(-2.6,.6)],'hot*',.28),
                             ([(.2,-.5),(.9,-1.9),(-.6,-1.9)],'ink!',.0),
                             ([(3.9,-4.1),(2.4,-2.9),(-1.6,-2.8),(-3.5,-3.7),(-2.2,-4.0),(-1.7,-4.9),(-1.0,-3.9),(-.2,-5.1),(.6,-3.9),(1.4,-5.0),(2.1,-4.0),(2.9,-4.8)],'ink!',.0)):
        mask.slab(shape,lambda p,q,r,l=lift: at(p,q,r+1.4+l,2.5),.12,paint)
    g.skin('Mask',mask.translate(V((0,0,0))),{'SodeR':1.},line=.5)
    # its two horns, swept back and up; behind them the rest of a crest
    horns = g.solid()
    for path,wide in (([(3.6,5.0,.6),(4.4,8.2,.8),(2.6,11.8,1.0),(-1.6,14.6,1.0)],1.25),([(-2.6,5.2,.6),(-5.0,8.4,.4),(-9.2,10.4,.2),(-14.2,10.6,0)],1.45),
                      ([(-4.8,2.6,.2),(-8.6,4.4,0),(-12.8,4.6,-.2),(-16.6,3.0,-.4)],1.25),([(-5.0,-.2,0),(-8.8,-.4,-.2),(-12.2,-1.8,-.4),(-15.0,-4.4,-.6)],1.05)):
        blade(horns,[at(p,q,r) for p,q,r in path],[(0,wide),(.35,wide*.92),(.75,wide*.5),(1,.05)],lambda p: out,1.1,bony,steps=8)
    g.skin('Horns',horns,{'SodeR':1.},line=.5)
    # the far shoulder: three ribs, one over the other
    g.bone('SodeL',at='LeftArm',turn=('Spine2','LeftArm',.6))
    far = g.solid()
    for k,(z,long) in enumerate(((1.8,6.0),(-1.2,6.6),(-4.4,6.2))):
        blade(far,[(2.6+.9*sin(.5*k),-long,z-1.6),(4.7,-long*.45,z+.2),(5.0,long*.4,z),(3.4,long+1.6,z-1.8)],[(0,.2),(.3,1.6),(.7,1.5),(1,.05)],lambda p: V((1,0,.2)),1.0,bony,steps=8)
    g.rigid('Far guard','SodeL',far,line=.5)


def limbs(g):
    # torn wide sleeves of the shroud hang from the elbow, over a bone splint and bare midnight cloth
    arm(g,'Torn sleeve',[(.42,3.35,3.35),(.75,3.9,3.7),(1.0,4.7,4.1,.7),(1.17,5.3,4.4,1.5)],
        lambda i,j: ('veillit' if j in (3,4,5) else 'veil' if j<8 else 'veilshade'),line=.55)
    arm_plate(g,'Splint',[(-2.1,1.22),(-1.6,1.08),(0,1.02),(1.6,1.08),(2.1,1.22),(1.7,1.6),(1.9,1.78),(0,1.98),(-1.9,1.78),(-1.7,1.6)],lambda t: mix(2.6,2.0,clamp(t-1)),
              thick=.95,line=.45,bevel=.5,paint='bone',edge=edge,side='bonedeep')
    arm(g,'Bracelet',[(1.74,2.2,2.2),(1.76,2.7,2.7),(1.86,2.65,2.65),(1.88,2.1,2.1)],['souldeep*','soul*','souldeep*'],line=.4)
    knees(g,'Knee',[(0,4.6),(2.2,3.4),(3.1,.9),(2.2,-1.8),(0,-4.4),(-2.2,-1.8),(-3.1,.9),(-2.2,3.4)],3.7,thick=1.3,paint='bone',bevel=.9,edge=edge,side='bonedeep')
    # two shin bones, the soul between them
    leg(g,'Marrow',[(1.24,3.5,3.5,3.2),(1.28,3.7,3.6,3.35),(1.84,2.9,2.9,2.8),(1.88,2.5,2.5,2.4)],lambda i,j: 'nightdeep' if i!=1 else 'souldeep*' if j in (1,2) else 'nightdeep',line=.5)
    shin = lambda t: (mix(3.75,2.95,clamp((t-1.28)/.56)),)*2+(mix(3.4,2.85,clamp((t-1.28)/.56)),)
    for name,a in (('Shin a',radians(-8)),('Shin b',radians(68)),('Shin c',radians(150))):
        leg_plate(g,name,[(-1.7,1.20),(0,1.10),(1.7,1.20),(1.25,1.38),(1.05,1.66),(1.7,1.84),(0,1.92),(-1.7,1.84),(-1.05,1.66),(-1.25,1.38)],shin,a=a,thick=.95,line=.42,
                  bevel=.45,paint='bone',edge=lambda du,dv: 'bonelit^' if dv<.2 else 'boneshade',side='bonedeep')
    boots(g,'Boot',lambda i,j: 'bone' if j<3 else 'boneshade','bonelit')


def skirts(g):
    """Two layers of torn strips round each thigh, the under one longer and darker."""
    for side in ('Right','Left'):
        rows = []
        for k,(turn,long,wide) in enumerate(((-140,23,5.0),(-86,25,5.2),(-32,19,4.6),(24,17,4.6),(82,22,5.2),(150,22,5.4))):
            rows.append(dict(turn=turn,outline=torn(wide,long,2,k+1,.40),lift=.6*(k%2),paint='veilshade' if k%2 else 'veildeep',bevel=0,side='veildark'))
        skirt(g,'Shroud low',side,rows,start=.6,line=.5,flare=.10)
        rows = []
        for k,(turn,long,wide) in enumerate(((-112,16,5.4),(-52,14,5.0),(4,10.5,4.4),(62,13,5.0),(130,16,5.6))):
            rows.append(dict(turn=turn,outline=torn(wide,long,2,k+11,.42),lift=1.05+.75*(k%2),paint='veil' if k%2 else 'veillit',bevel=0,side='veilshade'))
        skirt(g,'Shroud high',side,rows,start=1.4,line=.5,flare=.10)


# ---- the shroud ----------------------------------------------------------------

def tattered(last, teeth, long, seed, bite=.24):
    """A torn hem as (a, s) from the first line to the last, and the tips of its teeth."""
    hem, tips = [], []
    for k in range(teeth):
        a0, a1 = last*k/teeth, last*(k+1)/teeth
        end = long*(1-.24*noise(seed,k)) if k<teeth-1 else long
        tip = mix(a0,a1,.52+.3*noise(seed+3,k))
        cut = end-bite*(.7+.6*noise(seed+7,k))
        hem += [(a0+.02,cut),(mix(a0,tip,.4),end-.10-.05*noise(seed,k+20)),(tip,end),(mix(tip,a1,.35),end-.12),(mix(tip,a1,.5),cut+.03)]
        tips.append((a0,tip,a1,end,cut))
    hem[0], hem[-1] = (0,hem[0][1]), (last,hem[-1][1])
    return hem, tips


def sheet(last, teeth, long, seed, tones, bite=.24):
    """The shapes of one layer of the shroud: cloth, its folds in shade and in light, and its hem on fire. tones: cloth, shade, light, burning, hottest."""
    cloth, shade, light, fire, hot = tones
    hem, tips = tattered(last,teeth,long,seed,bite)
    shapes = [(cloth,[(0,0),*hem,(last,0)]+[(last-k,0) for k in range(1,last)],0)]
    for k,(a0,tip,a1,end,cut) in enumerate(tips):
        w = a1-a0
        shapes.append((shade,[(a0+w*.06,.05),(a0+w*.40,.05),(mix(a0,tip,.72),end*.62),(tip-.02*w,end-.05),(mix(a0,tip,.42),end-.14),(a0+w*.10,cut-.04)],.12))
        if k%2==0 and light:
            shapes.append((light,[(a0+w*.62,.04),(a0+w*.84,.04),(mix(tip,a1,.42),cut-.08),(mix(tip,a1,.22),cut-.02)],.2))
        if fire:
            s = end-.17
            shapes.append((fire,[(mix(a0,tip,.50),end-.115),(mix(a0,tip,.85),s-.05),(tip+.0*w,s+.02),(mix(tip,a1,.24),s-.02),(mix(tip,a1,.33),end-.13),(tip,end-.004)],.28))
        if hot:
            shapes.append((hot,[(mix(a0,tip,.86),end-.06),(tip,end-.10),(mix(tip,a1,.12),end-.06),(tip,end-.012)],.4))
    return shapes


def away(chains, mm):
    return [[(x+mm,y,z) for x,y,z in line] for line in chains]


def shroud(g):
    # It hangs from a joint that takes less than half the turn of his chest, so it lies broad in the picture whichever way he turns.
    g.bone('Back',at='Spine2',turn=('Spine2','Head',.6))
    under = [[(3.4,4.8,3.0),(4.0,8.0,-6),(4.0,11,-17),(3.8,13.8,-29),(3.6,16.5,-41),(3.4,19,-50)],
             [(1.6,6.6,4.2),(1.6,14.0,-4.4),(1.2,21.0,-15),(.6,27.4,-27),(.2,33.4,-38),(0,39,-47)],
             [(-.4,6.0,4.8),(-.4,15.6,0),(-.6,25.6,-8.4),(-1.2,35.2,-18),(-1.8,44.0,-28),(-2.2,52,-37)]]
    g.cloth('Shroud',root='Back',chains=away(under,2.0),shapes=sheet(2,5,1.0,5,('veildeep','veildark',None,'souldeep*','soul*'),.30),line=.6,
            stiffness=.115,drag=.76,gravity=.05,wind=.08,lift=.38,wave=.12,waveHz=.6,leash=16,floor=True,legs=False)
    chains = [[(3.4,3.4,3.4),(3.4,5.8,-5.4),(3.4,7.8,-15),(3.4,9.4,-25.4),(3.4,11.0,-36)],
              [(1.2,6.4,5.0),(1.2,12.2,-4.0),(1.2,17.4,-14.0),(1.0,22,-25),(.8,26.2,-36.4)],
              [(-.8,6.6,5.6),(-.8,15.2,-1.4),(-1.2,23.8,-10.6),(-1.8,31.6,-21),(-2.4,38.6,-32)],
              [(-2.1,5.2,5.8),(-2.1,15.6,3.2),(-2.4,26.4,-3.0),(-3.0,37,-11.6),(-3.6,46.6,-21.5)]]
    g.cloth('Mantle',root='Back',chains=away(chains,1.6),shapes=sheet(3,5,1.0,2,('veil','veilshade','veillit','soul*','hot*'),.26),line=.6,
            stiffness=.15,drag=.74,gravity=.05,wind=.07,lift=.30,wave=.10,waveHz=.65,leash=12,floor=True,legs=False)
    short = [[(1.2,4.6,4.8),(1.0,7.6,-1.6),(.8,9.6,-9),(.6,11,-17)],
             [(-1.6,6.8,6.0),(-1.8,13.6,1.0),(-2.0,20,-6.0),(-2.4,25.6,-14)],
             [(-3.4,5.0,6.2),(-3.4,14.8,4.6),(-3.7,25,-.2),(-4.1,34,-7)]]
    g.cloth('Cowl',root='Back',chains=away(short,1.6),shapes=sheet(2,4,1.0,8,('veillit','veil','bonelit',None,None),.30),line=.6,
            stiffness=.24,drag=.70,gravity=.04,wind=.05,lift=.22,wave=.06,waveHz=.8,leash=6,floor=True,legs=False)
    # Before his thighs hangs one long strip from the knot of the rope.
    strip = [[(-7.2,-7.6,.8),(-7.8,-8.2,-5),(-8.0,-8.4,-12),(-8.0,-8.4,-19),(-8.0,-8.2,-26)],[(-7.0,-3.0,1.0),(-7.6,-2.6,-5),(-7.8,-2.2,-12),(-7.8,-1.8,-18),(-7.8,-1.4,-24)]]
    g.cloth('Strip',root='Hips',chains=strip,shapes=[('veil',[(0,0),(0,.70),(.16,.98),(.34,.80),(.5,.90),(.66,.72),(.86,1.0),(1,.66),(1,0)],0),
            ('veilshade',[(.06,.04),(.34,.04),(.36,.7),(.2,.88),(.08,.66)],.12),('veillit',[(.62,.04),(.82,.04),(.84,.72),(.7,.62)],.12),
            ('soul*',[(.08,.86),(.16,.97),(.28,.86),(.18,.78)],.24),('soul*',[(.78,.86),(.86,.98),(.95,.8),(.86,.76)],.24)],
            line=.55,stiffness=.14,drag=.72,gravity=.07,wind=.05,lift=.26,wave=.07,waveHz=.7,leash=8,floor=True,legs=False)


def build():
    g = Gear('yurei_yoroi',rim=RIM,paint=PAINT)
    g.undress(scarf=('veillit','veil','veilshade','veildeep'),boots='boot')
    body(g)
    shroud(g)
    ribs(g)
    rope(g)
    skirts(g)
    limbs(g)
    shoulders(g)
    return g
