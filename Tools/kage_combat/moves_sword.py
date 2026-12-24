"""Katana attacks.

A repeated source frame renders once, so it keeps one blade angle. Angles run
as one swing: wound back, snapped forward, carried through, then near Idle (40).
"""
from characters.kage_finishers import join, pose

AXE = 'Pro Melee Axe Pack/standing melee '
GREAT = 'Great Sword Pack/great sword '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
SHEATHE = 'Pro Sword and Shield Pack/sheath sword 1'
SLASH = 'Standing Melee Attack Horizontal'
SLIDE = GREAT+'slide attack'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'

CLIPS = {
    'LightCut1': dict(moves=['iai'], source='Standing Melee Attack Horizontal', kind='slash',
                      frames=[20,20,29,30,30,49,68], blade=[162,162,4,-22,-22,16,40], strikes=[2], cancel=4),
    'LightCut2': dict(moves=['crescent'], source=SHIELD+'slash', kind='slash',
                      frames=[15,15,19,21,21,39,45], blade=[132,132,-24,-40,-40,12,40], strikes=[2], cancel=4),
    'LightCut3': dict(moves=['risingMoon'], source=AXE+'attack backhand', kind='slash',
                      frames=[19,19,33,35,35,67,81], blade=[196,196,22,88,88,58,40], strikes=[2], cancel=4),
    'HeavyOverhead': dict(moves=['cleave','tameCut'], source=AXE+'attack downward', kind='slash',
                          frames=[13,21,21,25,27,27,47,57], blade=[80,154,154,-22,-46,-46,8,40], strikes=[3], cancel=6),
    'Thrust': dict(moves=['counterSlash'], source='Thrust Slash', kind='thrust',
                   frames=[13,19,19,27,31,31,67,73], blade=[5,0,0,0,-3,-3,24,40], strikes=[3], cancel=6),
    # The knee slide uses the lowest skin point, or the knees would sink into the deck.
    'SlideSlash': dict(moves=['shadowStep'], source=GREAT+'slide attack', kind='low',
                       frames=[13,29,29,38,41,41,57,61], blade=[38,196,196,-6,20,20,46,42], strikes=[3], cancel=6,
                       ground=['body','body','body','foot','foot','foot','foot','foot']),
    'AirDiveSlash': dict(moves=['airSlash','airCleave'], source=GREAT+'jump attack', kind='slash',
                         frames=[17,29,29,34,35,35,55,61], blade=[112,170,170,-22,-40,-40,32,42], strikes=[3], cancel=6),
    # Kagetsu's Iai Counter too: from the guard through waki into one lunging level cut.
    'SpinSlashHigh': dict(moves=['mikazuki','kagetsu.iaiCounter'], source=GREAT+'high spin attack', kind='spin',
                          frames=[3,3,15,23,35,37,37,53], blade=[96,96,175,170,6,-22,-22,40], strikes=[4], cancel=7),
    'LowSweepSpin': dict(moves=['lowReap'], source=AXE+'attack 360 low', kind='low',
                         frames=[21,21,25,29,31,31,47,63], blade=[160,160,204,-16,-22,-22,12,40], strikes=[3], cancel=6),
    # Three cuts: down, flat, then rising out of a crouch.
    'SwordFlurry': dict(moves=['crownWheel'], source='Sword Fight One', kind='slash',
                        frames=[133,133,141,157,175,61,127,79,49], blade=[125,125,-22,184,2,194,42,104,30],
                        strikes=[2,4,6], cancel=8),
    # Shizuka's draws. 'saya' wears the scabbard, empty while the blade is out, and carry 'none' puts the sword in it.
    # Nukitsuke: from the hip straight into a level cut, one-handed.
    'Nukitsuke': dict(moves=['shizuka.nukitsuke'], source=[(0,SHEATHE,31),(4,SLASH,29),(8,SLASH,30),(14,SLASH,34)],
                      kind='slash', frames=[0,4,6,8,11,14], blade=[18,4,-8,-8,0,40], strikes=[1], cancel=3, saya=True,
                      # The free hand stays down at the scabbard, holding it back.
                      bend=dict(RightArm=[0,-16,-16,-16,-8,0]),
                      point=dict(LeftArm=([0,-112,-112,-112,-112,0],[0,1,1,1,.7,0]),
                                 LeftForeArm=([0,-35,-35,-35,-35,0],[0,1,1,1,.7,0])),
                      carry=['none','hand','hand','hand','hand','hand'], stand=dict(front=24, back=24, reach=.93)),
    # Kiriage: both hands, from the knee past the head. The blade rises close to the body: the move's reach is short.
    'Kiriage': dict(moves=['shizuka.kiriage'], source='Pro Magic Pack/Standing 2H Cast Spell 01', kind='slash',
                    frames=[33,39,42,45,43,37], blade=[-30,73,98,112,104,60], strikes=[1], cancel=4,
                    # The arms go up beside the head, not across the face.
                    bend=dict(RightArm=[0,0,-22,-26,-22,0], LeftArm=[0,0,-22,-26,-22,0])),
    # Tsuki: the point driven through, drawn back and driven through again.
    'Tsuki': dict(moves=['shizuka.tsuki'], source='Thrust Slash', kind='thrust',
                  frames=[19,27,29,21,26,28,31,67], blade=[0,0,-1,0,0,-1,-3,24], strikes=[1,4], cancel=6, blend=[6]),
    # Noto: a wide draw, the flick, the blade sliding home, stillness. The Iai Counter is the same cut and sheathes too.
    'Noto': dict(moves=['shizuka.noto','shizuka.iaiCounter'],
                 source=[(0,SHEATHE,31),(4,SLASH,29),(6,SLASH,30),(8,SLASH,32),(10,SHEATHE,1),(12,SHEATHE,17),(14,SHEATHE,31),(22,SHEATHE,31)],
                 kind='slash', frames=[0,2,4,6,8,10,12,14,16,18,20,22], blade=[18,30,4,-10,-22,-38,-146,-146,-146,-146,-146,40],
                 # The flick down and away, then the hand brought to the mouth of the scabbard along its line.
                 bend=dict(RightArm=[0,0,-16,-16,0,0,0,0,0,0,0,0]),
                 point=dict(LeftArm=([0,0,-112,-112,-112,-112,-112,0,0,0,0,0],[0,0,1,1,1,.8,.5,0,0,0,0,0]),
                            LeftForeArm=([0,0,-35,-35,-35,-35,-35,0,0,0,0,0],[0,0,1,1,1,.8,.5,0,0,0,0,0]),
                            RightArm=([0,0,0,0,-42,-45,-72,0,0,0,0,0],[0,0,0,0,.8,1,1,0,0,0,0,0]),
                            RightForeArm=([0,0,0,0,-20,-28,24,0,0,0,0,0],[0,0,0,0,.8,1,1,0,0,0,0,0])),
                 strikes=[2], cancel=11, saya=True, stand=dict(front=24, back=24, reach=.93),
                 carry=['none','hand','hand','hand','hand','hand','hand','none','none','none','none','hand']),
    # The head follows the source, so it bows while gathering and lifts on the burst.
    'PowerUp': dict(source=GREAT+'power up', kind='none', head='free',
                    frames=[1,17,33,33,65,65,85,85], blade=[45,-24,-12,-12,70,70,94,94], cancel=7, fps=12),
}

