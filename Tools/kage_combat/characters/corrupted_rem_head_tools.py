"""The tools of Rem's head kit: locks of hair, decals that lie on a surface, strokes, and his skull as a shape one can ask. Needs Blender. Millimetres in his rest pose."""
import numpy as np
from mathutils import Vector as V
from mathutils.geometry import delaunay_2d_cdt
from characters.corrupted_rem_cut import catmull, sheet


def rounded(ring, sharp=38, parts=5, closed=True):
    """A drawn outline with its bends made round and its corners kept: points where it turns more than sharp degrees stay corners."""
    p = np.asarray(ring,float)
    if not closed:
        return catmull(np.linspace(0,1,parts*len(p)),len(p))@p
    a, b = unit(p-np.roll(p,1,0)), unit(np.roll(p,-1,0)-p)
    corner = np.degrees(np.arccos(np.clip((a*b).sum(1),-1,1)))>sharp
    at = np.flatnonzero(corner)
    if not len(at):
        at = np.array([0])
    out = []
    for i,j in zip(at,np.r_[at[1:],at[0]+len(p)]):
        run = p[np.arange(i,j+1)%len(p)]
        n = (len(run)-1)*parts if len(run)>2 else 1
        far = np.r_[0,np.cumsum(np.linalg.norm(np.diff(run,axis=0),axis=1))]
        run = catmull(np.linspace(0,1,n+1),len(run))@run
        out += list(run[:-1])
    return np.array(out)


def unit(v):
    v = np.asarray(v,float)
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)


def along(z, table):
    """Read a column of a table ((z, value), ...) at z, smoothly enough."""
    t = np.array(sorted(table))
    return np.interp(z,t[:,0],t[:,1])


# ---- hair -----------------------------------------------------------------------------------------------------------
def lock(path, out=None, thick=.5, shade=.0, start=.35, end=1., steps=64, half=6, side=(0,0,1), flip=False, grow=0., reach=1.5, drawn=(0,.25)):
    """One lock of hair: a blade with a belly, sharp at both edges and at its tip. Returns (points, faces, tone, ink).

    path   ((x, y, z, width), ...) from the root to the tip, in mm. A width of 0 is a point
    out    which way its broad side looks: one vector, or one for each point of the path
    thick  its belly against its width
    shade  how far the shade band reaches in from the lower edge where it is broadest: -1 nothing, 0 to the middle, 1 all of it. start, end: where along the lock it begins and ends (0 to 1)
    side   which way its upper edge looks, to know which edge is the lower one. flip: the shade lies along the other edge
    grow   mm of ink: the same lock that much wider, its tip reach times as far out, so that a contour stays as sharp as the lock
    drawn  where along it the thin line begins and where it has its full width; toward the tip it thins out again. ink has it by point, 0 to 1"""
    path = np.asarray(path,float)
    t = np.linspace(0,1,steps)
    w = catmull(t,len(path))
    line, wide = w@path[:,:3], np.maximum(np.interp(t,np.linspace(0,1,len(path)),path[:,3])*.35+(w@path[:,3])*.65,0)
    wide[-1] = path[-1,3]
    ahead = unit(np.gradient(line,axis=0))
    if grow:                    # as wide as the ink along its edges, less toward the tip, and drawn out to a point beyond it
        far = np.r_[0,np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))]
        beyond = np.linspace(0,1,13)[1:]*grow*reach
        line, ahead = np.concatenate([line,line[-1]+ahead[-1]*beyond[:,None]]), np.concatenate([ahead,np.repeat(ahead[-1:],12,0)])
        left = np.clip((far[-1]+grow*reach-np.r_[far,far[-1]+beyond])/(grow*reach*2.6),0,1)
        wide = np.r_[wide,np.zeros(12)]+2*grow*left**.75
        w = np.concatenate([w,np.repeat(w[-1:],12,0)])
        t, steps = np.r_[t,np.ones(12)], steps+12
    out = np.asarray(out if out is not None else (-.7,-.7,.1),float)
    n = np.tile(out,(steps,1)) if out.ndim==1 else w@out
    across = unit(np.cross(n,ahead))
    up = np.asarray(side,float)
    if (across@up).mean()<0:
        across = -across
    n = unit(np.cross(ahead,across))
    n *= np.sign((n*(np.tile(out,(steps,1)) if out.ndim==1 else w@out)).sum(1).mean()) or 1
    s = np.linspace(-1,1,2*half+1)
    ring = np.concatenate([np.c_[s,(1-s*s)*thick],np.c_[s[-2:0:-1],-(1-s[-2:0:-1]**2)*thick*.8]])
    k = len(ring)
    points = (line[:,None]+wide[:,None,None]/2*(ring[None,:,:1]*across[:,None]+ring[None,:,1:]*n[:,None])).reshape(-1,3)
    faces = [(i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j) for i in range(steps-1) for j in range(k)]+[tuple(range(k-1,-1,-1)),tuple(range((steps-1)*k,steps*k))]
    u = np.clip((t-start)/max(end-start,1e-6),0,1)
    edge = -1.15+(shade+1.15)*np.sin(np.pi*np.minimum(u/.62,1)/2)**1.5*(1-np.clip((u-.62)/.38,0,1)**3*.35)
    d = (ring[None,:,0]*(-1 if flip else 1)-edge[:,None])*4
    far = np.r_[0,np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))]
    ink = np.clip((t-drawn[0])/max(drawn[1]-drawn[0],1e-6),.02,1)*np.clip((far[-1]-far)/1.1,.02,1)
    return points, faces, np.clip(d,-1,1).reshape(-1), np.repeat(ink,k)


