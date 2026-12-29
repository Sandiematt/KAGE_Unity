"""Young Kage in the Interlude spar, the elder of the two brothers: cream keikogi, crimson collar, belt and headband, spiked hair. Two stances: with the bokken
in both hands, and '@bare' with his fists up. The costume is young_parts.py, what he shares with Rem young_school.py, his own hands and feet are here."""
from characters import breath
from characters.young_school import GREAT, LEFT, RIGHT, bare, drop, school, timed
from stance import KAGE

FISTS = 'Unarmed/'
BOXER, CROSS, HOOK, ELBOW, RISING = (FISTS+n for n in ('Quad Punch','Punching','Hook Punch','Elbow Punching','Elbow Uppercut Combo'))
KNEE, JUMP = FISTS+'Flying Knee Punch Combo', 'Pro Sword and Shield Pack/sword and shield jump'
# hands before the belt, the point at the foe's throat: chudan
CARRY = dict(RightArm=(-72,.9), RightForeArm=(2,.9))
STAND = dict(front=25, back=26, reach=.965, flat=True)
# with empty hands: planted, the near fist at his chin and the lead one before it. A closed guard
GUARD = dict(RightArm=(-68,.9), RightForeArm=(66,.9), LeftArm=(-30,.9), LeftForeArm=(48,.9))
FEET = dict(front=25, back=25, reach=.95, flat=True)


def fist(sway, reach=.95, **more):
    """His feet stay where they stand in a blow of the hands, and his hips go over them: sway and reach by exposure."""
    return dict(stance='bare', kind='palm', stand=dict(FEET,sway=sway,reach=reach), **more)


def foot(**more):
    return dict(stance='bare', kind='kick', **more)


