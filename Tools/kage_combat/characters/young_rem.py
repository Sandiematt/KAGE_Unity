"""Young Rem in the Interlude spar, Kage's younger brother: lilac keikogi, violet belt and headband, swept hair with a high tied tail. Two stances: with the
bokken in both hands, and '@bare' in the ginga. The costume is young_parts.py, what he shares with Kage young_school.py, his capoeira is here."""
from math import cos, pi, sin
from characters import breath
from characters.young_school import GREAT, LEFT, RIGHT, bare, drop, school, timed
from stance import KAGE

GINGA = 'Capoeira/esquiva 3'
# the hands high and well ahead of him, the bokken steep over them: he stands narrower and lighter than his brother
CARRY = dict(RightArm=(-34,.9), RightForeArm=(30,.9))
STAND = dict(front=21, back=22, reach=.98, flat=True)

wave = lambda n, a, b, lag=0: [round(a+(b-a)*(1-cos(2*pi*(k/n-lag)))/2,2) for k in range(n)]
N = 24
SWAY = dict(source=GINGA, frames=[1+2*k for k in range(N)], period=2*N, loop=True, fps=12, cancel=0, calm=0, chest_yaw=wave(N,63,23),
            stand=dict(front=25, back=27, reach=wave(N,.965,.905,.12), sway=wave(N,-4.5,5), flat=True), bend=dict(Spine=wave(N,-4,14)),
            point=dict(LeftArm=(wave(N,-30,-82),.95), LeftForeArm=(wave(N,40,-20),.95), RightArm=(wave(N,-110,-34),.95), RightForeArm=(wave(N,-30,58),.95)))
