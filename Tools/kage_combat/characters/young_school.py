"""What young Kage and young Rem share: the first half of their spar, with the bokken in both hands, and the clips between the blows. Not a fighter.

  school(rest, carry, stand, ...)   the clips with the bokken, for one brother: rest is the angle his Idle holds it at, carry how his arms hold it there
  between(...)                      the empty-handed Block, Parry, falls and the rest, from the guard he stands in with bare hands
  drop(...)                         DropWeapon, from the one to the other

The contract is D:/kage_renders/run2/brief/BROTHERS.md; the moves are BokkenMoves.cs and, for the ones he can still press, KatanaMoves.cs. The poses come
from two-handed takes where there is one, and from Kage's own clips otherwise, with his left hand led to the grip (kage_heavy_parts.py).
"""
from characters.kage_heavy import approved, arms, one_hand
from falls import falls

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/standing '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
LEFT, RIGHT = ('LeftHand',.27), ('RightHand',.27)
PRESSED = ('RightHand',1.)         # the butt of the grip, ahead of the fist that holds it
NOD = 13        # degrees the head is raised as he lies: his hair is thick under it
BACK = dict(RightArm=(-118,.9), RightForeArm=(-60,.9))      # the bokken carried low behind him while a leg does the work


def school(rest, carry, stand, breath, spine=-6):
    """rest: degrees of the bokken in Idle. carry: {bone: (degrees, weight)}. stand: the feet of his Idle."""
    R = rest
    A = lambda *weights: arms(carry,list(weights))
    return {
        'Idle': dict(source=GREAT+'idle', frames=breath, loop=True, pendulum=True, calm=.5, fps=12, cancel=0, blade=[R]*len(breath),
                     point=carry, stand=stand, bend=dict(Spine=spine)),
        'Walk': dict(source=GREAT+'walk', frames=[1,6,11,16,21,26,31,36], blade=[R-2,R-1,R,R-1,R-2,R-1,R,R-1], loop=True, fps=12, cancel=0, period=41,
                     point=carry, bend=dict(Spine=spine)),
        'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[158,161,159,158,161,159], loop=True, cancel=0, period=18),
        'Crouch': dict(source=GREAT+'crouching (3)', frames=[1,12,23,34,45], blade=[30,31,32,31,30], loop=True, fps=12, cancel=0, period=54),
        'Jump': dict(source=GREAT+'jump (2)', frames=[1,5,8,11,14,20,26], blade=[R,R+8,R+14,R+16,R+10,R+4,R], cancel=1, point=A(1,.9,.8,.8,.8,.9,1)),
        # the bokken laid across him from the brow: the point ahead and high, the hands by his chin
        'Block': dict(moves=['counterStance'], source=GREAT+'blocking (3)', frames=[16,13,10,7], blade=[R,64,70,72], cancel=0,
                      stand=dict(front=22, back=24, reach=.93, flat=True), point=dict(RightArm=([-66,-52,-46,-46],.95), RightForeArm=([10,40,52,54],.95))),
        # one snap past the guard line that turns the blow, then the guard again
        'Parry': dict(source=GREAT+'impact (2)', frames=[1,7,10,13,19,34], blade=[72,34,20,34,60,72], cancel=3, stance_yaw=66, chest_yaw=57,
                      stand=dict(front=22, back=24, reach=.93, flat=True), point=dict(RightArm=([-46,-20,-12,-24,-40,-46],.95), RightForeArm=([54,30,18,34,50,54],.95))),
        'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,5,9,13,16,25,34], blade=[R,R+12,R+24,R+30,R+24,R+10,R], cancel=4, settle=True, stance_yaw=50, chest_yaw=43,
                          point=A(1,.8,.7,.7,.7,.9,1), stand=stand),
        'Roll': approved('Roll',[R,30,10,-20,-60,-40,0,24,R],hands=['both']+['right']*6+['both']*2),
        'BackStep': approved('BackStep',[R,R-6,R-10,R-12,R-10,R-6,R-2,R],carry,moves=['backflip']),
        # nobody is knocked out in the spar, so without KnockOutLoser
        **{key:clip for key,clip in falls(blade=(R,3), nod=NOD, death=dict(hands=['both']*3+['right']*17, canvas=1.35), launched=dict(hands=['both']+['right']*9, canvas=1.35),
                getup=dict(hands=['right']*7+['both']*3, canvas=1.35)).items() if key!='KnockOutLoser'},

        # ---- the school's own cuts
        # the wrist cut: no more than a lift of the hands and a snap down onto the wrist
        'bokkenWrist': dict(source=GREAT+'slash', kind='slash', frames=[1,8,13,20,21,22.5,30,37], strikes=[3], cancel=5, blade=[R,84,112,-6,-14,-18,10,R],
                            point=dict(RightArm=([-74,-34,-10,-14,-20,-24,-60,-74],[.6,.7,.8,.8,.8,.7,.6,.9]), RightForeArm=([-2,60,84,2,-6,-10,-4,-2],[.6,.7,.8,.8,.8,.7,.6,.9])),
                            stand=dict(front=30, back=24, reach=.95), bend=dict(Spine=[-4,-4,-4,8,10,10,4,-4])),
        # out of the low end of it, turned over and up again
        'bokkenReturn': dict(moves=['risingMoon'], source=AXE+'melee attack backhand', kind='slash', frames=[15,19,33,35,37,60,81], strikes=[2], cancel=4,
                             blade=[R,-64,6,44,66,70,R], roll=[0,180,180,180,180,90,0]),
        'bokkenThrust': dict(source='Thrust Slash', kind='thrust', frames=[13,17,19,19,27,31,33,70,73], blend=[6], strikes=[4], cancel=7,
                             blade=[R,16,8,8,2,1,1,20,R], point=A(1,.8,.75,.75,.1,0,0,.8,1), bend=dict(Spine=[0,2,2,2,10,12,12,6,-2])),
        # down onto the back knee and round at the shin
        'bokkenShin': dict(source=GREAT+'slash (3)', kind='low', frames=[18,22,25,27.5,30,31.4,33,42,52], strikes=[4], cancel=7, blade=[R,120,140,132,-16,-24,-26,14,R],
                           stance_yaw=[50,40,24,10,4,2,2,30,50], point=A(1,.3,0,0,0,0,0,.4,1), bend=dict(Spine=[0,2,8,14,20,22,22,10,-4])),
        # right up over the crown, held a breath, and all of him comes down behind it
        'bokkenCrown': dict(moves=['cleave'], source=GREAT+'slash (4)', kind='slash', frames=[27,29,33,35,37,37,41,44,46,46,49,53], strikes=[6], cancel=9,
                            blade=[R,104,122,128,130,130,-2,-26,-32,-32,8,R], point=A(1,.4,0,0,0,0,0,0,0,0,.3,1),
                            bend=dict(Spine=[-6,-10,-16,-18,-18,-18,12,22,24,24,10,-4]), stand=dict(front=27, back=26, reach=.94)),
        # a rising cut on the break: the weight goes onto the back foot with it, the point stays between them
        'bokkenRetreat': dict(source=GREAT+'high spin attack', kind='slash', frames=[1,3,5,7,8,9,12,15], strikes=[3], cancel=6, blade=[R,-30,-48,16,40,58,60,R],
                              roll=[0,120,180,180,180,180,90,0], stand=dict(front=[25,28,28,30,30,31,28,25], back=[25,20,18,20,24,27,27,25], reach=.96),
                              point=dict(RightArm=([-74,-86,-90,-18,2,10,-40,-74],.95), RightForeArm=([-2,-30,-40,14,36,50,30,-2],.95)), bend=dict(Spine=[-4,8,12,-2,-10,-14,-10,-4])),
        # down from the shoulder, a step, and up the same line
        'bokkenDouble': dict(source=AXE+'melee combo attack ver. 3', kind='slash', frames=[16,20,24,29.5,30.6,31.4,38,42,47,48.4,49.4,56,67,78], strikes=[3,8], cancel=11,
                             blade=[R,112,128,4,-24,-38,-64,-60,2,34,58,72,54,R], roll=[0,0,0,0,0,30,150,180,180,180,180,120,30,0]),
        # his hands go up beside his brow and the bokken lies across, point ahead: the blow slides down it (exposure 2)
        'bokkenReceive': dict(source=[(0,GREAT+'blocking (3)',16),(6,GREAT+'blocking (3)',7),(16,GREAT+'blocking (3)',16)], kind='none', settle=True, enter=True, frames=[0,2,4,6,8,10,13,16], strikes=[2], cancel=6,
                              blade=[R,30,10,-4,-14,6,30,R], stand=dict(front=23, back=26, reach=.92, flat=True),
                              point=dict(RightArm=([-70,-6,16,20,8,-16,-46,-74],.95), RightForeArm=([4,60,72,70,40,30,14,-2],.95)), bend=dict(Spine=[-4,-6,-8,-8,-2,0,-2,-4])),

        # ---- what the katana family still gives him
        'iai': dict(source=AXE+'melee attack horizontal', kind='slash', frames=[16,20,24,29,30,32,49,68], strikes=[3], cancel=5, blade=[R,14,8,2,0,-4,16,R],
                    weapon_yaw=[0,180,180,20,0,-14,-4,0]),
        'airSlash': dict(source=GREAT+'jump attack', kind='slash', frames=[17,22,27,31,33,37,40,43,50,59], strikes=[2,6], cancel=8, ground='body',
                         blade=[104,122,-4,-40,-70,-60,2,46,70,R], roll=[0,0,0,0,90,180,180,180,90,0], bend=dict(Spine=[0,-6,8,14,14,8,0,-6,-4,0]),
                         point=dict(RightArm=([0,0,0,0,-80,-86,-20,16,-20,-72],[0,0,0,0,.6,.95,.95,.95,.9,.9]), RightForeArm=([0,0,0,0,-50,-50,0,42,30,2],[0,0,0,0,.6,.95,.95,.95,.9,.9]))),
        'airCleave': dict(source=GREAT+'jump attack', kind='slash', frames=[17,23,29,33,35,37,45,59], strikes=[3], cancel=5, ground='body',
                          blade=[104,126,136,-36,-52,-54,-10,R], bend=dict(Spine=[0,-6,-10,10,18,20,10,0]), point=A(0,0,0,0,0,0,.8,1)),
        # the butt of the grip, straight from the belt
        'jab': dict(moves=['crouchPunch','lunge'], source=GREAT+'attack', kind='palm', frames=[1,5,9,17,18,21,27,35], strikes=[3], cancel=5, limb=PRESSED,
                    blade=[R,140,172,176,176,168,110,R], point=A(1,.4,0,0,0,0,.5,1)),
        'kick1': approved('HighKick',[100,130,156,162,160,130,R],arms(BACK,[.6,1,1,1,1,1,.8]),moves=['axe'],hands=one_hand(7,back=1)),
        'push': approved('FrontKick',[100,130,156,162,160,120,R],arms(BACK,[.6,1,1,1,1,1,.8]),moves=[],hands=one_hand(7)),
        'kick2': approved('SpinKick',[R,100,130,150,152,140,110,R],arms(BACK,[.4,.8,1,1,1,1,1,.8]),moves=[],hands=one_hand(8)),
        'sweep': approved('Sweep',[R,130,150,160,162,150,110,R],arms(BACK,[.6,1,1,1,1,1,1,.8]),moves=[],hands=one_hand(8)),
        'airKick': approved('DropKick',[100,150,170,184,188,188,180,150,R],moves=[],hands=one_hand(9)),
        'airPunch': dict(source=GREAT+'jump attack', kind='palm', frames=[17,22,27,31,33,39,49,59], strikes=[3], cancel=5, limb=PRESSED, ground='body',
                         blade=[110,150,166,176,176,168,120,R], point=dict(RightArm=([-60,-20,0,-62,-66,-68,-70,-74],.95), RightForeArm=([10,70,90,14,8,6,0,-2],.95))),
        'uppercut': approved('Uppercut',[R,120,150,160,160,140,90,R],arms(BACK,[.6,1,1,1,1,1,.6,.3]),moves=[],hands=one_hand(8)),
        'groundPound': dict(source=GREAT+'slash (4)', kind='palm', frames=[27,31,35,37,41,45,46,47,49,53], strikes=[4], cancel=8, limb=PRESSED,
                            blade=[R,110,150,164,176,178,178,178,110,R], point=dict(RightArm=([-74,-10,60,70,-50,-74,-75,-74,-70,-74],.95), RightForeArm=([-2,60,110,116,-50,-66,-66,-64,-20,-2],.95)),
                            stand=dict(front=26, back=26, reach=[.96,.97,.985,.985,.82,.72,.71,.72,.86,.96]), bend=dict(Spine=[-4,-8,-14,-16,26,40,41,38,14,-4])),
        'throw': {**approved('Throw',[R]*12,moves=[],hands=one_hand(12)),'carry':'none'},
        'throwWhiff': {**approved('Grab',[R]*8,moves=[],hands=one_hand(8)),'carry':'none'},
    }


