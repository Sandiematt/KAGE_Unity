"""Faceted solids for Rem's arms: plates with a ridge, finger bones with knuckles, sickle blades, cuffs and shards. Needs Blender for the ray that lays a vein on a surface.
Each solid is (points, faces, paints), closed, so that the ink runs round it; join() of corrupted_rem_cut.py puts several into one mesh."""
import numpy as np
from characters.corrupted_rem_cut import catmull, tube


def unit(v):
    v = np.asarray(v,float)
    return v/max(np.linalg.norm(v),1e-9)


def along(points, n):
    """n places evenly along a polyline, smoothed over its corners by nothing: the corners are wanted."""
    p = np.asarray(points,float)
    s = np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
    at = np.linspace(0,s[-1],n)
    return np.stack([np.interp(at,s,p[:,k]) for k in range(p.shape[1])],1)


def loft(rings, paints, ends=None, tip=False, ink=None):
    """Rings of equally many points, skinned and closed. paints: one name, one for each side of the ring, or a function (ring, side). tip: the last ring is one point, so that the ink ends sharp.
    ink: for each ring, how much of the strong contour it gets, 0 to 1."""
    rings = np.asarray(rings,float)
    m, k = rings.shape[:2]
    faces = [(i*k+j,i*k+(j+1)%k,(i+1)*k+(j+1)%k,(i+1)*k+j) for i in range(m-1) for j in range(k)]
    if callable(paints):
        used = [paints(i,j) for i in range(m-1) for j in range(k)]
    else:
        used = [paints if isinstance(paints,str) else paints[j] for i in range(m-1) for j in range(k)]
    cap = ends or used[0]
    points, ink = rings.reshape(-1,3), np.repeat(np.ones(m) if ink is None else np.asarray(ink,float),k)
    if tip:
        last = (m-1)*k
        points = np.concatenate([points[:last],rings[-1].mean(0)[None]])
        faces = faces[:(m-2)*k]+[((m-2)*k+j,(m-2)*k+(j+1)%k,last) for j in range(k)]
        return points, faces+[tuple(range(k-1,-1,-1))], used+[cap], ink[:last+1]
    return points, faces+[tuple(range(k-1,-1,-1)),tuple(range((m-1)*k,m*k))], used+[cap,cap], ink


def leaf(a, b, up, ridge, light, dark, rim=None, side='', lean=.64, thick=.3, edge=.2):
    """A plate between two traced edges (n,3), root to tip. It has a ridge down it: the strip along edge a is dark, the rest light. side: the edge ('a' or 'b') that catches a thin light."""
    a, b = np.array(a,float), np.array(b,float)
    n = len(a)
    s = np.linspace(0,1,n)[:,None]
    c = (a[0]+b[0])/2-up*.45                # the root goes narrow into what it grows from
    a[0], b[0] = c+(a[0]-c)*.55, c+(b[0]-c)*.55
    swell = np.sin(np.pi*np.clip(s*.88+.12,0,1))**.7
    mid = a*lean+b*(1-lean)
    wide = np.linalg.norm(b-a,axis=1,keepdims=True)
    k = np.clip(edge/np.maximum(wide,1e-3),0,.34)
    top = mid+up*ridge*swell
    ina, inb = a+(mid-a)*k*2+up*ridge*swell*k*2, b+(mid-b)*k*2+up*ridge*swell*k*2
    low = (a+b)/2-up*thick*swell
    rings = np.stack([a,ina,top,inb,b,low],1)
    strip = dict(a=0,b=3).get(side)
    def paint(i, j):
        if j==strip and rim and i>.30*n:
            return rim
        return (dark,dark,light,light,dark,dark)[j]
    return loft(rings,paint,dark,tip=True,ink=np.interp(s[:,0],[0,.5,1],[1,.85,.35]))


def frames(path, towards):
    """Tangent, ridge direction and width direction at each point of a path."""
    path = np.asarray(path,float)
    d = np.gradient(path,axis=0)
    d /= np.maximum(np.linalg.norm(d,axis=1,keepdims=True),1e-9)
    r = towards-d*(d@towards)[:,None]
    r /= np.maximum(np.linalg.norm(r,axis=1,keepdims=True),1e-9)
    return d, r, np.cross(d,r)


