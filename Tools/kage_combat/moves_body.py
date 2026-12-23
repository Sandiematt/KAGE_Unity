"""Locomotion, defence and reactions."""
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
BACKWARD = 'Pro Magic Pack/Standing React Death Backward'
GUT = 'Pro Melee Axe Pack/standing react large gut'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'
# 'death (2)': to the knees, then face down. 97 lies flattest. Later frames lift off the deck.
DEATH = [13, 29, 45, 53, 69, 85, 93, 95, 97]
ROLL = [3, 15, 23, 29, 34, 38, 43, 54, 63]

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
    # The blade trails, drops to the knees and comes to rest along the deck.
    'Death': dict(source=SHIELD+'death (2)', frames=DEATH, blade=[35,25,6,-6,-13,-12,-2,1,3],
                  ground=['foot' if f<49 else 'body' for f in DEATH]),
    # A low slide straight back with the guard up.
    'BackStep': dict(moves=['backflip'], source='Agile/Standing Dodge Backward', frames=[3,9,13,17,21,27,33,41],
                     blade=[42,36,32,30,32,36,40,42], cancel=7, settle=True),
    # Blown back, folding over the blow, then pitching onto his front. It ends on the drawing Death shows at 72 % (frame
    # 93.84), because the game goes on from there when he lands.
    'Launched': dict(source=[(0,BACKWARD,9),(4,BACKWARD,16),(8,GUT,13),(14,SHIELD+'death (2)',93.844)], frames=[0,2,4,6,8,10,12,14],
                     head='free', ground='body', blade=[34,44,52,40,26,14,4,-.72],
                     bend=dict(LeftUpLeg=[0,-18,-40,-48,-34,-18,-6,0], RightUpLeg=[0,-8,-24,-34,-28,-14,-4,0],
                               LeftLeg=[0,14,34,44,36,22,8,0])),
    # Up from the last picture of Death: the fall run back onto his knees, then a crouch-to-stand into the stance.
    'GetUp': dict(source=[(0,SHIELD+'death (2)',97),(8,SHIELD+'death (2)',61),(11,CROUCH,1),(16,CROUCH,17)],
                  frames=[0,2,4,6,9,11,13,16], head='free', ground=['body']*4+['foot']*4, settle=True,
                  blade=[3,-2,-12,-12,0,20,34,42]),
}