# ---- the second half: empty hands
BOXER = 'Unarmed/Quad Punch'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'


def bare(guard, stand, block, turned, roll='Roll', spine=0):
    """What lies between the blows once the bokken is gone. guard: {bone: (degrees, weight)} of the arms in his stance; block: the arms of his Block;
    turned: the forearm that meets a blow in his Parry, five of its angles eased by the clip."""
    G = lambda *weights: arms(guard,list(weights))
    dropped = lambda clip: {k:v for k,v in clip.items() if k not in ('blade','hands','moves')}
    down = falls(nod=NOD)
    return {
        'Walk@bare': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, loop=True, fps=12, cancel=0, point=guard, bend=dict(Spine=spine)),
        'Run@bare': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], loop=True, cancel=0),
        'Crouch@bare': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], loop=True, fps=12, cancel=0, point=guard),
        'Jump@bare': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,23,28], cancel=1, settle=True,
                          point={**dict(LeftUpLeg=([-32,4,12,-4,-34,-30,-48],[0,.5,.7,.75,.7,.4,.2]), LeftLeg=([-100,-92,-126,-122,-92,-108,-100],[0,.6,.72,.8,.75,.5,.2]),
                                        RightUpLeg=([-100,-96,-72,-68,-84,-68,-86],[0,.45,.72,.8,.85,.5,.2]), RightLeg=([-122,-132,-156,-144,-110,-126,-115],[0,.55,.8,.85,.9,.65,.2])),
                                 **G(1,.7,.5,.5,.6,.8,1)}),
        'Block@bare': dict(source=GREAT+'blocking (3)', frames=[16,13,10,7], cancel=0, stand=dict(front=23, back=24, reach=[.94,.92,.91,.91], flat=True),
                           point={bone:([guard[bone][0],round((guard[bone][0]+a)/2),a,a],.95) for bone,a in block.items()}, bend=dict(Spine=[0,6,10,10])),
        'Parry@bare': dict(source=GREAT+'blocking (3)', frames=[16,13,11,9,8,7], cancel=3, stance_yaw=66, chest_yaw=57, stand=dict(front=23, back=24, reach=.91, flat=True),
                           point={bone:(turned.get(bone,[a]*6),.95) for bone,a in block.items()}, bend=dict(Spine=[10,2,0,4,8,10])),
        'HitRecoil@bare': dropped(approved('HitRecoil',[0]*6,G(1,.6,.4,.4,.7,1),bend=dict(Spine=[-4,-14,-20,-16,-8,0],Neck=[-4,-10,-8,0,4,0]))),
        'Roll@bare': dropped(approved('Roll',[0]*9)),
        'BackStep@bare': dropped(approved('BackStep',[0]*8,G(1,.6,.5,.5,.5,.6,.8,1))),
        **{key+'@bare':{**down[key],'canvas':1.35} for key in ('Death','Launched','GetUp')},
    }


