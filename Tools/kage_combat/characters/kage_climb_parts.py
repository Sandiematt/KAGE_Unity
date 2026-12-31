"""Kage on a chain, and with something in his arms (kage_climb.py). Needs Blender.

The takes move his trunk and his head. A clip's field `plan` holds what they can't know: where his hands and feet are held by something that is not him. It
is a dict of tracks over the clip's own time (the numbers of its `frames`), each a list of keys (time, values...) with a smooth curve through them. Places are
millimetres of the drawing: forward of the pivot the game stands him on, and up from the deck line.

  period             the clip is a loop of so many frames, and its tracks go round with it
  hips               (forward, up, share). Without it the take and the clip's ground have them
  footR footL        (forward, up, pitch, share): the ankle, and how far the toes point down, degrees. A flat sole has its ankle 6.17 up
  handR handL        (forward, up, share): the middle of the fist
  load               (forward, up, turn, reach back, reach on): the middle of the base of what he carries, how far it is tipped back towards him, and where along
                     the base his right and his left fist lie under it. The fists follow it
  held               (first, last): the frames in which the thing is in his hands. They alone have the points loadBack and loadFront in the manifest
  grip               share: how much of the load the hands take, for the way to it and away from it. 1 by default
  elbows             (forward, up) pole the elbows bend towards. The take's own bend without it
  sway               mm the load gives to the rise of his hips above `sway_at`, for a walk

A share of 0 leaves a limb to the take.
"""
import bisect
from math import cos, radians, sin, pi

from mathutils import Matrix, Quaternion, Vector as V

import dynamics

PALM = dynamics.PALM_AT
UNDER = 2.2         # mm from the middle of a fist to the base that lies on it
ENDS = 15.          # mm to either side of the middle of the base that the two exported points lie
DEEP = dict(Right=-9.,Left=3.)      # how near the camera each fist is while he carries, mm


def track(keys, t, period=None):
    """The values of a track at a time. The curve goes through every key and never overshoots; a loop closes on itself."""
    if period:
        t %= period
        first, last = keys[0], keys[-1]
        keys = [(last[0]-period,*last[1:]),*keys,(first[0]+period,*first[1:])]
        if len(keys)>3:
            keys = [(keys[-3][0]-period,*keys[-3][1:]),*keys,(keys[2][0]+period,*keys[2][1:])]
    times = [k[0] for k in keys]
    if t<=times[0]:
        return list(keys[0][1:])
    if t>=times[-1]:
        return list(keys[-1][1:])
    i = bisect.bisect_right(times,t)-1
    h = times[i+1]-times[i]
    u = (t-times[i])/h
    found = []
    for c in range(1,len(keys[0])):
        slope = lambda a: (keys[a+1][c]-keys[a][c])/(times[a+1]-times[a])

        def at(a):
            if a in (0,len(keys)-1):
                return 0.
            p, q = slope(a-1), slope(a)
            return 0. if p*q<=0 else 2*p*q/(p+q)
        a, b = keys[i][c], keys[i+1][c]
        found.append(a*(1+2*u)*(1-u)**2+h*at(i)*u*(1-u)**2+b*u*u*(3-2*u)+h*at(i+1)*u*u*(u-1))
    return found


