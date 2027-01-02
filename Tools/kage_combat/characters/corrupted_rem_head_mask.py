"""The Hollow mask of phase 3: a shell that stands off his face, cut out with its sockets, its gashes and its grin in one piece. Needs Blender.

Traced from his picture on a millimetre grid: the left half of the picture, mirrored, x from the middle of the mask. Six long fangs hang from the upper jaw and six stand in the lower one, and a small
one sits at each end of the lip. depth() says how the flat drawing bends round his head.
"""
import numpy as np
from characters.corrupted_rem_cut import sheet
from characters.corrupted_rem_head_tools import rounded, stroke, swollen, within

# x from the middle outward (positive), z
EDGE = [(3.75,79.4),(4.2,78.4),(4.35,77.5),(4.2,76.2),(3.95,75.1),(3.45,73.9),(2.8,72.6),(2.08,71.3),(1.35,70.25),(.68,69.25),(0,68.0)]
# The black of the face: from the outer corner of the socket over its brow to the nose, back under the eye, down the lip, along the upper fangs to the middle ...
UPPER = [(3.85,77.25),(3.3,76.8),(2.5,76.42),(1.8,76.1),(1.25,75.7),(.85,75.15),(.68,74.5),(.55,73.75),(.9,74.05),(1.4,74.22),(2.22,74.5),(2.24,73.8),(2.08,73.0),(1.78,74.0),(1.47,72.35),(1.16,73.95),(.84,72.15),(.54,73.75),(.26,72.05),(0,73.2)]
# ... and from the slit in the chin along the lower fangs to the corner of the grin, round the spike of the cheek, and up the outer side of the socket
LOWER = [(0,69.15),(.2,69.85),(.27,70.35),(.55,71.5),(.82,70.2),(1.14,71.7),(1.5,70.85),(1.85,72.3),(2.2,71.85),(2.5,72.6),(2.9,73.4),(3.25,74.25),(2.27,73.2),(2.45,74.2),(2.6,74.72),(3.0,75.05),(3.35,75.8),(3.6,76.5)]
MIDDLE = [(67.9,-5.05),(70.0,-5.5),(71.5,-5.85),(73.0,-6.05),(74.5,-6.1),(76.0,-5.95),(77.4,-5.85),(78.2,-5.7),(78.7,-5.45),(79.5,-5.1)]
ROUND = [(0,0),(1,.15),(1.5,.42),(2,.88),(2.5,1.55),(3,2.35),(4,4.2),(4.4,5.0),(6,8)]


def depth(x, z):
    """y of the mask."""
    x, z = np.abs(np.asarray(x,float)), np.asarray(z,float)
    t, r = np.array(MIDDLE), np.array(ROUND)
    nose = .42*np.exp(-(x/.42)**2)*np.clip(1-np.abs(z-75.0)/1.8,0,1)
    return np.interp(z,t[:,0],t[:,1])+np.interp(x,r[:,0],r[:,1])*(1+.8*np.clip(z-78.1,0,1.3))-nose


def both(half):
    """A ring of the half drawing and its mirror image."""
    half = [tuple(p) for p in half]
    return half+[(-x,z) for x,z in half[::-1] if x]


def rings():
    left, low = [(-x,z) for x,z in UPPER], [(-x,z) for x,z in LOWER]
    hole = left+[(-x,z) for x,z in left[::-1][1:]]+[(-x,z) for x,z in low[::-1]]+low[1:]
    return np.array(both(EDGE)), np.array(hole)


CRACK = np.array([(-.12,79.3),(-.1,78.1),(-.45,77.6),(-.3,77.1),(-.12,76.6),(-.32,76.1),(-.25,75.6),(-.1,75.1),(-.1,74.4),(-.02,73.6),(-.1,73.1),(-.06,72.45),(.14,72.45),(.15,73.0),(.12,73.8),(.2,74.8),(.12,75.6),(.4,76.5),(.2,77.1),(.6,77.7),(.68,79.3)])
# Its two forks, the gashes by the temples and the fine lines beside the nose
FORKS = [stroke([(.35,76.55),(.8,76.9),(1.05,77.5)],[.26,.16,0]), stroke([(-.35,77.55),(-.85,77.2),(-1.0,76.7)],[.26,.15,0]),
         np.array([(-2.75,79.0),(-2.3,77.95),(-2.05,77.95),(-1.55,77.25),(-2.3,77.55),(-3.0,78.2)]), np.array([(3.1,78.9),(2.75,78.0),(2.3,77.6),(1.45,77.15),(2.1,77.85),(2.35,78.3)])]
LINES = [stroke([(-2.2,77.45),(-1.85,76.75),(-1.35,76.25),(-.95,75.65)],[.16,.13,0]), stroke([(2.2,77.5),(1.9,76.8),(1.45,76.3),(1.0,75.7)],[.16,.13,0])]


