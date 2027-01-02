"""Rem's own body: gi, ropes, hakama, shins, sandals and his right arm; the bare left shoulder of Phase 1. The shells and their paint are made by corrupted_rem_body_make.py."""
import numpy as np
from characters.corrupted_rem_hand import hand
from characters.corrupted_rem_parts import ASSETS

LOWER = ('leg','cuff','koshi','shin','ankle','foot','sole','rope1','rope2','rope3')
WORN = {1:(*LOWER,'torso','arm_l','arm_r','wraps','wrist','glove'), 2:(*LOWER,'torso','arm_r','wraps','wrist','glove'), 3:LOWER}
# how far the light band reaches round him: his cloth and his skin are drawn light and their darks are painted, the ropes alone are round
TONE = dict(arm_l=.6,arm_r=.6,rope1=0,rope2=0,rope3=0,glove=.6)


class Kit:
    def __init__(self, rem):
        self.rem = rem
        made = np.load(ASSETS/'body.npz',allow_pickle=False)
        picture = rem.paints.printed('body',ASSETS/'body_light.png',ASSETS/'body_shade.png')
        swap = [rem.index[b.replace('Left','Right') if 'Left' in b else b.replace('Right','Left')] for b in rem.bones]
        self.pieces = {}
        for name in WORN[rem.phase]:
            if name=='glove':
                self.pieces['glove',False] = rem.part('glove r',*hand(rem,'open'),'glove','RightHand',smooth=50,tone=.45)
                continue
            v, soft, w = (made[f'{name}/{k}'].astype(float) for k in ('v','soft','w'))
            quads, side = made[f'{name}/f'].tolist(), str(made[f'{name}/side'])
            uv = made[f'{name}/uv'] if f'{name}/uv' in made else None
            for right in dict(one=(False,),own=(False,),left=(False,),right=(True,),both=(False,True))[side]:
                turn = slice(None,None,-1) if right else slice(None)            # a mirrored face is wound the other way
                mirror = np.array([-1,1,1.]) if right else 1.
                faces = [g[:4 if g[3]>=0 else 3][turn] for g in quads]
                corners = None if uv is None else np.concatenate([c[:4 if g[3]>=0 else 3][turn] for g,c in zip(quads,uv)])
                self.pieces[name,right] = rem.part(f'{name} {"r" if right or side=="own" else "l"}',v*mirror,faces,'glove' if uv is None else picture,w[:,swap] if right else w,uv=corners,soft=soft*mirror,tone=TONE.get(name,.42),line=.42 if name=='glove' else .30)
        self.glove = self.pieces.get(('glove',False))
        if self.glove:
            self.grip = 'open'
            for name in ('wraps','wrist','glove'):
                self.nearer(self.pieces.get((name,True)) or self.pieces[name,False])
        self.near = 0.
        # the hakama's fullness: how much of it each point takes, most at the hem, none at the hip and at the cuff
        self.legs = []
        for right,x in ((False,5.95),(True,-5.95)):
            leg = self.pieces['leg',right]
            z = leg.rest[:,2]
            full = np.interp(z,[18.2,20,22,27,36,44],[0,.55,1,1,.45,0])
            self.legs.append((leg,leg.rest.copy(),(leg.rest-[x,-.8,0])*[1,1,0]*full[:,None]))

    def nearer(self, piece):
        """A hand that hangs close before his wide hakama must not sink into it: the piece is laid some mm nearer to us, which no one sees but the ink round it."""
        elbow, wrist = self.rem.rest['RightForeArm'], self.rem.rest['RightHand']
        down = (piece.rest-elbow)@(wrist-elbow)/np.linalg.norm(wrist-elbow)
        lay, arm = piece.lay, .4+.6*np.clip((down-1.5)/8,0,1)           # less at the elbow, where the shawl hangs over it
        def laid(points, soft=None):
            points = np.array(points,float)
            points[:,0] -= self.near*arm
            lay(points,soft)
        piece.lay = laid

    def move(self, draw):
        if draw:
            # standing it hangs as on his sheet. The wider his legs part, the fuller it stands, as in the picture of his fighting stance
            a, b = (self.rem.joint(s+'Leg')-self.rem.joint(s+'UpLeg') for s in ('Left','Right'))
            apart = np.degrees(np.arccos(np.clip(a@b/np.linalg.norm(a)/np.linalg.norm(b),-1,1)))
            k = .24*np.clip((apart-28)/32,0,1)
            for leg,rest,out in self.legs:
                leg.rest = rest+out*k
        if draw and self.glove:
            r = self.rem
            self.near = 7.5*np.clip((r.joint('Hips')[0]-r.joint('RightHand')[0]-1)/4,0,1)
            grip = r.read('right','open')
            if grip!=self.grip:
                self.glove.rest, self.grip = hand(r,grip)[0], grip
