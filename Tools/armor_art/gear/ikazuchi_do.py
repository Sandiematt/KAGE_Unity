"""Ikazuchi Cuirass (trophy, from Garan the Stormbroken): black storm iron that was struck once too often.

A whole outfit (Gear.undress), the heaviest of all: lames of iron from the neck to the thigh, square shoulder guards of four lames each, broad greaves and iron
shoes. A crack runs across the breast, the near shoulder and the thigh, and the lightning is still in it, ember red. One red-lined tail behind the hips. The scarf
keeps his crimson. Millimetres.
"""
from gearkit import *
import outfit as wear

PAINT = dict(
    iron='#2b2f3b', ironlit='#4c5365', irondeep='#171a23', edge='#6f788d', cloth='#1c1b22', clothlit='#302e39',
    ember='#ff5a2e', hot='#ffd28a', red='#a4202a', redlit='#cf3038', reddeep='#5e1018', gold='#d99a3e', goldlit='#ffd98a', golddeep='#7d5120', boot='#30333f')


def plate_edge(du, dv):
    return 'edge^' if dv>.3 else 'irondeep' if dv<-.3 else 'ironlit'


def down_edge(du, dv):
    return 'edge^' if dv<-.3 else 'gold' if dv>.3 else 'ironlit'


def cuirass(g):
    wear.trunk(g,'Cloth',[(-5,0),(-1,0),(3,0),(7,-.4),(11,-.6),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'clothlit' if j==3 else 'cloth')
    # Six lames, each with a gold lip over the next one down.
    for k in range(6):
        z = 5.6+2.15*k
        r = .75+.12*(k%2)
        wear.trunk(g,f'Lame {k}',[(z,r-.25),(z+.25,r+.45),(z+.6,r+.4),(z+2.0,r+.15),(z+2.35,r-.3)],
                   lambda i,j: ('gold','goldlit^','iron' if j not in (2,3,4) else 'ironlit','irondeep')[i],line=.45)
    wear.trunk(g,'Yoke',[(18.2,.7),(18.5,1.1),(19.6,1.0),(20.6,.4)],['goldlit^','iron','ironlit^'],line=.5)
    for grow_,lift,paint in ((1,1.42,'ember*'),(.5,1.62,'hot*')):
        crack = [(-9.5,17.0),(-6.6,14.2),(-5.6,15.0),(-2.8,11.6),(-1.8,12.6),(1.6,8.0),(-1.0,10.4),(-2.2,9.4),(-5.4,12.9),(-6.8,11.9)]
        c = [sum(p[i] for p in crack)/len(crack) for i in (0,1)]
        wear.trunk_plate(g,'Crack '+paint[:-1],[(mix(c[0],u,.55+.45*grow_)+(0 if grow_==1 else -.1),mix(c[1],z,grow_**.4) if grow_==1 else z-.05-(z-c[1])*.08) for u,z in crack] if grow_==1 else
                         [(-8.6,16.0),(-6.5,13.7),(-5.5,14.4),(-2.6,11.0),(-1.7,11.9),(.6,9.0),(-1.4,11.0),(-2.4,10.1),(-5.4,13.6),(-6.6,12.7)],
                         a=radians(-28),lift=lift,thick=.16,line=0,paint=paint,bevel=0)


def shoulders(g):
    for k in range(4):
        t0, t1, w = -.08+.24*k, .24+.24*k, 5.6+.25*k
        wear.arm_plate(g,f'Sode {k}',[(-w,t0),(w,t0),(w+.2,t1),(-w-.2,t1)],3.7,lift=1.7-.36*k,thick=1.0,line=.5,bevel=.5,paint='iron',edge=down_edge,side='irondeep')
    wear.arm_plate(g,'Sode crack',[(-2.6,-.02),(-.6,.24),(-1.4,.30),(1.4,.62),(.4,.66),(2.0,.95),(-.6,.70),(.3,.62),(-2.6,.36),(-1.7,.28),(-3.2,.05)],3.7,lift=2.95,thick=.16,line=0,
                   only='Right',bevel=0,paint='ember*')


def limbs(g):
    wear.arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.1,3.1),(.6,3.2,3.2),(1,2.8,2.8),(1.35,2.4,2.4),(1.86,1.9,1.9)],lambda i,j: 'clothlit' if j==5 else 'cloth')
    wear.arm(g,'Kote',[(1.10,3.0,3.0),(1.13,3.5,3.4),(1.22,3.4,3.3),(1.70,2.6,2.6),(1.80,2.9,2.8),(1.84,2.3,2.3)],
             lambda i,j: ('goldlit^','gold','ironlit' if j in (3,4) else 'iron','gold','golddeep')[i],line=.5)
    wear.leg(g,'Hose',[(0,5.3,5.4,4.3),(.25,5.8,5.7,4.4),(.6,5.2,5.1,4.0),(1,4.0,3.9,3.6),(1.3,3.2,3.5,3.2),(1.6,2.8,3.0,2.8),(1.94,2.5,2.6,2.5)],
             lambda i,j: 'clothlit' if j==2 else 'irondeep' if j in (6,7) else 'cloth')
    wear.leg(g,'Greave',[(1.20,4.1,4.3,3.8),(1.24,4.7,4.7,4.2),(1.34,4.5,4.6,4.0),(1.76,3.5,3.6,3.3),(1.80,3.9,3.8,3.6),(1.92,3.8,3.6,3.5),(1.94,3.0,3.0,2.9)],
             lambda i,j: ('goldlit^','gold','ironlit' if j in (0,1,2) else 'iron' if j<6 or j>13 else 'irondeep','goldlit^','gold','golddeep')[i],line=.55)
    wear.knees(g,'Knee',[(-2.9,3.6),(2.9,3.6),(3.4,.6),(2.3,-3.2),(-2.3,-3.2),(-3.4,.6)],4.1,thick=1.5,paint='iron',bevel=1.0,edge=lambda du,dv: 'edge^' if dv>0 else 'irondeep',side='irondeep')
    wear.boots(g,'Shoe',lambda i,j: 'ironlit' if j in (1,2) else 'iron','gold')