def spine(path, widths, towards, light, dark, outer, high=.62, low=.55, lean=-.22, tip=False, ink=None, glint=None, strip=.38):
    """A bone or a blade: four edges, a ridge that looks toward, two wide ones and a belly. widths: half widths. outer: the direction of the side that is light. lean: where the ridge stands, -1 to 1."""
    path, w = np.asarray(path,float), np.asarray(widths,float)[:,None]
    d, r, s = frames(path,np.asarray(towards,float))
    s = s*(np.sign((s@np.asarray(outer,float)).mean()) or 1.)
    rings = np.stack([path+r*w*high+s*w*lean,path+s*w,path-r*w*low,path-s*w],1)
    if glint:
        ridge = rings[:,0].copy()
        rings = np.stack([rings[:,0],rings[:,0]*(1-strip)+rings[:,1]*strip,rings[:,1],rings[:,2],rings[:,3]],1)
        return loft(rings,lambda i,j:(glint if i>0 else light,light,dark,dark,dark)[j],dark,tip,ink), ridge
    return loft(rings,(light,dark,dark,dark),dark,tip,ink), rings[:,0]


def bone(p, q, wp, wq, towards, light, dark, outer, **more):
    """A finger bone from knuckle p to knuckle q: a broad cornered head, a waist, and a foot that goes into the next head."""
    p, q = np.asarray(p,float), np.asarray(q,float)
    far = np.linalg.norm(q-p)
    d = (q-p)/far
    at = [-.42*wp,-.05*wp,.45*wp,far*.55,far-.35*wq,far+.28*wq]
    w = [.22*wp,1.14*wp,.90*wp,.68*(wp+wq)/2,.80*wq,.16*wq]
    return spine([p+d*t for t in at],w,towards,light,dark,outer,**more)


def blade(p, mid, tip, w, towards, light, dark, outer, n=10, **more):
    """A sickle from knuckle p through mid to its tip."""
    p, mid, tip = (np.asarray(x,float) for x in (p,mid,tip))
    c = 2*mid-(p+tip)/2
    s = np.r_[-.05,0.,.05,np.linspace(.18,1,n-3)][:,None]
    path = (1-s)**2*p+2*s*(1-s)*c+s*s*tip
    wide = w*np.array([.5,1.16,1.0,*(1-np.linspace(.18,1,n-3))**.86])
    return spine(path,np.maximum(wide,.004),towards,light,dark,outer,high=.6,low=.5,tip=True,ink=np.interp(s[:,0],[0,.45,1],[1,.85,.3]),**more)


def cuff(radius, height, band, arc=(0,360), n=18, depth=1., paints=('ring','ringlight','ring','ringdark'), jag=0.):
    """A chunky ring round z, or a piece of one: four faces with cut edges. Around the x and y axes."""
    whole = arc[1]-arc[0]>=360
    t = np.radians(np.linspace(arc[0],arc[1],n+(1 if not whole else 0),endpoint=not whole))
    h, c = height/2, min(band,height)*.28
    shape = np.array([(radius+band,-h+c),(radius+band,h-c),(radius+band-c,h),(radius,h),(radius,-h),(radius+band-c,-h)])
    rings = np.stack([np.stack([np.cos(a)*shape[:,0],np.sin(a)*shape[:,0]*depth,shape[:,1]],1) for a in t])
    by = (paints[0],paints[1],paints[2],paints[3],paints[3],paints[3])
    if whole:
        m, k = rings.shape[:2]
        faces = [(i*k+j,i*k+(j+1)%k,((i+1)%m)*k+(j+1)%k,((i+1)%m)*k+j) for i in range(m) for j in range(k)]
        return rings.reshape(-1,3), faces, [by[j] for i in range(m) for j in range(k)]
    if jag:
        rings[0,(1,2,3),:] += (rings[1,(1,2,3),:]-rings[0,(1,2,3),:])*jag
        rings[-1,(0,4,5),:] += (rings[-2,(0,4,5),:]-rings[-1,(0,4,5),:])*jag
    return loft(rings,by,paints[3])


def diamond(at, up, side, out, half, wide, paint):
    """A fleck of ink: a flat kite with eight faces."""
    at, up, side, out = (np.asarray(x,float) for x in (at,up,side,out))
    p = np.array([at+up*half,at+side*wide+up*half*.1,at-up*half,at-side*wide-up*half*.12,at+out*wide*.6,at-out*wide*.6])
    return p, [(0,1,4),(1,2,4),(2,3,4),(3,0,4),(1,0,5),(2,1,5),(3,2,5),(0,3,5)], [paint]*8


def turned(axis, degrees):
    """The matrix of a turn about an axis."""
    x, y, z = unit(axis)
    c, s = np.cos(np.radians(degrees)), np.sin(np.radians(degrees))
    k = np.array([[0,-z,y],[z,0,-x],[-y,x,0]])
    return np.eye(3)+s*k+(1-c)*k@k


