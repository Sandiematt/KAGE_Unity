"""Kagehira Armor: a duellist's lamellar. Rows of ridged crimson scales on black, a steel fin along each forearm,
a split collar, and the agemaki bow on his back with two long tasselled cords. Millimetres, his upright bind pose.

Every scale has a ridge down its middle, so one half stands in light and the other in shade in every pose. The black
between their points is the lacing. The reds stay darker and drier than the scarf's.
A whole outfit (Gear.undress): wine-black trousers that blouse over the knee, a steel-grey sash, long skirts of the same ridged scales front and back, steel
greaves with a fin on the calf like the one on the forearm. The scarf keeps his crimson: it is the colour of the house.
"""
from gearkit import *
import outfit as wear

PAINT = dict(
    scale='#8e1420', scaleshade='#6a0e18', scalelit='#c8232f', scaledeep='#4a0a12', lace='#0c0708', lacquer='#2a0c11',
    steel='#8d93a3', steellit='#c3c8d4', steelmid='#5a5f6e', steeldark='#2f323d', hot='#ff4a3d',
    cloth='#2b1519', clothlit='#46232a', clothdeep='#190a0d', sash='#6d7384', sashlit='#a3a9b8', sashdeep='#3c404d', boot='#3a2226')

SHOULDER, ELBOW, WRIST = (V(BIND['Right'+n]) for n in ('Arm','ForeArm','Hand'))
ARM, FORE = (ELBOW-SHOULDER).normalized(), (WRIST-ELBOW).normalized()


def share(x, a, b):
    """0 below a, 1 above b, soft between."""
    t = max(0,min(1,(x-a)/(b-a)))
    return t*t*(3-2*t)


def on(surface, a, z, r=0., e=.05):
    """A point of surface(way round, height, mm off it), the way down it and the way out of it."""
    p = surface(a,z,r)
    return p, (surface(a,z-e,r)-p).normalized(), (surface(a,z,r+e)-p).normalized()


def scale(solid, at, down, out, width, length, ridge=.85, lift=.35, paint=('scale','scale'), point=.5):
    """One kite-shaped scale: at the middle of its upper edge, down along the plate, out away from the body.
    paint: its left and its right half, as one looks at it. point: how much of its length is the point."""
    down = down.normalized()
    side = down.cross(out).normalized()
    out = side.cross(down)
    w, h = width/2, length*(1-point)
    p = lambda a, d, r: at+side*a+down*d+out*r
    front = [p(-w,0,0), p(-w,h,lift*.6), p(0,length,lift+.35), p(w,h,lift*.6), p(w,0,0), p(0,0,ridge*.25), p(0,h,ridge+lift*.6)]
    k = len(solid.vertices)
    solid.vertices += front+[q-out*.5 for q in front[:5]]
    a, b = paint
    for corners,tone in (((0,1,6,5),a), ((1,2,6),a), ((2,3,6),b), ((3,4,5,6),b), ((7,8,1,0),a), ((8,9,2,1),a), ((9,10,3,2),b),
                         ((10,11,4,3),b), ((11,7,0,5,4),'lace'), ((11,10,9,8,7),'lace')):
        solid.faces.append(tuple(k+i for i in corners))
        solid.colors.append(tone)


def hoop(solid, surface, section, tones, span=None, n=32):
    """A band round a surface. section: (height, mm off it) round its cut, tones: the paint of each side of it."""
    a, b = span or (0,tau)
    rings = [[surface(mix(a,b,i/n),z,r) for z,r in section] for i in range(n+bool(span))]
    solid.loft(rings,lambda i,j: tones[j],not span)


# ---- the trunk ----------------------------------------------------------------
# height from the hips, half width, ahead, behind. A keel runs down the front, so that the plate stands before his lapel when he turns his chest to us.
TRUNK = [(4.6,7.3,8.1,6.8), (7,7.4,8.3,6.8), (9.6,7.5,8.3,6.9), (12.5,7.4,8.1,7.3), (15.5,7.0,7.8,7.8), (18,6.6,7.0,7.5), (20,5.9,5.7,6.7), (21,5.2,4.8,6.0)]
SPINE = ('Hips','Spine','Spine1','Spine2')


