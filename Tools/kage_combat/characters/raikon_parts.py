"""Raikon's models and costume, after the owner's four-view sheet: a wide cracked kasa with tassels, a shadowed face, a storm of white hair through the
crown of the hat, a white fur mantle, sode with the three-comma crest, white forearm wraps, two braided ropes with a bow, laced skirt plates over cloud
panels and red-bordered cloth, a torn cape with a flame for an edge, greaves, boots, and the crimson lightning tachi. Needs Blender.
Millimetres, upright: +X his left, -Y ahead, +Z up.

How it is made. Everything that lies on cloth is modelled flat, as a Solid with x across, z down from the top (negative) and y = -lift off the cloth, and is
then warped onto the simulated sheet under it (Drape). So a plate, its rivets, the clouds and the flames follow the cloth and cannot cut through it.

More clip fields than moves.py has, read here:
  wind    how hard it blows from ahead of him: 'calm' (the default), 'gust', 'gale', or a number (WIND; below 0 it blows from behind).
          One value, or one per exposure, eased between them
  hands   'both': his left hand takes the grip wherever it can reach it. 'right': it does not. 'auto' (the default): it does when his source brings it
          within 11 mm of the grip. 'draw': while the tachi is in its scabbard his left hand holds the scabbard's mouth and his right the grip, and once
          the tachi is out the left one stays at the mouth. One value, or one per exposure
  left    what his empty left hand does: 'fist' (the default), 'loose' (at rest) or 'open' (a palm). right is the same for the other hand
  slide   mm the tachi has run forward through his right hand, and through both when both hold it. One value, or one per exposure
  roll    degrees the tachi is turned about its grip: 180 has the edge up. One value, or one per exposure
  saya    False takes the scabbard off him
Where the tachi is: carry 'hand', 'back' (in the scabbard at his left hip) or 'none' (gone), one value or one per exposure. A clip with blade has it in
his hand without asking, and a clip without blade has it in the scabbard. The scabbard is a thing of its own and stays at his hip, empty or not.

The dress and the sword are separate. No piece of the dress belongs to two limbs: every plate, panel, wrap and strap below is a mesh of its own on its own
bone, and each panel of the skirt hangs from the belt by itself and is lifted by the thigh under it. The tachi and the scabbard belong to neither.
"""
from math import atan2, cos, degrees, exp, hypot, pi, radians, sin, sqrt, tau
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from mathutils.geometry import delaunay_2d_cdt
from costume import X, Y, Z, interp, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kuroe_parts import KuroeCostume, keyed, leaf
from characters.raikon import GUARD, TIP

WIND = dict(calm=.12, gust=.5, gale=1.)
INNER, OUTER = .30, .68       # his ink, as the wardrobe counts it: thin lines inside him, one strong contour round the whole of him
BEHIND = 90.                  # mm the contour is drawn behind him. The camera looks along X, so it shows only where nothing else of his is
UNLIT = ('rose','knuckle','ember','core','edge','vein','flame','cloud')      # one flat tone, whichever way they face


def noise(k):
    """A fixed scatter, 0 to 1."""
    return (sin(k*12.9898+4.1)*43758.5453)%1


class Shape(Solid):
    """A Solid that says how much of the ink line each vertex gets: 1, or less for what is only drawn on a larger form (laces, rivets, a seam)."""
    def __init__(self):
        super().__init__()
        self.marks = []

    def drawn(self, weight, make):
        """Run make(), and give what it adds this share of the line."""
        start = len(self.vertices)
        make()
        self.marks.append((start,len(self.vertices),weight))

    @property
    def ink(self):
        w = np.ones(len(self.vertices))
        for a,b,weight in self.marks:
            w[a:b] = weight
        return w


# ---- flat models ---------------------------------------------------------------------------------------------------
def area(poly):
    return sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(poly,poly[1:]+poly[:1]))/2


def cut(outline, shapes=(), holes=(), cell=1.5):
    """Triangulate a flat pattern. shapes are [(paint, polygon)] on it, the last one on top. Returns points, triangles and the paint of each (None: the
    ground), with every painted edge an edge of the mesh, so a flame keeps its line."""
    polys = [list(p) for p in [outline,*(s for _,s in shapes),*holes]]
    points, faces, segments = [], [], []
    for poly in polys:
        if area(poly)<0:
            poly.reverse()
        start = len(points)
        for a,b in zip(poly,poly[1:]+poly[:1]):
            n = max(1,int(hypot(b[0]-a[0],b[1]-a[1])/cell+.6))
            points += [(a[0]+(b[0]-a[0])*i/n,a[1]+(b[1]-a[1])*i/n) for i in range(n)]
            segments.append((*a,*b))
        faces.append(list(range(start,len(points))))
    lo, hi = np.min(polys[0],axis=0), np.max(polys[0],axis=0)
    grid = [(x+(cell/2 if row%2 else 0),y) for row,y in enumerate(np.arange(lo[1],hi[1],cell*.87)) for x in np.arange(lo[0],hi[0]+cell,cell)]
    s = np.array(segments)
    a, d = s[:,:2], s[:,2:]-s[:,:2]
    p = np.array(grid)[:,None]
    t = np.clip(((p-a)*d).sum(2)/np.maximum(1e-9,(d*d).sum(1)),0,1)[...,None]
    far = np.sqrt((((a+d*t)-p)**2).sum(2)).min(1)
    points += [g for g,f in zip(grid,far) if f>cell*.42]
    found, _, tris, _, _, owners = delaunay_2d_cdt([V(p) for p in points],[],faces,1,1e-4)
    first_hole = 1+len(shapes)
    keep = [(tuple(tri),max(own)) for tri,own in zip(tris,owners) if 0 in own and not any(o>=first_hole for o in own)]
    return [tuple(p) for p in found], [t for t,_ in keep], [shapes[o-1][0] if o else None for _,o in keep]


def panel(solid, outline, paint, shapes=(), holes=(), cell=1.5, lift=(0,.45), back=None, edge=None):
    """Cloth or plate with thickness, cut flat: x across, z up, and lift off the ground toward -Y. A number, or a function of (x, z), each.
    back maps a paint to the one behind it. edge paints the rim."""
    points, tris, owners = cut(outline,shapes,holes,cell)
    at = lambda l,p: l(*p) if callable(l) else l
    n, start = len(points), len(solid.vertices)
    solid.vertices += [V((p[0],-at(lift[1],p),p[1])) for p in points]+[V((p[0],-at(lift[0],p),p[1])) for p in points]
    rim = {}
    for tri,own in zip(tris,owners):
        tone = own or paint
        solid.faces += [tuple(start+i for i in tri),tuple(start+n+i for i in reversed(tri))]
        solid.colors += [tone,(back or {}).get(tone,tone)]
        for a,b in zip(tri,tri[1:]+tri[:1]):
            if (b,a) in rim:
                del rim[b,a]
            else:
                rim[a,b] = tone
    for (a,b),tone in rim.items():
        solid.faces.append((start+a,start+n+a,start+n+b,start+b))
        solid.colors.append(edge or tone)


def stroke(solid, path, width, paint, lift=0., thick=.22, edge=None):
    """A raised line along a flat path [(x, z)]. width is one half width, or one per point."""
    n = len(path)
    rings = []
    for i,p in enumerate(path):
        a, b = path[max(0,i-1)], path[min(n-1,i+1)]
        dx, dz = b[0]-a[0], b[1]-a[1]
        size = hypot(dx,dz) or 1
        w = width[i] if isinstance(width,(list,tuple)) else width
        ux, uz = -dz/size*w, dx/size*w
        l = lift(*p) if callable(lift) else lift
        rings.append([V((p[0]+ux,-l,p[1]+uz)),V((p[0]+ux*.8,-l-thick,p[1]+uz*.8)),V((p[0]-ux*.8,-l-thick,p[1]-uz*.8)),V((p[0]-ux,-l,p[1]-uz))])
    solid.loft(rings,lambda i,j: (edge or paint) if j!=1 else paint)


def rivet(solid, x, z, lift, r=.36, paint='red'):
    solid.profile(V((x,-lift,z)),X,Z,[(-.1,r,r),(.10,r*.92,r*.92),(.17,r*.45,r*.45)],[paint]*2,n=8)


def arc(cx, cz, r, a0, a1, n=12, end=None):
    """Points of an arc, degrees. With end the radius goes to it: a curl."""
    return [(cx+(r+((end if end is not None else r)-r)*i/n)*cos(radians(a0+(a1-a0)*i/n)),
             cz+(r+((end if end is not None else r)-r)*i/n)*sin(radians(a0+(a1-a0)*i/n))) for i in range(n+1)]


def catmull(count, fine):
    """Weights that read count points as a smooth curve at fine places."""
    w = np.zeros((fine,count))
    for i in range(fine):
        u = i*(count-1)/(fine-1)
        k = min(count-2,int(u))
        t = u-k
        for d,v in zip((-1,0,1,2),(-.5*t+t*t-.5*t**3,1-2.5*t*t+1.5*t**3,.5*t+2*t*t-1.5*t**3,-.5*t*t+.5*t**3)):
            w[i,min(count-1,max(0,k+d))] += v
    return w


class Drape:
    """A sheet of cloth in space: a grid of points, columns across and rows down, and its outward normals."""
    def __init__(self, grid, sign, soften=2):
        self.p = grid
        n = np.cross(np.gradient(grid,axis=1),np.gradient(grid,axis=0))*sign
        n /= np.maximum(1e-6,np.linalg.norm(n,axis=2,keepdims=True))
        for _ in range(soften):
            m = np.pad(n,((1,1),(1,1),(0,0)),'edge')
            n = m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2]
            n /= np.maximum(1e-6,np.linalg.norm(n,axis=2,keepdims=True))
        self.n = n

    def at(self, u, v, lift):
        """Points at (u, v), 0 to 1 across and down, lift mm off it. A little beyond the edge it goes on straight."""
        c, r = self.p.shape[:2]
        a, b = u*(c-1), v*(r-1)
        i, j = np.clip(a.astype(int),0,c-2), np.clip(b.astype(int),0,r-2)
        s, t = (a-i)[:,None], (b-j)[:,None]
        read = lambda g: (g[i,j]*(1-s)+g[i+1,j]*s)*(1-t)+(g[i,j+1]*(1-s)+g[i+1,j+1]*s)*t
        return read(self.p)+read(self.n)*lift[:,None]


class Flat:
    """A flat model ready to be warped onto a drape that is wide mm by long mm. x starts at from_x."""
    def __init__(self, solid, wide, long, from_x=0.):
        p = np.array([tuple(v) for v in solid.vertices])
        self.u, self.v, self.lift = (p[:,0]-from_x)/wide, -p[:,2]/long, -p[:,1]
        self.faces, self.colors, self.ink = solid.faces, solid.colors, getattr(solid,'ink',None)

    def on(self, drape):
        return drape.at(self.u,self.v,self.lift)


def shove(points, capsules, more=0.):
    """Move points out of limbs."""
    shape = points.shape
    p = points.reshape(-1,3)
    for a,b,r in capsules:
        a, b = np.array(tuple(a)), np.array(tuple(b))
        d = b-a
        t = np.clip(((p-a)@d)/max(1e-6,d@d),0,1)[:,None]
        off = p-(a+d*t)
        size = np.maximum(1e-6,np.linalg.norm(off,axis=1,keepdims=True))
        p = p+off/size*np.maximum(0,r+more-size)
    return p.reshape(shape)


def exits(points, out, capsules):
    """How far each point has to go along out, one unit vector each, to come through any limb it is in."""
    need = np.zeros(points.shape[:-1])
    for a,b,r in capsules:
        a, b = np.array(tuple(a)), np.array(tuple(b))
        d = b-a
        t = np.clip(((points-a)@d)/max(1e-6,d@d),0,1)[...,None]
        away = points-(a+d*t)
        along = (away*out).sum(-1)
        inside = r*r-(away*away).sum(-1)
        need = np.maximum(need,np.where(inside>0,-along+np.sqrt(np.maximum(0,along**2+inside)),0))
    return need


