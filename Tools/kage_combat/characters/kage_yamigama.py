"""Kage with Yamigama, the reaper chain (SAN-197): the crescent poised over his head like a scorpion's sting, the weight swinging under his
leading fist. Far off he throws the weight from the left hand; close in he reaps with the right.

The sickle, the chain and the clip fields roll, cast, swing, bow, taut, whip and air are in kage_yamigama_parts.py.
"""
from characters.kage import CHARACTER as KAGE
from characters.kage_finishers import join, pose, span
from characters.kage_heavy import techniques
from characters.kage_mizuchi import AIR, AXE, CROUCH, CUT, SHIELD, TUCKED
from characters.kage_yamigama_arts import CLIPS as ARTS
from characters.shiden import clip
from moves_body import CLIPS as BODY, laid
from moves_unarmed import CLIPS as HAND

# Kage's own None would keep each source's turn. The packs need turning into his stance (stance.py).
BASE = {k:v for k,v in KAGE.items() if k!='stance'}

MAGIC = 'Pro Magic Pack/Standing '
IDLE = 'Pro Magic Pack/standing idle 02'
HOOK2, HOOK3 = (MAGIC+'1H Magic Attack 0'+n for n in '23')
AREA = MAGIC+'2H Magic Area Attack 01'
SWIPE = 'Unarmed/Mutant Swiping'
SLASH2 = SHIELD+'slash (2)'
M = 49          # mm to the game's metre, for the lengths of the chain


def arms(ru, rf, rw, lu, lf, lw):
    """Both arms aimed in the picture plane, by source time: upper arm, forearm and weight, right then left."""
    return dict(RightArm=(ru,rw), RightForeArm=(rf,rw), LeftArm=(lu,lw), LeftForeArm=(lf,lw))


# The arms at rest: the right fist by his ear, the left one low ahead of him.
RIGHT, RIGHTF, LEFT, LEFTF = -166, 74, -58, -14
STAND = arms(RIGHT,RIGHTF,.93,LEFT,LEFTF,.93)


def held(key, table, blade, **more):
    """One of his empty-handed clips with the sickle kept up behind him and the chain in his other hand."""
    return dict({k:v for k,v in table[key].items() if k!='moves'}, blade=blade, **more)


# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(102,180,fling=0)

