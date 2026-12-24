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
import numpy as np
from mathutils import Matrix, Vector as V
from mathutils.geometry import delaunay_2d_cdt
from costume import X, Y, Z, interp, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kuroe_parts import KuroeCostume, keyed, leaf
from characters.raikon import GUARD, TIP

WIND = dict(calm=.12, gust=.5, gale=1.)
HEAD = .8               # his head against the catalogue's: he is tall
UNLIT = ('ember','core','edge','vein','flame','cloud')      # one flat tone, whichever way they face


def noise(k):
    """A fixed scatter, 0 to 1."""
    return (sin(k*12.9898+4.1)*43758.5453)%1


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
    solid.profile(V((x,-lift,z)),X,Z,[(-.1,r,r),(.22,r*.92,r*.92),(.42,r*.45,r*.45)],[paint]*2,n=8)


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
        self.faces, self.colors = solid.faces, solid.colors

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
# height, half width, front, back
FACE = [(-.6,.8,6.2,-4.1), (-.2,1.6,7.0,-3.2), (.7,2.6,7.35,-.9), (1.7,3.7,7.2,1.9), (2.2,4.2,7.0,3.5), (2.75,4.6,7.1,4.6),
        (3.4,5.0,7.15,5.4), (4.2,5.35,7.2,6), (5.4,5.65,7.3,6.4), (6.6,5.8,7.45,6.6), (7.8,5.9,7.8,6.8), (9.2,5.9,7.7,6.9),
        (11.2,5.6,7.0,6.6), (13.4,4.4,5.2,5.2), (14.6,2.4,3.0,3.0)]
