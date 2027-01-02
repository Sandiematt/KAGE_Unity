"""The stiff and the wide parts of what Corrupted Rem wears that his model has too closed: the mouths of his sleeves and his standing collar. Needs Blender. Millimetres.

A sleeve is a wide bell over the arm of the model: on the upper side it lies on the arm, on the lower one it hangs away from it to a corner, and a pale band goes round its mouth. What is drawn
on it is the seventh cell of corrupted_rem_cloth.png, the same on both halves.
"""
from math import cos, pi, radians, sin
import numpy as np
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z
from characters.raikon_parts import INNER, Shape

# distance down the arm from the shoulder: how far the cloth is from the arm on its upper side, on its lower one and to both sides, and how far the lower side hangs
BELL = [(2.6,3.2,3.3,3.3,0.), (4.5,3.6,3.9,3.9,.1), (7.0,3.8,4.5,4.2,.4), (9.5,3.8,5.1,4.4,1.1), (12.0,3.5,5.6,4.5,2.1), (14.2,3.1,6.0,4.5,3.3), (16.0,2.8,6.2,4.4,4.5)]
AROUND = 24
# The collar at rest: degrees round from ahead, then sideways, ahead and up, at its foot and at its upper edge
COLLAR = [(34,(3.0,-4.4,72.2),(3.5,-5.2,76.2)), (60,(4.2,-3.2,73.0),(4.5,-3.8,76.8)), (90,(4.8,-.8,73.7),(4.9,-.9,77.3)), (120,(4.4,1.7,74.1),(4.6,2.0,77.6)), (150,(2.6,3.3,74.3),(2.8,3.8,77.8)),
          (180,(0,3.8,74.4),(0,4.3,77.9))]


class Garments:
    def bell(self, side):
        shoulder, elbow, hand, _ = self.arms_now[side]
        first, second = elbow-shoulder, hand-elbow
        long = first.length
        out = (self.frame('Spine2')@X)*(1 if side=='Left' else -1)
        rings = []
        # Round a bent elbow the cloth is taken up: it hangs less, and its corner stays by the arm.
        loose = .25+.75*max(0.,min(1.,(first.normalized().dot(second.normalized())-.05)/.75))
        # The lower side is the one the cloth's weight goes to, and behind him on an arm that hangs. It is carried round the elbow with the arm.
        start = first.normalized()
        lower = -Z*.75+Y*.55
        lower = lower-start*lower.dot(start)
        lower = lower.normalized() if lower.length>.1 else start.orthogonal().normalized()
        turn = start.rotation_difference(second.normalized())
        for s,over,under,wide,hang in BELL:
            hang, under = hang*loose, over+(under-over)*(.5+.5*loose)
            at = shoulder+first*(s/long) if s<=long else elbow+second.normalized()*(s-long)
            bend = min(1,max(0,(s-long+3.)/5.5))
            part = Quaternion().slerp(turn,bend)
            axis, low = part@start, part@lower
            aside = axis.cross(low).normalized()
            ring = []
            for k in range(AROUND+1):
                a = 2*pi*k/AROUND-pi                # 0 is the lower side, in the middle of the drawing
                c, d = cos(a), sin(a)
                r = (under*max(0,c)**1.0 if c>0 else 0)
                p = at+low*(c*(under if c>0 else over))+aside*(d*wide)
                p += -Z*(hang*max(0,c)**2.2)
                ring.append(p)
            rings.append(ring)
        # and back inside, so that one looks into it
        mouth = len(rings)
        for i,(k,small) in enumerate(((mouth-1,.90),(mouth-2,.80),(mouth-3,.70))):
            middle = sum(rings[k][:-1],V())/AROUND
            rings.append([middle.lerp(p,small) for p in rings[k]])
        name = side+' sleeve'
        p = np.array([[tuple(v) for v in r] for r in rings])
        new = name not in self.parts
        m, n = p.shape[:2]
        if new:
            s = self.models[name] = Shape()
            s.vertices = [V(v) for v in p.reshape(-1,3)]
            s.faces = [(i*n+k,i*n+k+1,(i+1)*n+k+1,(i+1)*n+k) for i in range(m-1) for k in range(n-1)]
            s.colors = ['cloth']*len(s.faces)
            # No line where the cloth leaves the shoulder: there it is one with the sleeve of the model.
            s.marks += [(0,n,0.),(n,2*n,.35)]
        ob = self.lay(name,side+'Arm',p.reshape(-1,3),self.models[name],INNER)
        if new:
            down = [0.]+[.97*(s-BELL[0][0])/(BELL[-1][0]-BELL[0][0]) for s,*_ in BELL[1:]]+[.985,.99,.995]
            at = np.array([((2+.02+.96*k/(n-1))/4,1-(1+.004+.99*down[i])/2) for i in range(m) for k in range(n)])
            corner = np.empty(len(ob.data.loops),int)
            ob.data.loops.foreach_get('vertex_index',corner)
            ob.data.uv_layers.new(name='paint').data.foreach_set('uv',at[corner].astype(np.float32).ravel())

    def collar(self):
        """It stands by itself, stiff, with a corner on both sides of his throat and a pale edge."""
        r, at = self.bones_now['Spine2']
        put = lambda p: V(r@(np.array(p)-self.joint['Spine2'])+at)
        rows = [(a,lo,hi) for a,lo,hi in COLLAR]+[(360-a,(-lo[0],*lo[1:]),(-hi[0],*hi[1:])) for a,lo,hi in COLLAR[-2::-1]]
        fine = []
        for i in range(len(rows)-1):
            for t in (0,.5):
                fine.append([tuple(x+(y-x)*t for x,y in zip(rows[i][k],rows[i+1][k])) for k in (1,2)])
        fine.append([rows[-1][1],rows[-1][2]])
        rings = []
        for lo,hi in fine:
            lo, hi = np.array(lo), np.array(hi)
            way = np.array((lo[0],lo[1],0))
            way = way/np.linalg.norm(way)
            spot = lambda t, off: lo+(hi-lo)*t+way*off
            rings.append([put(spot(0,.25)),put(spot(.5,.30)),put(spot(.90,.30)),put(spot(1.,.25)),put(spot(1.,-.25)),put(spot(.90,-.28)),put(spot(.5,-.25)),put(spot(0,-.25))])
        n, last = len(rings[0]), len(rings)-2
        s = Shape()
        def paint(i, j):
            if j in (2,3) or i in (0,last) and j in (0,1):
                return 'linen' if j!=3 else 'linen'
            return 'hairdark' if j in (4,5,6) else 'coat'
        # The outermost rings are a narrow pale edge down the front.
        a, b = rings[0], rings[1]
        rings[1] = [p.lerp(q,.28) for p,q in zip(a,b)]
        a, b = rings[-1], rings[-2]
        rings[-2] = [p.lerp(q,.28) for p,q in zip(a,b)]
        s.loft(rings,paint)
        self.articulated('Collar','Spine2',s)