CLIPS = {
    'Idle': dict(source=IDLE, frames=[1,5,9,13,10,6], blade=[100,101,103,104,103,101], loop=True, fps=12, cancel=0,
                 stand=dict(front=24, back=25, reach=.975, flat=True), bend=dict(Spine=2), point=STAND),
    # The loose end follows the step half a beat late. His right elbow absorbs the bob of the sickle.
    'Walk': dict(source=MAGIC+'Walk Forward', frames=[1,5,9,13,17,21,25,30], blade=[108,112,110,104,100,104,110,112], loop=True, cancel=0, period=34,
                 point=arms(RIGHT,[72,76,78,75,71,68,67,69],.94,[-58,-54,-50,-52,-58,-62,-66,-64],LEFTF,.94),
                 cast=[19,19,20,19,19,19,20,19], swing=[-100,-94,-84,-78,-82,-92,-102,-106], bow=[-1,-2,-2,0,1,2,2,0]),
    # Bent low, the crescent out behind him and the chain streaming.
    'Run': dict(source=MAGIC+'Run Forward', frames=[1,4,7,10,13,16,19], blade=[154,160,166,160,154,158,164], loop=True, cancel=0, period=22, bend=dict(Spine=16),
                roll=1, point=arms(-150,[-170,-176,-180,-176,-170,-174,-178],.9,-84,[-8,-2,4,0,-6,-14,-12],.85),
                cast=[21,22,21,20,21,22,21], swing=[-122,-128,-124,-116,-112,-118,-124], bow=[3,2,1,2,4,5,4]),
    # The chain drawn tight from the high fist to the low one, the crescent hooked over it.
    'Block': dict(source=[(0,IDLE,1),(6,MAGIC+'Block Idle',1),(30,MAGIC+'Block Idle',30)], frames=[0,3,6,12], blade=[100,92,66,66], cancel=0, taut=[0,.6,1,1],
                  stand=dict(front=24, back=23, reach=.95, flat=True),
                  bend=dict(Spine=[2,8,14,14]), point=arms([RIGHT+360,120,28,28],[RIGHTF,80,62,62],.95,[LEFT,-50,-52,-52],[LEFTF,-22,-34,-34],.95)),
    'Parry': dict(source=[(0,MAGIC+'Block Idle',1),(20,MAGIC+'Block Idle',20),(30,IDLE,5)], frames=[0,2,5,9,18,30], blade=[66,28,40,60,84,100], cancel=3, settle=True, taut=[1,1,1,.9,.4,0],
                  stand=dict(front=25, back=23, reach=.95, flat=True),
                  bend=dict(Spine=[14,20,18,14,8,2]), point=arms([28,2,6,14,110,RIGHT+360],[62,30,36,46,84,RIGHTF],.95,[-52,-24,-30,-40,-52,LEFT],[-34,12,4,-10,-14,LEFTF],.95)),
    # Reaper's Snare: the chain hauled tight across him, from the crescent low behind to the leading fist high ahead.
    'IronGuard': clip([0,4,7,10,13,16,20,26], moves=['chain.counterGuard'], source=[(0,IDLE,1),(4,MAGIC+'Block Idle',5),(16,MAGIC+'Block Idle',20),(26,IDLE,3)], cancel=6, settle=True,
                      stand=dict(front=26, back=25, reach=.95, flat=True), taut={0:0,4:1,16:1,26:0}, bend=dict(Spine={0:2,4:10,16:10,26:2}),
                      point=arms({0:RIGHT,4:-150,16:-150,26:RIGHT},{0:RIGHTF,4:204,16:204,26:RIGHTF},.95,{0:LEFT,4:14,16:14,26:LEFT},{0:LEFTF,4:36,16:36,26:LEFTF},.95),
                      blade={0:100,4:206,16:208,26:100}),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[104,128,140,134,116,102], cancel=4, settle=True, stand=dict(front=20, back=25, reach=.96),
                      bend=dict(Spine=[0,-18,-26,-20,-8,2]), point=arms(RIGHT,RIGHTF,[.9,.6,.5,.6,.8,.93],LEFT,LEFTF,[.9,.4,.3,.4,.8,.93])),
    'Crouch': dict(source='Pro Magic Pack/Crouch Idle', frames=[1,8,15,22,29,36], blade=[100,101,102,102,101,100], loop=True, fps=12, cancel=0,
                   point=arms(RIGHT,RIGHTF,.93,-46,-6,.93)),
    'Jump': dict(BODY['Jump'], blade=[106,116,132,138,125,114,100], air=True,
                 point=dict(BODY['Jump']['point'], **arms(RIGHT,[74,70,64,58,62,68,74],.95,[-58,-46,-32,-18,-34,-62,-58],LEFTF,.93)),
                 cast=[19,21,21,20,19,19,19], swing=[-90,-110,-128,-104,-64,-78,-90], bow=[0,3,4,5,4,-2,0]),
    'BackStep': dict(moves=['backflip'], source='Agile/Standing Dodge Backward', frames=[3,8,12,17,22,28,36,48], blade=[100,92,88,86,88,92,96,100], cancel=6, settle=True,
                     point=arms(RIGHT,RIGHTF,.85,-40,0,.85)),
    # His own fall and rise. The crescent goes down with the hand and lies along his side.
    'Death': dict(BODY['Death'], blade=FALLS['Death']),
    'Launched': dict(BODY['Launched'], blade=FALLS['Launched']),
    'GetUp': dict(BODY['GetUp'], moves=[], blade=FALLS['GetUp'],
                  point=dict(BODY['GetUp']['point'], **arms(RIGHT,RIGHTF,[0]*6+[.25,.55,.85,.93],LEFT,LEFTF,[0]*6+[.25,.55,.85,.93]))),

    # ---- the sickle, close in
    # Reaping Hook: from behind his ear, level across the chest and round the foe.
    'chain.reap': clip([11,13,15,17,21,24,27,31,37,41], source=[(9,SLASH2,9),(25,SLASH2,25),(41,IDLE,5)], kind='slash', strikes=[4], cancel=6, stance_yaw={11:50,17:56,21:28,24:24,41:50}, chest_yaw={11:46,17:58,21:22,24:14,41:43},
                       bend=dict(Spine={9:0,17:-6,21:12,24:14,41:2}),
                       point=arms({9:190,17:172,21:-8,24:-16,31:-60,41:RIGHT},{9:90,17:128,21:4,24:-6,31:20,41:RIGHTF},.95,{9:LEFT,17:-34,21:-120,24:-130,41:LEFT},{9:LEFTF,17:0,21:-80,24:-90,41:LEFTF},.9),
                       blade={9:110,17:150,21:6,24:-20,27:-12,31:30,37:88,41:100}),
    # Rising Reap: the hook turned up and torn from the deck through the chin.
    'chain.reapUp': clip([9,13,15,17,25,29,33,41,49,55], source=[(9,HOOK3,9),(41,HOOK3,41),(55,IDLE,5)], kind='slash', strikes=[4], cancel=7, roll={9:0,13:1,29:1,41:1,55:0},
                         bend=dict(Spine={9:4,17:18,25:0,29:-14,41:-8,55:2}),
                         point=arms({9:-160,17:-138,25:-18,29:46,41:60,55:194},{9:80,17:210,25:384,29:440,41:450,55:434},.95,{9:LEFT,17:-30,25:-110,29:-130,55:LEFT},{9:LEFTF,17:0,25:-60,29:-80,55:LEFTF},.9),
                         blade={9:-240,13:-170,17:-120,25:16,29:72,41:92,55:100}),
    # Reaper's Reply: the snare let go and the whole body thrown round after the hook.
    'chain.counterReap': clip([10,16,19,22,26,38,46], source=[(10,SWIPE,10),(28,SWIPE,28),(46,IDLE,5)], kind='spin', strikes=[1], cancel=5, stance_yaw={10:56,16:20,22:4,26:4,46:50}, chest_yaw={10:60,16:14,22:-14,26:-14,46:43},
                              bend=dict(Spine={10:-4,16:16,26:18,46:2}),
                              point=arms({10:170,16:4,22:-24,26:-30,38:-100,46:RIGHT},{10:130,16:10,22:-20,26:-30,38:20,46:RIGHTF},.95,{10:-20,16:-130,26:-150,46:LEFT},{10:0,16:-100,26:-120,46:LEFTF},.9),
                              blade={10:140,16:14,22:-20,26:-30,38:50,46:100}),
    # Shadow Hook Lunge: he runs in under his own blade and hangs the hook in them.
    'chain.dashHook': clip([0,3,5,6,10,13,16,21,26,31], source=[(0,MAGIC+'Run Forward',4),(6,MAGIC+'Run Forward',7),(10,CUT,26),(16,CUT,30),(31,IDLE,5)], kind='slash', strikes=[4], cancel=6, stand=dict(front=34, back=33, reach=.97),
                           stance_yaw={0:30,6:44,10:22,13:20,31:50}, chest_yaw={0:30,6:46,10:14,13:10,31:43}, bend=dict(Spine={0:14,6:10,10:26,13:30,31:2}),
                           point=arms({0:200,6:130,10:-6,13:-34,21:-100,31:RIGHT},{0:60,6:110,10:-12,13:-44,21:0,31:RIGHTF},.95,{0:LEFT,6:-50,10:-140,13:-150,31:LEFT},{0:LEFTF,6:-20,10:-120,13:-140,31:LEFTF},.9),
                           blade={0:110,6:128,10:14,13:-30,21:20,31:100},
                           cast={0:19,13:19,21:16,24:16,31:19}, swing={0:-115,6:-118,13:-128,21:-112,26:-76,31:-90}),
    # Ground Hook: bowed right over, the point through whoever lies there.
    'chain.groundHook': clip([22,24,26,28,36,40,43,46,55,62,70], source=AREA, kind='slash', strikes=[4], cancel=7, stance_yaw={22:50,28:46,36:36,46:36,70:50}, chest_yaw={22:46,28:46,36:30,46:30,70:43},
                             point=arms({22:150,28:112,36:-24,40:-52,46:-56,55:-110,70:RIGHT},{22:100,28:96,36:-30,40:-66,46:-70,55:0,70:RIGHTF},.95,{22:LEFT,28:-20,36:-120,46:-130,70:LEFT},{22:LEFTF,28:10,36:-90,46:-100,70:LEFTF},.9),
                             bend=dict(Spine={22:0,28:-10,36:-4,46:-8,70:2}), blade={22:110,28:128,36:10,40:-24,46:-28,55:30,70:100}),

    # ---- the chain, from his left fist
    # Iron Whip Lash: one turn of the weight behind his shoulder, then the whole chain in a line.
    'chain.lash': clip([1,3,5,7,9,12,14,16,20,26,32,38], source=[(1,CUT,1),(8,CUT,8),(16,CUT,13),(38,IDLE,5)], kind='thrust', strikes=[5], cancel=8,
                       stance_yaw={1:50,8:40,12:66,14:68,38:50}, chest_yaw={1:43,8:30,12:70,14:72,38:43}, stand=dict(front=33, back=30, reach=.975), bend=dict(Spine={1:0,8:-8,12:12,14:14,26:6,38:2}),
                       point=dict(arms(RIGHT,RIGHTF,.93,{1:LEFT,3:64,8:84,12:-2,14:-6,20:-30,26:-70,38:LEFT},{1:LEFTF,3:96,8:104,12:2,14:-2,20:0,26:20,38:LEFTF},.97), LeftShoulder=({1:0,12:0,14:0,38:0},{1:0,8:0,12:.9,14:.9,26:.4,38:0})),
                       blade={1:100,8:112,12:118,14:118,38:100}, cast={1:19,3:22,5:24,7:29,9:40,12:1.46*M,14:1.46*M,16:65,20:42,26:23,32:19,38:19},
                       swing={1:-90,3:-152,5:-206,7:-256,9:-304,12:-358,14:-362,16:-368,20:-380,26:-420,32:-464,38:-450}, bow={1:0,3:5,7:9,9:8,12:0,14:0,16:-3,20:-10,26:-6,32:2,38:0}, whip=1),
    # The longer turn has time for a full orbit over the shoulder before the descending cast.
    'chain.cyclone': clip([1,3,5,7,9,11,13,15,17,20,24,26,30,34,40,46], source=[(1,CUT,1),(15,CUT,8),(24,CUT,13),(46,IDLE,5)],
                          kind='slash', strikes=[9], cancel=13, stand=dict(front=33, back=30, reach=.975),
                          stance_yaw={1:50,15:38,20:66,24:68,46:50}, chest_yaw={1:43,15:30,20:70,24:72,46:43},
                          bend=dict(Spine={1:0,15:-10,20:10,24:18,34:6,46:2}),
                          point=arms(RIGHT,RIGHTF,.93,{1:LEFT,7:38,15:66,20:6,24:-14,34:-70,46:LEFT},{1:LEFTF,7:80,15:112,20:8,24:-12,34:18,46:LEFTF},.97),
                          blade={1:100,15:122,24:118,46:100}, cast={1:19,7:25,15:32,17:39,20:1.55*M,24:1.55*M,26:65,30:42,34:26,40:19,46:19},
                          swing={1:-90,7:-320,13:-534,15:-574,17:-611,20:-701,24:-732,30:-752,34:-778,40:-823,46:-810},
                          bow={1:0,7:5,15:9,17:10,20:2,24:0,26:-5,30:-10,34:-7,40:3,46:0}, whip=1),
    # Reaper's Pull & Gut-Rend: thrown over the top, hauled home with the foe on it, and the hook torn up to meet them.
    'chain.pull': clip([1,4,6,7,10,13,15,17,21,24,27,33,38,42], source=[(1,CUT,1),(7,CUT,8),(13,CUT,13),(17,HOOK3,17),(21,HOOK3,25),(24,HOOK3,29),(28,HOOK3,33),(42,IDLE,5)], kind='slash', strikes=[4,8], cancel=11,
                       stance_yaw={1:50,7:40,10:64,13:66,17:50,21:26,24:20,42:50}, chest_yaw={1:43,7:32,10:68,13:70,17:46,21:18,24:10,42:43}, bend=dict(Spine={1:0,7:-12,10:12,13:12,17:20,21:0,24:-12,33:-6,42:2}),
                       point=dict(arms({1:RIGHT,13:RIGHT,17:-140,21:-16,24:44,33:70,42:194},{1:RIGHTF,13:RIGHTF,17:210,21:386,24:438,33:456,42:434},.95,{1:LEFT,4:110,7:120,10:8,13:-6,17:-120,21:-160,24:-164,33:-120,42:LEFT},{1:LEFTF,4:112,7:118,10:14,13:-2,17:-10,21:-30,24:-40,33:-20,42:LEFTF},.97),
                                  LeftShoulder=({1:0,42:0},{1:0,7:0,10:.9,13:.9,17:0,42:0})),
                       roll={1:0,13:0,17:1,33:1,42:0}, blade={1:-260,7:-252,13:-250,17:-116,21:16,24:70,33:90,42:100},
                       cast={1:19,4:24,7:31,10:1.5*M,13:1.5*M,15:54,17:28,21:18,42:19}, swing={1:-90,4:-180,7:-248,10:-352,13:-364,15:-378,17:-400,21:-446,24:-468,33:-438,42:-450}, bow={1:0,4:7,7:10,10:4,13:0,17:-8,21:0,42:0}, whip={1:1,15:1,17:0,42:0}),
    # Ankle Snare Lash: sunk to the deck, the weight skimming it.
    'chain.graveHook': clip([0,2,4,5,9,12,14,17,23,30], source=[(0,CROUCH,9),(3,CROUCH,3),(5,CROUCH,1),(12,CROUCH,3),(30,IDLE,5)], kind='low', strikes=[4], cancel=7,
                            stance_yaw={0:50,5:42,9:66,12:68,30:50}, chest_yaw={0:46,5:36,9:72,12:74,30:43}, bend=dict(Spine={0:6,5:14,9:28,12:30,17:18,30:2}),
                            point=dict(arms(RIGHT,{0:RIGHTF,9:62,12:62,30:RIGHTF},.95,{0:LEFT,3:-150,5:-164,9:-38,12:-42,17:-60,30:LEFT},{0:LEFTF,3:-170,5:-182,9:-26,12:-28,17:-10,30:LEFTF},.97), LeftShoulder=({0:0,30:0},{0:0,5:0,9:.8,12:.8,23:.3,30:0})),
                            blade={0:100,5:104,9:112,12:114,30:100}, cast={0:19,3:22,5:24,9:1.22*M,12:1.22*M,17:40,23:22,30:19}, swing={0:-90,3:-160,5:-176,9:-366,12:-368,17:-380,23:-430,30:-450}, bow={0:0,5:-7,9:0,12:0,17:8,23:3,30:0}, whip=1),
    # Crescent Snatch: both arms go up, the hook past the chin and the weight out at the sky.
    'chain.crescentLift': clip([13,16,18,20,25,28,30,31,36,40,44], source=[(13,AREA,13),(31,AREA,31),(44,IDLE,5)], kind='slash', strikes=[4], cancel=7, roll={13:0,17:1,31:1,36:1,44:0},
                               stance_yaw={13:50,20:44,25:52,28:54,44:50}, chest_yaw={13:44,20:38,25:56,28:58,44:43}, bend=dict(Spine={13:6,20:20,25:-6,28:-14,36:-6,44:2}),
                               point=dict(arms({13:-160,20:-128,25:-30,28:64,36:86,44:194},{13:80,20:236,25:370,28:448,36:456,44:434},.95,{13:LEFT,20:-120,25:34,28:44,36:0,44:LEFT},{13:LEFTF,20:-100,25:48,28:52,36:20,44:LEFTF},.97), LeftShoulder=({13:0,44:0},{13:0,20:0,25:.8,28:.8,36:.3,44:0})),
                               blade={13:-240,17:-150,20:-110,25:14,28:84,36:98,44:100}, cast={13:18,17:19,20:20,25:1.4*M,28:1.4*M,31:50,36:26,44:19}, swing={13:-90,20:-138,25:36,28:54,31:50,36:10,44:-90}, bow={13:0,20:-6,25:0,28:0,31:-8,36:-6,44:0}, whip=1),

    # ---- fists and boots, the sickle kept up out of the way
    # The leading fist, wrapped in chain.
    'chain.jab': clip([1,4,4,7,9,9,14,20], source=IDLE, kind='palm', strikes=[3], cancel=5, limb=('LeftHand',.27), stand=dict(front=28, back=25, reach=.975, flat=True),
                      stance_yaw={1:50,4:44,7:62,9:64,20:50}, chest_yaw={1:43,4:32,7:74,9:76,20:43}, bend=dict(Spine={1:0,4:-6,7:12,9:12,20:2}),
                      point=dict(arms(RIGHT,RIGHTF,.93,{1:LEFT,4:-110,7:2,9:0,14:-40,20:LEFT},{1:LEFTF,4:60,7:4,9:2,14:0,20:LEFTF},.97), LeftShoulder=({1:0,20:0},{1:0,4:0,7:.9,9:.9,14:.4,20:0})), blade={1:100,4:104,9:110,20:100}),
    'chain.crouchJab': clip([0,2,2,5,7,7,11,16], source=[(0,CROUCH,6),(5,CROUCH,2),(16,CROUCH,14)], kind='palm', strikes=[3], cancel=5, limb=('LeftHand',.27),
                            stance_yaw={0:50,2:44,5:62,7:64,16:50}, chest_yaw={0:43,2:34,5:72,7:74,16:43}, bend=dict(Spine={0:4,2:2,5:18,7:18,16:4}),
                            point=dict(arms(RIGHT,RIGHTF,.93,{0:LEFT,2:-110,5:-4,7:-6,11:-40,16:LEFT},{0:LEFTF,2:50,5:0,7:-2,11:0,16:LEFTF},.97), LeftShoulder=({0:0,16:0},{0:0,2:0,5:.9,7:.9,11:.4,16:0})), blade={0:100,2:104,7:110,16:100}),
    # The butt ring driven into the face, the crescent swept back over his arm.
    'chain.hilt': clip([9,15,15,21,24,24,33,42], source=[(9,HOOK2,9),(28,HOOK2,28),(42,IDLE,5)], kind='palm', strikes=[3], cancel=5, limb=('RightHand',.27),
                       point=dict(arms({9:-170,15:-172,21:4,24:2,33:-120,42:RIGHT},{9:60,15:30,21:16,24:14,33:60,42:RIGHTF},{9:.93,15:.93,21:.9,24:.9,42:.93},{9:LEFT,15:-40,21:-110,24:-114,42:LEFT},{9:LEFTF,15:0,21:-70,24:-74,42:LEFTF},.9)),
                       roll={9:0,15:1,24:1,24.5:0,42:0}, weapon_yaw={9:0,15:-26,24:-30,33:0,42:0}, blade={9:120,15:176,21:190,24:192,33:128,42:100}),
    'chain.kick1': held('HighKick',HAND,[112,140,158,170,170,140,104], moves=['chain.kick2','chain.backKick'], point=arms(RIGHT,[RIGHTF,110,140,150,150,110,RIGHTF],[.9,.9,.9,.9,.9,.9,.93],LEFT,LEFTF,[.7,.3,.3,.3,.3,.6,.9])),
    'chain.pushKick': held('FrontKick',HAND,[104,110,124,126,122,112,102], point=arms(RIGHT,RIGHTF,.8,LEFT,LEFTF,.6)),
    'chain.sweep': dict(held('Sweep',HAND,[108,124,136,140,140,132,116,102]), point=dict(HAND['Sweep']['point'],**arms(RIGHT,RIGHTF,.85,-40,0,.8))),

    # ---- in the air
    'chain.airJab': clip([17,21,21,31,33,33,37,41], source=AIR, kind='palm', strikes=[3], cancel=5, settle=False, ground='body', air=True, limb=('LeftHand',.27),
                         stance_yaw={17:44,21:40,31:58,41:54}, chest_yaw={17:44,21:34,31:70,41:60}, bend=dict(Spine={17:-4,21:-8,31:14,33:16,41:8}),
                         point=dict(arms(RIGHT,RIGHTF,.93,{17:60,21:80,31:-22,33:-28,41:-40},{17:90,21:110,31:-18,33:-24,41:-20},.97), LeftShoulder=(0,{17:0,21:0,31:.9,41:.6}), **TUCKED), blade={17:104,21:110,31:116,41:108}),
    'chain.airKick': held('DropKick',HAND,[104,112,116,122,122,124,118,108,102], air=True, point=arms(RIGHT,RIGHTF,[.8,.6,.5,.5,.5,.5,.5,.8,.9],LEFT,LEFTF,[.5,.3,.2,.2,.2,.2,.3,.7,.9])),
    # Moon Hook: hook and weight come down together.
    'chain.airReap': clip([19,22,25,31,33,35,37,41], source=AIR, kind='slash', strikes=[3], cancel=5, settle=False, ground='body', air=True, stance_yaw={19:44,25:40,31:50,41:48}, chest_yaw={19:44,25:36,31:52,41:50},
                          bend=dict(Spine={19:-4,25:-12,31:14,33:18,41:10}),
                          point=dict(arms({19:170,25:140,31:-14,33:-40,41:-60},{19:120,25:120,31:-20,33:-50,41:-20},.95,{19:16,25:32,31:-22,33:-28,41:-40},{19:48,25:56,31:-20,33:-26,41:-10},.97), LeftShoulder=(0,{19:0,25:0,31:.9,41:.6}), **TUCKED),
                          blade={19:110,25:136,31:0,33:-34,41:-10}, cast={19:18,25:24,31:.78*M,33:.78*M,37:36,41:22}, swing={19:-90,22:-164,25:-244,31:-386,33:-394,37:-410,41:-438}, bow={19:0,25:7,31:0,33:0,37:-7,41:0}, whip=1),
    # Shadow Fall: chain and hook hung straight down under him, and he falls after them.
    'chain.shadowFall': clip([23,27,31,33,34,35,37,39], source=AIR, kind='thrust', strikes=[2], cancel=6, settle=False, ground='body', air=True, stance_yaw=46, chest_yaw=48, bend=dict(Spine={23:0,31:24,39:26}),
                             point=dict(arms({23:-60,27:-20,31:-108,39:-110},{23:20,27:0,31:-96,39:-98},.95,{23:LEFT,27:-10,31:-62,39:-64},{23:LEFTF,27:10,31:-70,39:-72},.95),
                                        RightUpLeg=(-30,.9), RightLeg=(-140,.9), LeftUpLeg=(-14,.9), LeftLeg=(-130,.9)),
                             blade={23:60,27:20,31:-78,39:-84}, cast={23:18,27:22,31:.93*M,39:.93*M}, swing={23:-90,27:-60,31:-84,35:-89,39:-86}, bow={23:0,27:4,31:0,39:0}, whip=1),

    # The left hand lets fly past its own chain. The game draws the knife.
    'Kunai': dict(moves=['kunai'], source=IDLE, kind='palm', frames=[1,4,6,8,13], blade=[100,104,106,106,102], strikes=[1], cancel=4, limb=('LeftHand',.27), stand=dict(front=24, back=25, reach=.97, flat=True),
                  point=arms(RIGHT,RIGHTF,.93,[212,-24,-22,-52,LEFT],[196,14,14,0,LEFTF],[1,1,1,1,.93])),
}

