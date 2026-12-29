"""Mizuchi, the tide spear: a dark blue lacquered shaft in wave bands, a wavy kris point in a dragon's jaw, a silk that runs
behind it like water. Measures from SpearVisual.cs, 49 mm to the metre. +X from his right (rear) hand to the point.
"""
from math import cos, pi, radians, sin
from mathutils import Vector as V
from characters.kage_weapons_parts import FIST, KageWeaponCostume
from costume import X, Y, Z, smooth
from dynamics import KageCostume
from parts import Solid, radial

BUTT, NECK, TIP = -27, 59, 81       # the butt spike, the dragon's collar and the point, mm from the rear hand
PALM = 3.1                          # mm from a wrist to the middle of his drawn glove
SILK = 9                            # links of the silk under the head


def tide_spear():
    w = Solid()
    r = .92
    stations, tones = [(BUTT+4,r,r)], []
    # Wave bands: deep blue with a lit thread, closer together toward the head.
    for x in (-20,-9.5,4,17,29,40,49.5):
        stations += [(x-1.4,r,r),(x-1.35,1.2,1.2),(x-.4,1.2,1.2),(x-.35,1.3,1.3),(x+.35,1.3,1.3),(x+.4,1.2,1.2),(x+1.35,1.2,1.2),(x+1.4,r,r)]
        tones += ['tideshaft','tideband','tideband','tideglow','tideglow','tideglow','tideband','tideband']
    stations.append((NECK-2,r,r))
    tones.append('tideshaft')
    w.profile(V(),Y,Z,stations,lambda i,j: 'tidelit' if tones[i]=='tideshaft' and j in (2,3) else tones[i],n=12)
    # The butt: a ring and a spike.
    w.profile(V(),Y,Z,[(BUTT,.1,.1),(BUTT+3.6,.9,.9),(BUTT+3.8,1.45,1.45),(BUTT+4.9,1.45,1.45),(BUTT+5.1,1.05,1.05)],
              ['tidesteel','tidesilver','tidesilver','tidefitting'],n=10)
    # The dragon's head: a muzzle that opens round the blade, brow, jaw and two swept horns.
    w.profile(V(),Y,Z,[(NECK-4,1.05,1.05),(NECK-3.7,1.6,1.7),(NECK-1.6,1.9,2.1),(NECK+1.4,2.0,2.6),(NECK+3.6,1.6,2.4),(NECK+5.4,.9,1.9)],
              ['tidefitting','tidesilver','tidefitting','tidesilver','tidefitting'],n=12)
    for side in (-1,1):
        w.cord(smooth([V((NECK+x,0,side*z)) for x,z in ((2.4,2.1),(-.2,3.9),(-3.4,5.0),(-7,5.2))]),[1.15,1.1,1.0,.85,.65,.4,.06],'tidesilver',n=8)
        w.cord([V((NECK+x,0,side*z)) for x,z in ((3.4,2.0),(5.8,2.9),(7.6,2.4))],[.8,.62,.08],'tidesilver',n=8)
        # The eye, on the side he shows and on the other.
        w.loft([[V((NECK+1.6+a*k,side*(1.95+.25*(1-k)),1.05+b*k)) for a,b in ((-1.0,0),(0,-.55),(1.1,.1),(0,.6))] for k in (1,.6)],['tideglow'])
    # The kris: three waves that die toward the point, a lit ridge down the middle.
    rings, n = [], 26
    for i in range(n+1):
        u = i/n
        x = NECK+3.2+(TIP-NECK-3.2)*u
        half = 2.75*(1-u**1.7)*(1+.10*sin(u*pi*6+1))+.03
        lift = 1.05*sin(u*pi*3.2)*(1-.75*u)
        t = .8*min(1,half/1.2)
        rings.append([V((x,h*t,lift+s*half)) for s,h in ((-1,0),(-.5,-.75),(.05,-1),(.55,-.7),(1,0),(.55,.7),(.05,1),(-.5,.75))])
    w.loft(rings,lambda i,j: ('tideedge','tidesteel','tidesteellit','tideedge','tideedge','tidesteellit','tidesteel','tideedge')[j])
    return w


