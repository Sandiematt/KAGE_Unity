"""Shiden, the Last Lieutenant, Act I's fourth sub-boss: an upright officer in laced black plates over dark silk, with a
haori that trails behind him, a crest of lightning, and a cross-bladed spear longer than he is tall.

His models and his costume code are in shiden_parts.py. The clip fields slide and hands are Kuroe's (kuroe_parts.py).
"""
from characters import breath

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/standing '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
MAGIC = 'Pro Magic Pack/Standing '
STAB = 'Polearm/Bayonet Stab'
CUT = 'Thrust Slash'
BRACED = GREAT+'blocking (2)'
BACKWARD = MAGIC+'React Death Backward'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'

# From ShidenPartSet and ShidenPalette (sRGB), a step lighter where the ink would swallow them.
PAINT = dict(
    seam=(4,3,5), black=(8,7,11), face=(26,24,32), skin=(46,46,60), white=(240,226,255), lash=(4,3,5),
    dark=(20,19,27), lacquer=(40,40,54), lit=(126,130,152), guard=(66,68,86), sole=(56,54,68),
    iron=(62,65,82), ironlit=(132,137,156), irondark=(34,35,47),
    crimson=(164,112,240), rose=(214,178,255), wine=(94,60,146),
    silver=(196,202,212), silverdark=(126,130,142),
    haori=(66,54,92), haoridark=(44,36,64), lining=(113,79,163), lapel=(92,72,128), lapeldark=(62,46,88),
    cloth=(57,48,76), clothdark=(36,30,50), kosode=(48,40,64), shaft=(84,66,116), shaftlit=(122,100,160),
    steel=(150,156,172), steellit=(204,210,222), edge=(240,242,248))

FALLEN = 'Great Sword Pack/two handed sword death'
DODGE = 'Agile/Standing Dodge Backward'
DUCK = 'Pro Magic Pack/Crouch Walk Forward'
RUN = AXE+'run forward'
STRING2, STRING3, ARC = SHIELD+'attack (2)', SHIELD+'attack (3)', SHIELD+'attack (4)'
COMBO1, COMBO3 = AXE+'melee combo attack ver. 1', AXE+'melee combo attack ver. 3'
REACH = MAGIC+'Block Start'
LEAP = AXE+'melee run jump attack'
ROUND, SHINS = AXE+'melee attack 360 high', AXE+'melee attack 360 low'
UNDER = [(0,STAB,13),(3,STAB,19),(8,RUN,1),(32,RUN,25)]       # the charge: he coils, then runs behind the point
CHARGE = [3,3,3,3,3,3,3,3,5]+[8,8,14,14,20,20,26,26]*4+[8,8,14,14]


def each(frames, table):
    """One value per exposure from {source time: value}, eased between times, so a repeated drawing gets the same one."""
    keys = sorted(table.items())
    def at(f):
        if f<=keys[0][0]: return keys[0][1]
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if f<=b: return u+(v-u)*(f-a)/(b-a)
        return keys[-1][1]
    return [round(at(f),2) for f in frames]


def clip(frames, bend=None, point=None, **fields):
    """A clip whose fields per exposure are written as {source time: value}."""
    spec = dict(frames=frames)
    for name,value in fields.items():
        spec[name] = each(frames,value) if isinstance(value,dict) and name!='stand' else value
    if bend:
        spec['bend'] = {bone:each(frames,v) if isinstance(v,dict) else v for bone,v in bend.items()}
    if point:
        spec['point'] = {bone:tuple(each(frames,v) if isinstance(v,dict) else v for v in aim) for bone,aim in point.items()}
    return spec


