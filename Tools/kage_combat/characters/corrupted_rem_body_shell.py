"""Tools of corrupted_rem_body_make.py: a shell (rings of points round an axis, unrolled flat) and the brush that paints on it in millimetres. Plain Python with cv2, never in Blender.

A shell is unrolled: across it goes the way round, a in degrees (0 ahead of him, 90 the outer side, 180 behind, -90 the inner side), and down it goes v, 0 at the first ring and 1 at the last.
"""
import cv2
import numpy as np

PX = 42                 # pixels to a millimetre of his skin
EDGE = 10               # pixels of bleed round every piece of the picture


def unit(a):
    return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-9)


def smooth(x, lo, hi):
    t = np.clip((np.asarray(x,float)-lo)/(hi-lo),0,1)
    return t*t*(3-2*t)


class Shell:
    """points (rings, columns, 3), closed round and capped at both ends. a: degrees of each column, rising. v: 0 to 1 of each ring."""
    def __init__(self, name, points, a, v=None, soft=None, weights=None, caps=(True,True), mirror=False, line=None, outer=None, tone=None, skin='body'):
        self.name, self.p, self.a = name, np.asarray(points,float), np.asarray(a,float)
        rows, cols = self.p.shape[:2]
        loop = np.concatenate([self.p,self.p[:,:1]],1)
        self.girth = np.linalg.norm(np.diff(loop,axis=1),axis=2).sum(1)                       # mm round each ring
        down = np.linalg.norm(np.diff(self.p,axis=0),axis=2).mean(1)
        self.tall = down.sum()
        self.v = np.r_[0,np.cumsum(down)]/self.tall if v is None else np.asarray(v,float)
        self.soft, self.weights, self.caps, self.mirror, self.line, self.outer, self.tone, self.skin = soft, weights, caps, mirror, line, outer, tone, skin
        self.w, self.h = int(round(self.girth.max()*PX)), int(round(self.tall*PX))
        self.ids = np.zeros((self.h,self.w),np.uint8)
        self.corner = (0,0)

    # ---- the brush ---------------------------------------------------------------------------------------------------
    def px(self, points):
        """(a, v) to pixels."""
        q = np.asarray(points,float)
        return np.c_[(q[:,0]-self.a[0])/360*self.w,q[:,1]*self.h]

    def fill(self, paint, points=None):
        """A flat shape: a list of (a, v)."""
        if points is None:
            self.ids[:] = paint
            return self
        q = self.px(fine(points))
        for turn in (-1,0,1):
            cv2.fillPoly(self.ids,[np.round((q+[turn*self.w,0])*16).astype(np.int32)],int(paint),cv2.LINE_8,4)
        return self

    def stroke(self, paint, points, wide, ends=(.15,.15), swell=0., round_=True):
        """A pen line through (a, v): wide mm at its thickest, tapering to ends (a share of it) at both ends. swell moves the thickest place (-1 start to 1 end)."""
        q = np.asarray(points,float)
        q = spline(q) if round_ and len(q)>2 else fine(q)
        g = np.interp(q[:,1],self.v,self.girth)
        mm = np.c_[q[:,0]/360*g,q[:,1]*self.tall]
        t = np.r_[0,np.cumsum(np.linalg.norm(np.diff(mm,axis=0),axis=1))]
        t /= max(t[-1],1e-9)
        mid = .5+swell*.4
        body = np.where(t<mid,np.sin(t/mid*np.pi/2),np.sin((1-t)/(1-mid)*np.pi/2))**.6
        half = wide/2*(np.where(t<mid,ends[0],ends[1])*(1-body)+body)
        # across the line in mm, then back to (a, v)
        along = np.gradient(q,axis=0)
        along = unit(np.c_[along[:,0]/360*g,along[:,1]*self.tall])
        side = np.c_[-along[:,1],along[:,0]]*half[:,None]
        off = np.c_[side[:,0]/g*360,side[:,1]/self.tall]
        ring = np.concatenate([q+off,(q-off)[::-1]])
        p = self.px(ring)
        for turn in (-1,0,1):
            cv2.fillPoly(self.ids,[np.round((p+[turn*self.w,0])*16).astype(np.int32)],int(paint),cv2.LINE_8,4)
        return self

    # ---- what is written down ----------------------------------------------------------------------------------------
    def mesh(self, size):
        """points, faces (quads as 4 indices, triangles with the last one -1), uv by corner."""
        rows, cols = self.p.shape[:2]
        points = [self.p.reshape(-1,3)]
        x0, y0 = self.corner
        across = np.r_[self.a,self.a[0]+360]
        U = (x0+(across-self.a[0])/360*self.w)/size
        V = 1-(y0+self.v*self.h)/size
        faces, uv = [], []
        for r in range(rows-1):
            for c in range(cols):
                d = (c+1)%cols
                faces.append((r*cols+c,(r+1)*cols+c,(r+1)*cols+d,r*cols+d))
                uv.append(((U[c],V[r]),(U[c],V[r+1]),(U[c+1],V[r+1]),(U[c+1],V[r])))
        at = rows*cols
        for end,(cap,r) in enumerate(zip(self.caps,(0,rows-1))):
            if not cap:
                continue
            points.append(self.p[r].mean(0)[None])
            for c in range(cols):
                d = (c+1)%cols
                m = (U[c]+U[c+1])/2
                if end==0:
                    faces.append((at,r*cols+c,r*cols+d,-1))
                    uv.append(((m,V[r]),(U[c],V[r]),(U[c+1],V[r]),(0,0)))
                else:
                    faces.append((at,r*cols+d,r*cols+c,-1))
                    uv.append(((m,V[r]),(U[c+1],V[r]),(U[c],V[r]),(0,0)))
            at += 1
        return np.concatenate(points), np.array(faces), np.array(uv)

    def by_point(self, grid):
        """A value of the grid (rings, columns, k) for every point, the middles of the caps too."""
        k = grid.shape[-1]
        out = [grid.reshape(-1,k)]
        for cap,r in zip(self.caps,(0,-1)):
            if cap:
                out.append(grid[r].mean(0)[None])
        return np.concatenate(out)