def outside(grid, sign, capsules, way=None, times=2, under=None):
    """A sheet moved off the limbs on its outer side, and never round them: a leg behind a cape lifts it, and does not slip through beside it.
    What lies next to the lifted part goes some of the way, so it bends over a knee and not round a dent. under: points of another cloth it lies on."""
    for _ in range(times):
        out = Drape(grid,sign,6).n
        if way is not None:
            out = out+np.array(tuple(way))*1.2
            out /= np.maximum(1e-6,np.linalg.norm(out,axis=2,keepdims=True))
        need = exits(grid,out,capsules)
        if under is not None:
            d = under[None,None]-grid[:,:,None]
            along = (d*out[:,:,None]).sum(-1)
            aside = np.sqrt(np.maximum(0,(d*d).sum(-1)-along**2))
            over = np.where(along<15,(along+1.)*np.clip(2.2-aside/2,0,1),0)
            need = np.maximum(need,over.max(2))
        if not need.any():
            break
        field = need
        for _ in range(5):
            m = np.pad(field,1,'edge')
            field = np.maximum(need,(m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/6)
        grid = grid+out*field[...,None]
    return grid


def grid_of(chains):
    return np.array([[tuple(p) for p in chain] for chain in chains])


# ---- head ----------------------------------------------------------------------------------------------------------
# His profile, from the sheet's side view: how far each height of his face stands out ahead of the middle of his head, mm. The chin is 0.
PROFILE = [(0,4.0),(.25,4.75),(.6,5.12),(1.05,5.2),(1.5,5.14),(1.82,5.36),(2.1,5.66),(2.38,5.68),(2.6,5.46),(2.84,5.82),(3.12,6.0),(3.42,5.98),(3.7,6.24),(3.95,6.95),(4.2,7.42),(4.5,7.40),
           (5.3,7.05),(6.1,6.7),(6.7,6.52),(7.2,6.62),(7.8,6.88),(8.8,6.92),(10.2,6.3),(11.8,4.7),(12.9,2.4)]
# The plane of his cheeks behind it, half his breadth, and how far back the head goes: the jaw rises from the chin to the ear.
CHEEK = [(0,3.4,1.0,3.0),(.3,4.0,1.6,2.4),(.75,4.35,2.05,1.7),(1.25,4.6,2.4,.9),(2.0,4.85,2.85,-.2),(3.1,5.1,3.4,-2.0),(4.0,5.35,3.85,-3.8),(5.4,5.65,4.25,-5.0),(6.7,5.95,4.4,-5.5),
         (7.7,6.3,4.5,-5.8),(9.9,5.95,4.5,-5.6),(11.6,4.5,3.7,-4.4),(12.9,2.3,1.9,-2.2)]
RIDGE = [(0,.55),(1.25,.5),(2.0,.42),(3.2,.36),(3.6,.24),(3.95,.17),(5.4,.15),(6.4,.24),(7.1,.6),(7.9,.8),(12.9,.8)]        # how broad what stands out is: chin, lips, nose, brow, radians
ANGLES = [0,.07,.15,.24,.36,.52,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose and z mm over the chin."""
    front, w, back = keyed(CHEEK,z)
    middle, deep = (front+back)/2, (front-back)/2
    out = (keyed(PROFILE,z)[0]-front)*exp(-(a/keyed(RIDGE,z)[0])**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+out), z))


def face():
    """All shadow, but for two narrow eyes: white hot, with a red rim."""
    model = Solid()
    levels = [z for z,_ in PROFILE]
    model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face')
    eyes = Solid()
    for side in (-1,1):
        for paint, lift, outline in (
                ('ember',.16,[(.24,5.42),(.44,6.06),(.72,6.56),(1.22,7.3),(1.08,6.3),(.86,5.62),(.6,5.22),(.36,5.18)]),
                ('white',.30,[(.33,5.5),(.5,5.94),(.75,6.32),(1.08,6.82),(.97,6.2),(.8,5.7),(.58,5.4)])):
            start = len(eyes.vertices)
            middle = [sum(v)/len(outline) for v in zip(*outline)]
            eyes.vertices += [skin(a*side,z,lift) for a,z in outline+[middle]]
            for i in range(len(outline)):
                eyes.faces.append((start+i,start+(i+1)%len(outline),start+len(outline)))
                eyes.colors.append(paint)
    return model, eyes


BRIM, PEAK, CROWN = 14.8, 7.0, 2.1      # the kasa: its radius, its height, and the hole at its top the hair comes through
LEAN = radians(5)                       # its front edge hangs lower
HAT = V((0,-.2,10.7))                   # the middle of its rim, over his chin: above the middle of his skull as he carries his head
BACK = .23                              # how far the tip leans back for each mm it stands over the rim, so that it too is over the middle of his head and not ahead of it


def cone(a, r, lift=0.):
    """A point on top of the kasa, a radians round from ahead and r mm from its axis."""
    z = .32+(PEAK-.32)*(BRIM-r)/(BRIM-CROWN)+lift*.9
    return radial(a)*(r+lift*.42)+Z*z+Y*(BACK*z)


CRACKS = [      # of one bolt: [(sideways mm at the brim, how far out from the crown)], its trunk and its branches
    [(.2,.22),(.9,.36),(-.1,.41),(.8,.58),(-.6,.63),(.1,.79),(-.9,.83),(-.6,.98)],
    [(-.6,.63),(-1.5,.66),(-2.0,.79),(-2.7,.82)],
    [(.8,.58),(1.8,.70)],
    [(.1,.79),(1.0,.88),(1.2,.98)]]


def kasa():
    """Black lacquer over ribs, split by lightning, with a thin crisp red rim."""
    model, n = Shape(), 72
    on = lambda r: cone(0,r).z
    rim = [(CROWN,PEAK),(BRIM-1.0,on(BRIM-1.0)),(BRIM-.98,on(BRIM-1.0)+.1),(BRIM,.22),(BRIM+.02,.16),(BRIM,-.32),(BRIM-.3,-.32),(BRIM-.9,.02),(CROWN,PEAK-1.0)]
    model.loft([[radial(tau*j/n)*r+Z*z+Y*(BACK*z) for j in range(n)] for r,z in rim],
               lambda i,j: ('hat','reddark','redlit','redlit','red','reddark','under','under')[i])
    def ribs(count=10):
        for k in range(count):
            a = tau*(k+.5)/count
            side = radial(a+pi/2)
            rings = []
            for r in (CROWN+.3,5,8,11,BRIM-1.0):
                p, w = cone(a,r), .07+.07*r/BRIM
                rings.append([p-side*w,p-side*w*.8+Z*.14,p+side*w*.8+Z*.14,p+side*w])
            model.loft(rings,lambda i,j: 'red')
    model.drawn(0,ribs)
    start_ = len(model.vertices)
    for k,(deg,flip,size,start) in enumerate(((2,1,1.5,.05),(46,-1,1.7,0),(88,1,1.6,.08),(133,-1,1.7,0),(181,1,1.5,.05),(226,-1,1.7,.04),(271,1,1.6,0),(316,-1,1.6,.06))):
        for b,line in enumerate(CRACKS):
            pts = []
            for x,t in line:
                t = start+(1-start)*t if b==0 else t
                pts.append((radians(deg)+flip*size*x/BRIM*(.45+.75*t),CROWN+(BRIM-1.1-CROWN)*t))
            for paint,wide,up in (('ember',.24,.12),('core',.09,.2)):
                rings = []
                for i,(a,r) in enumerate(pts):
                    q0, q1 = cone(*pts[max(0,i-1)]), cone(*pts[min(len(pts)-1,i+1)])
                    on = (q1-q0).normalized()
                    out = (radial(a)*.42+Z*.9).normalized()
                    across = out.cross(on).normalized()*wide*(.35 if i==len(pts)-1 and b else .55 if i==0 else 1)*(.8 if b else 1)
                    p = cone(a,r)
                    rings.append([p-across,p-across*.8+out*up,p+across*.8+out*up,p+across])
                model.loft(rings,lambda i,j,paint=paint: paint)
    model.marks.append((start_,len(model.vertices),0))
    return model


def knot():
    """The white band round the root of the hair and the red cord tied over it, on top of the kasa. Its origin is the crown."""
    model = Solid()
    model.profile(V(),X,Y,[(-.9,2.9,2.9),(-.6,3.1,3.1),(.5,2.5,2.5),(.9,2.2,2.2)],['hairshade','hair','hair'],n=20)
    model.profile(V(),X,Y,[(.6,2.3,2.3),(.75,2.6,2.6),(1.5,2.55,2.55),(2.2,2.2,2.2),(2.3,1.8,1.8)],['reddark','red','redlit','red'],n=20)
    return model


def boot():
    """A black boot on a thin red sole with a heel: a slim ankle, an instep that falls in one line to a round toe, two straps and a seam. The origin is his ankle."""
    shoe = Shape()
    # From heel to toe: how far ahead, half the breadth, and the height of the instep there.
    form = [(-2.9,1.5,-2.6),(-2.6,2.1,-.6),(-1.6,2.45,1.4),(-.2,2.5,2.0),(1.3,2.5,.9),(2.8,2.6,-.5),(4.4,2.75,-1.6),(6.0,2.75,-2.25),(7.4,2.45,-2.75),(8.2,1.8,-3.25),(8.55,1.0,-3.7)]
    rings = []
    for ahead,half,top in form:
        ring = [V((half*cos(a)*(1.0 if sin(a)<.5 else .97),-ahead,-4.45+(top+4.45)*max(0,sin(a))**.75)) for a in (pi*i/12 for i in range(13))]
        rings.append(ring+[V((-half*.9,-ahead,-4.6)),V((half*.9,-ahead,-4.6))])
    shoe.loft(rings,lambda i,j: 'cloth')
    # The shaft.
    shoe.profile(V((0,.35,0)),X,Y,[(-1.6,2.3,2.75),(-.2,2.15,2.45),(.7,1.8,1.9),(1.1,1.2,1.2)],['cloth','cloth','cloth'],n=20)
    # The sole follows the foot. The heel stands under it.
    edge = [(half+.32,-ahead) for ahead,half,_ in form]
    line = [(x,y) for x,y in edge]+[(-x,y) for x,y in edge[::-1]]
    tip, heel = (0,-8.95), (0,3.25)
    around = line[:len(edge)]+[tip]+line[len(edge):]+[heel]
    shoe.loft([[V((x*s,y*(1 if s==1 else .985),z)) for x,y in around] for z,s in ((-5.4,.97),(-5.25,1),(-4.55,1),(-4.4,.97))],['reddark','red','redlit'])
    def seams():
        shoe.cord([V((0,-y,z+.04)) for y,z in ((8.3,-3.1),(7.3,-2.62),(6.0,-2.18),(4.4,-1.52),(2.8,-.42),(1.4,.95))],.11,'red',n=6)
        for y0,y1,h,w in ((3.4,1.0,1.05,.24),(-1.2,-2.35,1.4,.2)):
            # A strap: from the sole up over the instep and down again, or round the heel.
            path = []
            for i in range(17):
                a = pi*i/16
                y = y0+(y1-y0)*sin(a)
                half, top = np.interp(y,[p[0] for p in form],[p[1] for p in form]), np.interp(y,[p[0] for p in form],[p[2] for p in form])
                path.append(V(((half+.05)*cos(a),-y,-4.4+(top+4.5)*max(0,sin(a))**.75)))
            shoe.cord(path,w,'red',n=6)
    shoe.drawn(.4,seams)
    return shoe


# ---- a gloved hand ---------------------------------------------------------------------------------------------------
def digit(solid, path, sizes, side, back, beside=(), folds=(), edge=0, tip=True):
    """A finger along path, sizes [(half breadth, half thickness)]. side points at the thumb, back away from the palm where it starts. beside names the sides
    on which another finger lies (1 the thumb's, -1 the little finger's): there a narrow band is dark, so that a line parts the two from every view, and has
    no ink. folds: the bands that are a crease on the palm side. edge: the side (1 or -1) that has the sheet's pale line along it."""
    # Round the finger from the middle of its back: a flat back and belly, and rounded sides.
    angles = (18,52,80,100,128,162,198,232,260,280,308,342)
    n, rings, start, frames = len(angles), [], len(solid.vertices), []
    for i,(p,(b,t)) in enumerate(zip(path,sizes)):
        on = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
        u = (side-on*side.dot(on)).normalized()
        v = u.cross(on)
        if v.dot(back)<0:
            v = -v
        back = v
        def at(d, more=1., p=p, u=u, v=v, b=b, t=t):
            c, s = cos(radians(d)), sin(radians(d))
            return p+(v*(c*t)+u*(s*b))*((abs(c)**2.4+abs(s)**2.4)**(-1/2.4)*more)
        frames.append(at)
        rings.append([at(d) for d in angles])
    def tone(i, j):
        if j in (1,2,3) and 1 in beside or j in (7,8,9) and -1 in beside:
            return 'seam'
        return 'seam' if i in folds and j in (4,5,6) else 'glove'
    solid.loft(rings,tone)
    for i in range(len(path)):
        for j,d in enumerate(angles):
            if 40<d<140 and 1 in beside or 220<d<320 and -1 in beside:
                k = start+i*n+j
                solid.marks.append((k,k+1,0))
    if edge:
        line = [at(58*edge,1.035) for at in frames[2:-1]]
        solid.drawn(0,lambda: solid.cord(line,[.02]+[.075]*(len(line)-2)+[.02],'rose',n=6))
    return frames


def shine(solid, points, wide, paint, across=None):
    """A light, drawn as a small lens over the points. They lie on the surface. across is the way its width runs, if they do not bend over the surface."""
    middle = len(points)//2
    ahead = (points[-1]-points[0]).normalized()
    bent = points[middle]-(points[0]+points[-1])/2
    across = across or ahead.cross(bent if bent.length>.02 else ahead.orthogonal()).normalized()
    path = smooth(points)
    widths = [wide*sin(pi*(.06+.88*i/(len(path)-1)))**.8 for i in range(len(path))]
    solid.drawn(0,lambda: leaf(solid,path,widths,across,paint,.35))


def jointed(root, along, inward, bones, bends):
    """The path of a bent finger from its knuckle, for digit: (points, which of them are joints, bands that fold)."""
    points, joints, folds, angle, p = [root-along*.7], [], [], 0, root
    way = lambda a: along*cos(a)+inward*sin(a)
    for bone,bend in zip(bones,bends):
        angle += radians(bend)
        near = .28 if bend>45 else .07
        k = len(points)
        joints.append(k)
        points += [p,p+way(angle)*bone*near,p+way(angle)*bone*.5,p+way(angle)*bone*.90]
        if near<.1:
            folds += [k-1,k] if k>1 else []
        p = p+way(angle)*bone
    points += [p,p+way(angle)*.30]
    return points, joints, folds


# ---- the tachi -----------------------------------------------------------------------------------------------------
BUTT = -10.8            # its pommel, mm behind the middle of his right fist
VEINS = [[(6.6,-.9),(8.6,.2),(10.0,-.5),(12.6,.45),(14.4,-.35),(17.2,.5),(19.0,-.45),(22.0,.35),(23.6,-.55),(27.0,.3),(28.8,-.6),(32.2,.25),(34.0,-.5),(37.2,.2),(39.4,-.45),(42.2,.05),(44.4,-.15)],
         [(12.6,.45),(15.2,.75),(16.6,.55)],[(14.4,-.35),(17.0,-.95),(18.8,-1.15)],[(22.0,.35),(24.6,.8),(26.2,.6)],[(23.6,-.55),(26.0,-1.0),(27.6,-1.15)],
         [(32.2,.25),(34.6,.65),(36.0,.5)],[(34.0,-.5),(36.2,-.85),(37.8,-1.0)]]


def curve(x):
    """How far the blade has bent up at x."""
    return (TIP[1]-1.3)*max(0,(x-GUARD)/(TIP[0]-GUARD))**1.8


def blade_edges(x):
    """The edge and the back of the blade at x, from its curve. It keeps its breadth and runs out in one long point."""
    t = (x-GUARD)/(TIP[0]-GUARD)
    point = max(0,(t-.86)/.14)
    low, high = -1.6+.15*t, 1.3
    return low+(high-.05-low)*point**2.1, high


def tachi():
    """+X from the middle of his right fist to the point, the edge on -Z. The point is TIP."""
    w = Shape()
    # The grip carries on the curve of the blade. A red cord is wound crosswise round it: the dark lines between its turns are two pairs of spirals, and leave
    # red diamonds down the middle of both flat sides.
    dip = lambda x: -.010*(x-GUARD)**2
    n, start, end = 22, BUTT+.6, GUARD-.7
    w.profile(V(),Y,Z,[(start+(end-start)*i/n,.92,1.12,-dip(start+(end-start)*i/n)) for i in range(n+1)],['red']*n,n=24)
    turn, steps = 4.2, 150          # mm along the grip for one turn of a spiral
    def cord():
        for way in (1,-1):
            for half in (0,1):
                path = []
                for i in range(steps+1):
                    x = start+.1+(end-start-.2)*i/steps
                    a = way*tau*x/turn+pi*half
                    path.append(V((x,.94*cos(a),dip(x)+1.14*sin(a))))
                w.cord(path,.10,'wine',n=6)
        # A light on each diamond.
        for k in range(-6,3):
            x = turn/4*(2*k+1)
            if start+.5<x<end-.5:
                for side in (-1,1):
                    shine(w,[V((x+d,side*y,dip(x)+z)) for d,y,z in ((-.52,.945,-.02),(-.18,.935,.16),(.20,.935,.16),(.54,.945,-.02))],.15,'redlit',Z)
    w.drawn(0,cord)
    w.profile(V(),Y,Z,[(BUTT-.5,.8,1.0,-dip(BUTT)),(BUTT-.2,1.1,1.32,-dip(BUTT)),(BUTT+.9,1.1,1.32,-dip(BUTT+.9)),(BUTT+1.1,.95,1.15,-dip(BUTT+1))],['gold','goldlit','gold'],n=14)
    # The round guard, a rim round a sunk face, and the collar.
    w.profile(V(),Y,Z,[(GUARD-.75,.9,1.2),(GUARD-.72,2.5,2.5),(GUARD-.68,2.62,2.62),(GUARD-.8,2.7,2.7),(GUARD-.72,3.35,3.35),(GUARD-.3,3.5,3.5),(GUARD+.15,3.35,3.35),(GUARD+.23,2.7,2.7),(GUARD+.11,2.62,2.62),(GUARD+.15,2.5,2.5),(GUARD+.18,1,1.3)],
              ['gold','golddark','golddark','goldlit','gold','gold','goldlit','golddark','golddark','gold'],n=28)
    w.profile(V(),Y,Z,[(GUARD+.1,.72,1.55),(GUARD+2.4,.66,1.5)],['gold'],bevel=.55)
    w.colors[-10:] = [('goldlit' if c=='gold' and k%2 else c) for k,c in enumerate(w.colors[-10:])]
    rings, count = [], 46
    for i in range(count+1):
        x = GUARD+2.2+(TIP[0]-GUARD-2.2)*i/count
        low, high = blade_edges(x)
        z, size = curve(x), high-low
        thick = min(1,size/1.6)
        rings.append([V((x,s*y*thick,z+low+size*h)) for s,y,h in ((-1,.12,0),(-1,.32,.25),(-1,.40,.62),(-1,.34,.90),(-1,.12,1),(1,.12,1),(1,.34,.90),(1,.40,.62),(1,.32,.25),(1,.12,0))])
    w.loft(rings,lambda i,j: ('edge','blade','bladedark','vein','bladedark','vein','bladedark','blade','edge','edge')[j])
    for side in (-1,1):
        for b,line in enumerate(VEINS):
            path = [(x,curve(x)+z*.9-.12+.7*max(0,(x-41)/6)**1.4) for x,z in line]
            rings = []
            for i,(x,z) in enumerate(path):
                (x0,z0), (x1,z1) = path[max(0,i-1)], path[min(len(path)-1,i+1)]
                size = hypot(x1-x0,z1-z0)
                wide = (.2 if b==0 else .15)*(.3 if i in (0,len(path)-1) and (b or i) else 1)
                ux, uz = -(z1-z0)/size*wide, (x1-x0)/size*wide
                y = side*.40*min(1,(blade_edges(x)[1]-blade_edges(x)[0])/1.6)
                rings.append([V((x-ux,y*.8,z-uz)),V((x,y+side*.13,z)),V((x+ux,y*.8,z+uz))])
            w.loft(rings,['vein']*len(rings))
    return w


def scabbard():
    """Black lacquer with a crimson cord, in the tachi's own axes, so the blade lies in it."""
    w = Solid()
    start, end, n = GUARD+.35, TIP[0]+1.6, 26
    rings = []
    for i in range(n+1):
        x = start+(end-start)*i/n
        size = 1 if i<n-1 else .86 if i==n-1 else .55
        z = curve(min(x,TIP[0]))
        rings.append([V((x,.86*size*cos(a),z-.1+1.82*size*sin(a))) for a in (tau*k/14 for k in range(14))])
    w.loft(rings,lambda i,j: 'gold' if i==0 else 'cord' if i in (n-2,n-1) else 'lacquerlit' if j in (2,3) else 'lacquer')
    for x,r in ((9.2,1.0),(10.1,1.0),(11.0,1.0),(18.6,1.0),(19.5,1.0)):
        w.cord([V((x,(.86+.12)*cos(a),curve(x)-.1+(1.82+.12)*sin(a))) for a in (tau*k/16 for k in range(16))],.42,'cord',n=6,loop=True)
    # The hangers up to his belt.
    w.cord([V((10,0,curve(10)+2)),V((8,.4,curve(8)+3.6)),V((5.6,.2,4.6))],.42,'cord',n=6)
    w.cord([V((19,0,curve(19)+2)),V((13,.6,curve(13)+3.8)),V((5.6,.2,4.6))],.42,'cord',n=6)
    return w


# ---- sode ----------------------------------------------------------------------------------------------------------
def comma(turn, r=1.38, size=.92, rim=2.42):
    """One of the three commas of the crest: a round head, and a tail that runs along the ring to a point."""
    head = [(r+size*cos(tau*i/16),size*sin(tau*i/16)) for i in range(16)]
    outer = [(rim*cos(radians(d)),rim*sin(radians(d))) for d in range(-4,101,8)]
    inner = [((r-size*.35+(rim-r+size*.35)*max(0,(d-12)/88)**.62)*cos(radians(d)),(r-size*.35+(rim-r+size*.35)*max(0,(d-12)/88)**.62)*sin(radians(d))) for d in range(92,3,-8)]
    c, s = cos(radians(turn)), sin(radians(turn))
    return [[(x*c-z*s,x*s+z*c) for x,z in part] for part in (head,outer+inner)]


def sode():
    """A shoulder plate with the three-comma crest over a second, laced one. x across, -y outward, z down from its upper edge. Both are bent round the arm, and
    the upper edge comes in over the shoulder."""
    flat = Shape()
    low, half = -9.0, 5.0
    shape = [(-half-.15,low),(-half*.5,low-.28),(0,low-.36),(half*.5,low-.28),(half+.15,low),(half-.15,-3.7),(half+.5,-3.3),(half+.45,-2.7),(half-.1,-2.6),(half-.5,-1.5),(half-1.6,-.3),(half-3.1,.6),(0,.95),
             (-half+3.1,.6),(-half+1.6,-.3),(-half+.5,-1.5),(-half+.1,-2.6),(-half-.45,-2.7),(-half-.5,-3.3),(-half+.15,-3.7)]
    inner = [(-half+.75,low+1.15),(-half*.45,low+.92),(0,low+.86),(half*.45,low+.92),(half-.75,low+1.15),(half-.95,-3.4),(half-1.2,-2.0),(half-2.1,-1.05),(half-3.4,-.35),(0,-.1),
             (-half+3.4,-.35),(-half+2.1,-1.05),(-half+1.2,-2.0),(-half+.95,-3.4)]
    panel(flat,shape,'red',[('plate',inner)],cell=.9,lift=(0,.5),back=dict(red='reddark',plate='clothdark'))
    centre = -5.0
    def crest():
        ring = [(2.75*cos(tau*i/36),centre+2.75*sin(tau*i/36)) for i in range(37)]
        stroke(flat,ring,.2,'red',lift=.48,thick=.14)
        for turn in (90,210,330):
            for part in comma(turn,1.28,.86,2.26):
                panel(flat,[(x,z+centre) for x,z in part],'red',cell=.7,lift=(.48,.64))
        for x in (-half+1.35,half-1.35):
            rivet(flat,x,low+1.7,.48,.2)
        # Light on the border where it turns over the shoulder.
        stroke(flat,smoothed([(-half+1.1,-1.3),(-half+2.4,-.15),(0,.42),(half-2.4,-.15),(half-1.1,-1.3)],3),[.03]+[.16]*15+[.03],'redlit',lift=.48,thick=.08)
    flat.drawn(0,crest)
    # The lower lame comes out from under the first and stands a little further off the arm.
    second = [(-4.75,-13.7),(-2.4,-14.0),(0,-14.1),(2.4,-14.0),(4.75,-13.7),(4.25,-8.4),(-4.25,-8.4)]
    panel(flat,second,'red',[('plate',[(-4.05,-12.65),(-2.1,-12.88),(0,-12.95),(2.1,-12.88),(4.05,-12.65),(3.7,-8.5),(-3.7,-8.5)])],cell=.9,lift=(-.6,-.18),back=dict(red='reddark',plate='clothdark'))
    def laces():
        for x in (-2.5,-.85,.85,2.5):
            stroke(flat,[(x*.93,-9.2),(x,-12.8)],.07,'seam',lift=-.19,thick=.05)
            stroke(flat,[(x*.93+.28,-9.6),(x+.3,-12.5)],[.02,.08],'reddark',lift=-.19,thick=.06)
        for x in (-3.3,-1.65,.0,1.65,3.3):
            rivet(flat,x,-12.35,-.2,.19)
    flat.drawn(0,laces)
    for i,p in enumerate(flat.vertices):
        x = max(-5.6,min(5.6,p.x*.96))
        over = max(0,(p.z+3.2)/3.2)
        flat.vertices[i] = V((6.1*sin(p.x*.96/6.1),p.y+5.6-sqrt(5.6**2*1.02-x*x*.92)+over**2*1.1-.05*max(0,-9.5-p.z),p.z-over**2*.35))
    return flat


# ---- the skirt, flat -----------------------------------------------------------------------------------------------
LONG = 48.                              # from the belt to the lowest rags, mm
PANELS = dict(front=(13,52,0.,8.6), side=(50,97,8.6,17.6), back=(95,150,17.6,26.))    # of one side: from and to, degrees round from ahead, and the same in mm
ROWS = [(-.5,3.5,.13),(2.9,7.0,.13),(6.4,10.6,.13),(9.9,14.6,.62),(13.9,20.6,.78)]     # of plates: top, bottom, breadth of the red edge
HALF = .55              # how far the plates of one panel reach past its edge, so that no seam shows until a thigh parts them


def seamless(flat, x0, x1, first, last):
    """No ink on the edges at which a panel only meets the next."""
    ink = flat.ink
    for i,p in enumerate(flat.vertices):
        if p.x<x0+.35 and not first or p.x>x1-.35 and not last:
            ink[i] = 0
    return ink


def skirt_plates(name):
    """One hanging panel of five laced plates, each a curved lame that lies over the next. With the panels beside it they read as one band round him."""
    _, _, start, end = PANELS[name]
    flat, wide = Shape(), end-start
    first, last = name=='front', name=='back'
    x0, x1 = (.05 if first else -HALF*.5), wide+(0 if last else HALF)
    nx = 12
    for top,bottom,lip in ROWS:
        rise = lambda z: .55+1.05*max(0,(z-top)/(bottom-top))**1.4
        middle = (top+bottom)/2
        steps = [(top,rise(top)-.3),(top+.05,rise(top)),(middle,rise(middle)),(bottom-lip,rise(bottom-lip)),(bottom-lip+.02,rise(bottom)+.07),
                 (bottom,rise(bottom)+.07),(bottom,rise(bottom)-.35),(middle,rise(middle)-.4)]
        tones = ('plate','plate','plate','red','red','reddark','clothdark','clothdark')
        flat.loft([[V((x0+(x1-x0)*i/nx,-l,-z)) for z,l in steps] for i in range(nx+1)],lambda i,j: tones[j])
        level = lambda x,z: rise(-z)
        broad = lip>.3
        def fine():
            down = [-(top+.55+(bottom-lip-top-.5)*i/4) for i in range(5)]
            # Only the two broad plates have a border up their free ends.
            for x,outer in ((x0,first),(x1,last)):
                if outer and broad:
                    stroke(flat,[(x+(lip*.42 if x==x0 else -lip*.42),z) for z in down],lip*.42,'red',lift=level,thick=.08)
            count = 3
            for c in range(count):
                x = wide*(c+.5)/count
                stroke(flat,[(x-wide/count*.5+.15,z) for z in down],.055,'seam',lift=level,thick=.04)
                stroke(flat,[(x-wide/count*.5+.40,z) for z in down[1:]],[.02,.05,.07,.08],'reddark',lift=level,thick=.04)
                rivet(flat,x,-(bottom-lip-.42),rise(bottom-lip)-.02,.17,'red')
        flat.drawn(0,fine)
    out = Flat(flat,wide,LONG)
    out.ink = seamless(flat,x0,x1,first,last)
    return out


def clouds(flat, spots, wide, paint, lift):
    """Scrolls of cloud: [(x, z, radius, way)], way 1 curls to the right."""
    for x,z,r,way in spots:
        path = arc(0,0,r,205,-20,14)+arc(r*.42,-r*.06,r*.56,-10,-300,14,end=r*.16)
        stroke(flat,[(x+way*px,z+pz) for px,pz in path],wide,paint,lift=lift,thick=.16)


def inside(points, x0, x1):
    """The part of a flat line between x0 and x1."""
    out = []
    for a,b in zip(points,points[1:]):
        for i in range(12):
            p = a[0]+(b[0]-a[0])*i/12, a[1]+(b[1]-a[1])*i/12
            if x0<=p[0]<=x1:
                out.append(p)
    return out+([points[-1]] if x0<=points[-1][0]<=x1 else [])


def skirt_cloth(name):
    """The long red-bordered cloth under one panel of plates. In front and at the side it is one pointed piece whose front edge falls away backward, and behind it
    a second one. Torn dark cloth hangs under both."""
    _, _, start, end = PANELS[name]
    flat, wide = Shape(), end-start
    tears = dict(front=((4.4,-43.4,0),),side=((3.4,-46.6,1),(7.6,-43.6,0)),back=((2.6,-45.2,0),(6.2,-48.,1)))[name]
    rags = [(wide+.5,-26),(-.3,-26),(-.3,-36.5)]
    for x,low,lit in tears:
        rags += [(x-2.0,low+6.4),(x-1.1,low+3.6),(x-.1,low+1.2),(x+.5,low),(x+.7,low+2.4),(x+1.5,low+6.4)]
    rags.append((wide+.5,-37))
    panel(flat,rags,'capelow',cell=1.6,lift=(-.65,-.3),back=dict(capelow='lining'))
    # Its outline, in mm round the whole of one side.
    if name=='back':
        front = lambda z: 18.6+2.6*max(0,(-z-20)/18)**1.2
        rear, hem = lambda z: 26.+.6*max(0,(-z-20)/20), lambda x: -36.6-7.4*max(0,(x-20.5)/6)**1.15
    else:
        front = lambda z: .35+4.2*max(0,(-z-21)/15)**1.25
        rear, hem = lambda z: 17.4+2.2*max(0,(-z-20)/20)**1.1, lambda x: -34.8-8.8*max(0,(x-4.0)/15.2)**1.15
    x0, x1 = start-(.0 if name=='front' else .1), end+(.1 if name=='front' else 2.6 if name=='side' else .8)
    def outline(inset, down):
        """The part of the piece between the panel's own edges, its borders moved in by so much."""
        a = lambda z: max(x0,front(z)+inset)
        b = lambda z: min(x1,rear(z)-inset*.45)
        zs = [-17-(k*17.6/10) for k in range(11)]
        left = [(a(z),z) for z in zs]
        xs = [left[-1][0]+(b(-40)-left[-1][0])*k/9 for k in range(10)]
        bottom = [(x,hem(x)+down) for x in xs]
        right = [(b(z),z) for z in [-17-(k*21./10) for k in range(10)]][::-1]
        return [(x-start,z) for x,z in left+bottom+right]
    border = 1.25
    panel(flat,outline(0,0),'red',[('cloth',[(x,z+(.0 if z<-17.05 else .05)) for x,z in outline(border,border*1.1)])],cell=1.3,lift=(-.15,.25),back=dict(red='reddark',cloth='clothdark'))
    # A fine line runs along inside the border, with the sheet's small knot at the corner.
    def trim():
        line = []
        for k in range(9):
            z = -20-13.2*k/8
            line.append((front(z)+border+.85,z))
        if name!='side':
            corner = line[-1]
        line += [(x,hem(x)+border+.95) for x in [line[-1][0]+.3+(x1+3-line[-1][0])*k/14 for k in range(1,15)]]
        line = [(x-start,z) for x,z in line if x0<=x<=min(x1,rear(z)-.5)]
        if len(line)>2:
            stroke(flat,line,.12,'red',lift=.27,thick=.14)
        if name!='side':
            stroke(flat,arc(corner[0]-start+.9,corner[1]-.1,.75,180,0,8),.1,'red',lift=.27,thick=.14)
            rivet(flat,corner[0]-start+.9,corner[1]+.0,.22,.24)
    flat.drawn(0,trim)
    out = Flat(flat,wide,LONG)
    out.ink = seamless(flat,x0-start,x1-start,name!='side',name!='front')
    return out


def cloud_panel(name):
    """The black panel with the band of clouds, between the plates and the cloth: a slanting piece that ends in a point behind."""
    _, _, start, end = PANELS[name]
    flat, wide = Shape(), end-start
    front, rear = lambda z: .5+1.0*max(0,(-z-19)/7), lambda z: 17.2+3.4*max(0,(-z-19)/14)
    low = lambda x: -25.4-8.2*max(0,(x-1.4)/19.2)**1.05
    x0, x1 = (0,end+.15) if name=='front' else (start-.15,end+3.2)
    a, b = (lambda z: max(x0,front(z))), (lambda z: min(x1,rear(z)))
    zs = [-16-k*1.05 for k in range(9)]
    left = [(a(z),z) for z in zs]
    xs = [left[-1][0]+(b(-33.4)-left[-1][0])*k/8 for k in range(9)]
    bottom = [(x,low(x)) for x in xs]
    right = [(b(z),z) for z in [-16-k*1.9 for k in range(9)]][::-1]
    move = lambda pts: [(x-start,z) for x,z in pts]
    panel(flat,move(left+bottom+right),'clothlit',cell=1.3,lift=(.3,.62),back=dict(clothlit='clothdark'))
    def scrolls():
        edge = [(x,z+.34) for x,z in bottom]
        if name=='front':
            edge = [(x+.32,z) for x,z in left]+edge
        else:
            edge = edge+[(x-.32,z) for x,z in right if z>-31.5]
        stroke(flat,move(edge),.24,'cloud',lift=.61,thick=.08)
        # One chain of clouds along the slant, cut where the panels meet.
        puffs = [(3.2,-21.0,1.55),(6.4,-22.3,1.95),(10.2,-24.6,1.9),(13.6,-26.2,1.5),(17.0,-28.4,1.75)]
        for x,z,r in puffs:
            path = arc(x,z,r,215,-25,18)+arc(x+r*.42,z-r*.08,r*.54,-15,-300,16,end=r*.13)
            for run in runs(path,x0,x1):
                stroke(flat,move(run),.15,'cloud',lift=.61,thick=.06)
        for (x,z,r),(x2,z2,r2) in zip(puffs,puffs[1:]):
            for run in runs([(x+r*.85,z-r*.5),((x+x2)/2,(z+z2)/2-r*.55),(x2-r2*.82,z2-r2*.55)],x0,x1):
                stroke(flat,move(run),.13,'cloud',lift=.61,thick=.06)
    flat.drawn(0,scrolls)
    out = Flat(flat,wide,LONG)
    out.ink = seamless(flat,x0-start,x1-start,name=='front',name!='front')
    return out


def runs(path, x0, x1):
    """The stretches of a flat line between x0 and x1."""
    fine = [(a[0]+(b[0]-a[0])*i/3,a[1]+(b[1]-a[1])*i/3) for a,b in zip(path,path[1:]) for i in range(3)]+[path[-1]]
    out = [[]]
    for p in fine:
        if x0<=p[0]<=x1:
            out[-1].append(p)
        elif out[-1]:
            out.append([])
    return [run for run in out if len(run)>1]


def smoothed(path, times=1):
    """Catmull-Rom midpoints of a flat path."""
    pts = [V((x,0,z)) for x,z in path]
    for _ in range(times-1):
        pts = smooth(pts)
    return [(p.x,p.z) for p in pts]


APRON = (9.,25.)
def apron_cloth():
    """Two pointed ends of the hakama's front, between the plates."""
    flat = Solid()
    for x0,x1,z0,z1,lift in ((0,4.9,-22.4,-24.8,.0),(4.1,9.,-24.8,-22.4,.45)):
        panel(flat,[(x1,0),(x0,0),(x0,z0),(x1,z1)],'cloth',[('clothdark',[(x0+1.4,-6),(x0+1.9,-6),(x0+2.7,(z0+z1)/2+1.5)])],cell=1.6,lift=(lift,lift+.4),back=dict(cloth='clothdark'))
    return Flat(flat,*APRON)


# ---- the cape, flat ------------------------------------------------------------------------------------------------
# Traced from the owner's back view (sides/back.png), in its pixels: his right half of the cape, seen from behind.
FLAME = [(620,682),(641,745),(644,764),(644,786),(637,808),(629,814),(620,812),(615,807),(609,793),(608,770),(610,764),(602,789),(602,814),(608,839),(621,865),(619,851),(622,847),
         (626,847),(639,858),(650,877),(658,904),(658,935),(652,951),(642,959),(633,958),(621,948),(601,920),(575,904),(566,892),(575,909),(593,932),(603,952),(611,985),(614,1028),
         (607,1035),(599,1036),(592,1033),(583,1023),(577,1006),(577,987),(583,970),(568,991),(562,1007),(560,1041),(571,1073),(570,1062),(573,1058),(577,1058),(586,1066),(592,1077),
         (597,1096),(597,1119),(585,1151),(554,1194),(539,1233),(538,1244),(545,1221),(554,1202),(564,1187),(579,1171),(589,1164),(596,1165),(600,1174),(600,1182),(595,1197),(603,1189)]
TONGUES = [(619,1162),(631,1124),(640,1104),(654,1090),(662,1091),(670,1101),(674,1118),(673,1142),(681,1123),(687,1093),(685,1065),(674,1042),(668,1017),(670,994),(679,980),(688,978),(694,981),
           (708,997),(723,1033),(727,1057),(726,1065),(730,1049),(730,1004),(725,983),(716,960),(727,969),(737,987),(731,967),(699,906),(705,925),(704,930),(698,928),(688,918),(678,903),
           (663,866),(657,838),(658,811),(661,803),(670,797),(681,805),(691,820),(698,838),(700,851),(700,826),(695,804),(686,780),(658,727),(662,738),(661,748),(643,724)]
CAPE = (40.,57.)        # its nominal width and its length


def cape_cloth():
    flat = Solid()
    top, hem = 483, 1244
    def spot(p, side):
        wide = 138+(p[1]-top)*.145
        return side*(p[0]-517)/wide*CAPE[0]/2, -(p[1]-top)/(hem-top)*CAPE[1]
    # The outer edge is the flame's own from its first tongue down to the hem.
    edge = [(655,483),(657,560),(660,640),(664,690)]+[(686,780)]+TONGUES[:-6][::-1][:0]
    outer = list(reversed(TONGUES))         # from the first tongue down
    hemline = [(603,1189),(595,1197)]+FLAME[-3:-13:-1][:0]
    lower = list(reversed([p for p in FLAME[FLAME.index((538,1244)):FLAME.index((603,1189))]]))
    side = lambda s: [spot(p,s) for p in edge[:4]+outer[5:]+[(603,1189)]+lower]
    middle = [(533,1216),(530,1176),(525,1150)]
    right = side(1)+[spot(p,1) for p in middle]
    left = [spot(p,-1) for p in reversed(middle)]+list(reversed(side(-1)))
    outline = right+[spot((517,1141),1)]+left
    shapes = []
    # Folds from the shoulders, and the red of the storm showing through at the hem.
    for s in (-1,1):
        for x0,x1,y0,y1,w in ((548,556,600,1000,5),(585,600,560,860,6),(630,640,540,700,5),(528,532,760,1090,4)):
            shapes.append(('capedark',[spot(p,s) for p in ((x0,y0),(x0+w,y0+30),(x1+w,y1-40),(x1,y1),(x1-w*.5,y1-60))]))
        shapes.append(('capelow',[spot(p,s) for p in ((518,1139),(521,1100),(527,1126),(534,1078),(541,1120),(549,1088),(560,1108),(575,1098),(584,1126),(572,1163),(554,1194),(539,1230),(534,1205),(529,1166))]))
        shapes.append(('flame',[spot(p,s) for p in FLAME+TONGUES]))
        shapes.append(('cape',[spot(p,s) for p in ((620,986),(628,994),(632,1005),(632,1016),(627,1027),(620,1010))]))
    panel(flat,outline,'cape',shapes,cell=1.7,lift=(0,.4),back=dict(cape='lining',capedark='lining',capelow='lining'))
    # Its middle bears the fold lines as a ripple of the cloth (cape()).
    return Flat(flat,*CAPE,from_x=-CAPE[0]/2)


# ---- the breast, flat: x mm across his front as it is seen from ahead, z mm above the deck in his bind pose -----------------------------------
HEIGHTS = [47.8,52.6,58.9,64.8,68.1,70.3,72.]        # of the sections of his trunk, standing
BREADTHS = [6.6,5.7,5.8,7.4,7.4,6.2,4.8]              # and how far each reaches to either side


def breast():
    """The crossed lapels with their red edges, the collar under them, a wisp of cloud, and the red-rimmed plate over the belt."""
    flat = Solid()
    px = lambda x,y: ((x-490)/14.3,(1433-y)/14.3)        # the owner's front view
    line = lambda *pts: smoothed([px(*p) for p in pts],3)
    # His right side goes under, his left side over it.
    panel(flat,[px(*p) for p in ((440,360),(470,372),(520,430),(505,480),(470,500),(432,470))],'clothlit',cell=1.6,lift=(-.3,.2))
    panel(flat,[px(*p) for p in ((534,366),(562,392),(556,440),(516,496),(478,552),(462,594),(418,594),(432,552),(462,490),(498,424))],'clothlit',cell=1.6,lift=(-.3,.45))
    for pts,w,l in ((((452,364),(474,392),(502,424)),.24,.25),(((432,440),(452,466),(474,490)),.24,.25),
                    (((532,368),(498,424),(462,490),(432,552),(418,594)),.29,.5),(((566,420),(530,476),(496,528),(470,570),(462,594)),.29,.5)):
        stroke(flat,line(*pts),w,'red',lift=l,thick=.25)
    # The grey edge of the under-collar.
    for pts in (((456,340),(474,366),(488,392)),((524,340),(508,364),(488,398))):
        stroke(flat,line(*pts),.17,'cloud',lift=.5,thick=.25)
    x, z = px(528,500)
    clouds(flat,[(x-.7,z-.5,1.25,-1),(x+1.3,z+.8,1.35,1)],.15,'cloud',.2)
    stroke(flat,line((500,532),(510,520),(520,514),(536,498),(556,484)),.15,'cloud',lift=.2,thick=.16)
    # The plate.
    plate = [px(*p) for p in ((470,592),(464,560),(478,546),(497,541),(516,546),(530,560),(524,592))]
    panel(flat,plate,'red',[('plate',[px(*p) for p in ((476,593),(471,563),(482,553),(497,549),(512,553),(523,563),(518,593))])],cell=1.2,lift=(-.2,1.0))
    return flat


# ---- the costume ---------------------------------------------------------------------------------------------------
SKIRT_LINKS, CAPE_CORDS, CAPE_LINKS = 10, 9, 12
REST = .10              # how far the skirt stands out at rest, radians
TASSELS = [22,46,110,155]               # of the kasa, degrees round from ahead, on both sides: as even as they can hang with his face free between the second and the third


class RaikonCostume(KuroeCostume):
    legs = 1.36         # his thighs are drawn longer than the rig's (render.py), so that belt, hem and boots stand where the sheet has them

    def __init__(self, rig, body, emission, who):
        self.outer, self.hand_axes = {}, {}
        ArmorCostume.__init__(self,rig,body,emission,who)
        for name,index in self.paint.items():
            ramp = next((n for n in self.materials[index].node_tree.nodes if n.type=='VALTORGB'),None)
            if not ramp:
                continue
            ends = ramp.color_ramp.elements
            if name in UNLIT:
                ends[0].color = (1,1,1,1)
            elif name.startswith(('red','sole','cord')):
                ends[0].color, ends[1].position = (.60,.60,.60,1), .3
            elif name.startswith(('hair','fur','rope','wrap')):
                ends[0].color, ends[1].position = (.66,.60,.68,1), .3
            else:
                ends[1].position = .28
        # The line round his face is the sheet's pale rose, along brow, nose, lips, chin and jaw. It fades out behind the ear and under the hat.
        mask = self.parts['Mask']
        hull = mask.modifiers['Ink contour']
        self.materials[self.paint['rose']].use_backface_culling = True
        hull.material_offset, hull.thickness = self.paint['rose']-self.paint['face'], -.40*self.ink
        at = [v.co-self.skull for v in mask.data.vertices]
        self.share(mask,np.array([round(min(1,max(0,(1.6-p.y-1.6*max(0,p.z-2.7)*.45)/2.2))*min(1,max(0,(9.3-p.z)/.9)),1) for p in at]))
        mesh = self.parts['Mask'].data
        mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))
        self.flats = dict(apron=apron_cloth(), cape=cape_cloth())
        self.flats.update({('plates',n):skirt_plates(n) for n in PANELS})
        self.flats.update({('cloth',n):skirt_cloth(n) for n in PANELS})
        self.flats.update({('clouds',n):cloud_panel(n) for n in ('front','side')})
        chest = breast()
        p = np.array([tuple(v) for v in chest.vertices])
        flat = self.flats['breast'] = Flat(chest,1,1)
        flat.v = 1-np.interp(p[:,2],HEIGHTS,range(7))/6
        flat.u = .5+np.degrees(np.arcsin(np.clip(p[:,0]/np.interp(p[:,2],HEIGHTS,BREADTHS),-.97,.97)))/200
        self.solid = dict(kasa=kasa(), knot=knot(), sode=sode(), scabbard=scabbard())
        self.points = {name:np.array([tuple(v) for v in s.vertices]) for name,s in self.solid.items()}
        self.weights = {}
        self.sheets = {}        # the skirt of this drawing, by side and panel
        self.steel = None       # where the tachi in his hand is, for the cloth to stay behind it

    # ---- meshes ----
    def lay(self, name, parent, points, model, line=INNER, contour=True):
        """A part from an array of points in the world. model holds its faces and colours, and never changes."""
        new = name not in self.parts
        ob = self.mesh(name,parent,points.tolist() if new else (),model.faces if new else (),model.colors if new else (),line)
        mat = self.rig.matrix_world@self.bone(parent).matrix
        turn = np.array(mat.to_quaternion().to_matrix())
        data = ob.data
        data.vertices.foreach_set('co',((points-np.array(tuple(mat.translation*1000)))@turn).astype(np.float32).ravel())
        if new:
            data.polygons.foreach_set('use_smooth',[True]*len(data.polygons))
            data.update()
            data.set_sharp_from_angle(angle=radians(38))
            self.share(ob,getattr(model,'ink',None))
        data.update()
        if contour:
            self.contour(name,V(turn[0]))
        return ob

    @staticmethod
    def share(ob, weights):
        """Tell the ink line of a mesh how much of it each vertex gets."""
        hull = ob.modifiers.get('Ink contour')
        if weights is None or not hull or not (weights<1).any():
            return
        group = ob.vertex_groups.new(name='ink')
        for w in sorted(set(weights.tolist())):
            group.add(np.where(weights==w)[0].tolist(),w,'REPLACE')
        hull.vertex_group = 'ink'

    def contour(self, name, away):
        """The outline of the whole of him: the same mesh once more, with a broad line, far behind him. away: the world's X in the part's own axes."""
        key = name+' contour'
        if key not in self.outer:
            ob = bpy.data.objects.new(key,self.parts[name].data)
            bpy.context.scene.collection.objects.link(ob)
            ob.parent = self.parts[name]
            hull = ob.modifiers.new('Ink contour','SOLIDIFY')
            hull.use_flip_normals, hull.use_rim, hull.material_offset, hull.thickness = True, False, 100, -OUTER*self.ink
            inner = self.parts[name].vertex_groups.get('ink')
            if inner and name!='Mask' and not name.endswith((' grip',' fist',' palm',' loose')):
                # What has no line of its own adds nothing to the outline either. A finger does.
                ob.vertex_groups.new(name='ink')
                hull.vertex_group = 'ink'
            self.outer[key] = ob
        self.outer[key].location = away*BEHIND

    def articulated(self, name, parent, solid, line=INNER):
        return self.lay(name,parent,np.array([tuple(v) for v in solid.vertices]),solid,line)

    def placed(self, name, parent, model, origin, turn, line=INNER):
        """A rigid model of self.solid, turned by a 3x3 matrix whose columns are its axes in the world."""
        points = self.points[model]@np.array(turn).T+np.array(tuple(origin))
        return self.lay(name,parent,points,self.solid[model],line)

    def fine(self, chains, columns, rows, travel):
        """Read simulated cords as a smooth sheet, without the travel of the body."""
        p = grid_of(chains)-np.array(tuple(travel))
        for axis,(count,fine) in enumerate(((p.shape[0],columns),(p.shape[1],rows))):
            key = count,fine
            if key not in self.weights:
                self.weights[key] = catmull(count,fine)
            p = np.moveaxis(np.tensordot(self.weights[key],p,axes=(1,axis)),0,axis)
        return p

    @staticmethod
    def on_deck(points, low=.7):
        """Loose cloth lies on the deck and not in it."""
        z = points[...,2]
        points[...,2] = np.where(z<low,low+.03*z,z)
        return points

    # ---- wind ----
    def blow(self, frame):
        """How hard it blows at a source frame."""
        value = lambda w: WIND[w] if isinstance(w,str) else w
        wind = self.clip.get('wind','calm')
        if not isinstance(wind,list):
            return value(wind)
        keys = sorted(dict(zip(self.clip['frames'],(value(w) for w in wind))).items())
        return keyed(keys,frame)[0] if len(keys)>1 else keys[0][1]

    def wave(self, frame, rate, phase=0.):
        """A wave of the wind. In a loop it comes round with the clip."""
        if self.clip.get('loop') and not self.clip.get('pendulum'):
            frames = self.clip['frames']
            whole = self.clip.get('period',max(frames)-min(frames)+1)
            rate = max(1,round(rate*whole/tau))*tau/whole
        return sin(rate*frame+phase)

    def fall(self):
        """Which way loose cloth hangs from his hips, and how far he is lying down, 0 to 1."""
        up = self.frame('Hips')@Z
        down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
        return down.normalized() if down.length>.2 else -up, 1-min(1,max(0,(up.z-.05)/.4))

    # ---- a drawing ----
    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        self.now = frame
        self.strength = self.blow(frame)
        s = self.strength
        # How far cloth leans back for each mm it falls, and how much it flutters.
        self.lean = (.08+2.5*abs(s)**1.25)*(1 if s>=0 else -1)
        self.flutter = .07+.42*abs(s)
        self.stack = self.sections()
        self.legs_now = {side:[self.position(side+n) for n in ('UpLeg','Leg','Foot')] for side in SIDES}
        self.skirt(frame,travel,speed,spin,draw)
        self.arms_now = self.reach_arms(frame) if draw else {side:(self.position(side+'Arm'),self.position(side+'ForeArm'),self.grip(side),None) for side in SIDES}
        self.hat_now = self.hat()
        self.sash(frame,travel,speed,spin,draw)
        self.cape(frame,travel,speed,spin,draw)
        self.ponytail(frame,travel,speed,spin,draw)
        self.ribbons(frame,travel,speed,spin,draw)
        self.tassels(frame,travel,speed,spin,draw)
        if not draw:
            return
        self.trunk()
        self.belts()
        self.headgear()
        self.mantle()
        for side in SIDES:
            self.leg(side)
            self.arm(side)
        self.wear_scabbard()
        # What is mounted once turns with its bone.
        for name in ('Mask','Right boot','Left boot'):
            bone = name.replace(' boot','Foot') if 'boot' in name else 'Head'
            self.contour(name,self.frame(bone).inverted()@X)
        for key,ob in self.outer.items():
            ob.hide_render = self.parts[key[:-8]].hide_render
        held, roll = self.held[0], radians(self.at_frame('roll',0,frame)) if self.held[0].at=='hand' else 0
        weapon = self.parts['Held weapon']
        weapon.rotation_mode, weapon.rotation_euler = 'XYZ', (roll,0,0)
        hull = weapon.modifiers['Ink contour']
        if not hull.vertex_group:
            self.share(weapon,held.solid.ink)
        hull.thickness = -.42*self.ink
        blade = self.sheath[1] if held.at=='back' else Matrix((radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim)),V(),V())).transposed()
        if held.at!='back':
            on = blade@X
            up = (Z*cos(radians(held.aim))-radial(-radians(held.yaw))*sin(radians(held.aim))).normalized()
            blade = Matrix((on,up.cross(on),up)).transposed()
        self.contour('Held weapon',Matrix.Rotation(-roll,3,'X')@(blade.transposed()@X))
        self.outer['Held weapon contour'].hide_render = held.at=='none'
        held.tip.location = (TIP[0]/10,-TIP[1]*sin(roll)/10,TIP[1]*cos(roll)/10)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.72*near,6.0)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a broad chest over a tied waist.
        return [(a+hips@V((0,0,-1.5)),hips,6.6,5.6,6.0), (a.lerp(b,.75),low,5.7,4.9,5.3), (c,mid,5.8,5.2,5.3),
                (d,high,7.4,6.4,6.1), (d.lerp(neck,.5),high,7.4,6.0,6.1), (d.lerp(neck,.84),high,5.2,4.3,5.0),
                (neck+high@V((0,0,.6)),high,3.3,3.0,3.3)]

    def at(self, k, deg, lift=0):
        return self.round_trunk(self.stack,k,radians(deg),lift)

    def trunk(self):
        n = 32
        rows = [6,5.6,5.2,4.8,4.4,4,3.6,3.2,2.8,2.4,2,1.6,1.2,.8,.4,0]
        body = Solid()
        body.loft([[self.at(k,360*j/n) for j in range(n)] for k in rows[::-1]],lambda i,j: 'clothdark' if i<4 else 'cloth')
        self.articulated('Robe','Spine1',body)
        fine = [6-6*j/30 for j in range(31)]
        grid = np.array([[tuple(self.at(k,-100+200*i/28)) for k in fine] for i in range(29)])
        flat = self.flats['breast']
        # Columns run from his right round to his left.
        spot = Drape(grid,1,1)
        self.lay('Breast','Spine1',flat.on(spot),flat)
        neck, head = self.position('Neck'), self.position('Head')
        throat = Solid()
        q = self.frame('Head')
        chest = self.frame('Spine2')
        top = head+q@(self.skull+V((0,-.2,2.6)))
        nape = head+q@(self.skull+V((0,.5,4.8)))
        throat.cord(smooth([neck-chest@Z*1.5,neck.lerp(top,.35)+chest@Y*.2,neck.lerp(top,.7),top,nape]),[2.7,2.4,2.15,2.05,2.0,2.05,2.2,2.6,2.8],'face',n=16)
        self.articulated('Throat','Neck',throat)
        # The collar stands up round his neck and is open at the throat, with a pale edge.
        collar, n = Shape(), 26
        middle = neck+chest@V((0,.1,.2))
        def ring(i, up, more):
            a = radians(20+320*i/(n-1))
            open_ = min(1,min(i,n-1-i)/5)
            return middle+chest@V(((2.95+more+.35*up)*sin(a),-(3.15+more+.35*up)*cos(a),-1.4+up*(3.1+.9*open_-.6*(1-open_))))
        collar.loft([[ring(i,0,.0),ring(i,0,.4),ring(i,.92,.4),ring(i,1,.42),ring(i,1,.12),ring(i,.92,.05)] for i in range(n)],
                    lambda i,j: ('cloth','cloth','cloud','cloud','clothdark','clothdark')[j])
        self.articulated('Collar','Neck',collar)

    # ---- ropes ----
    WHITE, RED = 1.72, 1.34         # the sections of his trunk they lie on

    def belts(self):
        # Each is three fat strands laid round each other, so that every turn of a strand is one slanting link of the rope.
        count, strands = 126, 3
        for name,k,lift,thick,turns,paints in (('White rope',self.WHITE,1.25,.72,9,('hairlit','rope','ropeshade')),('Red rope',self.RED,1.3,.68,-11,('redlit','red','reddark'))):
            belt = Solid()
            for s in range(strands*2):
                # Every second one is the dark line between two strands.
                line, path = s%2, []
                for i in range(count):
                    deg = 360*i/count
                    here = self.at(k,deg,lift)
                    out = (self.at(k,deg,lift+1)-here).normalized()
                    up = (self.at(k+.12,deg,lift)-self.at(k-.12,deg,lift)).normalized()
                    a = tau*(turns*i/count+s/strands/2)
                    off = 1.19 if line else .75
                    path.append(here+out*(thick*off*cos(a))+up*(thick*off*1.12*sin(a)))
                belt.cord(path,.15 if line else thick,lambda i,j,p=paints,line=line: 'seam' if line else p[1],n=6 if line else 12,loop=True)
            self.articulated(name,'Hips',belt)
        # A black band between and under them.
        belt = Solid()
        belt.loft([[self.at(k,360*j/32,lift) for j in range(32)] for k,lift in ((self.RED-.25,.3),(self.RED-.22,1.0),(self.WHITE+.05,.95),(self.WHITE+.1,.3))],lambda i,j: 'clothdark')
        self.articulated('Belt','Hips',belt)
        # The bow.
        belt = Solid()
        here = self.at(self.RED,0,4.0)
        out = (self.at(self.RED,0,4)-self.at(self.RED,0,1)).normalized()
        up = (self.at(self.RED+.3,0)-self.at(self.RED-.3,0)).normalized()
        on = up.cross(out)*-1
        self.bow = here, out, up, on
        tones = lambda i,j: 'redlit' if j in (1,2) else 'reddark' if j in (5,6) else 'red'
        for way in (-1,1):
            loop = [here+on*way*(2.95+2.35*cos(t))+up*(-.35+1.65*sin(t)-.45*cos(t))+out*(.6+.4*sin(t*.5)) for t in (tau*i/40 for i in range(40))]
            belt.cord(loop,[.72+.2*sin(tau*i/80) for i in range(40)],tones,n=8,loop=True)
        belt.profile(here+out*.55,on,up,[(-1.1,1.2,1.5),(.9,1.4,1.8),(1.6,.95,1.3)] if on.cross(up).dot(out)>0 else [(1.1,1.2,1.5),(-.9,1.4,1.8),(-1.6,.95,1.3)],['red','redlit'],n=12)
        self.articulated('Bow','Hips',belt)

    # ---- skirt ----
    def leg_capsules(self, more=0., travel=V()):
        limbs = self.who['limbs']
        return [c for top,knee,foot in self.legs_now.values() for c in
                ((top+travel,knee+travel,limbs['thigh']*1.04+more),(knee+travel,knee.lerp(foot,.9)+travel,limbs['shin']*1.2+more))]

    def swings(self, around, root):
        """How far each cord of the skirt has to swing out to clear both legs, in radians from hanging, and how far along it they hold it up."""
        q, hip = self.frame('Hips'), self.position('Hips')
        inv = q.inverted()
        spots = []
        for top,knee,foot in self.legs_now.values():
            for i in range(9):
                spots.append((inv@(top.lerp(knee,.15+.85*i/8)-hip),5.0))
            for i in range(1,7):
                spots.append((inv@(knee.lerp(foot,.75*i/6)-hip),3.7))
        found = []
        for deg,start in zip(around,root):
            d, t = radial(radians(deg)), radial(radians(deg+90))
            at = inv@(start-hip)
            swing, hold = REST, 0.
            for p,r in spots:
                reach, drop = p.dot(d)-at.dot(d), at.z-p.z
                far = hypot(reach,drop)
                aside = max(0,abs(p.dot(t))-r*.5)
                if far<4 or far>30 or aside>6:
                    continue
                angle = atan2(reach,drop)+atan2(r+.6,far)
                angle = REST+(min(2.3,angle)-REST)*(1-aside/6)
                if angle>swing:
                    swing = angle
                if angle>.5:
                    hold = max(hold,(far+2.5)*(1-aside/6))
            found.append((swing,hold))
        n = len(found)
        return [(max(a[0],.5*a[0]+.25*(found[max(0,i-1)][0]+found[min(n-1,i+1)][0])),max(a[1],.5*a[1]+.25*(found[max(0,i-1)][1]+found[min(n-1,i+1)][1]))) for i,a in enumerate(found)]

    def hanging(self, root, d, swing, hold, long, links, frame, phase, flare=.0, stiff=0.):
        """The resting line of one cord of the skirt: out over the leg under it, and then down."""
        q = self.frame('Hips')
        up, out = q@Z, q@d
        down, lying = self.fall()
        path, step = [root], long/links
        for i in range(links):
            s = (i+.5)*step
            t = s/long
            free = min(1,max(0,(s-hold)/5)) if hold else 1.
            held = out*sin(swing)-up*cos(swing)
            loose = out*(sin(swing) if swing<.5 else .3)*(1-.35*t)*(1-.6*lying)+down*cos(min(.5,swing))
            aim = held.lerp(loose,free*(1-.35*max(0,1-swing))) if swing>.45 else loose
            blow = self.lean*max(0,t-stiff*.45)*.85+self.flutter*t*self.wave(frame,.34,phase-4.2*t)*.9
            aim = aim+Y*blow*(1-lying)+out*(.18*self.flutter*t*self.wave(frame,.47,phase*1.7-3.*t))
            path.append(path[-1]+aim.normalized()*step)
        return path

    def skirt(self, frame, travel, speed, spin, draw):
        """Three hanging panels on each side. Each is lifted as a whole by the thigh under it, and leaves the others where they hang."""
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            grids, pushes, lifts = {}, {}, {}
            for number,(name,(a,b,_,_)) in enumerate(PANELS.items()):
                middle = (a+b)/2
                degs = [a*sign,middle*sign,b*sign]
                roots = [self.at(self.RED-.05,deg,.75) for deg in degs]
                found = self.swings(degs,roots)
                swing, hold = max(s for s,_ in found), max(h for _,h in found)
                # At rest the panels meet edge to edge. A lifted one goes straight out over the thigh and keeps its breadth.
                square = min(1,max(0,(swing-.3)/.5))
                chains = []
                for c,(deg,root) in enumerate(zip(degs,roots)):
                    way = radial(radians(deg+(middle*sign-deg)*square))
                    guide = [p+travel for p in self.hanging(root,way,swing,hold,LONG,SKIRT_LINKS,frame,number*.5+c*.25+sign,stiff=1)]
                    chains.append(self.solve(f'Skirt {side} {name} {c}',guide,V((0,.10*speed,-.06+.05*speed)),.36,.64,(),.8))
                lifts[name] = swing
                if draw:
                    grids[name], pushes[name] = self.lifted(self.fine(chains,7,33,travel),sign,square)
            if not draw:
                continue
            names = list(PANELS)
            for k,name in enumerate(names):
                # A panel that is only eased out takes its neighbours along a little, so the skirt stays closed while he stands.
                push = pushes[name][0]
                for other in names[max(0,k-1):k+2]:
                    push = np.maximum(push,.92*np.minimum(pushes[other][0],5.))
                # Pushed out from the belt they stand on a wider ring, and spread to fill it.
                grid = grids[name]
                core = grid[3:4]
                grids[name] = core+(grid-core)*(1+push/8.5*pushes[name][2])[None,:,None]+pushes[name][1]*push[:,None]
            self.close(grids,lifts)
            for name,grid in grids.items():
                grid = outside(grid,sign,self.leg_capsules(1.3))
                sheet = Drape(self.on_deck(grid,1.0),sign,3)
                self.sheets[side,name] = sheet
                for layer,label in (('cloth','skirt cloth'),('clouds','cloud panel'),('plates','skirt plates')):
                    if (layer,name) in self.flats:
                        flat = self.flats[layer,name]
                        self.lay(f'{side} {label} {name}','Hips',self.on_deck(flat.on(sheet)),flat)

    def close(self, grids, lifts):
        """Two panels that hang alike meet at their edges, over the thigh if it comes between them. As one is lifted past the other they part."""
        names = list(grids)
        across = np.linspace(0,1,7)[:,None,None]
        for a,b in zip(names,names[1:]):
            keep = min(1,max(0,1-(abs(lifts[a]-lifts[b])-.35)/.4))
            if not keep:
                continue
            edge = shove((grids[a][-1:]+grids[b][:1])/2,self.leg_capsules(.9))
            # Smooth down its length, so a knee makes no notch.
            for _ in range(3):
                edge = edge+(np.roll(edge,1,1)+np.roll(edge,-1,1)-2*edge)*.25*np.r_[0,np.ones(edge.shape[1]-2),0][None,:,None]
            grids[a] = grids[a]+(edge-grids[a][-1:])*across**1.5*keep
            grids[b] = grids[b]+(edge-grids[b][:1])*(1-across)**1.5*keep
            for name in (a,b):
                # What a panel bends round is still outside it.
                out = shove(grids[name],self.leg_capsules(.5))
                grids[name] = grids[name]+(out-grids[name])*keep

    def lifted(self, grid, sign, square):
        """A panel at the breadth it was cut to, how far each of its rows has to move out for his legs, and which way that is."""
        middle = grid.shape[0]//2
        core = grid[middle:middle+1]
        off = grid-core
        size = np.maximum(1e-6,np.linalg.norm(off,axis=2,keepdims=True))
        grid = core+off*np.minimum(1,size[:,:1]*(1.05+(1.3-.9*square)*np.linspace(0,1,grid.shape[1])[None,:,None])/size)
        out = Drape(grid,sign,6).n.mean(0)
        out /= np.maximum(1e-6,np.linalg.norm(out,axis=1,keepdims=True))
        # Straight out through the limb, however deep in it the row is.
        need = exits(grid,out[None],self.leg_capsules(.8)).max(0)
        wide = np.max([np.roll(need,k) for k in (-2,-1,0,1,2)],axis=0)
        wide[:3] = need[:3]
        for _ in range(4):
            wide = np.convolve(np.pad(wide,1,'edge'),[.25,.5,.25],'valid')
        wide = np.maximum(wide,need)*np.minimum(1,np.arange(len(wide))/3)
        return grid, (wide,out[None],1-square)

    # ---- what hangs from the bow ----
    def sash(self, frame, travel, speed, spin, draw):
        """The front of the hakama, the two broad ends of the red sash over it, and a cord with its tassel in the middle."""
        bodies = self.leg_capsules(.2,travel)
        q = self.frame('Hips')
        degs = [-15,0,15]
        roots = [self.at(self.RED-.05,deg,.5) for deg in degs]
        found = self.swings(degs,roots)
        chains = []
        for c,(deg,root,(swing,hold)) in enumerate(zip(degs,roots,found)):
            guide = [p+travel for p in self.hanging(root,radial(radians(deg)),min(swing,1.2)*.8+.02,hold,APRON[1],7,frame,c*.5+2)]
            chains.append(self.solve(f'Apron {c}',guide,V((0,.1*speed,-.08)),.3,.68,bodies,.8))
        if draw:
            grid = self.on_deck(shove(self.fine(chains,9,17,travel),self.leg_capsules(.2)))
            front = Drape(grid,1,2)
            self.lay('Apron','Hips',self.on_deck(self.flats['apron'].on(front)),self.flats['apron'])
        ends = []
        for name,deg,long,links,phase in (('Sash R',-11,28,8,0.),('Sash L',11,28,8,1.1),('Cord',0,17.5,6,2.3)):
            root = self.at(self.RED-(.12 if deg else .22),deg*.45,1.7 if deg else 2.2)
            swing, hold = found[0 if deg<0 else 2 if deg>0 else 1]
            guide = [p+travel for p in self.hanging(root,radial(radians(deg)),min(1.2,swing)*.8+.10,hold,long,links,frame,phase)]
            chain = self.solve(name,guide,V((0,.14*speed,-.10+.05*spin)),.22,.74,self.leg_capsules(1.7,travel),.9)
            ends.append([p-travel for p in chain])
        if not draw:
            return
        for name,path,way in zip(('Right sash','Left sash'),ends[:2],(-1,1)):
            red = Solid()
            path = shove(np.array([tuple(p) for p in smooth(smooth(path))]),self.leg_capsules(1.7))
            # Over the plates, but from under the bow.
            path = [V(p) for p in path+(self.off_plates(path,1.0)-path)*np.clip(np.arange(len(path))/10-.2,0,1)[:,None]]
            n = len(path)
            fall = [(path[min(n-1,i+1)]-path[max(0,i-1)]).normalized() for i in range(n)]
            wide = [((q@X)-f*(q@X).dot(f)).normalized() for f in fall]
            out = [w.cross(f)*1 for w,f in zip(wide,fall)]
            out = [o if o.dot(q@Y)<0 or abs(o.dot(q@Y))<.2 and o.dot(q@Z)>0 else -o for o in out]
            # Three lengths of it, each coming out from under the one above.
            for t0,t1,w0,w1,lift in ((0,.36,.8,2.2,.9),(.30,.70,1.4,2.0,.45),(.64,1,1.3,1.8,.0)):
                rings = []
                for i in range(9):
                    t = t0+(t1-t0)*i/8
                    u = t*(n-1)
                    k = min(n-2,int(u))
                    f = u-k
                    p, w, o = path[k].lerp(path[k+1],f), wide[k].lerp(wide[k+1],f), out[k].lerp(out[k+1],f)
                    half = w0+(w1-w0)*(i/8)**.8
                    p = p+w*(way*(1.0+t*2.6))+o*lift
                    slant = fall[k]*(.5 if i==8 else 0)*way
                    fold = .28*min(1,i/2)
                    rings.append([p+w*half+slant,p+w*half*.45+o*(.38+fold)+slant*.45,p+w*half*.12+o*.34,p-w*half*.4+o*(.42+fold)-slant*.4,p-w*half-slant,p-o*.12])
                red.loft(rings,lambda i,j: ('red','red','reddark','red','red','reddark')[j])
            self.lay(name,'Hips',self.behind(self.on_deck(np.array([tuple(v) for v in red.vertices]))),red)
        cord = Solid()
        path = shove(np.array([tuple(p) for p in smooth(smooth(ends[2]))]),self.leg_capsules(2.2))
        path = [V(p) for p in path+(self.off_plates(path,1.0)-path)*np.clip(np.arange(len(path))/8-.4,0,1)[:,None]]
        cord.cord(path,.3,'red',n=6)
        self.tuft(cord,path[-1],(path[-1]-path[-3]).normalized(),1.0,['red','redlit','reddark'],8.6)
        self.lay('Cord','Hips',self.on_deck(np.array([tuple(v) for v in cord.vertices])),cord)

    def tuft(self, solid, root, way, size, paints, long=4.8, ring=True):
        """A tassel: a bead, a collar and a skirt of threads."""
        main, lit, dark = paints
        u, v = axes(way,X if abs(way.x)<.8 else Y)
        s = size
        solid.profile(root,u,v,[(-.7*s,.35*s,.35*s),(-.3*s,.95*s,.95*s),(.5*s,1.0*s,1.0*s),(.95*s,.5*s,.5*s),(1.1*s,.5*s,.5*s),(1.15*s,.85*s,.85*s),(1.7*s,.85*s,.85*s),(1.75*s,.6*s,.6*s)],
                      [main,lit,main,dark,dark,main,dark],n=10)
        solid.profile(root,u,v,[(1.7*s,.62*s,.62*s),(2.6*s,.95*s,.95*s),(long*.75,1.2*s,1.2*s),(long,1.42*s,1.42*s),(long+.02,.3*s,.3*s)],
                      lambda i,j: dark if j%3==0 or i==3 else lit if j%3==1 else main,n=12)

    # ---- cape ----
    def cape(self, frame, travel, speed, spin, draw):
        """From his shoulder blades to his shins, wider as it falls. It never swings through his legs, his arms or the skirt."""
        q = self.frame('Hips')
        down, lying = self.fall()
        chest = self.frame('Spine2')
        back = q@Y
        hip, high = self.position('Hips'), self.position('Spine2')
        trunk = [(hip+travel,high+travel,8.2)]
        arms = [(a+travel,b+travel,r) for shoulder,elbow,hand,_ in self.arms_now.values() for a,b,r in ((shoulder.lerp(elbow,.25),elbow,4.2),(elbow,hand,3.6))]
        bodies = trunk
        limbs = self.leg_capsules(2.6)+[(a-travel,b-travel,r) for a,b,r in arms]
        if draw and self.clip.get('saya',True):
            at, turn = self.sheath
            bodies = bodies+[(at+turn@(X*10)+travel,at+turn@V((TIP[0],0,curve(TIP[0])))+travel,2.9)]
        level = V((back.x*.25,max(.4,back.y),0)).normalized() if lying<.7 else V()
        chains = []
        for c in range(CAPE_CORDS):
            s = 2*c/(CAPE_CORDS-1)-1            # -1 at his left edge, 1 at his right: seen from behind, left to right
            deg = 180+76*s
            root = self.at(4.45-.35*(1-s*s),deg,.7)
            out = q@radial(radians(180+64*s))
            guide = [root+travel]
            for i in range(CAPE_LINKS):
                t = (i+.5)/CAPE_LINKS
                gust = self.flutter*(self.wave(frame,.27,c*.55-5.2*t)+.5*self.wave(frame,.43,c*.9-7*t))
                aim = down+out*((.12+.38*abs(s)**1.5)*(1-lying))+(back*.5-Z*1.2)*lying*(1-t)
                aim += Z*(s*.34*min(1.8,max(0,abs(self.lean)-.2))*min(1,2*t)*(1-lying))      # his right edge flies higher, so a cape on the wind shows its breadth
                aim += level*((self.lean*(.35+.9*t)+gust*(.25+t))*(1-lying)+.5*speed*t)+(q@X)*(-s*.22*t)+Z*(.2*spin*t)
                guide.append(guide[-1]+aim.normalized()*(CAPE[1]/CAPE_LINKS))
            force = V((0,.03+.18*speed,-.06+.03*sin(frame*.3+c)))
            chains.append(self.solve(f'Cape {c}',guide,force,.2,.76,bodies,.7))
        if not draw:
            return
        grid = self.fine(chains,33,33,travel)
        # Folds that deepen toward the hem.
        sheet = Drape(grid,1,3)
        u = np.linspace(0,1,33)[:,None]
        v = np.linspace(0,1,33)[None,:]
        ripple = (.55*np.sin(u*31+.6)+.35*np.sin(u*17+2.2+v*1.5))*np.clip((v-.1)*1.3,0,1)*1.15
        grid = grid+sheet.n*ripple[...,None]
        grid = shove(grid,[(a-travel,b-travel,r) for a,b,r in bodies])
        # The outer face of the skirt: the plates stand further off its sheet than the cloth below them.
        skirt = np.concatenate([(sheet.p+sheet.n*np.where(np.arange(33)<15,2.2,1.)[None,:,None])[::2,::2].reshape(-1,3) for sheet in self.sheets.values()])
        # And the ropes round his waist.
        skirt = np.concatenate([skirt,np.array([tuple(self.at(k,deg,2.6)) for k in (self.RED,self.WHITE) for deg in range(90,271,15)])])
        for _ in range(2):
            grid = self.even(outside(grid,1,limbs,back,1,skirt))
        grid = outside(grid,1,limbs,back,1)
        grid = self.on_deck(self.behind(grid),.75)
        sheet = Drape(grid,1,2)
        self.lay('Cape','Spine1',self.on_deck(self.flats['cape'].on(sheet),.6),self.flats['cape'])

    def off_plates(self, points, gap):
        """Move points that would be in the plates or the cloth of the skirt out of them."""
        p = points.reshape(-1,3)
        for sheet in self.sheets.values():
            s, n = sheet.p[::2,::2].reshape(-1,3), sheet.n[::2,::2].reshape(-1,3)
            # The plates stand further off the sheet than the cloth below them.
            lift = np.tile(np.where(np.arange(0,sheet.p.shape[1],2)<sheet.p.shape[1]*.5,2.2,1.),len(range(0,sheet.p.shape[0],2)))
            d = p[:,None]-s[None]
            far = (d*d).sum(2)
            k = far.argmin(1)
            off = d[np.arange(len(p)),k]
            out = (off*n[k]).sum(1)
            near = np.clip(1.6-np.sqrt(far.min(1))/6,0,1)          # fades with the distance
            p = p+n[k]*(np.maximum(0,gap+lift[k]-out)*near)[:,None]
        return p.reshape(points.shape)

    @staticmethod
    def even(p):
        """Even out what was pushed."""
        m = np.pad(p,((1,1),(1,1),(0,0)),'edge')
        soft = (m[1:-1,1:-1]*4+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/8
        soft[:,0] = p[:,0]
        return soft

    # ---- head ----
    def hat(self):
        """Where the kasa sits: the middle of its rim and its turn. On a man who lies down, the deck pushes it over his face."""
        q, root = self.frame('Head'), self.position('Head')
        base = root+q@(self.skull+HAT)
        turn = q.to_matrix()
        for i in range(24):
            s = i/23
            lean = LEAN+s*1.25
            at = base+q@V((0,-4.5*s,2.5*s))
            whole = turn@Matrix.Rotation(lean,3,'X')
            low = min((at+whole@(radial(tau*k/16)*(BRIM+.2)-Z*.4)).z for k in range(16))
            if low>=1.:
                break
        return at, whole

    def tip(self, over=0.):
        """The place over the tip of the kasa where his hair comes out."""
        at, turn = self.hat_now
        return at+turn@V((0,BACK*PEAK,PEAK+over))

    def headgear(self):
        at, turn = self.hat_now
        self.placed('Kasa','Head','kasa',at,turn)
        self.placed('Hair band','Head','knot',self.tip(.35),turn)

    def ponytail(self, frame, travel, speed, spin, draw):
        """Three cords carry it: up out of the crown, over, and down his back to the belt. In a gale it flies out level."""
        at, turn = self.hat_now
        crown = self.tip(1.2)
        up, back, side = turn@Z, turn@Y, turn@X
        flat = V((back.x,back.y,0))
        flat = (flat.normalized()*.55+Y*.75).normalized() if flat.length>.2 else Y
        s = abs(self.strength)
        links, long = 12, 64.
        shoulders = [(self.position('Spine1')+travel,self.position('Neck')+travel,9.8),(self.position('LeftArm')+travel,self.position('RightArm')+travel,6.6),
                     (at+turn@(Z*2)+travel,at+turn@(Z*PEAK*.6)+travel,8.)]
        cords = []
        for c,(spread,reach,phase) in enumerate(((-1,.93,0.),(0,1.,.8),(1,.9,1.7))):
            guide = [crown+travel]
            for i in range(links):
                t = (i+.5)/links
                calm = keyed([(0,56),(.1,34),(.2,6),(.32,-30),(.48,-60),(.66,-80),(.80,-76),(.92,-42),(1,-12)],t)[0]
                storm = keyed([(0,52),(.12,30),(.3,8),(.6,-4),(1,-2)],t)[0]
                angle = calm+(storm-calm)*min(1,max(0,(s-.1)/.8))**.8
                angle += degrees(self.flutter)*.55*(.2+t)*self.wave(frame,.3,phase-5*t)+26*speed*t
                a = radians(angle)
                world = flat*cos(a)*(1 if self.strength>=0 else -.6)+Z*sin(a)
                own = back*cos(a)+up*sin(a)
                aim = own.lerp(world,min(1,.25+1.6*t))+side*(spread*(.17*(1-t)*(t>.02)-.05))
                guide.append(guide[-1]+aim.normalized()*(long*reach/links))
            force = V((0,.05+.12*speed,-.05+.12*spin))
            cords.append(self.solve(f'Hair {c}',guide,force,.17,.79,shoulders,1.2))
        if not draw:
            return
        cords = [smooth(smooth([p-travel for p in cord])) for cord in cords]
        n = len(cords[0])
        middle = [(cords[0][i]+cords[1][i]*2+cords[2][i])/4 for i in range(n)]
        ahead = [(middle[min(n-1,i+1)]-middle[max(0,i-1)]).normalized() for i in range(n)]
        wide = []
        for f in ahead:
            u = side-f*side.dot(f)
            wide.append(u.normalized() if u.length>.15 else (wide[-1] if wide else X))
        over = [f.cross(u) for f,u in zip(ahead,wide)]
        over = [o if o.dot(-Y*.3+Z)>0 or i>16 else -o for i,o in enumerate(over)]
        for i in range(1,n):
            if over[i].dot(over[i-1])<0:
                over[i] = -over[i]
        hair = Solid()
        read = lambda run,t: run[min(n-2,int(t*(n-1)))].lerp(run[min(n-2,int(t*(n-1)))+1],t*(n-1)-min(n-2,int(t*(n-1))))
        girth = lambda t: keyed([(0,1.3),(.08,2.5),(.22,3.9),(.45,3.6),(.7,2.4),(1,.9)],t)[0]
        # A core, so that nothing shows between the locks.
        rings = []
        for i in range(12):
            t = i/12*.8
            r = girth(t)*.62*(1 if i<11 else .1)
            p, u, o = read(middle,t), read(wide,t), read(over,t)
            rings.append([p+(u*cos(a)+o*sin(a)*.8)*r for a in (tau*k/10 for k in range(10))])
        hair.loft(rings,lambda i,j: 'hairshade')
        k = 0
        for row,(count,out,start) in enumerate(((5,.55,.0),(7,1.,.0),(5,.9,.10))):
            for i in range(count):
                k += 1
                a = tau*(i+.35*row+.3*noise(k))/count
                length = (.80,.95,1.)[row]*(.50+.50*noise(k+31)**.8)
                body, curl = 1.45+.8*noise(k+5), (noise(k+17)-.5)*2
                path = []
                steps = 9
                for j in range(steps):
                    f = j/(steps-1)
                    t = start+(length-start)*f
                    lean = cos(a)
                    p = read(cords[0],t).lerp(read(cords[2],t),.5+.45*lean) if abs(lean)>.35 else read(middle,t)
                    r = girth(t)*out*(1+.55*f**4)
                    p = p+read(wide,t)*(lean*r*.66+curl*2.*f**3)+read(over,t)*(sin(a)*r+(curl*2.6+sin(a)*1.6)*f**3)
                    path.append(p)
                paint = 'hairshade' if sin(a)<-.35 or noise(k+3)<.24 else 'hairlit' if noise(k+3)>.86 else 'hair'
                path = smooth(smooth(path))
                widths = [body*keyed([(0,.55),(.12,1.0),(.35,1.4),(.6,1.2),(.8,.75),(1,.03)],j/(len(path)-1))[0] for j in range(len(path))]
                leaf(hair,path,widths,read(wide,.4)*sin(a)*-1+read(over,.4)*cos(a),lambda i,j,paint=paint: 'hairshade' if j in ((3,4) if k%2 else (0,7)) else paint,.5)
        # Short locks burst up out of the tie and fall over again. One drops forward.
        lag = -self.velocity*.25
        blowing = Y*(self.lean*1.2)
        for i,(a,fan,long,w) in enumerate(((-34,.0,8.0,1.05),(-12,-.4,12.4,1.3),(0,.45,14.2,1.4),(12,-.1,16.4,1.6),(24,.55,15.8,1.5),(34,-.5,16.4,1.5),(46,.15,18.0,1.7),(58,-.3,16.8,1.6),(66,.65,14.6,1.4),(56,-.95,13.2,1.3),(40,1.0,13.0,1.3),(-20,.85,8.6,1.05),(-16,-.9,8.6,1.05))):
            r = radians(a)
            way = (up*cos(r)+back*sin(r)+side*fan*.6).normalized()
            bend = (back*(1. if a>-25 else -.9)-up*.75+side*fan*.35)
            sway = lag+blowing*(.5+.5*noise(i))+side*(.4*self.flutter*self.wave(frame,.5,i))
            path = [crown-way*.4+side*fan*.7,crown+way*long*.3,crown+way*long*.62+bend*long*.07+sway*.25,crown+way*long*.86+bend*long*.2+sway*.6,crown+way*long+bend*long*.40+sway]
            leaf(hair,smooth(smooth(path)),[w*keyed([(0,.8),(.25,1.08),(.5,.95),(.75,.52),(1,.02)],k_/16)[0] for k_ in range(17)],side,lambda i_,j,i=i: 'hairshade' if j in ((3,4) if i%2 else (0,7)) else 'hair' if i%4 else 'hairlit',.5)
        self.lay('Ponytail','Head',self.behind(self.on_deck(np.array([tuple(v) for v in hair.vertices]))),hair)

    def ribbons(self, frame, travel, speed, spin, draw):
        """The ends of the red cord that ties his hair: two stand up like ears, three stream behind him."""
        turn = self.hat_now[1]
        tie = self.tip(2.0)
        up, back, side = turn@Z, turn@Y, turn@X
        s = abs(self.strength)
        paths = []
        for c,(long,rise,spread,phase) in enumerate(((36,10,-1.,.4),(35,-4,1.,2.2),(29,-26,-.9,4.2))):
            root = tie+side*(spread*2.1)+back*.6
            guide, links = [root+travel], 11
            for i in range(links):
                t = (i+.5)/links
                angle = keyed([(0,40),(.22,rise+10),(.5,rise-6),(1,rise-10)],t)[0]*(1-.5*min(1,s))+(16+26*t+14*s)*self.wave(frame,.36,phase-8.6*t)+20*speed*t
                a = radians(angle)
                aim = (back*.35+Y*.75).normalized()*cos(a)*(1 if self.strength>=0 else -1)+Z*sin(a)+side*(spread*keyed([(0,.75),(.25,.45),(.4,.05),(1,.0)],t)[0])
                guide.append(guide[-1]+aim.normalized()*(long/links))
            chain = self.solve(f'Ribbon {c}',guide,V((0,.06+.1*speed,-.02+.1*spin)),.3,.74,(),1.)
            paths.append((c,smooth(smooth([p-travel for p in chain]))))
        if not draw:
            return
        red = Solid()
        for c,path in paths:
            n = len(path)
            wide = [keyed([(0,.28),(.12,.4),(.45,.62),(.75,1.0),(.9,.78),(1,.02)],i/(n-1))[0] for i in range(n)]
            rings = []
            for i,p in enumerate(path):
                f = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
                w = f.cross(X)
                turn_ = .8*sin(2.2*pi*i/(n-1)+c*1.4)
                w = (w.normalized() if w.length>.2 else Z)*cos(turn_)+X*sin(turn_)
                w = (w-f*w.dot(f)).normalized()
                o = f.cross(w)
                # Light on one half of the band and shade on the other, along a wandering fold.
                fold = .35+.3*sin(i*.2+c)
                rings.append([p+w*wide[i],p+w*wide[i]*fold+o*.07,p-w*wide[i],p+w*wide[i]*fold-o*.07])
            red.loft(rings,lambda i,j,c=c: ('reddark','red','red','reddark')[j])
        lag = -self.velocity*.12+Y*self.lean*.5
        for fan,ahead,long in ((-.62,-.55,7.4),(.5,-.1,6.6)):
            way = (up+side*fan+back*ahead).normalized()
            across = way.cross(back+side*.4).normalized()
            path = [tie+way*.4,tie+way*long*.35+side*fan*.6,tie+way*long*.7+side*fan*.6+lag*.4,tie+way*long-side*fan*1.1+lag]
            leaf(red,smooth(path),[.55,1.0,1.35,1.4,1.1,.6,.04],across,lambda i,j: 'redlit' if j in (0,1) else 'red' if j in (2,3,7) else 'reddark',.3)
        self.lay('Ribbons','Head',self.behind(self.on_deck(np.array([tuple(v) for v in red.vertices]))),red)

    def tassels(self, frame, travel, speed, spin, draw):
        """Eight hang from the rim of the kasa and two white ones from the ends of the fur, each on a cord of its own."""
        at, turn = self.hat_now
        hung = []
        for c,deg in enumerate([d for a in TASSELS for d in (a,-a)]):
            hung.append((f'Tassel {c}',at+turn@(radial(radians(deg))*(BRIM-.5)-Z*.45),5.2,c*1.7))
        for side,sign in (('Right',-1),('Left',1)):
            hung.append((f'{side} fur tassel',self.fur_end(sign),4.6,sign))
        red, white = Solid(), Solid()
        for name,root,long,phase in hung:
            links = 3
            guide = [root+travel]
            for i in range(links):
                t = (i+1)/links
                aim = -Z+Y*(min(.42,max(-.42,self.lean*.36))*(.5+t)+self.flutter*.32*self.wave(frame,.41,phase))+X*(self.flutter*.25*self.wave(frame,.33,phase*2))
                guide.append(guide[-1]+aim.normalized()*(long/links))
            chain = self.solve(name,guide,V((0,.16*speed,-.10)),.26,.80,(),.9)
            if not draw:
                continue
            path = [p-travel for p in chain]
            way = (path[-1]-path[-2]).normalized()
            if 'fur' in name:
                white.cord([path[0],path[0]+way*1.0],.3,'red',n=6)
                self.tuft(white,path[0]+way*1.7,way,.95,['red','redlit','reddark'],1.75)
                self.tuft(white,path[0]+way*2.9,way,.9,['fur','furlit','furshade'],6.3)
            else:
                red.cord([path[0]+Z*.6,path[1],path[2]],.24,'red',n=6)
                red.ring(path[1],way,(way.cross(Y) if abs(way.y)<.9 else X).normalized(),.5,.2,'redlit')
                self.tuft(red,path[2]-way*.6,way,.74,['red','redlit','reddark'],6.1)
        if draw:
            self.lay('Hat tassels','Head',self.on_deck(np.array([tuple(v) for v in red.vertices])),red)
            self.lay('Fur tassels','Spine2',self.on_deck(np.array([tuple(v) for v in white.vertices])),white)

    # ---- fur ----
    def fur(self, sign, s, t):
        """A point of the mantle: s runs from its open front (0) round one shoulder to the middle of his back (1), t from his neck to its lower edge."""
        q = self.frame('Spine2')
        neck = self.position('Neck')
        opening = 44-13*t
        a = radians(opening+(180-opening)*s)
        c, n = cos(a), sin(a)
        side = 'Left' if sign>0 else 'Right'
        shoulder, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
        arm = (elbow-shoulder).normalized()
        # A raised arm lifts its side of the fur.
        reach = q.inverted()@(shoulder-neck)
        lift = max(0,(q.inverted()@arm).z+.55)
        sides = reach+V((sign*-.5,.3,4.0+3.0*lift))
        inner = V((5.0*n*sign,-4.6*c+.7,1.5-2.0*max(0,c)-.6*max(0,-c)))
        flat = V((0,-8.1,-5.2)) if c>0 else V((0,9.4,-9.5))
        outer = V((sides.x*n*n,sides.y*n*n,sides.z*n*n))+flat*(c*c)+V((n*sign,-c,0))*(4.6*abs(2*n*c))
        middle = (inner+outer)*.5+V((n*sign*2.6,-c*2.3,3.2-1.5*max(0,c)-1.3*max(0,-c)))
        return neck+q@(inner*(1-t)**2+middle*(2*t*(1-t))+outer*t*t)

    def fur_end(self, sign):
        return self.fur(sign,.07,1.)+self.frame('Spine2')@V((0,-1.0,-2.6))

    def mantle(self):
        """White fur over both shoulders, open at his throat, longest down his back."""
        q = self.frame('Spine2')
        lag = -self.velocity*.22+Y*(self.lean*.55)
        fur = Solid()
        k = 0
        for sign in (-1,1):
            n = 14
            hide = [[self.fur(sign,i/(n-1),t) for i in range(n)] for t in (0,.25,.5,.75,.96)]
            neck = self.position('Neck')-q@Z*2
            under = [[p+(neck-p).normalized()*.9 for p in run] for run in hide]
            fur.loft([top+below[::-1] for top,below in zip(hide,under)],lambda i,j,n=n: 'fur' if j<n-1 else 'furshade')
            for row,(t,long,wide,count) in enumerate(((.98,8.6,1.45,17),(.74,8.4,1.5,15),(.48,7.4,1.5,12),(.22,6.2,1.45,9),(.02,2.8,1.1,6))):
                for i in range(count):
                    k += 1
                    s = min(1,max(0,(i+.25+.5*(row%2)*.8)/count+.02*(noise(k)-.5)))
                    if row==4:
                        s *= .72        # none at the nape: nothing white stands up against his neck
                    root = self.fur(sign,s,t)
                    on = (self.fur(sign,s,min(1,t+.1))-self.fur(sign,s,t-.1)).normalized()
                    around = (self.fur(sign,min(1,s+.04),t)-self.fur(sign,max(0,s-.04),t)).normalized()
                    out = around.cross(on)*(-1 if sign>0 else 1)
                    if out.dot(root-self.position('Spine2'))<0:
                        out = -out
                    # Longest behind, short where the sode begins.
                    size = long*(.8+.45*noise(k+3))*keyed([(0,.52),(.12,.62),(.22,.46),(.32,.26),(.52,.26),(.62,.9),(.72,1.25),(1,1.3)],s)[0]
                    size = max(size,3.4) if row in (1,2,3) else size
                    if row==4:
                        on = (out*.5+on).normalized()
                    way = (on+out*(.30 if row<3 else .22)+around*(.55*(noise(k+7)-.5))).normalized()
                    drop = -Z*(.5 if row<4 else -.2)
                    curl = around*(3.4*(noise(k+13)-.5))
                    path = [root-way*.9-out*.2,root+way*size*.35+out*.35,root+way*size*.7+out*.25+drop*.6+curl*.4+lag*.4,root+way*size+drop*1.6+curl*1.2+lag]
                    if row>1 and s>.5:
                        # Behind his neck it lies down.
                        path = [p-Z*max(0,(p-root).dot(q@Z)-.1)*(.9 if j else 0) for j,p in enumerate(path)]
                    paint = 'furshade' if noise(k+5)<(.30 if row in (0,4) else .14) else 'furlit' if noise(k+5)>.8 else 'fur'
                    slim = .72+.28*min(1,s*4)
                    leaf(fur,smooth(path),[wide*slim*f for f in (.95,1.02,.95,.8,.56,.28,.02)],around,lambda i,j,paint=paint: 'furshade' if j==(3 if k%2 else 0) else paint,.42)
        self.lay('Mantle','Spine2',self.behind(self.on_deck(np.array([tuple(v) for v in fur.vertices]))),fur)

    # ---- legs ----
    def leg(self, side):
        top, knee, ankle = self.legs_now[side]
        limbs = self.who['limbs']
        hip = self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        size = limbs['thigh']
        cloth = Solid()
        on = shin.normalized()
        path = [hip.lerp(top,.55)-thigh*.04,top.lerp(knee,.18),top.lerp(knee,.5),top.lerp(knee,.8),knee+(on-thigh.normalized())*.3,knee+on*2.0,knee+on*3.2]
        cloth.cord(smooth(path),[size*f for f in (.8,.92,1.0,1.04,1.04,1.03,1.0,.95,.9,.84,.76,.66,.5)],lambda i,j: 'clothdark' if j in (3,4,12) else 'cloth',n=18)
        self.articulated(side+' hakama',side+'UpLeg',cloth)
        # The greave: grey bands at knee and ankle, black between, with a straight shin and a calf behind it.
        u, v = axes(shin,self.frame(side+'Leg')@X)
        fore = v if v.dot(self.frame(side+'Leg')@Y)<0 else -v
        r, plate, n = limbs['shin'], Shape(), 28
        def spot(a, t, w, dip=0., calf=0.):
            front = max(0,cos(a))
            return knee+shin*t+on*(dip*front**3)+(u*(sin(a)*.92)+fore*(cos(a)*(1.02 if cos(a)>0 else 1.02+calf)))*(w*r)
        stations = [(.055,.95,1.1,0),(.065,1.10,1.1,0),(.085,1.13,1.1,0),(.095,1.10,1.1,0),(.17,1.07,1.5,.02),(.175,1.13,1.7,.02),(.225,1.10,1.7,.04),(.24,1.09,1.7,.04),(.245,.99,1.4,.06),
                    (.38,.97,0,.20),(.55,.88,0,.16),(.72,.74,0,.05),(.835,.68,0,0),(.84,.86,.3,0),(.86,.88,.4,0),(.915,.86,.7,0),(.93,.85,.8,0),(.935,.66,.6,0),(1.0,.72,0,0),(1.05,.60,0,0)]
        tones = ('red','red','red','iron','seam','iron','red','red','cloth','cloth','cloth','cloth','cloud','cloud','iron','cloud','cloud','cloth','cloth')
        plate.loft([[spot(tau*j/n,t,w,dip,calf) for j in range(n)] for t,w,dip,calf in stations],lambda i,j: tones[i])
        def seams():
            for a,w in ((0,.15),(1.75,.10),(-1.75,.10)):
                line = [spot(a,t,k,0,calf) for t,k,_,calf in stations[8:13]]
                plate.cord(smooth(line),w,'red',n=6)
        plate.drawn(0,seams)
        # A clasp on the outside.
        way = u if u.dot(self.frame('Hips')@X)*(-1 if side=='Right' else 1)>0 else -u
        spot = knee+shin*.36+(way*.80+fore*.62)*r
        plate.profile(spot,(way*.62-fore*.8).normalized(),on,[(-.4,1.1,.55),(.35,1.1,.55),(.6,.8,.35)] if (way*.62-fore*.8).cross(on).dot(way)>0 else [(.4,1.1,.55),(-.35,1.1,.55),(-.6,.8,.35)],['red','redlit'],bevel=.6)
        self.articulated(side+' greave',side+'Leg',plate)

    # ---- arms and the tachi ----
    def beside(self, side, p, wide, deep):
        """A hand or an elbow that would be inside his bulk or the plates, moved out to its side."""
        q, hip, sign = self.frame('Hips'), self.position('Hips'), -1 if side=='Right' else 1
        at = q.inverted()@(p-hip)
        ahead = at.y/deep
        if abs(ahead)<1 and -16<at.z<20:
            edge = min(1,(1-abs(ahead))*3,(at.z+16)/5,(20-at.z)/6)
            at.x += sign*max(0,wide*sqrt(1-ahead*ahead)-at.x*sign)*edge
        return hip+q@at

    def line(self, hand, blade, slide, held):
        """Points down the middle of the tachi, from its pommel to its point, along its curve."""
        x = np.linspace(BUTT,TIP[0],34)
        flat, roll = radial(-radians(held.yaw)), radians(self.at_frame('roll',0,self.now))
        up = (Z*cos(radians(held.aim))-flat*sin(radians(held.aim)))*cos(roll)
        return np.array(tuple(hand))+(x+slide)[:,None]*np.array(tuple(blade))+np.array([curve(v) for v in x])[:,None]*np.array(tuple(up))

    def room(self, line):
        """How far toward the camera the sword hand must move for the tachi to pass outside the skirt and the kasa, mm. The picture is flat, so nobody sees
        the hand move: only what covers what."""
        at, turn = self.hat_now
        hat = np.array([tuple(at+turn@(radial(tau*k/24)*r+Z*z+Y*(BACK*z))) for r,z in ((BRIM+.4,0),(BRIM*.66,PEAK*.4),(BRIM*.33,PEAK*.75)) for k in range(24)])
        need = 0
        for cloth,middle in ((np.concatenate([sheet.p.reshape(-1,3) for sheet in self.sheets.values()]),self.position('Hips').x),(hat,at.x)):
            side = min(1,max(0,(middle+3-line[8,0])/5))        # not when he carries it on the side away from us
            aside = np.sqrt(((line[:,None,1:]-cloth[None,:,1:])**2).sum(2))
            over = (line[:,0][:,None]-cloth[None,:,0]+2.6)*np.clip(2.6-aside/2,0,1)
            need = max(need,min(18,max(0,over.max()))*side)
        return need

    def behind(self, points):
        """Cloth, fur and hair that the tachi passes in front of give way to it: they are pressed back from the camera where it crosses them."""
        if self.steel is None:
            return points
        shape = points.shape
        p = points.reshape(-1,3)
        far = ((p[:,None,1:]-self.steel[None,:,1:])**2).sum(2)
        k = far.argmin(1)
        x = self.steel[k,0]
        near = np.clip(2.2-np.sqrt(far[np.arange(len(p)),k])/2.4,0,1)*(x<self.position('Spine2').x+2)
        p = p.copy()
        p[:,0] += np.maximum(0,x+1.1-p[:,0])*near
        return p.reshape(shape)

    def mouth(self):
        """The sheathed tachi: the middle of its grip and its axes in the world. It hangs at his left hip, edge down, and the deck levers it up."""
        q = self.frame('Hips')
        at = self.position('Hips')+q@V((8.6,-5.2,8.6))
        def turned(tilt):
            a = radians(-36+tilt)
            along = q@V((.10,cos(a),sin(a))).normalized()
            side = along.cross(q@V((0,-sin(a),cos(a)))).normalized()
            up = side.cross(along)
            return along, -side, up
        for tilt in sorted(range(-75,76,3),key=lambda t:abs(t)+.1*(t<0)):
            along, across, up = turned(tilt)
            if min((at+along*x+up*curve(max(GUARD,x))).z for x in (BUTT,GUARD,20,34,TIP[0]+2))>2.4:
                break
        # The plates push it outward.
        line = np.array([tuple(at+along*x+up*curve(max(x,GUARD))) for x in range(-8,49,3)])
        out, push = np.array(tuple(q@X)), 0
        for (side,_),sheet in self.sheets.items():
            if side=='Left':
                s, n = sheet.p[::2,::3].reshape(-1,3), sheet.n[::2,::3].reshape(-1,3)
                d = line[:,None]-s[None]
                far = np.sqrt((d*d).sum(2))
                lack = (3.6-(d*n[None]).sum(2))/np.maximum(.45,(n@out))[None]*np.clip(2.5-far/3.2,0,1)
                push = max(push,lack.max())
        at = at+q@X*min(9,push)
        low = min((at+along*x+up*curve(max(GUARD,x))).z for x in (BUTT,GUARD,20,34,TIP[0]+2))
        at = at+Z*max(0,2.4-low)
        return at, Matrix((along,across,up)).transposed()

    def reach_arms(self, frame):
        """Shoulder, elbow, hand and the way the grip runs through it, for each arm."""
        held = self.held[0]
        self.sheath = self.mouth()
        self.scabbard_way = None
        mode = self.at_frame('hands','auto',frame)
        held.world, self.steel = None, None
        blade, slide = V(), 0
        if held.at=='hand':
            blade, slide = self.level(held,self.at_frame('slide',0,frame))
            unit = self.rig.matrix_world.to_scale().x
            hand = (self.rig.matrix_world@self.bone('RightHand').matrix).to_quaternion()
            if not hasattr(held,'home'):
                held.home = held.rest.copy()
            self.push = V()
        elif held.at=='back':
            at, turn = self.sheath
            held.world = Matrix.LocRotScale(at/1000,turn.to_quaternion(),self.rig.matrix_world.to_scale())
        out = {}
        for side in ('Right','Left'):
            sign = -1 if side=='Right' else 1
            chest = self.frame('Spine2')
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder, haft = joint+chest@V((.8*sign,0,.3)), None
            upper, lower = (bend-joint).length, (hand-bend).length
            if side=='Right':
                if held.at=='hand':
                    free = self.beside(side,hand,13.4,10.5)
                    free = free-X*self.room(self.line(free,blade,slide,held))
                    self.steel = self.line(free,blade,slide,held)
                    self.push = free-hand
                    hand, haft = free, blade
                elif held.at=='back' and mode=='draw':
                    hand, haft = self.sheath[0].copy(), self.sheath[1]@X
                else:
                    hand = self.beside(side,hand,13.0,10.5)
            else:
                right = out['Right'][2]
                near, far = held.spec['hold']
                if mode=='draw':
                    hand, haft = self.sheath[0]+self.sheath[1]@(X*(GUARD+3.6)), self.sheath[1]@X
                    self.scabbard_way = haft
                elif held.at=='hand' and mode!='right':
                    # He keeps hold of the grip however far it has run through his hands.
                    want = max(near+slide,min(far+slide,(hand-right).dot(blade)))
                    want = want if abs(want)>4.6 else -4.6 if near+slide<=-4.6 else 4.6
                    spot = right+blade*want
                    if (mode=='both' or (hand-spot).length<11) and V((0,spot.y-shoulder.y,spot.z-shoulder.z)).length<=(upper+lower)*1.06:
                        hand, haft = spot, blade
                if haft is None:
                    hand = self.beside(side,hand,13.0,10.5)
            elbow = self.bent(shoulder,bend+chest@V((.8*sign,0,0)),hand,upper*1.02,lower*1.02)
            if haft is None or side=='Right' and held.at=='hand':
                elbow = self.beside(side,elbow,11.4,8.5)
            out[side] = shoulder, elbow, hand, haft
        if held.at=='hand':
            held.rest = held.home+hand_turn(self)@((blade*slide+self.push)/1000/self.rig.matrix_world.to_scale().x)
        return out

    def level(self, held, slide):
        """Tip the tachi up until it rests on the deck."""
        height = self.grip(held.side).z
        for _ in range(120):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            low, end = min(((p.x+slide)*s+p.z*c,p.x) for p in held.solid.vertices)
            if height+low>=.6*self.ink-.01:
                break
            held.aim += (1 if c>=0 else -1)*(1 if end>0 else -1)
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim)), slide

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        upper, fore = (elbow-shoulder), (hand-elbow)
        up, low = upper.normalized(), fore.normalized()
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        # A full black sleeve that bags a little over the elbow and is caught under the wraps.
        cloth = Solid()
        bend = up.lerp(low,.5).normalized()
        path = [shoulder-q@X*sign*2.4+q@Z*.2,shoulder,shoulder.lerp(elbow,.3),shoulder.lerp(elbow,.62),shoulder.lerp(elbow,.86),elbow+bend*.2,elbow+low*1.1,elbow+low*2.0]
        cloth.cord(smooth(path),[2.1,2.5,2.8,2.86,2.8,2.72,2.72,2.86,2.98,3.0,2.9,2.72,2.5,2.2,1.8],lambda i,j: 'clothdark' if j in (8,9,10) or i==10 and j%3 else 'cloth',n=16)
        self.articulated(side+' sleeve',side+'Arm',cloth)
        # White linen round the forearm in slanting layers, then the gauntlet, narrow at the wrist.
        long = (fore.length-2.7)
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        wrap = Shape()
        turns = ((.2,1.9),(.5,2.24),(1.5,2.32),(2.6,2.28),(3.7,2.2),(4.0,1.8))
        wrap.profile(elbow,u,v,[(h,w,w) for h,w in turns],lambda i,j: 'wrapshade' if j in (9,10,11,12,13) or i==0 else 'wrap',n=18)
        def layers():
            for h,tilt,turn in ((1.25,.75,.4),(2.1,-.7,.9),(2.9,.6,1.6)):
                path = [elbow+low*(h+tilt*sin(a+turn))+(u*cos(a)+v*sin(a))*(2.42-.03*h) for a in (tau*i/30 for i in range(30))]
                wrap.cord(path,.10,'seam',n=5,loop=True)
        wrap.drawn(0,layers)
        self.articulated(side+' wraps',side+'ForeArm',wrap)
        guard = Shape()
        n = 20
        band = max(5.4,long-.75)
        stations = [(3.45,1.9),(3.5,2.5),(4.2,2.46),(4.22,2.2),(4.22+(band-4.22)*.5,1.92),(band,1.46),(band+.02,1.68),(band+.75,1.64),(band+.77,1.3)]
        tones = ('reddark','red','reddark','cloth','cloth','reddark','red','reddark')
        guard.profile(elbow,u,v,[(h,w,w) for h,w in stations],lambda i,j: tones[i],n=n)
        def seams():
            for a in (0,1.05,-1.05,2.3,-2.3):
                line = [elbow+low*h+(u*cos(a+pi/2)+v*sin(a+pi/2))*w for h,w in ((4.25,2.2),(4.22+(band-4.22)*.5,1.93),(band-.02,1.47))]
                guard.cord(line,[.13,.12,.1],'red',n=5)
        guard.drawn(0,seams)
        self.articulated(side+' gauntlet',side+'ForeArm',guard)
        self.hand(side,elbow,hand,haft,low)
        self.shoulder(side,shoulder,up)

    def shoulder(self, side, shoulder, along):
        """The sode hangs on the outside of the arm from cords at the shoulder. A raised arm lifts it."""
        sign = -1 if side=='Right' else 1
        q = self.frame('Spine2')
        out = q@X*sign
        # It goes up with the arm until it stands out level, and stays there while the arm goes on up past it.
        height = q.inverted()@along
        level_way = V((height.x+sign*.35,height.y,0)).normalized()
        turn = min(radians(100),atan2(hypot(height.x,height.y),-height.z)*.96)
        down = q@(level_way*sin(turn)-Z*cos(turn))
        normal = out*.94-q@Y*.22+q@Z*.12
        normal = (normal-down*normal.dot(down)).normalized()
        across = down.cross(normal).normalized()
        base = shoulder+normal*4.8-down*3.9
        self.placed(side+' sode',side+'Arm','sode',base,Matrix((across,-normal,-down)).transposed())

    # Of each finger, index to little: how long it is, where its knuckle sits across the hand and how far ahead of the wrist, mm.
    FINGERS = ((.97,1.56,3.75),(1.08,.52,3.98),(1.0,-.52,3.82),(.80,-1.52,3.42))
    BONES = (1.85,1.25,.85)

    def finger(self, solid, k, root, along, inward, across, bends, apart):
        """One gloved finger with its three joints."""
        size = self.FINGERS[k][0]
        points, joints, folds = jointed(root,along,inward,[b*size for b in self.BONES],bends)
        slim = (1.,1.,1.,.95)[k]
        run = [.52,.55,.52,.50,.49,.51,.48,.46,.45,.46,.43,.41,.38,.32,.15]
        frames = digit(solid,points,[(b*slim,b*slim*.98) for b in run],across,-inward,() if apart else [s for s,there in ((1,k>0),(-1,k<3)) if there],folds,edge=(k==0)-(k==3)*0)
        self.knuckle(solid,frames,joints[0],joints[1],joints[2])
        return frames

    @staticmethod
    def knuckle(solid, frames, first, second, third):
        """The knuckle of a finger stands out under the glove and has a light on it. The two joints after it have a fainter one."""
        near = [frames[first-1](0,1.0),frames[first](0,1.13),frames[first+1](0,1.10)]
        a, b, c = (at(0,1.) for at in (frames[first-1],frames[first],frames[first+1]))
        out = (b-(a+c)/2)
        out = out.normalized() if out.length>.05 else (b-frames[first](180)).normalized()
        side = frames[first](90)-frames[first](270)
        u = (side-out*side.dot(out)).normalized()
        v = out.cross(u)
        solid.drawn(0,lambda: solid.profile(b-out*.14,u,v,[(-.1,.46,.66),(.10,.42,.58),(.20,.31,.42),(.275,.17,.24),(.29,.06,.08)],['glove','glove','glovelit','glovelit'],n=16))
        top = b+out*.17
        way = v if v.dot(c-a)>0 else -v
        shine(solid,[top-way*.40+u*.10-out*.09,top-way*.12+u*.13,top+way*.18+u*.12-out*.02,top+way*.38+u*.08-out*.10],.17,'knuckle')
        for joint,wide in ((second,.12),(third,.09)):
            shine(solid,[frames[joint-1](10,1.02),frames[joint](10,1.05),frames[joint+1](10,1.03)],wide,'glovelit')

    def hand(self, side, elbow, hand, haft, low):
        """A lean gloved hand with a pointed plate on its back: closed on the grip, a fist, at rest, or an open palm."""
        solid = Shape()
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-low*back.dot(low)
        back = back.normalized() if back.length>.1 else low.orthogonal().normalized()
        thumb = low.cross(back)*(1 if side=='Left' else -1)
        pose = self.at_frame(side.lower(),'fist',self.now)
        name = ' grip' if haft is not None else ' palm' if pose=='open' else ' '+pose
        def block(stations, ways):
            """The palm: at each station a place, half the breadth, and how far it reaches to its back and to its inner side."""
            rings = []
            for i,(c,wide,over,under) in enumerate(stations):
                u, v = ways(i)
                ring = []
                for j in range(16):
                    a = tau*(j+.5)/16
                    s, c_ = sin(a), cos(a)
                    square = (abs(s)**2.7+abs(c_)**2.7)**(-1/2.7)
                    ring.append(c+(u*(s*wide)+v*(c_*(over if c_>0 else under)))*square)
                rings.append(ring)
            solid.loft(rings,lambda i,j: 'glove')
        if haft is not None:
            # The haft lies across the palm. on: from the wrist to the knuckles, over: from the haft to the back of the hand, up: toward the guard.
            up = haft
            on = low-up*low.dot(up)
            on = on.normalized() if on.length>.35 else (back.cross(up)*(1 if back.cross(up).dot(low)>=0 else -1)).normalized()
            over = up.cross(on)
            if over.dot(back)<0:
                over = -over
            wrist = hand-low*2.7
            r = 1.62 if haft is self.scabbard_way else 1.12
            palm = hand+over*(r+.55)
            flip = 1 if thumb.dot(up)>=0 else -1
            leans = (0.,.45,.9,1.,1.,1.)
            block([(wrist,1.12,.92,.92),(wrist.lerp(palm-on*2.0,.55),1.34,.90,.90),(palm-on*1.5,1.86,.86,.70),(palm-on*.4,2.06,.84,.55),(palm+on*.55,2.06,.72,.55),(palm+on*1.0-over*.1,1.92,.5,.5)],
                  lambda i: (thumb.lerp(up*flip,leans[i]).normalized(),back.lerp(over,leans[i]).normalized()))
            # Four fingers side by side: from the row of knuckles over the haft, round its far side, and back under it to the heel of the palm.
            place = lambda at,d,reach: at+on*(cos(radians(d))*reach)+over*(sin(radians(d))*reach)
            for k in range(4):
                at = hand+up*((1.56,.52,-.52,-1.54)[k]*flip)
                more = (.0,.08,.03,-.06)[k]
                turns = [(98,.42),(61+k*1.5,.80),(44,.64),(16,.58),(-10,.70),(-22,.72),(-38,.58),(-62,.56),(-80,.64),(-92,.62),(-112,.50),(-130,.46),(-143,.42)]
                run = [.52,.55,.52,.50,.51,.51,.48,.47,.47,.46,.43,.36,.16]
                points = [place(at,d,r+far+(more if 0<i<7 else 0)) for i,(d,far) in enumerate(turns)]
                frames = digit(solid,points,[(b,b*.96) for b in run],up*flip,over,[s for s,there in ((1,k>0),(-1,k<3)) if there],edge=int(k==0))
                self.knuckle(solid,frames,1,4,8)
            # The thumb goes round the other way and lies over the first two.
            path = smooth([palm-on*1.5+up*(1.2*flip)-over*.3,hand-on*(r+.62)+over*.35+up*(1.85*flip),hand-on*(r*.80)-over*(r+.50)+up*(1.90*flip),hand+on*.05-over*(r+1.18)+up*(1.35*flip),hand+on*.95-over*(r+.98)+up*(.72*flip)])
            frames = digit(solid,path,[(b,b*.94) for b in (.74,.76,.72,.64,.62,.62,.56,.46,.20)],up*flip,-on,edge=1)
            shine(solid,[frames[4](20,1.02),frames[5](20,1.04),frames[6](20,1.03)],.13,'glovelit')
            # The pale line runs on down the thumb's side of the hand to the wrist.
            line = [hand-low*2.5+thumb*1.12,wrist.lerp(palm-on*2.0,.55)+thumb.lerp(up*flip,.45).normalized()*1.33+over*.2,palm-on*1.5+up*(1.86*flip)+over*.2,palm-on*.2+up*(2.05*flip)+over*.2]
            solid.drawn(0,lambda: solid.cord(smooth(line),[.03,.07,.08,.08,.08,.07,.03],'rose',n=6))
            plate_at, plate_up, plate_on, plate_side = palm-on*1.32+over*.80, over, on, up*flip
            self.hand_axes[side] = on, over, up*flip, hand
        else:
            along, inward, across = low, -back, thumb
            if pose=='open':
                # The heel of the hand leads and the fingers stand up.
                stand = thumb*.25+Z
                stand = stand-low*stand.dot(low)*.8
                stand = stand.normalized() if stand.length>.2 else thumb
                along, inward = (stand+low*.12).normalized(), (low-stand*low.dot(stand)).normalized()
                # Turned a little, so the picture shows the spread fingers and not the edge of the hand.
                inward = (inward*.78+(X-along*along.x)*.62).normalized()
                inward = (inward-along*inward.dot(along)).normalized()
                across = along.cross(inward)
                across = across if across.dot(thumb-low*thumb.dot(low))>=0 else -across
            else:
                # A hand whose palm would face the camera turns in, as a fighter's does, until the back of it and its knuckles are seen.
                away = max(0,back.x)
                turn = radians(self.TURN_IN)*away*away*(3-2*away)
                across = thumb*cos(turn)-back*sin(turn)
                inward = -(back*cos(turn)+thumb*sin(turn))
            base = hand-low*2.7 if pose!='open' else hand-low*.4-along*.8
            shapes = dict(fist=((-.25,1.08,.90,.92),(.6,1.22,.90,1.0),(1.6,1.70,.86,1.12),(2.7,2.04,.82,1.02),(3.45,2.08,.70,.72),(3.8,1.94,.46,.46)),
                          loose=((-.25,1.08,.90,.90),(.6,1.20,.88,.95),(1.6,1.62,.84,1.0),(2.7,1.98,.78,.86),(3.45,2.04,.66,.66),(3.8,1.90,.44,.44)),
                          open=((-.25,1.16,.90,.90),(.6,1.28,.86,.92),(1.6,1.70,.82,.92),(2.7,2.02,.76,.80),(3.45,2.06,.64,.62),(3.8,1.90,.42,.42)))[pose]
            stations = [(base+along*d,wide,over,under) for d,wide,over,under in shapes]
            turned = [-inward]*len(stations)
            if pose=='open':
                # The wrist bends back: the hand comes out of the band in line with the arm and rises over it.
                top = (along-low*along.dot(low)).normalized()
                stations[:2] = [(hand-low*2.75,1.12,.95,.95),(hand-low*1.45-along*.02,1.24,.95,1.0),(hand-low*.55+along*.12,1.50,.90,1.0)]
                turned[:2] = [top,top.lerp(-inward,.42).normalized(),top.lerp(-inward,.82).normalized()]
            block(stations,lambda i: ((across-turned[i]*across.dot(turned[i])).normalized(),turned[i]))
            bends = dict(loose=((20,34,24),(29,42,28),(37,48,32),(45,52,34)),fist=((84,96,74),(84,97,74),(84,97,74),(84,96,72)),open=((4,9,7),(1,7,6),(3,9,7),(8,13,9)))[pose]
            fan = dict(loose=1.5,fist=0.,open=7.)[pose]
            for k,(size,aside,ahead) in enumerate(self.FINGERS):
                t = radians(fan*(1.5-k))
                way = (along*cos(t)+across*sin(t)).normalized()
                self.finger(solid,k,base+along*ahead+across*aside-inward*.26,way,inward,across,bends[k],pose=='open')
            # The thumb, from its ball. In a fist it is folded across the front of the first two fingers.
            ball = base+along*.9+across*1.1+inward*.45
            if pose=='fist':
                path = [ball,base+along*1.9+across*2.1+inward*1.2,base+along*3.35+across*2.12+inward*2.0,base+along*4.32+across*.95+inward*2.42,base+along*4.42-across*.50+inward*2.40]
                # What the curled fingers close round is dark.
                solid.drawn(0,lambda: solid.cord([base+along*3.2+inward*1.0+across*1.62,base+along*3.2+inward*1.0,base+along*2.9+inward*1.0-across*1.5],.80,'seam',n=10))
            elif pose=='open':
                path = [ball,base+along*1.8+across*2.15+inward*.45,base+along*2.7+across*2.95+inward*.55,base+along*3.8+across*3.45+inward*.7,base+along*4.6+across*3.65+inward*.8]
            else:
                path = [ball,base+along*2.0+across*2.0+inward*.75,base+along*3.0+across*2.35+inward*1.15,base+along*4.1+across*2.15+inward*1.55,base+along*4.9+across*1.85+inward*1.8]
            path = smooth(path)
            girth = [(b,b*.94) for b in (.74,.78,.74,.64,.60,.62,.56,.46,.18)]
            if pose=='fist':
                frames = digit(solid,path,girth,along,across,edge=0)
                shine(solid,[frames[2](-20,1.02),frames[3](-20,1.05),frames[4](-10,1.03)],.15,'glovelit')
                shine(solid,[frames[4](10,1.02),frames[5](10,1.04),frames[6](10,1.03)],.12,'glovelit')
            else:
                frames = digit(solid,path,girth,inward,across,edge=0)
                shine(solid,[frames[2](-25,1.02),frames[3](-25,1.05),frames[4](-25,1.03)],.15,'glovelit')
                shine(solid,[frames[4](-20,1.02),frames[5](-20,1.05),frames[6](-20,1.03)],.12,'glovelit')
            line = [at(0,1.035) for at in frames[1:-1]]
            solid.drawn(0,lambda: solid.cord(line,[.02]+[.075]*(len(line)-2)+[.02],'rose',n=6))
            plate_at, plate_up, plate_on, plate_side = base+along*1.32-inward*.86, -inward, along, across
            self.hand_axes[side] = along, -inward, across, base+along*2.6
        self.articulated(side+name,side+'Hand',solid)
        for each in (' grip',' fist',' palm',' loose'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name
        # The gauntlet's plate runs from the wrist to a point short of the knuckles.
        plate = Shape()
        shape = [(-1.10,-1.75),(1.10,-1.75),(1.34,.95),(0,1.66),(-1.34,.95)]
        inner = [(-.82,-1.75),(.82,-1.75),(1.02,.76),(0,1.28),(-1.02,.76)]
        panel(plate,shape,'red',[('plate',inner)],cell=.7,lift=(-.1,.24))
        def studs():
            for x,z in ((-.62,.42),(.62,.42),(0,.76)):
                rivet(plate,x,z,.22,.15)
        plate.drawn(0,studs)
        if name==' palm':
            for i,p in enumerate(plate.vertices):
                plate.vertices[i] = V((p.x,p.y,max(-.75,p.z)))
        plate.vertices = [plate_at+plate_side*p.x+plate_up*(-p.y-.13*p.x*p.x)+plate_on*p.z for p in plate.vertices]
        self.articulated(side+' hand plate',side+'Hand',plate)

    TURN_IN = 125

    def wear_scabbard(self):
        held = self.held[0]
        worn = held.at=='back' or self.clip.get('saya',True)
        if worn:
            at, turn = self.sheath
            self.placed('Scabbard','Hips','scabbard',at,turn).hide_render = False
        elif 'Scabbard' in self.parts:
            self.parts['Scabbard'].hide_render = True

    def anchors(self):
        """Points for effects that the bones do not know (render.py): his eyes under the hat, his arms as they are drawn, and the mouth of the scabbard, metres."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+skin(.7*side,5.95,.3))
        # Between his eyes from ahead, and on the one that is seen from the side.
        aside = min(1,abs((q@Y).y))
        at, turn = self.sheath
        arms = {name+side[0]:self.arms_now[side][k]/1000 for side in SIDES for name,k in (('elbow',1),('hand',2))}
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, scabbard=(at+turn@V((GUARD+.4,0,0)))/1000, **arms)


def hand_turn(costume):
    """From the world into the axes of his right hand, as place() of render.py reads held.rest."""
    return (costume.rig.matrix_world@costume.bone('RightHand').matrix).to_quaternion().inverted()