CLIPS = {
    # Upright, the spear carried steep in both hands.
    'Idle': dict(source=AXE+'idle', frames=breath(1,28), blade=[46]*32, loop=True, pendulum=True, calm=.22, fps=12, cancel=0,
                 weapon_yaw=-14, stand=dict(front=16, back=15, reach=.985), bend=dict(Spine=-11)),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[57,58,59,59,57,58,59,58], slide=-12, loop=True, cancel=0, period=40, 
                 weapon_yaw=-20, bend=dict(Spine=-10)),
    'Run': dict(source=RUN, frames=[1,4,7,10,13,16,19], blade=[116,118,120,118,116,118,120], loop=True, cancel=0, period=22, 
                weapon_yaw=-8, bend=dict(Spine=4)),
    # He ducks under the blow with the spear trailing level behind him.
    'Roll': dict(source=DUCK, frames=[1,6,11,16,21,26], blade=[150,172,176,176,170,110], hands='right', cancel=5, enter=True, settle=True, bend=dict(Spine=[6,18,24,24,16,4])),
    # Both feet leave the deck, and the point stays on Kage all the way back.
    'BackStep': dict(moves=['backflip'], source=DODGE, frames=[3,8,12,17,22,28,28,50], blade=[26,18,14,14,14,20,20,47], slide=[0,-6,-8,-8,-8,-4,-4,0], cancel=6, settle=True,
                     bend=dict(Spine=[0,-4,-6,-6,-2,4,4,-6])),
    # The shaft stands across him, a hand high and a hand low.
    'Block': dict(source=[(0,AXE+'idle',1),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[56,84,104,104], cancel=0,
                  weapon_yaw=-10, stand=dict(front=18, back=17, reach=.94)),
    'HitRecoil': dict(source=GREAT+'impact', frames=[1,8,8,12,12,12,18,18,23], blade=[50,80,80,86,86,86,66,66,49], cancel=6, settle=True, stance_yaw=52, chest_yaw=48,
                      stand=dict(front=12, back=19, reach=.95), bend=dict(Spine=[-6,-26,-26,-18,-18,-18,-7,-7,0])),
    # He folds over the wound and goes down on his back, the spear along the deck beside him.
    'Death': dict(source=FALLEN, frames=[1,6,11,16,22,28,34,40,46,50,55,61], ground=['foot']*9+['body']*3, head='free', dies=49, hands='right',
                  blade=[47,36,24,18,16,18,20,30,70,130,168,174], heel_drop=[0]*7+[1,8,14,14,14]),
    # It ends on the pose Death holds as he tips over (49).
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,FALLEN,49)], frames=[0,3,7,12,17,22], 
                     head='free', ground='body', hands='right', stance_yaw=[48,43,34,22,8,-6], bend=dict(Hips=[-6,-20,-44,-58,-30,0]),
                     heel_drop=[0,0,0,0,6,13], blade=[50,44,60,96,112,120]),
    'GetUp': dict(source=[(0,FALLEN,61),(16,FALLEN,40),(22,CROUCH,1),(38,CROUCH,17)], frames=[0,5,10,15,20,26,32,38], 
                  head='free', ground=['body']*7+['foot'], heel_drop=[14,14,14,6,0,0,0,0], settle=True, hands=['right']*5+['both']*3,
                  blade=[174,170,130,96,88,84,70,52]),
    # Down on one knee, his weight on the planted spear.
    'Kneel': dict(source=MAGIC+'Idle To Crouch', frames=[1,6,10,14,17], head='free', settle=False, 
                  stance_yaw=38, ground=['foot']*2+['body']*3, blade=[66,80,88,91,92], point=dict(RightArm=(-22,.95),RightForeArm=(-6,.95)),
                  bend=dict(Neck=[0,8,16,22,24],Spine=[0,3,7,10,10])),

    # ---- his abilities
    # A step away, sunk over the back leg with the point drawn in, then the whole man behind the spear.
    'shiden.yieldingPoint': clip([13,17,19,19,19,19,35,37,37,37,49,49,61], moves=['shiden.centre','shiden.lunge'],
                                 source=STAB, kind='thrust', strikes=[6], cancel=10, weapon_yaw=-8,
                                 blade={13:46,17:16,19:4,35:0,37:-1,41:0,49:20,57:46,61:49}, slide={13:-6,17:-18,19:-24,35:28,37:30,41:22,49:6,57:0}),
    # Down on his heels behind a low point, and then he runs. The blow lasts as long as the run.
    'shiden.chargingThrust': clip(CHARGE+[17], source=UNDER, kind='thrust', strikes=list(range(9,45,2)), cancel=45, weapon_yaw=-8,    # the last: he met nobody, and pulls up
                                  point=dict(RightArm=({0:-150,3:-150,5:-120,8:-80,32:-80},{0:0,3:0,5:.5,8:.95,32:.95}),RightForeArm=({0:0,3:0,5:-20,8:-46,32:-46},{0:0,3:0,5:.5,8:.95,32:.95})),
                                  # low enough to jump: the point at his hip, and dipping
                                  bend=dict(Spine={0:0,3:8,5:14,8:22,32:22}), blade={0:40,3:3,5:0,8:-3,32:-3}, slide={0:-6,3:-24,5:0,8:32,32:32}),
    'shiden.chargeStop': clip([8,12,12,22,22,36], enter=False, source=[(0,RUN,10),(8,STAB,41),(28,STAB,50),(36,STAB,59)], kind='thrust', strikes=[1], cancel=4, weapon_yaw=-8,
                              blade={8:0,12:4,20:16,28:36,36:49}, slide={8:26,12:20,20:8,28:0}),
    # The brace: down on his haunches, the butt behind him and the point at Kage's chest.
    'shiden.brace': clip([4,4,7,7,7,7,7,7,7,7,7,7,20,30], enter=True, source=[(0,AXE+'idle',1),(7,BRACED,8),(20,CROUCH,8),(30,CROUCH,18)], kind='none', strikes=[2], cancel=12, settle=True, weapon_yaw=-6,
                         stance_yaw=42, point=dict(RightArm=({0:0,4:-110,7:-126,20:-100,30:0},{0:0,4:.7,7:.95,20:.5,30:0}),RightForeArm=({0:0,4:-20,7:-10,20:-30,30:0},{0:0,4:.7,7:.95,20:.5,30:0})),
                         blade={0:50,4:24,7:6,20:40,30:49}, slide={0:0,7:-10,20:0}),
    # What sets it off: he comes up off his haunches along the shaft.
    'shiden.braceThrust': clip([19,19,33,36,36,47,47,61], source=STAB, kind='thrust', strikes=[2], cancel=5, weapon_yaw=-8,
                               bend=dict(Spine={19:14,33:16,36:18,45:8,61:0}), point=dict(RightArm=({19:0,33:-52,36:-52,45:-60,61:0},{19:0,33:.9,36:.9,45:.4,61:0}),RightForeArm=({19:0,33:-8,36:-8,45:0,61:0},{19:0,33:.9,36:.9,45:.4,61:0})),
                               blade={19:0,33:-4,36:-4,45:16,53:40,61:49}, slide={19:-22,33:22,36:23,45:14,53:0}),
    # The counter-guard: tall and still, the shaft planted upright before him.
    'shiden.holdTheLine': clip([6,6,10,10,10,10,10,18,26], enter=True, source=[(0,AXE+'idle',1),(10,AXE+'block idle',10),(26,AXE+'idle',20)], kind='none', strikes=[1], cancel=7, settle=True,
                               weapon_yaw=-4, stand=dict(front=11, back=11, reach=.99), bend=dict(Spine={0:-11,10:-14,26:-11}),
                               point=dict(RightArm=({0:0,6:-70,10:-62,18:-70,26:0},{0:0,6:.8,10:.95,18:.5,26:0}),RightForeArm=({0:0,6:-20,10:-10,18:-10,26:0},{0:0,6:.8,10:.95,18:.5,26:0})),
                               blade={0:50,6:86,10:90,18:76,26:49}),
    'shiden.holdTheLinePunish': clip([0,4,9,11,11,19,27], enter=False, source=[(0,AXE+'block idle',10),(4,STRING2,12),(9,STRING2,17),(11,STRING2,18),(27,AXE+'idle',1)], kind='thrust', strikes=[2], cancel=5,
                                     weapon_yaw=-8, chest_yaw={0:40,4:30,9:16,11:16,27:43},
                                     point=dict(RightArm=({4:0,9:-14,11:-14,18:0},{4:0,9:.9,11:.9,18:0}),RightForeArm=({4:0,9:-8,11:-8,18:0},{4:0,9:.9,11:.9,18:0})),
                                     blade={0:88,4:10,9:-6,11:-7,19:22,27:47}, slide={0:0,4:-16,9:20,11:20,19:4,27:0}),
    # The shaft is wound over and beats Kage's guard down, a probe slips in after it, and his whole weight follows.
    'shiden.makiOtoshi': clip([0,8,8,8,14,16,22,22,27,29,38,38,42,44,44,56,56,68],
                              source=[(0,COMBO1,31),(8,COMBO1,45),(14,COMBO1,53),(16,COMBO1,54),(20,COMBO1,57),(27,COMBO1,62),(29,COMBO1,63),(34,STAB,26),(38,STAB,20),(42,STAB,35),(44,STAB,38),(68,STAB,60)],
                              kind='thrust', strikes=[4,8,12], cancel=15, weapon_yaw=-8,
                              chest_yaw={0:20,8:-20,14:20,20:26,24:28,27:22,29:22,34:34,38:40,42:20,44:20,68:42},
                              point=dict(RightArm=({20:-80,24:-70,27:-24,29:-24,34:-60},{16:0,20:.5,24:.8,27:.95,29:.95,34:0}),RightForeArm=({20:-10,24:0,27:0,29:0,34:0},{16:0,20:.5,24:.8,27:.95,29:.95,34:0})),
                              blade={0:84,4:104,8:118,14:-14,16:-22,20:0,24:2,27:2,29:2,34:4,38:3,42:1,44:0,52:20,60:44,68:49},
                              slide={0:0,8:0,14:18,16:20,20:-8,24:-14,27:17,29:18,34:-10,38:-24,42:28,44:30,52:6,60:0}),
    # Low across the shins from behind his hip, and the point torn up out of the same turn.
    'shiden.sojutsuSweep': clip([13,17,21,21,21,29,30,37,45,49,51,51,69,81], source=COMBO3, kind='low', strikes=[5,9], cancel=11,
                                weapon_yaw={13:-14,17:180,21:180,29:-8,81:-8}, bend=dict(Spine={13:0,21:14,29:22,33:10,45:4,49:-8}), blade={13:50,17:20,21:4,29:-10,30:-14,33:-30,45:10,49:58,51:66,57:70,69:62,81:49},
                                slide={13:0,21:0,29:17,30:17,33:8,45:0,49:26,51:27,57:4,69:0}),
    # He calls the storm down the raised spear, and cuts it into the ground.
    'shiden.raijinLance': clip([5,5,11,11,11,11,11,17,20,20,20,28,36], source=[(1,ARC,1),(20,ARC,20),(36,AXE+'idle',1)], kind='slash', strikes=[7], cancel=11, weapon_yaw=-8,
                               point=dict(RightArm=({1:0,5:40,9:70,11:76,17:-30,20:-36,25:0},{1:0,5:.7,9:.95,11:.95,17:.9,20:.9,25:0}),RightForeArm=({1:0,5:80,9:86,11:88,17:-20,20:-24,25:0},{1:0,5:.7,9:.95,11:.95,17:.9,20:.9,25:0})),
                               bend=dict(Spine={1:0,9:-8,11:-10,17:22,20:26,28:6,36:-8}), blade={1:50,5:84,9:92,11:94,17:-14,20:-22,28:16,36:47}, chest_yaw={1:43,9:30,11:30,17:18,20:18,36:43}, slide={1:0,11:0,17:-3,20:9,28:2,36:0}),
    # The great overhead: raised behind the crest, held, and brought down whole.
    'shiden.vanguardBreak': clip([8,13,17,17,17,17,17,17,17,17,25,28,28,28,28,28,34,45,45,60], source=AXE+'melee attack downward', kind='slash', strikes=[10], cancel=17, weapon_yaw=-10, chest_yaw={8:43,17:46,18:44,25:18,28:18,43:34,60:43},
                                 point=dict(RightArm=({18:0,25:-34,28:-58,34:-60},{18:0,25:.9,28:.95,34:.6,43:0}),RightForeArm=({18:0,25:-14,28:-24,34:-20},{18:0,25:.9,28:.95,34:.6,43:0})),
                                 bend=dict(Spine={8:0,17:-8,25:20,28:26,43:6,60:0}), blade={8:80,13:110,17:128,18:122,25:-13,28:-20,34:-14,43:20,52:46,60:49}, slide={8:0,17:0,25:-1,28:6,43:0}),
    # The shaft shown over his helmet, then the point straight down the middle.
    'shiden.gateSplitter': clip([67,67,73,75,75,75,83,85,85,98,98,112], moves=['shiden.fell'], source=AXE+'melee combo attack ver. 2', kind='slash', strikes=[6], cancel=9, weapon_yaw=-10, chest_yaw={61:44,73:30,75:28,83:18,85:18,94:28,112:43},
                                point=dict(RightArm=({75:0,83:-54,85:-58,94:-60},{75:0,83:.95,85:.95,94:.6,103:0}),RightForeArm=({75:0,83:-22,85:-26,94:-20},{75:0,83:.95,85:.95,94:.6,103:0})),
                                blade={61:76,67:88,73:98,75:100,83:-7,85:-12,94:0,103:30,112:49}, slide={61:0,67:6,73:26,75:30,83:5,85:6,94:4,103:0}),
    # The point dragged through the ankles and planted, then ripped up out of the floor.
    'shiden.stormFurrow': clip([0,8,8,8,14,16,16,16,16,22,25,25,25,46], moves=['shiden.reap'],
                               source=[(0,AXE+'melee attack 360 low',5),(8,AXE+'melee attack 360 low',13),(14,STRING3,23),(16,STRING3,25),(22,AXE+'melee attack backhand',33),(25,AXE+'melee attack backhand',36),(46,AXE+'melee attack backhand',76)],
                               kind='low', strikes=[4], cancel=11, weapon_yaw={0:-14,8:180,14:-8,46:-8}, chest_yaw={0:40,8:30,14:14,16:14,22:16,25:26,46:43},
                               point=dict(RightArm=({8:0,14:-52,16:-56,22:-6,25:46},{8:0,14:.95,16:.95,22:.9,25:.9,34:0}),RightForeArm=({8:0,14:-18,16:-24,22:14,25:60},{8:0,14:.95,16:.95,22:.9,25:.9,34:0})),
                               blade={0:50,8:-10,14:-8,16:-13,22:36,25:62,34:64,46:49}, slide={0:0,8:0,14:15,16:7,22:10,25:8,34:0}),
    # A thrust at the chest, then the point drops to the knee and goes in again.
    'shiden.forkedBolt': clip([8,8,8,8,13,15,19,22,22,22,27,30,30,44,56], source=[(0,CUT,1),(30,CUT,30),(56,AXE+'idle',1)], kind='thrust', strikes=[4,10], cancel=13, weapon_yaw=-8, chest_yaw={1:43,8:46,13:24,15:24,19:30,22:34,27:18,30:18,56:43},
                              blade={1:20,5:4,8:3,13:1,15:0,19:-4,22:-8,27:-11,30:-12,44:18,56:47}, point=dict(RightArm=({8:0,13:-42,15:-42,19:-70,22:-100,27:-44,30:-46,44:0},{8:0,13:.95,15:.95,19:.6,22:.8,27:.95,30:.95,44:0}),RightForeArm=({8:0,13:-2,15:-2,19:-20,22:-14,27:-14,30:-16,44:0},{8:0,13:.95,15:.95,19:.6,22:.8,27:.95,30:.95,44:0})),
                              slide={1:-6,5:-20,8:-24,13:28,15:30,19:-6,22:-18,27:15,30:16,44:4,56:0}),

    # ---- his normal moves (ShidenMoves.cs), under the names they were first drawn with
    # A snap of the wrists.
    'spear.jab': clip([9,17,29,33,33,51], moves=['shiden.probe'], source='Agile/Stabbing', kind='thrust', strikes=[2], cancel=4, weapon_yaw=-8,
                      blade={9:40,17:10,29:5,33:5,51:42}, slide={9:0,17:-10,29:18,33:19,51:0}),
    # The shin, then the throat.
    'spear.twinFang': clip([1,1,5,6,12,17,19,19,34], moves=['shiden.fang'], source=[(1,STRING2,1),(19,STRING2,19),(34,AXE+'idle',1)], kind='thrust', strikes=[2,5], cancel=7, weapon_yaw=-8,
                           bend=dict(Spine={1:0,5:16,6:16,12:2,17:-4}), blade={1:-8,5:-14,6:-14,12:14,17:19,19:20,27:34,34:47}, chest_yaw={1:20,5:30,6:30,12:24,17:16,19:16,34:43}, slide={1:-8,3:-12,5:28,6:30,12:-16,17:24,19:18,27:0}),
    # Over the guard at the throat, or at a jump that comes in low.
    'spear.poke2': clip([19,19,33,36,47,61], moves=['shiden.collar'], source=STAB, kind='thrust', strikes=[2], cancel=4, weapon_yaw=-8, bend=dict(Spine={19:4,33:-12,36:-14,47:-4,61:0}),
                        point=dict(RightArm=({19:0,33:2,36:4,47:-40},{19:0,33:.9,36:.9,47:.3,61:0}),RightForeArm=({19:0,33:24,36:26,47:0},{19:0,33:.9,36:.9,47:.3,61:0})),
                        blade={19:16,33:27,36:29,47:36,61:47}, slide={19:-20,33:16,36:18,47:4,61:0}),
    # Out of a crouch and up into the sky: his answer to a jump.
    'spear.vault': clip([27,31,31,35,35,49,69], moves=['shiden.rise'], source=AXE+'melee attack backhand', kind='slash', strikes=[3], cancel=5, weapon_yaw=-8,
                        blade={21:30,27:36,31:44,35:58,37:60,49:62,69:49}, slide={21:-6,31:-18,35:28,37:30,49:6,69:0}),
    'spear.kick': clip([19,19,23,25,31,39], moves=['shiden.boot'], source=AXE+'melee attack kick ver. 2', kind='kick', strikes=[2], cancel=4, limb=('RightFoot',.8), bend=dict(RightLeg={13:0,19:0,23:26,25:10,31:0}), blade={13:50,19:84,23:92,25:92,31:76,39:49}),
    # Kage has slipped inside the point: he hauls the shaft upright behind his shoulder, his knee comes up into him, and the boot
    # goes out through it.
    'shiden.kneeCheck': clip([13,17,19,19,21,23,25,25,31,37,43], source=AXE+'melee attack kick ver. 2', kind='kick', strikes=[4], cancel=8, limb=('RightFoot',.8), weapon_yaw=-8, hands='right',
                             blade={13:50,17:88,19:104,23:112,25:112,31:90,37:62,43:49}, bend=dict(Spine={13:0,19:-8,23:-14,25:-14,31:-6,43:0},RightUpLeg={13:0,17:20,19:34,23:14,25:12,31:0},RightLeg={13:0,17:-30,19:-40,23:16,25:18,31:0})),
    # ---- the acrobatics
    # He sinks with the point low, goes up with the spear over his crest, and smashes the whole length of it flat on the deck.
    # The game gives the height.
    'shiden.skyfall': clip([3,8,8,8,8,14,20,25,29,32,35,40,42,42,42,42,42,46,50,55,60,64,68,72,75], source=[(0,AXE+'idle',1),(8,LEAP,22),(30,LEAP,44),(52,LEAP,66),(75,AXE+'idle',1)],
                           kind='slash', strikes=[11], cancel=20, weapon_yaw=-8, blade={0:46,8:14,14:64,20:106,32:112,35:76,40:-6,42:-9,50:-6,60:20,75:46},
                           ground=['foot']*5+['body']*13+['foot']*7, slide={0:0,8:-8,14:0,32:-6,35:0,40:9,42:10,50:6,60:0},
                           point=dict(RightArm=({35:20,40:-40,42:-50,50:-50},{32:0,35:.4,40:.9,42:.9,50:.5,60:0}),RightForeArm=({35:30,40:-12,42:-16,50:-14},{32:0,35:.4,40:.9,42:.9,50:.5,60:0}))),
    # The butt goes into the deck, he swings himself up over it, and comes down behind the point.
    'shiden.vaultingPoint': clip([2,5,6,6,6,11,15,20,24,27,34,36,36,36,40,45,48,51,54,56,58,60],
                                 source=[(0,AXE+'idle',1),(6,SHIELD+'jump',3),(20,SHIELD+'jump',17),(27,STAB,20),(34,STAB,35),(36,STAB,37),(60,STAB,61)], kind='thrust', strikes=[10], cancel=15,
                                 weapon_yaw=-8, blade={0:46,6:80,11:66,15:46,20:20,24:4,27:0,34:-4,36:-4,45:18,60:46}, slide={0:0,6:-16,11:-18,20:-10,27:-24,34:28,36:30,45:10,54:0},
                                 bend=dict(Spine={0:-6,6:12,11:4,20:0,34:4,60:-6})),
    # Two whole turns: the point at the height of his chest, and then at his ankles.
    'shiden.greatWheel': clip([3,9,12,12,15,21,25,27,31,36,39,55,57,57,57,62,66,70,74,78,82,85,88],
                              source=[(0,AXE+'idle',1),(9,ROUND,14),(27,ROUND,32),(36,SHINS,13),(69,SHINS,46),(88,AXE+'idle',1)], kind='spin', strikes=[6,11], cancel=17,
                              blade={0:46,9:4,12:0,21:0,25:2,27:0,36:-8,39:-8,55:-13,57:-14,66:0,78:34,88:46}, weapon_yaw={0:-14,9:168,12:190,15:214,21:256,25:345,27:364,36:530,39:545,55:712,88:706},
                              slide={0:0,12:-6,25:16,27:18,36:0,55:20,57:21,66:4,74:0}, head_yaw={0:2,9:87,12:130,15:182,21:257,25:347,27:358,31:362,88:362}),
    # Down out of the air behind the point.
    'spear.airDive': clip([18,18,22,25,29,33], enter=False, moves=['shiden.fall'], source=GREAT+'jump attack', kind='thrust', strikes=[3], cancel=5, ground='foot', weapon_yaw=-8,
                          point=dict(RightArm=({18:60,22:70,25:-26,29:-30},{14:0,18:.4,22:.8,25:.95,33:.9}),RightForeArm=({18:60,22:20,25:-36,29:-38},{14:0,18:.4,22:.8,25:.95,33:.9})),
                          blade={14:60,18:20,22:-20,25:-36,29:-40,33:-40}, slide={14:0,22:-10,25:18,29:18}),
}
# Kage's knockout finisher lands (FinisherDirector): the head snaps back, the knees go and he drops onto his back. The boxers'
# take of FinisherKnockoutBlow; the roll over the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                          ground=['foot']*7+['body']*7, blend=[10], hands='right',
                          blade=[47,52,56,50,40,30,24,20,24,40,90,140,168,174], heel_drop=[0]*10+[4,10,14,14])

CHARACTER = dict(
    id='Shiden',
    size=1.07*1.28,     # against Kage, who is 1.07
    canvas=2.1,         # the spear
    game='shiden',
    sub_boss=True,
    out='shiden-render',
    dest='Roster/Shiden',
    manifest='shiden_anims.json',
    clips=CLIPS,
    dress=('characters.shiden_parts','ShidenCostume'),
    weapon=dict(model='spear', hilt=(8,0), tip=(70,0), hold=(7,30)),
    portrait=(.055,-.004,.002),
    paint=PAINT,
    head=dict(face='face', helmet='helm', crest='bolts', offset=(0,-.8,-2.2)),
    limbs=dict(boot='boot', thigh=5.6, shin=4.3, hand='fist'),
    pads=dict(Hips=9.5, Spine1=8.5, Spine2=9, Head=9, HeadTop_End=6, RightLeg=5, LeftLeg=5),
)
