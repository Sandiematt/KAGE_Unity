"""The body of Corrupted Rem: the owner's own model (assets/corrupted_rem/Rem_rigged.fbx), posed by the game's skeleton with its own weights. Needs Blender.

corrupted_rem_model.py makes corrupted_rem_body.npz out of it: points in mm upright (+X his left, -Y ahead, +Z up) at 51 mm a metre, the triangles with their places on the paint, the weights.
At that size his hips, knees and ankles stand where the rig's do, with legs, shins and torso of the costume. His arms are longer than the rig's: FORE and UPPER.
"""
from pathlib import Path
import numpy as np
from mathutils import Matrix, Vector as V
from parts import Solid
from characters.raikon_parts import INNER

SAG = 4.2              # how far the mouth of a sleeve hangs from an arm held level, mm
FILE = Path(__file__).with_name('corrupted_rem_body.npz')
SIDES = ('Right','Left')

ends = dict(Shoulder='Arm',Arm='ForeArm',ForeArm='Hand',UpLeg='Leg',Leg='Foot',Foot='ToeBase')


def matrix(q):
    return np.array(q.to_matrix())


def rolled(r, axis, ahead, much):
    """A limb turned about its own axis, much of the way until it faces where ahead does."""
    axis = axis/np.linalg.norm(axis)
    flat = lambda v: v-axis*(v@axis)
    a, b = flat(r@np.array((0,-1.,0))), flat(ahead)
    if min(np.linalg.norm(a),np.linalg.norm(b))<.25:
        return r
    angle = np.arctan2(np.cross(a,b)@axis,a@b)*much
    return matrix(Matrix.Rotation(angle,3,V(axis)).to_quaternion())@r