def skirt(g):
    wear.belt(g,'Belt',[(5.4,.2),(5.1,1.0),(4.3,1.1),(3.9,.8),(1.0,.9),(.6,1.2),(-.4,1.0),(-.7,.2)],['goldlit^','gold','golddeep','irondeep','goldlit^','gold','golddeep'])
    for side in ('Right','Left'):
        panels = []
        for row in range(3):
            for k,turn in enumerate((-148,-92,-36,20,76,140)):
                w = 3.5
                top = 3.9*row
                panels.append(dict(turn=turn,outline=[(-w,top),(w,top),(w,top+4.6),(-w,top+4.6)],lift=.95-.34*row+.12*(k%2),thick=.8,paint='iron',bevel=.45,edge=down_edge,side='irondeep'))
        wear.skirt(g,'Kusazuri',side,panels,start=.2,line=.45,flare=.15)
    chains = [[(-2.6,5.0,1.0),(-2.8,8.0,-6),(-3.0,10.6,-13),(-3.2,12.6,-20),(-3.4,14.4,-27)],[(-2.0,6.6,1.6),(-2.0,12.4,-4.4),(-2.2,17.6,-10.4),(-2.4,22.0,-16.8),(-2.6,25.6,-23.6)]]
    g.cloth('Tail',root='Hips',chains=chains,shapes=[('cloth',[(0,0),(0,.94),(.5,1.0),(1,.96),(1,0)],0),('red',[(.62,.05),(1,.05),(1,.94),(.74,.95)],.12),('redlit',[(.86,.05),(1,.05),(1,.92),(.92,.94)],.2),
            ('gold',[(0,.90),(.5,.955),(1,.915),(1,.96),(.5,1.0),(0,.94)],.28),('ember*',[(.30,.30),(.42,.46),(.34,.48),(.48,.72),(.24,.50),(.32,.47),(.20,.34)],.3)],
            line=.6,stiffness=.16,drag=.72,gravity=.07,wind=.05,lift=.26,wave=.06,waveHz=.7,leash=9,floor=True,legs=False)


def build():
    g = Gear('ikazuchi_do',rim='#ff8a4a',paint=PAINT)
    g.undress(boots='boot')
    cuirass(g)
    shoulders(g)
    limbs(g)
    skirt(g)
    return g
