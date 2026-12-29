"""Akari, the Memory Blade, Act II's boss: a black silhouette with white eyes in a crimson rim, straight dark-wine bangs and a high ponytail with a sakura blossom
at its tie, a fitted sumi bodice, one gold-edged pauldron, a crimson obi with a gold bow, a pleated wine skirt, heeled boots, and two Crimson Blossom war fans.

The design is the owner's painting, output/akari/sprite-study/Akari-Crimson-Blossom.png. It faces left and every sprite here faces right, and the game flips the sprite
when she turns: so she is modelled as the painting's mirror image. What the painting has on its near side (the pauldron, the hair blossom and its tassel, the folded
fan, the blossoms on the skirt) is on her RIGHT side here, and the open fan is in her LEFT hand, the one ahead of her.

Each part of her is a file of its own, and akari_parts.py puts them together:
  akari_kit.py    the blossom they share        akari_head.py   face, eyes, bangs, ponytail, ornaments
  akari_body.py   bodice, pauldron, arms, legs, boots        akari_skirt.py  obi, bow, tassels, skirt
  akari_fans.py   both war fans                 akari_aura.py   her aura, drawn as sprites of its own (it needs no Blender)

Clip fields of her own, one value or one per exposure (see also moves.py):
  open  off_open    how far the rear (right) and the front (left) fan are open, 0 folded to 1 spread
  roll  off_roll    degrees a fan is turned about its own handle: 0 shows its whole face, 90 its edge
  wind              how hard it blows from ahead of her: 'calm', 'gust', 'gale' or a number
  phase             1 (the default), 2 (crimson) or 3 (demon): PHASES repaints her accents
"""
from characters import breath
from stance import KAGE

# ---- sizes everything leans on ---------------------------------------------------------------------------------------
BODY_SCALE = 1.40       # Akari.BodyScale in the game
LEGS = 1.19             # how much longer her thighs are drawn than the rig's (render.py)
# A fan, mm. +X runs from the middle of her fist along its middle. The jewel it turns on is at FAN_PIVOT, and the rest is measured from the jewel.
FAN_PIVOT, FAN_RIM, FAN_POINT, FAN_SPREAD = 3.2, 15.4, 17.6, 150.       # rivet, edge of the leaf, tips of the spikes, degrees it opens

# From the painting (sRGB).
PAINT = dict(
    seam=(8,4,7), face=(14,9,13), rose=(118,24,58), white=(255,255,255), lash=(226,34,96),
    hair=(34,13,22), hairwine=(112,17,52), hairlit=(150,26,68), hairdark=(18,8,13),
    sumi=(62,33,52), sumilit=(98,58,84), sumidark=(26,14,21), silk=(64,34,54), silkdark=(27,14,22), leg=(54,29,45), legdark=(22,12,18), boot=(54,28,43), bootlit=(96,56,82), sole=(20,11,16),
    wine=(100,18,48), winelit=(128,22,60), winedark=(66,14,38), crimson=(190,20,74), crimsonlit=(222,34,92), pink=(242,46,110), lining=(44,10,26),
    gold=(246,198,116), goldlit=(255,220,150), golddark=(186,126,66),
    sakura=(252,104,166), sakuralit=(255,164,204), sakuradeep=(206,34,104), pollen=(255,220,150),
    bone=(240,222,204), boneshade=(196,162,154), jewel=(255,60,128), jewellit=(255,206,226),
    glove=(42,23,34), glovelit=(92,54,78), knuckle=(116,74,100))

# What changes with her phase. Nothing else does: the drawing is the same.
PHASES = {
    2: dict(lash=(255,44,84), hairwine=(150,16,50), hairlit=(204,28,70), wine=(124,14,44), winelit=(158,20,56), crimson=(216,18,60), crimsonlit=(246,40,80), pink=(255,58,104),
            sakura=(255,84,138), jewel=(255,40,84)),
    3: dict(white=(255,238,240), lash=(255,24,40), hairwine=(168,10,30), hairlit=(232,24,44), sumi=(48,20,32), silk=(52,20,32), wine=(98,8,24), winelit=(134,12,34), winedark=(52,6,18),
            crimson=(206,12,36), crimsonlit=(250,34,52), pink=(255,44,62), sakura=(255,72,96), sakuradeep=(150,8,30), gold=(255,186,92), jewel=(255,30,44)),
}

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
# Kage's stance at her own height (moves_body.py): the same take, hips and chest open to us, feet wide, weight low. The rear hand is low by the hip as his sword hand
# is, with the fan folded in it. The front one, which hangs in his, is raised and holds the open fan before her cheek.
IDLE = dict(source=SHIELD+'idle', frames=breath(1,13), loop=True, pendulum=True, calm=.5, fps=12, cancel=0, wind=.03,
            stand=dict(front=23, back=23, reach=.985, flat=True), bend=dict(Spine=-6),
            point=dict(RightArm=(-130,.92), RightForeArm=(-74,.95), LeftShoulder=(-34,.6), LeftArm=(-62,.95), LeftForeArm=(16,.95)))
