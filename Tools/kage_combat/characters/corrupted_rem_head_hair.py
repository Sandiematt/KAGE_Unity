"""The hair of Rem's three phases: every lock traced from his pictures. Needs Blender.

A lock is a path of (x, y, z, width). x and z are read off the front picture on a millimetre grid, y off the side picture at the same height: his hair sweeps to his right and back alike, so front,
side and back show one and the same drawing, as on his sheet. SHIFT brings the middle of the pictured face to the middle of the skeleton.
"""
import numpy as np
from characters.corrupted_rem_head_tools import gather, lock, unit

SHIFT = -.4
SKULL = np.array([0,-.2,79.6]), np.array([3.25,5.0,3.9])        # middle and half sizes of what the locks must stay clear of
FRONT, BACK = np.array([-.68,-.72,.12]), np.array([.62,.78,.1])


def clear(p, by=.35):
    """Push a point that lies in his skull out to just over it. by=None leaves it."""
    p = np.array(p,float)
    if by is None:
        return p
    q = (p[:3]-SKULL[0])/SKULL[1]
    far, most = np.linalg.norm(q), 1+by/4
    if far<most:
        p[:3] = SKULL[0]+q*(most/max(far,1e-6))*SKULL[1]
    return p


def laid(path, plane=FRONT, flat=.5, by=.35, push=0., toward=None, **how):
    """A lock that lies on his head where it is near it and stands free beyond. flat: 1 looks to one side all along, 0 follows the skull.
    push: mm toward whoever looks at that side. Neighbours need .3 or more between them, or they cut through one another in a ragged line."""
    path = np.array([clear(p,by if k else None) for k,p in enumerate(np.asarray(path,float))])
    path[1:,:3] += unit(plane if toward is None else toward)*push
    q = (path[:,:3]-SKULL[0])/SKULL[1]
    near = np.clip(1.9-np.linalg.norm(q,axis=1),0,1)*(1-flat)
    out = unit(unit(q/SKULL[1])*near[:,None]+np.asarray(plane)*(1-near[:,None]))
    return lock(path,out=out,**how)


class Locks:
    """The locks of one phase: ivory, black, and the black gaps between them, which are locks of plain ink."""
    def __init__(self, dx=SHIFT):
        self.dx, self.ivory, self.black, self.gaps = dx, [], [], []

    def f(self, path, to='ivory', **how):
        getattr(self,to).append(([(p[0]+self.dx,*p[1:]) for p in path],how))

    def b(self, path, to='ivory', **how):
        getattr(self,to).append((path,dict(plane=BACK,flat=.25)|how))

    def made(self, which, grow=0.):
        return gather([laid(path,grow=grow*how.get('ink',1),**{k:v for k,v in how.items() if k!='ink'}) for path,how in getattr(self,which)])


