"""The antique gold clasp of Rem's shawl: a split ring with notches and a pointed drop, whole for phases 1 and 2, broken open for phase 3. A small real model, drawn in three flat golds.

Flat here means: x to the right and y up as one looks at it, mm from the middle of the ring; the third number is how far it stands out toward the eye."""
import numpy as np
from characters.corrupted_rem_cut import join

# the ring's section from its outer edge over the face to the hole: (radius, height)
SECTION = [(2.16,0),(2.16,.34),(1.9,.66),(1.68,.7),(1.42,.64),(1.1,.28),(1.1,0)]


def unit(v):
    return np.asarray(v,float)/np.linalg.norm(v)


def shade(track, a):
    """The gold of a strip of the ring at the angle a (degrees from the right, turning left): light falls from the upper left of the picture."""
    lit = np.cos(np.radians(a-135))
    if track in (0,1):                                          # outer bevel
        return 'gilt' if lit>-.15 else 'gilt_low'
    if track==2:
        return 'gilt_high' if 112<a%360<214 else 'gilt'
    if track==3:
        return 'gilt'
    return 'gilt_low' if lit>-.25 else 'gilt' if track==4 else 'gilt_low'


def arc(start, stop, slant=(0,0), section=SECTION, step=7, paint=shade):
    """A piece of the ring between two angles. slant: how many degrees its two ends lean from the outer edge to the hole."""
    n = max(2,int(np.ceil((stop-start)/step))+1)
    radius, high = np.array(section).T
    share = (radius.max()-radius)/(radius.max()-radius.min())
    t = np.linspace(0,1,n)
    points, m = [], len(section)
    for k in t:
        a = np.radians(start+share*slant[0]+k*(stop+share*slant[1]-start-share*slant[0]))
        points.append(np.c_[np.cos(a)*radius,np.sin(a)*radius,high])
    faces, paints = [], []
    for i in range(n-1):
        mid = start+(i+.5)/(n-1)*(stop-start)
        for j in range(m):
            faces.append((i*m+j,i*m+(j+1)%m,(i+1)*m+(j+1)%m,(i+1)*m+j))
            paints.append(paint(j,mid) if j<m-1 else 'gilt_low')
    faces += [tuple(range(m)),tuple(range((n-1)*m,n*m))[::-1]]
    return np.concatenate(points), faces, paints+['gilt_low','gilt_low']


def prism(outline, ridge, low, high, paints=('gilt','gilt_low')):
    """A pointed piece: an outline (from its top round its left side to its tip and back up its right side), and a ridge from top to tip that stands out. Left of the ridge light, right of it shade.
    outline: (left points, right points), each from top to tip without them; ridge: (top, middle ..., tip)."""
    left, right = (np.asarray(s,float) for s in outline)
    ridge = np.asarray(ridge,float)
    top, tip, mid = ridge[0], ridge[-1], ridge[1:-1]
    pts = [[*top,(low+high)/2],*[[*p,low] for p in left],[*tip,low],*[[*p,low] for p in right[::-1]],*[[*p,high] for p in mid]]
    nl, nr, nm = len(left), len(right), len(mid)
    l = [0,*range(1,nl+1),nl+1]
    r = [0,*range(nl+1+nr,nl+1,-1),nl+1]
    m = [0,*range(nl+nr+2,nl+nr+2+nm),nl+1]
    faces, out = [], []
    def strip(a, b, paint, flip):
        """Triangles between two chains that share both ends."""
        i = j = 0
        while i<len(a)-1 or j<len(b)-1:
            if j==len(b)-1 or (i<len(a)-1 and (i+1)/(len(a)-1)<=(j+1)/(len(b)-1)):
                f = (a[i],a[i+1],b[j])
                i += 1
            else:
                f = (a[i],b[j+1],b[j])
                j += 1
            if len(set(f))==3:
                faces.append(f[::-1] if flip else f)
                out.append(paint)
    strip(l,m,paints[0],False)
    strip(r,m,paints[1],True)
    faces.append(tuple([0,*range(nl+nr+1,0,-1)]))
    out.append(paints[1])
    return np.array(pts), faces, out