DANCER = dict(IDLE, stand=dict(front=24, back=22, reach=.985, flat=True), bend=dict(Spine=-9),
              point=dict(RightArm=(-148,.94), RightForeArm=(-158,.94), LeftShoulder=(-20,.6), LeftArm=(-34,.95), LeftForeArm=(26,.95)),
              blade=[196]*32, open=1., roll=0, off_blade=[72]*32, off_open=1., off_roll=0)
CLIPS = {
    # The Silent Assassin: one fan open, one folded.
    'Idle': dict(IDLE, blade=[215]*32, open=0., roll=0, off_blade=[82]*32, off_open=1., off_roll=0),
    # The Crimson Petal, and the Demon of Petals: a dancer with both fans open, one long line from the front hand, high, to the rear one stretched out behind her.
    'Idle@crimson': dict(DANCER, phase=2, wind=.18),
    'Idle@demon': dict(DANCER, phase=3, wind=.32),
}

# ---- pictures for the design proof (akari_proof.py). They are not moves and are never exported ------------------------------
_one = lambda clip, **more: {**clip, 'frames':[1,1], **{k:v[:2] for k,v in clip.items() if k in ('blade','off_blade')}, **more}
# Upright and at rest, turned about herself as a whole.
_stand = dict(source='akari:Female Standing Pose', frames=[1,1], loop=True, stand=dict(front=4, back=4, reach=.999, flat=True), pendulum=True, calm=0., fps=12, cancel=0, wind=0., stance_yaw=0, chest_yaw=0, head_yaw=0, swing=False,
              blade=[-80]*2, open=0., off_blade=[-80]*2, off_open=0.)
POSES = {
    'Look': _one(CLIPS['Idle']), 'Look@crimson': _one(CLIPS['Idle@crimson']), 'Look@demon': _one(CLIPS['Idle@demon']),
    'TurnFront': dict(_stand, yaw=-90), 'TurnThree': dict(_stand, yaw=-45), 'TurnSide': dict(_stand, yaw=0), 'TurnBack': dict(_stand, yaw=90),
    'TestWalk': dict(source='akari:Female Walk', frames=[1,5.5,10,14.5,19,23.5,28,32.5], period=36, loop=True, fps=12, cancel=0, wind=.12, stance_yaw=3, chest_yaw=18, head_yaw=3, swing=True,
                     blade=[214]*8, open=0., off_blade=[60]*8, off_open=1.),
    'TestKick': dict(source='Capoeira/martelo 2', frames=[4,10,14,17,20,24,30,38], fps=15, cancel=8, wind=.12,
                     blade=[214]*8, open=0., off_blade=[60]*8, off_open=1.),
    'TestSpin': dict(source='Capoeira/armada', frames=[8,14,19,23,26,29,33,40], fps=15, cancel=8, centre='still', wind=.12,
                     blade=[200]*8, open=1., off_blade=[20]*8, off_open=1.),
}
CLIPS.update(POSES)

CHARACTER = dict(
    id='Akari',
    size=1.07*BODY_SCALE,   # against Kage, who is 1.07: 1.498
    canvas=1.7,             # the ponytail and a fan held out
    rate=45,
    anchors=True,           # points for effects in every drawing: eyes, hands, jewels of the fans
    stance={**KAGE,**{name:None for name in ()}},
    out='akari-render',
    dest='Roster/Akari',
    manifest='akari_anims.json',
    clips=CLIPS,
    dress=('characters.akari_parts','AkariCostume'),
    weapon=dict(model='rear_fan', hilt=(FAN_PIVOT,0), tip=(FAN_PIVOT+FAN_POINT,0)),
    offhand=dict(model='front_fan', hilt=(FAN_PIVOT,0), tip=(FAN_PIVOT+FAN_POINT,0)),
    portrait=(.06,-.001,.002),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.35,-1.15), hair='hair'),
    limbs=dict(boot='boot', thigh=3.5, shin=2.2, hand='fist'),
    pads=dict(Hips=6.5, Spine1=5.5, Spine2=6.0, Head=6.8, HeadTop_End=3, RightLeg=3.4, LeftLeg=3.4),
    lying=dict(Spine1=6.0, Spine2=6.6, Head=8.2, HeadTop_End=9.3),
)