NOSE = [(2.8,0), (3.3,.8), (3.9,1.95), (4.4,1.85), (5.6,1.05), (7,.4), (8.4,0)]
ANGLES = [0,.09,.19,.32,.5,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose."""
    w, front, back = keyed(FACE,z)
    middle, deep = (front-back)/2, (front+back)/2
    nose = keyed(NOSE,z)[0]*exp(-(a/.2)**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+nose), z))*HEAD


def face():
    """All shadow, but for two narrow eyes: white hot, with a red rim."""
    model = Solid()
    levels = [-.6,-.2,.7,1.7,2.2,2.75,3.35,3.9,4.4,5.6,6.6,7.8,9.2,11.2,13.4,14.6]
    model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face')
    eyes = Solid()
    for side in (-1,1):
        for paint, lift, outline in (
                ('ember',.10,[(.15,5.2),(.36,6.1),(.74,6.95),(1.34,7.95),(1.2,6.6),(.92,5.6),(.56,4.95),(.32,4.85)]),
                ('white',.34,[(.25,5.3),(.44,5.85),(.76,6.5),(1.18,7.25),(1.06,6.45),(.84,5.8),(.54,5.3)])):
            start = len(eyes.vertices)
            middle = [sum(v)/len(outline) for v in zip(*outline)]
            eyes.vertices += [skin(a*side,z,lift) for a,z in outline+[middle]]
            for i in range(len(outline)):
                eyes.faces.append((start+i,start+(i+1)%len(outline),start+len(outline)))
                eyes.colors.append(paint)
    return model, eyes


BRIM, PEAK, CROWN = 14.8, 7.3, 2.2       # the kasa: its radius, its height, and the hole at its top the hair comes through
LEAN = radians(7)                       # its front edge hangs lower
HAT = V((0,-2.9,9.5))                   # the middle of its rim, from the root of his head


def cone(a, r, lift=0.):
    """A point on top of the kasa, a radians round from ahead and r mm from its axis."""
    return radial(a)*(r+lift*.42)+Z*(.75+(PEAK-.75)*(BRIM-r)/(BRIM-CROWN)+lift*.9)


CRACKS = [      # of one bolt: [(sideways mm at the brim, how far out from the crown)], its trunk and its branches
    [(.2,.22),(.9,.36),(-.1,.41),(.8,.58),(-.6,.63),(.1,.79),(-.9,.83),(-.6,.98)],
    [(-.6,.63),(-1.5,.66),(-2.0,.79),(-2.7,.82)],
    [(.8,.58),(1.8,.70)],
    [(.1,.79),(1.0,.88),(1.2,.98)]]


def kasa():
    """Black lacquer over ribs, split by lightning, with a red rim."""
    model, n = Solid(), 64
    rim = [(CROWN,PEAK),(BRIM-.9,.75+(PEAK-.75)*.9/(BRIM-CROWN)),(BRIM-.85,1.45),(BRIM+.05,.72),(BRIM+.15,-.25),(BRIM-.6,-.45),(BRIM-1.0,.0),(CROWN,PEAK-1.3)]
    model.loft([[radial(tau*j/n)*r+Z*z for j in range(n)] for r,z in rim],
               lambda i,j: ('hat','reddark','redlit','red','reddark','under','under')[i])
    ribs = 12
    for k in range(ribs):
        a = tau*(k+.5)/ribs
        side = radial(a+pi/2)
        rings = []
        for r in (CROWN+.3,5,8,11,BRIM-.9):
            p = cone(a,r)
            rings.append([p-side*.15,p-side*.12+Z*.22,p+side*.12+Z*.22,p+side*.15])
        model.loft(rings,lambda i,j: 'red')
    for k,(deg,flip,size,start) in enumerate(((2,1,1.5,.05),(46,-1,1.7,0),(88,1,1.6,.08),(133,-1,1.7,0),(181,1,1.5,.05),(226,-1,1.7,.04),(271,1,1.6,0),(316,-1,1.6,.06))):
        for b,line in enumerate(CRACKS):
            pts = []
            for x,t in line:
                t = start+(1-start)*t if b==0 else t
                pts.append((radians(deg)+flip*size*x/BRIM*(.45+.75*t),CROWN+(BRIM-1.1-CROWN)*t))
            for paint,wide,up in (('ember',.30,.16),('core',.10,.26)):
                rings = []
                for i,(a,r) in enumerate(pts):
                    q0, q1 = cone(*pts[max(0,i-1)]), cone(*pts[min(len(pts)-1,i+1)])
                    on = (q1-q0).normalized()
                    out = (radial(a)*.42+Z*.9).normalized()
                    across = out.cross(on).normalized()*wide*(.35 if i==len(pts)-1 and b else .55 if i==0 else 1)*(.8 if b else 1)
                    p = cone(a,r)
                    rings.append([p-across,p-across*.8+out*up,p+across*.8+out*up,p+across])
                model.loft(rings,lambda i,j,paint=paint: paint)
    return model


def knot():
    """The white band round the root of the hair and the red cord tied over it, on top of the kasa. Its origin is the crown."""
    model = Solid()
    model.profile(V(),X,Y,[(-.9,2.9,2.9),(-.6,3.1,3.1),(.5,2.5,2.5),(.9,2.2,2.2)],['hairshade','hair','hair'],n=20)
    model.profile(V(),X,Y,[(.6,2.3,2.3),(.75,2.6,2.6),(1.5,2.55,2.55),(2.2,2.2,2.2),(2.3,1.8,1.8)],['reddark','red','redlit','red'],n=20)
    return model


def boot():
    """A black boot on a red sole with a heel, strapped over the instep. The origin is his ankle."""
    shoe = Solid()
    shoe.profile(V((0,-3.0,0)),X,Y,[(-5.4,3.0,4.2),(-5.2,3.2,4.5),(-4.2,3.2,4.5),(-4.0,3.0,4.2)],['reddark','red','reddark'],bevel=.62)
    shoe.profile(V((0,2.6,0)),X,Y,[(-5.4,2.6,1.7),(-5.2,2.8,1.9),(-4.2,2.8,1.9),(-4.0,2.6,1.7)],['reddark','red','reddark'],bevel=.7)
    shoe.profile(V(),X,Y,[(-4.6,2.7,5.6,1.7),(-3.9,2.95,5.9,1.75),(-2.6,2.85,5.4,1.5),(-1.3,2.7,4.3,.8),(.2,2.5,3.2,.0),(1.6,2.4,2.7,-.1),(2.6,2.35,2.55,-.1)],
                 ['clothdark','cloth','cloth','cloth','cloth','clothdark'],n=20)
    # The seam up the middle, the toe cap and the strap.
    shoe.cord([V((0,y,z)) for y,z in ((-7.75,-3.6),(-6.9,-2.4),(-5.1,-1.2),(-3.5,.0),(-2.75,1.5),(-2.5,2.6))],.26,'red',n=6)
    for y,z,w,h in ((-5.6,-4.0,2.8,2.5),(-3.0,-4.0,2.98,3.9)):
        path = [V((w*cos(t),y+1.2*(1-sin(t)),z+h*max(0,sin(t)))) for t in (pi*i/12 for i in range(13))]
        shoe.cord(path,.24 if y<-5 else .5,'redlit' if y<-5 else 'red',n=6)
    shoe.cord([V((2.85*cos(t),.0+4.0*sin(t),-3.4+2.4*sin(t))) for t in (pi*i/10 for i in range(11))],.24,'red',n=6)
    return shoe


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
    w = Solid()
    # The grip carries on the curve of the blade. Red silk crossed over black.
    dip = lambda x: -.010*(x-GUARD)**2
    n = 26
    xs = [BUTT+.6+(GUARD-.7-BUTT-.6)*i/n for i in range(n+1)]
    def wrap(i, j):
        # Black diamonds where the two bands leave the skin of the grip bare.
        turn = (i*.5+j/16*4)%2, (i*.5-j/16*4)%2
        return 'clothdark' if .7<turn[0]<1.3 and .7<turn[1]<1.3 else 'reddark' if (i+j//2)%4==0 else 'red'
    w.profile(V(),Y,Z,[(x,.92,1.12,-dip(x)) for x in xs],wrap,n=16)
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
    """A shoulder plate with the three-comma crest over a second, laced one. x across, -y outward, z down from its upper edge."""
    flat = Solid()
    top, low, half = 0., -9.0, 5.1
    shape = [(-half,low),(half,low),(half,-1.9),(half-1.0,-.7),(half-2.8,.0),(0,.35),(-half+2.8,0),(-half+1.0,-.7),(-half,-1.9)]
    inner = [(-half+.95,low+1.5),(half-.95,low+1.5),(half-.95,-2.2),(half-1.6,-1.6),(half-3.0,-1.15),(0,-.85),(-half+3.0,-1.15),(-half+1.6,-1.6),(-half+.95,-2.2)]
    panel(flat,shape,'red',[('plate',inner)],cell=1.1,lift=(0,.75),back=dict(red='reddark',plate='clothdark'))
    # The raised border.
    mid = [((a[0]*.52+b[0]*.48),(a[1]*.52+b[1]*.48)) for a,b in zip(shape,inner)]
    stroke(flat,mid+[mid[0]],.42,'redlit',lift=.72,thick=.22,edge='red')
    centre = -4.75
    ring = [(2.95*cos(tau*i/30),centre+2.95*sin(tau*i/30)) for i in range(31)]
    stroke(flat,ring,.24,'redlit',lift=.72,thick=.3)
    for turn in (90,210,330):
        for part in comma(turn):
            panel(flat,[(x,z+centre) for x,z in part],'red',cell=.7,lift=(.72,1.02))
    for x in (-half+1.6,half-1.6):
        rivet(flat,x,low+2.1,.75,.3)
    # The lower lame, tucked under the first.
    second = [(-4.5,-13.8),(4.5,-13.8),(4.1,-8.4),(-4.1,-8.4)]
    panel(flat,second,'red',[('plate',[(-3.6,-12.6),(3.6,-12.6),(3.4,-8.6),(-3.4,-8.6)])],cell=1.1,lift=(-.75,-.15),back=dict(red='reddark',plate='clothdark'))
    stroke(flat,[(-4.05,-8.8),(-4.2,-13.2),(4.2,-13.2),(4.05,-8.8)],.36,'redlit',lift=-.16,thick=.2,edge='red')
    for x in (-1.5,.0,1.5):
        stroke(flat,[(x,-8.8),(x,-12.5)],.13,'red',lift=-.16,thick=.16)
    for x in (-2.3,-.75,.75,2.3):
        rivet(flat,x,-12.0,-.15,.3)
    # Bend it round the arm.
    for i,p in enumerate(flat.vertices):
        flat.vertices[i] = V((p.x*(1-.012*p.x*p.x*.5),p.y+.062*p.x*p.x-.35*max(0,-p.z)/8,p.z))
    return flat


# ---- the skirt, flat -----------------------------------------------------------------------------------------------
LONG = 48.                              # from the belt to the lowest rags, mm
PANELS = dict(front=(13,52,0.,8.6), side=(50,97,8.6,17.6), back=(95,150,17.6,26.))    # of one side: from and to, degrees round from ahead, and the same in mm
ROWS = [(-.4,3.3,.32),(2.9,6.9,.32),(6.5,10.5,.32),(10.1,14.4,1.15),(13.9,20.4,1.4)]     # of plates: top, bottom, breadth of the red lip


def strip(solid, x0, x1, z, half, paint, lift, thick, edge=None, n=8):
    """A line straight across, from x0 to x1."""
    stroke(solid,[(x0+(x1-x0)*i/n,z) for i in range(n+1)],half,paint,lift=lift,thick=thick,edge=edge)


def skirt_plates(name):
    """One hanging panel of five laced plates. The next one lies over its edge."""
    _, _, start, end = PANELS[name]
    flat, wide = Solid(), end-start
    x0, x1 = .05, wide+(.0 if name=='back' else .5)
    first, last = name=='front', name=='back'
    nx = 9
    for top,bottom,lip in ROWS:
        rise = lambda z: .85+.95*(z-top)/(bottom-top)
        steps = [(top,rise(top)-.35),(top+.05,rise(top)),((top+bottom-lip)/2,rise((top+bottom-lip)/2)),(bottom-lip,rise(bottom-lip)),(bottom-lip+.02,rise(bottom)+.28),
                 (bottom,rise(bottom)+.28),(bottom,rise(bottom)-.45),((top+bottom)/2,rise((top+bottom)/2)-.5)]
        tones = ('plate','plate','plate','reddark','red','reddark','clothdark','clothdark')
        flat.loft([[V((x0+(x1-x0)*i/nx,-l,-z)) for z,l in steps] for i in range(nx+1)],lambda i,j: tones[j])
        level = lambda x,z: rise(-z)
        down = [-(top+.3+(bottom-lip-top-.3)*i/3) for i in range(4)]
        broad = lip>1
        if broad:
            # The lit upper half of the broad border.
            strip(flat,x0,x1,-bottom+lip*.72,lip*.2,'redlit',rise(bottom)+.26,.1)
        # The outer edges of the skirt are bordered, the seams between two panels only edged.
        for x,outer in ((x0,first),(x1,last)):
            half = (.5 if broad else .2) if outer else .12
            stroke(flat,[(x+(half if x==x0 else -half),z) for z in down],half,'red' if outer else 'reddark',lift=level,thick=.3 if outer else .14)
        count = 3
        for c in range(count):
            x = x0+(x1-x0)*(c+.5)/count
            if c:
                stroke(flat,[(x-(x1-x0)/count/2,z) for z in down],.15,'red' if c%2 else 'reddark',lift=level,thick=.14)
            stroke(flat,[(x+.55,z) for z in down],.16,'black',lift=level,thick=.1)
            rivet(flat,x-.5,-(bottom-lip-.62),rise(bottom-lip)-.05,.34,'redlit')
    return Flat(flat,wide,LONG)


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
    """The long red-bordered cloth under one panel of plates, over torn red."""
    _, _, start, end = PANELS[name]
    flat, wide = Solid(), end-start
    # Torn cloth under it, in long points of different lengths.
    tears = dict(front=((1.6,-41.5,0),(5.6,-45.2,1)),side=((2.6,-44.2,0),(7.2,-48.,1)),back=((2.2,-43.6,0),(6.4,-47.6,0)))[name]
    rags, flames = [(wide+.4,-26),(0,-26),(0,-36.5)], []
    for x,low,lit in tears:
        rags += [(x-1.5,low+5.2),(x-.6,low+2.2),(x+.5,low),(x+.7,low+2.8),(x+1.5,low+6.4)]
        if lit:
            flames.append(('flame',[(x-1.9,-31),(x-1.5,low+5.2),(x-.6,low+2.2),(x+.5,low),(x+.7,low+2.8),(x+1.5,low+6.4),(x+1.6,-31)]))
    rags.append((wide+.4,-37))
    panel(flat,rags,'capelow',flames,cell=1.7,lift=(-.65,-.25),back=dict(capelow='lining',flame='lining'))
    # Its hem falls from the front to a point at the side, and starts again behind.
    hem = (lambda x: -34.4-9.6*max(0,(x+start)/18)**1.35) if name!='back' else (lambda x: -37.4-7.*max(0,x/wide)**1.3)
    x0, x1 = (.25 if name=='front' else 0.), wide+(.0 if name=='back' else .4)
    edges = [(x0+(x1-x0)*i/5,hem(x0+(x1-x0)*i/5)) for i in range(6)]
    left = x0+(1.7 if name=='front' else .9 if name=='back' else 0)
    right = x1-(.9 if name=='side' else 0)
    rim = [(min(right,max(left,x)),z+1.9) for x,z in edges]
    panel(flat,[(x1,-17),(x0,-17)]+edges,'red',[('cloth',[(right,-17.1),(left,-17.1)]+rim)],cell=1.6,lift=(-.15,.3),back=dict(red='reddark',cloth='clothdark'))
    line = [(min(right,max(left,x)),z+.95) for x,z in rim]
    if name!='side':
        line = [(left+.85,-18)]+[(max(left+.85,x),z) for x,z in line]
        rivet(flat,left+1.9,rim[0][1]+2.0,.25,.4)
    stroke(flat,smoothed(line,2),.16,'red',lift=.29,thick=.14)
    return Flat(flat,wide,LONG)


def cloud_panel(name):
    """The black panel with the band of clouds, between the plates and the cloth. Its lower edge falls from the front to a point at the side."""
    _, _, start, end = PANELS[name]
    flat, wide = Solid(), end-start
    tip = 16.9
    low = lambda x: -25.2-8.2*max(0,(x+start-.4)/(tip-.4))**1.15
    x0, x1 = (.3,wide+.3) if name=='front' else (0.,tip-start)
    edges = [(x0+(x1-x0)*i/6,low(x0+(x1-x0)*i/6)) for i in range(7)]
    panel(flat,[(x1,-15),(x0,-15)]+edges,'clothlit',cell=1.5,lift=(.4,.8),back=dict(clothlit='clothdark'))
    border = [(x,z+.42) for x,z in edges]
    if name=='front':
        border = [(x0+.4,-16)]+[(max(x0+.4,x),z) for x,z in border]
    else:
        border = [(min(x1-.35,x),z) for x,z in border]+[(x1-.35,-16)]
    stroke(flat,border,.34,'cloud',lift=.79,thick=.2)
    spots = [(3.0,-21.6,1.9,1),(6.6,-23.2,1.7,1)] if name=='front' else [(2.3,-24.8,2.3,1),(6.0,-27.6,1.7,1)]
    clouds(flat,spots,.23,'cloud',.79)
    for a,b in ([((.9,-20.4),(1.3,-20.9)),((4.8,-21.9),(5.0,-22.6))] if name=='front' else [((.0,-23.6),(.2,-23.9)),((4.4,-25.4),(4.5,-26.8))]):
        stroke(flat,[a,b],.23,'cloud',lift=.79,thick=.16)
    return Flat(flat,wide,LONG)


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
TASSELS = [28,60,113,150]               # of the kasa, degrees round from ahead, on both sides
CREASED = ('Tachi','Kasa')


class RaikonCostume(KuroeCostume):
    legs = 1.36         # his thighs are drawn longer than the rig's (render.py), so that belt, hem and boots stand where the sheet has them

    def __init__(self, rig, body, emission, who):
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
    def lay(self, name, parent, points, model, line=.6):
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
        data.update()
        return ob

    def articulated(self, name, parent, solid, line=.6):
        return self.lay(name,parent,np.array([tuple(v) for v in solid.vertices]),solid,line)

    def placed(self, name, parent, model, origin, turn, line=.6):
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
        held, roll = self.held[0], radians(self.at_frame('roll',0,frame)) if self.held[0].at=='hand' else 0
        weapon = self.parts['Held weapon']
        weapon.rotation_mode, weapon.rotation_euler = 'XYZ', (roll,0,0)
        held.tip.location = (TIP[0]/10,-TIP[1]*sin(roll)/10,TIP[1]*cos(roll)/10)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.78*near,6.3)))*.001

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
        self.lay('Breast','Spine1',flat.on(spot),flat,.45)
        neck, head = self.position('Neck'), self.position('Head')
        throat = Solid()
        q = self.frame('Head')
        throat.cord([neck-self.frame('Spine2')@Z*1.5,neck.lerp(head,.55),head+q@V((0,-.4,2.4))],[2.9,2.5,2.4],'face',n=14)
        self.articulated('Throat','Neck',throat)

    # ---- ropes ----
    WHITE, RED = 1.72, 1.34         # the sections of his trunk they lie on

    def belts(self):
        count, strands = 96, 3
        for name,k,lift,thin,turns,paints in (('White rope',self.WHITE,1.05,.86,10,('hairlit','rope','ropeshade')),('Red rope',self.RED,1.25,.74,12,('redlit','red','reddark'))):
            belt = Solid()
            for s in range(strands):
                path = []
                for i in range(count):
                    deg = 360*i/count
                    here = self.at(k,deg,lift)
                    out = (self.at(k,deg,lift+1)-here).normalized()
                    up = (self.at(k+.12,deg,lift)-self.at(k-.12,deg,lift)).normalized()
                    a = tau*(turns*i/count+s/strands)
                    path.append(here+out*(thin*.72*cos(a))+up*(thin*.9*sin(a)))
                belt.cord(path,thin,lambda i,j,p=paints: p[0] if j in (1,2) else p[2] if j==5 else p[1],n=8,loop=True)
            self.articulated(name,'Hips',belt)
        # A black band between and under them.
        belt = Solid()
        belt.loft([[self.at(k,360*j/32,lift) for j in range(32)] for k,lift in ((self.RED-.25,.3),(self.RED-.22,1.0),(self.WHITE+.05,.95),(self.WHITE+.1,.3))],lambda i,j: 'clothdark')
        self.articulated('Belt','Hips',belt)
        # The bow.
        belt = Solid()
        here = self.at(self.RED,0,3.4)
        out = (self.at(self.RED,0,4)-self.at(self.RED,0,1)).normalized()
        up = (self.at(self.RED+.3,0)-self.at(self.RED-.3,0)).normalized()
        on = up.cross(out)*-1
        self.bow = here, out, up, on
        tones = lambda i,j: 'redlit' if j in (1,2) else 'reddark' if (i%5==0) else 'red'
        for way in (-1,1):
            loop = [here+on*way*(3.1+2.6*cos(t))+up*(-.7+1.75*sin(t)-.6*cos(t))+out*(.6+.4*sin(t*.5)) for t in (tau*i/28 for i in range(28))]
            belt.cord(loop,.84,tones,n=8,loop=True)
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
            root = self.at(self.RED-.12,deg*.45,1.7)
            swing, hold = found[0 if deg<0 else 2 if deg>0 else 1]
            guide = [p+travel for p in self.hanging(root,radial(radians(deg)),min(1.2,swing)*.8+.10,hold,long,links,frame,phase)]
            chain = self.solve(name,guide,V((0,.14*speed,-.10+.05*spin)),.22,.74,self.leg_capsules(1.7,travel),.9)
            ends.append([p-travel for p in chain])
        if not draw:
            return
        for name,path,way in zip(('Right sash','Left sash'),ends[:2],(-1,1)):
            red = Solid()
            path = shove(np.array([tuple(p) for p in smooth(path)]),self.leg_capsules(1.7))
            # Over the plates, but from under the bow.
            path = [V(p) for p in path+(self.off_plates(path,1.0)-path)*np.clip(np.arange(len(path))/5-.2,0,1)[:,None]]
            n = len(path)
            fall = [(path[min(n-1,i+1)]-path[max(0,i-1)]).normalized() for i in range(n)]
            wide = [((q@X)-f*(q@X).dot(f)).normalized() for f in fall]
            out = [w.cross(f)*1 for w,f in zip(wide,fall)]
            out = [o if o.dot(q@Y)<0 or abs(o.dot(q@Y))<.2 and o.dot(q@Z)>0 else -o for o in out]
            # Three lengths of it, each coming out from under the one above.
            for t0,t1,w0,w1,lift in ((0,.36,.8,2.2,.9),(.30,.70,1.4,2.0,.45),(.64,1,1.3,1.8,.0)):
                rings = []
                for i in range(7):
                    t = t0+(t1-t0)*i/6
                    u = t*(n-1)
                    k = min(n-2,int(u))
                    f = u-k
                    p, w, o = path[k].lerp(path[k+1],f), wide[k].lerp(wide[k+1],f), out[k].lerp(out[k+1],f)
                    half = w0+(w1-w0)*(i/6)**.8
                    p = p+w*(way*(1.0+t*2.6))+o*lift
                    slant = fall[k]*(.45 if i==6 else 0)*way
                    fold = .28*min(1,i/2)
                    rings.append([p+w*half+slant,p+w*half*.45+o*(.38+fold)+slant*.45,p+w*half*.12+o*.34,p-w*half*.4+o*(.42+fold)-slant*.4,p-w*half-slant,p-o*.12])
                red.loft(rings,lambda i,j: ('red','reddark','redlit' if i<5 else 'red','red','reddark','reddark')[j])
            self.lay(name,'Hips',self.behind(self.on_deck(np.array([tuple(v) for v in red.vertices]))),red)
        cord = Solid()
        path = [V(p) for p in self.off_plates(shove(np.array([tuple(p) for p in smooth(ends[2])]),self.leg_capsules(2.2)),1.0)]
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

    def headgear(self):
        at, turn = self.hat_now
        self.placed('Kasa','Head','kasa',at,turn)
        self.placed('Hair band','Head','knot',at+turn@(Z*(PEAK+.35)),turn)

    def ponytail(self, frame, travel, speed, spin, draw):
        """Three cords carry it: up out of the crown, over, and down his back to the belt. In a gale it flies out level."""
        at, turn = self.hat_now
        crown = at+turn@(Z*(PEAK+1.2))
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
        cords = [smooth([p-travel for p in cord]) for cord in cords]
        n = len(cords[0])
        middle = [(cords[0][i]+cords[1][i]*2+cords[2][i])/4 for i in range(n)]
        ahead = [(middle[min(n-1,i+1)]-middle[max(0,i-1)]).normalized() for i in range(n)]
        wide = []
        for f in ahead:
            u = side-f*side.dot(f)
            wide.append(u.normalized() if u.length>.15 else (wide[-1] if wide else X))
        over = [f.cross(u) for f,u in zip(ahead,wide)]
        over = [o if o.dot(-Y*.3+Z)>0 or i>8 else -o for i,o in enumerate(over)]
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
                path = smooth(path)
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
            leaf(hair,smooth(path),[w*f for f in (.8,1.,1.08,1.05,.95,.76,.52,.26,.02)],side,lambda i_,j,i=i: 'hairshade' if j in ((3,4) if i%2 else (0,7)) else 'hair' if i%4 else 'hairlit',.5)
        self.lay('Ponytail','Head',self.behind(self.on_deck(np.array([tuple(v) for v in hair.vertices]))),hair)

    def ribbons(self, frame, travel, speed, spin, draw):
        """The ends of the red cord that ties his hair: two stand up like ears, three stream behind him."""
        at, turn = self.hat_now
        tie = at+turn@(Z*(PEAK+2.0))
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
            paths.append((c,smooth([p-travel for p in chain])))
        if not draw:
            return
        red = Solid()
        for c,path in paths:
            n = len(path)
            wide = [keyed([(0,.4),(.15,.6),(.5,.95),(.78,1.25),(.92,.95),(1,.04)],i/(n-1))[0] for i in range(n)]
            rings = []
            for i,p in enumerate(path):
                f = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
                w = f.cross(X)
                turn_ = .55*sin(1.7*pi*i/(n-1)+c*1.4)
                w = (w.normalized() if w.length>.2 else Z)*cos(turn_)+X*sin(turn_)
                w = (w-f*w.dot(f)).normalized()
                o = f.cross(w)
                # Light on one half of the band and shade on the other, along a wandering fold.
                fold = .35+.3*sin(i*.4+c)
                rings.append([p+w*wide[i],p+w*wide[i]*fold+o*.16,p-w*wide[i],p+w*wide[i]*fold-o*.16])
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
                aim = -Z+Y*(min(.42,max(-.42,self.lean*.36))*(.5+t)+self.flutter*.5*self.wave(frame,.41,phase))+X*(self.flutter*.25*self.wave(frame,.33,phase*2))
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
            self.lay('Hat tassels','Head',self.on_deck(np.array([tuple(v) for v in red.vertices])),red,.5)
            self.lay('Fur tassels','Spine2',self.on_deck(np.array([tuple(v) for v in white.vertices])),white,.5)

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
        sides = reach+V((sign*.4,.3,4.1+3.0*lift))
        inner = V((5.0*n*sign,-4.5*c+.5,3.9-1.2*max(0,c)+1.0*max(0,-c)))
        flat = V((0,-8.1,-5.2)) if c>0 else V((0,9.4,-9.5))
        outer = V((sides.x*n*n,sides.y*n*n,sides.z*n*n))+flat*(c*c)+V((n*sign,-c,0))*(4.6*abs(2*n*c))
        middle = (inner+outer)*.5+V((n*sign*2.6,-c*2.3,3.6))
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
            for row,(t,long,wide,count) in enumerate(((.98,8.6,1.45,17),(.74,8.4,1.5,15),(.48,7.4,1.5,12),(.22,6.2,1.45,9),(.02,3.2,1.1,7))):
                for i in range(count):
                    k += 1
                    s = min(1,max(0,(i+.25+.5*(row%2)*.8)/count+.02*(noise(k)-.5)))
                    root = self.fur(sign,s,t)
                    on = (self.fur(sign,s,min(1,t+.1))-self.fur(sign,s,t-.1)).normalized()
                    around = (self.fur(sign,min(1,s+.04),t)-self.fur(sign,max(0,s-.04),t)).normalized()
                    out = around.cross(on)*(-1 if sign>0 else 1)
                    if out.dot(root-self.position('Spine2'))<0:
                        out = -out
                    # Longest behind, short where the sode begins.
                    size = long*(.8+.45*noise(k+3))*keyed([(0,.78),(.12,.8),(.26,.52),(.36,.34),(.5,.36),(.6,.95),(.72,1.25),(1,1.3)],s)[0]
                    if row==4:
                        on = (q@Z*.9+out*.7).normalized()
                    way = (on+out*(.30 if row<3 else .45)+around*(.55*(noise(k+7)-.5))).normalized()
                    drop = -Z*(.5 if row<4 else -.2)
                    curl = around*(3.4*(noise(k+13)-.5))
                    path = [root-way*.9-out*.2,root+way*size*.35+out*.35,root+way*size*.7+out*.25+drop*.6+curl*.4+lag*.4,root+way*size+drop*1.6+curl*1.2+lag]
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
        path = [hip.lerp(top,.55)-thigh*.04,top.lerp(knee,.18),top.lerp(knee,.5),top.lerp(knee,.8),knee+thigh.normalized()*.2,knee+on*2.4,knee+on*3.4]
        cloth.cord(path,[size*f for f in (.8,.98,1.02,.98,.9,.74,.52)],lambda i,j: 'clothdark' if j in (3,4,10) else 'cloth',n=14)
        self.articulated(side+' hakama',side+'UpLeg',cloth)
        # The greave: grey bands at knee and ankle, black between with three red seams.
        u, v = axes(shin,self.frame(side+'Leg')@X)
        fore = v if v.dot(self.frame(side+'Leg')@Y)<0 else -v
        r, plate, n = limbs['shin'], Solid(), 24
        def ring(t, w, dip=0.):
            out = []
            for j in range(n):
                a = tau*j/n
                front = max(0,cos(a))
                out.append(knee+shin*t+on*(dip*front**3)+(u*(sin(a)*.94)+fore*(cos(a)*1.06))*(w*r))
            return out
        stations = [(.06,.95,1.2),(.07,1.16,1.2),(.085,1.2,1.2),(.10,1.2,1.2),(.17,1.14,1.6),(.175,1.2,1.8),(.23,1.17,1.8),(.245,1.17,1.8),(.25,1.0,1.4),
                    (.45,.98,0),(.70,.84,0),(.82,.78,0),(.825,.98,.3),(.85,1.0,.4),(.90,1.0,.7),(.925,.99,.8),(.93,.8,.6)]
        tones = ('red','red','red','iron','seam','iron','red','red',None,None,None,'cloud','cloud','iron','cloud','cloud')
        def tone(i, j):
            if tones[i]:
                return tones[i]
            return 'clothdark' if j in (5,6,17,18) else 'cloth'
        plate.loft([ring(*s) for s in stations],tone)
        for a,w in ((0,.2),(1.75,.16),(-1.75,.16)):
            line = [knee+shin*t+(u*(sin(a)*.94)+fore*(cos(a)*1.06))*(k*r) for t,k in ((.27,1.0),(.45,.98),(.7,.84),(.82,.78))]
            plate.cord(line,w,'red',n=6)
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
        hat = np.array([tuple(at+turn@(radial(tau*k/24)*r+Z*z)) for r,z in ((BRIM+.4,0),(BRIM*.66,PEAK*.4),(BRIM*.33,PEAK*.75)) for k in range(24)])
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
                elif held.at=='hand' and mode!='right':
                    # He keeps hold of the grip however far it has run through his hands.
                    want = max(near+slide,min(far+slide,(hand-right).dot(blade)))
                    want = want if abs(want)>4.6 else -4.6 if near+slide<=-4.6 else 4.6
                    spot = right+blade*want
                    if (mode=='both' or (hand-spot).length<11) and (spot-shoulder).length<=(upper+lower)*1.04:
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
        # A full black sleeve, gathered above the elbow.
        cloth = Solid()
        path = [shoulder-q@X*sign*2.6+q@Z*.2,shoulder,shoulder.lerp(elbow,.35),shoulder.lerp(elbow,.72),elbow-up*.4+low*.2,elbow+low*1.2]
        cloth.cord(path,[2.3,2.9,2.95,3.3,3.0,2.1],lambda i,j: 'clothdark' if j in (8,9,10) or i==4 else 'cloth',n=14)
        self.articulated(side+' sleeve',side+'Arm',cloth)
        # White linen round the forearm, then the gauntlet.
        long = fore.length
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        wrap = Solid()
        wrap.profile(elbow,u,v,[(.2,2.1,2.1),(.6,2.55,2.55),(3.6,2.5,2.5),(4.1,2.2,2.2)],['wrapshade','wrap','wrapshade'],n=16)
        for k,(h,tilt) in enumerate(((1.1,.5),(1.75,-.45),(2.45,.55),(3.1,-.4))):
            wrap.cord([elbow+low*(h+tilt*sin(a))+(u*cos(a)+v*sin(a))*2.5 for a in (tau*i/18 for i in range(18))],.17,'wrapshade' if k%2 else 'hairshade',n=5,loop=True)
        self.articulated(side+' wraps',side+'ForeArm',wrap)
        guard = Solid()
        n = 16
        stations = [(3.6,2.3),(3.7,2.95),(4.7,2.9),(4.75,2.55),(long*.62,2.3),(long*.80,2.0),(long*.80+.05,2.4),(long*.80+1.15,2.35),(long*.80+1.2,1.8)]
        def tone(i, j):
            if i in (0,1,2):
                return ('reddark','redlit' if j in (3,4,5) else 'red','reddark')[i]
            if i in (5,6,7):
                return ('reddark','red','reddark')[i-5]
            return 'red' if j in (0,5,11) else 'black' if j in (3,8,13) else 'cloth'
        guard.profile(elbow,u,v,[(h,w,w) for h,w in stations],tone,n=n)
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
        base = shoulder+normal*4.7-down*4.2
        self.placed(side+' sode',side+'Arm','sode',base,Matrix((across,-normal,-down)).transposed(),.45)

    def hand(self, side, elbow, hand, haft, low):
        """A black glove with a plate on its back: closed on the grip, a fist, at rest, or an open palm."""
        solid = Solid()
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-low*back.dot(low)
        back = back.normalized() if back.length>.1 else low.orthogonal().normalized()
        thumb = low.cross(back)*(1 if side=='Left' else -1)
        pose = self.at_frame(side.lower(),'fist',self.now)
        if haft is not None:
            u, v = axes(haft,low)
            solid.cord([hand-low*3.2,hand-low*1.0],[1.55,2.1],'glove',n=12)
            for i in range(4):
                h = -2.25+i*1.45
                solid.cord([hand+haft*h+u*(cos(tau*k/14)*2.02)+v*(sin(tau*k/14)*1.92) for k in range(14)],.86,'glove',n=8,loop=True)
            solid.cord([hand+haft*2.5-low*1.7,hand+haft*2.95+u*.4,hand+haft*2.6+u*1.8+v*.9],[.85,.95,.62],'glove',n=8)
            name = ' grip'
            back = -haft.cross(low) if haft.cross(low).dot(back)<0 else haft.cross(low)
            thumb = haft
        elif pose=='open':
            up = (thumb*.2+Z).normalized()
            up = (up-low*up.dot(low)*.85).normalized()
            wide = low.cross(up).normalized()
            solid.cord([hand-low*3,hand-low*.4,hand+low*.8],[1.6,1.9,1.9],'glove',n=12)
            solid.profile(hand+low*1.0+up*.8,wide,up,[(-1.0,2.3,2.2),(.5,2.5,2.4),(1.3,2.1,2.0)],['glove','glove'],n=14)
            for k in range(4):
                root = hand+low*1.1+up*2.5+wide*((k-1.5)*1.25)
                tall = 3.5 if k in (1,2) else 3.0
                solid.cord([root,root+up*tall*.5-low*.3,root+up*tall+low*.9],[.8,.76,.42],'glove',n=8)
            solid.cord([hand+low*.7+wide*1.7+up*.3,hand+low*1.4+wide*2.7+up*1.3,hand+low*2.1+wide*2.9+up*2.2],[.85,.78,.45],'glove',n=8)
            name = ' palm'
        elif pose=='loose':
            solid.profile(hand+low*.2,thumb,back,[(-3.2,1.35,1.3),(-1.6,1.6,1.35),(.4,2.15,1.3),(1.7,2.0,1.15)] if thumb.cross(back).dot(low)>0 else [(3.2,1.35,1.3),(1.6,1.6,1.35),(-.4,2.15,1.3),(-1.7,2.0,1.15)],['glove']*3,n=14)
            for k in range(4):
                root = hand+low*1.6+thumb*((k-1.5)*1.0)
                tall = (3.3,3.9,4.1,3.7)[k]
                solid.cord([root,root+low*tall*.5-back*.35,root+low*tall*.95-back*(1.5+.25*(3-k))],[.72,.68,.36],'glove',n=8)
            solid.cord([hand-low*.6+thumb*1.5,hand+low*1.0+thumb*2.6-back*.5,hand+low*2.6+thumb*2.4-back*1.2],[.85,.76,.42],'glove',n=8)
            name = ' loose'
        else:
            solid.vertices = [hand+(low*(p.x+.2)+back*p.y+thumb*p.z)*.86 for p in self.knuckles.vertices]
            solid.faces, solid.colors = self.knuckles.faces, ['glove']*len(self.knuckles.faces)
            name = ' fist'
        self.articulated(side+name,side+'Hand',solid)
        for each in (' grip',' fist',' palm',' loose'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name
        # The plate on the back of the hand, pointed over the knuckles.
        plate = Solid()
        lift = 2.35 if haft is not None else 1.75 if pose in ('loose','open') else 2.35
        shape = [(-1.75,-2.7),(1.75,-2.7),(2.0,.2),(0,1.9),(-2.0,.2)]
        panel(plate,shape,'red',[('plate',[(-1.25,-2.6),(1.25,-2.6),(1.45,0),(0,1.2),(-1.45,0)])],cell=1.4,lift=(0,.45))
        for x in (-.7,.7):
            rivet(plate,x,.0,.42,.26)
        if haft is None and pose=='open':
            plate.vertices = [hand-low*1.2 for p in plate.vertices]      # an open palm shows none
        else:
            plate.vertices = [hand+thumb*p.x+back*(lift-p.y-.09*p.x*p.x)+low*p.z for p in plate.vertices]
        ob = self.articulated(side+' hand plate',side+'Hand',plate)
        ob.hide_render = haft is None and pose=='open'

    def wear_scabbard(self):
        held = self.held[0]
        worn = held.at=='back' or self.clip.get('saya',True)
        if worn:
            at, turn = self.sheath
            self.placed('Scabbard','Hips','scabbard',at,turn).hide_render = False
        elif 'Scabbard' in self.parts:
            self.parts['Scabbard'].hide_render = True

    def anchors(self):
        """Points for effects that the bones do not know (render.py): his eyes under the hat and the mouth of the scabbard, metres."""
        q, root = self.frame('Head'), self.position('Head')
        near = -1 if (q@X).x>=0 else 1
        eye = lambda side: root+q@(self.skull+skin(.72*side,6.1,.4))
        # Between his eyes from ahead, and on the one that is seen from the side.
        aside = min(1,abs((q@Y).y))
        at, turn = self.sheath
        return dict(eyes=((eye(1)+eye(-1))*.5).lerp(eye(near),aside)/1000, scabbard=(at+turn@V((GUARD+.4,0,0)))/1000)


def hand_turn(costume):
    """From the world into the axes of his right hand, as place() of render.py reads held.rest."""
    return (costume.rig.matrix_world@costume.bone('RightHand').matrix).to_quaternion().inverted()
