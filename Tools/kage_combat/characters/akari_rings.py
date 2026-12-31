"""The ten engraved hoops and the Hannya. All lengths in mm, +X her left, -Y ahead."""
from math import asin, cos, exp, radians, sin, tau
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z
from wardrobe import SIDES, axes
from characters.akari_head import HEAD
from characters.kuroe_parts import keyed
from characters.raikon_parts import Shape, panel


HALF = .62                  # half the breadth of a hoop
ROOM = (2.14,2.06,1.97,1.86,1.76)   # the inside of each hoop, from her elbow to her wrist: loose on the arm, so that it hangs tilted
TILT = radians(27)          # how far a loose hoop turns its opening toward the camera


def hoop(inside):
    """A round lacquer hoop with a lit gold lip on each edge and one bold vine of gold in its channel. Its axis is Z."""
    model = Shape()
    n = 48
    # Half a breadth along the axis, and how far out from the inside: round lips, a shallow channel, a smooth wall within.
    section = [(-.84,0),(-1,.10),(-1,.24),(-.92,.36),(-.76,.38),(-.62,.34),(.62,.34),(.76,.38),(.92,.36),(1,.24),(1,.10),(.84,0)]
    tones = ['bronze','bronze','bronze','ringlit','lacquer','lacquer','lacquer','ringlit','bronze','bronze','bronze','bronze']
    spokes = [X*cos(tau*k/n)+Y*sin(tau*k/n) for k in range(n)]
    model.loft([[p*(inside+r)+Z*(h*HALF) for p in spokes] for h,r in section],tones,loop=True)
    def vine():
        # A broad stem that swings between the lips, with its rising strokes lit. Finer scrolls would turn to grey in the game.
        waves, steps = 6, 8
        def on(t, z, r=.34):
            a = tau*t/waves
            return (X*cos(a)+Y*sin(a))*(inside+r)+Z*(z*HALF)
        swing = lambda t: .24*sin(tau*t)
        model.loft([[on(k/steps,swing(k/steps)+z,r) for z,r in ((-.27,.39),(.27,.39),(.27,.32),(-.27,.32))] for k in range(waves*steps)],
                   ['ringgold']*(waves*steps),loop=True)
        for k in range(waves):
            model.loft([[on(k+t,swing(t)+z,r) for z,r in ((-w,.405),(w,.405),(w,.35),(-w,.35))] for t,w in ((-.27,.05),(-.1,.17),(.1,.17),(.27,.05))],['ringlit']*3)
    model.drawn(0,vine)
    return model


def mirror(points):
    return points+[(-x,z) for x,z in reversed(points) if x]


# The Hannya, flat: how far round (mm on a radius of FLAT) and up.
FLAT = 6.1
RIM = mirror([(0,10.9),(2.6,10.65),(5.6,9.65),(7.9,8.3),(8.45,6.7),(8.8,5.5),
              (8.3,4.8),(7.45,4.05),(7.64,3.1),(6.8,1.8),(4.2,.85),(2.8,-.1),(1.4,-.48),(0,-.58)])
# Height above chin, half width, depth. The chin and nose break the profile.
CARVED = [(-.6,3.1,6.12),(.3,3.74,6.54),(1.2,4.56,6.65),(2.8,5.22,7.27),(3.8,5.32,6.94),
          (4.48,5.65,6.8),(5.54,5.59,6.46),(6.9,6.76,8.35),(8.5,6.94,8.6),(11,6.51,8.0)]


def worn(a, z):
    """How much nearer to her the shell sits than it is carved, a radians round from the front: most beside her nose, where her eyes lie far back, and under her chin.
    Its forehead and the horns stay out over her bangs."""
    ease = lambda t: max(0,min(1,t))**2*(3-2*max(0,min(1,t)))
    side = ease((abs(a)-.10)/.45)
    return ease((6.2+1.5*side-z)/1.5)*(.95+.5*side)+.45*ease((4-z)/3.6)


def shell(a, z, lift=0):
    """A point of the mask as she wears it: how far to her left and how far ahead."""
    w, d = keyed(CARVED,z)
    nose = 1.96*exp(-((z-4.27)/.72)**2-(a/.32)**2)
    brow = .68*exp(-((z-5.8-abs(a)*1.54)/.61)**2)
    return (w+lift+brow)*sin(a), (d+lift+brow)*cos(a)+nose-worn(a,z)