def oval(a, w, d, n):
    """How far a rounded box of half width w and half depth d reaches at an angle."""
    return (abs(sin(a)/w)**n+abs(cos(a)/d)**n)**(-1/n)


def trunk(a, z, r=0.):
    w, ahead, behind = interp(TRUNK,z)
    behind -= 1.7*max(0,1-abs(z-9.4)/3.8)*max(0,-cos(a))**3        # a hollow for the bow
    return radial(a)*(oval(a,w,ahead if cos(a)>0 else behind,2.2 if cos(a)>0 else 2.5)+r)+Y*(.77+(z-4.42)*.175)+Z*z


def spine(bone):
    """How much of a place on the trunk moves with a bone of the spine."""
    at, k = [BIND[b][2] for b in SPINE], SPINE.index(bone)
    def weight(p):
        if p.z<at[k]:
            return max(0,1-(at[k]-p.z)/(at[k]-at[k-1])) if k else 1
        return max(0,1-(p.z-at[k])/(at[k+1]-at[k])) if k<3 else 1
    return weight


def do():
    """Four long rows of scales on black, a steel hoop above the obi and a steel edge open at the throat."""
    s = Solid()
    s.loft([[trunk(tau*j/28,z) for j in range(28)] for z in (4.7,7,9.6,12.5,15.5,18,19.6,20.4)],'lace')
    count = 14
    for row,(tip,size) in enumerate(((6.7,4.3),(9.95,4.3),(13.2,4.3),(16.4,3.4))):
        for k in range(count):
            a = tau*(k+.5*(row%2))/count
            if row==3 and (abs(sin(a))>.86 or cos(a)>.8) or row<2 and cos(a)<-.82:
                continue        # the armhole, the throat, and the bow's place on his back
            p, down, out = on(trunk,a,tip+size,.15)
            wide = (trunk(a+pi/count,tip+1.6,.3)-trunk(a-pi/count,tip+1.6,.3)).length
            scale(s,p,down,out,wide*.95,size,point=.56)
    steel = ['steeldark','steelmid','steel^','steeldark','steeldark']
    hoop(s,trunk,[(4.6,.1),(4.75,1.0),(5.9,1.05),(6.25,.7),(6.25,0)],steel)
    hoop(s,trunk,[(18.9,.2),(18.9,1.0),(19.9,1.05),(20.4,.6),(20.4,-.3)],steel,span=(.6,tau-.6))
    return s


def collar():
    """The right wing of the split collar, in the frame of the neck: a low blade on the breast that runs round to a point behind the nape."""
    s, rings = Solid(), []
    # round the neck from the front to the nape: angle, foot, top, how far it leans out, how far it leans back
    for a,foot,top,lean,rake in ((.2,-5.4,.6,3.2,0), (.42,-4.9,-.9,2.6,0), (.8,-3.8,-1.7,1.7,0), (1.4,-3.0,-1.0,1.0,.2), (2.0,-2.6,.2,.5,.6), (2.4,-2.4,.9,.2,1.2), (2.8,-2.4,3.6,0,2.6)):
        way = radial(-a)
        def p(h, r):
            t = (h-foot)/(top-foot)
            return V((way.x*(5.2-.35*a),way.y*(5.0 if cos(a)>0 else 4.6),0))+way*(lean*t*t+r)+Z*h+Y*(.4-h*.05+rake*t*t)
        rings.append([p(foot,.8),p(top-1.0,.55),p(top,.25),p(top,-.15),p(top-1.0,-.35),p(foot,0)])
    return s.loft(rings,lambda i,j: ('scaledeep','steel','steellit^','steelmid','lacquer','lacquer')[j])


def mon():
    """The crest at the middle of his breast, in bind space: a steel kite with a cut of hot red."""
    s, z = Solid(), 13.6
    p, down, out = on(trunk,0,z,1.0)
    at = lambda u, v, r: p+X*u-down*v+out*r
    s.slab([(0,3.7),(2.35,.9),(0,-4.3),(-2.35,.9)],at,1.0,'steelmid',bevel=.75,edge=lambda du,dv: 'steellit' if dv>0 else 'steel',side='steeldark')
    s.slab([(0,1.7),(.95,.5),(0,-2.1),(-.95,.5)],lambda u,v,r: at(u,v,r+.95),.35,'hot*',bevel=.2,edge='scaledeep')
    return s


