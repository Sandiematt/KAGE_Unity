"""Shapes for Rem's kits: torn sheets cut out of a drawn outline, tapered tubes for locks, claws, tendrils and veins, and plates. Needs Blender. All return numpy points and lists of faces."""
import numpy as np
from mathutils import Vector as V
from mathutils.geometry import delaunay_2d_cdt


def sheet(outline, holes=(), step=1.4, marks=()):
    """A flat piece with any edge and any holes, filled with points step apart so that it can bend. Returns (points (n,2), triangles). The ink then runs round every tear by itself (part(thick=.25)).

    outline, holes: closed lists of (u, v), without the first point again at the end. Trace them from his pictures: mm, or 0 to 1 over a grid for drape().
    marks: closed lines drawn on the piece (a painted fold, a black hem). The triangles then end exactly on them, so that inside(middle of a face, mark) picks its paint with a clean edge."""
    rings = [np.asarray(r,float) for r in (outline,*holes,*marks)]
    points, edges = [], []
    for r in rings:
        fine = []
        for a,b in zip(r,np.roll(r,-1,0)):
            n = max(1,int(np.ceil(np.linalg.norm(b-a)/step)))
            fine += [a+(b-a)*k/n for k in range(n)]
        at = len(points)
        points += fine
        edges += [(at+k,at+(k+1)%len(fine)) for k in range(len(fine))]
    low, high = rings[0].min(0), rings[0].max(0)
    grid = np.array([(x+(step/2 if j%2 else 0),y) for j,y in enumerate(np.arange(low[1],high[1],step*.87)) for x in np.arange(low[0],high[0],step)])
    ring = np.array(points)
    far = np.sqrt(((grid[:,None]-ring[None])**2).sum(-1)).min(1)
    points += list(grid[far>step*.55])
    got = delaunay_2d_cdt([V(p) for p in points],edges,[],0,1e-5)
    flat = np.array([tuple(p) for p in got[0]])
    faces = [f for f in got[2] if inside(flat[list(f)].mean(0),rings[0]) and not any(inside(flat[list(f)].mean(0),h) for h in rings[1:1+len(holes)])]
    used = sorted({i for f in faces for i in f})
    back = {i:k for k,i in enumerate(used)}
    faces = [tuple(back[i] for i in f) for f in faces]
    flat = flat[used]
    return flat, [f if area(flat[list(f)])>0 else f[::-1] for f in faces]


def area(p):
    return ((p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1]).sum())/2


def inside(p, ring):
    a, b = ring, np.roll(ring,-1,0)
    over = (a[:,1]>p[1])!=(b[:,1]>p[1])
    with np.errstate(divide='ignore',invalid='ignore'):
        x = (b[:,0]-a[:,0])*(p[1]-a[:,1])/(b[:,1]-a[:,1])+a[:,0]
    return bool(np.sum(over&(p[0]<x))%2)


def catmull(t, n):
    """Weights (len(t), n) of a smooth curve through n points at t (0 to 1)."""
    t = np.clip(np.asarray(t,float),0,1)*(n-1)
    i = np.minimum(t.astype(int),max(n-2,0))
    u = t-i
    w = np.zeros((len(t),n))
    for k,c in zip((-1,0,1,2),(-.5*u+u*u-.5*u**3,1-2.5*u*u+1.5*u**3,.5*u+2*u*u-1.5*u**3,-.5*u*u+.5*u**3)):
        np.add.at(w,(np.arange(len(t)),np.clip(i+k,0,n-1)),c)
    return w


def drape(flat, grid):
    """Points (u, v in 0 to 1) laid smoothly on a grid of points (cords, points along a cord, 3): u goes across the cords, v down them."""
    grid = np.asarray(grid,float)
    return np.einsum('pi,pj,ijk->pk',catmull(flat[:,0],grid.shape[0]),catmull(flat[:,1],grid.shape[1]),grid)


def tube(path, radii, sides=8, flat=1., up=(0,0,1), steps=None, twist=0.):
    """A tapered tube along a path, closed at both ends; a radius of 0 is a point. flat: how thick it is against its width, along up. steps: how many rings, smoothed between the points.
    sides=3 or 4 gives a blade with an edge. radii: one for each point of the path, or a function of t (0 to 1)."""
    path = np.asarray(path,float)
    n = steps or len(path)
    t = np.linspace(0,1,n)
    r = np.array([radii(k) for k in t]) if callable(radii) else np.interp(t,np.linspace(0,1,len(radii)),radii)
    line = catmull(t,len(path))@path
    along = np.gradient(line,axis=0)
    along /= np.maximum(np.linalg.norm(along,axis=1,keepdims=True),1e-9)
    points, ref = [], np.asarray(up,float)
    for k in range(n):
        ref = ref-along[k]*(ref@along[k])
        if np.linalg.norm(ref)<1e-3:
            ref = np.cross(along[k],[1.,.3,.2])
        ref = ref/np.linalg.norm(ref)
        side = np.cross(along[k],ref)
        a = np.arange(sides)*2*np.pi/sides+twist*t[k]
        points.append(line[k]+max(r[k],1e-3)*(np.cos(a)[:,None]*side+np.sin(a)[:,None]*ref*flat))
    points = np.concatenate(points)
    faces = [(k*sides+j,k*sides+(j+1)%sides,(k+1)*sides+(j+1)%sides,(k+1)*sides+j) for k in range(n-1) for j in range(sides)]
    return points, faces+[tuple(range(sides-1,-1,-1)),tuple(range((n-1)*sides,n*sides))]


def plate(outline, thick, bulge=0., frame=None):
    """A chip or plate: an outline (u, v) with a raised middle and a flat back. frame: (origin, u axis, v axis, normal) to stand it in space."""
    ring = np.asarray(outline,float)
    if area(ring)<0:
        ring = ring[::-1]
    c, n = ring.mean(0), len(ring)
    points = np.concatenate([np.c_[ring,np.zeros(n)],np.c_[c+(ring-c)*.72,np.full(n,thick)],[[*c,thick+bulge]],np.c_[ring,np.full(n,-thick*.25)]])
    faces = [(k,(k+1)%n,n+(k+1)%n,n+k) for k in range(n)]+[(n+k,n+(k+1)%n,2*n) for k in range(n)]+[(2*n+1+k,2*n+1+(k+1)%n,(k+1)%n,k) for k in range(n)]+[tuple(range(3*n,2*n,-1))]
    if frame is not None:
        o, u, v, w = (np.asarray(a,float) for a in frame)
        points = o+points[:,:1]*u+points[:,1:2]*v+points[:,2:]*w
    return points, faces


def join(*pieces):
    """Several (points, faces) or (points, faces, paint) as one: (points, faces, paints)."""
    points, faces, paints, at = [], [], [], 0
    for piece in pieces:
        p, f = np.asarray(piece[0],float), piece[1]
        points.append(p)
        faces += [tuple(i+at for i in g) for g in f]
        paint = piece[2] if len(piece)>2 else None
        paints += list(paint) if isinstance(paint,(list,tuple)) else [paint]*len(f)
        at += len(p)
    return np.concatenate(points), faces, paints
