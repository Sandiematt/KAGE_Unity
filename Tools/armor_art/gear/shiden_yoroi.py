"""Shiden Armor (trophy, from Shiden): the violet flash. A spearman's long riding coat of midnight blue, open in front, with a lining the colour of his lightning.

A whole outfit (Gear.undress), light and long where Ikazuchi is square: a fitted corselet with one bolt over the heart, a high collar, narrow layered shoulder
leaves, coat tails to the calf that open on violet when he moves, slim silver-shod greaves. The scarf keeps his crimson. Millimetres.
"""
from gearkit import *
import outfit as wear

PAINT = dict(
    night='#20233c', nightlit='#383d64', nightdeep='#12142a', violet='#6a3fd0', violetlit='#9a74ff', violetdeep='#3b2080', bolt='#efe6ff', glow='#b79cff',
    silver='#aab0c6', silverlit='#eef0fa', silverdeep='#5c627c', gold='#d8a24a', goldlit='#ffe09a', golddeep='#80592a', hose='#191a2b', hoselit='#2e3050', boot='#2b2e4a')
BOLT = [(1.6,5.2),(-2.0,.6),(-.1,.5),(-1.7,-5.0),(2.3,1.1),(.5,1.3)]


def lit(du, dv):
    return 'silverlit^' if dv>.2 else 'silverdeep'


def corselet(g):
    wear.trunk(g,'Shirt',[(-5,0),(-1,0),(3,0),(7,-.4),(11,-.6),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'hoselit' if j==3 else 'hose')
    wear.trunk(g,'Corselet',[(5.0,.4),(5.4,.95),(6.4,.9),(6.8,.7),(11.5,.9),(15.5,.95),(18.4,.7),(18.9,.95),(19.5,.4)],
               lambda i,j: ('goldlit^','gold','golddeep','nightlit' if j in (2,3,4) else 'night','nightlit' if j in (2,3,4) else 'night','night','goldlit^','gold')[i],line=.55)
    # The open fronts of the coat, violet inside.
    for sign in (-1,1):
        wear.trunk_plate(g,'Front '+('R' if sign<0 else 'L'),[(sign*2.6,19.6),(sign*5.6,19.4),(sign*10.5,12.0),(sign*9.6,5.0),(sign*6.2,5.0),(sign*5.6,11.0)],lift=1.1,thick=.9,line=.5,bevel=.55,
                         paint='violet',edge=lambda du,dv: 'goldlit^' if abs(du)>.5 else 'violetlit',side='violetdeep')
    for k,(size,lift,paint) in enumerate(((1,2.1,'violetdeep!'),(.78,2.3,'bolt*'))):
        wear.trunk_plate(g,f'Bolt {k}',[(u*size*.95,12.2+z*size*(1.0 if k else 1.08)) for u,z in BOLT],a=radians(-40),lift=lift-.6*(k==0),thick=.5 if k==0 else .3,line=.35 if k==0 else 0,bevel=0,paint=paint)
    # A high collar that stands behind the scarf.
    g.bone('Collar',at='Neck',turn=('Spine2','Head',.8))
    for side in (-1,1):
        s = g.solid()

        def at(p, q, r):
            a = radians(p*10)
            wide = 6.2+.42*q+r
            return V((side*min(6.4+r,wide)*sin(a),-wide*cos(a),-2.4+q))
        s.slab([(11.4,0),(18,0),(18,5.6),(15.2,8.6),(12.4,4.2)],at,.8,'night',bevel=.45,edge=lambda du,dv: 'goldlit^' if dv>0 else 'gold',side='violetdeep',back='violet',grid=(1.6,0))
        g.rigid('Collar '+('R' if side<0 else 'L'),'Collar',s,line=.5)


def shoulders(g):
    """Three narrow leaves on each arm, one over the other, their points swept back."""
    for k in range(3):
        t0, t1 = -.10+.26*k, .42+.26*k
        w = 4.6-.35*k
        wear.arm_plate(g,f'Leaf {k}',[(-w,t0+.06),(0,t0),(w,t0+.06),(w*.9,t1-.18),(2.6,t1+.10),(-w*.35,t1-.03),(-w*.9,t1-.16)],3.6,a=pi/2+.25,lift=1.75-.5*k,thick=.9,line=.5,bevel=.55,
                       paint='night' if k%2==0 else 'violet',edge=lambda du,dv: 'gold' if dv>.2 else 'silverlit^',side='nightdeep')


def limbs(g):
    wear.arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.0,3.0),(.6,3.2,3.2),(1,2.8,2.8),(1.35,2.4,2.4),(1.86,1.9,1.9)],lambda i,j: 'nightlit' if j==5 else 'night')
    wear.arm(g,'Cuff',[(1.02,3.5,3.4),(1.05,4.0,3.9),(1.18,3.7,3.6),(1.24,3.1,3.0)],['goldlit^','violet','violetdeep'],line=.5)
    wear.arm(g,'Bracer',[(1.30,2.5,2.5),(1.33,2.95,2.9),(1.74,2.4,2.4),(1.84,2.6,2.6),(1.87,2.1,2.1)],lambda i,j: ('silverlit^','silver' if j in (3,4) else 'silverdeep','silverlit^','silverdeep')[i],line=.5)
    wear.leg(g,'Hose',[(0,5.1,5.2,4.2),(.22,5.3,5.4,4.3),(.6,4.6,4.7,3.9),(1,3.6,3.5,3.4),(1.3,2.9,3.4,3.0),(1.6,2.6,2.8,2.6),(1.94,2.3,2.4,2.3)],
             lambda i,j: 'violetlit!' if j==4 and i>0 else 'hoselit' if j==2 else 'hose')
    shin = lambda t: (mix(3.8,2.9,wear.clamp((t-1.25)/.65)),)*2+(mix(3.6,2.8,wear.clamp((t-1.25)/.65)),)
    wear.leg(g,'Greave',[(1.24,3.3,3.6,3.2),(1.28,3.7,3.8,3.5),(1.84,2.9,2.9,2.8),(1.93,3.1,3.0,2.9),(1.95,2.5,2.5,2.4)],['violetlit','night','goldlit^','gold'],line=.5)
    wear.leg_plate(g,'Shin leaf',[(0,1.08),(1.9,1.30),(1.7,1.62),(.9,1.90),(-.9,1.90),(-1.7,1.62),(-1.9,1.30)],shin,a=radians(14),thick=1.0,lift=.35,paint='silver',bevel=.7,
                   edge=lambda du,dv: 'silverlit^' if dv<.2 else 'silverdeep',side='silverdeep')
    wear.knees(g,'Knee',[(0,5.2),(2.4,2.4),(2.8,-.4),(0,-4.6),(-2.8,-.4),(-2.4,2.4)],3.7,thick=1.2,paint='silver',bevel=.85,edge=lit,side='silverdeep')
    wear.boots(g,'Boot',lambda i,j: 'nightlit' if j in (1,2) else 'night','silver')


