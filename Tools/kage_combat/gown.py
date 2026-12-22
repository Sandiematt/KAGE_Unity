"""A solid robe skirt and obi, for soft=dict(gown=dict(...)). Unlike the split coat of cloth.py, which is flat panels
for a side view, this one goes all the way round, so it holds up in the open stance and through a turn. Millimetres.

gown fields: length (belt to hem), waist and hem (resting radius at both), pleats (count), front (degrees round from
ahead, toward the camera, where the edge of the overlap falls) and obi (its half height, 0 for none).
Paint names: gi gidark gilight (cloth), trim and rim (hem and overlap), crimson scarlet deep (obi).
"""
from math import cos, sin, tau
from mathutils import Vector as V
from costume import X, Y, Z
from parts import Solid

AROUND, DOWN = 48, 14       # columns and rows of the cloth
CORDS = 8                   # columns that are simulated. The others follow their neighbours


def leg_samples(costume, axis):
    """Points down both legs with the radius the cloth has to clear there, relative to the hips."""
    size = costume.who['limbs']
    out = []
    for side in ('Right','Left'):
        top, knee, foot = (costume.position(side+n)-axis for n in ('UpLeg','Leg','Foot'))
        for i in range(9):
            out.append((top.lerp(knee,i/8),size['thigh']*1.08+1.2))
        for i in range(1,9):
            out.append((knee.lerp(foot,i/8),size['shin']*(1.18-.05*i)+1.2))
    return out


def evenly(points, count, closed):
    """The same line with equal steps between its points."""
    line = points+points[:1] if closed else points
    run = [0.]
    for a,b in zip(line,line[1:]):
        run.append(run[-1]+(b-a).length)
    out, k = [], 0
    for j in range(count):
        want = run[-1]*j/(count if closed else count-1)
        while k<len(line)-2 and run[k+1]<want:
            k += 1
        out.append(line[k].lerp(line[k+1],min(1,(want-run[k])/max(.001,run[k+1]-run[k]))))
    return out


