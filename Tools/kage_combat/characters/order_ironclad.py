"""Order Ironclad, Act I mini-boss: a black-lacquered samurai under ox horns with a two-handed war hammer.

Everything he wears comes from the catalogue in parts.py, modelled from the owner's picture.
The picture cuts his weapon off, so the hammer is our own design (the owner left it to us).
"""

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/standing melee '

# Sampled from the picture (sRGB).
PAINT = dict(
    seam=(4,3,4), black=(6,5,7), dark=(15,14,19), lacquer=(28,26,35), lit=(62,59,75), cloth=(33,30,42),
    edge=(121,118,144), edgelit=(172,174,203), crimson=(190,36,50), rose=(232,86,92), wine=(104,18,30),
    sole=(74,64,80), guard=(84,77,92), grip=(24,22,29),
    steel=(122,111,127), steellit=(163,156,172), steeldark=(83,75,89), redline=(240,52,60), white=(255,255,255))

# Heavy timing: a fast draw back, a held telegraph, the blow, then a held follow-through. strikes/15 s and the
# length keep to the MoveDefs' first hit and total (OrderIronclad.cs, CleaverMoves.cs), which leaves a windup
# of .47, .47, .27 and .2 s.
FALL = [1,4,7,10,13,19,25,31,37,43,46,49,52,55,58,61]
CLIPS = {
    'Idle': dict(source=GREAT+'idle', frames=[1,9,17,25,33,41,49,57], blade=[29,29,30,31,31,31,30,29],
                 loop=True, fps=12, cancel=0, bend=dict(Spine=-12), head_yaw=35, weapon_yaw=16, stand=dict(front=19, back=18, reach=.93)),
    # Source 1..41 is one cycle of two steps.
    'Walk': dict(source=GREAT+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31,34,38,41],
                 blade=[29,29,30,31,32,33,34,35,36,37,38,37,35,32], loop=True, fps=12, cancel=0, bend=dict(Spine=-12), head_yaw=35, weapon_yaw=16),
    # Leaning into it with the hammer on his shoulder. 'run' itself backs away; its sibling runs forward.
    'Run': dict(source=GREAT+'run (2)', frames=[1,3,5,7,9,11,13,16,18], blade=[158,160,162,160,158,156,158,160,159],
                loop=True, cancel=0, weapon_yaw=-16, head_yaw=35),
    # Heavy overhead. Raised behind the horns, held, then buried in the deck.
    'ironclad.sunder': dict(moves=['cleaver.overhead','cleaver.hew','cleaver.hack','cleaver.stepHack','cleaver.airChop','cleaver.airPlunge'],
                          source=AXE+'attack downward', head_yaw=[35,34,32,32,32,30,25,23,21,20,20,20,18,22,27], kind='slash',
                          frames=[8,15,17,17,17,18,21,26,27,28,28,28,34,43,52],
                          blade=[108,146,154,154,154,158,133,-38,-46,-52,-52,-52,-36,0,28], strikes=[7], cancel=12),
    # Wide swing. Low and trailing behind him, held, then over the shoulder and through.
    'cleaver.slam': dict(moves=['cleaver.sweep','cleaver.lowHack','cleaver.pommel'], source=GREAT+'slash', head_yaw=[28,33,39,39,39,41,36,32,25,20,17,17,17,23,30],
                       weapon_yaw=[43,32,-22,-22,-22,-35,-28,-12,-29,-45,-58,-58,-58,-38,10], kind='slash',
                       frames=[6,8,10,10,10,11,19,20,22,24,25,25,25,29,34],
                       blade=[37,140,208,208,208,212,70,10,-30,-45,-45,-45,-45,-26,20], strikes=[7], cancel=12),
    # Spinning sweep. Coiled away from Kage, then one full turn with the hammer level.
    'cleaver.charge': dict(moves=['cleaver.hack2','cleaver.counterHack'], source=AXE+'attack 360 high', kind='spin',
                         frames=[9,14,20,26,30,32,35,38,41,44,47,55,65],
                         bend=dict(RightArm=[-32,0,0,0,0,0,0,0,0,0,0,0,0]),
                         head_yaw=[35,120,215,290,380,391,395,394,393,392,391,391,390],
                         weapon_yaw=[-32,-12,34,76,-15,12,84,-24,6,25,36,22,8],
                         blade=[156,178,178,180,2,0,-6,180,186,186,160,110,60], strikes=[4], cancel=10),
    # A boot to the chest, with the hammer hauled back for balance.
    'cleaver.kick': dict(moves=['cleaver.pushKick','cleaver.lowKick','cleaver.airKick'], source=GREAT+'kick', stance_yaw=[22,22,28,33,36,40,36,30], kind='kick',
                         frames=[15,15,17,19,20,23,31,41],
                         blade=[128,128,128,126,124,112,62,40], strikes=[3], cancel=7,
                         limb=('RightFoot',.8)),
    # Drops behind the hammer head. The game holds the last exposure.
    'Block': dict(moves=['cleaver.counterGuard'], source=GREAT+'blocking', frames=[1,5,8,11,14,16,16,16], blade=[36,48,55,58,60,60,60,60], cancel=0, stance_yaw=30, weapon_yaw=8, head_yaw=34,
                       point=dict(RightArm=(-53,.4),RightForeArm=(5,.6)),
                       stand=dict(front=17, back=17, reach=.93, flat=True), bend=dict(Spine=[-10,-8,-6,-4,-4,-4,-4,-4])),
    'HitRecoil': dict(source=GREAT+'impact', frames=[1,4,7,10,12,12,15,19,23], blade=[34,42,50,54,54,54,48,42,38], cancel=6, settle=True, stance_yaw=26,
                      stand=dict(front=12, back=19, reach=.92), bend=dict(Spine=[-6,-20,-26,-22,-16,-16,-10,-4,0])),
    # Folds over the wound, then goes down on his back with the hammer beside him.
    'Death': dict(source='Great Sword Pack/two handed sword death', frames=FALL, head='free', dies=49,
                  blade=[34,22,-2,-14,-20,-18,-16,-6,20,80,130,158,170,172,172,172],
                  heel_drop=[0,0,0,0,0,0,0,0,3,17,19,18,18,17,17,17]),
}

CHARACTER = dict(
    id='OrderIronclad',
    size=1.07*1.18,     # against Kage, who is 1.07
    stance_yaw=30,
    rate=24,            # half of Kage's sheets, and close enough to him in motion
    smooth=('Idle','Walk','Run','Death'),       # everything else is stepped, so a blow lands as a pose
    snap=True,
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
    limbs=dict(boot='boot', thigh=6.5, shin=5.3, sleeve=4.9, forearm=4.4),
    sode=dict(radius=7.45, length=12.5, rows=3, lace=5),
    tassets=dict(count=7, length=14.6, rows=3, lace=4),
    belt=dict(width=1.55, drop=12.6, knot=-1.14),
)
