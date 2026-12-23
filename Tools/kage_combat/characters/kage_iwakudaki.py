"""Kage with Iwakudaki, the war hammer (SAN-197): the slowest and the heaviest thing he owns.

He waits low, both fists on the haft in front of his hips and the head hanging behind him just off the deck (206). A smash from above is hauled up
behind him and over (206 down to about -40) and heaved back the same way. A blow from below or a level one goes round through weapon_yaw, past the camera:
-26 at 180 degrees is the same line as 206 at none. Straight underneath him the head would cut through the deck.
"""
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, approved, arms, one_hand

CARRY = dict(RightArm=(-88,.9), RightForeArm=(-26,.9))
DUG_IN = dict(front=26, back=26, reach=.94)

CLIPS = {
    'Idle': dict(source=GREAT+'idle', frames=[1,11,21,31,41,51], blade=[206,207,208,208,208,207], loop=True, fps=10, cancel=0, period=60,
                 point=CARRY, stand=DUG_IN, bend=dict(Spine=10)),
    'Walk': dict(source=GREAT+'walk', frames=[1,6,11,16,21,26,31,36], blade=[206,204,205,207,206,204,205,207], loop=True, fps=12, cancel=0, period=41,
                 point=CARRY, bend=dict(Spine=8)),
    # 'run' backs away; its sibling runs forward. The hammer rides on his shoulder.
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[162,164,163,162,164,163], loop=True, cancel=0, period=18),
    'Crouch': dict(source=GREAT+'crouching (3)', frames=[1,12,23,34,45], blade=[200,201,202,201,200], loop=True, fps=12, cancel=0, period=54, point=CARRY),
    'Jump': dict(source=GREAT+'jump (2)', frames=[1,5,8,11,14,20,26], blade=[204,190,178,176,180,196,204], cancel=1, point=arms(CARRY,[1,.5,.3,.3,.4,.8,1])),
    # Anvil Guard: down behind the haft, the head braced high in front.
    'Block': dict(moves=['iwakudaki.counterGuard','cleaver.counterGuard'], source=GREAT+'blocking (2)', frames=[1,5,9,13], blade=[36,56,62,62], cancel=0,
                  stand=dict(front=21, back=23, reach=.86, flat=True)),
    'Parry': dict(source=GREAT+'impact', frames=[1,7,13,16,20,25], blade=[62,40,30,42,56,62], cancel=3, stance_yaw=66, chest_yaw=57,
                  stand=dict(front=21, back=23, reach=.86, flat=True)),
    'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,5,9,13,16,25,34], blade=[204,198,192,190,194,202,206], cancel=4, settle=True, stance_yaw=50, chest_yaw=43,
                      point=arms(CARRY,[1,.7,.5,.5,.6,.9,1]), stand=DUG_IN),
    'BackStep': approved('BackStep',[205,200,196,194,196,200,204,206],CARRY,moves=['backflip']),
    'Death': approved('Death',[-24,-26,-26,-20,-14,-10,-2,1,3],arms(CARRY,[1,.5,0,0,0,0,0,0,0]),hands=one_hand(9, back=0),weapon_yaw=[180,172,130,40,4,0,0,0,0]),
    'Launched': approved('Launched',[200,196,204,225,255,295,332,359.28],hands=one_hand(8, back=0)),
    'GetUp': approved('GetUp',[3,-2,-12,-16,-6,50,130,194],
                      dict(RightArm=([-88,-88,-88,-88,-50,-10,-10,-88],[0,0,0,0,.4,.95,.95,.9]), RightForeArm=([-26,-26,-26,-26,20,64,56,-26],[0,0,0,0,.4,.95,.95,.9])),hands=['right']*5+['both']*3),
    'Kunai': approved('Kunai',[206]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Crushing Overhead Smash: hauled up behind his back, hung there, then the head goes into the floor.
    'iwakudaki.smash': dict(moves=['cleaver.overhead','cleaver.hew'],
                            source=[(0,GREAT+'idle',1),(8,GREAT+'high spin attack',25),(20,GREAT+'high spin attack',29),(24,GREAT+'high spin attack',33),
                                    (28,GREAT+'high spin attack',37),(34,GREAT+'high spin attack',42),(60,GREAT+'high spin attack',57)],
                            kind='slash', frames=[0,3,8,12,16,20,24,27,30,34,38,46,60], strikes=[7], cancel=10,
                            blade=[204,186,158,150,148,150,96,-22,-42,-44,-42,40,170], point=arms(CARRY,[1,.6,0,0,0,0,0,0,0,0,0,0,.7]),
                            bend=dict(Spine=[8,0,-10,-14,-14,-12,0,18,26,28,24,14,10])),
    # Earth-Scoop Uppercut: a crushing golf swing, from the deck behind him to over his head.
    'iwakudaki.break': dict(moves=['cleaver.slam'], source=AXE+'melee attack backhand', kind='slash', frames=[6,14,20,22,26,31,36,37,41,56,71,81], strikes=[5], cancel=9,
                            blade=[-24,-18,-22,-26,-30,-12,72,78,84,112,160,198], weapon_yaw=[180,180,180,180,140,0,0,0,0,0,0,0], point=arms(CARRY,[1,.85,.75,.75,.6,.1,0,0,0,0,.4,1]),
                            bend=dict(Spine=[10,14,18,18,14,4,-8,-10,-10,-4,4,8])),
    # Battering Haymaker: wound up behind the hip, then the whole body behind one level blow.
    'iwakudaki.haymaker': dict(source=GREAT+'slash (2)', kind='spin', frames=[1,9,13,17,17,17,21,25,29,31,33,97,103], strikes=[7], cancel=10, blend=[10],
                               blade=[-26,-12,-6,-4,-4,-4,-4,-2,-8,-10,-10,60,170], weapon_yaw=[180,182,186,188,188,188,150,12,-14,-20,-20,0,0],
                               bend=dict(Spine=[8,6,4,2,2,2,6,14,18,18,18,8,8]), point=arms(CARRY,[1,.4,0,0,0,0,0,0,0,0,0,.6,.95])),
    # Meteor Sunder: off the deck with the hammer over his back, and down with all of it.
    'iwakudaki.meteorSunder': dict(source=GREAT+'jump attack', kind='slash', frames=[13,15,17,21,25,28,30,33,36,37,37,57,61], blend=[10], strikes=[7], cancel=11,
                                   blade=[204,210,196,160,146,144,120,-8,-40,-44,-44,30,170], point=arms(CARRY,[1,.6,.2,0,0,0,0,0,0,0,0,0,.7]),
                                   bend=dict(Spine=[10,14,6,-10,-14,-14,-4,18,30,32,32,14,10])),
    # Shin-Breaker Drag: crouched, the head skimming the deck.
    'iwakudaki.shinBreaker': dict(moves=['cleaver.lowHack'], source=GREAT+'slash (5)', kind='low', frames=[1,5,9,9,17,20,22,33,41], strikes=[4], cancel=6,
                                  blade=[-30,-26,-24,-24,-22,-24,-24,30,150], weapon_yaw=[180,186,190,190,8,-14,-18,0,0], bend=dict(Spine=[0,0,0,0,10,12,12,4,0]),
                                  point=arms(CARRY,[1,.5,0,0,0,0,0,0,.6])),
    # Rising Anvil: the head jammed straight up out of a crouch.
    'iwakudaki.risingAnvil': dict(moves=['cleaver.sweep'],
                                  source=[(0,GREAT+'idle',1),(5,GREAT+'crouching (3)',1),(10,GREAT+'crouching (2)',4),(14,GREAT+'crouching (2)',15),(24,GREAT+'crouching (2)',19)],
                                  kind='slash', frames=[0,3,6,8,12,14,16,18,24], strikes=[4], cancel=7, blade=[200,130,70,48,56,80,84,120,190],
                                  point=dict(RightArm=([-88,-70,-50,-46,24,48,50,0,-88],[.9,.9,.9,.9,1,1,1,.4,.8]), RightForeArm=([-26,10,20,20,50,72,76,40,-26],[.9,.9,.9,.9,1,1,1,.6,.8])),
                                  bend=dict(Spine=[10,14,18,18,2,-8,-8,0,8])),
    # Iron Ram: the haft levelled and the whole head driven straight ahead.
    'iwakudaki.ironRam': dict(moves=['cleaver.charge'], source='Thrust Slash', kind='thrust', frames=[13,16,18,20,31,33,35,70,73], blend=[6], strikes=[4], cancel=6,
                              blade=[-24,-28,-26,-14,0,0,0,40,170], weapon_yaw=[180,174,120,40,0,0,0,0,0], point=arms(CARRY,[1,.8,.6,.3,0,0,.1,.7,1]), bend=dict(Spine=[8,8,10,10,14,14,14,10,10])),
    # Anvil Rebound, straight off the guard.
    'iwakudaki.counterSmash': dict(moves=['cleaver.counterHack'], source=GREAT+'slash', kind='slash', frames=[16,20,23,25,28,33,37], strikes=[1], cancel=4,
                                   blade=[108,-6,-40,-44,-40,60,180], bend=dict(Spine=[-8,14,22,24,22,10,8]), point=arms(CARRY,[0,0,0,0,0,0,.8])),
    # The jabs of the hammer: a short chop, and a rip back through.
    'cleaver.hack': dict(moves=['cleaver.stepHack'], source=GREAT+'slash (4)', kind='slash', frames=[29,33,37,41,45,47,51,53], strikes=[3], cancel=5,
                         blade=[196,166,150,4,-34,-36,60,180], bend=dict(Spine=[4,-4,-6,14,20,20,10,8]), point=arms(CARRY,[.9,0,0,0,0,0,0,.8])),
    'cleaver.hack2': dict(source=GREAT+'slash (3)', kind='slash', frames=[1,3,5,11,17,19,33,45], blend=[5,6], strikes=[3], cancel=5,
                          blade=[-154,-160,-156,-18,14,22,110,190], bend=dict(Spine=[10,12,12,8,4,2,4,8]),
                          point=dict(RightArm=([-88,-88,-88,-4,6,14,0,-88],[.9,.6,.4,.7,.95,.95,.5,.8]), RightForeArm=([-26,-26,-26,-8,8,18,0,-26],[.9,.6,.4,.7,.95,.95,.5,.8]))),
    'cleaver.pommel': dict(source=GREAT+'attack', kind='palm', frames=[1,5,9,9,17,18,21,27,35], strikes=[4], cancel=6, limb=('LeftHand',.6),
                           blade=[206,212,214,214,206,206,204,205,206], point=arms(CARRY,[1,.4,0,0,0,0,0,.5,1])),
    'cleaver.kick': approved('FrontKick',[204,200,196,196,198,202,206],CARRY,moves=['cleaver.pushKick'],hands=one_hand(7)),
    'cleaver.lowKick': approved('Sweep',[200,190,184,182,182,188,196,204],CARRY,hands=one_hand(8)),
    'cleaver.airKick': approved('DropKick',[196,190,186,188,190,190,192,200,206],hands=one_hand(9)),
    'cleaver.airChop': dict(source=GREAT+'jump attack', kind='slash', frames=[17,23,29,33,35,37,45,57], strikes=[3], cancel=5,
                            blade=[190,166,150,-6,-34,-38,0,60]),
    'cleaver.airPlunge': dict(source=AXE+'melee run jump attack', kind='slash', frames=[40,46,49,52,55,56,61,70,85,97], strikes=[3], cancel=6,
                              blade=[180,160,140,-28,-50,-50,-48,-30,40,170]),
}

CHARACTER = dict(BASE, id='KageIwakudaki', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-iwakudaki-render',
                 dest='KageIwakudaki', manifest='kage_iwakudaki_anims.json', dress=('characters.kage_iwakudaki_parts','Iwakudaki'),
                 weapon=dict(model='iwakudaki', hilt=(20,0), tip=(49.5,0), hold=(-20,-7)))
