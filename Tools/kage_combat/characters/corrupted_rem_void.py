"""Hollow Eclipse. A continuous rib cage, scored and lit along the grain of
the muscle, with a raised black sun. Dimensions in mm of Rem's rest pose.
"""
import json
from pathlib import Path
import numpy as np
from characters.corrupted_rem_cut import catmull, inside, join, sheet, tube


# Height, half-width, front and back of the torso. The last two courses
# disappear into the neck and the bottom four underneath the violet rope.
FORM = np.array([
    (51,4.95,-5.1,2.55), (52.5,5.18,-5.25,2.8), (55.3,5.02,-5.04,3.14),
    (56.5,5.35,-5,3.32), (58.5,6.96,-5.05,3.6), (60.7,8.51,-5.26,4.02),
    (62.8,9.24,-5.31,4.28), (65.1,9.05,-4.88,4.41), (66.6,8.64,-4.31,4.2),
    (67.7,7.13,-3.96,3.87), (69,3.7,-3.15,3.34), (70.3,2.93,-2.65,3.12),
    (71.4,2.67,-2.44,2.85),
])
SUN = np.array([.07, -6.37, 64.12])
RADIUS = 3.30


def smooth(x):
    x = np.clip(x,0,1)
    return x*x*(3-2*x)


# Each row describes a pair of muscles around the sternum. From inside
# to outside, each knot gives the arc coordinate and the lower/upper cuts.
# They all rise from one skin so no gap can open when he bends at the belt.
MUSCLES = (
    (.37, [(0,66.8,67.1), (.9,67.6,69.45), (2.8,69.1,71.25), (5.2,70.2,71.7)]),
    (.53, [(.14,65.8,66.2), (2.3,66.3,68.6), (5.35,67.45,68.94), (8.65,68.1,68.25)]),
    (.88, [(.1,62.6,65.85), (2.65,62.57,66.63), (5.03,62.92,67.27), (7.3,64.28,67.89), (9.93,66.63,66.75)]),
    (.57, [(1.4,61,61.62), (4,60.45,62.52), (6.68,61.61,63.88), (9.78,63.43,63.5)]),
    (.54, [(1.86,59.2,59.47), (3.92,58.48,60.43), (6.3,59.55,61.52), (9.86,61.85,61.94)]),
    (.51, [(3.16,55,55.32), (4.67,55.51,58.31), (6.64,57.6,59.62), (9,59.23,61.92), (10.94,61.67,61.72)]),
    (.64, [(.09,54.52,57.26), (.97,54.86,58.57), (2.46,55.12,58.67), (3.57,55.54,57.64), (4.14,56.63,56.7)]),
)


def muscle(row, u):
    """Cubic upper and lower contours and a pair of pointed ends."""
    knots = np.asarray(row)
    t = np.interp(u,knots[:,0],np.linspace(0,1,len(knots)))
    low, high = (catmull(t,len(row))@knots[:,1:]).T
    return t, low, high


def surface(u, z, lift=0.):
    """Developed coordinates. u=0 is the sternum, +/-11 the sides, +/-22 the spine.
    Veins, reflected light and ink all follow the same relief as the flesh.
    """
    a = u*np.pi/22
    w, front, back = (np.interp(z, FORM[:,0], q) for q in FORM[:,1:].T)
    sn, cs = np.sin(a), np.cos(a)
    f, b = np.abs(u), 22-np.abs(u)
    h = np.zeros_like(a)
    light = np.zeros_like(a)
    for i,(height,row) in enumerate(MUSCLES):
        t, low, high = muscle(row,f)
        v = (z-low)/np.maximum(.03,high-low)
        cap = np.minimum(1.,np.minimum(t,1-t)*7)
        h += height*cap*np.maximum(0,4*v*(1-v))**1.34
        # A long blade of light; reserve the groove and the underside for ink.
        centre = .62+.09*np.sin(4*t+i)-.19*t*t
        edge = .405*(1-(2*t-1)**4)
        light = np.maximum(light,.48-np.abs(v-centre)+edge)

    def plane(t, x, level, width, height, amount, skew=0):
        du = (t-x)/width
        dv = (z-level)/height
        d = (du+dv*skew)**2+dv**2
        h[:] += amount*np.maximum(0.,1-d)**1.5
        # A curved, tapering crescent of light, with the lower edge in ink.
        band = 1-np.abs(du+dv*skew)**1.43-(dv-.17-.24*du)**2*1.73
        light[:] = np.maximum(light,band)

    # Sloping trapezius, the rhomboids, two broad wings of latissimus
    # continuing onto the flank, and columns on either side of the spine.
    plane(b,2.62,68.1-.52*b,2.84,2.78,.65,-.74)
    plane(b,6.24,65.44-.14*b,3.43,2.49,.74,-.34)
    plane(b,5.58,60.04+.21*b,3.87,2.16,.62,-.7)
    plane(b,9.29,60.75+.1*b,2.35,3.13,.42,-.8)
    plane(b,2.4,57.89,1.98,5.5,.37,-.53)
    plane(b,6.53,55.85+.24*b,2.45,2.06,.43,-.94)
    h += lift
    return np.c_[sn*(w+.74*h), (back+front)/2-cs*((back-front)/2+h), z], np.clip((light-.54)*9,-1,1)