# ---- the arms -----------------------------------------------------------------
def limb(base, axis):
    """surface(a, h, r) round a limb: a from its outer side to behind him, h mm up it from base (down is negative), r from its axis."""
    out = V((-1,0,0))-axis*-axis.x
    out.normalize()
    back = (Y-axis*axis.y-out*out.y).normalized()
    return lambda a, h, r=0.: base-axis*h+(out*cos(a)+back*sin(a))*r


def sode():
    """A close shoulder guard: a steel cap with a ridge, and three rows of scales whose points stand off the sleeve."""
    s, round_ = Solid(), limb(SHOULDER,ARM)
    # Wider ahead of the arm and behind it than on its outer side, where his sword passes.
    arm = lambda a, h, r=0.: round_(a,h,r*(1+.17*sin(a)**2))
    ahead, behind = -1.56, 1.8       # how far it goes round
    s.loft([[arm(mix(ahead,behind,i/12),h,r) for h,r in ((-.5,3.95),(-3,4.1),(-7,4.25),(-7,3.8),(-3,3.7),(-.5,3.6))] for i in range(13)],'lace')
    skin = lambda a, h, r=0.: arm(a,h,r+4.05+max(0,-h)*.04)
    step = (behind-ahead)/5.5
    for row,(tip,count,size) in enumerate(((-4.6,5,3.4),(-7.8,6,4.2))):
        for k in range(count):
            a = (ahead+behind)/2+(k-(count-1)/2)*step
            p, down, out = on(skin,a,tip+size,.05)
            scale(s,p,down+out*(.03+(.08+.16*row)*sin(a)**2),out,step*(4.6+.1*row)*.96,size,ridge=.7,lift=.15+.2*sin(a)**2,point=2.35/size)
    # The cap: a shield bent over the shoulder, its lower edge drawn down to a point.
    rings, n = [], 14
    for i in range(n+1):
        a = mix(ahead-.12,behind+.12,i/n)
        near = max(0,1-abs(a)/1.25)
        low, fold = -1.0-1.7*near, .45*near
        rings.append([arm(a,h,r) for h,r in ((3.5,.5),(2.9,2.6+fold*.4),(1.3,4.25+fold*.8),(low+.85,4.95+fold),(low,5.2+fold),
                                             (low-.1,4.7+fold),(1.1,3.9),(2.5,2.2),(3.0,.5))])
    s.loft(rings,lambda i,j: ('steelmid^','steeldark','steeldark','steel','steelmid','lace','lace','lace','lace')[j])
    return s


def kote():
    """A steel splint round the forearm between two laced hoops."""
    fore = limb(ELBOW,FORE)
    runs = [(2.0,2.3),(1.3,2.7),(1.6,3.2),(2.5,3.2),(2.7,2.95),(8.0,2.5),(8.2,2.8),(9.2,2.75),(9.5,2.3),(9.0,1.9)]
    return Solid().loft([[fore(tau*(j+.5)/10,-t,r) for j in range(10)] for t,r in runs],
                        lambda i,j: ('lace','steeldark','scale','steeldark','steelmid' if j in (9,0,1) else 'steeldark','steeldark','scale','steeldark','lace')[i])


# The fin in its own plane: mm down the forearm from the elbow, mm off its axis. Outer edge, inner edge and half thickness, from the wrist to the point.
FIN = [((9.3,2.2),(8.2,2.0),.75), ((8.2,3.9),(6.6,2.2),.75), ((6.4,5.3),(4.9,2.7),.7), ((4.0,6.8),(3.3,4.0),.62), ((1.4,8.4),(1.6,5.9),.5),
       ((-1.4,10.0),(-.9,8.2),.36), ((-4.6,11.8),(-4.4,11.5),.08)]
FIN_LEAN = 1.02         # its plane: from the outer side of the forearm toward behind him


