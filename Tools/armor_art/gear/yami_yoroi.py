"""Yami Armor: a shadow-runner's plates. Every one ends in a blade point that is swept back, and the points come in pairs beside the two scarf tails.

A whole outfit (Gear.undress): a runner's skin of near-black indigo from neck to boot, a low belt with one line of light, long shards on the outside of the
thighs, blades up the shins, split-toed boots. The scarf is dusk blue.
"""
from gearkit import *
import outfit as wear

PAINT = dict(slate='#483b6e', slatelit='#5d4d8c', slatedeep='#251e3b', gun='#3e475f', gunlit='#56627f', gundeep='#262c3d',
             under='#15111f', violet='#a86bff', ray='#c9a6ff', coat='#33294f', coatlit='#483b6e', lining='#371563',
             silk='#7c8cc9', silkmid='#4b5a98', silkshade='#2b3463', silkdeep='#161b38', skin='#1a1a2a', skinlit='#30344e', boot='#2c3046')

# His right side in the bind pose: the line of each limb, and the way out from it. Ahead is -Y.
UPARM, OUTARM = V((.6,0,.8)), V((-.8,0,.6))
FORE = V((-.6425,-.0345,-.7655))
OUTFORE = (V((-1,0,0))-FORE*V((-1,0,0)).dot(FORE)).normalized() if V else None
SHIN, FRONT = -Z, -Y          # the joint of a shin is the drawn one: it runs straight down in its own frame


def shard(solid, front, facets, inward, back='under!'):
    """A closed plate cut in facets: its front points, facets of (points, paint), and how far each point goes in to its back."""
    start, n, edges = len(solid.vertices), len(front), {}
    solid.vertices += [V(p) for p in front]+[V(p)+inward(k,V(p)) for k,p in enumerate(front)]
    for ids,paint in facets:
        solid.faces += [tuple(start+i for i in ids),tuple(start+n+i for i in reversed(ids))]
        solid.colors += [paint,back]
        for a,b in zip(ids,[*ids[1:],ids[0]]):
            edges.setdefault((min(a,b),max(a,b)),[]).append((a,b))
    for users in edges.values():
        if len(users)==1:
            a, b = users[0]
            solid.faces.append((start+b,start+a,start+n+a,start+n+b))
            solid.colors.append(back)


def trim(solid, path, down, out, widths, paint='violet!'):
    """A crisp line of light along an upper edge, on the face of its plate. down and out are directions at each point."""
    rings = []
    for p,d,o,w in zip(path,down,out,widths):
        p, d, o = V(p), V(d).normalized(), V(o).normalized()
        rings.append([p+o*.17,p+d*w+o*.17,p+d*w-o*.12,p-o*.12])
    solid.loft(rings,paint)


# ---- the breastplate ---------------------------------------------------------

# Columns round the trunk, degrees from the front: (height, how far out) of the hem, the waist, the chest and the neckline, mm from Spine1.
COLUMNS = {0: ((-4.8,7.7),(.4,8.6),(4.6,9.7),(8.6,7.6)), 36: ((-3.4,7.9),(1.6,8.7),(6.0,9.1),(9.4,7.7)), 74: ((-2.2,8.2),(.2,8.5),(2.4,8.7),(4.0,8.2)),
           108: ((-2.0,8.1),(.4,8.3),(2.8,8.5),(4.4,8.1)), 146: ((-2.8,7.5),(1.6,8.1),(6.0,8.7),(10.4,8.0)), 180: ((-3.6,7.2),(1.0,7.9),(5.6,8.7),(10.8,7.6))}
ROUND = [0,36,74,108,146,180,-146,-108,-74,-36]


def trunk(angle, k):
    z, r = COLUMNS[abs(angle)][k]
    return radial(radians(angle))*r+V((0,.175*z,z))