class Body:
    def begin(self):
        found = np.load(FILE)
        self.rest_p, self.tri, self.uv, weights = found['p'], found['t'], found['uv'], found['w']
        self.names = [str(n) for n in found['names']]
        self.joint = {str(n):p for n,p in zip(found['jn'],found['jp'])}
        self.weight = weights/weights.sum(1)[:,None]
        # From the way a limb of the model hangs at rest to the way the rig's does.
        self.hang = {}
        for side in SIDES:
            for bone,end in ends.items():
                a, b = (self.rig.data.bones['mixamorig:'+side+n].head_local for n in (bone,end))
                rig = self.upright@(self.rig.matrix_world.to_3x3()@(b-a))
                mine = V(self.joint[side+end]-self.joint[side+bone])
                self.hang[side+bone] = mine.rotation_difference(rig)
            self.hang[side+'Hand'] = self.hang[side+'ForeArm']
            self.hang[side+'ToeBase'] = self.hang[side+'Foot']
        self.rim = {side:found['rim'][k] for k,side in enumerate(SIDES)}
        self.sleeve = found['sleeve']
        self.rim_weight = {side:found['rimw'][k] for k,side in enumerate(SIDES)}
        column = lambda *names: self.weight[:,[self.names.index(n) for n in names]].sum(1)
        self.of_foot = {side:np.where(column(side+'Foot',side+'ToeBase')>.5)[0] for side in SIDES}
        # What his sword has to pass in front of: all of him but the arm that holds it, and the far one.
        self.screened = np.where(column('RightArm','RightForeArm','RightHand','LeftArm','LeftForeArm','LeftHand')<.25)[0][::2]
        self.knot_rest = np.array((2.5,-8.1,54.9))          # under the knot of his belt

    def turns(self):
        """Turn and place of every bone of the model in this pose: {bone: (3x3, where its head is)}."""
        out = {}
        for n in ('Hips','Spine','Spine1','Spine2','Neck','Head'):
            out[n] = matrix(self.frame(n)), np.array(tuple(self.position(n)))
        for side in SIDES:
            turn = lambda b: matrix(self.frame(side+b)@self.hang[side+b])
            # The renderer turns his hips and leaves the legs where they were (open_stance): both thighs would come out of one place. Here they come out of the hips as those are turned,
            # and the feet stay where they stand.
            hips, at = out['Hips']
            socket = at+hips@(self.joint[side+'UpLeg']-self.joint['Hips'])
            old = [np.array(tuple(self.position(side+b))) for b in ('UpLeg','Leg','Foot','ToeBase')]
            aside = np.array((socket[0]-old[0][0],0,0))
            foot = old[2]+aside
            thigh, shin = np.linalg.norm(old[1]-old[0]), np.linalg.norm(old[2]-old[1])
            knee = np.array(tuple(self.bent(V(socket),V(old[1]+aside+(socket-old[0]-aside)*.5),V(foot),thigh,shin)))
            for b,rest,a0,a1,b0,b1 in (('UpLeg','Leg',old[0],old[1],socket,knee),('Leg','Foot',old[1],old[2],knee,foot)):
                d = self.joint[side+rest]-self.joint[side+b]
                long = np.linalg.norm(d)
                grow = np.linalg.norm(b1-b0)/long
                # A thigh goes round with the hips, most of the way, and the shin half as far: the cloth on them would be wrung otherwise.
                r = rolled(matrix(V(a1-a0).rotation_difference(V(b1-b0)))@turn(b),b1-b0,hips@np.array((0,-1.,0)),.85 if b=='UpLeg' else .45)
                out[side+b] = r@(np.eye(3)+(grow-1)*np.outer(d/long,d/long)), b0
            out[side+'Foot'], out[side+'ToeBase'] = (turn('Foot'),foot), (turn('ToeBase'),old[3]+aside)
            base, at = out['Spine2']
            at = at+base@(self.joint[side+'Shoulder']-self.joint['Spine2'])
            before = 'Shoulder'
            out[side+'Shoulder'] = turn('Shoulder'), at
            for b in ('Arm','ForeArm','Hand'):
                r, at = out[side+before]
                out[side+b] = turn(b), at+r@(self.joint[side+b]-self.joint[side+before])
                before = b
        return out

    def pose_body(self):
        self.bones_now = self.turns()
        self.shape_now = self.skinned(self.bones_now)
        hips, spine = self.bones_now['Hips'], self.bones_now['Spine']
        put = lambda bone, p: (p-self.joint[bone])@self.bones_now[bone][0].T+self.bones_now[bone][1]
        self.rim_now = {}
        for side in SIDES:
            p, w = self.rim[side], self.rim_weight[side]
            self.rim_now[side] = sum(w[...,i:i+1]*put(n,p) for i,n in enumerate(self.names) if w[...,i].any())
        self.belt_now = V(put('Hips',self.knot_rest)*.5+put('Spine',self.knot_rest)*.5), self.frame('Hips')

    def soles(self):
        """The lowest point of his soles in this pose, mm. Asked before the pose is settled on the deck."""
        low = 1e9
        for side in SIDES:
            p = self.rest_p[self.of_foot[side]]
            for bone in ('Foot','ToeBase'):
                w = self.weight[self.of_foot[side],self.names.index(side+bone)]>.5
                if w.any():
                    r, at = self.turn_of(side,bone)
                    low = min(low,((p[w]-self.joint[side+bone])@r.T+at)[:,2].min())
        return low

    def turn_of(self, side, bone):
        r = matrix(self.frame(side+bone)@self.hang[side+bone])
        return r, np.array(tuple(self.position(side+bone)))

    def aim_arm(self, side, shoulder, elbow, hand):
        """His arm, turned from where the rig has it to where it is drawn. An arm that reaches toward the camera may grow: nobody sees that."""
        wrist = hand+(elbow-hand).normalized()*3.
        for bone,end,a,b in (('Arm','ForeArm',shoulder,elbow),('ForeArm','Hand',elbow,wrist)):
            rest = self.joint[side+end]-self.joint[side+bone]
            r, _ = self.bones_now[side+bone]
            now, want = V(r@rest), b-a
            r = matrix(now.rotation_difference(want))@r
            d, grow = rest/np.linalg.norm(rest), want.length/np.linalg.norm(rest)
            self.bones_now[side+bone] = r@(np.eye(3)+(grow-1)*np.outer(d,d)), np.array(tuple(a))
        self.bones_now[side+'Hand'] = self.bones_now[side+'ForeArm'][0], np.array(tuple(wrist))

    def body_drawn(self):
        p = self.skinned(self.bones_now)
        for side,way in self.toes.items():
            # Each foot points where it should: from the ankle down it is turned about the vertical.
            if way:
                a = -np.radians(way)
                turn = np.array(((np.cos(a),-np.sin(a),0),(np.sin(a),np.cos(a),0),(0,0,1)))
                w = np.clip(self.weight[:,[self.names.index(side+n) for n in ('Foot','ToeBase')]].sum(1),0,1)[:,None]
                at = self.bones_now[side+'Foot'][1]
                p = p*(1-w)+((p-at)@turn.T+at)*w
        # His sleeves hang: the lower side of one that is held out sags, most of all toward its mouth.
        for side in SIDES:
            w, r = self.weight[:,self.names.index(side+'Arm')]+self.weight[:,self.names.index(side+'ForeArm')], self.bones_now[side+'Arm'][0]
            along = r@(self.joint[side+'ForeArm']-self.joint[side+'Arm'])
            level = 1-abs(along[2])/np.linalg.norm(along)
            under = np.clip(-(self.sleeve[:,1:]@r.T)[:,2],0,1)
            p[:,2] -= SAG*max(0,level)*self.sleeve[:,0]*under*w
        new = 'Body' not in self.parts
        if new:
            s = self.models['Body'] = Solid()
            s.vertices, s.faces = [V(v) for v in p], [tuple(f) for f in self.tri.tolist()]
            s.colors = ['body']*len(s.faces)
        ob = self.lay('Body','Hips',p,self.models['Body'],0)
        if new:
            # Its faces stay as the owner's model has them: mesh() would turn some of them round, and their paint with them.
            hull = ob.modifiers.new('Ink contour','SOLIDIFY')
            hull.use_flip_normals, hull.use_rim, hull.material_offset, hull.thickness = True, False, 100, -INNER*self.ink
            ob.data.uv_layers.new(name='paint').data.foreach_set('uv',self.uv.astype(np.float32).ravel())
            ob.data.set_sharp_from_angle(angle=3.2)

    def skinned(self, turns):
        p = np.zeros_like(self.rest_p)
        for i,n in enumerate(self.names):
            w = self.weight[:,i]
            on = w>0
            r, at = turns[n]
            p[on] += w[on,None]*((self.rest_p[on]-self.joint[n])@r.T+at)
        return p