def tucked(points):
    """Her hair with the mask on: what would come through the shell from inside, or hang over it, lies behind it. points: (left, back, up), before HEAD scales them."""
    out = points.copy()
    low, high = min(z for _,z in RIM), max(z for _,z in RIM)
    for i,(x,y,z) in enumerate(points):
        if y>0 or not low<z<high or abs(x)>=keyed(CARVED,z)[0]:
            continue
        a = asin(x/keyed(CARVED,z)[0])
        rim = max(x0+(x1-x0)*(z-z0)/(z1-z0) for (x0,z0),(x1,z1) in zip(RIM,RIM[1:]+RIM[:1]) if z0!=z1 and min(z0,z1)<=z<=max(z0,z1))
        inside = min(1,max(0,rim-abs(a)*FLAT)/.8)       # close to the rim it is let go again
        out[i,1] = max(y,y+(.7-shell(a,z)[1]-y)*inside)
    return out


def hannya():
    """A carved shell over her finished face. Cut through to her own eyes under the raised brow."""
    model = Shape()
    slit = [(1.75,5.12),(2.5,5.92),(4.2,6.54),(6.7,7.14),(5.45,5.82),(4.35,5.24),(2.92,4.94)]
    mouth = mirror([(0,2.95),(2.4,2.92),(4.5,3.18),(6.1,4.0),(5.9,2.95),(5.34,2.05),(4.1,1.32),(2.5,1.06),(0,1.24)])
    marks = [('seam',mouth),('boneshade',mirror([(0,.14),(2.2,.32),(4.5,1.1),(3.15,.35),(1.1,-.45),(0,-.46)]))]
    holes = []
    for side in (-1,1):
        def mark(tone,p):
            marks.append((tone,[(side*x,z) for x,z in p]))
        holes.append([(side*x,z) for x,z in slit])
        mark('boneshade',[(.35,6.04),(2,7.9),(4.3,8.22),(7.9,8.36),(6.5,6),(4.4,5.06),(1.5,4.55)])
        mark('crimson',[(.2,7.95),(1.42,6.14),(4.6,7.35),(6.46,7.77),(8.35,8.98),(7.2,6.95),(4.9,4.91),(2,4.46),(.74,5.3)])
        mark('lash',[(1,5.43),(2.65,6.6),(5.2,7.25),(7.35,7.43),(5.1,5.23),(2.52,4.5)])
        mark('crimson',[(3.65,4.2),(6.88,5.5),(8.46,6.85),(7.8,5.17),(6.35,4.4)])
        mark('boneshade',[(2,3.91),(4.7,3.73),(6.95,4.49),(5.26,3.45),(2.64,3.24)])
        mark('seam',[(.36,3.97),(1.6,4.31),(1.29,3.83)])
        for i in range(6):
            x = i*.96
            h = 2.89+.032*x*x
            mark('bone',[(x+.06,h),(x+.91,h+.06),(x+.79,h-(1.42 if i==4 else .72)),(x+.21,h-.68)])
            h = 1.16+.036*x*x
            mark('boneshade',[(x+.06,h),(x+.44,h+(1.12 if i==3 else .58)),(x+.85,h+.09)])
    panel(model,RIM,'bone',marks,holes,cell=.35,lift=(-.26,0),edge='boneshade')
    for i,p in enumerate(model.vertices):
        x, ahead = shell(p.x/FLAT,p.z,-p.y)
        model.vertices[i] = V((x,-ahead,p.z))*HEAD
    for side in (-1,1):
        # The far horn sweeps farther forward, so that both read in profile.
        path = [V((side*x,-y-(1 if side>0 else -1)*s,z))*HEAD for x,y,s,z in
                ((3.63,5.95,.47,8.51),(4,6.67,.72,9.42),(4.48,7.69,1.05,10.58),
                 (4.84,8.34,1.38,12.08),(5.02,8.65,1.64,13.7),(5.16,8.41,1.85,15.52),(5.08,7.97,1.99,16.7))]
        model.cord(path,[1.35,1.33,1.04,.74,.48,.21,.025],lambda i,j:'crimson' if i==0 else 'bone',n=14)
    return model