def fin():
    fore = limb(ELBOW,FORE)
    n = fore(FIN_LEAN+pi/2,0,1)-fore(0,0,0)
    rings = []
    for o,q,thick in FIN:
        hone = tuple(mix(u,v,.36) for u,v in zip(o,q))
        p = lambda c, off: fore(FIN_LEAN,-c[0],c[1])+n*off
        rings.append([p(o,0),p(hone,thick),p(q,thick*.7),p(q,-thick*.7),p(hone,-thick)])
    return Solid().loft(rings,lambda i,j: ('steellit','steelmid','steeldark','steelmid','steellit')[j])


# ---- the thighs ---------------------------------------------------------------
LONG = 14.4         # mm from the thigh's joint to the points of the hem


def guard(g, name, leg):
    """A thigh guard drawn flat, as the hakama under it is: rows of scales just before the cloth, whichever way his hips turn. It hangs on one stiff line.

    Two layers only, for the obi's tails lie close before it: the black of all scales, and of each scale what the row above leaves free.
    """
    black, red = [], []
    flat = lambda points, paint, depth: (paint,[(a,d/LONG) for a,d in points],depth)
    dip = lambda a: -.16*a              # the rows sink toward the front
    pitch, blade, gap = 3.2, 2.35, .24  # from row to row, how long the points are, half the ink between two scales
    for row,count in enumerate((4,5,4,3)):          # from the hem up. Narrow at the hip, or its corner stands out behind him when he bends down
        tip = LONG-1.0-pitch*row
        w = (5.5+.17*(LONG-3-pitch*row))*.47
        for k in range(count):
            a = (k-(count-1)/2)*w
            top, low, h = max(1.2,tip-4.3), tip+dip(a), w/2
            kite = [(a-h+gap,top),(a+h-gap,top),(a+h-gap,low-blade),(a,low),(a-h+gap,low-blade)]
            black.append(flat(grow(kite,.44),'seam',4.5))
            if row==3:
                left, right = [(a,top),(a-h+gap,top),(a-h+gap,low-blade),(a,low)], [(a,top),(a+h-gap,top),(a+h-gap,low-blade),(a,low)]
            else:
                # The points of the row above frame it: a dark triangle over a short upper edge.
                over = low-pitch+.42
                def side(s):
                    if row in (1,2) and (k==0 and s<0 or k==count-1 and s>0):       # nothing lies over the outer half of the last one
                        return [(a,top),(a+s*(h-gap),top),(a+s*(h-gap),low-blade),(a,low)]
                    return [(a,over-1.0),(a+s*h*.36,over-1.0),(a+s*(h-gap),over+dip(s*h)*.5),(a+s*(h-gap),low-blade),(a,low)]
                left, right = side(-1), side(1)
            red += [flat(left,'scale',4.68),flat(right,'scaleshade',4.68)]
    g.cloth(name,leg,[[(0,0,-LONG*i/3) for i in range(4)]],black+red,line=0,stiffness=.5,drag=.55,gravity=0,wind=.01,lift=.03,wave=.02,waveHz=.5,leash=1.2,
            cuts=1)


# ---- the agemaki --------------------------------------------------------------
# Drawn flat too, so that the bow shows its loops from every side and the scarf's tails pass before it. From Spine2, clear of the plate.
KNOT = V((0,7.4,-6.1))