def gather(locks):
    """Many locks as one mesh: (points, faces, tone, ink)."""
    points, faces, tone, ink, at = [], [], [], [], 0
    for p,f,t,i in locks:
        points.append(p)
        tone.append(t)
        ink.append(i)
        faces += [tuple(c+at for c in g) for g in f]
        at += len(p)
    return np.concatenate(points), faces, np.concatenate(tone), np.concatenate(ink)


def pressed(piece, ink):
    """Lets the thin line of a part swell and thin out like a brush stroke. ink: 0 to 1 by point."""
    group = piece.ob.vertex_groups.new(name='ink')
    level = np.round(np.asarray(ink)*20).astype(int)
    for k in np.unique(level):
        group.add(np.flatnonzero(level==k).tolist(),k/20,'REPLACE')
    for m in piece.ob.modifiers:
        m.vertex_group = group.name


# ---- drawn on a surface ---------------------------------------------------------------------------------------------
def stroke(path, widths, rough=0., seed=1):
    """The outline of a line of changing width along a path (u, v): a slit, a vein, a crack. rough: how far its edges jump, mm."""
    path = np.asarray(path,float)
    w = np.interp(np.linspace(0,1,len(path)),np.linspace(0,1,len(widths)),widths)
    way = unit(np.gradient(path,axis=0))
    side = np.c_[-way[:,1],way[:,0]]
    jump = np.random.default_rng(seed).uniform(-rough,rough,(2,len(path)))
    left, right = path+side*(w/2+jump[0]*(w>0))[:,None], path-side*(w/2+jump[1]*(w>0))[:,None]
    ring = [left[0]] if w[0]==0 else [right[0],left[0]]
    ring += list(left[1:-1])
    ring += [left[-1]] if w[-1]==0 else [left[-1],right[-1]]
    return np.array(ring+list(right[-2:0:-1]))


def smooth(path, n):
    """A rounder line through these points, n of them, for an eye, a grin, a moon."""
    return catmull(np.linspace(0,1,n),len(path))@np.asarray(path,float)


def moon(centre, r, turn=5, mouth=.71, shift=.38, n=40):
    """A crescent: a disc with a smaller disc bitten out of it, its horns toward turn degrees."""
    a = np.radians(turn)
    c, bite = np.asarray(centre,float), np.array([np.cos(a),np.sin(a)])*r*shift
    q = r*mouth
    d = np.linalg.norm(bite)
    along_ = (r*r-q*q+d*d)/(2*d)
    half = np.arccos(np.clip(along_/r,-1,1))
    inner = np.arctan2(np.sin(half)*r,along_-d)
    big = [c+r*np.array([np.cos(a+t),np.sin(a+t)]) for t in np.linspace(half,2*np.pi-half,n)]
    small = [c+bite+q*np.array([np.cos(a-t),np.sin(a-t)]) for t in np.linspace(inner,2*np.pi-inner,n)]
    return np.array(big+small[1:-1])


def disc(centre, r, n=28, tall=1.):
    a = np.arange(n)*2*np.pi/n
    return np.asarray(centre,float)+np.c_[np.cos(a)*r,np.sin(a)*r*tall]


def within(points, ring):
    """Which of these points (n, 2) a closed line goes round."""
    p, a = np.asarray(points,float), np.asarray(ring,float)
    b = np.roll(a,-1,0)
    x, z = p[:,None,0], p[:,None,1]
    over = (a[:,1]>z)!=(b[:,1]>z)
    with np.errstate(divide='ignore',invalid='ignore'):
        at = (b[:,0]-a[:,0])*(z-a[:,1])/(b[:,1]-a[:,1])+a[:,0]
    return (over&(x<at)).sum(1)%2==1


def decal(outline, depth, lift=.1, holes=(), step=.3):
    """A flat shape (x, z) laid on a surface seen from ahead: depth(x, z) gives its y. lift: mm before it; the camera tells .06 mm apart and no less, so layers want .14 between them."""
    flat, faces = sheet(outline,holes,step)
    return np.c_[flat[:,0],depth(flat[:,0],flat[:,1])-lift,flat[:,1]], faces


