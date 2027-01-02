"""The skeleton Corrupted Rem is drawn on, out of the owner's 3D model (assets/corrupted_rem/Rem_rigged.fbx) at 51 mm a metre: its joints at rest, and where the game's skeleton has them. Needs Blender.

At that size his hips, knees and ankles stand where the rig's do, with legs, shins and torso of the costume; his arms are 1.17 and 1.12 of the rig's. Nothing of the model's surface is drawn.
"""
import numpy as np
from mathutils import Matrix, Vector as V

SIDES = ('Right','Left')
# Upright, mm: +X his left, -Y ahead, +Z up.
JOINT = dict(
    Hips=(.1,-.45,47.07), Spine=(.1,-.38,52.58), Spine1=(.1,-.31,59.01), Spine2=(.1,-.23,66.36), Neck=(.1,-.13,74.62), Head=(.1,-.16,76.76),
    LeftShoulder=(2.22,-.09,72.61), LeftArm=(6.3,-.02,68.59), LeftForeArm=(15.18,-.5,59.88), LeftHand=(24.14,-4.16,51.94), LeftUpLeg=(7.08,-.33,44.01), LeftLeg=(8.15,-.35,22.36), LeftFoot=(9.62,-.17,5.8),
    LeftToeBase=(10.41,-7.69,.32), RightShoulder=(-2.02,-.17,72.61), RightArm=(-6.1,-.24,68.59), RightForeArm=(-14.98,-.41,59.88), RightHand=(-23.94,-4.09,51.94), RightUpLeg=(-6.88,-.38,44.01),
    RightLeg=(-7.95,-.42,22.36), RightFoot=(-9.42,-.25,5.8), RightToeBase=(-10.21,-7.69,.32))
SOLE = -6.67            # his soles under his ankles, mm
ENDS = dict(Shoulder='Arm',Arm='ForeArm',ForeArm='Hand',UpLeg='Leg',Leg='Foot',Foot='ToeBase')


def matrix(q):
    return np.array(q.to_matrix())


def held(rest, now, free=45., more=13.):
    """A collar bone stays within what a shoulder can do, degrees from how it rests on the chest. Blended between two poses, the rig's may go round the long way, and his arms would change sides."""
    a, b = V(rest), V(now)
    angle = np.degrees(a.angle(b))
    if angle<=free:
        return now
    return np.array(tuple(a.normalized().slerp(b.normalized(),(free+more*(1-np.exp((free-angle)/25)))/angle)))*b.length


class Body:
    def begin(self):
        self.joint = {n:np.array(p) for n,p in JOINT.items()}
        # From the way a limb of the model hangs at rest to the way the rig's does.
        self.hang_ = {}
        for side in SIDES:
            for bone,end in ENDS.items():
                a, b = (self.rig.data.bones['mixamorig:'+side+n].head_local for n in (bone,end))
                rig = self.upright@(self.rig.matrix_world.to_3x3()@(b-a))
                self.hang_[side+bone] = V(self.joint[side+end]-self.joint[side+bone]).rotation_difference(rig)

    def bones(self):
        """Where the joints of the model are in this pose, mm: {bone: place}."""
        at = lambda n: np.array(tuple(self.position(n)))
        turn = lambda n: matrix(self.frame(n)@self.hang_[n])
        out = {n:at(n) for n in ('Hips','Spine','Spine1','Spine2','Neck','Head')}
        hips, chest = matrix(self.frame('Hips')), matrix(self.frame('Spine2'))
        for side in SIDES:
            # The renderer turns his hips and leaves the legs where they were (open_stance): both thighs would come out of one place. Here they come out of the hips as those are turned, and the
            # feet stay where they stand.
            socket = out['Hips']+hips@(self.joint[side+'UpLeg']-self.joint['Hips'])
            old = [at(side+b) for b in ('UpLeg','Leg','Foot','ToeBase')]
            aside = np.array((socket[0]-old[0][0],0,0))
            foot = old[2]+aside
            thigh, shin = np.linalg.norm(old[1]-old[0]), np.linalg.norm(old[2]-old[1])
            knee = self.bent(V(socket),V(old[1]+aside+(socket-old[0]-aside)*.5),V(foot),thigh,shin)
            out.update({side+'UpLeg':socket,side+'Leg':np.array(tuple(knee)),side+'Foot':foot,side+'ToeBase':old[3]+aside})
            place = out['Spine2']+chest@(self.joint[side+'Shoulder']-self.joint['Spine2'])
            out[side+'Shoulder'] = place
            for b,end in (('Shoulder','Arm'),('Arm','ForeArm'),('ForeArm','Hand')):
                bone = self.joint[side+end]-self.joint[side+b]
                place = place+(held(chest@bone,turn(side+b)@bone) if b=='Shoulder' else turn(side+b)@bone)
                out[side+end] = place
        return out

    def soles(self):
        """The lowest point of his sandals in this pose, mm: heel and toe of each, as its foot is tilted."""
        low = 1e9
        for side in SIDES:
            turn, at = matrix(self.frame(side+'Foot')), np.array(tuple(self.position(side+'Foot')))
            low = min(low,*((at+turn@np.array((x,y,SOLE)))[2] for x in (-1.5,1.5) for y in (4.,-9.)))
        return low