def sliver(points, z):
    """A notch: a thin flat wedge laid just over the gold."""
    p = np.asarray(points,float)
    return np.c_[p,np.full(len(p),z)], [tuple(range(len(p)))], ['line']


def bed(phase=1):
    """What one sees through the ring: the knot, dark above and a fold of ivory below; of that only a corner once the ink has reached it, and in phase 3 the bare dark."""
    a = np.radians(np.arange(0,360,20))
    disc = np.c_[np.cos(a)*1.3,np.sin(a)*1.3,np.full(18,.05)], [tuple(range(18))], 'line' if phase==1 else 'void_dark'
    lay = lambda ring, z, paint: (np.c_[np.array(ring,float),np.full(len(ring),z)],[tuple(range(len(ring)))[::-1]],paint)
    if phase==1:
        return join(disc,lay([(-.95,-.32),(-.55,-.02),(-.08,-.34),(.55,.1),(.95,-.1),(.8,-.75),(0,-1.15),(-.8,-.8)],.17,'linen'),
                    lay([(-.95,-.32),(-.55,-.02),(-.08,-.34),(.1,-1.1),(-.5,-1.02),(-.85,-.7)],.29,'linen_fold'),lay([(.55,.1),(.95,-.1),(.8,-.75),(.42,-.62)],.29,'linen_fold'))
    return join(disc,lay([(.1,-.3),(.72,.28),(.86,-.5),(.5,-.95)],.17,'linen_fold')) if phase==2 else join(disc)


def whole():
    """(ring, drop, notches): the ring has one split at its top, where a fang bends into the hole, and a crack through its right side."""
    ring = [arc(93,365,(3,6)), arc(11,54,(5,-11)), arc(61,86,(-11,1))]
    fang = prism(([(.02,1.05),(.0,.8)],[(.5,1.16),(.34,.8)]),[(.25,1.3),(.2,.95),(.14,.5)],.1,.5,('gilt','gilt_low'))
    drop = prism(([(-.5,-.92),(-.95,-1.5),(-1.1,-2.1),(-1.16,-3.)],[(.08,-.92),(.04,-1.5),(-.2,-2.25),(-.66,-3.1)]),[(-.14,-.5),(-.3,-1.35),(-.52,-2.2),(-1.25,-4.15)],.62,1.15)
    notches = [sliver([(-1.28,1.5),(-1.2,1.52),(-.86,1.1),(-.96,1.14)],.84),sliver([(1.32,.72),(1.72,.96),(1.36,.64)],.84),sliver([(-1.95,-.3),(-1.55,-.12),(-1.93,-.2)],.84),sliver([(-.84,-1.3),(-.66,-1.5),(-.9,-1.42)],1.3)]
    return ring, [fang,drop], notches


def broken():
    """Phase 3: a long bow, a gap at its upper right, a short piece hanging at the lower right, a crack at the lower left, and the drop."""
    slim = [(2.16,0),(2.16,.34),(1.98,.66),(1.82,.72),(1.62,.64),(1.38,.28),(1.38,0)]
    ring = [arc(64,213,(-7,5),slim), arc(223,268,(4,0),slim), arc(268,381,(0,-9),slim)]
    drop = prism(([(-.6,-1.25),(-.86,-1.85),(-.92,-2.5),(-.82,-3.3)],[(-.06,-1.2),(.12,-1.8),(.02,-2.5),(-.3,-3.3)]),[(-.28,-.75),(-.34,-1.75),(-.42,-2.5),(-.68,-4.3)],.72,1.3)
    notches = [sliver([(-1.28,1.5),(-1.2,1.52),(-.86,1.1),(-.96,1.14)],.84)]
    return ring, [drop], notches


def stood(points, middle, facing, turn=0., size=1.):
    """Flat points stood up in his rest pose: middle is where the ring's middle goes, facing the way it looks, turn degrees about it."""
    n = unit(facing)
    b = unit(np.array([0,0,1.])-n*n[2])
    a = np.cross(b,n)
    c, s = np.cos(np.radians(turn)), np.sin(np.radians(turn))
    a, b = a*c+b*s, b*c-a*s
    p = np.asarray(points,float)*size
    return np.asarray(middle,float)+p[:,:1]*a+p[:,1:2]*b+p[:,2:]*n
