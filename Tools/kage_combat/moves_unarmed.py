"""Kicks and palm strikes."""
from characters.kage_finishers import join, pose, span

AXE = 'Pro Melee Axe Pack/standing melee attack '
MAGIC = 'Pro Magic Pack/Standing '
GRAB = MAGIC+'2H Magic Attack 02'
CAST = MAGIC+'2H Cast Spell 01'
CAST_SWORD = 'Great Sword Pack/spell cast'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'
FINISHERS = 'Finishers/'
BOXING = FINISHERS+'Boxing_mixamo'
UPPER = 'Unarmed/Uppercut'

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

    # ---- Knockout finishers (FinisherDirector in the game). They play once a mini-boss's or a sub-boss's health is gone. ----
    # A mini-boss: he whirls round on the wind-up (yaw, as SpinKick, about his own hips: centre) and drives the big front kick through him at frame 97.
    'FinisherSpinKick': dict(source=FINISHERS+'BigFrontKick_mixamo', kind='kick',
                             frames=[76,78,80,82,84,86,88,91,94,97,97,99,102,106,112,118],
                             yaw=[360,350,328,296,256,212,166,112,52,0,0,0,0,0,0,0],
                             strikes=[9], cancel=14, limb=('RightFoot',.84), centre=True),
    # A mini-boss: the knockout cross of the boxers' pair. The foe's half, KnockOutLoser, is the same take, so he folds on its beat.
    'FinisherKnockoutBlow': dict(source=FINISHERS+'KnockOut_Winner_mixamo', kind='palm',
                                 frames=[200,206,212,216,219,221,223,223,225,228,232,236,240,246], strikes=[6], cancel=12,
                                 limb=('LeftHand',.27)),
    # A sub-boss: four punches of the shadow-boxing take (59 and 139 left, 69 and 147 right), each held for its hit-stop,
    # then down into the uppercut's crouch and up through him. 2.5 seconds.
    'FinisherPunchBarrage': dict(source=[(0,BOXING,47),(4,BOXING,53),(8,BOXING,59),(12,BOXING,64),(15,BOXING,69),(19,BOXING,133),
                                         (23,BOXING,139),(27,BOXING,143),(30,BOXING,147),(35,UPPER,9),(39,UPPER,13),(42,UPPER,16.5),
                                         (44,UPPER,17),(47,UPPER,19),(53,UPPER,24),(60,UPPER,31),(67,UPPER,37)],
                                 kind='palm', frames=[0,2,4,6,8,8,10,12,14,15,15,17,19,21,23,23,25,27,29,30,30,32,35,37,39,41,42,42,42,
                                                      44,47,50,53,57,60,64,67],
                                 strikes=[4,9,14,19,26], cancel=35, limb=[('LeftHand',.27),('RightHand',.27)]),
}

# ---- Kage's own techniques (KageArts.cs, 2026-12-24): takes of the kage_2 packs no move of his showed. They are his with a katana and with bare
# hands, and the three kicks with every other weapon too, where each set draws them again with that weapon in his hand. ----
RIGHT, LEFT = ('RightHand',.27), ('LeftHand',.27)
CLIPS.update({
    # Four straight fists out of the dash, the left leading: 30, 42, 56 and the last one, 71, right from the back foot.
    'QuadFist': dict(moves=['kage.quadFist'], source=FINISHERS+'Quad Punch', kind='palm', frames=[20,26,30,31,33.5,42,43,45.5,57,58,60.5,71,72.4,75,83,91,100],
                     strikes=[2,5,8,11], cancel=13, bend=dict(Spine=[2,4,8,8,6,9,9,7,9,9,7,13,14,11,6,3,0]), limbs=[LEFT]*5+[RIGHT]*3+[LEFT]*3+[RIGHT]*6),
    # Meia lua de compasso: a hand to the deck, and the right heel comes round over his back at head height (73).
    'CompassHeel': dict(moves=['kage.compassHeel'], source=FINISHERS+'Meia Lua De Compasso', kind='kick', frames=[50,54,58,62,66,70,73,74.2,75.6,82,89,97,105], canvas=1.15,
                    strikes=[6], cancel=9, limb=('RightFoot',.84)),
    # The same the other way round, out of the low end of the first: the left heel at 97.
    'ReturningHeel': dict(moves=['kage.returningHeel'], source=FINISHERS+'Meia Lua De Compasso Back', kind='kick', frames=[74,78,82,86,90,94,97,98.6,100.4,107,115,125,133], canvas=1.15,
                        strikes=[6], cancel=11, limb=('LeftFoot',.84)),
    # Chapa giratoria: round on the left foot and the right one driven out level (106).
    'TurningSideKick': dict(moves=['kage.turningKick'], source=FINISHERS+'Chapa Giratoria 2', kind='kick', frames=[86,91,96,101,106,107,108.4,114.5,121,129,137],
                            strikes=[4], cancel=7, limb=('RightFoot',.84)),
    # The right fist round from the hip, off the back foot.
    'HookPunch': dict(moves=['kage.hookPunch'], source='Unarmed/Hook Punch', kind='palm', frames=[22,26,29,33,34,38,43,50,60], strikes=[3], cancel=5, limb=RIGHT,
                      bend=dict(Spine=[0,2,5,9,10,7,4,2,0])),
    # A step in under the left arm, which comes over the top and down through the foe with all of him behind it (41).
    'BearClaw': dict(moves=['kage.bearClaw'], source='Unarmed/Mutant Swiping', kind='palm', frames=[23,28,33,36,38.8,41,41.6,42.4,48,54,60,66], strikes=[5], cancel=11,
                     # the arm goes right up over his hair before it falls
                     point=dict(LeftArm=([0,0,150,122,84,0,0,0,0,0,0,0],[0,0,.4,.85,.9,0,0,0,0,0,0,0]), LeftForeArm=([0,0,120,104,96,0,0,0,0,0,0,0],[0,0,.4,.85,.9,0,0,0,0,0,0,0])),
                     limb=LEFT),
    # Off both feet with the right knee up through the foe (25), and down again with both fists in the deck (53).
    'RisingKnee': dict(moves=['kage.risingKnee'], source='Agile/Flying Knee Punch Combo', kind='kick', frames=[15,17,20,25,27,29,34,39,44,49,53,55,59,66,73],
                       strikes=[3,10], cancel=14, ground='body', limbs=[('RightLeg',0)]*8+[RIGHT]*7),
})