def bind(r, p):
    z = p[:,2]
    low = 1-smooth((z-51)/7)
    high = smooth((z-56)/6)
    weights = np.zeros((len(z),len(r.bones)))
    weights[:,r.index['Spine2']] = high
    weights[:,r.index['Spine1']] = 1-high-low
    weights[:,r.index['Spine']] = low
    return weights


def bands(n, m):
    faces = [(i+j,i+(j+1)%n,i+n+(j+1)%n,i+n+j) for i in range(0,n*(m-1),n) for j in range(n)]
    return faces + [tuple(reversed(range(n))),tuple(range(n*(m-1),n*m))]


# Within a millimetre of the two traced upper arm seams. These last points
# follow the deltoids instead of staying fixed to the breastbone.
SHOULDERS = {
    'Right':((-8.19,.86,67.83),(-10.02,-.53,64.39)),
    'Left':((8.93,-.18,68.15),(9.29,-1.27,65.01)),
}


def trace(path, anchor):
    """From the pale centre lines of the drawing, in pixels, to skin.
    Keep junctions and their abrupt changes in width. Ease only the bends.
    """
    x, y, wide = np.array(path).T
    samples = 6
    at = np.linspace(0,1,samples*(len(x)-1)+1)
    x, y = (catmull(at,len(x))@np.c_[x,y]).T
    radius = np.maximum(.002,np.interp(at,np.linspace(0,1,len(wide)),wide)/31.)
    # Fit the sternum to the torso. The drawn waist is narrower than the
    # shoulders, and the abdominal wall stretches on the leaning rig.
    z = np.interp(y,[403,451,526,577,636],[71.35,68.79,63.76,59.81,55.12])
    w = np.interp(z,FORM[:,0],FORM[:,1])
    reach = (x-513.5)/14.4
    u = np.arcsin(np.clip(reach/(w+.35),-.955,.955))*22/np.pi
    pts = surface(u,z,.315)[0]
    # Tuck the lowest stroke into the rope as his spine folds forward.
    pts[:,1] += .62*smooth((56.16-z)/.97)
    # Bed the roots in the raised rim instead of leaving a gap along its side.
    distance = np.hypot(x-513.5,y-526)
    root = smooth((68-distance)/22)
    pts += root[:,None]*(SUN-pts)*[.26,.97,.26]
    pts[:,1] -= .88*smooth((np.abs(reach)-6.12)/1.16)*smooth((z-62.8)/1.22)
    normal = np.c_[np.sin(u*np.pi/22),-np.cos(u*np.pi/22),np.zeros(len(u))]
    if anchor:
        # The shoulder rolls away from the torso. Keep the visible fork on
        # the pectoral and let only the outer branch travel with the arm.
        arm, seam, knot = anchor
        fork = knot*samples
        share = np.clip((np.arange(len(pts))-fork)/(len(pts)-1-fork),0,1)
        endpoint = SHOULDERS[arm][seam]
        # Beyond the fork the tracing is over the deltoid, not the shrinking
        # neck of the torso. Keep the join out on the shoulder.
        pts[fork:,:2] = pts[fork,:2]
        pts[fork:,2] -= (pts[fork:,2]-pts[fork,2])*.62
        if arm=='Right' and not seam:
            # Run this one under the ivory strip coming off the clasp.
            pts[:,1] += 2.3*share
        normal *= 1-share[:,None]
        normal[:,1] -= share
        normal /= np.linalg.norm(normal,axis=1,keepdims=True)
        return pts,normal,radius,share,endpoint
    return pts,normal,radius