def bow(g):
    """Two wide open loops of the same twisted cord and the round knot over them. It hangs on a short line and dips and lifts with him."""
    long, shapes, half = 6., [], 1.0
    def flat(points, paint, depth):
        shapes.append((paint,[(a,d/long) for a,d in points],depth))
    for s in (-1,1):
        line = smooth(smooth([V((s*a,d,0)) for a,d in ((.5,-.7),(3.0,-2.9),(6.4,-3.5),(9.1,-1.9),(9.1,.9),(6.6,2.7),(3.2,2.1),(.5,.6))]))
        out = []
        for i,p in enumerate(line):
            t = (line[min(i+1,len(line)-1)]-line[max(0,i-1)]).normalized()
            out.append((p,V((t.y,-t.x,0))*s))        # outward
        ring = lambda k: [(p.x+n.x*k,p.y+n.y*k) for p,n in out]
        flat(ring(half+.48)+ring(-half-.48)[::-1],'seam',.45)
        flat(ring(half)+ring(-half)[::-1],'scale',.57)
        outer, inner = ring(half), ring(-half)
        for i in range(2,len(line)-3,3):
            flat([outer[i],outer[i+1],inner[i+2],inner[i+1]],'scaledeep',.68)
    knot = rounded([(-2.0,-1.5),(0,-2.2),(2.0,-1.5),(2.4,.4),(1.6,2.1),(-1.6,2.1),(-2.4,.4)])
    flat(grow(knot,.4),'seam',.79)
    flat(knot,'scale',.9)
    flat(rounded([(-1.6,-1.2),(0,-1.85),(1.6,-1.2),(1.7,-.3),(0,-.8),(-1.7,-.3)]),'scalelit',1.0)
    flat([(-.35,-.6),(.35,-.6),(.5,2.0),(-.5,2.0)],'scaledeep',1.0)
    g.cloth('Agemaki','Spine2',[[KNOT-Z*(long*i/3) for i in range(4)]],shapes,line=0,stiffness=.3,drag=.6,gravity=.01,wind=.05,lift=.16,wave=.05,waveHz=.7,
            leash=3,cuts=1)


def cord(g, name, x, back, drop, length):
    """A twisted cord with a heavy tassel that streams down and back from the knot. back, drop: which way it hangs at its root and at its end."""
    n, p = 9, KNOT+V((1.2-x,x-1.2,-.9))
    line = [p.copy()]
    for i in range(n):
        t = i/(n-1)
        p = p+V((0,mix(back[0],back[1],t),-mix(drop[0],drop[1],t))).normalized()*(length/n)
        line.append(p.copy())
    neck, turns = 1-9.5/length, 12          # where the tassel begins; how often the cord is twisted
    at = lambda d: neck+d/length
    shapes = [('scale',[(-.85,0),(.85,0),(.85,at(.6)),(-.85,at(.6))],0)]
    for i in range(turns):
        a, b = neck*i/turns, neck*(i+.5)/turns
        shapes.append(('scaledeep',[(-.85,a+.026),(.85,a),(.85,b),(-.85,b+.026)],.12))
    # the tassel: a steel cap, a crimson skirt that widens to a ragged hem, its light and its fold
    shapes += [('scale',[(-1.1,at(1)),(1.1,at(1)),(1.9,at(8.2)),(1.3,at(10.6)),(.5,at(9.4)),(-.3,at(11.2)),(-1.1,at(9.4)),(-2.0,at(9.6))],0),
               ('scalelit',[(.1,at(1)),(1.05,at(1)),(1.7,at(8.0)),(.6,at(9.0))],.12),
               ('scaledeep',[(-1.0,at(1)),(-.5,at(1)),(-.9,at(8.8)),(-1.75,at(9.0))],.12),
               ('steel',[(-1.35,at(-.6)),(1.35,at(-.6)),(1.5,at(1.9)),(-1.5,at(1.9))],.24),
               ('steeldark',[(-1.4,at(.8)),(1.4,at(.8)),(1.5,at(1.9)),(-1.5,at(1.9))],.36)]
    g.cloth(name,'Spine2',[line],shapes,line=.6,stiffness=.12,drag=.76,gravity=.016,wind=.08,lift=.3,wave=.10,waveHz=.7,leash=14)


