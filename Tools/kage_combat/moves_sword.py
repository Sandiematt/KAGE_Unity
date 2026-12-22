"""Katana attacks.

A repeated source frame renders once, so it keeps one blade angle. Angles run
as one swing: wound back, snapped forward, carried through, then near Idle (40).
"""
AXE = 'Pro Melee Axe Pack/standing melee '
GREAT = 'Great Sword Pack/great sword '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '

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
    'SpinSlashHigh': dict(moves=['mikazuki'], source=GREAT+'high spin attack', kind='spin',
                          frames=[3,3,15,23,35,37,37,53], blade=[96,96,175,170,6,-22,-22,40], strikes=[4], cancel=7),
    'LowSweepSpin': dict(moves=['lowReap'], source=AXE+'attack 360 low', kind='low',
                         frames=[21,21,25,29,31,31,47,63], blade=[160,160,204,-16,-22,-22,12,40], strikes=[3], cancel=6),
    # Three cuts: down, flat, then rising out of a crouch.
    'SwordFlurry': dict(moves=['crownWheel'], source='Sword Fight One', kind='slash',
                        frames=[133,133,141,157,175,61,127,79,49], blade=[125,125,-22,184,2,194,42,104,30],
                        strikes=[2,4,6], cancel=8),
    # The head follows the source, so it bows while gathering and lifts on the burst.
    'PowerUp': dict(source=GREAT+'power up', kind='none', head='free',
                    frames=[1,17,33,33,65,65,85,85], blade=[45,-24,-12,-12,70,70,94,94], cancel=7, fps=12),
}