def ridge(pts, normal, radius):
    direction = np.gradient(pts,axis=0)
    across = np.cross(normal,direction)
    across /= np.maximum(np.linalg.norm(across,axis=1,keepdims=True),1e-7)
    width = np.array([-1.54,-1,1,1.54])
    depth = np.array([-.19,.29,.29,-.19])
    p = pts[:,None]+radius[:,None,None]*(across[:,None]*width[:,None]+normal[:,None]*depth[:,None])
    return p.reshape(-1,3)


def fissure(pts, normal, radius):
    """Tapered pale ribbon with violet edges. No hull crossing the forks."""
    n = len(pts)-1
    faces = [(i,i+1,i+5,i+4) for i in range(n*4) if i%4!=3]
    return ridge(pts,normal,radius),faces,['glow','vein','glow']*n


def chest(r, art):
    n, m = 168, 113
    u, z = np.meshgrid(np.linspace(-22,22,n,endpoint=False),np.linspace(51,71.4,m))
    p, tone = surface(u.ravel(), z.ravel())
    r.part('void flesh',p,bands(n,m),'void',bind(r,p),tone=tone,smooth=65)

    marks, glints = [], []
    def stroke(path, width):
        u, z = (catmull(np.linspace(0,1,7*len(path)),len(path))@path).T
        pts = surface(u,z,.115)[0]
        marks.append(tube(pts,[0,width,.78*width,0],sides=6,up=(0,-1,0)))
    for s in (-1,1):
        # The undercut of each muscle, then the narrow reflection facing
        # the eclipse. A sliver of violet remains even in deep shadow.
        for i,(_,row) in enumerate(MUSCLES):
            f = np.linspace(row[0][0],row[-1][0],34)
            t, lo, hi = muscle(row,f)
            at = surface(s*f,lo,.106)[0]
            marks.append(tube(at,[0,.115,.155,.095,0],sides=6,up=(0,-1,0)))
            edge = (.04,.68) if i==5 else (.08,.83)
            f = np.linspace(*np.interp(edge,[0,1],[f[0],f[-1]]),34)
            t, lo, hi = muscle(row,f)
            width = (.146 if i==5 else .213)*np.sin(np.linspace(0,np.pi,len(f)))**.82
            level = .81-.46*t if i<3 else .53+.28*t
            if i in (3,4,5):
                level -= .39*smooth((t-.5)/.34)
            lanes = 7
            v = (level[:,None]+width[:,None]*np.linspace(-1,1,lanes)).ravel()
            z = np.repeat(lo,lanes)+v*np.repeat(hi-lo,lanes)
            pts = surface(s*np.repeat(f,lanes),z,.191)[0]
            glints.append((pts,[(j,j+1,j+lanes+1,j+lanes) for j in range(len(pts)-lanes) if j%lanes!=lanes-1]))
        def line(path, width):
            stroke([(s*u,z) for u,z in path],width)
        line([(3.46,55.53),(3.59,57.1),(4.83,58.74),(6.4,59.87)],.109)
        line([(7.43,56.65),(8.17,59.06),(10.6,62.45)],.13)
        line([(20.99,62.02),(19.14,63.47),(17.3,65.07),(15.94,65.78)],.15)
        line([(20.42,60.77),(17.68,61.69),(15.36,62.45),(12.41,64.57)],.2)
        line([(20.21,56.1),(18.39,58.34),(15.77,59.71),(13.02,61.68)],.14)
        line([(18.55,54.56),(17.19,56.1),(15.58,56.98),(13.26,59.62)],.13)
    stroke([(0,61.8),(0,59.45),(0,57.25),(0,54.2)],.13)
    stroke([(22,68.8),(22,64),(22,58),(22,54.8)],.16)
    p, faces, _ = join(*marks)
    r.part('sinews',p,faces,'line',bind(r,p),line=0,outer=0)
    p, faces, _ = join(*glints)
    r.part('eclipse reflections',p,faces,'bruise',bind(r,p),line=0,outer=0)

    flames, shoulders = [], []
    for path,anchor in art['veins']:
        if anchor:
            pts,normal,radius,share,endpoint = trace(path,anchor)
            piece = r.part('shoulder forks',*fissure(pts,normal,radius),None,line=0,outer=0)
            shoulders.append((piece,pts,normal,radius,share,anchor[0]+'Arm',endpoint))
        else:
            flames.append(fissure(*trace(path,anchor)))

    def vein(path, size):
        u, z = (catmull(np.linspace(0,1,6*len(path)),len(path))@path).T
        pts = surface(u,z,.23)[0]
        normal = np.c_[np.sin(u*np.pi/22),-np.cos(u*np.pi/22),np.zeros(len(u))]
        flames.append(fissure(pts,normal,np.interp(np.linspace(0,1,len(pts)),[0,.48,1],[size,.78*size,.002])))

    vein([(21.86,68.74),(21.4,66.64),(20.06,65.41),(17.4,64.56),(15.73,63.3),(13.51,62.69)],.133)
    vein([(17.4,64.56),(16.61,65.72),(15.1,66.81),(13.52,67.17)],.089)
    vein([(-21.99,67.57),(-21.27,65.66),(-19.44,64.41),(-17.52,63.75),(-16.11,62.26),(-14.6,61.59)],.131)
    vein([(-19.44,64.41),(-18.43,64.98),(-17.36,66.53),(-16.01,67.55)],.095)
    vein([(-21.27,65.66),(-21.65,63.57),(-20.73,61.87),(-20.33,60.13),(-19.53,58.67)],.097)
    p, faces, paints = join(*flames)
    r.part('fissures',p,faces,paints,bind(r,p),line=0,outer=0)
    return shoulders


