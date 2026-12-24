"""Order Ironclad, Act I mini-boss: a black-lacquered samurai under ox horns with a two-handed war hammer.

Everything he wears comes from the catalogue in parts.py, modelled from the owner's picture.
The picture cuts his weapon off, so the hammer is our own design (the owner left it to us).
"""

from characters import level

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/standing melee '
# The packs have no launch and no get-up, so those are cut together from these.
BACKWARD = 'Pro Magic Pack/Standing React Death Backward'
FALLEN = 'Great Sword Pack/two handed sword death'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'

# Sampled from the picture (sRGB).
PAINT = dict(
    seam=(4,3,4), black=(6,5,7), dark=(15,14,19), lacquer=(28,26,35), lit=(62,59,75), cloth=(33,30,42),
    edge=(121,118,144), edgelit=(172,174,203), crimson=(190,36,50), rose=(232,86,92), wine=(104,18,30),
    sole=(74,64,80), guard=(84,77,92), grip=(24,22,29),
    steel=(122,111,127), steellit=(163,156,172), steeldark=(83,75,89), redline=(240,52,60), white=(255,255,255))

# Heavy timing: a fast draw back, a held telegraph, the blow, then a held follow-through. strikes/15 s and the
# length keep to the first hit and total of his moves (OrderIronclad.cs, OrderIroncladMoves.cs), which leaves a windup
# of .47, .47, .27, .2, .2 and .27 s.
FALL = [1,4,7,10,13,19,25,31,37,43,46,49,52,55,58,61]
CLIPS = {
    'Idle': dict(source=GREAT+'idle', frames=[1,9,17,25,33,41,49,57], blade=[29,29,30,31,31,31,30,29],
                 loop=True, fps=12, cancel=0, bend=dict(Spine=-12), weapon_yaw=16, stand=dict(front=19, back=18, reach=.93)),
    # Source 1..41 is one cycle of two steps.
    'Walk': dict(source=GREAT+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31,34,38,41],
                 blade=[29,29,30,31,32,33,34,35,36,37,38,37,35,32], loop=True, fps=12, cancel=0, bend=dict(Spine=-12), weapon_yaw=16),
    # Leaning into it with the hammer on his shoulder. 'run' itself backs away; its sibling runs forward.
    'Run': dict(source=GREAT+'run (2)', frames=[1,3,5,7,9,11,13,16,18], blade=[158,160,162,160,158,156,158,160,159],
                loop=True, cancel=0, weapon_yaw=-16),
    # Heavy overhead. Raised behind the horns, held, then buried in the deck.
    'ironclad.sunder': dict(moves=['ironclad.overhead'], canvas=1.25,      # the hammer goes out level over his head on the way down
                          source=AXE+'attack downward', kind='slash',
                          frames=[8,15,17,17,17,18,21,26,27,28,28,28,34,43,52],
                          blade=[108,146,154,154,154,158,133,-38,-46,-52,-52,-52,-36,0,28], strikes=[7], cancel=12),
    # Wide swing. Low and trailing behind him, held, then over the shoulder and through.
    'cleaver.slam': dict(moves=['ironclad.swing'], source=GREAT+'slash',
                       weapon_yaw=[43,32,-22,-22,-22,-35,-28,-12,-29,-45,-58,-58,-58,-38,10], kind='slash',
                       frames=[6,8,10,10,10,11,19,20,22,24,25,25,25,29,34],
                       blade=[37,140,208,208,208,212,70,10,-30,-45,-45,-45,-45,-26,20], strikes=[7], cancel=12),
    # Spinning sweep. Coiled away from Kage, then one full turn with the hammer level.
    'cleaver.charge': dict(moves=['ironclad.spin'], canvas=1.25, source=AXE+'attack 360 high', kind='spin',
                         frames=[9,14,20,26,30,32,35,38,41,44,47,55,65],
                         bend=dict(RightArm=[-32,0,0,0,0,0,0,0,0,0,0,0,0]),
                         head_yaw=[2,87,182,257,347,358,362,362,362,362,362,362,362],
                         # one way round, from behind him to in front and on until it is home again
                         weapon_yaw=[16,150,214,256,345,372,444,516,546,565,600,680,736],
                         blade=[34,8,2,0,2,0,-6,0,-6,-6,14,34,32], strikes=[4], cancel=10),
    # A boot to the chest, with the hammer hauled back for balance.
    'cleaver.kick': dict(moves=['ironclad.kick'], source=GREAT+'kick', stance_yaw=[46,46,42,39,37,40,44,50], kind='kick',
                         frames=[15,15,17,19,20,23,31,41],
                         blade=[128,128,128,126,124,112,62,40], strikes=[3], cancel=7,
                         limb=('RightFoot',.8)),
    # Quick opener. The hammer is drawn in to his chest, then its head is rammed straight ahead.
    'ironclad.ram': dict(source='Thrust Slash', kind='thrust', frames=[13,19,19,31,31,31,45,67,73], blend=[6],     # past the source's next windup
                        
                         blade=[24,14,12,4,0,0,8,20,28], strikes=[3], cancel=6),
    # Against a jump. Low behind him, then up through the air in front to straight overhead.
    'ironclad.rise': level(29,dict(canvas=1.25, source=AXE+'attack backhand', kind='slash', frames=[12,19,19,20,33,35,35,35,33,32,81],
                           blade=[10,206,206,208,40,86,86,86,40,38,32], strikes=[4], cancel=9)),
    # Drops behind the hammer head. The game holds the last exposure.
    'Block': dict(moves=['ironclad.wall'], source=GREAT+'blocking', frames=[1,4,7,10,12,14,15,16], blade=[36,45,51,55,57,58.5,59.5,60], cancel=0, weapon_yaw=8,
                       point=dict(RightArm=(-53,.4),RightForeArm=(5,.6)),
                       stand=dict(front=17, back=17, reach=.93, flat=True), bend=dict(Spine=[-10,-9,-8,-7,-6,-5,-4.5,-4])),
    'HitRecoil': dict(source=GREAT+'impact', frames=[1,4,7,10,12,12,15,19,23], blade=[34,42,50,54,54,54,48,42,38], cancel=6, settle=True, stance_yaw=55, chest_yaw=50,
                      stand=dict(front=12, back=19, reach=.92), bend=dict(Spine=[-6,-20,-26,-22,-16,-16,-10,-4,0])),
    # Folds over the wound, then goes down on his back with the hammer beside him.
    'Death': dict(source=FALLEN, frames=FALL, head='free', dies=49,
                  blade=[34,22,-2,-14,-20,-18,-16,-6,20,80,130,158,170,172,172,172],
                  heel_drop=[0,0,0,0,0,0,0,0,3,17,19,18,18,17,17,17]),
    # Knocked off his feet: thrown back, then over in the air. It ends on the pose Death holds as he tips over (49),
    # because the game goes on from there when he lands.
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,FALLEN,49)], frames=[0,2,5,8,12,16,19,22],
                     head='free', ground='body', stance_yaw=[48,45,40,34,26,16,6,-6], bend=dict(Hips=[-6,-14,-30,-46,-58,-40,-16,0]),
                     heel_drop=[0,0,0,0,0,6,12,18],
                     blade=[12,-4,18,58,98,130,150,164], weapon_yaw=[20,30,26,14,0,0,0,0]),
    # Up from the last picture of Death: he sits up, gets a knee under him and rises into his stance with the hammer on his shoulder.
    'GetUp': dict(source=[(0,FALLEN,61),(16,FALLEN,40),(22,CROUCH,1),(38,CROUCH,17)], frames=[0,3,7,11,16,19,22,26,30,34,38],
                  head='free', ground=['foot']*3+['body']*6+['foot']*2, heel_drop=[17,17,18,19,10,3,0,0,0,0,0], settle=True,
                  blade=[172,172,168,152,134,134,142,146,138,104,58], weapon_yaw=[0,0,0,-6,-12,-16,-16,-16,-16,-10,4]),
}

