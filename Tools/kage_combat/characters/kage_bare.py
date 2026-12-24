"""Kage with empty hands: the fists, and a katana fight after the sword breaks (SAN-189).

His kicks, palms, throw and roll on the approved sheets already show the katana in its scabbard and both hands free, so this
set borrows them from KageCombat (BORROWS, with the moves each one shows here) and packs only what those lack. The non-attack
clips are the approved ones with no blade: the same sources and poses, the sword left in the saya. Nothing here can draw a
katana in his hand: he has no weapon at all.
"""
from characters.kage import CHARACTER as KAGE
from moves_body import CLIPS as BODY
from moves_unarmed import CLIPS as UNARMED, AXE, CROUCH


def sheathed(key, **more):
    """An approved clip with no blade. Everything else is the same, so an attack starts and ends on the same pose."""
    clip = {k: v for k, v in {**BODY, **UNARMED}[key].items() if k not in ('blade', 'moves')}
    return {**clip, **more}


CLIPS = {
    'Idle': sheathed('Idle'),
    'Run': sheathed('Run'),
    'Walk': sheathed('Walk'),
    'Crouch': sheathed('Crouch'),
    'Jump': sheathed('Jump'),
    # With no blade to hide behind, both fists come up: the near one is aimed up to the chin, the far one stays out ahead.
    'Block': sheathed('Block', moves=['counterStance'],
                      point=dict(RightArm=(-62,.9), RightForeArm=(58,.95), LeftForeArm=(48,.8))),
    'Parry': sheathed('Parry', point=dict(RightArm=(-62,.9), RightForeArm=(58,.95),
                                          LeftForeArm=([0,78,55,40,30,45],[0,1,1,.8,.6,.6]))),
    'HitRecoil': sheathed('HitRecoil'),
    'Death': sheathed('Death'),
    'BackStep': sheathed('BackStep', moves=['backflip']),
    'Launched': sheathed('Launched'),
    'GetUp': sheathed('GetUp'),
    'Kunai': sheathed('Kunai', moves=['kunai']),
    # The near fist drawn back behind him, over the top and down through the foe. Falling Hammer is the end of it, and a
    # katana cut from overhead that the break caught half way goes on as this.
    'Haymaker': dict(moves=['fists.haymaker','fists.fallingHammer','cleave','tameCut','crescent','mikazuki','kagetsu.iaiCounter'],
                     source=AXE+'downward', kind='palm', frames=[13,15,17,19,23,27,29,29,29,39,43,47], strikes=[4], cancel=10,
                     limb=('RightHand',.27),
                     point=dict(RightArm=([0,200,185,150,35,0,-8,-8,-8,-8,0,0],[0,1,1,1,1,1,1,1,1,1,0,0]),
                                RightForeArm=([0,150,120,100,10,-14,-20,-20,-20,-20,0,0],[0,1,1,1,1,1,1,1,1,1,0,0])),
                     bend=dict(Spine=[0,-6,-8,-4,8,18,20,20,18,10,0,0]), settle=True),
    # Crouched, both fists raised and driven into the ground ahead of him.
    'Quake': dict(moves=['fists.quake'], source=[(0,CROUCH,10),(2,CROUCH,5),(4,CROUCH,1),(6,CROUCH,2),(8,CROUCH,3),(10,CROUCH,4),
                                                 (12,CROUCH,5),(14,CROUCH,7),(16,CROUCH,9),(18,CROUCH,11),(20,CROUCH,14),(22,CROUCH,17)],
                  kind='palm', frames=[0,2,4,6,8,10,10,10,16,18,20,22], strikes=[2], cancel=10,
                  limb=[('LeftHand',.27),('RightHand',.27)],
                  point=dict(RightArm=([0,28,-48,-48,-48,-48,-48,-48,0,0,0,0],[0,1,1,1,1,1,1,1,.6,0,0,0]),
                             RightForeArm=([0,78,-52,-52,-52,-52,-52,-52,0,0,0,0],[0,1,1,1,1,1,1,1,.6,0,0,0]),
                             LeftArm=([0,42,-42,-42,-42,-42,-42,-42,0,0,0,0],[0,1,1,1,1,1,1,1,.6,0,0,0]),
                             LeftForeArm=([0,88,-46,-46,-46,-46,-46,-46,0,0,0,0],[0,1,1,1,1,1,1,1,.6,0,0,0])),
                  bend=dict(Spine=[0,-6,46,48,48,48,48,48,18,6,0,0]), settle=True),
    # Both fists clasped overhead and driven down, legs tucked: physics gives the height. It also ends a cut in the air.
    'AirSlam': dict(moves=['fists.airSlam','airSlash','airCleave'], source=AXE+'downward', kind='palm',
                    frames=[13,17,23,25,27,31,39,47], strikes=[2], cancel=6, limb=[('LeftHand',.27),('RightHand',.27)],
                    point=dict(RightArm=([70,95,-59,-63,-63,-63,0,0],[1,1,1,1,1,.6,0,0]),
                               RightForeArm=([110,120,-57,-61,-61,-61,0,0],[1,1,1,1,1,.6,0,0]),
                               LeftArm=([60,85,-50,-55,-55,-55,0,0],[1,1,1,1,1,.6,0,0]),
                               LeftForeArm=([100,110,-46,-51,-51,-51,0,0],[1,1,1,1,1,.6,0,0]),
                               RightUpLeg=([-40,-25,-20,-20,-25,-45,0,0],[.6,1,1,1,1,.7,0,0]),
                               RightLeg=([-105,-120,-125,-125,-120,-105,0,0],[.6,1,1,1,1,.7,0,0]),
                               LeftUpLeg=([-60,-60,-55,-55,-60,-70,0,0],[.6,1,1,1,1,.7,0,0]),
                               LeftLeg=([-100,-125,-130,-130,-120,-100,0,0],[.6,1,1,1,1,.7,0,0])),
                    bend=dict(Spine=[-10,-6,16,20,20,16,6,0])),
    # Arms crossed in front of the chest and held. No blow.
    'IronGuard': dict(moves=['fists.ironGuard'], source=[(0,CROUCH,13),(2,CROUCH,11),(4,CROUCH,10),(6,CROUCH,10),(8,CROUCH,10),(10,CROUCH,10),(12,CROUCH,12),(14,CROUCH,15)],
                      frames=[0,2,4,4,4,4,12,14], cancel=7,
                      point=dict(RightArm=([0,-35,-20,-20,-20,-20,-35,0],[0,1,1,1,1,1,.6,0]),
                                 RightForeArm=([0,35,45,45,45,45,35,0],[0,1,1,1,1,1,.6,0]),
                                 LeftArm=([0,-20,-8,-8,-8,-8,-20,0],[0,1,1,1,1,1,.6,0]),
                                 LeftForeArm=([0,100,128,128,128,128,100,0],[0,1,1,1,1,1,.6,0])),
                      settle=True),
}