class Rings:
    def rings_build(self):
        mask = hannya().translate(self.skull)
        self.hannya = self.mount('Hannya','Head',mask,.16)
        self.hannya.hide_render = True
        # Her hair has a second shape, for the mask.
        hair = self.parts['Hair']
        points = np.array([tuple(v.co) for v in hair.data.vertices])
        skull = np.array(tuple(self.skull))
        hair.shape_key_add(name='Loose')
        self.under = hair.shape_key_add(name='Under the mask')
        self.under.data.foreach_set('co',(tucked((points-skull)/HEAD)*HEAD+skull).ravel())
        for i in range(5):
            model = hoop(ROOM[i])
            self.solid[i] = model
            self.points[i] = np.array([tuple(v) for v in model.vertices])

    def at_frame(self, name, default, frame):
        # A hoop leaves in one drawing. Two exposures of the same source pose can have different counts.
        if name in ('right','left','rings','off_rings','mask'):
            value = self.clip.get(name,default)
            if isinstance(value,list):
                value = value[self.exposure]
            return 'open' if value=='palm' else value
        return super().at_frame(name,default,frame)

    def reach_arms(self, frame):
        out = {}
        chest = self.frame('Spine2')
        for side in SIDES:
            sign = -1 if side=='Right' else 1
            joint, bend, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder = joint-chest@V(((1.5 if side=='Right' else 2.5)*sign,0,.15 if side=='Right' else .9))
            upper, lower = (bend-joint).length, (hand-bend).length
            free = self.beside(side,hand,8.6,7.0)
            elbow = self.bent(shoulder,bend-chest@V((1.0*sign,0,0)),free,upper*1.02,lower*1.02)
            out[side] = shoulder, elbow, free, None
        return out

    def clear_hoops(self):
        """Slide each forearm in depth only, keeping both joints and the line between them clear of the cloth."""
        skirt = self.sheets['skirt'].p
        cloth = skirt[:len(skirt)//2].reshape(-1,3)
        trunk = np.array([tuple(self.at(k,a,self.bust(k,a))) for k in np.arange(0,6.1,.5) for a in range(-180,180,15)])
        points = np.vstack((cloth,trunk))
        margin = np.repeat([5.2,3.1],[len(cloth),len(trunk)])
        lines = {}
        for side in SIDES:
            _,elbow,hand,_ = self.arms_now[side]
            lines[side] = np.linspace(tuple(elbow),tuple(hand),15)
        near,far = sorted(SIDES,key=lambda side:self.arms_now[side][0].x)
        for side,sign in ((near,-1),(far,1)):
            shoulder,elbow,hand,_ = self.arms_now[side]
            line = lines[side]
            dy = line[:,None,1:]-points[None,:,1:]
            gap = margin**2-np.einsum('ijk,ijk->ij',dy,dy)
            shift = np.where(gap>0,sign*(points[:,0]-line[:,None,0])+np.sqrt(np.maximum(0,gap)),0).max()
            shift = max(0,shift)
            if side==far:
                d = lines[near][None,:,:]-line[:,None,:]
                gap = 5.5**2-d[:,:,1]**2-d[:,:,2]**2
                shift = max(shift,np.where(gap>0,d[:,:,0]+np.sqrt(np.maximum(0,gap)),0).max())
            delta = X*(sign*shift)
            line[:,0] += delta.x
            self.arms_now[side] = shoulder,elbow+delta,hand+delta,None

    def rings_draw(self, frame):
        stance = self.clip.get('stance')
        masked = self.at_frame('mask',stance=='demon',frame)
        self.hannya.hide_render = not masked
        self.under.value = 1. if masked else 0.
        count = {'crimson':3, 'demon':0}.get(stance,5)
        for side in SIDES:
            shoulder, elbow, hand, _ = self.arms_now[side]
            fore = hand-elbow
            along = fore.normalized()
            n = self.at_frame('rings' if side=='Right' else 'off_rings',count,frame)
            # A loose hoop hangs tilted: we look a little into it from the side of her hand, or from the elbow where the arm points away from us.
            toward = -along.x
            lies = asin(max(-1,min(1,toward)))
            tilt = max(0,min(TILT-lies,(lies+radians(38))*2.2,TILT)) if lies<TILT else 0
            flat = (-X-along*toward)
            axis = along*cos(tilt)+(flat.normalized() if flat.length>.05 else Z)*sin(tilt)
            u,v = axes(axis,self.frame(side+'ForeArm')@Y)
            turn = Matrix((u,v,axis)).transposed()
            # From the crook of the elbow, which a folded arm fills, to the wrist.
            fold = max(0,min(1,-(elbow-shoulder).normalized().dot(along)*1.4))
            first = 1.75+1.15*fold
            pitch = (fore.length-2.35-first)/4
            for i in range(5):
                name = side+' hoop '+str(i)
                if i<n:
                    # One last hoop in the after-scene slides down to the wrist.
                    at = along*(first+(4 if self.clip.get('wrist') else i)*pitch)
                    self.placed(name,side+'ForeArm',i,elbow+at,turn,.16)
                if name in self.parts:
                    self.parts[name].hide_render = i>=n
