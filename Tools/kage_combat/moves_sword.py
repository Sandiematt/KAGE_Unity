"""Katana attacks.

A repeated source frame renders once, so it keeps one blade angle. Angles run
as one swing: wound back, snapped forward, carried through, then near Idle (40).
"""
AXE = 'Pro Melee Axe Pack/standing melee '
GREAT = 'Great Sword Pack/great sword '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
SHEATHE = 'Pro Sword and Shield Pack/sheath sword 1'
SLASH = 'Standing Melee Attack Horizontal'
SAMURAI = 'Finishers/Sword_Samurai_mixamo'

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
    # A sub-boss's knockout with the drawn katana: the samurai take's rising cut (119), the cut down (133), the level cut (151), then the
    # blade wound low behind him and brought over in one great cut (187). He holds the follow-through while the foe stands, then
    # flicks the blade and settles. The foe drops after the pause (FinisherDirector). 2.2 seconds.
    'FinisherBladeCut': dict(source=SAMURAI, kind='slash',
                             frames=[103,107,113,117,119,119,123,127,133,133,135,141,147,151,151,155,163,169,175,175,181,185,187,187,
                                     189,191,191,191,193,199,205,209,213],
                             blade=[40,40,160,60,30,30,120,150,10,10,-30,-40,170,0,0,-15,140,170,200,200,190,100,10,10,
                                    -20,-30,-30,-30,-30,120,90,30,40],
                             strikes=[4,8,13,22], cancel=31),
}