# ---- cloth ----------------------------------------------------------------------------------------------------------
def swollen(ring, by, limit=3.2):
    """An outline grown by that many mm, its corners kept pointed: the ink round torn cloth."""
    p = np.asarray(ring,float)
    if ((p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1]).sum())<0:
        p = p[::-1]
    a, b = unit(p-np.roll(p,1,0)), unit(np.roll(p,-1,0)-p)
    na, nb = np.c_[a[:,1],-a[:,0]], np.c_[b[:,1],-b[:,0]]
    m = unit(na+nb+1e-9)
    outward = a[:,0]*b[:,1]-a[:,1]*b[:,0]>0
    return p+m*(by*np.where(outward,1/np.maximum((m*na).sum(1),1/limit),1))[:,None]


def filled(outline, holes, step):
    """Like corrupted_rem_cut.sheet, for a grown outline that may cross itself in a notch: whatever it goes round is filled."""
    points, edges = [], []
    for r in (np.asarray(outline,float),*holes):
        at = len(points)
        for p,q in zip(r,np.roll(r,-1,0)):
            n = max(1,int(np.ceil(np.linalg.norm(q-p)/step)))
            points += [p+(q-p)*k/n for k in range(n)]
        edges += [(k,k+1) for k in range(at,len(points)-1)]+[(len(points)-1,at)]
    ring = np.array(points)
    low, high = ring.min(0), ring.max(0)
    grid = np.stack(np.meshgrid(np.arange(low[0],high[0],step),np.arange(low[1],high[1],step)),-1).reshape(-1,2)
    near = np.array([((ring-g)**2).sum(1).min() for g in grid])
    got = delaunay_2d_cdt([V(p) for p in points+list(grid[near>(step*.5)**2])],edges,[],0,1e-5)
    flat = np.array([tuple(p) for p in got[0]])
    faces = np.array([f for f in got[2] if len(f)==3])
    middle = flat[faces].mean(1)
    def turns(r):
        p, q = r[None]-middle[:,None], np.roll(r,-1,0)[None]-middle[:,None]
        return np.abs(np.arctan2(p[...,0]*q[...,1]-p[...,1]*q[...,0],(p*q).sum(-1)).sum(1))>3
    keep = turns(np.asarray(outline,float))
    for h in holes:
        keep &= ~turns(np.asarray(h,float))
    used, back = np.unique(faces[keep],return_inverse=True)
    return flat[used], [tuple(f) for f in back.reshape(-1,3).tolist()]


class Ribbon:
    """A drawn streamer on one cord. outline, middle, holes: in the plane of the picture, mm. It lies exactly as it is drawn when the cord hangs where its middle line is."""
    def __init__(self, outline, middle, holes=(), points=9, step=.3):
        fine = catmull(np.linspace(0,1,300),len(middle))@np.asarray(middle,float)
        far = np.r_[0,np.cumsum(np.linalg.norm(np.diff(fine,axis=0),axis=1))]
        self.long = far[-1]
        self.middle = np.stack([np.interp(np.linspace(0,far[-1],300),far,fine[:,k]) for k in (0,1)],1)
        self.way = unit(np.gradient(self.middle,axis=0))
        self.cord = self.middle[np.linspace(0,299,points).astype(int)]
        self.outline, self.holes, self.step = rounded(outline), [np.asarray(h,float) for h in holes], step

    def cut(self, grow=0.):
        flat, faces = (filled if grow else sheet)(swollen(self.outline,grow) if grow else self.outline,[h.mean(0)+(h-h.mean(0))*(.95 if grow else 1.3) for h in self.holes],self.step)
        gap = flat[:,None]-self.middle[None]
        k = np.linalg.norm(gap,axis=2).argmin(1)
        side = np.c_[-self.way[k,1],self.way[k,0]]
        g = gap[np.arange(len(flat)),k]
        return np.c_[(g*side).sum(1),k/299+(g*self.way[k]).sum(1)/self.long], faces

    @staticmethod
    def laid(uv, cord, out):
        """uv: mm across and the share of the way along. cord: its points now. out: where its broad side looks."""
        cord = np.asarray(cord,float)
        t = np.linspace(0,1,200)
        line = catmull(t,len(cord))@cord
        far = np.r_[0,np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))]
        way = unit(np.gradient(line,axis=0))
        v = np.clip(uv[:,1],0,1)*far[-1]
        at = np.stack([np.interp(v,far,line[:,k]) for k in range(3)],1)
        ahead = unit(np.stack([np.interp(v,far,way[:,k]) for k in range(3)],1))
        side = unit(np.cross(np.asarray(out,float),ahead))
        return at+side*uv[:,:1]+ahead*((uv[:,1]-np.clip(uv[:,1],0,1))*far[-1])[:,None]