def breastplate(g):
    do, light = g.solid(), g.solid()
    points = [trunk(a,k) for k in range(4) for a in ROUND]
    n, facets = len(ROUND), []
    # Cut slate: broad planes behind and at the sides. In front each half of the chest is broken once, along a line that climbs backwards.
    for k in range(3):
        for j in range(n):
            i = (j+1)%n
            a, b, c, d = k*n+j, k*n+i, (k+1)*n+i, (k+1)*n+j
            if {ROUND[j],ROUND[i]}=={0,36} or {ROUND[j],ROUND[i]}=={0,-36}:
                facets.append(((a,b,c,d),('slate','slatelit','slatelit')[k]))
            elif k==1 and abs(ROUND[j])+abs(ROUND[i])==110:
                facets += [(((a,b,d),(a,b,c))[ROUND[i]<=0 and ROUND[j]<0],'slate'),(((b,c,d),(a,c,d))[ROUND[i]<=0 and ROUND[j]<0],'slatelit')]
            else:
                facets.append(((a,b,c,d),'slatedeep' if k==0 else 'slate'))
    centre = lambda p: V((0,.175*p.z,p.z))
    shard(do,points,facets,lambda k,p: (centre(p)-p).normalized()*1.1)
    g.rigid('Do','Chest',do)
    # The neckline and the edge of each armhole.
    for side in (1,-1):
        top = [trunk(a*side,3) for a in (0,36,74,108,146,180)]
        low = [trunk(a*side,2) for a in (0,36,74,108,146,180)]
        trim(light,top,[b-a for a,b in zip(top,low)],[p-centre(p) for p in top],(.55,.75,.6,.6,.75,.55))
    # The one line of light: down the keel, from the throat to the point of the hem.
    keel = [trunk(0,k) for k in (3,2,1,0)]
    keel = [keel[0].lerp(keel[1],.12),keel[1],keel[2],keel[2].lerp(keel[3],.9)]
    light.loft([[p-Y*.34,p+X*w+Y*.02,p+Y*.4,p-X*w+Y*.02] for p,w in zip(keel,(.25,.5,.4,.08))],'ray*')
    g.rigid('Do light','Chest',light,line=0)


def collar(g):
    """One raked wing of the standing collar, his right. From the neckline at the front to a point behind his neck. mm from the neck.

    It turns with the head more than with the chest: a chest that turns its back to the camera would swing the points across his face."""
    wing, light = g.solid(), g.solid()
    p = [V(c) for c in ((-2.6,-3.6,-4.6),(-4.2,-.4,-4.4),(-3.0,4.6,-3.6),(-2.8,-2.8,-2.6),(-4.4,.6,-.6),(-4.0,5.0,1.0),(-4.2,11.4,2.6))]
    shard(wing,p,[((0,1,4,3),'slatelit'),((1,2,5,4),'slate'),((2,6,5),'slatedeep')],lambda k,q: V((.8,0,0)))
    g.rigid('Collar R','Collar',wing)
    trim(light,[p[3],p[4],p[5],p[6]],[-Z,-Z+Y*.3,-Z+Y*.5,-Z],[-X]*4,(.4,.75,.75,.1))
    g.rigid('Collar light R','Collar',light,line=0)


# ---- the arms ------------------------------------------------------------------

def along(p, joint, line, length):
    """How far a place of the bind pose lies down a limb, 0 to 1."""
    return max(0,min(1,(p-V(BIND[joint])).dot(line)/length))


def lame(g, name, joints, edge, ridge, paints, widths, crease=False):
    """A slim plate wrapped round the outside of the arm, with a ridge that runs out into its rear point. Places are (ahead, up the arm, out) in mm.

    edge: front top, top, rear top, the point, rear hem, hem, front hem. ridge: at the front edge, over the arm, behind it.
    """
    at = lambda q: V((0,-q[0],0))+UPARM*q[1]+OUTARM*q[2]
    points = [at(q) for q in (*edge,*ridge)]
    lit, plain, deep = paints
    plate, light = g.solid(), g.solid()

    def put(part, solid, line):
        """On the shoulder, or shared with the elbow by the distance down the arm: the drawing brings the elbow of the sword arm toward the camera."""
        if len(joints)==1:
            return g.rigid(part,joints[0],solid,line=line)
        solid.translate(V(BIND['RightArm']))
        low = lambda p: along(p,'RightArm',-UPARM,10.6)
        g.skin(part,solid,{joints[0]:lambda p: 1-low(p),joints[1]:low},line=line)
    shard(plate,points,[((0,1,8,7),lit),((1,2,9,8),plain),((2,3,9),lit),((7,8,5,6),plain),((8,9,4,5),deep),((9,3,4),deep)],
          lambda k,p: -(OUTARM*max(.35,p.dot(OUTARM))+Y*p.y*.6).normalized()*.75)
    put(name+' R',plate,.6)
    # The light lies on the upper edge, or along the ridge of a lame whose upper edge is under the one above.
    line, below = ([7,8,9,3],[6,5,4,4]) if crease else ([0,1,2,3],[7,8,9,4])
    every = [*edge,*ridge]
    out = [OUTARM*max(.8,every[k][2])-Y*every[k][0] for k in line]
    trim(light,[points[k] for k in line],[points[b]-points[k] for k,b in zip(line,below)],out,widths)
    put(name+' light R',light,0)


