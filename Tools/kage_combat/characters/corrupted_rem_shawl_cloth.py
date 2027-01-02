"""Cut cloth for Rem's shawl: a flat sheet with torn edges, holes and painted shapes cut into the mesh itself, so that every border is one clean line from any side. Needs Blender.

Shade is drawn here, not lit: a fold is a wedge with its own flat paint, as in his pictures."""
import numpy as np
from mathutils import Vector as V
from mathutils.geometry import delaunay_2d_cdt
from characters.corrupted_rem_cut import area, catmull
from characters.corrupted_rem_ink import INNER, OUTER, normals


def within(p, ring):
    """Which of the points lie in the ring."""
    a, b = np.asarray(ring,float), np.roll(np.asarray(ring,float),-1,0)
    out = np.zeros(len(p),bool)
    for (ax,ay),(bx,by) in zip(a,b):
        if ay!=by:
            over = (ay>p[:,1])!=(by>p[:,1])
            out ^= over&(p[:,0]<(bx-ax)*(p[:,1]-ay)/(by-ay)+ax)
    return out


def cut(outline, holes=(), patches=(), step=1., paint='linen'):
    """A flat piece filled with points step apart. patches: (paint, ring) in the order they are laid on, they may reach over the edge. Returns (points (n,2), triangles, paint of each)."""
    rings = [np.asarray(r,float) for r in (outline,*holes,*(r for _,r in patches))]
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
    far = np.array([np.sqrt(((g-ring)**2).sum(1).min()) for g in grid])
    points += list(grid[far>step*.5])
    got = delaunay_2d_cdt([V(p) for p in points],edges,[],0,1e-5)
    flat, faces = np.array([tuple(p) for p in got[0]]), np.array([f for f in got[2] if len(f)==3])
    mid = flat[faces].mean(1)
    keep = within(mid,rings[0])
    for h in rings[1:1+len(holes)]:
        keep &= ~within(mid,h)
    size = np.array([area(flat[f]) for f in faces])
    keep &= abs(size)>1e-7
    faces = np.where((size<0)[:,None],faces[:,::-1],faces)[keep]
    paints = np.full(len(faces),paint,object)
    for name,r in patches:
        paints[within(mid[keep],r)] = name
    used, back = np.unique(faces,return_inverse=True)
    return flat[used], back.reshape(-1,3), list(paints)


def tips(ring, flat, sharp=62., reach=2.6, least=.1):
    """How thick the ink may be at each point (0 to 1), so that it runs out with the cloth where the edge ends in a point, as a brush does it."""
    p = np.asarray(ring,float)
    a, b = np.roll(p,1,0)-p, np.roll(p,-1,0)-p
    if area(p)<0:
        a, b = b, a
    turn = np.degrees(np.arctan2(b[:,0]*a[:,1]-b[:,1]*a[:,0],(a*b).sum(1)))%360       # the angle inside the cloth
    ends = p[turn<sharp]
    if not len(ends):
        return np.ones(len(flat))
    far = np.sqrt(((flat[:,None]-ends[None])**2).sum(-1)).min(1)
    return np.clip(least+(1-least)*far/reach,0,1)


class Cloth:
    """A cut sheet as a thin closed piece with a paint of its own on the far side. lay(points) puts its middle where the points are. thin: how thick its ink is at each point (see tips)."""
    def __init__(self, rem, name, flat, faces, paints, lining='tatter', thick=.3, bind=None, points=None, line=INNER, outer=OUTER, layer=None, thin=None):
        self.flat, self.faces, self.half, n = flat, faces, thick/2, len(flat)
        open_ = {}
        for k,f in enumerate(faces):
            for a,b in zip(f,np.roll(f,-1)):
                if (b,a) in open_:
                    del open_[(b,a)]
                else:
                    open_[(a,b)] = k
        under = lining if isinstance(lining,list) else [lining]*len(faces) if isinstance(lining,str) else [lining(p) for p in paints]
        solid = [tuple(f) for f in faces]+[tuple(i+n for i in f[::-1]) for f in faces]+[(b,a,a+n,b+n) for a,b in open_]
        if points is None:
            start = np.concatenate([np.c_[flat,np.full(n,self.half)],np.c_[flat,np.full(n,-self.half)]])
        else:
            start = self.solid(points)
        self.piece = rem.part(name,start,solid,list(paints)+under+[paints[k] for k in open_.values()],None if bind is None else np.concatenate([bind,bind]),line=line,outer=outer,layer=layer,smooth=40)
        if thin is not None:
            self.taper(np.concatenate([thin,thin]))

    def taper(self, share):
        ob, twin = self.piece.ob, self.piece.twin
        group = ob.vertex_groups.new(name='ink')
        for level in np.unique(np.round(share*20)):
            group.add([int(i) for i in np.nonzero(np.round(share*20)==level)[0]],float(level/20),'REPLACE')
        for made in (ob,twin):
            for m in made.modifiers if made else ():
                if m.type=='SOLIDIFY':
                    m.vertex_group, m.thickness_vertex_group = group.name, 0.

    def solid(self, points):
        n = normals(points,self.faces)
        return np.concatenate([points+n*self.half,points-n*self.half])

    def lay(self, points):
        self.piece.lay(self.solid(points))


def over(flat, grid, size):
    """Points of a flat sheet (0 to size) laid on a grid of points (cords, points along a cord, 3)."""
    grid = np.asarray(grid,float)
    return np.einsum('pi,pj,ijk->pk',catmull(flat[:,0]/size[0],grid.shape[0]),catmull(flat[:,1]/size[1],grid.shape[1]),grid)


def curve(keys, t):
    """Smooth values at t from rows (t, value, value ...), t rising."""
    keys = np.asarray(keys,float)
    t = np.atleast_1d(np.asarray(t,float))
    x, y = keys[:,0], keys[:,1:]
    slope = np.gradient(y,x,axis=0) if len(x)>2 else np.repeat((y[1:]-y[:-1])/(x[1]-x[0]),2,0)
    i = np.clip(np.searchsorted(x,t,side='right')-1,0,len(x)-2)
    h = (x[i+1]-x[i])[:,None]
    s = np.clip((t-x[i])[:,None]/h,0,1)
    return (2*s**3-3*s**2+1)*y[i]+(s**3-2*s**2+s)*h*slope[i]+(3*s**2-2*s**3)*y[i+1]+(s**3-s**2)*h*slope[i+1]