CLIPS = {
    **school(44,CARRY,STAND,breath(1,30)),
    **bare(GUARD,FEET,block=dict(RightArm=-44,RightForeArm=86,LeftArm=-22,LeftForeArm=78),
           turned=dict(LeftArm=[-22,2,10,-8,-18,-22],LeftForeArm=[78,64,34,20,60,78])),
    'Idle@bare': dict(source=BOXER, frames=breath(1,9), loop=True, pendulum=True, calm=.6, fps=12, cancel=0, stand=FEET, point=GUARD),
    'DropWeapon': drop(44,CARRY,GUARD,FEET,10),

    # ---- fists
    'kspar.jab': fist([0,-2,5,5.5,5.5,3,0], source=BOXER, frames=[9,12.5,16,17,18,22,27], strikes=[2], cancel=4, limb=LEFT, bend=dict(Spine=[0,-2,5,6,6,2,0]),
                      point=dict(LeftArm=([0,0,13,13,12,0,0],[0,0,.9,.9,.9,0,0]), LeftForeArm=([0,0,15,14,12,0,0],[0,0,.9,.9,.9,0,0]))),
    'kspar.cross': fist([0,-3,-4,8,9,9,5,0], [.95,.94,.93,.95,.95,.95,.95,.95], source=CROSS, frames=[1,4,6,11,12,13.5,19,26], strikes=[3], cancel=5, limb=RIGHT, bend=dict(Spine=[0,-2,-2,8,10,10,4,0]),
                        point=dict(RightArm=([0,0,0,27,26,24,0,0],[0,0,0,.95,.95,.95,0,0]), RightForeArm=([0,0,0,24,23,20,0,0],[0,0,0,.9,.9,.9,0,0]))),
    # short: the elbow stays high and bent, and the whole trunk brings the fist round
    'kspar.hook': fist([0,-4,-5,6,7,7,5,2,0], [.95,.92,.91,.94,.94,.94,.94,.95,.95], source=HOOK, frames=[18,24,27,32,33,34,40,48,60], strikes=[3], cancel=6, limb=RIGHT,
                       point=dict(RightArm=([0,0,0,6,8,8,0,0,0],[0,0,0,.8,.8,.8,.4,0,0]), RightForeArm=([0,0,0,56,52,48,40,0,0],[0,0,0,.9,.9,.9,.4,0,0])), bend=dict(Spine=[0,-2,-2,8,10,10,6,2,0])),
    # a step in behind the folded arm, the point of the elbow first
    'kspar.elbow': fist([0,-4,-2,8,9,9,5,0], [.95,.92,.9,.9,.9,.9,.93,.95], source=ELBOW, frames=[6,12,17,22,23,24.5,33,43], strikes=[3], cancel=5, limb=('RightForeArm',0),
                        point=dict(RightArm=([0,0,-20,8,6,6,0,0],[0,0,.5,.95,.95,.95,0,0]), RightForeArm=([0,0,110,166,170,170,0,0],[0,0,.5,.9,.9,.9,0,0]),
                                   LeftArm=([0,0,-60,-128,-130,-130,0,0],[0,0,.5,.95,.95,.95,0,0]), LeftForeArm=([0,0,20,-26,-30,-30,0,0],[0,0,.5,.95,.95,.95,0,0])), bend=dict(Spine=[0,4,8,12,13,13,6,0])),
    # out of the knees: he sinks under it, and the legs send the fist up
    'kspar.uppercut': fist([0,-2,0,5,6,6,3,0], [.95,.86,.8,.96,.99,.995,.97,.95], source=RISING, frames=[28,32,35,39,40.5,42,48,60], strikes=[3], cancel=5, limb=RIGHT,
                           bend=dict(Spine=[0,14,20,-4,-10,-11,-5,0]), point=dict(RightArm=([0,0,0,8,32,36,20,0],[0,0,0,.9,.95,.95,.5,0]), RightForeArm=([0,0,0,58,74,78,74,0],[0,0,0,.9,.95,.95,.5,0]))),
    'kspar.combo': fist([0,-3,-1,7,8,8,-1,7,8,8,-1,-2,1,6,7,7,3,0], [.95,.93,.91,.91,.91,.91,.92,.91,.91,.91,.9,.83,.8,.95,.99,.995,.97,.95],
                        source=[(0,ELBOW,8),(17,ELBOW,25),(22,RISING,14),(31,RISING,23),(51,RISING,43),(66,RISING,58)],
                        frames=[0,5,10,14.5,15.5,16.5,24,28,29,30,35,40,43.5,47,48.5,50,56,66], strikes=[3,7,13], cancel=16,
                        limbs=[('RightForeArm',0)]*6+[('LeftForeArm',0)]*5+[RIGHT]*7, bend=dict(Spine=[0,4,8,12,13,13,6,10,12,12,8,16,20,-4,-10,-11,-5,0]),
                        point=dict(RightArm=([0,0,-20,8,6,6,-60,-128,-130,-130,0,0,0,8,32,36,20,0],[0,0,.5,.95,.95,.95,.6,.95,.95,.95,0,0,0,.9,.95,.95,.5,0]),
                                   RightForeArm=([0,0,110,166,170,170,40,-26,-30,-30,0,0,0,58,74,78,74,0],[0,0,.5,.9,.9,.9,.6,.95,.95,.95,0,0,0,.9,.95,.95,.5,0]),
                                   LeftArm=([0,0,-60,-128,-130,-130,-24,8,6,6]+[0]*8,[0,0,.5,.95,.95,.95,.6,.95,.95,.95]+[0]*8), LeftForeArm=([0,0,20,-26,-30,-30,110,166,170,170]+[0]*8,[0,0,.5,.95,.95,.95,.6,.9,.9,.9]+[0]*8))),
    # no blow: the lead forearm goes out and turns the arm aside (2), and the other fist waits at the hip for the cross
    'kspar.turnAside': dict(stance='bare', kind='none', enter=True, settle=True, source=[(0,GREAT+'blocking (3)',16),(6,GREAT+'blocking (3)',7),(16,GREAT+'blocking (3)',16)], frames=[0,2,4,6,8,10,13,16], strikes=[2], cancel=5, limb=LEFT, stance_yaw=50, chest_yaw=[43,58,40,24,20,24,36,43],
                            stand=dict(FEET,sway=[0,-3,0,3,3,2,1,0],reach=[.95,.92,.91,.9,.9,.91,.93,.95]), bend=dict(Spine=[0,2,4,6,6,4,2,0]),
                            point=dict(LeftArm=([-30,-6,4,-14,-26,-28,-30,-30],.95), LeftForeArm=([48,92,68,30,10,16,36,48],.95),
                                       RightArm=([-68,-100,-122,-130,-130,-124,-90,-68],.95), RightForeArm=([66,20,-6,-14,-14,-8,40,66],.95))),

    # ---- feet
    'kspar.frontKick': foot(source=FISTS+'Kicking', frames=[14,20,24,29.5,30.5,31.2,35,42,54], strikes=[3], cancel=6, limb=('RightFoot',.84)),
    'kspar.roundhouse': foot(source=FISTS+'Roundhouse Kick', frames=[14,19,22,25,28.5,29.5,30.8,34,39,46,58], strikes=[4], cancel=8, limb=('RightFoot',.5)),
    'kspar.lowKick': foot(source='Bosses/Mma Kick(2)', frames=[5,10,13.5,17.5,18.5,19.5,24,32,42], strikes=[3], cancel=6, limb=('RightFoot',.3), bend=dict(RightUpLeg=[0,0,2,8,10,10,4,0,0])),
    'kspar.sideKick': foot(source=FISTS+'Roundhouse Kick(1)', frames=[14,21,25,28,28,30.5,31.3,32.2,37,43,56], strikes=[5], cancel=8, limb=('LeftFoot',.5),
                           point=dict(LeftUpLeg=([0,0,0,22,22,0,0,0,0,0,0],[0,0,.0,.9,.9,0,0,0,0,0,0]), LeftLeg=([0,0,0,-128,-128,0,0,0,0,0,0],[0,0,.0,.9,.9,0,0,0,0,0,0])),
                           bend=dict(LeftUpLeg=[0,0,0,0,0,4,6,6,2,0,0])),
    # off the back foot and through him behind the knee
    'kspar.knee': foot(source=[(0,KNEE,13),(16,KNEE,29),(21,JUMP,23),(26,JUMP,28),(33,BOXER,1)], frames=[0,2,5,9,13.4,14.5,15.6,21,26,32], strikes=[4], cancel=8, limb=('RightLeg',0),
                       ground=['foot']*3+[5,13,14,12]+['foot']*3, canvas=1.35, bend=dict(Spine=[0,6,0,-4,-8,-9,-8,8,4,0]),
                       point=dict(RightUpLeg=([0,0,0,0,26,30,28,0,0,0],[0,0,0,0,.9,.9,.9,0,0,0]), RightLeg=([0,0,0,0,-112,-108,-104,0,0,0],[0,0,0,0,.9,.9,.9,0,0,0]),
                                  # both hands pull him down onto it
                                  LeftArm=([-30,-20,30,24,-30,-38,-44,-40,-30,-30],[.4,.4,.6,.8,.9,.9,.9,.6,.8,.9]), LeftForeArm=([48,60,50,40,-6,-14,-16,20,48,48],[.4,.4,.6,.8,.9,.9,.9,.6,.8,.9]),
                                  RightArm=([-68,-80,20,14,-56,-64,-70,-68,-68,-68],[.4,.4,.6,.8,.9,.9,.9,.6,.8,.9]), RightForeArm=([66,40,44,34,-10,-18,-20,30,66,66],[.4,.4,.6,.8,.9,.9,.9,.6,.8,.9]))),
    # the heel stamped down out of the air, the other leg folded under him
    'kspar.airKick': foot(source=JUMP, frames=[8,10,12,15,16,17,20,23,27], strikes=[3], cancel=6, settle=False, ground='body', limb=('RightFoot',.5),
                          point=dict(RightUpLeg=([-40,4,30,-24,-28,-30,-40,-60,-70],[.7,1,1,1,1,1,.9,.7,.5]), RightLeg=([-110,-96,-70,-32,-35,-37,-70,-100,-105],[.7,1,1,1,1,1,.9,.7,.5]),
                                     RightFoot=([0,20,30,40,40,40,10,-10,-20],[0,.6,.8,1,1,1,.6,.3,0]), LeftUpLeg=([-50,-30,-20,-24,-24,-26,-50,-70,-76],[.7,.9,.9,.9,.9,.9,.8,.6,.4]),
                                     LeftLeg=([-120,-136,-144,-146,-146,-146,-120,-110,-105],[.7,.9,.9,.9,.9,.9,.8,.6,.4]), LeftArm=([-20,10,20,-10,-14,-14,-30,-30,-30],.85),
                                     LeftForeArm=([50,70,80,30,20,20,40,48,48],.85), RightArm=([-80,-110,-120,-140,-144,-144,-100,-70,-68],.85), RightForeArm=([40,10,0,-30,-34,-34,20,60,66],.85)),
                          bend=dict(Spine=[0,-6,-10,-2,0,1,4,4,2])),
    # a hammer fist from behind his ear, the knees drawn up under it
    'kspar.airPunch': dict(stance='bare', kind='palm', source=JUMP, frames=[8,10,12,15,16,17,20,23,27], strikes=[3], cancel=6, settle=False, ground='body', limb=RIGHT,
                           point=dict(RightArm=([-20,120,108,-8,-30,-34,-60,-68,-68],.95), RightForeArm=([80,150,140,-20,-40,-44,10,60,66],.95), LeftArm=([-30,0,10,-70,-100,-104,-50,-30,-30],.9),
                                      LeftForeArm=([48,30,36,10,-10,-10,30,48,48],.9), RightUpLeg=([-40,-10,0,-24,-30,-34,-56,-66,-72],.85), RightLeg=([-110,-120,-128,-136,-136,-134,-118,-108,-105],.85),
                                      LeftUpLeg=([-50,-34,-20,-6,-6,-8,-40,-60,-72],.85), LeftLeg=([-120,-126,-126,-112,-110,-110,-112,-108,-105],.85)),
                           bend=dict(Spine=[0,-8,-12,14,20,22,12,6,2])),
}
MOVES = {'kspar.'+k:v for k,v in dict(
    jab=[18,[[5,8]]], cross=[22,[[7,10]]], hook=[28,[[9,13]]], elbow=[26,[[8,12]]], uppercut=[32,[[9,13]]], frontKick=[28,[[9,13]]], roundhouse=[36,[[13,17]]], lowKick=[24,[[8,11]]],
    sideKick=[36,[[13,17]]], knee=[40,[[15,20]]], combo=[56,[[9,12],[21,24],[35,39]]], turnAside=[30,[]], airKick=[26,[[7,14]]], airPunch=[24,[[6,11]]]).items()}
CHARACTER = dict(
    id='YoungKage', size=1.07*.86, canvas=1.25, rate=45, stance=KAGE, anchors=True, game='young_kage', out='young-kage-render', dest='Roster/YoungKage',
    manifest='young_kage_anims.json', clips=CLIPS, dress=('characters.young_kage_parts','YoungKage'), leaps=('airSlash','airCleave','airKick','airPunch','kspar.airKick','kspar.airPunch'), played=timed(MOVES),
    weapon=dict(model='bokken', hilt=(4,0), tip=(39.6,1.6), hold=(-9,-5.5)))