def eclipse(r, art):
    """A black lens, rim, tongues of fire and bevel sharing the same vertices.
    Tip it up off the spine's forward cant and a little toward his right.
    """
    yaw, pitch = np.radians([14,22])
    tangent = np.array([np.cos(yaw),-np.sin(yaw),0])
    front = np.array([-np.sin(yaw),-np.cos(yaw),0])
    outward = np.cos(pitch)*front+[0,0,np.sin(pitch)]
    up = np.cos(pitch)*np.array([0,0,1])-np.sin(pitch)*front
    n = 540
    angle = np.arange(n)*2*np.pi/n
    loops, paint = [], []

    def course(rad, height, colour, turn=0):
        a = angle+turn
        xy = np.c_[np.cos(a),np.sin(a)] @ np.stack([tangent,up])
        loops.append(SUN+np.broadcast_to(rad,(n,)).reshape(n,1)*xy+
                     np.broadcast_to(height,(n,)).reshape(n,1)*outward)
        if len(loops)>1:
            paint.extend([colour]*n)

    # The main peaks from the traced silhouette, exponentially tapered to
    # eliminate stair-stepping of the ink on the hairline tongues.
    def tips(key):
        xy = (np.asarray(art[key])-[513.5,526])*[1,-1]
        radius = np.linalg.norm(xy,axis=1)
        a = np.arctan2(xy[:,1],xy[:,0])
        peaks = (radius>62)&(radius>=np.roll(radius,1))&(radius>np.roll(radius,-1))
        chosen = []
        for k in np.argsort(-radius):
            if peaks[k] and all(np.cos(a[k]-turn)<.987 for turn, _ in chosen):
                chosen.append((a[k],radius[k]))
        strength = np.zeros(n)
        for t, size in chosen:
            delta = np.abs((angle-t+np.pi)%(2*np.pi)-np.pi)
            d = delta/(.149+.034*np.sin(7*t))
            tongue = ((size-57)/14.4)*(.85+.30*np.cos(7*t-.6))*np.maximum(1-d,0)**2.75
            strength = np.maximum(strength,tongue)
        return strength

    rays = tips('rays')
    pale = tips('rim')
    bright = np.maximum(.73*pale,.48*rays)
    tipsize = np.maximum(rays,bright+.09)
    twist = .039*np.sin(11*angle)+.033*np.cos(5*angle)
    # Little tongues of light bite into the rim.
    lip = np.zeros(n)
    for degrees in [10,54,91,136,196,267,306,343]:
        delta = np.abs(angle-np.radians(degrees))
        lip = np.maximum(lip, (.18+.07*np.sin(degrees))*np.maximum(1-delta/.021,0))
    course(.12,1.42,'hole')
    course(1.7,1.29,'hole')
    course(2.72,1.1,'hole')
    course(RADIUS-lip,.91+.28*lip,'hole')
    course(RADIUS+.066-lip,.95+.25*lip,'dusk')
    course(RADIUS+.17,.98,'corona')
    course(3.61+bright,.91-.082*bright,'corona',twist*.36)
    course(3.735+.865*tipsize,.84-.11*tipsize,'glow',twist*.68)
    course(3.84+tipsize,.76-.173*tipsize,'haze',twist)
    course(4.09+.95*tipsize,.51-.23*tipsize,'penumbra',twist*1.12)
    course(3.65,-.25,'glow')
    course(2.7,-1.81,'abyss')
    pts = np.concatenate(loops)
    sun = r.part('black sun',pts,bands(n,len(loops)),paint+['hole','abyss'],None,line=0,outer=0)
    return sun,pts,outward