# ---- Kage's own cuts with a katana (KageArts.cs, 2026-12-24). Angles below -180 have gone right round past his back: a wheel turns one way. ----
COMBO = AXE+'combo attack ver. '
CLIPS.update({
    # Two strides and two cuts: up out of the run (7.5), the sword carried over his shoulder, and down through the foe from the far side (24).
    'SwallowRun': dict(moves=['kage.swallowRun'], source=SHIELD+'attack (3)', kind='slash', frames=[2,5,7.5,8.6,9.4,13.5,18,21,24,25,25.8,33,41,51],
                       blade=[-140,-118,-8,20,36,120,150,112,6,-18,-28,-14,16,42], strikes=[2,8], cancel=11),
    # A leap with the blade carried once right round him, down onto one knee with it (40.6).
    'LeapingWheel': dict(moves=['kage.leapingWheel'], source=SHIELD+'slash (4)', kind='slash', frames=[12,17.5,20,23,26,30,34,37,40.6,42,43.4,50,57,66],
                         blade=[20,-48,-150,-205,-228,-240,-246,-262,-334,-370,-358,-351,-346,-324], strikes=[8], cancel=12,
                         ground=['foot','foot','foot']+['body']*5+['foot']*6),
    # One level cut across and the same line back up through him (30 and 47.5), his feet planted.
    'CrossCut': dict(moves=['kage.crossCut'], source=COMBO+'3', kind='slash', frames=[16,20,24,29.5,30.6,31.4,42,47,48.4,49.4,56,67,78],
                     bend=dict(RightArm=[0]*6+[-16]+[0]*6),      # over the deck as the point goes round under his hand
                     blade=[140,158,150,8,-18,-34,-150,-24,8,28,74,54,40], strikes=[3,7], cancel=10),
    # Deep down over the front knee with the point ahead of one long arm.
    'DeepLunge': dict(moves=['kage.deepLunge'], source=SHIELD+'slash (5)', kind='thrust', frames=[1,6,10,10,18.4,19,19,30,36,41],
                      blade=[36,14,2,2,0,-3,-3,14,30,40], strikes=[4], cancel=7, blend=[3,6]),
    # Three cuts and a turn between them: up (22), level across as he steps through (57.5), and up again backhanded (86).
    'StormWheel': dict(moves=['kage.stormWheel'], source=COMBO+'1', kind='slash', frames=[14,18,22,23.8,25.2,36,46,53,57.5,59.4,60.4,70,82,86,87.4,88.6,96,108,120],
                       blade=[-60,-46,8,34,52,124,164,170,8,-12,-24,-160,-150,-22,12,38,106,66,40], strikes=[2,8,13], cancel=16),
    # A stride, a leap, and both hands bring it down in the deck in front of him (51).
    'FallingStar': dict(moves=['kage.fallingStar'], source='Standing Melee Run Jump Attack', kind='slash', frames=[12,18,24,28,33,39,44,48,51,52.8,56,64,74,84,94],
                        blade=[-140,-152,-168,-200,-214,-220,-226,-250,-330,-374,-376,-374,-366,-338,-322], strikes=[8], cancel=13,
                        ground=['foot','foot','foot','foot']+['body']*4+['foot']*7),
})


