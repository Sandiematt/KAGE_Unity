"""Kage with Hibari, the jitte (SAN-319): upright and close, the forked rod short in his right hand and the left one open ahead of him. He gives no ground and
takes none he does not need: a flick at the wrist, a straight arm at the ribs, and whoever swings high at him finds the fork there.

He must not read as the katana with another picture, so nothing here is a cut with two hands. The rod is a hand's length of iron: it taps, pokes, hooks and
hammers, and his free palm does as much of the work. His feet stay where they are in every blow but two (STAND): the long thrust and the
change of sides, whose steps are worked out against the way the game carries him.

The model, the open hand (palm) and the tassel are in kage_hibari_parts.py. The moves, their frames and their cues: docs/weapon-moves/hibari.md.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from characters.shiden import clip as timed, each
from moves_body import laid

STAB, STEP, BAYONET = 'Agile/Stabbing', 'Agile/Thrust Slash', 'Polearm/Bayonet Stab'
CROUCH = AXES+'crouch to standing idle'
AIR = GREAT+'jump attack'

FRONT, BACK = 21, 19                    # mm from his hips to each foot
STAND = dict(front=FRONT, back=BACK, reach=.965, flat=True)
CARRY = 26                              # how the rod rises before him


def clip(frames, **fields):
    """shiden.py's clip, whose stand may have its numbers by source time as well."""
    spec = timed(frames,**fields)
    if 'stand' in spec:
        spec['stand'] = {k:each(frames,v) if isinstance(v,dict) else v for k,v in spec['stand'].items()}
    return spec


def low(reach, **more):
    """His feet where the stance has them, his knees bent: reach by source time, 1 a straight leg."""
    return dict(front=FRONT, back=BACK, reach=reach, flat=True, **more)


def arms(ru, rf, rw=.95, lu=None, lf=None, lw=.95):
    """Both arms aimed in the picture plane: upper arm, forearm and weight, right then left. Left out, the left one is his check."""
    return dict(RightArm=(ru,rw), RightForeArm=(rf,rw), LeftArm=(LU if lu is None else lu,lw), LeftForeArm=(LF if lf is None else lf,lw))


# The arms at rest: the right fist before the ribs, the left palm out ahead at the height of his chin.
RU, RF, LU, LF = -104, 4, -30, 38
GUARD = arms(RU,RF)
FALLS = laid(CARRY,178,fling=14)        # how the rod goes over with him and comes to rest (moves_body.py)

