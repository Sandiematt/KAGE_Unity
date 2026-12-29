"""Kage with Nichirin, the sun glaive (SAN-197): sunk behind a low blade, the butt high behind his shoulder. Nothing goes straight: the
glaive turns round his hands and he turns with it, so every blow is an arc and ends in the next one.

Its model is in kage_nichirin_parts.py. The clip fields slide, hands and air are read by kage_weapons_parts.py and kage_mizuchi_parts.py.
"""
from characters.kage import CHARACTER as KAGE
from characters.kage_heavy import techniques
from characters.kage_mizuchi import AIR, AXE, CLIPS as SPEAR, CROUCH, CUT, GREAT, TUCKED, clip
from characters.kage_yari import pillar
from moves_body import CLIPS as BODY, laid

# Kage's own None would keep each source's turn. The packs need turning into his stance (stance.py).
BASE = {k:v for k,v in KAGE.items() if k!='stance'}

RUNJUMP = 'Standing Melee Run Jump Attack'
HIGH, LOW, BACK, DOWN = (AXE+'melee attack '+n for n in ('360 high','360 low','backhand','downward'))
COMBO1, COMBO2, COMBO3 = (AXE+'melee combo attack ver. '+n for n in '123')
SIDE = -10
PLANT = (19.5,50)         # where his fist holds the standing glaive: mm ahead of his hips, mm over the deck
STOOD_SLIDE = -18.2     # the shaft in that fist, so that its butt touches the deck


def arm(upper, fore, weight):
    """The rear arm aimed in the picture plane, by source time."""
    return dict(RightArm=(upper,weight), RightForeArm=(fore,weight))


# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(88,1)