def phase1():
    k = Locks()
    f, b = k.f, k.b
    # the crown, from the top spike down: each tip of the picture is one of these, each a little nearer to us than the one above it
    f([(1.2,-4.1,82.0,.1),(1.95,-4.0,83.3,1.3),(2.1,-3.8,84.4,1.7),(1.85,-3.3,85.4,1.75),(1.2,-2.4,86.3,1.45),(.3,-1.1,87.0,.85),(-.8,.3,87.45,0)],flat=1,push=.45,shade=-.35,start=.1,side=(1,0,.4))
    f([(1.15,-4.1,82.0,.1),(1.05,-3.4,83.6,1.4),(.35,-1.9,84.9,1.8),(-1.2,.6,85.75,1.75),(-2.8,3.0,86.15,1.4),(-4.2,4.9,86.35,.8),(-5.5,6.3,86.45,0)],flat=1,push=-.3,shade=-.2,start=.45)
    f([(1.1,-3.9,82.0,.1),(.6,-2.6,83.6,1.2),(-.4,-.8,84.6,1.7),(-1.8,1.7,84.95,1.7),(-3.4,4.0,84.7,1.5),(-5.0,5.9,84.2,1.3),(-6.3,7.2,84.5,.85),(-7.3,8.1,85.6,0)],flat=.95,push=.15,shade=.0,start=.5,drawn=(.5,.75))
    f([(1.1,-4.5,82.0,.1),(.2,-3.5,83.0,.9),(-1.4,-.9,83.75,1.5),(-3.2,2.0,83.5,1.9),(-5.0,4.5,82.9,2.1),(-6.5,6.6,82.15,2.1),(-7.9,8.4,82.4,1.4),(-8.7,9.4,83.0,.7),(-9.15,10.1,83.7,0)],flat=.85,push=.75,shade=.05,start=.45,drawn=(.25,.6))
    f([(.9,-4.6,82.1,.1),(-.5,-3.8,82.85,.9),(-2.3,-1.3,82.45,1.6),(-4.0,1.9,81.6,2.1),(-5.4,4.7,80.65,1.9),(-6.8,7.0,80.05,1.25),(-7.8,8.5,80.1,.6),(-8.55,9.4,80.65,0)],flat=.75,push=1.3,shade=.05,start=.5,drawn=(.3,.65))
    f([(-3.9,1.6,81.0,1.2),(-4.8,3.8,80.0,1.4),(-5.9,5.6,79.25,.8),(-6.95,7.0,78.85,0)],flat=.6,push=.7,shade=.35,start=0)
    f([(-2.6,.2,82.3,.6),(-3.3,2.0,81.4,1.4),(-3.7,3.3,80.5,1.0),(-3.9,4.4,79.5,0)],flat=.1,push=.2,shade=-.1,start=.3)
    f([(.55,-3.2,83.35,0),(-.1,-2.1,83.95,.55),(-1.4,.2,84.5,.9),(-2.8,2.4,84.4,.65),(-4.1,4.0,83.85,0)],'gaps',flat=.95,push=.55)
    f([(-.3,-3.2,83.1,0),(-1.3,-1.6,83.2,.6),(-2.5,.4,82.95,.8),(-3.6,2.3,82.5,.55),(-4.9,4.0,81.9,0)],'gaps',flat=.85,push=1.1)
    # the bangs over the band: one broad tuft with two tips
    f([(1.0,-3.6,82.1,.1),(-.4,-3.9,82.85,1.0),(-1.8,-2.5,82.4,1.8),(-3.0,-1.4,81.6,1.75),(-3.8,-.8,80.9,1.1),(-4.3,-.4,80.25,0)],flat=.2,by=.95,push=.3,shade=.0,start=.45,drawn=(.1,.5))
    f([(1.1,-3.7,81.9,.1),(.1,-4.3,82.4,.85),(-1.3,-3.6,82.0,1.45),(-2.4,-2.5,80.9,1.4),(-2.95,-1.8,79.8,.95),(-3.3,-1.1,78.75,0)],flat=.2,by=1.05,push=.6,shade=-.3,start=.5,drawn=(.45,.7))
    f([(1.15,-4.6,81.6,.05),(1.2,-4.5,82.4,.95),(1.1,-3.6,83.5,1.4),(1.0,-2.3,84.8,0)],flat=1,push=.75,thick=.3,shade=-1,drawn=(2,3))
    # the small spike and the ivory lock over the black one, on his left
    f([(2.0,-4.3,82.5,.5),(3.0,-4.8,83.15,1.0),(3.65,-5.1,84.1,.65),(3.85,-5.3,85.2,0)],flat=1,shade=-.3,start=.2,side=(-1,0,.3))
    f([(1.3,-4.5,82.05,.1),(2.5,-5.3,82.75,.95),(3.8,-6.4,82.25,1.05),(5.0,-7.5,81.0,.95),(6.0,-8.2,79.7,.55),(6.6,-8.6,78.7,0)],flat=1,push=.9,shade=-.4,start=.3,side=(1,0,1))
    ears(f)
    # the black forelock
    f([(1.8,-4.4,82.1,.2),(3.2,-5.6,81.7,1.5),(4.9,-7.1,80.5,1.6),(6.2,-8.2,79.0,1.0),(6.8,-8.6,77.8,.5),(6.9,-8.6,76.7,0)],'black',flat=1,shade=-.2,start=.1,side=(1,0,1))
    f([(2.0,-4.3,82.1,.3),(3.5,-5.8,81.0,2.1),(4.75,-6.9,79.3,2.2),(5.2,-7.2,77.6,1.9),(5.15,-7.1,76.1,1.4),(4.75,-6.7,74.5,.75),(4.0,-6.0,73.1,0)],'black',flat=1,push=.25,shade=-.1,start=0,side=(1,0,.2))
    f([(3.0,-5.0,80.3,1.2),(3.6,-5.9,78.3,.95),(3.9,-6.1,76.8,.55),(3.7,-5.8,75.1,0)],'black',flat=1,push=-.3,shade=1.2,start=-1,side=(1,0,0))
    behind(b)
    return k