class Kit:
    def __init__(self, rem):
        self.rem, self.loose = rem, []
        if rem.phase != 3:
            return
        art = json.loads(Path(__file__).with_name('corrupted_rem_void_ink.json').read_text())
        self.shoulders = chest(rem,art)
        self.sun = eclipse(rem,art)
        for i,(edge,holes,streaks) in enumerate(art['waist']+art['hooks']):
            flat,faces = sheet(edge,holes,step=6.,marks=streaks)
            x, z = ((flat-[512,647])*[1/14.4,-1/14.4]).T
            free = smooth((np.abs(x)-3.5)/8)
            # Wrap from the small of the back around both hips. This brings
            # the tips out clear of the waist in the fighting stance.
            y = 1.93+free*(1.78+1.38*np.sin(x*.41+z*.32+i)-.28*x)
            stretch = (1.09,1.24,1.24,1.18,.90,1.02)[i]
            rise = (.33,-.22,.86,1.41,2.72,.72)[i]
            points = np.c_[x*(1+(stretch-1)*free),y,53.45+z*(.42+.58*free)+free*rise]
            if i>=4:
                points[:,1] -= 2.44*free
                points[:,2] -= 1.65*free
            colour = ['dusk' if any(inside(c,np.asarray(m)) for m in streaks) else 'abyss'
                      for c in flat[np.asarray(faces)].mean(1)]
            flame = rem.part('waist shadows',points,faces,colour,None,thick=.3,line=.095,outer=.15)
            self.loose.append((flame, points, free))

    def move(self, draw):
        if draw and self.loose:
            r = self.rem
            for piece,pts,normal,radius,share,arm,endpoint in self.shoulders:
                tip = r.put(arm,endpoint)
                p = r.put('Spine2',pts)
                p += share[:,None]*(tip-p)
                p += np.outer(share*(1-share),r.turned('Spine2')@[0,-1.78,0])
                piece.lay(ridge(p,normal@r.turned('Spine2').T,radius))
            # Correct the slight foreshortening of the round opening when
            # seen face-on or in combat. Fade back to the actual bevel on
            # side views rather than turning the sun away from his chest.
            sun, pts, axis = self.sun
            camera = -self.rem.turned('Spine2')[0]
            cosine = axis@camera
            lean = camera-axis*cosine
            gain = smooth((cosine-.73)/.19)/(max(.73,cosine)*(1+max(.73,cosine)))
            sun.lay(self.rem.put('Spine2',pts+np.outer((pts-SUN)@lean,lean)*gain))
            for i, (flame, points, free) in enumerate(self.loose):
                angle = self.rem.now*.11+points[:,0]*.23+points[:,2]*.26+i
                p = points.copy()
                p[:,1] += free*1.43*np.sin(angle)
                p[:,2] += free*.98*np.cos(angle)
                flame.lay(self.rem.put('Spine',p))