class Polearm(KageWeaponCostume):
    """A long haft in both hands: Mizuchi and Nichirin."""
    HANDS = 'both'
    BUTT = 0            # mm from the rear hand to the butt, as the model has it

    def way(self, held, slide=0):
        """A blow in the air may point below the deck line of its strip: air=True, or true at that exposure. Physics gives the height."""
        if self.aloft():
            return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))
        return super().way(held,slide)

    def palm(self, side, elbow, wrist):
        """From the wrist to the middle of the glove as dynamics.py draws it (fist): flat in the picture, along hand and forearm."""
        along = self.rig.matrix_world.to_3x3()@self.bone(side+'Hand').vector
        fore = wrist-elbow
        along.x = fore.x = 0
        along = along.normalized()*min(1,along.length*200) if along.length>1e-5 else -Z
        return (along+(fore.normalized() if fore.length>1 else -Z)*.6).normalized()*PALM

    def grip(self, side):
        at = super().grip(side)
        if side=='Right':
            wrist = self.position('RightHand')
            hold = wrist+self.palm('Right',self.position('RightForeArm'),wrist)
            at.y, at.z = hold.y, hold.z
        return at

    def take(self, frame):
        if self.clip.get('plant'):
            self.stand_it(frame)
            return
        self.reach_haft(frame)
        held = self.held[0]
        if held.at!='hand':
            return
        # The haft goes through the middle of the drawn glove, and the other glove closes round it too.
        off = self.grip('Right')-super().grip('Right')
        hand = (self.rig.matrix_world@self.bone('RightHand').matrix).to_quaternion()
        held.rest = held.rest+hand.inverted()@(off/1000/self.rig.matrix_world.to_scale().x)
        if self.both:
            wrist, elbow = self.moved['LeftHand'], self.moved['LeftForeArm']
            target = wrist+(wrist-elbow).normalized()*FIST
            self.moved = {}
            shoulder, e, w = (self.position('Left'+n) for n in ('Arm','ForeArm','Hand'))
            for _ in range(5):
                wrist = target-self.palm('Left',elbow,wrist)
                elbow = self.bent(shoulder,elbow,wrist,(e-shoulder).length,(w-e).length)
            self.moved = {'LeftForeArm':elbow,'LeftHand':wrist}

    def stand_it(self, frame):
        """The butt on the deck and the shaft standing: plant=(mm ahead of his hips, mm over the deck) is where his fist holds it, whatever his shoulder does.

        He breathes, the weapon doesn't. The clip's slide is stood(height), so that the butt touches the deck.
        """
        held = self.held[0]
        self.moved, self.both = {}, False
        ahead, height = self.clip['plant']
        shoulder, elbow, wrist = (KageCostume.position(self,'Right'+n) for n in ('Arm','ForeArm','Hand'))
        upper, lower = (elbow-shoulder).length, (wrist-elbow).length
        spot = V((wrist.x,self.position('Hips').y-ahead,height))
        for _ in range(6):
            wrist = spot-self.palm('Right',elbow,wrist)
            elbow = self.bent(shoulder,elbow,wrist,upper,lower)
        self.moved = {'RightForeArm':elbow,'RightHand':wrist}
        slide = self.at_exposure('slide',0,frame)
        blade = radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))
        if not hasattr(held,'home'):
            held.home = held.rest.copy()
        hand = (self.rig.matrix_world@self.bone('RightHand').matrix).to_quaternion()
        shift = spot-KageWeaponCostume.grip(self,'Right')+blade*slide
        held.rest = held.home+hand.inverted()@(shift/1000/self.rig.matrix_world.to_scale().x)

    def reach_haft(self, frame):
        """Where the guiding hand can't reach the haft ahead of the rear one, it takes the length behind it."""
        held, slide = self.held[0], self.at_exposure('slide',0,frame)
        spec = held.spec
        if 'head' in spec:
            # Never on the head: with the shaft drawn far back there is little of it left ahead of the rear hand.
            near, far = spec['hold']
            held.spec = dict(spec,hold=(near,max(near,min(far,spec['head']+slide))))
        super().take(frame)
        held.spec = spec
        if self.both or held.at!='hand' or self.at_exposure('hands',self.HANDS,frame)!='both':
            return
        shoulder, elbow, wrist = (self.position('Left'+n) for n in ('Arm','ForeArm','Hand'))
        upper, lower = (elbow-shoulder).length, (wrist-elbow).length
        right = self.grip('Right')
        blade = radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))
        spots = [d for d in (6.5,6,-6,-7,-8,-9,-10,-12,-14) if d>self.BUTT+slide+2.5 and (right+blade*d-shoulder).length<=(upper+lower+FIST)*.985]
        if not spots:
            return
        target = right+blade*spots[0]
        for _ in range(3):
            wrist = target-(target-elbow).normalized()*FIST
            elbow = self.bent(shoulder,elbow,wrist,upper,lower)
        self.moved = {'LeftForeArm':elbow,'LeftHand':wrist}
        self.both = True


