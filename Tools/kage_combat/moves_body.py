"""Locomotion, defence and reactions."""
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
BACKWARD = 'Pro Magic Pack/Standing React Death Backward'
FRONT = 'Pro Magic Pack/Standing React Large From Front'
GUT = 'Pro Melee Axe Pack/standing react large gut'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'
# His falls all go the way the game's body does: over backwards, and flat onto his back. Knocked out on his feet he is driven back, his knees
# give (55), he sits through them, and his shoulders meet the deck at 68. The last seven exposures are the landing.
DEATH = [6, 10, 15, 22, 30, 38, 45, 51, 55.5, 59, 62, 64.5, 66.7, 68.4, 72, 82, 84, 86, 89, 92]
# Death at 64.8 % (SpriteFall.Lands), his shoulders about to land. A launch ends on this very pose.
LANDS = 68.28
# The landing is keyed. The take lies with its knees drawn up, and on his longer thighs that leaves both feet hanging .25 m over the deck, to
# its last frame. So the trunk is bent until hips and spine lie on the deck, and the legs fall through: the near calf and heel strike two
# exposures after the hips, the far heel one later, each springs up a little and lies still. The angles of the lying pose are solved for the
# heights of measure() in dynamics.py: hips and spine, the near knee and both heels on the deck, the far knee a little bent.
_fall = lambda *keys: [0]*12+[keys[0]]+list(keys)       # nothing until the take is on its way down, then one key an exposure from LANDS on
LANDING = dict(
    bend=dict(Hips=_fall(-12.7,17,19.3,15.8,10.5,.4,2.3), Spine1=_fall(-7.4,-27.3,-25.3,-20.5,-12.9,2.9,1.1), Neck=_fall(0,-3.6,-2.8,2.7,8.6,19.2,21.3)),
    point={bone:(_fall(*keys),[0]*11+[.5]+[1]*8) for bone,keys in dict(
        RightUpLeg=(24,16,4,-13.4,-10.5,-8.4,-8.5), RightLeg=(10,9,4,-5.4,-4,-6.3,-7), RightFoot=(55,55,46,50,68,58,60),
        LeftUpLeg=(38,33,19,7.5,-.3,1.5,-1.5), LeftLeg=(18,19,12,4,-15.4,-14,-16), LeftFoot=(48,48,44,38,46,62,52)).items()})
# The first and the last key of each: where a launch ends, and where the get-up starts.
_end = lambda k: (dict((bone,keys[k]) for bone,keys in LANDING['bend'].items()), dict((bone,keys[k]) for bone,(keys,_) in LANDING['point'].items()))
LAND_BEND, LAND_LEGS = _end(12)
LIE_BEND, LIE_LEGS = _end(-1)
ROLL = [3, 15, 23, 29, 34, 38, 43, 54, 63]


def laid(carried, lying, fling=10):
    """The weapon's angle through his three falls, one per exposure, from the way his Idle carries it to the way it lies on the deck.

    Whoever draws him with another weapon gives its own two angles. fling is how far a launch throws the point up first.
    """
    to = lambda weights, up=(): [round(carried+(lying-carried)*w+(up[i] if i<len(up) else 0),2) for i,w in enumerate(weights)]
    death = to([0,.04,.1,.18,.26,.34,.42,.5,.58,.66,.74,.82,.9,.95]+[1]*(len(DEATH)-14))
    landed = round(death[12]+(death[13]-death[12])*.95,2)      # as Death has it where the launch ends
    return dict(Death=death, Launched=to([0,.02,.08,.18,.3,.44,.58,.72,.84],[0,.5*fling,fling,fling,.9*fling,.7*fling,.5*fling,.3*fling,.1*fling])+[landed],
                GetUp=to([1,1,.98,.9,.75,.55,.35,.2,.08,0]))

