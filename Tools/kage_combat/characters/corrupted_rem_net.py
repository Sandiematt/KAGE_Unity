"""A print on a net: how the legs and the coat of Corrupted Rem are laid. Plain numpy.

A print lies unrolled in its sheet, root at the top, the edge toward his front to the right. Its net has a rib every few mm: a place on the line of the leg or the panel, with an edge before it and one
behind it. To draw a pose the ribs are set where the leg or the chain is, and the print lies between them. corrupted_rem_prints.py unrolls the owner's picture with the very same net: in a painted
stance every pixel is where it was painted. Between two painted stances lie states, prints half way from one to the other ('leg near side|7'); the ribs themselves go over without a step.
"""
import numpy as np

HALF, REACH = 10., 1.3          # a print is 2*HALF mm wide from edge to edge in its sheet, and goes on a little beyond both


def unit(v):
    v = np.asarray(v,float)
    return v/max(1e-9,np.hypot(*v))


def across(way, facing=1):
    """To his front, seen along a way that goes down him."""
    return np.array((-way[1],way[0]))*facing


class Net:
    """steps: where each rib is down the unrolled print, mm. back, front: its two edges in the picture plane. near: how much nearer to us each rib is laid, mm."""
    def __init__(self, steps, back, front, near=None):
        self.s, self.b, self.f = np.asarray(steps,float), np.asarray(back,float), np.asarray(front,float)
        self.near = None if near is None else np.asarray(near,float)

    def along(self, v, s):
        """A smooth way through the ribs."""
        k, h = self.s, np.diff(self.s)[:,None]
        d = np.diff(v,axis=0)/h
        m = np.concatenate([d[:1],(d[:-1]*h[1:]+d[1:]*h[:-1])/(h[1:]+h[:-1]),d[-1:]])
        i = np.clip(np.searchsorted(k,s,side='right')-1,0,len(k)-2)
        g = h[i]
        t = (s-k[i])[:,None]/g
        # Beyond the last rib it goes on straight.
        u = np.clip(t,0,1)
        q = v[i]*(2*u**3-3*u**2+1)+m[i]*g*(u**3-2*u**2+u)+v[i+1]*(3*u**2-2*u**3)+m[i+1]*g*(u**3-u**2)
        return q+np.where(t>1,(t-1)*g*m[i+1],0)+np.where(t<0,t*g*m[i],0)

    def __call__(self, p, spot=None):
        x, s = p[:,0]/HALF, -p[:,1]
        b, f = self.along(self.b,s), self.along(self.f,s)
        q = (b+f)*.5+(f-b)*.5*x[:,None]
        return q if self.near is None else np.concatenate([q,np.interp(s,self.s,self.near)[:,None]],1)


def ribs(places, ways, wide, facing=1):
    """The edges of a net: wide is (behind, before) in mm for every rib."""
    n = np.stack([across(unit(w),facing) for w in ways])
    w = np.asarray(wide,float)
    return np.asarray(places)-n*w[:,:1], np.asarray(places)+n*w[:,1:]