def fine(points, step=3.):
    """A closed shape or an open line with points every step degrees, so that it bends with the shell."""
    q = np.asarray(points,float)
    out = []
    for a,b in zip(q[:-1],q[1:]):
        n = max(1,int(np.ceil(max(abs(b[0]-a[0])/step,abs(b[1]-a[1])/.03))))
        out += [a+(b-a)*k/n for k in range(n)]
    return np.array(out+[q[-1]])


def spline(q, n=10):
    """A smooth line through the points."""
    p = np.concatenate([2*q[:1]-q[1:2],q,2*q[-1:]-q[-2:-1]])
    out = []
    for k in range(1,len(p)-2):
        for u in np.linspace(0,1,n,endpoint=False):
            out.append(.5*(2*p[k]+(p[k+1]-p[k-1])*u+(2*p[k-1]-5*p[k]+4*p[k+1]-p[k+2])*u*u+(3*p[k]-p[k-1]-3*p[k+1]+p[k+2])*u**3))
    return np.array(out+[q[-1]])


def pack(shells, size):
    """Place the unrolled shells in one square picture, the tall ones first."""
    x = y = tall = 0
    for s in sorted(shells,key=lambda s:-s.h):
        w, h = s.w+2*EDGE, s.h+2*EDGE
        if x+w>size:
            x, y, tall = 0, y+tall, 0
        s.corner = (x+EDGE,y+EDGE)
        x, tall = x+w, max(tall,h)
        assert y+h<=size, f'{s.name}: the picture is full ({y+h})'
    return y+tall


def atlas(shells, size):
    """All the unrolled shells in one picture of paint numbers, their colours carried over every edge."""
    out = np.zeros((size,size),np.uint8)
    for s in shells:
        im = np.concatenate([s.ids[:,-EDGE:],s.ids,s.ids[:,:EDGE]],1)
        im = np.concatenate([np.repeat(im[:1],EDGE,0),im,np.repeat(im[-1:],EDGE,0)],0)
        x, y = s.corner[0]-EDGE, s.corner[1]-EDGE
        out[y:y+im.shape[0],x:x+im.shape[1]] = im
    return out


def table(rows):
    """Rows (z, value, value ...) as a function of z: straight between them."""
    t = np.array(sorted(map(tuple,rows)),float)
    return lambda z: np.stack([np.interp(z,t[:,0],t[:,k]) for k in range(1,t.shape[1])],-1)


def round_table(rows):
    """The same, smooth between them (no overshoot). One value a row comes back plain."""
    from scipy.interpolate import PchipInterpolator
    t = np.array(sorted(map(tuple,rows)),float)
    f = PchipInterpolator(t[:,0],t[:,1:])
    return lambda z: f(np.clip(z,t[0,0],t[-1,0])) if t.shape[1]>2 else f(np.clip(z,t[0,0],t[-1,0]))[...,0]


def grid_normals(p):
    """Normals of a shell's points, outward."""
    d = np.roll(p,-1,1)-np.roll(p,1,1)
    v = np.gradient(p,axis=0)
    return unit(np.cross(v,d))