CLIPS = {
    # ---- how he stands and moves
    'Idle': dict(source=STAB, frames=[1,3,5,7,6,3], blade=[CARRY]*6, loop=True, fps=12, cancel=0, calm=.5, stand=STAND, bend=dict(Spine=2), point=GUARD, palm=1),
    'Walk': dict(source=SHIELD+'walk', frames=[1,5,9,13,17,21,25,29], blade=[26,27,28,27,26,27,28,27], loop=True, cancel=0, period=33, bend=dict(Spine=2), point=GUARD, palm=1),
    # Low and quick, the rod laid back along the forearm out of the wind.
    'Run': dict(source=SHIELD+'run', frames=[2,5,8,11,14,17,20], blade=[150,154,158,154,150,154,158], loop=True, cancel=0, period=22, bend=dict(Spine=6)),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,8,15,22,29,36], blade=[30,31,32,32,31,30], loop=True, fps=12, cancel=0, point=arms(-96,14), palm=1),
    'Jump': dict(source=SHIELD+'jump (2)', frames=[4,7,10,14,18,22,27], blade=[26,44,70,84,60,30,26], cancel=1, settle=True, ground='body', air=True, palm=1,
                 point=arms([RU,-80,-60,-50,-70,-96,RU],[RF,30,54,62,36,10,RF],.95,[LU,-10,10,16,-8,-24,LU],[LF,40,48,50,36,36,LF],.9)),
    # The rod upright before him with the fork at the height of his brow and the prong turned to the foe, the palm behind it.
    'Block': dict(source=SHIELD+'block idle', frames=[1,3,5,7], blade=[34,66,86,88], cancel=0, stand=STAND, bend=dict(Spine=[2,0,-2,-2]), palm=1, roll=[0,90,180,180],
                  point=arms([-90,-50,-22,-20],[10,32,38,40],.95,[LU,-46,-62,-62],[LF,30,24,24])),
    # A blow is met on the rod, and the fork turns it over and down. The bind after a catch shows it too.
    'Parry': dict(moves=['hibari.bind'], source=SHIELD+'impact', frames=[1,4,7,11,16,24], blade=[80,44,-4,-20,2,CARRY], cancel=3, settle=True, stand=STAND, bend=dict(Spine=[-2,-6,8,12,8,2]), palm=1,
                  roll=[180,180,180,180,90,0], point=arms([-6,-4,-30,-46,-76,RU],[52,36,-8,-20,-8,RF],.95,[-62,-60,-40,-34,-32,LU],[24,16,12,16,28,LF])),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], blade=[34,60,84,72,46,CARRY], cancel=4, settle=True, stand=STAND, palm=1,
                      point=arms(RU,RF,[.9,.5,.4,.5,.7,.95],None,None,[.9,.4,.2,.3,.6,.95])),
    'BackStep': approved('BackStep',[26,34,44,48,46,38,30,CARRY],{k:(v[0],.85) for k,v in GUARD.items()},moves=['backflip'],palm=1),
    'Death': approved('Death',FALLS['Death'],{k:([v[0]]*20,[.95,.7,.4,.15]+[0]*16) for k,v in GUARD.items()},palm=[1]*4+[0]*16),
    'Launched': approved('Launched',FALLS['Launched'],palm=1),
    'GetUp': approved('GetUp',FALLS['GetUp'],{k:([v[0]]*10,[0]*6+[.25,.55,.85,.95]) for k,v in GUARD.items()},palm=[0]*7+[1]*3),
    # The rod drops to his hip, and the palm that checks is the hand that throws.
    'Kunai': approved('Kunai',[14,2,0,4,18],dict(RightArm=([-120,-140,-142,-134,RU],.95), RightForeArm=([-4,-14,-16,-10,RF],.95)),moves=['kunai'],stand=STAND),

    # ---- the rod
    # Wrist Check: the hand goes no further than his own chin and comes down on the wrist from there. His palm draws back past it.
    'hibari.check': clip([1,6,10,10,15,17,17,22,31], source=SHIELD+'attack (4)', kind='slash', strikes=[4], cancel=6, stand=STAND, palm={1:1,10:1,31:1},
                         stance_yaw={1:50,10:52,15:40,17:38,31:50}, chest_yaw={1:43,10:48,15:18,17:14,31:43}, bend=dict(Spine={1:2,10:-4,15:10,17:12,31:2}),
                         point=arms({1:RU,6:-76,10:-52,15:-20,17:-24,22:-58,31:RU},{1:RF,6:44,10:74,15:2,17:-8,22:-6,31:RF},.95,{1:LU,10:-24,15:-78,17:-84,31:LU},{1:LF,10:42,15:44,17:42,31:LF}),
                         blade={1:CARRY,6:72,10:116,15:4,17:-14,22:-4,31:CARRY}),
    # Rib Thrust: the same hand straight out of the shoulder, all of the right side behind it.
    'hibari.thrust': clip([14,18,21,21,27,29,29,52,66,78], source=STAB, kind='thrust', strikes=[4], cancel=6, stand=low({14:.965,21:.93,27:.955,29:.955,78:.965}), palm=1,
                          stance_yaw={14:50,21:56,27:22,29:20,78:50}, chest_yaw={14:43,21:54,27:-14,29:-18,52:8,78:43}, bend=dict(Spine={14:2,21:-4,27:12,29:13,78:2}),
                          point=arms({14:RU,18:-128,21:-146,27:-10,29:-10,52:-58,66:-90,78:RU},{14:RF,18:4,21:4,27:-4,29:-4,52:0,78:RF},.97,{14:LU,21:-16,27:-104,29:-112,78:LU},{14:LF,21:20,27:46,29:48,78:LF}),
                          blade={14:CARRY,18:8,21:3,27:-3,29:-3,52:8,78:CARRY}),
    # Backhand: the rod goes round behind his far shoulder with his back half turned, and the hips come forward over the front foot with the whole back opening after them.
    'hibari.backhand': clip([8,12,16,16,24,26,26,34,40,47], source=[(8,STAB,3),(16,SHIELD+'slash',26),(27,SHIELD+'slash',38),(47,SHIELD+'slash',46)], kind='slash', strikes=[4], cancel=7, palm={8:1,16:0,26:0,34:1,47:1},
                            stand=low({8:.965,16:.9,24:.965,26:.965,47:.965},sway={8:0,16:0,24:8,26:8,40:0}),
                            bend=dict(Spine={8:4,16:4,24:-6,26:-8,34:-4,47:2}), stance_yaw={8:50,16:22,24:44,26:50,47:50}, chest_yaw={8:43,16:-26,24:24,26:34,47:43},
                            point=arms({8:-70,12:-30,16:-6,24:-4,26:0,34:-60,47:RU},{8:20,12:110,16:150,24:0,26:4,34:10,47:RF},.95,{8:LU,16:-60,24:-130,26:-140,34:-70,47:LU},{8:LF,16:10,24:-120,26:-140,34:20,47:LF}),
                            blade={8:40,12:120,16:168,24:4,26:-4,34:10,47:CARRY}, weapon_yaw={8:0,16:-40,24:0,26:14,34:0,47:0}),
    # Long Step Thrust: the back foot is brought up, the front one goes out from it, and the rod is at the end of a straight arm as it lands. The back foot follows him in.
    # Where each foot stands is worked out from the steps of HibariMoves.lunge: the one on the deck does not move over it.
    'hibari.lunge': clip([0,3,6,9,12,14,17,17,21,25,28,30], source=[(0,STEP,5),(6,STEP,15),(7,BAYONET,22),(14,BAYONET,29.5),(17,BAYONET,33),(21,STEP,10),(25,STEP,14),(28,STAB,78),(30,STAB,78)], kind='thrust', strikes=[5], cancel=8, palm=1,
                         stand=dict(front={0:21,3:14,6:6.4,9:20,12:30.5,14:25.6,17:25.6,21:25,28:21}, back={0:19,3:17,6:12.3,9:17.2,12:24.6,14:29.5,17:29.5,21:29.5,25:22,28:19}, reach={0:.965,6:.95,14:.99,17:.99,30:.965}),
                         stance_yaw={0:50,6:52,14:22,17:20,30:50}, chest_yaw={0:43,6:48,14:-14,17:-18,24:12,30:43}, bend=dict(Spine={0:2,6:4,14:-8,17:-8,24:0,30:2}),
                         point=arms({0:RU,3:-124,6:-140,9:-146,14:-2,17:-2,24:-74,30:RU},{0:RF,3:4,9:4,14:-3,17:-3,24:0,30:RF},.97,{0:LU,6:-10,9:-18,14:-112,17:-118,30:LU},{0:LF,6:18,9:16,14:24,17:26,30:LF}),
                         blade={0:CARRY,3:12,9:3,14:0,17:0,24:12,30:CARRY}),
    # Fork Catch: up on the straight leg with the fork high ahead, the prong toward the blade that is coming. It is held, then let down.
    'IronGuard': clip([0,3,6,9,12,15,20,26], moves=['hibari.catch'], source=[(0,STAB,1),(3,SHIELD+'block (2)',12),(15,SHIELD+'block (2)',20),(26,STAB,3)], cancel=6, settle=True,
                      stand=low({0:.965,3:.99,15:.985,26:.965}), palm=1, stance_yaw={0:50,3:58,15:58,26:50}, chest_yaw={0:43,3:50,15:50,26:43}, bend=dict(Spine={0:2,3:-6,15:-5,26:2}),
                      point=arms({0:RU,3:14,15:12,20:-40,26:RU},{0:RF,3:66,15:64,20:30,26:RF},.95,{0:LU,3:-66,15:-64,26:LU},{0:LF,3:8,15:10,26:LF}),
                      blade={0:CARRY,3:74,15:70,20:46,26:CARRY}, roll={0:0,3:180,15:180,26:0}),
    # Side Switch: he springs past low, his feet coming together under him and the rod upright before his chest, and he turns to the camera with it. The game turns him to
    # the foe at source time 9 to 10: feet together, chest to the camera and rod upright, the picture is nearly the same mirrored. Then the right foot goes
    # back into the stance on the far side, and the arm out.
    'hibari.turn': clip([0,3,6,9,10,13,16,16,20,22,22,34,46], source=[(0,STEP,8),(9,STEP,17),(10,STEP,71),(16,STEP,78),(18,STAB,22),(20,STAB,27),(46,STAB,78)], kind='thrust', strikes=[8], cancel=10,
                        stand=dict(front={0:21,3:17,6:10,9:5,10:5,13:11,16:21,46:21}, back={0:19,3:19,6:10,9:1,10:1,13:11,16:19,46:19}, reach={0:.965,6:.9,10:.93,16:.95,46:.965}),
                        ground=['foot',2.5,4,2.5,'foot','foot','foot','foot','foot','foot','foot','foot','foot'], palm={0:1,3:0,13:0,16:1,46:1},
                        stance_yaw={0:50,3:62,6:80,9:90,10:90,13:72,16:54,20:22,22:20,46:50}, chest_yaw={0:43,3:60,6:84,9:92,10:92,13:74,16:52,20:-12,22:-16,34:12,46:43}, bend=dict(Spine={0:2,3:14,6:12,9:4,10:2,16:-2,20:12,22:13,46:2}),
                        point=arms({0:RU,3:-70,6:-66,9:-62,10:-62,13:-100,16:-142,20:-10,22:-8,34:-70,46:RU},{0:RF,3:50,6:76,9:84,10:84,13:44,16:4,20:-3,22:-3,34:2,46:RF},.96,
                                   {0:LU,6:-70,9:-84,10:-84,16:-14,20:-108,22:-114,46:LU},{0:LF,6:50,9:70,10:70,16:20,20:44,22:46,46:LF}),
                        blade={0:CARRY,3:56,6:82,9:90,10:90,13:50,16:4,20:-2,22:-2,34:10,46:CARRY}),
    # Ankle Tap: down over both knees where he stands, and the end of the rod across the ankle.
    'hibari.tap': clip([8,12,15,15,19,21,21,28,36,41], source=SHIELD+'slash (5)', kind='low', strikes=[4], cancel=7, stand=low({8:.93,15:.76,19:.7,21:.7,28:.76,41:.93}), palm=1,
                       stance_yaw={8:50,15:54,19:36,21:34,41:50}, chest_yaw={8:43,15:50,19:14,21:8,41:43}, bend=dict(Spine={8:0,15:6,19:16,21:18,28:12,41:0}),
                       point=arms({8:RU,12:-90,15:-80,19:-46,21:-54,28:-74,41:RU},{8:RF,12:40,15:66,19:-30,21:-38,28:-20,41:RF},.95,{8:LU,15:-20,19:-50,21:-56,41:LU},{8:LF,15:40,19:60,21:62,41:LF}),
                       blade={8:CARRY,12:70,15:104,19:-36,21:-42,28:-20,41:CARRY}),
    # Scoop Under the Guard: from between his knees the prong goes in below the elbow and up, with both legs under it.
    'hibari.scoop': clip([0,3,6,6,10,13,14,14,22,31], source=[(0,CROUCH,12),(3,CROUCH,6),(6,CROUCH,3),(14,CROUCH,14),(31,STAB,3)], kind='slash', strikes=[4], cancel=8,
                         stand=low({0:.93,3:.8,6:.74,10:.93,13:.995,14:.998,22:.985,31:.965}), palm=1, stance_yaw={0:50,6:56,10:36,14:30,31:50}, chest_yaw={0:43,6:54,10:14,14:4,31:43},
                         bend=dict(Spine={0:4,6:20,10:4,14:-8,22:-4,31:2}),
                         point=arms({0:RU,3:-116,6:-122,10:-22,13:22,14:34,22:-10,31:RU},{0:RF,3:-70,6:-84,10:2,13:44,14:56,22:36,31:RF},.95,{0:LU,6:-40,10:-90,14:-110,31:LU},{0:LF,6:10,10:0,14:-10,31:LF}),
                         blade={0:CARRY,3:-28,6:-44,10:14,13:58,14:72,22:56,31:CARRY}),
    # Descending Butt Strike: the fist goes up behind his ear and comes down like a hammer, the butt first and the rod back over his shoulder.
    'hibari.drop': clip([17,22,24,24,31,33,33,37,41], source=AIR, kind='palm', strikes=[4], cancel=6, settle=False, ground='body', air=True, limb=('RightHand',.6), palm=1,
                        stance_yaw={17:44,24:46,31:28,41:36}, chest_yaw={17:44,24:52,31:-4,33:-8,41:30}, bend=dict(Spine={17:0,24:-12,31:16,33:20,41:12}),
                        point=dict(arms({17:-60,22:60,24:92,31:-10,33:-24,41:-60},{17:40,22:104,24:128,31:-24,33:-42,41:-10},.96,{17:0,24:22,31:-84,41:-40},{17:40,24:50,31:10,41:30},.9),
                                   RightUpLeg=(-28,.9), RightLeg=(-122,.9), LeftUpLeg=(-52,.9), LeftLeg=(-118,.9)),
                        blade={17:60,22:140,24:172,31:150,33:134,37:100,41:60}),

    # ---- the free hand and the butt
    # Palm Check: the open left hand in the face of whoever comes in, the rod kept back.
    'PalmCheck': clip([1,3,3,7,10,10,24,31], moves=['jab'], source=SHIELD+'casting (2)', kind='palm', strikes=[3], cancel=5, limb=('LeftHand',.27), stand=STAND, palm=1,
                      stance_yaw={1:50,3:42,7:64,10:66,31:50}, chest_yaw={1:43,3:28,7:64,10:66,31:43}, bend=dict(Spine={1:2,3:-4,7:10,10:11,31:2}),
                      point=arms({1:RU,7:-140,10:-142,31:RU},{1:RF,7:-14,10:-16,31:RF},.95,{1:LU,3:-74,7:-10,10:-12,24:-22,31:LU},{1:LF,3:70,7:14,10:12,24:26,31:LF},.97), blade={1:CARRY,7:4,10:2,31:CARRY}),
    # Stepping Palm: the front foot goes out with the hand and the back one follows, as in the long thrust.
    'StepPalm': clip([0,2,4,7,9,9,13,17,20,22], moves=['lunge'], source=[(0,STAB,3),(1,BAYONET,22),(7,BAYONET,29.5),(9,BAYONET,31),(13,STEP,10),(17,STEP,14),(20,STAB,78),(22,STAB,78)], kind='palm', strikes=[3], cancel=5,
                     limb=('LeftHand',.27), palm=1, stand=dict(front={0:21,2:22,4:25,7:23,9:23,13:22.5,20:21}, back={0:19,2:21,4:24,7:27.4,9:27.4,13:27.4,17:23,20:19}, reach={0:.965,7:.995,9:.995,20:.965}),
                     stance_yaw={0:50,2:42,7:62,9:64,22:50}, chest_yaw={0:43,2:30,7:64,9:66,22:43}, bend=dict(Spine={0:2,2:0,7:-12,9:-12,17:-2,22:2}),
                     point=arms({0:RU,7:-140,9:-142,22:RU},{0:RF,7:-14,9:-16,22:RF},.95,{0:LU,2:-74,7:8,9:6,17:-20,22:LU},{0:LF,2:70,7:24,9:22,17:28,22:LF},.97), blade={0:CARRY,7:4,9:2,22:CARRY}),
    'LowPalm': clip([1,3,3,7,10,10,24,31], moves=['crouchPunch'], source=SHIELD+'casting (2)', kind='palm', strikes=[3], cancel=5, limb=('LeftHand',.27), palm=1,
                    stand=low({1:.86,3:.78,7:.76,24:.8,31:.93}), stance_yaw={1:50,3:42,7:64,10:66,31:50}, chest_yaw={1:43,3:28,7:56,10:58,31:43}, bend=dict(Spine={1:6,3:8,7:20,10:21,31:4}),
                    point=arms({1:RU,7:-140,10:-142,31:RU},{1:RF,7:-14,10:-16,31:RF},.95,{1:LU,3:-84,7:-34,10:-36,24:-32,31:LU},{1:LF,3:50,7:10,10:8,24:22,31:LF},.97), blade={1:CARRY,7:4,10:2,31:CARRY}),
    # Pommel Strike: the rod turned back along his arm and its butt put between the eyes.
    'ButtStrike': clip([9,14,16,16,21,24,24,36,46], moves=['cross'], source='Pro Magic Pack/Standing 1H Magic Attack 02', kind='palm', strikes=[4], cancel=6, limb=('RightHand',.6), stand=STAND, palm=1,
                       stance_yaw={9:50,16:54,21:28,24:26,46:50}, chest_yaw={9:43,16:52,21:-2,24:-6,46:43}, bend=dict(Spine={9:2,16:-4,21:12,24:13,46:2}),
                       point=arms({9:RU,16:-140,21:4,24:2,36:-70,46:RU},{9:RF,16:40,21:14,24:12,36:20,46:RF},.95,{9:LU,16:-20,21:-90,24:-96,46:LU},{9:LF,46:LF}),
                       blade={9:CARRY,14:110,16:150,21:186,24:188,36:80,46:CARRY}, roll={9:0,16:180,24:180,36:60,46:0}),
}