# Approved clips of KageCombat that show his hands already, with the moves they show in this set. A move belongs to one clip. The
# katana cuts are here for a swing the break caught half way: the empty hand finishes it.
BORROWS = {
    'HighKick': ['kick1','axe'],
    'FrontKick': ['push'],
    'SpinKick': ['kick2'],
    'DropKick': ['airKick'],
    'PalmStrike1': ['jab','lunge','iai','counterSlash','shadowStep','shizuka.nukitsuke','shizuka.tsuki'],
    'PalmStrike2': ['crossFist','crouchPunch','fists.lowHook','lowReap','crownWheel','shizuka.noto','shizuka.iaiCounter'],
    'ShadowPalmBurst': ['cross','fists.shadowPalm'],
    'Uppercut': ['uppercut','fists.risingPalm','risingMoon','shizuka.kiriage'],
    # his own techniques (KageArts.cs). The cuts are shown here only by a swing the break caught half way
    'QuadFist': ['kage.quadFist','kage.crossCut'],
    'CompassHeel': ['kage.compassHeel'],
    'ReturningHeel': ['kage.returningHeel'],
    'TurningSideKick': ['kage.turningKick'],
    'HookPunch': ['kage.hookPunch','kage.deepLunge'],
    'BearClaw': ['kage.bearClaw','kage.swallowRun','kage.leapingWheel','kage.stormWheel'],
    'RisingKnee': ['kage.risingKnee','kage.fallingStar'],
    'Sweep': ['sweep'],
    'AirPunch': ['airPunch'],
    'GroundPound': ['groundPound'],
    'Throw': ['throw','fists.grapple'],
    'Grab': ['throwWhiff','fists.grappleWhiff'],
    'Roll': ['roll'],
    # The knockout finishers with empty hands. FinisherBladeCut needs the katana, so a sub-boss gets the punch barrage here.
    'FinisherLegCombo': [],
    'FinisherSpinKick': [],
    'FinisherKnockoutBlow': [],
    'FinisherPunchBarrage': [],
}

CHARACTER = dict(KAGE, id='KageBare', weapon=None, clips=CLIPS, borrow=BORROWS, lender='KageCombat',
                 out='kage-bare-render', dest='KageBare', manifest='kage_bare_anims.json')