def ears(f, low=0.):
    """Under the band by his right ear: one ruffled mass, three broad locks that fan out from one place before the ear, backward and down to the nape. They part only toward their tips: single short
    tufts here look like teeth over the black face from the fighting camera. The cheek before them stays clear."""
    f([(-2.4,1.0,78.0,.1),(-3.5,2.1,77.4,1.8),(-4.3,3.5,76.95,1.8),(-4.9,4.7,76.4,1.0),(-5.5,5.7,75.8+low,0)],flat=.15,by=.2,push=.0,shade=-.15,start=.45,drawn=(.45,.75))
    f([(-2.4,.2,78.0,.1),(-3.45,1.0,77.3,1.8),(-3.9,1.9,76.65,1.6),(-4.1,2.5,76.0,.9),(-4.3,3.2,75.2+low,0)],flat=.15,by=.2,push=.35,shade=-.1,start=.45,drawn=(.5,.8))
    f([(-2.4,-.8,78.2,.1),(-3.35,-.1,77.4,1.7),(-3.6,.5,76.7,1.3),(-3.7,.95,76.1,.7),(-3.8,1.5,75.4+low,0)],flat=.15,by=.2,push=.7,shade=-.1,start=.4,drawn=(.45,.75))


def behind(b):
    """The back of his head: a star at his crown, and the tufts that sweep from it over the band, toward his right."""
    b([(1.8,-.8,83.6,.2),(.2,2.2,83.9,1.9),(-1.9,4.4,82.6,2.5),(-3.8,5.7,81.2,2.0),(-5.2,6.7,80.0,0)],push=-.2,shade=-.1,start=.4)
    b([(2.2,-.6,83.4,.2),(1.5,2.6,82.9,2.0),(.2,4.5,81.5,2.4),(-1.4,5.3,80.3,1.5),(-2.8,5.5,79.4,0)],by=.55,push=.35,shade=-.1,start=.4,drawn=(.3,.65))
    b([(2.4,-.6,83.3,.2),(2.5,2.4,82.5,1.8),(2.1,4.3,81.2,2.1),(1.3,5.1,80.0,1.3),(.1,5.4,79.0,0)],by=.5,push=.8,shade=-.1,start=.4,side=(0,0,1),drawn=(.3,.65))
    b([(2.5,-.7,83.2,.2),(3.1,1.7,82.3,1.7),(3.2,3.5,81.1,1.9),(3.0,4.5,80.1,1.1),(2.6,5.0,79.2,0)],by=.45,push=.4,shade=-.1,start=.4,side=(1,0,.3),drawn=(.3,.65))
    b([(2.2,-1.6,83.1,.2),(3.3,-.1,82.2,1.8),(3.7,1.4,80.9,1.7),(3.7,2.8,79.3,0)],by=.45,push=.0,shade=-.1,start=.4,side=(0,-1,.3),drawn=(.3,.6))
    b([(2.0,-2.6,83.0,.2),(3.2,-1.9,82.0,1.8),(3.7,-.7,80.7,1.7),(3.8,.5,79.2,0)],by=.45,push=-.4,shade=-.1,start=.4,side=(0,-1,.3),drawn=(.3,.6))
    b([(.6,1.6,84.2,0),(-.8,3.0,84.2,.55),(-2.4,4.2,83.5,.55),(-4.3,5.2,82.1,0)],'gaps',by=.8,push=.45)


# Under the band at his nape the hair is one piece with a torn edge, never single tufts: from behind those look like teeth. Three broad tips that lean toward his right, where the locks by his ear go on: (degrees round his head from the
# nape to his left, z)
# It is whole down to z 75.6: the shawl hides what is below that, and dark notches above it would be teeth again
NAPE_EDGE = [(-60,78.5),(-60,77.3),(-52,76.6),(-42,76.0),(-32,75.6),(-26,75.5),(-25,75.2),(-22,74.85),(-18,74.55),(-15,74.45),(-9,74.75),(2,75.15),(14,75.55),(20,75.65),
             (21,75.1),(25,74.5),(29,74.15),(36,74.6),(46,75.2),(57,75.7),(62,75.8),(64,75.35),(68,75.0),(74,75.5),(81,76.3),(87,77.2),(87,78.5)]
NAPE_LINES = [([(20,75.7),(28,76.2),(40,76.6)],(.18,.12,0))]