class Surface:
    """The front of some solids, seen along a direction."""
    def __init__(self, *solids):
        from mathutils.bvhtree import BVHTree
        p, f, at = [], [], 0
        for points,faces,*_ in solids:
            p.append(np.asarray(points,float))
            f += [(g[0]+at,g[i]+at,g[i+1]+at) for g in faces for i in range(1,len(g)-1)]
            at += len(points)
        self.points, self.tris = np.concatenate(p), np.array(f)
        self.tree = BVHTree.FromPolygons([tuple(x) for x in self.points],f)

    def over(self, point, towards, far=12.):
        """Where a ray from far out falls on it, and on which triangle; or None."""
        from mathutils import Vector
        hit = self.tree.ray_cast(Vector(np.asarray(point)+np.asarray(towards)*far),Vector(-np.asarray(towards)))
        if hit[0] is None:
            return None
        face = np.array(hit[1])
        return np.array(hit[0]), hit[2], face*(1 if face@towards>0 else -1)

    def share(self, place, tri):
        """What the corners of a triangle weigh at a place on it."""
        a, b, c = self.points[self.tris[tri]]
        return np.linalg.lstsq(np.vstack([np.stack([a,b,c],1),np.ones(3)*30]),np.r_[place,30],rcond=None)[0]


def vein(path, widths, surface, towards, above=.06, step=.3, flat=.55, paint='vein'):
    """A vein lying on the surface: path in space (only its place across the view counts), widths (start, middle, end) in mm. Returns the solid, and for each of its points the triangle it lies on,
    the weights of that triangle's corners and how far off it is: so it stays on the surface however that bends."""
    path = np.asarray(path,float)
    n = max(4,int(np.linalg.norm(np.diff(path,axis=0),axis=1).sum()/step))
    line = along(path,n)
    side = np.cross(np.gradient(line,axis=0),towards)
    side /= np.maximum(np.linalg.norm(side,axis=1,keepdims=True),1e-9)
    w = np.interp(np.linspace(0,1,n),np.linspace(0,1,len(widths)),widths)/2
    high, known, on = np.zeros(n), np.zeros(n,bool), [None]*n
    for i,p in enumerate(line):
        found = [surface.over(p+side[i]*k,towards) for k in (0,-w[i],w[i])]
        high_ = [(f[0]-p)@towards for f in found if f is not None]
        if high_:
            high[i], known[i] = max(high_), True
            on[i] = next(f for f in found if f is not None)
    if not known.any():
        return None             # wholly beside the limb: there is nothing it could lie on
    first, last = np.nonzero(known)[0][[0,-1]]          # what hangs over the edge at either end is cut off
    if last-first<3:
        return None
    keep = slice(first,last+1)
    line, w, high, known, on = line[keep], w[keep], high[keep], known[keep], on[keep]
    n = len(line)
    at = np.arange(n)
    high = np.interp(at,at[known],high[known])
    near = [on[at[known][np.argmin(abs(at[known]-i))]] for i in at]
    def about(v, far, how):
        v = np.pad(v,(far,far),mode='edge')
        return how(np.lib.stride_tricks.sliding_window_view(v,2*far+1),axis=-1)
    high = np.maximum(high,about(about(high,2,np.max),3,np.mean))     # up before a step between two plates, never through it
    line = line+np.outer(high+above,towards)
    lean = np.array([f[2] for f in near])+np.asarray(towards)*.35      # it lies as the surface does
    lean = np.stack([about(lean[:,k],4,np.mean) for k in range(3)],1)
    d = np.gradient(line,axis=0)
    r = lean-d*((lean*d).sum(1)/np.maximum((d*d).sum(1),1e-9))[:,None]
    r /= np.maximum(np.linalg.norm(r,axis=1,keepdims=True),1e-9)
    s = np.cross(d/np.maximum(np.linalg.norm(d,axis=1,keepdims=True),1e-9),r)
    x = np.arange(6)*np.pi/3
    rings = line[:,None]+w[:,None,None]*(np.cos(x)[None,:,None]*s[:,None]+flat*np.sin(x)[None,:,None]*r[:,None])
    made = loft(rings,paint,ink=np.clip(w/.12,.15,1))
    tris = np.repeat(surface.tris[[f[1] for f in near]],6,0)
    share = np.repeat([surface.share(f[0],f[1]) for f in near],6,0)
    off = made[0]-np.repeat([f[0] for f in near],6,0)
    return made, (tris,share,off)