def coat(g):
    wear.belt(g,'Belt',[(5.2,.2),(4.9,.95),(4.2,1.0),(3.8,.75),(1.2,.8),(.8,1.05),(0,.9),(-.3,.2)],['goldlit^','gold','golddeep','violetdeep','goldlit^','gold','golddeep'])
    for side in ('Right','Left'):
        panels = []
        for k,(turn,long,w) in enumerate(((-140,15,3.9),(-92,17,3.9),(-46,14,3.6),(44,11,3.4),(96,15,3.9),(146,15,3.9))):
            panels.append(dict(turn=turn,outline=[(-w,0),(w,0),(w*1.05,long*.72),(.6,long),(-w*1.05,long*.62)],lift=.45*(k%2),thick=.8,paint='night' if k%2 else 'violet',bevel=.5,
                               edge=lambda du,dv: 'gold' if dv>.3 else 'nightlit^',side='nightdeep'))
        wear.skirt(g,'Skirt',side,panels,start=.4,line=.5,flare=.14)
    # The tails hang from a joint that keeps to the picture, so they lie broad whichever way he turns.
    g.bone('Drape',at='Hips',turn=('Hips','Head',1))
    near = [[(-3.4,2.6,1.4),(-4.4,5.4,-7),(-4.6,7.6,-16),(-4.8,9.4,-25),(-4.8,10.8,-34)],[(-3.2,4.8,1.6),(-4.2,10.6,-6),(-4.6,15.8,-14.4),(-4.8,20.4,-23),(-5.0,24.2,-31.6)],
            [(-3.0,6.2,1.8),(-4.0,14.4,-3.6),(-4.4,22.4,-10.6),(-4.8,29.6,-18.6),(-5.0,35.6,-27.0)]]
    far = [[(3.0,3.4,1.4),(3.0,7.6,-7),(3.0,11.4,-16),(3.0,14.6,-25.6),(3.0,17.2,-35)],[(2.6,6.0,1.8),(2.6,14.8,-5),(2.6,23.0,-13),(2.6,30.4,-22),(2.6,36.6,-31.4)]]
    g.cloth('Coat tail',root='Drape',chains=near,shapes=[('night',[(0,0),(0,.90),(.30,1.0),(.95,.86),(1.02,.93),(1.4,1.0),(2,.88),(2,0),(1,0)],0),
            ('nightlit',[(.10,.04),(.42,.04),(.46,.90),(.12,.84)],.12),('violet',[(1.45,.04),(2,.04),(2,.86),(1.5,.93)],.12),('violetlit',[(1.80,.04),(2,.04),(2,.84),(1.86,.88)],.2),
            ('gold',[(0,.85),(.30,.95),(.95,.81),(1.02,.88),(1.4,.95),(2,.83),(2,.88),(1.4,1.0),(1.02,.93),(.95,.86),(.30,1.0),(0,.90)],.28),
            ('bolt*',[(1.02,.34),(.72,.54),(.90,.55),(.70,.78),(1.14,.52),(.96,.50)],.32)],
            line=.6,stiffness=.14,drag=.74,gravity=.06,wind=.06,lift=.32,wave=.08,waveHz=.7,leash=12,floor=True,legs=False)
    g.cloth('Coat lining',root='Drape',chains=far,shapes=[('violet',[(0,0),(0,.92),(.5,1.0),(1,.90),(1,0)],0),('violetdeep',[(.08,.04),(.40,.04),(.44,.93),(.08,.88)],.12),
            ('violetlit',[(.72,.04),(.86,.04),(.86,.88),(.72,.92)],.12)],
            line=.6,stiffness=.13,drag=.75,gravity=.06,wind=.07,lift=.34,wave=.09,waveHz=.65,leash=13,floor=True,legs=False)


def build():
    g = Gear('shiden_yoroi',rim='#b79cff',paint=PAINT)
    g.undress(boots='boot')
    corselet(g)
    shoulders(g)
    limbs(g)
    coat(g)
    return g