# One of Kage's knockout finishers lands (Finishers.cs): the head snaps back, the knees go and he drops onto his back, as the sub-bosses do. The roll over
# the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(canvas=1.25, source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                              ground=['foot']*7+['body']*7, blend=[10],
                              blade=[34,46,56,50,40,30,22,18,30,70,120,158,170,172], heel_drop=[0]*8+[4,10,16,18,18,17])

CHARACTER = dict(
    id='OrderIronclad',
    size=1.07*1.18,     # against Kage, who is 1.07
    game='order_ironclad',
    out='ironclad-render',
    dest='Roster/OrderIronclad',
    manifest='order_ironclad_anims.json',
    clips=CLIPS,
    dress=('wardrobe','ArmorCostume'),
    weapon=dict(model='hammer', hilt=(10.34,0), tip=(37.14,0)),
    portrait=(.06,-.002,.004),
    front=.56,
    paint=PAINT,
    head=dict(helmet='kabuto', crest='crest', offset=(0,-1,-.9)),
    throat=True,
    trunk=dict(rows=5, lace=16, waist=(9.5,9), chest=(12,10)),
    pads=dict(Hips=14, RightLeg=6.6, LeftLeg=6.6),     # the skirt of plates stands out behind him when he lies back
    limbs=dict(boot='boot', thigh=6.5, shin=5.3, sleeve=4.9, forearm=4.4),
    sode=dict(radius=7.45, length=12.5, rows=3, lace=5),
    tassets=dict(count=7, length=14.6, rows=3, lace=4),
    belt=dict(width=1.55, drop=12.6, knot=-1.14),
)