def dress(g):
    wear.trunk(g,'Gi',[(-5,0),(-1,0),(3,0),(7,-.4),(11,-.6),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'clothlit' if j==3 else 'cloth')
    wear.arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.0,3.0),(.6,3.2,3.2),(1,2.9,2.9),(1.35,2.4,2.4),(1.86,1.9,1.9)],lambda i,j: 'clothlit' if j==5 else 'cloth')
    wear.loose(g,'Trousers','cloth','clothlit','clothdeep',full=6.3,end=1.16,cuff='steeldark')
    wear.belt(g,'Sash',[(5.5,.1),(5.2,.7),(3.4,1.0),(3.0,.6),(2.7,.95),(.9,1.1),(.5,.7),(.2,.95),(-1.1,.8),(-1.4,.1)],
              ['sashlit','sash','sashdeep','sashlit','sash','sashdeep','sashlit','sash','sashdeep'])
    # Skirts of scales: four rows round each thigh, every scale with its ridge, the points between the points of the row over them.
    for side in ('Right','Left'):
        sign, skirt = (1 if side=='Right' else -1), g.solid()
        for row in range(4):
            for k in range(9):
                turn = radians(-176+40*(k+.5*(row%2)))*sign

                def at(z, r):
                    return V((sin(turn)*(5.0+r),-cos(turn)*(6.0+r),z))
                top, low = at(1.6-3.3*row,.95-.12*row+.10*row), at(.6-3.3*row,1.15)
                out = V((sin(turn),-cos(turn),.12))
                light = ('scale','scaleshade') if sign>0 else ('scaleshade','scale')
                scale(skirt,top,Z*-1,out,4.3,5.2,paint=light if row<3 else ('scalelit','scale'))
        move = lambda p: .92*wear.clamp((-.6-p.z)/5.)
        g.skin(f'Scales {side[0]}',skirt,{'Hips':lambda p,f=move: 1-f(p),side+'UpLeg':move},line=.42)
    wear.leg(g,'Greave',[(1.26,3.4,3.7,3.3),(1.30,3.8,3.9,3.6),(1.36,3.7,3.8,3.5),(1.62,3.3,3.5,3.2),(1.84,2.9,2.9,2.8),(1.92,3.2,3.1,3.0),(1.94,2.7,2.7,2.6)],
             lambda i,j: 'steellit' if i==0 or i==4 else 'steellit' if j in (0,1) else 'steel' if j<4 or j>13 else 'steelmid' if j<7 else 'steeldark',line=.5)
    for s_ in ('Right','Left'):
        fin_ = g.solid()
        wear.blade(fin_,[(0,2.6,-15.5),(0,4.4,-11.5),(0,6.4,-6.5),(0,9.6,-1.0)],[(0,.9),(.35,1.5),(.7,1.1),(1,.05)],lambda p: V((-1 if s_=='Right' else 1,0,0)),1.0,
                   lambda t,k: ('steellit','steel','steelmid','steeldark','steeldark','steelmid')[k],steps=8)
        g.rigid('Calf fin '+s_[0],s_+'Leg',fin_,line=.5)
    wear.boots(g,'Boot',lambda i,j: 'steelmid' if j in (1,2) else 'steeldark','steellit')


def build():
    g = Gear('kagehira_yoroi',rim='#ff4a3d',paint=PAINT)
    g.undress(boots='boot')
    # A guard that lifts with half of the arm, and joints with the arm's own turn at its lower end, which the drawing may shift toward the camera.
    g.bone('SodeR',at='RightArm',turn=('Spine2','RightArm',.55))
    g.bone('ElbowR',at='RightForeArm',turn=('RightArm','RightArm',0))
    g.bone('WristR',at='RightHand',turn=('RightForeArm','RightForeArm',0))

    g.skin('Do',do(),{b:spine(b) for b in SPINE},line=.42)
    g.skin('Mon',mon(),{b:spine(b) for b in SPINE},line=.5)
    g.rigid('Collar R','Neck',collar(),line=.5)

    along = lambda p: max(0,min(1,(p-SHOULDER).dot(ARM)/(ELBOW-SHOULDER).length))
    with_arm = lambda p: share((p-SHOULDER).dot(ARM),-1,7)
    g.skin('Sode R',sode(),{'SodeR':lambda p: 1-with_arm(p),'RightArm':lambda p: with_arm(p)*(1-along(p)),'ElbowR':lambda p: with_arm(p)*along(p)},line=.42)
    fore = lambda p: max(0,min(1,(p-ELBOW).dot(FORE)/(WRIST-ELBOW).length))
    held = {'RightForeArm':lambda p: 1-fore(p),'WristR':fore}
    g.skin('Kote R',kote(),held,line=.5)
    g.skin('Fin R',fin(),held,line=.6)
    for name in ('Collar','Sode','Kote','Fin'):
        g.mirror(name+' R')

    cord(g,'Cord R',-.9,(1.0,.4),(.4,1.0),41)
    cord(g,'Cord L',.9,(1.0,.6),(.12,.9),46)
    bow(g)
    dress(g)
    return g