def drop(rest, carry, guard, stand, lean):
    """DropWeapon, 54 fight frames in 14 exposures: blades locked and both leaning in (0 to 2), the hands torn apart (3: empty from here), he shakes the
    wrist, looks at two empty hands, looks up, and sets his feet for the other fight. lean: how far the shock throws him back, degrees."""
    KNOCK, UP = GREAT+'impact (3)', GREAT+'blocking (3)'
    g = {bone:angle for bone,(angle,_) in guard.items()}
    return dict(source=[(0,UP,7),(6,UP,10),(9,KNOCK,3),(15,KNOCK,6),(20,KNOCK,1),(30,BOXER,1),(42,BOXER,9)], frames=[0,2,5,9,11,14,17,20,23,26,29,32,36,40], cancel=13, settle=False,
                head='free', blend=[2], blade=[66,60,54,70]+[rest]*10, carry=['hand']*3+['none']*11, hands=['both']*3+['right']*11, palm=[0]*3+[1]*8+[0]*3, stance_yaw=50, chest_yaw=43,
                stand=dict(front=[27,28,28,24,22,22,23,24,24,24,24,stand['front'],stand['front'],stand['front']], back=[27,28,29,27,27,26,25,25,25,25,25,stand['back'],stand['back'],stand['back']],
                           reach=[.93,.92,.91,.95,.97,.975,.98,.98,.98,.98,.975,.96,.95,.95], sway=[3,5,7,-3,-7,-6,-3,0,0,0,0,0,0,0], flat=True),
                bend=dict(Spine=[12,16,18,-lean,-lean-3,0,8,10,10,8,2,0,0,0], Neck=[-6,-8,-8,2,6,10,24,34,34,28,0,-2,0,0]),
                point=dict(RightArm=([-34,-28,-24,26,40,-10,-64,-58,-52,-52,-60,-66,g['RightArm'],g['RightArm']],.95),
                           RightForeArm=([44,40,36,70,84,-40,20,-24,12,16,10,40,g['RightForeArm'],g['RightForeArm']],.95),
                           LeftArm=([-30,-24,-20,8,20,-20,-60,-62,-46,-46,-50,-40,g['LeftArm'],g['LeftArm']],.95),
                           LeftForeArm=([30,26,22,40,56,10,-6,2,22,24,20,40,g['LeftForeArm'],g['LeftForeArm']],.95)))


