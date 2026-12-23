"""What the costumes of Kage's heavy weapons share (kage_heavy.py). Needs Blender.

Clip field read here, beside those of kage_weapons_parts.py:
  roll   degrees the weapon has turned about its haft: 0 leads with the edge in a cut from above, 180 in one from below.
         One value, or one per exposure
hands is eased here: between 'right' and 'both' the left hand travels to the haft or away from it.
"""
from math import radians
from mathutils import Vector as V
from characters.kage_weapons_parts import FIST, KageWeaponCostume

LEAN = 7        # mm the left shoulder comes forward after a haft its arm can't quite reach
LET_GO = 12     # mm further out of reach before the hand has gone all the way back to its source


def smooth(t):
    t = max(0,min(1,t))
    return t*t*(3-2*t)


class HeavyCostume(KageWeaponCostume):
    HANDS = 'both'
    on = 0      # how far the left hand is on the haft: 1 closed on it, 0 where the source has it

    def take(self, frame):
        """The left hand comes to the haft and leaves it by degrees, so that it never jumps between two drawings."""
        super().take(frame)
        self.moved, self.both, self.on = {}, False, 0
        held, hands = self.held[0], self.clip.get('hands',self.HANDS)
        if held.at!='hand' or not held.solid:
            return
        words = hands if isinstance(hands,list) else [hands]*len(self.clip['frames'])
        keys = sorted(dict(zip(self.clip['frames'],[float(w=='both') for w in words])).items())
        on = next((u+(v-u)*smooth((frame-a)/(b-a)) for (a,u),(b,v) in zip(keys,keys[1:]) if a<=frame<=b),keys[0][1] if frame<keys[0][0] else keys[-1][1])
        if not on:
            return
        slide = self.at_exposure('slide',0,frame)
        blade, right = self.way(held,slide), self.grip('Right')
        shoulder, elbow, wrist = (super(KageWeaponCostume,self).position('Left'+n) for n in ('Arm','ForeArm','Hand'))
        near, far = held.spec.get('hold',(7,26))
        upper, lower = (elbow-shoulder).length, (wrist-elbow).length
        reach = (upper+lower+FIST)*.985
        want = max(near,min(far,(wrist-right).dot(blade)))
        spots = [near+(far-near)*i/96 for i in range(97)]
        gap = lambda d: (right+blade*d-shoulder).length
        near_enough = [d for d in spots if gap(d)<=reach]
        spot = min(near_enough,key=lambda d:abs(d-want)) if near_enough else min(spots,key=gap)
        # Out of reach, the shoulder leans in after the haft, and beyond that the hand lets go of it as it draws away.
        short = max(0,gap(spot)-reach)
        on *= smooth(1-max(0,short-LEAN)/LET_GO)
        if not on:
            return
        target, joint, hand = right+blade*spot, elbow, wrist
        lean = (target-shoulder).normalized()*min(short,LEAN)*on
        # On the haft the elbow hangs below the arm. The source's own may swing right round it.
        elbow = elbow.lerp(shoulder+V((-1,1.5,-9)),.75*on)
        shoulder, joint, elbow = shoulder+lean, elbow+lean, elbow+lean
        for _ in range(4):
            hand = target-(target-joint).normalized()*FIST
            joint = self.bent(shoulder,elbow,hand,upper,lower)
        hand = wrist.lerp(hand,on)
        line = hand-shoulder
        if line.length>upper+lower-.05:
            hand = shoulder+line*((upper+lower-.05)/line.length)
        self.moved = {'LeftArm':shoulder,'LeftForeArm':self.bent(shoulder,elbow,hand,upper,lower),'LeftHand':hand}
        self.on, self.both = on, True

    def lead_arms(self, trunk):
        """The weapon is a slab in the picture plane: keep it clear of the head and the scabbard, or it cuts through them.

        A hand below the neck carries it in front of both. A raised one leaves it on its own side of the head.
        """
        super().lead_arms(trunk)
        if self.held[0].at!='hand':
            return
        right, face = self.position('RightHand'), self.position('Head').x-6.6
        plane = right.x+self.weapon_shift
        if right.z<self.position('Neck').z+1:
            plane = min(plane,face-2.6,trunk-19)
        elif abs(plane-face)<2.6:
            plane = face+(2.6 if plane>face else -2.6)
        self.weapon_shift = self.shift['Right'] = plane-right.x
        if self.both:
            self.shift['Left'] = self.weapon_shift*self.on

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        if draw:
            self.parts['Held weapon'].rotation_euler.x = radians(self.at_exposure('roll',0,frame))