# where the sway begins, and where every blow comes back to: weight on the back foot, the lead hand out, the other low by the hip
GUARD = dict(LeftArm=(-34,.95), LeftForeArm=(36,.95), RightArm=(-106,.95), RightForeArm=(-24,.95))
FEET = dict(front=25, back=27, reach=.96, flat=True)
C, QUAD, UPPER, JUMP = 'Capoeira/', 'Unarmed/Quad Punch', 'Unarmed/Uppercut', 'Pro Sword and Shield Pack/sword and shield jump'
FIST, FOOT = dict(stance='bare', kind='palm'), dict(stance='bare', kind='kick')
CLIPS = {
    **school(68,CARRY,STAND,breath(1,30),spine=-4),
    **bare(GUARD,FEET,block=dict(RightArm=-30,RightForeArm=104,LeftArm=-8,LeftForeArm=70),
           turned=dict(RightArm=[-30,0,16,2,-16,-30],RightForeArm=[104,60,24,40,80,104]), spine=4),
    'Idle@bare': SWAY,
    'DropWeapon': drop(68,CARRY,GUARD,FEET,16),

    # ---- hands: flicked out and gone again, his head already leaving
    'rspar.jab': dict(FIST, source=QUAD, frames=[8,12,16,17,18,22,27], strikes=[2], cancel=4, limb=LEFT, stand=dict(FEET,sway=[0,-2,4,5,4,1,0],reach=[.96,.95,.95,.95,.95,.955,.96]),
                      bend=dict(Spine=[0,-2,2,2,0,-4,0]), point=dict(LeftArm=([-34,-10,14,14,12,-10,-34],.9), LeftForeArm=([36,60,15,14,14,50,36],.9), RightArm=([-100,-110,-126,-128,-128,-110,-100],.9), RightForeArm=([-10,-10,-30,-34,-34,-10,-10],.9))),
    'rspar.cross': dict(FIST, source=QUAD, frames=[27,31,35.4,36.2,37,41,47], strikes=[2], cancel=4, limb=RIGHT, stand=dict(FEET,sway=[0,2,0,-3,-5,-4,0],reach=[.96,.95,.95,.96,.965,.965,.96]),
                        bend=dict(Spine=[0,2,-4,-9,-12,-8,0]), point=dict(RightArm=([-80,-60,20,22,22,0,-80],[.6,.6,.9,.9,.9,.5,.6]), RightForeArm=([20,40,20,20,20,40,20],[.6,.6,.9,.9,.9,.5,.6]))),
    # left, right, left, and the last one from the hip with all of him turning in behind it
    'rspar.flurry': dict(FIST, source=QUAD, frames=[8,12,15.6,16.6,19.5,21.6,22.6,26,28.8,29.8,32,33.6,35.4,36.4,37.4,44,54], strikes=[2,5,8,12], cancel=15, limbs=[LEFT]*4+[RIGHT]*3+[LEFT]*3+[RIGHT]*7,
                         stand=dict(FEET,sway=[0,0,4,5,1,5,6,2,6,7,0,-4,8,10,10,5,0],reach=[.96,.95,.945,.945,.94,.935,.935,.93,.925,.925,.88,.86,.93,.94,.94,.95,.96]),
                         bend=dict(Spine=[0,0,3,3,1,4,4,2,5,5,10,10,8,10,10,4,0]),
                         point=dict(LeftArm=([0,0,13,13,0,0,0,0,13,13]+[0]*7,[0,0,.8,.8,0,0,0,0,.8,.8]+[0]*7), LeftForeArm=([0,0,15,15,0,0,0,0,14,14]+[0]*7,[0,0,.8,.8,0,0,0,0,.8,.8]+[0]*7),
                                    RightArm=([0]*5+[13,13]+[0]*3+[-126,-136,12,14,14,0,0],[0]*5+[.8,.8]+[0]*3+[.8,.95,.95,.95,.95,.3,0]),
                                    RightForeArm=([0]*5+[15,15]+[0]*3+[-20,-26,14,14,14,0,0],[0]*5+[.8,.8]+[0]*3+[.8,.95,.95,.95,.95,.3,0]))),

    # ---- feet
    'rspar.martelo': dict(FOOT, source=C+'martelo 3', frames=[8,13,18,23,28,29,30,35,41,47,56], strikes=[4], cancel=8, limb=('LeftFoot',.5)),
    'rspar.armada': dict(FOOT, source=C+'armada', frames=[14,19,24,28,32,35,37.6,38.4,39.2,42,45,49], strikes=[6], cancel=9, limb=('LeftFoot',.5), head_yaw=None, bend=dict(LeftUpLeg=[0]*5+[-4,-10,-10,-8,0,0,0])),
    'rspar.bencao': dict(FOOT, source=C+'bencao', frames=[4,9,13,15,18.4,19.6,20.8,26,32,39], strikes=[4], cancel=7, limb=('RightFoot',.5), bend=dict(RightUpLeg=[0,0,0,8,24,24,22,10,0,0])),
    # right down on one hand, and the leg goes round along the deck
    'rspar.rasteira': dict(FOOT, source=C+'chapaeu de couro', frames=[12,17,21,25,28.5,30.5,32,37], strikes=[4], cancel=6, limb=('RightFoot',.5), yaw=[0,14,48,58,16,-2,-20,-6]),
    # the hand goes to the deck where he was looking, and the heel comes over the top after it
    'rspar.meiaLua': dict(FOOT, source=C+'meia lua de compasso', frames=[10,17,23,27,30.5,34,36.6,37.6,38.6,42,46,51], strikes=[6], cancel=9, limb=('RightFoot',.3), head='free', palm=[0,0,0,1,1,1,1,1,1,1,0,0],
                          bend=dict(RightUpLeg=[0]*5+[-6,-14,-14,-12,0,0,0])),
    'rspar.flipKick': dict(FOOT, source='Bosses/Flip Kick(1)', frames=[8,13,17,20,23,26,29,32,34.4,36.6,37.6,38.6,44,51,60,74], strikes=[9], cancel=13, limb=('RightFoot',.3), head='free',
                           ground=['foot']*3+[8,16,24,32,38,42,45,43,38,9]+['foot']*3, canvas=1.7),
    # a cartwheel out of it: the take, backwards. No blow
    'rspar.au': dict(stance='bare', kind='none', enter=True, settle=True, source=C+'au', frames=[80,72,67,62,57,52,47,42,37,31,24,17,8], strikes=[5], cancel=10, head='free', limb=('RightFoot',.5), palm=[0,0,1,1,1,1,1,1,1,1,0,0,0], ground=['foot']*3+['body']*7+['foot']*3, canvas=1.45,
                     point=dict(LeftArm=([0,0,0,-60,-84,-86,-94,-98,-110,0,0,0,0],[0,0,0,.5,.95,.95,.95,.95,.5,0,0,0,0]), LeftForeArm=([0,0,0,-70,-88,-90,-92,-94,-100,0,0,0,0],[0,0,0,.5,.95,.95,.95,.95,.5,0,0,0,0]),
                                RightArm=([0,0,0,-90,-104,-106,-108,-112,-120,0,0,0,0],[0,0,0,.5,.95,.95,.95,.95,.5,0,0,0,0]), RightForeArm=([0,0,0,-90,-94,-94,-94,-96,-100,0,0,0,0],[0,0,0,.5,.95,.95,.95,.95,.5,0,0,0,0]),
                                RightUpLeg=([0,0,0,20,62,100,138,172,200,0,0,0,0],[0,0,0,.4,.9,.95,.95,.9,.4,0,0,0,0]), RightLeg=([0,0,0,0,50,94,140,182,220,0,0,0,0],[0,0,0,.4,.9,.95,.95,.9,.4,0,0,0,0]),
                                LeftUpLeg=([0,0,0,-40,8,42,76,112,150,0,0,0,0],[0,0,0,.3,.9,.95,.95,.9,.4,0,0,0,0]), LeftLeg=([0,0,0,-70,-10,30,70,114,160,0,0,0,0],[0,0,0,.3,.9,.95,.95,.9,.4,0,0,0,0]))),
    # under the blow, up out of it with the fist, and round after the fist with the heel
    'rspar.rise': dict(FOOT, source=[(0,C+'esquiva 3',11),(8,C+'esquiva 3',27),(11,UPPER,12),(16,UPPER,17),(18,UPPER,19),(22,C+'armada',28),(32,C+'armada',38),(34,C+'armada',40),(44,C+'armada',50)],
                       frames=[0,3,6,9,12,14.2,15,15.8,22,26,29.5,32,32.8,33.6,37,40,44], strikes=[5,11], cancel=14, limbs=[LEFT]*8+[('LeftFoot',.5)]*9, blend=[7], head_yaw=None),
    # in the air he turns once on himself, and the heel comes down out of the turn
    'rspar.airKick': dict(FOOT, source='Capoeira/martelo 2', frames=[12,13,14,17,20,21,22,26,30], strikes=[4], cancel=7, settle=False, ground='body', limb=('LeftFoot',.3), yaw=[360,300,210,90,0,-4,-8,-8,0], head_yaw=None,
                          point=dict(RightUpLeg=([-70,-56,-44,-36,-38,-40,-46,-60,-72],.95), RightLeg=([-124,-140,-148,-150,-146,-144,-138,-122,-108],.95)), bend=dict(LeftUpLeg=[0,0,0,0,8,18,26,30,20])),
    # an open hand slapped down over the guard
    'rspar.airPunch': dict(FIST, source=JUMP, frames=[8,10,12,15,16,17,20,23,27], strikes=[3], cancel=6, settle=False, ground='body', limb=RIGHT, palm=[0,1,1,1,1,1,1,0,0],
                           point=dict(RightArm=([10,96,110,14,-12,-20,-40,-36,-34],.95), RightForeArm=([60,120,136,2,-26,-36,0,30,36],.95), LeftArm=([-100,-60,-40,-130,-150,-152,-120,-104,-100],.9),
                                      LeftForeArm=([-10,0,10,-60,-84,-86,-40,-14,-10],.9), LeftUpLeg=([-50,-40,-30,-60,-74,-76,-76,-72,-74],.85), LeftLeg=([-120,-134,-140,-150,-156,-156,-130,-114,-108],.85),
                                      RightUpLeg=([-40,-10,6,-4,-10,-14,-44,-60,-70],.85), RightLeg=([-110,-120,-120,-108,-104,-104,-110,-106,-104],.85)), bend=dict(Spine=[0,-10,-16,8,14,16,8,4,2])),
}
MOVES = {'rspar.'+k:v for k,v in dict(
    jab=[16,[[4,7]]], cross=[18,[[5,8]]], flurry=[44,[[6,8],[13,15],[20,22],[28,31]]], martelo=[30,[[11,15]]], armada=[38,[[15,21]]], bencao=[28,[[10,14]]], rasteira=[32,[[10,16]]],
    meiaLua=[42,[[17,23]]], flipKick=[46,[[17,24]]], au=[34,[]], rise=[52,[[10,14],[24,28]]], airKick=[26,[[7,14]]], airPunch=[22,[[5,10]]]).items()}
CHARACTER = dict(
    id='YoungRem', size=1.07*.84, canvas=1.25, rate=45, stance=KAGE, anchors=True, game='young_rem', out='young-rem-render', dest='Roster/YoungRem',
    manifest='young_rem_anims.json', clips=CLIPS, dress=('characters.young_rem_parts','YoungRem'), leaps=('airSlash','airCleave','airKick','airPunch','rspar.airKick','rspar.airPunch'), played=timed(MOVES),
    weapon=dict(model='bokken', hilt=(4,0), tip=(39.6,1.6), hold=(-9,-5.5)))