# How long the game shows them: [total frames, hit windows] of every move, as played.json has them for the foes. The bare ones are BROTHERS.md, the
# others BokkenMoves.cs and KatanaMoves.cs. Rem plays his 1.12 times as fast; the drawings are counted for the slower of the two.
MOVES = dict(
    bokkenWrist=[23,[[6,10]]], bokkenReturn=[26,[[7,11]]], bokkenThrust=[32,[[11,16]]], bokkenShin=[31,[[11,15]]], bokkenCrown=[39,[[18,22]]], bokkenRetreat=[31,[[8,12]]],
    bokkenDouble=[48,[[9,13],[27,32]]], bokkenReceive=[31,[]], iai=[30,[[8,12]]], risingMoon=[32,[[5,10]]], cleave=[46,[[18,25]]], airSlash=[30,[[4,9],[11,16]]],
    airCleave=[40,[[10,17]]], jab=[20,[[6,9]]], crouchPunch=[18,[[6,9]]], lunge=[26,[[8,12]]], kick1=[26,[[9,13]]], kick2=[26,[[9,13]]], push=[28,[[9,13]]], axe=[36,[[13,16]]],
    sweep=[32,[[10,15]]], airKick=[40,[[4,30]]], airPunch=[30,[[7,12]]], uppercut=[30,[[8,13]]], groundPound=[32,[[16,24]]], throw=[46,[]], throwWhiff=[30,[]],
    DropWeapon=[54,[]], Roll=[30,[]], backflip=[34,[]], GetUp=[30,[]], counterStance=[34,[]])


def timed(own):
    """The entry played.json would have: the shared moves and his own."""
    return dict(speed=1, walk=.027, run=.096, moves={**MOVES,**own})
