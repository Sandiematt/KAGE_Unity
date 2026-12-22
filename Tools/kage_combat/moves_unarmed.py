"""Kicks and palm strikes."""
AXE = 'Pro Melee Axe Pack/standing melee attack '
MAGIC = 'Pro Magic Pack/Standing '
GRAB = MAGIC+'2H Magic Attack 02'
CAST = MAGIC+'2H Cast Spell 01'
CAST_SWORD = 'Great Sword Pack/spell cast'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'

CLIPS = {
    # Knee chambers, the roundhouse snaps over in one exposure, then steps down into stance.
    'HighKick': dict(moves=['kick1','axe'], source='Martelo 2', kind='kick', frames=[12,12,16,20,20,27,38], strikes=[2], cancel=4,
                     limb=('LeftFoot',.84)),
    # Frame 24 is the flattest leg: a straight push through a guard, not a rising swing.
    'FrontKick': dict(moves=['push'], source=AXE+'kick ver. 1', kind='kick', frames=[16,16,24,24,26,30,38], strikes=[2], cancel=4,
                      limb=('RightFoot',.84)),
    # The source never turns, so yaw whirls him clockwise through the wind-up onto the kicking leg.
    'SpinKick': dict(moves=['kick2'], source=AXE+'kick ver. 2', kind='kick', frames=[8,14,18,20,20,28,34,42],
                     yaw=[360,150,85,0,0,-20,-8,0], strikes=[3], cancel=6, limb=('RightFoot',.84)),
    # Unity physics supplies the height. The deck crouch is one exposure so he does not linger.
    'DropKick': dict(moves=['airKick'], source='Drop Kick', kind='kick', frames=[28,36,36,42,42,44,49,76,85], strikes=[3], cancel=7,
                     ground='body', lifts=[(36,3)], limb=('RightFoot',.84)),
    'PalmStrike1': dict(moves=['jab','lunge'], source=MAGIC+'1H Magic Attack 01', kind='palm', frames=[21,21,26,27,27,46,52],
                        strikes=[2], cancel=4, limb=('RightHand',.27)),
    # Chambers at the hip and drives low, so it does not read as the first palm again.
    'PalmStrike2': dict(moves=['crossFist','crouchPunch'], source=MAGIC+'1H Magic Attack 02', kind='palm', frames=[15,15,21,22,22,44,52],
                        strikes=[2], cancel=4, limb=('RightHand',.27)),
    'ShadowPalmBurst': dict(moves=['cross'], source=MAGIC+'2H Magic Attack 01', kind='burst', frames=[8,34,34,40,42,42,60,70],
                            strikes=[3], cancel=6, yaw=-18, limb=[('LeftHand',.27),('RightHand',.27)]),
    # The left fist rises from a crouch past the chin. It stops short of the source's full height, as the move does.
    'Uppercut': dict(moves=['uppercut'], source='Unarmed/Uppercut', kind='palm', frames=[9,13,16.5,17,19,24,31,37], strikes=[2], cancel=5,
                     limb=('LeftHand',.27)),
    # No pack has a leg sweep: he drops into a crouch and the near leg is aimed along the deck, out from beside the other
    # boot and back. The far leg is aimed too, so both boots stay on the deck through the turn.
    'Sweep': dict(moves=['sweep'], source=[(0,CROUCH,13),(2,CROUCH,6),(4,CROUCH,1),(6,CROUCH,2),(8,CROUCH,3),(10,CROUCH,6),(12,CROUCH,10),(14,CROUCH,17)],
                  kind='kick', frames=[0,2,4,6,8,10,12,14], strikes=[2], cancel=6,
                  limb=('RightFoot',.84), yaw=[0,52,38,-22,-38,-24,-8,0],
                  point=dict(RightUpLeg=([-8,-8,-23,-23,-26,-8,-8,0],[0,1,1,1,1,1,0,0]),
                             RightLeg=([-96,-96,-27,-26,-30,-96,-96,0],[0,1,1,1,1,1,0,0]),
                             RightFoot=([-20,-20,35,40,35,-20,-20,0],[0,1,1,1,1,1,0,0]),
                             LeftUpLeg=([-22,-7,3,3,-3,-7,-17,-24],1), LeftLeg=(-100,1), LeftFoot=(-42,1),
                             LeftArm=([0,150,168,172,165,150,0,0],[0,.5,1,1,1,.5,0,0])),
                  bend=dict(Spine=[4,16,34,36,34,22,8,0])),
    # A hammer fist: the near arm goes up behind the head and chops down. The legs stay tucked: physics gives the height.
    'AirPunch': dict(moves=['airPunch'], source=AXE+'downward', kind='palm', frames=[13,17,23,25,27,31,39,47], strikes=[2], cancel=6,
                     limb=('RightHand',.27),
                     point=dict(RightArm=([105,95,-36,-60,-60,-62,0,0],[.8,1,1,1,1,.6,0,0]),
                                RightForeArm=([165,120,-45,-68,-68,-55,0,0],[.8,1,1,1,1,.6,0,0]),
                                RightUpLeg=([-40,-25,-20,-20,-25,-45,0,0],[.6,1,1,1,1,.7,0,0]),
                                RightLeg=([-105,-120,-125,-125,-120,-105,0,0],[.6,1,1,1,1,.7,0,0]),
                                LeftUpLeg=([-60,-60,-55,-55,-60,-70,0,0],[.6,1,1,1,1,.7,0,0]),
                                LeftLeg=([-100,-125,-130,-130,-120,-100,0,0],[.6,1,1,1,1,.7,0,0]))),
    # He springs up and comes down with the fist in the deck, held there while the move recovers.
    'GroundPound': dict(moves=['groundPound'], source='Agile/Flying Knee Punch Combo', kind='palm', frames=[17,19,21,43,53,57,65,73],
                        strikes=[4], cancel=7, blend=[2], limb=('RightHand',.27)),
    # The shoulder throw. No pack has one, so the reach, the lift and the low follow-through are cut together and the
    # arms aimed where the game's skeleton holds the foe: in front at the grab (frame 6), overhead, then behind (30).
    'Throw': dict(moves=['throw'], source=[(0,GRAB,41),(6,GRAB,45),(10,CAST,41),(14,CAST,38),(18,CAST,29),(20,CAST,29),(22,CAST,35)],
                  kind='palm', frames=[0,2,4,6,8,10,12,14,16,18,20,22], strikes=[2], cancel=11,
                  limb=[('LeftHand',.27),('RightHand',.27)],
                  point=dict(RightArm=([0,-28,-22,23,41,57,155,182,212,218,245,0],[0,1,1,1,1,1,1,1,1,1,.6,0]),
                             RightForeArm=([0,44,55,28,46,62,160,188,205,210,255,0],[0,1,1,1,1,1,1,1,1,1,.6,0]),
                             LeftArm=([0,-44,-46,-5,35,55,158,186,220,224,248,0],[0,1,1,1,1,1,1,1,1,1,.6,0]),
                             LeftForeArm=([0,38,55,41,41,60,164,192,210,214,260,0],[0,1,1,1,1,1,1,1,1,1,.6,0]))),
    # A missed grab: the same reach, then back. The game swaps to it at frame 6, so it starts as Throw does.
    'Grab': dict(moves=['throwWhiff'], source=GRAB, kind='palm', frames=[41,43,45,47,53,61,69,75], strikes=[2], cancel=7,
                 limb=[('LeftHand',.27),('RightHand',.27)],
                 point=dict(RightArm=([0,-28,-22,-28,-44,-55,0,0],[0,1,1,1,.8,.4,0,0]),
                            RightForeArm=([0,44,55,50,42,38,0,0],[0,1,1,1,.8,.4,0,0]),
                            LeftArm=([0,-44,-46,-52,-66,-72,0,0],[0,1,1,1,.8,.4,0,0]),
                            LeftForeArm=([0,38,55,50,42,38,0,0],[0,1,1,1,.8,.4,0,0]))),
    # The sword stays in his right hand, where Idle holds it, and the left one throws. The game draws the knife.
    'Kunai': dict(moves=['kunai'], source=CAST_SWORD, kind='palm', frames=[5,11,13,15,29], blade=[42,42,42,42,42], strikes=[1], cancel=4,
                  limb=('LeftHand',.27), stand=dict(front=24, back=24, reach=.97),
                  point=dict(RightArm=(-128,.9), RightForeArm=(-66,.9),
                             LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]),
                             LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),
}
