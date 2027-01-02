"""His gloved right hand of phases 1 and 2: a palm, four fingers that part and a thumb, each with its own ink. Needs Blender.

  points, faces = hand(rem, 'open')        'open' (hanging, half relaxed, as in the owner's front picture), 'hook', 'fist', or a blend: ('open','hook',.4)

The faces are the same for every grip, so a drawing only lays the points anew. Rest pose, mm; it hangs on the bone RightHand."""
import numpy as np
from characters.corrupted_rem_cut import join, tube

# each finger: where its knuckle is (along the hand, across it: + is away from his body, over the palm), the lengths of its three bones, how thick it is, how far it stands aside (degrees)
FINGERS = [((4.1,-1.35,.05),(1.75,1.25,1.05),.56,-7), ((4.45,-.42,.18),(1.95,1.4,1.1),.58,-1), ((4.3,.52,.12),(1.8,1.3,1.05),.55,5), ((3.8,1.36,-.05),(1.4,1.0,.9),.48,12)]
# how far each of them is bent at its three joints, and the thumb: how far it comes over the palm, and its two bends
GRIPS = dict(open=([(10,16,12),(16,24,18),(27,34,24),(36,40,26)],(0,12,14)),
             hook=([(30,52,40),(34,56,44),(38,60,46),(42,60,46)],(14,26,24)),
             fist=([(78,98,62),(80,100,64),(82,100,64),(84,98,62)],(46,38,30)))


def frame(rem):
    """Along the hand, across it away from his body, and out of its back: the columns of a matrix, and the wrist."""
    wrist, elbow = rem.rest['RightHand'], rem.rest['RightForeArm']
    a = (wrist-elbow)/np.linalg.norm(wrist-elbow)
    n = np.array([0,-.94,.34])
    n -= a*(n@a)
    n /= np.linalg.norm(n)
    p = np.cross(n,a)
    p *= np.sign(-p[0])
    return np.stack([a,p,n],1), wrist


def grip_of(grip):
    if isinstance(grip,tuple):
        one, two, k = grip
        (a,b), (c,d) = GRIPS[one], GRIPS[two]
        return np.array(a)*(1-k)+np.array(c)*k, np.array(b)*(1-k)+np.array(d)*k
    return tuple(np.array(v,float) for v in GRIPS[grip])


def hand(rem, grip='open'):
    bends, (over,first,second) = grip_of(grip)
    parts = []
    # the palm, flat and a little wider at the knuckles
    rings = [(-1.1,1.25,1.0),(.2,1.45,1.05),(1.8,1.85,1.05),(3.3,2.0,.98),(4.3,1.85,.80),(4.75,1.45,.5)]
    a = np.linspace(0,2*np.pi,14,endpoint=False)
    p = np.concatenate([np.c_[np.full(14,s),w*np.cos(a),h*np.sin(a)] for s,w,h in rings])
    f = [(k*14+j,k*14+(j+1)%14,(k+1)*14+(j+1)%14,(k+1)*14+j) for k in range(len(rings)-1) for j in range(14)]+[tuple(range(13,-1,-1)),tuple(range(len(p)-14,len(p)))]
    parts.append((p,f))
    for (root,bones,thick,aside),bend in zip(FINGERS,bends):
        side = np.radians(aside)
        at, turn, path = np.array(root), 0., [np.array(root)-[1.3,0,.1]]
        for length,b in zip(bones,bend):
            path.append(at.copy())
            turn += np.radians(b)
            at = at+length*np.array([np.cos(turn)*np.cos(side),np.sin(side)*np.cos(turn*.6),-np.sin(turn)])
        path += [at-(at-path[-1])*.12,at]
        parts.append(tube(path,[thick*.9,thick*1.08,thick,thick*.9,thick*.74,thick*.3],sides=9,steps=15,up=(0,0,1)))
    # the thumb stands off toward his body and hangs beside the fingers
    o = np.radians(over)
    at, path = np.array([.7,-1.1,-.15]), [np.array([-.4,-.5,-.2])]
    way = np.array([.74,-.66*np.cos(o),-.16-.66*np.sin(o)])
    for length,b in zip((1.9,1.7,1.35),(0,first,second)):
        path.append(at.copy())
        k = np.radians(b)
        way = way/np.linalg.norm(way)
        way = way*np.cos(k)+np.array([.55,.35,-.75])*np.sin(k)
        at = at+length*way/np.linalg.norm(way)
    path += [at-(at-path[-1])*.12,at]
    parts.append(tube(path,[.8,.82,.7,.6,.5,.2],sides=9,steps=14,up=(0,0,1)))
    points, faces, _ = join(*parts)
    axes, wrist = frame(rem)
    return wrist+points@axes.T, faces