JUMP = AXE+'jump'


def finisher(clips):
    """
    A sub-boss's knockout with the chain sickle (FinisherChainExecution, Finishers.cs): 75 exposures, 5 seconds.

    Reaper's Pull, the weight over the top and the foe hauled in on it (5); Rising Reap (14); round on his heel and Reaper's Reply back across
    (22); the Iron Whip Lash at its temple (31). The hook set in it and the chain hauled taut, then over the top of it in a forward somersault,
    the hook and the weight coming down together through it on the way (51), and down low behind it, his back to it, while it stands; it falls
    six exposures later (Finishers.cs). He whips the chain clean and stands. The game gives the height (ground='body' in the air).
    """
    return join(
        span(clips, 'chain.pull', 0, 4, 6),
        span(clips, 'chain.pull', 5, 7, 3),
        span(clips, 'chain.reapUp', 0, 4, 6),
        span(clips, 'chain.reapUp', 5, 6, 2),
        span(clips, 'chain.counterReap', 0, 1, 6),
        span(clips, 'chain.counterReap', 2, 3, 2),
        span(clips, 'chain.lash', 0, 5, 7),
        span(clips, 'chain.lash', 6, 9, 5),
        # the hook set in the foe and the chain drawn tight between his fists
        span(clips, 'IronGuard', 1, 3, 4),
        # down on his heels, up and over the top of it, head down above it
        pose(JUMP, [9, 13, 16, 19, 22, 24], ground=['foot']+['body']*5, air=[0]+[1]*5, blade=[206, 190, 160, 120, 90, 60],
             point=dict(TUCKED, **arms(RIGHT, RIGHTF, .6, LEFT, LEFTF, .6)), bend=dict(Hips=[0, 20, 60, 110, 150, 175]),
             cast=[22, 30, 40, 50, 50, 46], swing=[-60, -30, 0, 40, 80, 100], bow=[4, 6, 4, 2, 0, 0], taut=[1, .8, .6, .4, .2, 0]),
        # the hook and the weight down through it together
        span(clips, 'chain.airReap', 0, 3, 5, ground='body', air=1, bend=dict(Hips=[190, 210, 235, 260, 285])),
        # turning on over, and down low behind it, his back to it
        pose(JUMP, [33, 37, 41, 45], ground=['body']*3+['foot'], air=[1, 1, 1, 0], blade=[-30, -40, -50, -60], point=TUCKED, bend=dict(Hips=[310, 335, 352, 360]),
             cast=[36, 30, 24, 20], swing=[-120, -140, -160, -170], bow=[0, 2, 4, 4]),
        # (the somersault's whole turn stays on his hips from here: back to none would spin him round the other way)
        pose(CROUCH, [1, 1, 1, 2, 2], blade=[-60, -62, -64, -64, -60], bend=dict(Hips=360, Spine=[20, 22, 22, 20, 18]),
             point=arms(RIGHT, RIGHTF, 0, -150, -40, .8), cast=20, swing=[-170, -172, -175, -175, -170], bow=4),
        # the chain whipped clean in one turn, and up
        pose(CROUCH, [2, 3, 5, 8, 11, 14], blade=[-60, -20, 20, 60, 80, 96], cast=[19, 40, 64, 64, 40, 20], bend=dict(Hips=360),
             swing=[-170, -260, -360, -440, -500, -540], bow=[0, 6, 2, 0, -4, 0], whip=[0, 1, 1, 1, 1, 0]),
        pose(CROUCH, [14, 15, 16, 17, 17, 17, 17, 17], blade=[98, 99, 100, 100, 100, 100, 100, 100], point=STAND, swing=-540, bend=dict(Hips=360)),
        kind='slash', strikes=[5, 14, 22, 31, 51], cancel=74)