def gown(costume, spec, frame, travel, wind, speed, spin, draw):
    length, waist, hem = spec.get('length',33), spec.get('waist',7.6), spec.get('hem',12.5)
    hip, q = costume.position('Hips'), costume.frame('Hips')
    up = q@Z
    # Cloth hangs down. On a body that lies or rolls it follows the legs instead.
    down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
    down = down.normalized() if down.length>.2 else -up
    fore = q@-Y
    fore = fore-down*fore.dot(down)
    fore = fore.normalized() if fore.length>.2 else down.orthogonal().normalized()
    side = down.cross(fore)     # his right, toward the camera in profile
    legs = [(p.dot(fore),p.dot(side),p.dot(down),r) for p,r in leg_samples(costume,hip)]
    angles = [tau*i/AROUND for i in range(AROUND)]
    rows = []
    for j in range(DOWN+1):
        h = length*j/DOWN-1
        rest = waist+(hem-waist)*(j/DOWN)**.8
        # The cloth is stretched round both legs. It runs taut from the belt to a raised knee and falls from there.
        reach = []
        for a in angles:
            u, v = cos(a), sin(a)
            reach.append(max(rest,*(x*u+y*v+r-((h-d)*.12 if h>d else (d-h)*.9) for x,y,d,r in legs)))
        if j<2:
            # It starts at the belt, even over a thigh that is raised level with it.
            reach = [waist+(s-waist)*.6*j for s in reach]
        reach = [max(reach[i],(reach[i-1]+reach[(i+1)%AROUND])/2) for i in range(AROUND)]
        ring = []
        for i,a in enumerate(angles):
            slope = (reach[(i+1)%AROUND]-reach[i-1])/(2*tau/AROUND)
            u, v = cos(a), sin(a)
            ring.append(hip+fore*(reach[i]*u-slope*v)+side*(reach[i]*v+slope*u)+down*h)
        ring = evenly(ring,AROUND,True)
        middle = sum(ring,V())/AROUND
        for i,a in enumerate(angles):
            fold = .5*(j/DOWN)*(1+sin(a*spec.get('pleats',9)+.8*sin(a*2)))
            ring[i] = ring[i]+(ring[i]-middle).normalized()*fold
        rows.append(ring)
    # Every column is as long as the cloth, however far out it runs.
    columns = []
    for i in range(AROUND):
        path, left = [rows[0][i]], length
        for ring in rows[1:]:
            step = ring[i]-path[-1]
            path.append(path[-1]+step*min(1,left/max(.001,step.length)))
            left = max(0,left-step.length)
        columns.append(evenly(path,DOWN+1,False))
    # How far the wind and the motion carry each cord from where it would rest.
    if costume.tween:
        before, after, part = costume.tween
        drift = [[a.lerp(b,part) for a,b in zip(*pair)] for pair in zip(before['drift'],after['drift'])]
    else:
        drift = []
    for c in range(0 if costume.tween else CORDS):
        path = columns[c*AROUND//CORDS]
        flap = sin(frame*.27+c*1.7)
        force = V((0,.05+.1*wind+.4*speed+.2*spin,-.12+.05*flap+.1*speed+.16*spin))
        chain = costume.solve(f'Gown {c}',[p+travel for p in path],force,.3,.66,(),1.2,6)
        # The leg is in the way of cloth that swings inward.
        out = path[-1]-hip
        out = (out-down*out.dot(down)).normalized()
        drift.append([(p-travel-g)-out*min(0,(p-travel-g).dot(out)) for p,g in zip(chain,path)])
    costume.drift = drift
    if not draw:
        return
    for i,path in enumerate(columns):
        at = i*CORDS/AROUND
        c, t = int(at), at-int(at)
        t = t*t*(3-2*t)
        for j in range(DOWN+1):
            p = path[j]+drift[c][j].lerp(drift[(c+1)%CORDS][j],t)
            # Cloth that reaches the deck lies on it.
            path[j] = V((p.x,p.y,max(1.+.25*(DOWN-j),p.z))) if p.z<1.+.25*(DOWN-j) else p
    skirt = Solid()
    outer = [[columns[i][j] for i in range(AROUND)] for j in range(DOWN+1)]
    middle = [sum(ring,V())/AROUND for ring in outer]
    inner = [[p+(m-p)*min(.4,1/max(1,(m-p).length))-down*.4 for p in ring] for ring,m in zip(outer,middle)]
    rings = outer+inner[::-1]
    edge = round((spec.get('front',26)/360)*AROUND)%AROUND

    def tone(row, column):
        if row>=DOWN:
            return 'gidark'
        if row==DOWN-1 or column==edge:
            return 'trim'
        if column==(edge+1)%AROUND:
            return 'gidark'
        return 'gidark' if column%6==2 and row>1 else 'gilight' if column%6==4 and row>3 else 'gi'

    skirt.loft(rings,tone)
    costume.articulated('Gown','Hips',skirt)
    half = spec.get('obi',2.9)
    if half:
        obi(costume,waist+.75,half)


def obi(costume, radius, half):
    """The sash as a solid band, tied in a flat bow behind."""
    hip, q = costume.position('Hips'), costume.frame('Hips')
    low = costume.frame('Spine')
    band = Solid()
    band.profile(hip,q@X,q@Y,[(h*half,radius*w,radius*w*.93) for h,w in
                 ((-1,.9),(-.92,1),(-.36,1.045),(-.3,1.01),(.3,1.045),(.36,1.01),(.92,1),(1,.9))],
                 ['wine','crimson','deep','scarlet','deep','crimson','wine'],n=28)
    back = hip+q@V((0,radius*.96+.9,0))
    for way in (-1,1):
        band.cord([back+q@V((way*.6,.2,0)),back+q@V((way*3.2,1.5,1.5)),back+q@V((way*5.6,.9,.2)),back+q@V((way*3.2,.7,-1.5)),
                   back+q@V((way*.8,.3,-.4))],[.9,1.25,1.3,1.2,.8],'crimson')
        band.cord([back+q@V((way*.9,.6,-.6)),back+q@V((way*2.2,1.8,-5)),back+q@V((way*2.8,1.6,-10))],[.9,1.35,1.1],'scarlet')
    band.profile(back+q@V((0,.9,0)),q@X,q@Y,[(-1.7,1.3,1.1),(1.7,1.3,1.1)],['wine'],bevel=.6)
    costume.articulated('Obi band','Hips',band)