def shades():
    """Where the mask is in shade (bonedim) and where it is violet (bonerim): closed lines."""
    dim = [np.array([(-4.5,79.6),(4.5,79.6),(4.5,77.9),(3.1,78.05),(1.5,77.98),(0,77.92),(-1.5,77.98),(-3.1,78.05),(-4.5,77.9)])]
    rim = []
    for s in (-1,1):
        dim += [np.array([(s*4.6,78.5),(s*3.3,78.5),(s*3.35,77.55),(s*3.95,76.9),(s*3.75,75.6),(s*3.35,74.6),(s*4.6,74.6)])]
        rim += [np.array([(s*x,z) for x,z in [(4.6,77.9),(4.05,77.3),(3.85,76.2),(3.5,75.0),(2.95,73.9),(2.35,72.9),(1.74,71.3),(1.07,70.27),(.46,69.27),(.12,68.55),(0,67.6),(1.2,69.5),(3,72),(4.6,75)]]),
                np.array([(s*x,z) for x,z in [(3.95,77.45),(3.3,77.02),(2.5,76.64),(1.75,76.3),(1.12,75.85),(.66,75.25),(.48,74.5),(.45,73.6),(.72,73.75),(.9,74.5),(1.4,75.9),(3.0,76.6)]]),
                np.array([(s*x,z) for x,z in [(.5,73.55),(.9,73.9),(1.4,74.06),(2.3,74.34),(2.4,74.7),(.9,74.3)]])]
    return dim, rim


def shell():
    """Returns (points, triangles, paints) of the mask."""
    edge, hole = rings()
    edge = rounded(edge,sharp=30,parts=3)
    dim, rim = shades()
    under = np.array([(-4.6,80),(4.6,80),(4.6,77.85),(3.9,78.0),(3.0,78.24),(1.6,78.4),(0,78.45),(-1.6,78.4),(-3.0,78.24),(-3.9,78.0),(-4.6,77.85)])        # the ink under the headband
    flat, faces = sheet(edge,[hole],.32,marks=[*dim,*rim,CRACK,*FORKS,*LINES,under])
    m = flat[np.array(faces)].mean(1)
    on = lambda shapes: np.any([within(m,r) for r in shapes],axis=0)
    paints = np.where(on([under]),'line',np.where(on([CRACK,*FORKS,*LINES]),'crack',np.where(on(rim),'bonerim',np.where(on(dim),'bonedim','bone')))).tolist()
    return np.c_[flat[:,0],depth(flat[:,0],flat[:,1]),flat[:,1]], faces, paints


def lining():
    """The dark behind the holes: the same outline, a little smaller and deeper."""
    edge, _ = rings()
    c = np.array([0,74.5])
    flat, faces = sheet(c+(edge-c)*[.965,.975],(),.5)
    return np.c_[flat[:,0],depth(flat[:,0],flat[:,1])+.42,flat[:,1]], faces


def ink(by):
    """The contour behind the mask, its chin as sharp as the mask's own. Returns (points, triangles)."""
    flat, faces = sheet(swollen(rings()[0],by),(),.5)
    return np.c_[flat[:,0],depth(flat[:,0],flat[:,1]),flat[:,1]], faces


# The pointed flange at each temple, and the loose shard below each cheek: outline, its violet part, and the place in space of (x, z)
FLANGE = np.array([(3.7,75.2),(4.3,75.9),(5.0,76.7),(5.45,77.9),(5.62,79.1),(5.35,80.6),(4.85,79.5),(4.4,78.3),(3.95,77.2)])
FLANGE_RIM = np.array([(3.5,75.0),(5.2,76.4),(5.9,79.0),(5.6,81.0),(5.25,79.2),(4.95,77.9),(4.4,76.8),(3.7,76.1)])
FLANGE_HOLLOW = np.array([(4.3,76.55),(4.75,77.25),(5.08,78.3),(5.2,79.3),(4.8,78.5),(4.42,77.5)])
SHARD = np.array([(4.45,73.75),(3.62,72.8),(3.5,71.55),(4.3,72.2),(4.68,72.95)])
SHARD_RIM = np.array([(4.7,73.3),(4.25,72.9),(3.95,72.2),(3.4,71.3),(4.9,71.8)])


def plates(side, by):
    """flange and shard of one side (-1 his right): each (points, triangles, paints) and its contour (points, triangles)."""
    out = []
    for ring,rim,hollow,place in ((FLANGE,FLANGE_RIM,FLANGE_HOLLOW,lambda x: -2.35+(x-3.7)*1.7),(SHARD,SHARD_RIM,None,lambda x: -2.3+(x-3.4)*1.1)):
        ring, rim, hollow = ring*[side,1], rim*[side,1], [] if hollow is None else [hollow*[side,1]]
        flat, faces = sheet(ring,(),.3,marks=[rim,*hollow])
        middle = flat[np.array(faces)].mean(1)
        paints = np.where(within(middle,rim),'bonerim','bone').astype(object)
        for r in hollow:
            paints[within(middle,r)] = 'crack'
        flat_, faces_ = sheet(swollen(ring,by,1.9),(),.5)
        out.append(((np.c_[flat[:,0],place(np.abs(flat[:,0])),flat[:,1]],faces,paints.tolist()),(np.c_[flat_[:,0],place(np.abs(flat_[:,0])),flat_[:,1]],faces_)))
    return out
