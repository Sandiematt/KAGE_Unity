"""The example every armour starts from: a breastplate, a shoulder guard, a waist panel on two joints, a crest and a coat tail.

python D:/kage_swarm/gear/job.py <ticket> gear sample           its file goes to D:/kage_renders/02-gearkit, never into the game
"""
from gearkit import *


def build():
    g = Gear('sample',rim='#ffd66e',paint=dict(iron='#2b2834',ironlit='#4a4558',irondeep='#14121a',gold='#d9a441',coat='#1f1b2e',coatlit='#38324f'))

    # A breastplate: ovals from the belt to the collarbone, (height, half width across, half depth ahead, how far ahead). His trunk is about 7 wide to each side
    # of the spine, so it stands 1 mm off him. The upper bevel is marked ^ and catches the back light. hollow opens both ends: a rim .9 mm thick, dark inside.
    do = g.solid()
    do.profile(V((0,0,0)),X,Y,[(-3.4,7.6,6.8,.2),(-2.6,8.1,7.4,.3),(3.2,8.5,8.0,.6),(5.6,8.3,7.8,.6),(6.3,7.8,7.3,.6)],['irondeep','iron','ironlit','gold^'],n=24,
               hollow=.9,rim='ironlit')
    g.rigid('Do','Spine1',do)

    # A shoulder guard: three curved plates hung one over the other on a joint between chest and arm, so that it follows the arm by four tenths.
    # slab() cuts a plate to an outline (across, down) and bends it over the shoulder: at() maps a point of it, r mm out, to its place.
    g.bone('SodeR',at='RightArm',turn=('Spine2','RightArm',.4))
    sode = g.solid()
    for i in (2,1,0):
        def at(u, v, r, i=i):
            a = u/6.4
            out = 4.6+r+.55*i-.35*v
            return V((-out*cos(a)-.6,out*sin(a)*1.25,2.6-3.1*i-v))
        sode.slab([(-5.6,0),(5.6,0),(6.4,3.4),(4.6,4.6),(-4.6,4.6),(-6.4,3.4)],at,.8,'iron',bevel=.45,grid=(2.2,0),
                  edge=lambda du,dv: 'gold^' if dv<-.5 else 'ironlit' if dv<.5 else 'irondeep',side='irondeep')
    g.rigid('Sode R','SodeR',sode)
    g.mirror('Sode R')

    # A waist panel, in bind space: the thigh takes more of it the further down it hangs, the hips keep the rest.
    panel = g.solid()
    for i in range(3):
        def at(u, v, r, i=i):
            return V((-6.6-r-.25*(2-i),-u,-1.5-3.9*i-v))
        panel.slab([(-4.2,0),(4.2,0),(4.6,3.6),(3.8,4.4),(-3.8,4.4),(-4.6,3.6)],at,.8,'iron',bevel=.4,edge=lambda du,dv: 'gold' if dv>.5 else 'ironlit')
    g.skin('Kusazuri R',panel,{'Hips':1,'RightUpLeg':lambda p: max(0,min(1,-p.z/14))*.8})

    # A crest, flat, .15 mm before the breastplate's near side.
    g.art('Mon','Spine1',[(2.6*sin(tau*k/12)*(1 if k%2 else .55)+1,2.6*cos(tau*k/12)*(1 if k%2 else .55)+1.4) for k in range(12)],x=-8.75,paint='gold!')

    # A coat tail on two lines from the back of the belt, front and rear. The lining and the hem are shapes on it, a layer nearer.
    front = [(-3,2.5+.5*k,1.5-3.6*k) for k in range(8)]
    rear = [(-2,6+1.2*k,1.5-3.5*k) for k in range(8)]
    hem = [(0,.86),(.35,.93),(.6,1),(1,.9)]
    g.cloth('Coat tail',root='Hips',chains=[front,rear],
            shapes=[('coat',[(0,0),(1,0),*hem[::-1]],0),
                    ('coatlit',[(.55,.08),(.92,.05),(.9,.84),(.62,.9)],.15),
                    ('gold!',[*[(a,s-.075) for a,s in hem],*[(a,s-.035) for a,s in hem[::-1]]],.3)],
            stiffness=.14,drag=.72,gravity=.05,wind=.05,lift=.3,wave=.07,waveHz=.8,leash=9,floor=True,legs=True)
    return g