def nape_place(s, z):
    """From the flat drawing (mm round his head, z) to where it lies."""
    a, flare = np.asarray(s,float)/4.1, np.clip(78.2-np.asarray(z,float),-.5,5)
    return np.c_[(2.95+.13*flare)*np.sin(a),-.3+(4.5+.09*flare)*np.cos(a),z]


# In the picture of phase 2 his head leans ten degrees to his right. Here it stands upright (corrupted_rem_head.py leans it again): the moon of the picture comes to the moon of the headband
LEAN = np.radians(10)


def upright(x, z):
    """A place of the phase 2 picture, mm, on his upright head."""
    x, z = np.asarray(x,float)-.05, np.asarray(z,float)-78.45
    return x*np.cos(LEAN)+z*np.sin(LEAN)+.15, -x*np.sin(LEAN)+z*np.cos(LEAN)+80.0


DEEP = np.array([(-15,1.0),(-9,.6),(-5.5,.3),(-3.6,-1.3),(-1.8,-2.4),(.7,-3.5),(2.6,-2.5),(6.5,-2.2),(9,-1.8)])


def phase2():
    """Taller and wilder: the same sweep, its tips curling like tendrils."""
    k = Locks(0)
    def f(path, to='ivory', **how):
        out = []
        for x,z,w in path:
            x, z = upright(x,z)
            out.append((x,np.interp(x,DEEP[:,0],DEEP[:,1])-x,z,w))
        k.f(out,to,**how)
    # the tips from his left round to his right
    f([(1.5,81.7,.1),(2.75,83.2,1.35),(2.65,84.6,1.25),(2.1,85.7,.85),(2.0,86.6,.6),(2.5,87.45,.35),(3.4,87.9,0)],flat=1,push=.5,shade=-.1,start=.2,side=(1,0,0))
    f([(1.6,82.0,.1),(2.8,83.3,1.6),(3.9,83.65,2.0),(4.6,83.0,1.7),(4.9,82.0,0)],flat=1,push=-.95,shade=-.1,start=.3,side=(.5,0,1))
    f([(.9,81.2,.1),(1.35,83.0,1.3),(1.0,84.4,1.7),(.2,85.5,1.4),(-1.1,86.4,.95),(-2.6,87.05,.45),(-4.1,86.75,0)],flat=1,push=.1,shade=-.15,start=.2,side=(0,0,1))
    f([(.8,82.0,.1),(-.3,84.2,1.5),(-1.8,84.95,1.2),(-3.0,85.15,.7),(-3.7,86.1,0)],flat=1,push=-.35,shade=-.2,start=.4)
    f([(.7,81.0,.1),(-.6,82.9,1.6),(-2.2,83.9,2.1),(-4.2,84.2,2.05),(-5.7,84.9,1.6),(-6.7,86.1,.9),(-6.65,87.2,.5),(-6.0,88.05,0)],flat=.95,push=.3,shade=.05,start=.25,drawn=(.3,.6))
    f([(.3,81.2,.1),(-2.5,82.5,1.4),(-5.0,82.7,1.7),(-6.8,82.6,1.8),(-7.7,83.3,1.35),(-8.5,84.5,.85),(-9.6,85.2,.4),(-10.7,84.9,0)],flat=.9,push=-.1,shade=.0,start=.4,drawn=(.3,.6))
    f([(-8.0,83.5,.1),(-8.9,84.7,.75),(-9.5,85.7,.5),(-9.2,86.95,0)],flat=.9,push=.45,thick=.4,shade=-1,drawn=(.3,.6))
    f([(.5,80.9,.1),(-2.2,81.6,1.4),(-5.0,81.0,2.1),(-7.2,80.35,2.3),(-9.2,80.7,1.7),(-10.5,81.8,1.1),(-11.5,82.95,.7),(-12.9,83.5,.4),(-14.2,83.1,0)],flat=.85,push=.85,shade=.05,start=.3,drawn=(.25,.55))
    f([(-4.5,79.8,.9),(-6.8,78.85,1.4),(-8.4,78.25,.95),(-9.7,78.5,.6),(-10.5,79.2,.35),(-10.9,80.05,0)],flat=.7,push=.5,shade=.3,start=0)
    f([(.2,81.2,.1),(-2.6,81.0,1.1),(-4.6,79.8,1.7),(-6.2,78.5,1.4),(-7.3,77.5,.8),(-8.05,76.6,0)],flat=.6,push=1.5,shade=.0,start=.35,drawn=(.3,.6))
    # the bangs
    k.f([(1.05,-3.6,82.0,.1),(.0,-4.2,82.9,.95),(-1.35,-3.5,82.7,1.4),(-2.65,-2.3,81.6,1.55),(-3.45,-1.4,80.3,1.25),(-4.05,-1.0,78.9,.75),(-4.3,-.8,77.4,0)],flat=.25,by=1.0,push=.5,shade=-.2,start=.4,drawn=(.1,.5))
    k.f([(.2,-3.9,82.5,.1),(-1.3,-4.2,81.8,.9),(-2.15,-3.6,80.8,.75),(-2.55,-3.2,80.0,.45),(-2.6,-3.1,79.25,0)],flat=.25,by=1.0,push=.75,shade=-.2,start=.4,drawn=(.3,.6))
    k.f([(1.15,-4.9,81.4,.05),(1.2,-4.7,82.3,1.2),(1.0,-3.9,83.5,1.8),(.7,-2.4,85.0,0)],flat=1,push=.3,thick=.3,shade=-1,drawn=(2,3))
    # his left: the curl, the ivory lock, the black forelock in three tongues
    f([(3.2,82.0,.3),(4.8,82.1,1.0),(5.7,82.7,.7),(6.15,83.6,.4),(5.75,84.75,0)],flat=1,push=.1,shade=.0,start=.1,side=(-.4,0,1))
    f([(.9,80.8,.1),(2.0,81.85,.8),(3.3,81.95,1.05),(4.7,81.2,.95),(6.0,80.3,.6),(7.2,79.6,0)],flat=1,push=.9,shade=-.4,start=.3,side=(1,0,1))
    f([(2.0,81.3,.1),(4.2,80.9,1.6),(6.2,79.9,1.4),(7.5,78.9,.95),(8.0,78.0,.5),(7.85,77.0,0)],'black',flat=1,shade=-.2,start=.1,side=(1,0,1))
    f([(2.4,81.1,.1),(4.8,79.7,1.9),(6.0,78.0,1.5),(6.6,76.4,.75),(6.4,74.7,0)],'black',flat=1,push=.25,shade=-.1,start=.1,side=(1,0,.5))
    f([(1.7,81.2,.2),(3.3,80.2,1.9),(4.5,78.5,2.1),(5.2,76.7,1.7),(5.4,75.2,1.1),(5.1,73.8,.55),(4.6,72.8,0)],'black',flat=1,push=.55,shade=-.1,start=0,side=(1,0,.2))
    k.f([(2.7,.1,79.3,.4),(3.45,-.1,78.0,.9),(3.6,-.3,76.3,0)],flat=.2,by=.2,shade=.2,start=0,side=(1,0,0))
    ears(k.f,-.4)
    behind(k.b)
    return k