class Climber(dynamics.KageCostume):
    load = None         # (forward, up, turn) of the thing in his hands in this drawing, None with empty ones

    # ---- the rig ----------------------------------------------------------
    def fresh(self):
        import bpy
        bpy.context.view_layer.update()

    def swing(self, name, turn):
        """Turn a bone, and all that hangs from it, about its joint in the world."""
        p, world = self.bone(name), self.rig.matrix_world
        now = world @ p.matrix
        at = Matrix.Translation(now.translation)
        p.matrix = world.inverted() @ at @ turn.to_matrix().to_4x4() @ at.inverted() @ now
        self.fresh()

    def limb(self, names, target, pole):
        """Bring the end of a chain of two bones to a place, its middle joint towards the pole. All in mm."""
        a, b, c = (self.position(n) for n in names)
        upper, lower = (b-a).length, (c-b).length
        line = target-a
        d = max(abs(upper-lower)+.1,min((upper+lower)*.9995,line.length))
        axis = line.normalized()
        side = pole-axis*pole.dot(axis)
        side = side.normalized() if side.length>1e-3 else V((0,-1,0))
        along = (upper**2+d**2-lower**2)/(2*d)
        middle = a+axis*along+side*max(0,upper**2-along**2)**.5
        self.swing(names[0],(b-a).rotation_difference(middle-a))
        b, c = self.position(names[1]), self.position(names[2])
        self.swing(names[1],(c-b).rotation_difference(a+axis*d-b))

    def flat_foot(self, side, pitch, share):
        """The boot level and straight ahead, its toes down by the pitch."""
        rig, p = self.rig, self.bone(side+'Foot')
        world = rig.matrix_world
        level = Quaternion((1,0,0),radians(pitch)) @ Quaternion((1,0,0),-pi/2) @ world.to_quaternion() @ p.bone.matrix_local.to_quaternion()
        now = world @ p.matrix
        turn = now.to_quaternion().slerp(level,share)
        p.matrix = world.inverted() @ Matrix.LocRotScale(now.translation,turn,now.to_scale())
        for q in p.children_recursive:
            q.rotation_quaternion = q.rotation_quaternion.slerp(Quaternion(),share)
        self.fresh()

    def palm(self, side):
        """The middle of the fist, as fist() draws it."""
        turn = self.rig.matrix_world.to_3x3()
        wrist, elbow = self.position(side+'Hand'), self.position(side+'ForeArm')
        along, fore = turn @ self.bone(side+'Hand').vector, wrist-elbow
        along.x = fore.x = 0
        along = along.normalized()*min(1,along.length*200) if along.length>1e-5 else V((0,0,-1))
        along += (fore.normalized() if fore.length>1 else V((0,0,-1)))*.6
        return wrist+(along.normalized() if along.length>.1 else V((0,0,-1)))*PALM

    def reach(self, side, target, share, pole, along=None):
        """Bring a fist to a place, the knuckles along a line if one is given."""
        names = [side+n for n in ('Arm','ForeArm','Hand')]
        start = self.palm(side)
        target = start.lerp(target,share)
        a, b, c = (self.position(n) for n in names)
        own = b-(a+c)/2
        pole = own.normalized().lerp(pole.normalized(),share) if pole else own
        aim = along or (c-b).normalized()
        for _ in range(4):
            wrist = self.position(names[2])
            self.limb(names,target-(self.palm(side)-wrist),pole)
            if along:
                now = (self.rig.matrix_world.to_3x3() @ self.bone(names[2]).vector).normalized()
                self.swing(names[2],Quaternion().slerp(now.rotation_difference(aim),share))

    # ---- a drawing --------------------------------------------------------
    def hold(self, plan, t, cuffs):
        """Put the pose where the plan has it. Returns the cuffs of the trousers, which hang from the shins."""
        period = plan.get('period')
        at = lambda name: track(plan[name],t,period)
        self.load = None
        if 'hips' in plan:
            forward, up, share = at('hips')
            now = self.position('Hips')
            self.rig.location += V((0,-forward-now.y,up-now.z))*share/1000
            self.fresh()
        for side in ('Right','Left'):
            if 'foot'+side[0] not in plan:
                continue
            forward, up, pitch, share = at('foot'+side[0])
            if share<=0:
                continue
            names = [side+n for n in ('UpLeg','Leg','Foot')]
            ankle = self.position(names[2])
            # the knee goes ahead, and a little out
            self.limb(names,ankle.lerp(V((ankle.x,-forward,up)),share),V((-.12 if side=='Right' else .12,-1,.35)))
            self.flat_foot(side,pitch,share)
        _, _, cuffs = self.measure()
        pole = None
        if 'elbows' in plan:
            forward, up = at('elbows')
            pole = V((0,-forward,up))
        if 'load' in plan:
            forward, up, turn, back, on = at('load')
            if plan.get('sway'):
                up += (self.position('Hips').z-plan['sway_at'])*plan['sway']
            share = at('grip')[0] if 'grip' in plan else 1.
            line, over = V((0,-cos(radians(turn)),sin(radians(turn)))), V((0,sin(radians(turn)),cos(radians(turn))))
            middle = V((0,-forward,up))
            for side,along in (('Right',back),('Left',on)):
                if share>0:
                    place = middle+line*along-over*UNDER
                    place.x = self.position('Hips').x+DEEP[side]
                    out = V((-.35 if side=='Right' else .35,0,0))
                    self.reach(side,place,share,(pole or V((0,.55,-1)))+out,(line+over*.35).normalized())
            first, last = plan.get('held',(-1e9,1e9))
            if first-1e-6<=t<=last+1e-6:
                self.load = forward, up, turn
        for side in ('Right','Left'):
            if 'hand'+side[0] in plan:
                forward, up, share = at('hand'+side[0])
                if share>0:
                    self.reach(side,V((self.position(side+'Hand').x*.4+DEEP[side]*.6,-forward,up)),share,pole)
        return cuffs

    def step(self, frame, travel, cuffs, draw):
        plan = self.clip.get('plan')
        if plan:
            cuffs = self.hold(plan,frame,cuffs)
        super().step(frame,travel,cuffs,draw)

    def anchors(self):
        """And the base of what he carries, by a point to either side of its middle: contract.ANCHORS, load."""
        found = dict(super().anchors(),loadBack=None,loadFront=None)
        if self.load:
            forward, up, turn = self.load
            line = V((0,-cos(radians(turn)),sin(radians(turn))))*ENDS
            middle = V((self.position('Hips').x-14,-forward,up))
            found.update(loadBack=(middle-line)/1000,loadFront=(middle+line)/1000)
        return found