CLIPS = {
    # He stands tall behind the glaive: its butt on the deck, the shaft upright before him and his fist round it at the height of his chest. The owner's order of
    # 2026-12-29: "keep the weapon on the ground and Kage holds it". Until then it lay low across him, the blade by the foe's shins.
    'Idle': dict(source=GREAT+'idle', frames=[1,11,21,32,42,52], blade=[90]*6, slide=STOOD_SLIDE, loop=True, fps=12, cancel=0, period=62, hands='right', plant=PLANT, calm=.6,
                 weapon_yaw=0, stand=dict(front=19, back=17, reach=.992, flat=True), bend=dict(Spine=-6),
                 point=dict(RightArm=(-46,.95), RightForeArm=(24,.95), LeftShoulder=(-60,.8), LeftArm=(-104,.95), LeftForeArm=(-62,.95))),
    # Lifted a hand's breadth off the deck, still upright.
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[76,77,78,78,76,77,78,77], loop=True, cancel=0, period=40, slide=-7,
                 weapon_yaw=SIDE, bend=dict(Spine=-4)),
    # The glaive trails behind him, blade low, ready to come round.
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[194,192,191,193,194,192,191], loop=True, cancel=0, period=22, hands='right',
                weapon_yaw=14, slide=-12, bend=dict(Spine=10), point=dict(RightArm=(-146,.9), RightForeArm=(-160,.85))),
    # The standing shaft is taken in both hands and held up against the blow.
    'Block': dict(moves=['spear.guardRaise'], source=[(0,AXE+'idle',1),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[90,93,98,98], cancel=0,
                  weapon_yaw=-10, slide=[-17,-12,-6,-6], hands=['right','right','both','both'], stand=dict(front=21, back=21, reach=.95, flat=True),
                  point=dict(RightArm=([-46,-24,0,0],[.95,.9,0,0]), RightForeArm=([24,36,0,0],[.95,.9,0,0]))),
    # The shaft is snapped out against the blow and springs back upright.
    'Parry': dict(source=AXE+'block react large', frames=[1,3,6,9,30,41], blade=[96,66,72,84,88,89], cancel=3, settle=True, weapon_yaw=-10, slide=[-6,-2,-2,-5,-11,STOOD_SLIDE],
                  hands=['both']*5+['right'], stand=dict(front=21, back=21, reach=.94, flat=True)),
    # Tide Turn with the glaive: the shaft raised level over his brow, the sun ahead of him.
    'IronGuard': clip([0,4,7,10,13,16,20,26], moves=['spear.counterGuard'], lead=None, source=[(0,GREAT+'idle',1),(4,GREAT+'blocking',14),(16,GREAT+'blocking',28),(26,GREAT+'idle',2)],
                      cancel=6, settle=True, weapon_yaw=SIDE, stand=dict(front=25, back=24, reach=.95, flat=True), bend=dict(Spine={0:4,4:-6,16:-6,26:4}),
                      point=arm({0:-140,4:62,16:62,20:0,26:-140},{0:14,4:88,16:88,20:40,26:14},{0:.9,4:.95,16:.95,26:.9}),
                      blade={0:84,4:5,16:7,20:40,26:86}, slide={0:-14,4:-20,16:-20,26:STOOD_SLIDE}),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[82,58,40,44,68,86], slide=[-14,-8,-4,-4,-10,STOOD_SLIDE], cancel=4, settle=True, weapon_yaw=SIDE,
                      stand=dict(front=22, back=26, reach=.955), bend=dict(Spine=[0,-20,-26,-20,-8,2])),
    'Crouch': dict(source='Pro Magic Pack/Crouch Idle', frames=[1,8,15,22,29,36], blade=[-7,-6,-5,-5,-6,-7], loop=True, fps=12, cancel=0, weapon_yaw=SIDE, slide=-6,
                   point=dict(RightArm=(-124,.9), RightForeArm=(0,.9))),
    'Jump': dict(source=GREAT+'jump (2)', frames=[3,8,13,18,23,28,34], blade=[74,40,14,4,2,26,66], slide=[-10,-4,0,0,0,-4,-10], cancel=1, weapon_yaw=SIDE, ground='body', air=True),
    'BackStep': dict(moves=['backflip'], source='Agile/Standing Dodge Backward', frames=[3,8,12,17,22,28,36,48], blade=[74,48,26,16,16,30,62,84], slide=[-12,-8,-8,-8,-8,-8,-12,STOOD_SLIDE],
                     cancel=6, settle=True, weapon_yaw=SIDE, bend=dict(Spine=[0,-4,-6,-6,-2,2,2,4])),
    # His own fall and rise, the glaive slipping back along his side.
    'Death': dict(BODY['Death'], hands='right', weapon_yaw=SIDE, blade=FALLS['Death']),
    'Launched': dict(BODY['Launched'], hands='right', weapon_yaw=SIDE, blade=FALLS['Launched']),
    'GetUp': dict(BODY['GetUp'], moves=[], hands=['right']*6+['both']*4, weapon_yaw=SIDE, blade=FALLS['GetUp']),

    # ---- Nichirin's own seven
    # Dawn Arc: from over his shoulder down across the foe.
    'nichirin.cut': clip([11,15,19,19,25,27,27,37,53,67], source=DOWN, kind='slash', strikes=[4], cancel=7, weapon_yaw=-8,
                         stance_yaw={11:54,19:58,25:30,27:28,37:36,67:50}, chest_yaw={11:52,19:58,25:28,27:26,37:34,67:43}, bend=dict(Spine={11:0,19:-8,25:14,27:18,37:14,67:4}),
                         point=arm({11:-150,19:150,25:-22,27:-38,37:-70,67:-140},{11:40,19:110,25:0,27:-14,37:-20,67:14},{11:.6,19:.9,25:.95,27:.95,37:.8,53:.4,67:.9}),
                         blade={11:36,15:74,19:98,25:-10,27:-25,37:-28,67:-24}, slide={11:0,19:-10,25:8,27:8,37:2,67:0}),
    # Returning Light: the same path back, edge first, from the deck to over his head.
    'nichirin.reverse': clip([27,30,31,31,35,37,37,49,65,81], moves=['spear.twinFang'], source=BACK, kind='slash', strikes=[4], cancel=7, weapon_yaw=-8,
                             stance_yaw={27:56,31:58,35:34,37:26,49:30,81:50}, chest_yaw={27:56,31:58,35:32,37:22,49:28,81:43}, bend=dict(Spine={27:16,31:22,35:4,37:-6,49:-6,81:4}),
                             point=arm({27:-120,31:-132,35:-24,37:28,49:20,65:-90,81:-140},{27:-70,31:-80,35:6,37:58,49:60,65:0,81:14},{27:.9,31:.95,35:.95,37:.95,49:.7,65:.5,81:.9}),
                             blade={27:-30,31:-40,35:8,37:62,49:70,65:10,81:-24}, slide={27:-6,31:-12,35:9,37:8,49:-4,81:0}),
    # Sun Wheel: one cut, then he turns his back and the glaive goes once round him and comes down.
    'nichirin.wheel': clip([1,6,6,14,17,21,25,28,31,34,36,36,44,58,70], source=HIGH, kind='spin', strikes=[3,9], cancel=12, weapon_yaw={1:-10,14:-6,17:0,21:10,25:0,28:-6,34:-8,70:-10}, head='free',
                           bend=dict(Spine={1:0,6:-8,14:10,17:0,25:0,31:0,34:20,36:24,44:18,70:4}),
                           point=arm({1:-140,6:140,14:-20,17:-60,21:-110,25:-160,28:-215,31:-300,34:-384,36:-396,44:-420,70:-500},
                                     {1:14,6:110,14:0,17:-40,21:-90,25:-140,28:-200,31:-290,34:-380,36:-388,44:-392,70:-346},{1:.9,6:.95,14:.95,36:.95,44:.8,58:.4,70:.9}),
                           blade={1:336,6:460,14:354,17:300,21:262,25:190,28:120,31:60,34:-6,36:-24,44:-28,70:-24}, slide={1:0,6:-8,14:8,17:-10,21:-28,25:-24,28:-14,31:0,34:9,36:9,44:2,70:0}),
    # Horizon Sweep: down on his heels and the blade goes round flat, all the way.
    'nichirin.orbit': clip([19,22,25,25,31,33,33,39,49,64], moves=['spear.sweep','spear.lowPoke'], source=LOW, kind='low', strikes=[4], cancel=7,
                           chest_yaw={19:50,22:56,25:60,31:34,33:30,39:34,49:40,64:43}, stance_yaw={19:50,22:56,25:60,31:36,33:34,39:40,49:48,64:50},
                           bend=dict(Spine={19:8,25:22,31:26,39:16,49:6}),
                           point=arm({19:-140,25:-150,31:-60,33:-64,39:-90,64:-140},{19:-60,25:-120,31:-26,33:-28,39:-20,64:14},{19:.9,25:.95,31:.95,39:.8,49:.5,64:.9}),
                           blade={19:-20,22:-6,25:0,31:-13,33:-14,39:-14,64:-24}, weapon_yaw={19:-12,22:80,25:148,31:10,33:-14,39:-40,49:-20,64:-10}, slide={19:0,25:-6,31:9,33:9,39:4,49:0}),
    # Sunrise: out of a deep crouch, the blade up through the foe and on over his own head.
    'nichirin.rise': clip([0,3,6,6,9,11,13,13,22,32], source=[(0,CROUCH,10),(3,CROUCH,4),(6,CROUCH,1),(9,COMBO1,28),(13,COMBO1,36),(32,GREAT+'idle',2)], kind='slash', strikes=[4], cancel=8, weapon_yaw=-8,
                          bend=dict(Spine={0:4,3:16,6:26,9:0,13:-16,22:-10,32:4}),
                          point=arm({0:-130,6:-128,9:-8,11:48,13:84,22:40,32:-140},{0:0,6:-70,9:24,11:78,13:104,22:80,32:14},{0:.9,6:.95,9:.95,13:.95,22:.6,32:.9}),
                          blade={0:-24,3:-36,6:-44,9:24,11:78,13:112,22:76,32:-24}, slide={0:0,6:-14,9:9,11:6,13:-2,22:-8,32:0}),
    # Sunbeam: he goes in behind a level blade, the only straight line he has, and it turns over as it lands.
    'nichirin.rush': clip([0,3,5,8,11,14,20,28], moves=['spear.thrust','spear.lunge','spear.dashSkewer','spear.stepPoke'],
                          source=[(0,AXE+'run forward',4),(3,CUT,17),(8,CUT,25),(14,CUT,30),(28,GREAT+'idle',2)], kind='thrust', strikes=[3], cancel=6, weapon_yaw=-8,
                          stance_yaw={0:30,3:50,8:26,14:26,28:50}, chest_yaw={0:30,3:52,8:26,14:26,28:43}, stand=dict(front=33, back=33, reach=.98), bend=dict(Spine={0:8,3:6,8:22,14:20,28:4}),
                          point=arm({0:-150,3:-160,8:-16,11:-18,14:-24,20:-90,28:-140},{0:20,3:14,8:2,11:2,14:0,20:0,28:14},{0:.9,8:.95,14:.95,20:.6,28:.9}),
                          blade={0:0,3:5,8:3,11:2,14:4,20:-10,28:-24}, slide={0:-10,3:-20,8:12,11:12,14:8,20:0}),
    # Daybreak: he leaps, the sun stands behind his head, and it comes down on them.
    'nichirin.fall': clip([21,25,31,41,45,45,50,54,54,56,72,85], moves=['spear.crescentCleave'], source=[(21,RUNJUMP,21),(27,RUNJUMP,27),(31,RUNJUMP,37),(45,RUNJUMP,45),(50,RUNJUMP,52),(56,RUNJUMP,58),(85,RUNJUMP,101)], kind='slash', strikes=[6], cancel=10,
                          ground=['foot','foot','body','body','body','body','foot','foot','foot','foot','foot','foot'], weapon_yaw=-8,
                          stance_yaw={21:50,31:44,45:38,50:30,56:30,85:50}, chest_yaw={21:46,31:46,45:40,50:28,56:28,85:43}, bend=dict(Spine={21:4,31:-10,45:-12,50:10,56:14,85:4}),
                          point=arm({21:-140,31:130,45:148,50:-18,54:-44,56:-46,72:-90,85:-140},{21:14,31:110,45:118,50:0,54:-22,56:-24,72:0,85:14},{21:.9,31:.95,56:.95,72:.7,85:.9}),
                          blade={21:-10,25:60,31:122,45:148,50:2,54:-24,56:-26,72:-24,85:-24}, slide={21:0,31:-8,45:-8,50:9,54:9,72:2,85:0}),

    # ---- the family's own, turned round his hands
    # A flick of the blade up out of the guard, across the eyes.
    'spear.jab': clip([1,5,8,11,13,13,24,37], source=GREAT+'attack', kind='slash', strikes=[3], cancel=5, weapon_yaw=-8, stand=dict(front=26, back=25, reach=.97),
                      point=arm({1:-140,5:-128,8:-130,11:-30,13:-26,24:-80,37:-140},{1:14,5:-20,8:-30,11:10,13:16,24:20,37:14},{1:.9,11:.95,24:.7,37:.9}),
                      blade={1:-24,5:-34,8:-36,11:8,13:18,24:0,37:-24}, slide={1:0,8:-10,11:8,13:8,24:0}),
    'spear.poke2': clip([5,9,11,11,17,19,19,30,39], source=GREAT+'slash', kind='slash', strikes=[4], cancel=6, weapon_yaw=-8, bend=dict(Spine={5:10,11:16,17:-6,19:-12,30:-4,39:4}),
                        point=arm({5:-130,11:-128,17:2,19:22,30:-60,39:-140},{5:0,11:-60,17:34,19:50,30:20,39:14},{5:.9,17:.95,19:.95,30:.7,39:.9}),
                        blade={5:-30,11:-46,17:26,19:46,30:16,39:-24}, slide={5:0,11:-12,17:9,19:8,30:0}),
    # The butt goes up and the blade is chopped into whoever lies there.
    'spear.skewer': clip([65,69,73,75,75,81,85,85,99,112], source=COMBO2, kind='slash', strikes=[5], cancel=8, weapon_yaw=-8, chest_yaw={65:46,75:44,81:34,85:32,112:43}, stance_yaw={65:50,75:46,81:36,85:34,112:50},
                         point=arm({65:100,75:140,81:-34,85:-52,99:-100,112:-140},{65:100,75:110,81:-22,85:-34,99:0,112:14},{65:.9,75:.95,81:.95,85:.95,99:.7,112:.9}), bend=dict(Spine={65:0,75:-6,81:20,85:26,99:12,112:4}),
                         blade={65:70,75:112,81:-28,85:-40,99:-30,112:-24}, slide={65:-4,75:-8,81:4,85:6,99:0}),
    # Round once behind him and straight up past his ear: the answer to a jump.
    'spear.vault': clip([0,3,6,6,9,12,12,20,30], source=[(0,COMBO3,16),(6,COMBO3,24),(9,COMBO1,30),(12,COMBO1,34),(30,GREAT+'idle',2)], kind='slash', strikes=[4], cancel=7, weapon_yaw=-8,
                        bend=dict(Spine={0:4,6:12,9:-6,12:-14,20:-6,30:4}),
                        point=arm({0:-150,6:-168,9:24,12:58,20:0,30:-140},{0:-40,6:-120,9:62,12:84,20:40,30:14},{0:.9,6:.95,12:.95,20:.7,30:.9}),
                        blade={0:-60,3:-90,6:-116,9:48,12:72,20:30,30:-24}, slide={0:-10,3:-24,6:-16,9:4,12:2,20:0}),
    # Out of the raised shaft: it drops level and takes them at the ribs.
    'spear.counterThrust': clip([0,3,6,8,10,20,30], source=[(0,GREAT+'blocking',14),(3,HIGH,31),(10,HIGH,35),(30,GREAT+'idle',2)], kind='spin', strikes=[1], cancel=5,
                                stance_yaw={0:50,3:26,10:22,30:50}, chest_yaw={0:46,3:24,10:18,30:43}, bend=dict(Spine={0:-4,3:12,10:14,30:4}),
                                point=arm({0:40,3:-24,10:-36,20:-90,30:-140},{0:70,3:-2,10:-10,20:0,30:14},{0:.9,3:.95,10:.95,20:.7,30:.9}),
                                blade={0:16,3:-3,10:-12,20:-20,30:-24}, weapon_yaw={0:60,3:8,6:-10,10:-22,20:-14,30:-10}, slide={0:-14,3:9,10:9,20:0}),
    'spear.kick': clip([11,16,16,21,23,23,27,34,42], moves=['spear.pushKick'], lead=None, source=AXE+'melee attack kick ver. 1', kind='kick', strikes=[3], cancel=6, limb=('RightFoot',.84),
                       weapon_yaw={11:-10,16:20,23:30,34:0,42:-10}, hands=['right']*9, point=arm({11:-140,16:-150,23:-154,34:-150,42:-140},{11:0,16:-150,23:-160,34:-60,42:14},.9),
                       blade={11:-24,16:-150,21:-168,23:-170,27:-160,34:-80,42:-24}, slide={11:-6,16:-14,23:-14,34:-10,42:0}),
    'spear.lowKick': clip([0,3,3,6,8,8,12,18], lead=None, source=[(0,CROUCH,9),(3,CROUCH,3),(6,CROUCH,1),(8,CROUCH,2),(18,CROUCH,15)], kind='kick', strikes=[3], cancel=5, limb=('RightFoot',.84),
                          weapon_yaw={0:-10,3:20,8:30,12:10,18:-10}, hands=['right']*8,
                          point=dict(RightUpLeg=({0:-8,3:-4,6:-14,8:-14,12:-8},{0:0,3:.9,6:1,8:1,12:.8,18:0}), RightLeg=({0:-96,3:-90,6:-12,8:-11,12:-90},{0:0,3:.9,6:1,8:1,12:.8,18:0}),
                                     RightFoot=({0:0,3:0,6:50,8:50,12:0},{0:0,3:0,6:1,8:1,12:0}), LeftFoot=(-42,.6), **arm({0:-140,3:-160,8:-164,18:-140},{0:0,3:170,8:160,18:14},.9)),
                          bend=dict(Spine={0:0,3:0,6:-10,8:-10,12:0}), blade={0:-24,3:140,6:150,8:150,12:120,18:-24}, slide={0:0,3:-12,8:-12,18:0}),

    # ---- in the air
    'spear.airPoke': clip([17,23,23,31,33,33,37,41], source=AIR, kind='slash', strikes=[3], cancel=5, settle=False, ground='body', air=True, weapon_yaw=-8, stance_yaw={17:44,31:30,41:34}, chest_yaw={17:48,23:50,31:30,41:34},
                          bend=dict(Spine={17:-4,23:-10,31:12,33:16,41:8}), hands=['right']*3+['both']*5,
                          point=dict(arm({17:-150,23:-196,31:-376,33:-392,41:-410},{17:60,23:120,31:-20,33:-30,41:-20},{17:.8,23:.95,33:.95,41:.8}),
                                     LeftArm=({17:-30,23:-20,31:-30},{17:.9,23:.9,31:0}), LeftForeArm=({17:0,23:6,31:-30},{17:.9,23:.9,31:0}), **TUCKED),
                          blade={17:40,23:120,31:-18,33:-34,41:-30}, slide={17:0,23:-8,31:8,33:8,41:2}),
    # The whole sun falls: folded over the shaft, the blade straight down before him.
    'spear.airDive': clip([19,23,31,33,35,35,37,39], hands=['right']*2+['both']*6, source=AIR, kind='slash', strikes=[2], cancel=6, settle=False, ground='body', air=True, weapon_yaw=-8, stance_yaw={19:40,31:40,39:40},
                          bend=dict(Spine={19:0,23:-6,31:20,39:22}),
                          point=dict(arm({19:-170,23:-190,31:-352,39:-356},{19:60,23:110,31:-30,39:-34},{19:.6,23:.9,31:.95,39:.95}),
                                     LeftArm=({19:-24,23:-14,31:-30},{19:.9,23:.9,31:0}), LeftForeArm=({19:-8,23:0,31:-30},{19:.9,23:.9,31:0}),
                                     RightUpLeg=({19:-40,31:-10,39:-8},.9), RightLeg=({19:-120,31:-130,39:-132},.9), LeftUpLeg=({19:-60,31:-26,39:-24},.9), LeftLeg=({19:-110,31:-142,39:-144},.9)),
                          blade={19:40,23:100,31:-52,39:-56}, slide={19:0,23:-8,31:9,39:9}),
    # Two arcs without a stop: down through the foe, round under him and up again.
    'spear.airSweep': clip([19,25,25,31,33,37,41,43,43,49], hands=['right']*3+['both']*7, source=[(19,AIR,19),(33,AIR,33),(41,AIR,31),(49,AIR,37)], kind='spin', strikes=[3,6], cancel=8, settle=False,
                           ground='body', air=True, stance_yaw={19:40,31:34,49:36}, chest_yaw={19:44,25:46,31:32,49:36}, yaw={19:0,25:0,33:0,37:0,49:0}, weapon_yaw={19:-8,33:-8,37:60,41:-4,49:-8},
                           bend=dict(Spine={19:0,25:-6,31:12,33:16,37:14,41:-4,43:-8,49:0}),
                           point=dict(arm({19:170,25:158,31:-10,33:-40,37:-110,41:0,43:14,49:-60},{19:110,25:130,31:-8,33:-24,37:-60,41:24,43:36,49:10},{19:.8,25:.95,31:.95,43:.95,49:.6}),
                                      LeftArm=({19:-30,25:-20,31:-30},{19:.9,25:.9,31:0}), LeftForeArm=({19:-10,25:-4,31:-30},{19:.9,25:.9,31:0}), **TUCKED),
                           blade={19:60,25:130,31:-6,33:-24,37:-40,41:24,43:40,49:10}, slide={19:0,25:-6,31:8,33:8,37:-10,41:9,43:8,49:0}),

    # The glaive trails in his rear hand and the other one throws. The game draws the knife.
    'Kunai': dict(moves=['kunai'], source=GREAT+'idle', kind='palm', frames=[1,4,6,8,18], blade=[-24,-20,-18,-18,-22], strikes=[1], cancel=4, hands=['right']*5, weapon_yaw=SIDE,
                  limb=('LeftHand',.27), stand=dict(front=26, back=25, reach=.96, flat=True), bend=dict(Spine=[4,4,4,2,4]),
                  point=dict(RightArm=(-140,.9), RightForeArm=(14,.9), LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]), LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),
}