def phase3():
    """The mane: white flames that stream up from the parting, two long ones that curl out to both sides, and the black forelock."""
    k = Locks(-.3)
    near = np.array([-.55,-.82,.1])
    def f(path, to='ivory', back=0., **how):
        out = []
        for n,(x,z,w) in enumerate(path):
            up, wide = np.clip((z-81.6)/7,0,1), np.clip((abs(x)-1)/7,0,1)
            y = -4.3+4.6*(1-(1-up)**2)+2.0*wide+.10*max(0,z-88)
            out.append((x,min(y+back*min(1,n/2),2.7),z,w))
        k.f(out,to,**dict(plane=near,flat=1,thick=.34,toward=(0,-1,0))|how)
    # from the back to the front
    k.f([(.3,-4.2,81.6,.1),(-2.5,-2.2,83.2,1.2),(-5.6,-.3,83.9,1.9),(-8.9,.9,84.8,2.0),(-11.0,1.6,86.3,1.6),(-10.9,1.3,88.3,1.25),(-11.3,.7,90.2,1.05),(-13.0,1.0,91.6,.9),(-14.8,1.9,92.9,.72),(-15.6,2.6,94.5,.55),(-15.0,3.0,96.0,.38),(-13.6,2.8,96.8,.24),(-12.0,2.3,96.6,0)],flat=1,thick=.4,shade=-.15,start=.1,side=(1,0,1),ink=.72)
    k.f([(-12.0,.8,90.7,.1),(-13.3,.9,92.3,.5),(-13.3,.7,93.6,.32),(-12.3,.3,94.6,0)],flat=1,thick=.4,push=-.1,shade=.1,start=.3,drawn=(.4,.7),ink=.72)
    k.f([(.2,-4.1,81.8,.1),(-3.4,-1.7,84.4,1.7),(-7.0,.2,86.1,2.2),(-9.5,1.2,88.3,1.7),(-10.1,1.4,90.6,1.15),(-9.5,1.2,92.6,.7),(-9.9,1.0,94.7,0)],flat=1,thick=.34,push=.05,shade=.0,start=.25,side=(1,0,1))
    k.f([(.8,-4.2,81.9,.1),(3.5,-3.5,83.5,1.7),(6.3,-3.0,85.1,2.4),(8.6,-3.0,86.8,2.2),(9.6,-3.5,88.7,1.7),(10.1,-4.3,90.5,1.3),(11.6,-4.9,91.9,1.0),(12.6,-5.2,93.3,.65),(12.2,-5.2,94.8,.35),(12.9,-5.0,96.2,0)],flat=1,thick=.4,shade=-.15,start=.1,side=(-1,0,1),ink=.72)
    # what the side view has of it: flames over his right temple that lean back and up
    for path,push,shade in (([(-.6,-4.0,82.0,.1),(-2.2,-1.4,83.9,1.8),(-3.0,1.9,84.9,2.5),(-3.3,4.7,85.4,1.9),(-3.3,6.6,86.7,1.0),(-3.0,7.0,88.4,0)],.1,.0),
                            ([(-.3,-3.0,82.8,.1),(-1.5,.2,85.0,1.9),(-2.0,2.7,86.9,2.1),(-2.2,4.5,88.7,1.4),(-2.1,5.0,90.2,.7),(-1.8,4.3,91.5,0)],-.4,.05),
                            ([(-1.0,-3.9,81.8,.1),(-3.0,-1.7,82.3,1.6),(-3.8,1.3,82.4,2.3),(-4.2,4.2,82.3,1.9),(-4.4,6.5,82.9,.95),(-4.3,7.8,84.3,0)],.5,.1)):
        k.f(path,plane=np.array([-1,-.12,.1]),flat=1,by=.5,thick=.34,push=push,shade=shade,start=.3,drawn=(.25,.55))
    f([(1,81.9,0.1),(4,83.3,1.3),(7,85,2),(9.24,87,1.6),(10.18,89,0.8),(11.02,91.06,0)],back=-1.6,push=.3,shade=.2,start=.2,side=(-1,0,1))
    f([(0.7,82,0.1),(2.9,84.6,1.6),(3.6,87.08,2.3),(3.77,89.55,2.5),(4.65,92.02,2),(6.05,93.97,1.1),(7.48,95.34,0)],back=-2.2,push=.5,shade=-.15,start=.2,side=(-1,0,1))
    f([(0.4,81.8,0.1),(-1.2,84.6,1.5),(-3.69,86.45,1.8),(-5.98,88.04,1.7),(-7.69,89.75,1.05),(-8.69,91.47,0.65),(-8.79,93.18,0.45),(-8.07,94.5,0.28),(-6.7,95.03,0)],back=.0,push=.45,shade=.0,start=.2,side=(1,0,1))
    f([(0.4,82,0.1),(-0.6,85,1.4),(-2.67,87.25,1.6),(-4.42,89,1.1),(-5.37,90.5,0.65),(-5.3,91.75,0.4),(-4.58,92.56,0)],push=-.3,shade=.9,start=.1,side=(1,0,1))
    f([(-5,88.38,0.8),(-6.24,89.55,0.6),(-6.29,91.24,0)],push=-.7,shade=.9,start=0,side=(1,0,1))
    f([(0.7,82.2,0.1),(2.3,84.8,1.2),(2.8,87.79,1.2),(2.3,90.42,0.8),(2.35,92.13,0.55),(2.85,93.22,0.35),(2.65,94.45,0)],push=-.2,shade=.5,start=.1,side=(-1,0,0))
    f([(0.5,82,0.1),(0.3,84.8,1.5),(-1.19,87.4,2),(-2.96,89.5,1.8),(-3.85,91.9,1.35),(-3.83,94.15,0.85),(-3.05,95.65,0.4),(-1.79,96.18,0)],push=1.0,shade=-.05,start=.2,side=(1,0,.6))
    f([(0.55,82,0.1),(1.5,84.8,1.1),(1.28,86.72,1.75),(0.36,88.43,2),(-0.31,90.28,1.85),(-0.3,92.39,1.55),(0.54,93.98,0.85),(1.82,94.44,0.38),(3.14,93.98,0)],back=-.9,push=1.55,shade=.0,start=.2,side=(-1,0,0))
    f([(9.3,85.5,.8),(11.5,86.3,1.5),(12.6,87.6,1.15),(12.75,88.8,.6),(12.35,90.1,0)],push=.35,shade=.1,start=.0,side=(-1,0,1))
    f([(1.1,81.8,.1),(4.2,82.9,1.4),(7.2,84.3,2.1),(9.8,85.1,2.1),(12.0,85.2,1.8),(12.9,84.5,1.15),(12.3,83.65,.6),(10.9,83.1,0)],push=1.1,shade=-.1,start=.35,side=(0,0,1))
    f([(1.5,81.7,.1),(4.5,82.0,1.3),(7.2,82.5,1.6),(9.3,82.45,1.0),(10.8,82.1,.5),(11.8,80.8,0)],push=1.6,shade=.25,start=.1)
    f([(3.6,80.6,.6),(6.0,80.7,1.3),(7.5,80.25,1.1),(8.7,80.6,.6),(9.6,81.6,0)],back=.6,push=.9,shade=.5,start=0)
    f([(3.4,79.4,.6),(6.0,79.4,1.3),(7.5,78.8,1.0),(8.7,78.6,.7),(9.3,77.9,.4),(9.1,76.7,0)],back=1.6,push=-.4,shade=.3,start=0)
    k.f([(-1.6,3.0,79.1,.2),(-4.6,5.0,79.0,1.3),(-6.9,5.5,78.4,1.2),(-8.1,5.5,77.1,.7),(-8.2,5.5,75.5,0)],plane=near,flat=1,by=.1,shade=.2,start=0)
    f([(.2,81.7,.1),(-1.6,83.3,1.5),(-3.8,82.9,2.2),(-5.6,82.6,1.7),(-7.3,83.6,0)],push=1.5,shade=.0,start=.3)
    f([(-2.4,82.2,.6),(-4.4,81.9,1.2),(-6.2,81.4,.9),(-7.9,81.9,.5),(-8.6,82.9,0)],push=.0,back=1.6,shade=.3,start=0)
    k.f([(.5,-5.0,81.3,.05),(.75,-4.8,82.3,1.5),(.7,-4.2,83.6,2.2),(.5,-2.6,85.6,0)],plane=near,flat=1,thick=.3,push=.5,toward=(0,-1,0),shade=-1,drawn=(2,3))
    # the bang on his right and the black forelock
    k.f([(.4,-3.6,81.7,.1),(-1.0,-4.4,82.2,.9),(-2.1,-3.9,81.3,1.15),(-2.9,-3.4,80.1,1.1),(-3.45,-3.1,78.9,.7),(-3.8,-3.0,77.6,0)],flat=.3,by=1.2,toward=(0,-1,0),push=1.1,shade=-.2,start=.4,drawn=(.1,.5))
    k.f([(1.9,-4.6,82.3,.2),(4.0,-5.3,81.2,1.6),(5.2,-5.9,79.4,1.7),(6.2,-6.4,77.7,1.2),(6.8,-6.7,76.4,.65),(6.55,-6.6,75.05,0)],'black',plane=near,flat=1,toward=(0,-1,0),push=.9,shade=-.2,start=.1,side=(1,0,1))
    k.f([(.9,-4.2,81.9,.2),(2.6,-5.2,82.0,1.7),(3.7,-6.0,80.3,2.1),(4.5,-6.3,78.2,2.0),(5.1,-6.4,76.2,1.5),(5.5,-6.3,74.3,.8),(5.4,-6.1,72.4,0)],'black',plane=near,flat=1,toward=(0,-1,0),push=1.2,shade=-.1,start=0,side=(1,0,.2))
    k.f([(1.5,-4.6,82.0,.1),(2.45,-5.7,80.8,.7),(2.75,-6.2,79.3,.6),(2.6,-6.4,77.5,0)],'black',plane=near,flat=1,toward=(0,-1,0),push=.9,shade=1.2,start=-1,side=(1,0,0))
    ears(k.f)
    behind(k.b)
    return k


HAIR = {1:phase1,2:phase2,3:phase3}