# ---- his own kicks and blows of the hand, the rod riding along in his right fist
RIGHT = {k:v for k,v in GUARD.items() if k.startswith('Right')}
UP = lambda *weights: {k:([v[0]]*len(weights),[round(w*.95,3) for w in weights]) for k,v in RIGHT.items()}
CLIPS.update({
    'HighKick': approved('HighKick',[40,60,96,120,120,70,30],moves=['kick1','axe']),
    'FrontKick': approved('FrontKick',[40,60,88,96,96,60,30],moves=['push']),
    'SpinKick': approved('SpinKick',[30,50,80,110,110,90,50,28],moves=['kick2']),
    'DropKick': approved('DropKick',[40,70,100,130,136,136,110,60,30],moves=['airKick'],air=True),
    'Sweep': approved('Sweep',[30,60,100,140,146,120,70,30],moves=['sweep']),
    'Uppercut': approved('Uppercut',[26,20,30,34,40,40,30,26],UP(.9,.9,.8,.8,.8,.8,.9,1),moves=['uppercut']),
    'AirPunch': approved('AirPunch',[110,130,70,50,50,50,40,28],moves=['airPunch'],air=True),
    'GroundPound': approved('GroundPound',[40,60,90,130,60,50,40,28],moves=['groundPound']),
    'HookPunch': approved('HookPunch',[30,60,92,100,100,96,70,44,28]),
    'BearClaw': approved('BearClaw',[30,40,50,56,56,50,48,46,40,34,30,26],palm=1),
    'QuadFist': approved('QuadFist',[30,40,44,46,60,92,94,70,46,46,60,92,96,96,80,50,28]),
    'RisingKnee': approved('RisingKnee',[40,60,80,90,96,96,90,80,70,60,50,50,46,40,28]),
})
for key in ('HookPunch','BearClaw','QuadFist','RisingKnee'):
    CLIPS[key]['moves'] = ['kage.'+key[0].lower()+key[1:]]