# The game calls this one the Yari, so its knockout is the yari's, the Pillar Stance (the owner's rule, 2026-12-24).
CLIPS['FinisherYariPillar'] = pillar(SPEAR, tip=79)

# Clips of his own set with both hands free: the throw, the grab that misses, the roll.
# The other knockout finishers are drawn with empty hands, as the throw is.
BORROWS = {'Throw': ['throw'], 'Grab': ['throwWhiff'], 'Roll': ['roll'],
           'FinisherLegCombo': [], 'FinisherSpinKick': [], 'FinisherKnockoutBlow': [], 'FinisherPunchBarrage': []}

# His own three kicks (KageArts.cs), the glaive riding along in his right hand
CLIPS.update(techniques([88,98,122,155,170,174,172,168,150,128,110,98,90], [88,102,130,160,170,172,172,172,168,150,122,102,90], [88,96,110,126,138,138,134,126,112,98,90], weapon_yaw=-10))


def out_of_the_stand(clips):
    """Every clip that comes out of the Idle stance starts with the glaive standing under his one fist, and every one that ends in it swings the blade up and sets the butt down."""
    for key, spec in clips.items():
        blow = spec.get('kind','none')!='none' and key!='FinisherYariPillar'
        ends = spec.get('settle', blow) and key not in ('Parry','IronGuard','HitRecoil','BackStep') and key!='FinisherYariPillar'
        leaps = key in KAGE['leaps']
        if not (blow or ends):
            continue
        n, strikes = len(spec['frames']), spec.get('strikes') or [0]
        full = lambda name, plain: list(spec[name]) if isinstance(spec.get(name),list) else [spec.get(name,plain)]*n
        blade, slide, hands = full('blade',0), full('slide',0), full('hands','both')
        if ends:
            free = max(1,min(3,n-max(strikes)-2))       # exposures of the recovery the blade may take to come up
            up = 90+360*round((blade[-1-free]-20)/360)
            for i, share in zip(range(n-free,n),{1:(.6,),2:(.4,.8),3:(.25,.58,.88)}[free]):
                blade[i] = round(blade[n-1-free]+(up-blade[n-1-free])*share,2)
                slide[i] = round(slide[n-1-free]+(STOOD_SLIDE-slide[n-1-free])*share,2)
            slide[-1], hands[-1] = STOOD_SLIDE, 'right'
        if blow and not leaps:
            first = [i for i,f in enumerate(spec['frames']) if f==spec['frames'][0]]
            for i in first:
                slide[i], hands[i] = (STOOD_SLIDE+slide[i])/2, 'right'
        spec.update(blade=blade,slide=slide,hands=hands)


out_of_the_stand(CLIPS)

CHARACTER = dict(BASE, id='KageNichirin', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.8, out='kage-nichirin-render', dest='KageNichirin',
                 manifest='kage_nichirin_anims.json', dress=('characters.kage_nichirin_parts','Nichirin'),
                 weapon=dict(model='sun_glaive', hilt=(8,0), tip=(79,.6), hold=(8,30), head=41))