def kote(g):
    """Six sides from under the hem of the sleeve to the wrist, and one blade that runs back past the elbow."""
    back = FORE.cross(OUTFORE).normalized()
    if back.y<0:
        back = -back
    at = lambda t, b, o: FORE*t+back*b+OUTFORE*o
    tube, light = g.solid(), g.solid()
    angles = [radians(a) for a in (15,70,130,195,255,320)]          # from outward, round by the back
    ring = lambda t, r, lean=0: [at(t-lean*cos(a),sin(a)*r,cos(a)*r) for a in angles]
    tones = ('gunlit','gun','gundeep','gundeep','gun','gunlit')
    # Open at both ends: a rim of the plate's thickness, and dark inside.
    tube.loft([ring(3.3,2.5,.5),ring(1.7,2.7,.5),ring(1.7,3.2,.5),ring(2.4,3.5,.5),ring(6.2,3.4),ring(9.4,2.9),ring(9.9,2.7),ring(9.9,2.3),ring(8.4,2.2)],
              lambda i,j: ('seam!','gun','gundeep',tones[j],{'gunlit':'gun','gun':'gundeep'}.get(tones[j],'gundeep'),'gundeep','gun','seam!')[i])
    blade = [at(2.4,1.0,3.4),at(4.4,1.7,3.9),at(7.6,1.0,3.2),at(-2.3,3.8,5.2)]
    normal = (blade[2]-blade[3]).cross(blade[0]-blade[3]).normalized()
    if normal.dot(OUTFORE)<0:
        normal = -normal
    shard(tube,[blade[0],blade[1]+normal*.5,blade[2],blade[3]],[((0,1,3),'gunlit'),((1,2,3),'gun')],lambda k,p: -normal*(.3 if k==3 else .9))
    wrist = lambda p: along(p,'RightForeArm',FORE,11.2)
    share = {'RightForeArm':lambda p: 1-wrist(p),'WristR':wrist}
    g.skin('Kote R',tube.translate(V(BIND['RightForeArm'])),share)
    trim(light,[blade[0],blade[0].lerp(blade[3],.5),blade[3]],[blade[1]-blade[0]]*3,[normal]*3,(.45,.6,.1))
    g.skin('Kote light R',light.translate(V(BIND['RightForeArm'])),share,line=0)


# ---- the legs and the tail -------------------------------------------------------

def suneate(g):
    """A keeled plate on the front of the shin. Its point stands over the band, and it is open behind, where the laces show."""
    # It ends well above the ankle: a shin that leans to the camera is drawn a quarter shorter, and the plate is not.
    # degrees from the front: (down the shin, out) of the top, the middle and the foot
    columns = {0: ((5.6,4.7),(10.2,4.4),(15.2,3.5)), 50: ((8.4,4.3),(11.0,3.9),(14.7,3.3)), 100: ((10.4,3.6),(11.8,3.4),(13.6,3.1))}
    order = (-100,-50,0,50,100)
    at = lambda a, k: SHIN*columns[abs(a)][k][0]+(FRONT*cos(radians(a))+X*sin(radians(a)))*columns[abs(a)][k][1]
    plate, light = g.solid(), g.solid()
    points = [at(a,k) for k in range(3) for a in order]
    facets = []
    for k in range(2):
        for j in range(4):
            a, b, c, d = 5*k+j, 5*k+j+1, 5*k+j+6, 5*k+j+5
            facets.append(((a,b,c,d),('gunlit','gun')[k] if j in (1,2) else ('gun','gundeep')[k]))
    shard(plate,points,facets,lambda k,p: (SHIN*p.dot(SHIN)-p).normalized()*.8)
    g.rigid('Suneate R','RightLeg',plate)
    trim(light,points[:5],[points[5+j]-points[j] for j in range(5)],[p-SHIN*p.dot(SHIN) for p in points[:5]],(.5,.7,.8,.7,.5))
    g.rigid('Suneate light R','RightLeg',light,line=0)