CLIPS['FinisherChainExecution'] = finisher(CLIPS)

# Clips of his own set with both hands free: the throw, the grab that misses, the roll.
# The other knockout finishers are drawn with empty hands, as the throw is: a sub-boss gets the punches where his set has no FinisherChainExecution.
BORROWS = {'Throw': ['throw'], 'Grab': ['throwWhiff'], 'Roll': ['roll'],
           'FinisherLegCombo': [], 'FinisherSpinKick': [], 'FinisherKnockoutBlow': [], 'FinisherPunchBarrage': []}

# His own three kicks (KageArts.cs), the sickle riding along in his right hand and the chain hanging from the left
CLIPS.update(techniques([112,130,150,165,172,174,172,166,150,126,112,104,100], [110,130,150,165,170,172,172,172,166,150,126,108,100], [106,118,134,148,156,156,152,142,126,110,100], hands=None))

# His own arts: the lasso, the tether wheel, the shadow reap and Reaper's Requiem (kage_yamigama_arts.py)
CLIPS.update(ARTS)

CHARACTER = dict(BASE, id='KageYamigama', clips=CLIPS, leaps=(*KAGE['leaps'],'chain.lasso'), borrow=BORROWS, lender='KageCombat', canvas=1.8, out='kage-yamigama-render', dest='KageYamigama',
                 manifest='kage_yamigama_anims.json', dress=('characters.kage_yamigama_parts','Yamigama'),
                 weapon=dict(model='reaper_sickle', hilt=(8,0), tip=(29.5,-19.5)))