CLIPS = {
    # Source 55..75 turns the chest over the blade. Skip it: the poses either side match.
    # The stance of the reference picture: feet wide, the sword hand low by the rear hip with the blade rising
    # across him, the other fist hanging forward. The source only breathes: its arms are pointed most of the way.
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], blade=[42,42,43,44,44,43,43,42],
                 loop=True, fps=12, cancel=0, blend=[3,7],
                 stand=dict(front=26, back=26, reach=.999, flat=True), bend=dict(Spine=-8),
                 # The front shoulder drops first, so that fist can hang low and well ahead of him.
                 point=dict(LeftShoulder=(-55,1.0), RightArm=(-128,.9), RightForeArm=(-66,.9),
                            LeftArm=(-66,.95), LeftForeArm=(-60,.95))),
    # Source 1..22 is one cycle. Exposures half a cycle apart mirror each other.
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], blade=[25,21,19,23,25,21,19,23],
                loop=True, cancel=0),
    # Source 1..33 is one cycle of two steps, walking forward ('walk (2)' backs away). Without period the loop
    # would be 31 frames long and the planted foot would slide at the seam.
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33,
                 blade=[36,38,39,37,35,33,35,38,39,37,35], loop=True, fps=12, cancel=0),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], blade=[24,25,26,27,27,26,25,24],
                   loop=True, fps=12, cancel=0),
    # One knee leads over the apex. The rear leg trails, then reaches down before the lead boot.
    # The last two exposures take the weight and ease into the same planted guard as Idle.
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,23,28], blade=[35,40,49,39,26,22,42], cancel=1, settle=True,
                 point=dict(LeftUpLeg=([-32,4,12,-4,-34,-30,-48],[0,.5,.7,.75,.7,.4,.2]),
                            LeftLeg=([-100,-92,-126,-122,-92,-108,-100],[0,.6,.72,.8,.75,.5,.2]),
                            RightUpLeg=([-100,-96,-72,-68,-84,-68,-86],[0,.45,.72,.8,.85,.5,.2]),
                            RightLeg=([-122,-132,-156,-144,-110,-126,-115],[0,.55,.8,.85,.9,.65,.2]),
                            LeftArm=([-30,-10,-18,-35,-40,-60,-66],[0,.25,.55,.65,.55,.25,0]))),
    'Roll': dict(moves=['roll'], source='Stand To Roll', frames=ROLL, head='free',
                 ground=['natural' if 21<=f<=42 else 'foot' for f in ROLL], cancel=7, settle=True),
    # The sword hand stays low and back. Above 33 degrees the chest hides the blade, so it
    # crosses flat and ends past the raised left forearm.
    'Block': dict(moves=['counterStance'], source=SHIELD+'block idle', frames=[1,8,15,22,29,36], blade=[27,28,29,29,28,27],
                  loop=True, fps=12, cancel=0, stand=dict(front=20, back=23, reach=.91, flat=True)),
    # One exposure snaps past the guard line to deflect, then settles across the chest.
    'Parry': dict(source=SHIELD+'block', frames=[1,15,16,18,11,6], blade=[40,62,32,28,30,36], cancel=3,
                  stand=dict(front=20, back=23, reach=.91, flat=True)),
    # 'impact (3)' staggers from the idle stance. The shield impact barely recoils.
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[9,11,13,16,19,26], blade=[18,24,30,36,40,40], cancel=4, settle=True),
    # Knocked out on his feet. The blade drops across him as he goes over and comes to rest along the deck.
    'Death': dict(source=BACKWARD, frames=DEATH, canvas=1.3, blade=laid(42,3)['Death'], head='free',
                  ground=['foot' if f<50 else 'body' for f in DEATH], blend=[14], **LANDING),
    # A low slide straight back with the guard up.
    'BackStep': dict(moves=['backflip'], source='Agile/Standing Dodge Backward', frames=[3,9,13,17,21,27,33,41],
                     blade=[42,36,32,30,32,36,40,42], cancel=7, settle=True),
    # Blown off his feet: he folds round the blow with his arms and legs left behind it, and his body tips over backwards, never forwards,
    # until it is level. It ends on the drawing Death shows at LANDS, because the game goes on from there when he lands. The game gives the
    # height and carries his hips (SpriteBridge), so the strip stays on the deck line.
    'Launched': dict(source=[(0,FRONT,1),(4,FRONT,7),(10,GUT,13),(16,GUT,13),(18,BACKWARD,LANDS)], frames=[0,2,4,6,8,10,12,14,16,18],
                     head='free', ground='body', blade=laid(42,3)['Launched'], blend=[8], canvas=1.3,
                     bend=dict(Hips=[0,-8,-19,-32,-45,-57,-68,-78,-87,LAND_BEND['Hips']], Spine1=[0]*9+[LAND_BEND['Spine1']]),
                     point=dict(RightUpLeg=([0,-60,-40,-20,-6,6,14,18,20,LAND_LEGS['RightUpLeg']],[0,.4,.8]+[1]*7),
                                RightLeg=([0,-100,-85,-60,-40,-24,-12,-4,0,LAND_LEGS['RightLeg']],[0,.4,.8]+[1]*7),
                                LeftUpLeg=([0,-40,-15,5,20,32,38,40,40,LAND_LEGS['LeftUpLeg']],[0,.4,.8]+[1]*7),
                                LeftLeg=([0,-80,-60,-38,-20,-8,0,4,4,LAND_LEGS['LeftLeg']],[0,.4,.8]+[1]*7),
                                RightFoot=([LAND_LEGS['RightFoot']]*10,[0]*9+[1]), LeftFoot=([LAND_LEGS['LeftFoot']]*10,[0]*9+[1]),
                                LeftArm=([0,-10,10,24,34,42,48,54,60,0],[0,.5,.9,.9,.9,.9,.9,.9,.9,0]),
                                LeftForeArm=([0,10,24,34,40,46,54,62,70,0],[0,.5,.9,.9,.9,.9,.9,.9,.9,0]),
                                RightArm=([0,-50,-30,-10,2,10,16,20,22,0],[0,.5,.9,.9,.9,.9,.9,.9,.9,0]),
                                RightForeArm=([0,-20,-4,10,18,24,28,30,30,0],[0,.5,.9,.9,.9,.9,.9,.9,.9,0]))),
    # Up from the last picture of Death: he draws his heels in, his legs swing up, he rocks forward over them onto his feet and rises out of the
    # crouch.
    'GetUp': dict(source=[(0,BACKWARD,92),(6,BACKWARD,74),(10,BACKWARD,57),(13,CROUCH,2),(20,CROUCH,17)],
                  frames=[0,2,4,6,8,10,13,15,17,20], head='free', ground=['body']*6+['foot']*4, settle=True, canvas=1.3,
                  blade=laid(42,3)['GetUp'],
                  bend={bone:[a,b,c]+[0]*7 for bone,(a,b,c) in dict(Hips=(LIE_BEND['Hips'],10.5,11), Spine1=(LIE_BEND['Spine1'],-12.9,-14),
                                                                    Neck=(LIE_BEND['Neck'],8.6,-2)).items()},
                  point={bone:([a,b,c]+[c]*7,[1,1,.55]+[0]*7) for bone,(a,b,c) in dict(
                      RightUpLeg=(LIE_LEGS['RightUpLeg'],14,40), RightLeg=(LIE_LEGS['RightLeg'],-32,-10), RightFoot=(LIE_LEGS['RightFoot'],40,40),
                      LeftUpLeg=(LIE_LEGS['LeftUpLeg'],24,48), LeftLeg=(LIE_LEGS['LeftLeg'],-45,-5), LeftFoot=(LIE_LEGS['LeftFoot'],35,40)).items()}),
}