def leg_combo(clips):
    """The leg combo that finishes a mini-boss after a kick (FinisherLegCombo, Finishers.cs): 33 exposures, 2.2 seconds.

    He drops and whirls low, and his heel takes its legs from under it (4); up out of the crouch behind his knee (10); a whirl on that foot into the
    roundhouse to its head (16); then off the deck, right round in the air, and the heel over the top and down through it (25). He lands low and
    rises into his stance. yaw counts down through the whirls, a turn each, about hips that stay over one spot: the game moves him.
    """
    MARTELO, ROUND, KNEE, LAND = 'Martelo 2', 'Unarmed/Roundhouse Kick', 'Agile/Flying Knee Punch Combo', 'Pro Sword and Shield Pack/sword and shield jump'
    arms = dict(LeftArm=(-20,.5), RightArm=(-150,.4))
    return join(
        # down and round: the sweep of his own, wound a little further
        span(clips,'Sweep',0,1.4,4,yaw=[1080,1080+34,1080+66,1080+58]),
        span(clips,'Sweep',2,4,3,yaw=[1080+14,1080-26,1080-40],
             point=dict(RightUpLeg=([-10,-12,-16],1),RightLeg=([-13,-15,-20],1),RightFoot=(44,1),LeftUpLeg=([12,10,4],1),LeftLeg=([-112,-110,-106],1))),
        # out of the crouch, the knee driven up under its chin and his hips behind it
        pose(CROUCH,[4,9],yaw=[1080-24,1080-8],point=dict(RightUpLeg=([-40,0],[.4,.9]),RightLeg=([-110,-118],[.5,.95])),bend=dict(Spine=[16,2])),
        pose(CROUCH,[15,17,17,17],yaw=1080,ground='body',
             point=dict(RightUpLeg=([26,44,46,40],1),RightLeg=([-112,-104,-100,-106],1),RightFoot=([-60,-50,-50,-54],.8),
                        LeftUpLeg=([-78,-84,-85,-84],.95),LeftLeg=([-98,-92,-91,-93],.95),LeftArm=([10,40,44,20],.8),LeftForeArm=([60,80,84,60],.8),
                        RightArm=([-140,-150,-150,-140],.8),RightForeArm=([-70,-84,-84,-70],.8)),
             bend=dict(Spine=[-8,-14,-14,-10])),
        # the foot down, and right round on it into the roundhouse
        pose(ROUND,[18,21,25],yaw=[1080,900,770],point=arms),
        pose(ROUND,[29,30,32],yaw=[720,710,710],point=arms),
        # down on both feet to spring, and up
        pose(CROUCH,[6,3],yaw=[720,720],bend=dict(Spine=[8,16])),
        # over: right round in the air with the leg gathered, then the heel over the top
        pose(MARTELO,[12,13,14,17],yaw=[690,600,480,390],ground='body',point=dict(RightUpLeg=([-70,-60,-48,-40],.9),RightLeg=([-124,-138,-146,-148],.95))),
        pose(MARTELO,[20,21,23,26],yaw=[360,356,352,352],ground='body',bend=dict(LeftUpLeg=[0,10,26,40]),point=dict(RightUpLeg=([-38,-40,-48,-62],.95),RightLeg=([-146,-142,-134,-122],.95))),
        # the landing, low, and up
        pose(LAND,[23,28],yaw=[356,360],ground=['body','foot'],bend=dict(Spine=[14,8])),
        pose(CROUCH,[10,17],yaw=360),
        kind='kick',strikes=[4,10,16,25],cancel=32,centre='still',limbs=['foot']*7+['knee']*6+['foot']*20)


CLIPS['FinisherLegCombo'] = leg_combo(CLIPS)
