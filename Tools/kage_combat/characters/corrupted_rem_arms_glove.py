"""Fingers for the gloved right hand of phases 1 and 2, which is the Tripo sculpt and has no finger bones. Plain numpy.

  from characters.corrupted_rem_arms_glove import curl
  base = glove.rest.copy(), glove.soft.copy()                                   # once, in Kit.__init__
  glove.rest, glove.soft = curl(rem,*base,rem.read('right','open'))             # in Kit.move, when draw

The four fingers bend together about the knuckles, as one mass, and the thumb turns in over them: that is all a closed glove shows at his size."""
import numpy as np

# how far the fingers roll in, how far the thumb comes over, degrees
GRIPS = dict(open=(0,0), hook=(62,10), fist=(150,26))


def thumb_of(rem, side, along):
    """The points of his sculpt that are the thumb: cut across the knuckles, the hand falls into the fingers and the thumb, which stands off toward his body. Kept with rem after the first time."""
    kept = rem.__dict__.setdefault('thumbs',{})
    if side in kept:
        return kept[side]
    d = rem.data
    near = np.nonzero((along(d['v'].astype(float))[:,0]>CUT)&(np.linalg.norm(d['v']-rem.rest[side+'Hand'],axis=1)<13))[0]
    label = np.full(len(d['v']),-1)
    label[near] = near
    f = d['f'][(label[d['f']]>=0).all(1)]
    while True:                                 # the lowest number spreads over each connected piece
        low = label[f].min(1)
        new = label.copy()
        for k in range(3):
            np.minimum.at(new,f[:,k],low)
        if (new==label).all():
            break
        label = new
    where = along(d['v'][near].astype(float))
    first = label[near[np.argmin(np.where(where[:,0]<CUT+1.6,where[:,1],9))]]
    kept[side] = d['v'][near].astype(float), label[near]==first
    return kept[side]


def curl(rem, points, soft=None, grip='open', side='Right'):
    """Points (and their soft normals) of his rest pose with the fingers bent. Give a whole region or a whole body: only what lies past the knuckles moves."""
    if isinstance(grip,tuple):
        one, two, k = grip
        roll, thumb = ((1-k)*np.array(GRIPS[one])+k*np.array(GRIPS[two])).tolist()
    else:
        roll, thumb = GRIPS[grip]
    points = np.asarray(points,float)
    if not roll and not thumb:
        return points if soft is None else (points,np.asarray(soft,float))
    sign = 1. if side=='Left' else -1.
    wrist, elbow = rem.rest[side+'Hand'], rem.rest[side+'ForeArm']
    a = (wrist-elbow)/np.linalg.norm(wrist-elbow)
    n = np.array([.0,-.94,.34])                # the back of the hand
    n = n-a*(n@a)
    n /= np.linalg.norm(n)
    p = np.cross(n,a)
    p *= np.sign(p[0]*sign)                     # away from his body
    q = points-wrist
    s, across, high = q@a, q@p, q@n
    hand = s>0
    # the thumb stands off toward his body
    def along(v):
        return np.stack([(v-wrist)@a,(v-wrist)@p],1)
    known, is_thumb = thumb_of(rem,side,along)
    first = hand&(s<=CUT)&(across<THUMB[0])
    for i in np.nonzero(s>CUT)[0]:
        first[i] = is_thumb[np.argmin(((known-points[i])**2).sum(1))]
    past = np.clip((s-KNUCKLE)/(TIP-KNUCKLE),0,1.1)*(hand&~first)
    angle = np.radians(roll)*past
    # a finger mass of even length laid on an arc
    far = np.maximum(s-KNUCKLE,0)
    with np.errstate(divide='ignore',invalid='ignore'):
        radius = np.where(angle>1e-4,far/np.maximum(angle,1e-4),0)
    mid = high+PALM
    new_s = np.where(angle>1e-4,KNUCKLE+np.sin(angle)*(radius+mid),s)
    new_h = np.where(angle>1e-4,-PALM+np.cos(angle)*(radius+mid)-radius,high)
    out = wrist+np.outer(new_s,a)+np.outer(across,p)+np.outer(new_h,n)
    turn = angle.copy()
    if thumb:
        root = wrist+a*THUMB[1]+p*THUMB[0]
        grow = np.clip((s-THUMB[1])/2.,0,1)*first
        t = np.radians(thumb)*grow
        r = points-root
        rs, ra = r@a, r@p
        out[first] = (root+np.outer(np.cos(t)*rs-np.sin(t)*ra,a)+np.outer(np.cos(t)*ra+np.sin(t)*rs,p)+np.outer(r@n-.5*np.sin(t)*rs,n))[first]
    if soft is None:
        return out
    soft = np.asarray(soft,float)
    c, d = np.cos(turn)[:,None], np.sin(turn)[:,None]
    sa, sn = (soft@a)[:,None], (soft@n)[:,None]
    return out, soft+(a*(sa*c+sn*d-sa))+(n*(sn*c-sa*d-sn))


KNUCKLE, TIP, PALM = 3.9, 9.4, .9               # mm from the wrist, and how deep under the back of the hand the bones run
THUMB = (-1.4,1.6)                              # below the cut the thumb lies further in than the first; it is rooted at the second
CUT = 4.7                                       # mm from the wrist: above this the thumb and the fingers are separate pieces