CLIPS.update(techniques([40,60,90,120,140,146,140,130,110,84,60,40,28],[40,70,110,150,166,172,172,172,160,130,90,50,28],[40,60,84,104,116,118,114,96,70,44,28],hands=None))

# How long the game shows each exposure, for the drawings a second (played.py): the moves' frames and hit windows as HibariMoves.cs has them, at the slowest any
# weapon of his is played. What is not the rod's own takes the times his other sets have. Once KageDrawingRateTests has written an entry for this set in
# played_kage.json, that one counts and this is not read.
SLOWEST = 31/30
MOVES = {'hibari.check':(26,[(9,11)]), 'hibari.thrust':(28,[(8,10)]), 'hibari.backhand':(36,[(11,14)]), 'hibari.lunge':(41,[(13,16)]), 'hibari.catch':(36,[]), 'hibari.bind':(24,[]),
         'hibari.turn':(44,[(20,23)]), 'hibari.tap':(30,[(10,12)]), 'hibari.scoop':(41,[(11,15)]), 'hibari.drop':(34,[(9,15)]),
         'jab':(20,[(6,9)]), 'lunge':(26,[(8,12)]), 'crouchPunch':(18,[(6,9)]), 'cross':(24,[(8,11)])}


def shown():
    his = json.loads((Path(__file__).resolve().parents[1]/'played_kage.json').read_text())
    found = {}
    for key, spec in CLIPS.items():
        count, moves = len(spec['frames']), [m for m in (key,*spec.get('moves',())) if m in MOVES]
        stay = [0.]*count
        for m in moves:
            total, hits = MOVES[m]
            own = [0.]*count
            for i in range(total*20):
                own[int(played.exposure(count,spec.get('strikes',[]),total,hits,(i+.5)/20))] += .05/SLOWEST
            stay = [max(a,b) for a,b in zip(stay,own)]
        if not moves:
            stay = next((his[k][key] for k in ('KageNichirin','Kage','KageTsubame') if len(his[k].get(key,()))==count),None)
        if stay:
            found[key] = stay
    return found


CHARACTER = dict(BASE, id='KageHibari', clips=CLIPS, leaps=(*BASE['leaps'],'hibari.drop'), borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-hibari-render', dest='KageHibari',
                 manifest='kage_hibari_anims.json', played=shown(), dress=('characters.kage_hibari_parts','Hibari'),
                 weapon=dict(model='jitte', hilt=(8.2,0), tip=(32.8,0)))