def iai_finish():
    """The katana's finisher on a sub-boss (FinisherBladeCut, Finishers.cs): 77 exposures, 5.1 seconds.

    The owner's four takes (2026-12-24), with the sword in its scabbard: Quad Punch's four fists (3, 6, 9, 12), the Meia Lua de Compasso, a hand to the
    deck and his right heel round through its head (22), the Chapa Giratoria, a turn into a side kick that shoves it off (33), and he steps in after it
    into the Meia Lua the other way, his left heel (44). He comes out of that one low, his thumb on the guard, and waits. Then one draw, straight through
    the foe (54), and he stands behind it with his back to it. The blade is flicked clean and put away, and as it clicks home (69) the foe goes over.
    """
    QUAD, MEIA, CHAPA, BACK = ('Finishers/'+n for n in ('Quad Punch','Meia Lua De Compasso','Chapa Giratoria 2','Meia Lua De Compasso Back'))
    away = dict(carry='none', blade=-146, saya=True)         # the sword sheathed at his hip, both hands free
    free = {k:v for k,v in away.items() if k!='saya'}
    clip = join(
        pose(QUAD, [17,24,27,30, 32,37,42, 44,50,56, 58,66,71, 73,78], **free),
        pose(MEIA, [46,50,54,58,62,66,70, 73,76,79,82], **free),
        pose(CHAPA, [76,81,87,92,97,101,104, 106,108,111,115], **free),
        pose(BACK, [66,70,74,78,82,86,90, 97,100,104,108,113,118], **free),
        # low, his hand on the hilt; the long breath before the draw
        pose(CROUCH, [3,1.6,1.2,1], point=dict(RightArm=(-62,.95),RightForeArm=(-28,.95),LeftArm=(-122,.95),LeftForeArm=(-20,.95)), bend=dict(Spine=[18,24,26,28]), **free),
        # the draw: on his knees straight through it, the blade level behind the cut, and on until the slide is spent
        pose(SLIDE, [36.5,38.5,39.5,40.5,41,41.5,42,43], blade=[14,-4,-8,-10,-11,-12,-12,-16], carry='hand', ground='body', point=dict(LeftArm=(-130,.9),LeftForeArm=(-150,.9))),
        # the flick down and away, the back of the blade to the mouth of the scabbard, home
        pose(SHEATHE, [4,11], blade=[-46,-120], carry='hand', point=dict(LeftArm=(-112,.8),LeftForeArm=(-35,.8),RightArm=([-42,-45],.9),RightForeArm=([-20,-26],.9))),
        pose(SHEATHE, [17,22,26,29,31], blade=[-146]*5, carry=['hand','hand','hand','hand','none'],
             point=dict(LeftArm=([-112,-112,-100,-90,-90],[.5,.3,.1,0,0]),RightArm=([-72,-60,-50,-50,-50],[.8,.5,.2,0,0]),RightForeArm=([24,24,24,24,24],[.8,.5,.2,0,0]))),
        pose(SHEATHE, [31,31.2,31.3,31.4,31.5,31.6], **free),
        pose(SHEATHE, [31.7,31], blade=[-146,42], carry=['none','hand']),
        kind='slash', strikes=[3,6,9,12,22,33,44,54], cancel=76, centre='still', saya=True, canvas=1.3,
        stand=None)
    limbs = [None]*len(clip['frames'])
    for hand, at in (('LeftHand',range(0,5)),('RightHand',range(5,8)),('LeftHand',range(8,11)),('RightHand',range(11,15))):
        for k in at:
            limbs[k] = (hand,.27)
    for foot, at in (('RightFoot',range(15,37)),('LeftFoot',range(37,50))):
        for k in at:
            limbs[k] = (foot,.84)
    clip['limbs'] = limbs
    del clip['stand']
    return clip


CLIPS['FinisherBladeCut'] = iai_finish()
