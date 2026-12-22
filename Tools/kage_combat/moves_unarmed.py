"""Kicks and palm strikes."""
AXE = 'Pro Melee Axe Pack/standing melee attack '
MAGIC = 'Pro Magic Pack/Standing '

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
}