def tail(g, name, chains, paints, hem, **move):
    """One narrow blade of the coat, cut on the slant, with a line of light on its upper edge."""
    base, plane = paints
    front, rear = hem
    g.cloth(name,root='Hips',chains=chains,line=.6,
            shapes=[(base,[(0,0),(1,0),(1,rear*.6),(1,rear),(0,front),(0,front*.5)],0),
                    (plane,[(.56,0),(1,0),(1,rear*.6),(1,rear),(.62,front+(rear-front)*.62)],.15),
                    ('violet!',[(.87,.02),(1,.02),(1,rear*.6),(1,rear),(.86,rear*.62)],.3)],**move)


def dress(g):
    wear.trunk(g,'Skin',[(-5,0),(-1,0),(3,0),(7,0),(11,-.4),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'skinlit' if j in (3,) else 'skin')
    wear.arm(g,'Sleeve',[(-.12,2.2,2.2),(.05,2.9,2.9),(.6,2.8,2.8),(1,2.5,2.5),(1.35,2.3,2.3),(1.86,1.8,1.8)],lambda i,j: 'skinlit' if j==5 else 'skin')
    wear.leg(g,'Hose',[(0,5.0,5.1,4.2),(.2,5.1,5.3,4.2),(.55,4.4,4.6,3.8),(1,3.5,3.4,3.3),(1.28,2.8,3.4,3.0),(1.6,2.5,2.8,2.6),(1.94,2.2,2.3,2.2)],
             lambda i,j: 'skinlit' if j==2 else 'under' if j in (6,7) else 'skin')
    wear.belt(g,'Belt',[(4.2,.1),(3.9,.8),(2.6,.95),(2.2,.8),(1.5,.8),(-.8,.9),(-1.1,.1)],['gunlit^','gun','violet!','gundeep','gun','gundeep'])
    thigh = lambda t: (mix(5.4,4.1,wear.clamp(t)),)*2+(mix(4.3,3.5,wear.clamp(t)),)
    shin = lambda t: (mix(3.7,2.8,wear.clamp((t-1.2)/.7)),)*2+(mix(3.5,2.7,wear.clamp((t-1.2)/.7)),)
    lit = lambda du,dv: 'gunlit^' if dv<.1 else 'gundeep'
    # A shard on the thigh whose point sweeps back, a smaller one behind it.
    wear.leg_plate(g,'Shard',[(-3.4,.10),(1.8,.06),(3.6,.22),(3.0,.44),(4.6,.80),(.6,.62),(-2.6,.36)],thigh,a=radians(62),thick=1.0,lift=.7,paint='gun',bevel=.7,edge=lit,side='under')
    wear.leg_plate(g,'Shard line',[(-3.0,.155),(1.7,.12),(1.7,.155),(-2.7,.205)],thigh,a=radians(62),thick=.2,lift=1.75,line=0,paint='violet!')
    wear.leg_plate(g,'Shard back',[(-2.8,.08),(2.6,.12),(2.9,.36),(4.2,.62),(.4,.50),(-2.4,.30)],thigh,a=radians(140),thick=.9,lift=.4,paint='slate',bevel=.6,edge=lambda du,dv: 'slatelit^' if dv<.1 else 'slatedeep',side='under')
    wear.knees(g,'Knee',[(0,5.4),(2.3,2.6),(2.7,-.6),(0,-5.2),(-2.7,-.6),(-2.3,2.6)],3.6,thick=1.2,paint='gun',bevel=.8,edge=lambda du,dv: 'gunlit^' if dv>-.2 else 'gundeep',side='under')
    wear.leg_plate(g,'Shin blade',[(0,1.14),(1.7,1.30),(1.9,1.50),(1.1,1.90),(-1.1,1.90),(-1.9,1.50),(-1.7,1.30)],shin,a=radians(16),thick=1.0,lift=.45,paint='gun',bevel=.7,edge=lit,side='under')
    wear.leg_plate(g,'Calf blade',[(-1.4,1.86),(-2.0,1.44),(.2,1.30),(4.4,1.10),(2.0,1.46),(1.5,1.86)],shin,a=radians(118),thick=.9,lift=.4,paint='slate',bevel=.6,edge=lambda du,dv: 'slatelit^' if dv<.1 else 'slatedeep',side='under')
    wear.boots(g,'Boot',lambda i,j: 'gun' if j in (1,2) else 'gundeep','slatelit')


def build():
    g = Gear('yami_yoroi',rim='#a86bff',paint=PAINT)
    g.undress(scarf=('silk','silkmid','silkshade','silkdeep'),boots='boot')
    g.stiff = True         # its lames need the joints
    g.bone('Chest',at='Spine1',turn=('Spine1','Spine2',.5))
    g.bone('Collar',at='Neck',turn=('Spine2','Head',.75))
    g.bone('SodeR',at='RightArm',turn=('Spine2','RightArm',.18))         # the cap stays on the shoulder: a raised arm goes out from under it
    g.bone('LameR',at='RightArm',turn=('Spine2','RightArm',.82))        # the lame under it goes with the arm
    g.bone('LameElbowR',at='RightForeArm',turn=('Spine2','RightArm',.82))
    g.bone('WristR',at='RightHand',turn=('RightForeArm','RightForeArm',0))
    breastplate(g)
    collar(g)
    lame(g,'Sode',['SodeR'],[(3.7,1.1,1.9),(.2,2.5,3.7),(-3.8,1.9,4.4),(-7.8,-.6,6.6),(-3.6,-2.8,5.0),(.2,-3.7,5.7),(4.1,-1.7,1.9)],
         [(4.3,-.2,2.2),(.4,.3,6.0),(-3.8,-.1,5.7)],('gunlit','gun','gundeep'),(.5,.8,.8,.12))
    lame(g,'Lame',['LameR','LameElbowR'],[(3.8,-.8,1.5),(.2,-.6,4.4),(-3.6,-1.2,4.0),(-6.9,-6.6,6.6),(-3.8,-7.8,5.4),(.2,-8.8,6.3),(4.3,-6.6,1.9)],
         [(4.4,-3.6,2.2),(.4,-4.0,6.3),(-3.8,-4.4,5.7)],('slatelit','slate','slatedeep'),(.35,.6,.6,.1),crease=True)
    kote(g)
    for piece in [n for n in g.pieces if n.endswith(' R')]:
        g.mirror(piece)
    dress(g)
    swing = dict(stiffness=.15,drag=.74,gravity=.05,wind=.06,lift=.34,wave=.08,waveHz=.8,leash=9,floor=True,legs=True)
    # Both blades run out to his right as they fall: that is behind him in the picture, in profile and with his chest turned to the camera. The two lines of
    # a blade stay within a millimetre and a half of each other in depth, or its contour would come through it.
    tail(g,'Tail near',[[(-4.6,2.4,-2),(-6,5.1,-5.4),(-7.4,8,-8.7),(-9,11.4,-11.8),(-10.6,15.3,-14.8),(-12.2,19.3,-17.4)],
                        [(-5,6.4,-1.7),(-6.7,10.2,-3.8),(-8.5,14.2,-6.1),(-10.3,18.4,-8.3),(-12.1,22.8,-10.2),(-13.8,27.4,-11.8)]],
         ('coat','coatlit'),(.72,1.0),**swing)
    tail(g,'Tail far',[[(1.2,1.6,-2),(-0.6,3.4,-6.5),(-2.5,5.7,-11.2),(-4.6,8.4,-15.7),(-6.6,11.7,-19.9),(-8.6,15.4,-23.7)],
                       [(0.8,5.8,-1.8),(-1.3,8.7,-5.3),(-3.6,11.9,-9),(-5.9,15.3,-12.9),(-8.1,19.1,-16.6),(-10.4,23.3,-19.9)]],
         ('lining','coat'),(.7,1.0),**swing)
    return g