class Mizuchi(Polearm):
    BUTT = BUTT
    METAL = dict(tideshaft=(30,46,76), tidelit=(62,92,140), tideband=(34,112,172), tideglow=(150,220,255), tidefitting=(112,126,150),
                 tidesilver=(170,184,204), tidesteel=(142,164,188), tidesteellit=(204,220,234), tideedge=(240,249,255),
                 tidesilk=(48,148,232), tidesilkdark=(26,92,166))
    UNLIT = ('tideglow',)

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        self.silk(frame,travel,draw)

    def silk(self, frame, travel, draw):
        """The silk tied under the head: it streams behind the point and hangs when the spear is still."""
        held = self.held[0]
        for part in ('Tide silk','Tide silk ink'):
            if part in self.parts:
                self.parts[part].hide_render = held.at!='hand'      # it goes with the spear when his hands leave it
        if held.at!='hand':
            return
        aim = held.aim if draw else self.at_exposure('blade',0,frame)
        slide = self.at_exposure('slide',0,frame)
        way = radial(-radians(held.yaw))*cos(radians(aim))+Z*sin(radians(aim))
        shift = X*(self.weapon_shift if draw else 0)
        root = self.grip('Right')+shift+way*(slide+NECK-4.2)
        back = Y*.8-Z*.6
        guide = [root+travel-shift]
        for i in range(SILK):
            guide.append(guide[-1]+(back.lerp(-Z,min(1,i/5))).normalized()*2.1)
        wind = sin(frame*.23)+.4*sin(frame*.52)
        path = self.solve('Silk',guide,V((0,.22+.06*wind,-.5)),.16,.78,floor=None if self.aloft(frame) else 1.)
        if not draw:
            return
        path = [p-path[0]+root for p in path]
        for _ in range(3):      # it bends, it doesn't fold
            path = [path[0]]+[(a+b*2+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        path = smooth(path)
        if not self.aloft(frame):
            # moved with the haft, a silk that lay on the deck may hang below it: it lies on it still
            for p in path:
                p.z = max(p.z,2.2)
        n, rings = len(path)-1, []
        for i,p in enumerate(path):
            along = (path[min(n,i+1)]-path[max(0,i-1)]).normalized()
            across = X.cross(along)
            across = across.normalized() if across.length>.3 else Z
            thick = along.cross(across)
            half = (.55+1.35*min(1,i/n*2.2))*(1 if i<n-3 else (n-i)/3*.96+.04)
            tilt = .5*sin(frame*.2-6*i/n)
            face, edge = across*cos(tilt)+thick*sin(tilt), thick*cos(tilt)-across*sin(tilt)
            rings.append([p+face*(s*half)+edge*h for s,h in ((-1,-.16),(0,-.2),(1,-.16),(1,.16),(0,.2),(-1,.16))])
        ribbon = Solid()
        ribbon.loft(rings,lambda i,j: 'tidesilk' if j in (0,1,4) else 'tidesilkdark')
        self.articulated('Tide silk','Hips',ribbon,.5)
