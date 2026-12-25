"""The Hollow Ward's clips: every one but its Idle, which hollow_ward.py holds beside its proportions.

It is a door that stays shut. It stands wide with the point of its staff on Kage, walks in with it like that, and gives no ground: its guard is the bolt
going home, the staff stood upright on the boards between the two of them, and what it does with its feet it does behind that staff. No two of its
windups share an outline (docs/act2-sprite-moves/hollow_ward.md has the table).

The staff (hollow_ward.py): its end is 75.3 mm from the right hand and its butt 34.5 mm behind it, with slide 0. slide runs it forward through that hand.
The clip fields slide, hands and palm are Kuroe's (kuroe_parts.py). clip() is Shiden's: a field may be written as {source time: value}.

Its roof reaches 19 mm ahead of its head. A shaft that stands upright before it needs the hands well forward and the head tilted back (point Head: degrees
its crown points, 90 straight up), and one that lies back over the shoulder needs weapon_yaw -30 or so, which brings it past the roof on the near side.
"""
from characters.hollow_ward import CLIPS as WARD
from characters.shiden import clip
from falls import falls

STANCE = WARD['Idle']
AXE = 'Pro Melee Axe Pack/standing '
GREAT = 'Great Sword Pack/great sword '
MAGIC = 'Pro Magic Pack/Standing '
STAB = 'Polearm/Bayonet Stab'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'
DODGE = 'Agile/Standing Dodge Backward'
RAM = 'Pro Sword and Shield Pack/sword and shield run'      # leaning far forward, three metres in one cycle of 21 frames

# Everything starts and ends in its Idle: how that carries the staff and holds its arms. hollow_ward.py has it, and has read it by the time it asks for
# this module.
BAR, YAW, ARMS = STANCE['blade'][0], STANCE['weapon_yaw'], STANCE['point']
RA, RF, LA, LF = (ARMS[bone][0] for bone in ('RightArm','RightForeArm','LeftArm','LeftForeArm'))

# The takes under its blows.
WALK = AXE+'walk forward'                       # 1 to 13 the front foot goes out and takes the weight
CUT = 'Thrust Slash'                            # 25 to 31 the long lunge on the other foot
ROUND = AXE+'melee attack horizontal'           # 15 to 17 coiled
DOWN = AXE+'melee attack downward'              # 16 to 19 over the shoulder, 25 to 28 down
RAISED = MAGIC+'2H Magic Area Attack 01'        # 39 to 48 down on one knee over both hands, 55 to 69 up again
ROCKED = MAGIC+'React Large From Front'         # 5 to 9 back over the rear heel


def blow(count, takes, kind, strikes, **fields):
    """An attack of count exposures, two source frames apart: four fight frames each, as long as the move itself takes, so that cloth and body fall at their own speed.

    takes is a splice, and every field may be written as {time: value} on its clock. Exposure k is time 2k.
    """
    return clip([2*k for k in range(count)], source=takes, kind=kind, strikes=strikes, **fields)


def arms(end, ra, rf, la, lf, near=.95, far=.9, **more):
    """Where both arms point through a blow, which begins at 0 and ends at end in the arms of its Idle: {time: degrees} for the right upper arm and forearm
    and the left ones."""
    held = lambda keys, rest: {0:rest, **keys, end:rest}
    return dict(RightArm=(held(ra,RA),near), RightForeArm=(held(rf,RF),near), LeftArm=(held(la,LA),far), LeftForeArm=(held(lf,LF),far), **more)


CLIPS = {
    # It comes on at one pace with the point where it was: only the legs move, and the weight rolls over them.
    'Walk': dict(source=WALK, frames=[1,6,11,16,21,26,31,36], blade=[BAR+a for a in (0,1,2,1,0,1,2,1)], loop=True, cancel=0, period=40,
                 weapon_yaw=YAW, bend=dict(Spine=0), point=ARMS),
    # Trunk down and head low behind the level staff: a ram.
    'Run': dict(source=RAM, frames=[1,4,7,10,13,16,19], blade=[1,3,4,2,1,3,4], loop=True, cancel=0, period=21,
                weapon_yaw=YAW, slide=-4, bend=dict(Spine=8),
                point=dict(RightArm=(-134,.9), RightForeArm=(-4,.9), LeftArm=(-50,.85), LeftForeArm=(-2,.85), Head=(80,.8))),
    # The bolt goes home: the point goes up, the butt stands on the boards before it, a hand high and a hand low, clear of the roof it wears.
    'Block': clip([0,3,6,9,12], source=[(0,AXE+'idle',1),(12,AXE+'block idle',1)], cancel=0, weapon_yaw={0:YAW,12:-6},
                  stand=dict(front=25, back=24, reach=.94, flat=True), bend=dict(Spine={0:-4,6:-6,12:-6}),
                  point=dict(RightArm=({0:RA,6:-52,9:-24,12:-21},.95), RightForeArm=({0:RF,6:18,9:26,12:26},.95), LeftArm=({0:LA,6:-58,12:-58},.9), LeftForeArm=({0:LF,6:-14,12:-8},.9)),
                  blade={0:BAR,3:38,6:62,9:82,12:80}, slide={0:0,3:-2,6:-6,9:-13,12:-13}),
    # The blow goes into a wall: it rocks back over feet that stay where they are, the point jolts up out of its line, and it leans in again before the arms are down.
    'HitRecoil': dict(source=ROCKED, frames=[1,3,5,7,7.5,9,12,16,20], cancel=6, settle=True, stance_yaw=50, chest_yaw=[43,38,32,30,31,34,38,42,43],
                      blade=[BAR+a for a in (4,14,24,28,26,18,7,0,0)], weapon_yaw=YAW, slide=[0,-4,-7,-8,-8,-6,-3,0,0],
                      stand=dict(front=22, back=28, reach=.945, flat=True), bend=dict(Hips=[-2,-6,-8,-8,-7,-4,0,2,0], Spine=[-8,-22,-30,-32,-29,-20,-6,4,0], Neck=[-4,-12,-14,-12,-8,-2,4,4,0]),
                      point={**{bone:(aim,[w*max(k,.85 if 'Left' in bone else .74) for k in (.8,.6,.5,.5,.5,.6,.8,.95,1)]) for bone,(aim,w) in ARMS.items()},
                             'Head':([100,108,114,114,112,106,96,88,90],[.5,1,1,1,1,1,.8,.5,0])}),
    # Sunk behind the staff.
    'Crouch': dict(source='Pro Magic Pack/Crouch Idle', frames=[1,8,15,22,29,36], blade=[BAR+a for a in (-8,-8,-7,-7,-7,-8)], loop=True, fps=12, cancel=0, weapon_yaw=YAW,
                   point=dict(RightArm=(-132,.9), RightForeArm=(0,.9), LeftArm=(-56,.85), LeftForeArm=(-6,.85))),
    # Up with the staff across it, and down on both feet at once.
    'Jump': dict(source=AXE+'jump', frames=[7,13,19,25,31,37,45], blade=[BAR+a for a in (0,-6,-10,-4,-6,-6,0)], cancel=1, weapon_yaw=YAW, settle=True,
                 point={bone:(aim,w*.9) for bone,(aim,w) in ARMS.items()}),
    # A revolving door: right round on the leading foot behind the upright staff, and shut again on the other side.
    'Roll': dict(source=GREAT+'high spin attack', frames=[3,8,13,19,25,30], blade=[30,64,84,88,70,34], slide=[0,4,10,10,6,0], weapon_yaw=-10, cancel=5, enter=True, settle=True),
    # One step back, and the point stays on Kage all the way.
    'BackStep': dict(moves=['backflip'], source=DODGE, frames=[3,8,12,17,22,28,36,48], blade=[BAR+a for a in (0,-4,-8,-9,-8,-5,-2,0)], slide=[0,4,8,10,10,8,4,0],
                     cancel=6, settle=True, weapon_yaw=YAW, bend=dict(Spine=[0,4,8,8,6,4,0,-4]), point={bone:(aim,w*.94) for bone,(aim,w) in ARMS.items()}),
    # The upright staff is thrown forward from the shoulder with its weight on the front knee, and beats the blow down.
    'Parry': clip([0,3,5,7,11,17,24], source=[(0,AXE+'idle',1),(3,STAB,18),(5,STAB,29),(7,STAB,31),(11,STAB,30),(24,AXE+'idle',12)], cancel=3, settle=True, weapon_yaw={0:YAW,3:-8,11:-8,24:YAW},
                  stance_yaw={0:50,3:58,5:42,7:40,24:50}, chest_yaw={0:43,3:46,5:28,7:26,24:43}, bend=dict(Spine={0:-4,3:-22,5:4,7:8,11:0,24:-4}),
                  point=arms(24, {3:-50,5:-14,7:-18,11:-30}, {3:34,5:12,7:8,11:14}, {3:-70,5:-36}, {3:10,5:4}, near=.94),
                  blade={0:BAR,3:86,5:40,7:36,11:50,24:BAR}, slide={0:0,3:6,5:4,11:6,24:0}),
    # Straight over backwards and flat on its back (falls.py). The staff runs out through its hand as it goes, and lies slantwise on the boards at its near side.
    **falls(blade=(BAR,-6), weapon_yaw=(YAW,50), slide=(0,22), hands='right', sag=7, nod=8, death=dict(dies=84), loser=dict(dies=28),
            getup=dict(ground=['body']*7+['foot']*3, hands=['right']*6+['both']*4, point=dict(
                RightArm=([-6,0,10,-30,-70,RA,RA,RA,RA,RA],[1,1,.55,.4,.4,.5,.7,.85,.92,.92]), RightForeArm=([-6,10,30,20,4,RF,RF,RF,RF,RF],[1,1,.55,.4,.4,.5,.7,.85,.92,.92]),
                LeftArm=([LA]*10,[0]*5+[.5,.85,.9,.9,.9]), LeftForeArm=([LF]*10,[0]*5+[.5,.85,.9,.9,.9])))),

    # ---------------------------------------------------------------- the point
    # Knock: the staff comes up level beside its cheek, the rear elbow high, and raps once at the face. It stands tall for it: the shaft goes over a Kage who ducks.
    'ward.knock': blow(12, [(0,AXE+'idle',1),(7,AXE+'idle',5),(13,AXE+'idle',8),(22,AXE+'idle',12)], 'thrust', [4], cancel=7,
        blade={0:BAR,3:8,7:3,8:3,10:2,13:3,22:BAR}, slide={0:0,4:-10,7:-14,8:4,10:8,13:7,22:0}, weapon_yaw={0:YAW,5:-8,13:-8,22:YAW},
        stance_yaw={0:50,7:60,8:36,10:32,13:32,22:50}, chest_yaw={0:43,7:62,8:12,10:8,13:10,22:43},
        bend=dict(Spine={0:-4,5:-14,7:-17,8:4,10:7,13:6,22:-4}),
        point=arms(22, {4:-198,7:-196,8:18,10:20,13:16}, {4:20,7:14,8:16,10:16,13:12}, {4:-6,7:-4,8:2}, {4:28,7:26,8:22}, far=.85,
                   LeftUpLeg=(-64,{0:0,3:.3,7:.5,8:.9,13:.9,18:0}), LeftLeg=(-80,{0:0,3:.3,7:.5,8:.9,13:.9,18:0}), RightUpLeg=(-104,{0:0,3:.3,7:.5,8:.9,13:.9,18:0}),
                   RightLeg=(-130,{0:0,3:.3,7:.5,8:.9,13:.9,18:0}), LeftFoot=(-43,{0:0,3:.8,7:1,13:1,18:0}), RightFoot=(-43,{0:0,3:.8,7:1,13:1,18:0}))),
    # Drawn Bolt: drawn back at the hip until most of it stands out behind, and shot through the hands to its whole length.
    'ward.bolt': blow(14, [(0,STAB,13),(5,STAB,18),(9,STAB,19.5),(10,STAB,34),(12,STAB,36),(17,STAB,37.5),(21,STAB,46),(26,AXE+'idle',12)], 'thrust', [5], cancel=8,
        blade={0:BAR,3:8,6:2,9:2,10:2,12:1,17:0,21:4,26:BAR}, slide={0:0,4:-14,7:-22,9:-25,10:20,12:23,17:22,21:10,26:0}, weapon_yaw={0:YAW,6:-8,17:-8,26:YAW},
        bend=dict(Spine={0:-2,5:-4,9:-6,10:0,12:2,26:-4}), point={bone:(aim,{0:0,17:0,26:w}) for bone,(aim,w) in ARMS.items()}),
    # Far Threshold: down on its haunches with the end all but on the boards and the butt high behind it, a long breath, and out of there with everything behind the point.
    'ward.reach': blow(16, [(0,CROUCH,14),(4,CROUCH,4),(8,CROUCH,1.5),(11,CROUCH,1),(12,CUT,25),(14,CUT,28),(20,CUT,31),(23,CUT,48),(26,CUT,66),(28,CUT,73),(30,AXE+'idle',12)], 'thrust', [6], cancel=11,
        ground=['foot','foot']+['body']*4+['foot']*10,
        blade={0:BAR,4:-20,8:-31,11:-33,12:5,14:3,20:1,25:6,30:BAR}, slide={0:0,5:-10,11:-14,12:11,14:15,20:14,25:5,30:0}, weapon_yaw={0:YAW,5:-10,20:-8,30:YAW},
        stance_yaw={0:50,5:58,11:62,12:26,14:16,20:16,25:30,30:50}, chest_yaw={0:43,5:50,11:54,12:4,14:-8,20:-8,25:18,30:43},
        bend=dict(Spine={0:0,5:8,11:12,12:22,14:26,20:26,25:10,30:-4}),
        point=arms(30, {5:-164,11:-172,12:0,14:2,20:0,25:-70}, {5:-10,11:-4,12:8,20:4,25:0}, {11:-40,12:-34,20:-36}, {11:-30,12:4,20:2},
                   RightUpLeg=(-21,{0:0,11:0,12:.8,14:.95,20:.95,24:0}), RightLeg=(-90,{0:0,11:0,12:.8,14:.95,20:.95,24:0}),
                   LeftUpLeg=(-142,{0:0,11:0,12:.8,14:.95,20:.95,24:0}), LeftLeg=(-144,{0:0,11:0,12:.8,14:.95,20:.95,24:0}),
                   RightFoot=(-43,{0:0,11:0,12:.8,14:1,20:1,24:0}), LeftFoot=(-58,{0:0,11:0,12:.8,14:1,20:1,24:0}))),
    # ---------------------------------------------------------------- the edge of the door
    # Door Sill: down on its haunches with the staff trailing low behind it, and round at the ankles. It swings round close to the belly, so that both hands stay on it.
    'ward.sill': blow(15, [(0,CROUCH,14),(4,CROUCH,4),(9,CROUCH,1),(10,STAB,36),(12,STAB,37),(17,STAB,38),(21,STAB,44),(28,AXE+'idle',12)], 'low', [5], cancel=8,
        ground=['foot','foot']+['body']*3+['foot']*10,
        blade={0:BAR,2:2,4:4,9:8,10:-8,12:-12,17:-12,22:-4,28:BAR}, slide={0:0,4:-4,9:-6,10:1,17:1,22:2,28:0}, weapon_yaw={0:YAW,2:70,4:160,9:184,10:6,12:-12,17:-16,28:YAW},
        stance_yaw={0:50,4:66,9:74,10:40,12:30,17:28,28:50}, chest_yaw={0:43,4:84,9:96,10:16,12:0,17:-4,28:43},
        bend=dict(Spine={0:0,4:14,9:20,10:26,12:30,17:30,22:14,28:-4}),
        point=arms(28, {2:-108,3:-122,4:-142,9:-152,10:-48,12:-46,17:-50}, {2:-50,4:-164,9:-176,10:-22,12:-20,17:-24}, {2:-84,4:-100,9:-104,10:-70,17:-76}, {2:-60,4:-90,9:-100,10:-30,17:-40})),
    # Swinging Hinge: at its full height with the staff laid back level by its brow, then over and down; the staff swings on until it hangs open behind it, and slams shut at the ankles.
    'ward.hinge': blow(20, [(0,AXE+'idle',1),(9,AXE+'idle',6),(10,DOWN,25),(12,DOWN,28),(14,DOWN,30),(18,CROUCH,8),(21,CROUCH,3),(22,STAB,36),(24,STAB,37),(28,STAB,38),(32,STAB,44),(38,AXE+'idle',12)], 'slash', [5,11], cancel=14,
        ground=['foot']*9+['body']*2+['foot']*9,
        blade={0:BAR,2:66,5:162,9:176,10:20,12:-6,14:-12,16:-4,18:4,21:6,22:-8,24:-12,28:-12,33:-2,38:BAR},
        slide={0:0,5:-4,10:0,12:2,16:0,21:-6,22:1,28:1,33:2,38:0}, weapon_yaw={0:YAW,2:-8,4:-72,6:-44,9:-26,10:-10,12:-8,14:20,16:100,18:168,21:184,22:6,24:-12,28:-16,38:YAW},
        stance_yaw={0:50,5:58,9:60,10:44,12:36,14:40,18:66,21:74,22:40,24:30,28:28,38:50}, chest_yaw={0:43,3:24,5:50,9:72,10:20,12:18,14:30,18:84,21:96,22:16,24:0,28:-4,38:43},
        bend=dict(Spine={0:-4,5:-10,9:-14,10:4,12:12,14:10,18:10,21:18,22:26,24:30,28:30,33:14,38:-4}),
        point=arms(38, {2:18,4:98,5:122,9:126,10:14,12:-20,14:-66,16:-104,17:-122,18:-144,21:-152,22:-48,24:-46,28:-50}, {2:36,4:122,5:160,9:168,10:10,12:-10,14:-30,16:-60,18:-166,21:-176,22:-22,24:-20,28:-24},
                   {5:96,9:100,10:0,12:-34,14:-60,18:-100,21:-104,22:-70,28:-76}, {5:150,9:158,10:20,12:-6,14:-60,18:-90,21:-100,22:-30,28:-40},
                   LeftUpLeg=(-64,{0:0,5:.85,9:.9,10:0}), LeftLeg=(-80,{0:0,5:.85,9:.9,10:0}), RightUpLeg=(-104,{0:0,5:.85,9:.9,10:0}), RightLeg=(-130,{0:0,5:.85,9:.9,10:0}),
                   LeftFoot=(-43,{0:0,5:.9,9:1,10:0}), RightFoot=(-43,{0:0,5:.9,9:1,10:0}), Head=(110,{0:0,2:.9,4:.6,6:0}))),
    # ---------------------------------------------------------------- inside the point
    # Lifted Latch: it leans away with the staff tucked against its far side and the short end at his ribs, puts it in under them, and the long end comes over after it.
    'ward.latch': blow(18, [(0,STAB,13),(4,STAB,18),(7,STAB,19.5),(8,STAB,33),(10,STAB,36),(15,DOWN,16),(19,DOWN,19),(20,DOWN,25),(22,DOWN,28),(26,DOWN,29),(34,DOWN,60)], 'slash', [4,10], cancel=13,
        limbs=[('RightHand',.8)]*7+[None]*11,
        blade={0:BAR,2:80,4:156,7:161,8:164,10:166,14:146,19:140,20:24,22:-4,26:-5,30:4,34:BAR}, slide={0:0,4:-2,7:-4,8:14,10:14,14:12,19:12,20:2,22:2,26:2,34:0},
        weapon_yaw={0:YAW,2:4,4:14,7:14,8:-6,10:-10,12:-26,14:-36,19:-40,20:-10,26:-8,34:YAW},
        stance_yaw={0:50,7:60,8:36,10:32,15:44,19:46,20:40,22:32,26:32,34:50}, chest_yaw={0:43,7:64,8:2,10:-8,12:14,15:20,19:18,20:16,22:14,26:16,34:43},
        bend=dict(Spine={0:-4,4:-20,7:-26,8:4,10:6,15:-14,19:-18,20:4,22:14,26:15,34:-4}),
        point=arms(34, {4:-150,7:-154,8:-2,10:4,12:2,14:0,19:8,20:20,22:-24,26:-26}, {4:-6,7:-4,8:6,10:12,12:50,14:62,19:66,20:14,22:-12,26:-14}, {4:-90,7:-90,8:-30,10:-26,12:-20,14:-16,19:-10,20:0,22:-36,26:-38},
                   {4:-4,7:-2,8:0,10:6,14:46,19:52,20:18,22:-8,26:-10}, Head=(108,{0:0,3:0,4:.6,7:1,8:0,12:0,15:1,19:1,20:0}), RightFoot=(-58,{0:0,10:0,12:.9,26:.9,32:0}))),
    # Crossbar: it leans back with the shaft upright in both hands before it, and shoves its whole width into him, both arms straight.
    'ward.crossbar': blow(13, [(0,AXE+'idle',1),(4,ROCKED,5),(7,ROCKED,7),(8,STAB,29),(10,STAB,31),(14,STAB,32),(24,AXE+'idle',12)], 'palm', [4], cancel=7,
        limb=('RightHand',.5),        # the hand the game calls furthest ahead: the other one is .4 m under it
        blade={0:BAR,2:58,4:92,7:97,8:85,10:82,14:80,18:56,24:BAR}, slide={0:0,4:-8,14:-10,24:0}, weapon_yaw={0:YAW,4:-6,14:-6,24:YAW},
        stance_yaw={0:50,7:54,8:40,14:36,24:50}, chest_yaw={0:43,7:48,8:24,14:22,24:43},
        bend=dict(Spine={0:-4,4:-24,7:-32,8:5,10:10,14:8,24:-4}),
        point=arms(24, {4:-34,7:-36,8:8,10:10,14:4}, {4:22,7:26,8:12,10:12,14:8}, {4:-84,7:-86,8:-32,10:-30,14:-32}, {4:-10,7:-8,8:-22,10:-20,14:-20}, near=.97, far=.95,
                   Head=({0:112,7:116,8:104},{0:0,4:.9,7:1,8:.6,14:.5,20:0}))),
    # ---------------------------------------------------------------- over the door
    # Lintel: off its haunches with the staff first, until it stands under it with both arms up and its eyes on the sky. It rises on the feet it stood on.
    'ward.lintel': blow(14, [(0,CROUCH,14),(4,CROUCH,3),(7,CROUCH,1),(8,AXE+'idle',1),(20,AXE+'idle',6),(26,AXE+'idle',12)], 'slash', [4], cancel=8,
        ground=['foot','foot','body','body']+['foot']*10,
        blade={0:BAR,3:28,5:34,7:34,8:50,10:68,14:72,19:44,26:BAR}, slide={0:0,4:-14,7:-16,8:8,10:16,14:16,20:0,26:0}, weapon_yaw={0:YAW,4:-8,14:-8,26:YAW},
        stance_yaw={0:50,7:56,8:46,14:42,26:50}, chest_yaw={0:43,7:48,8:22,14:16,26:43},
        bend=dict(Spine={0:0,4:12,7:16,8:-12,10:-18,14:-20,20:-6,26:-4}),
        point=arms(26, {4:-124,7:-128,8:22,10:42,14:44,20:-50}, {4:12,7:10,8:34,10:54,14:56,20:4}, {7:-40,8:26,10:46,14:48,20:-20}, {7:10,8:38,10:58,14:60,20:10},
                   Head=(116,{0:0,4:.5,7:.8,8:1,14:1,20:0}), LeftUpLeg=(-64,{0:0,7:0,8:.7,10:.9,14:.9,20:0}), LeftLeg=(-80,{0:0,7:0,8:.7,10:.9,14:.9,20:0}),
                   RightUpLeg=(-104,{0:0,7:0,8:.7,10:.9,14:.9,20:0}), RightLeg=(-130,{0:0,7:0,8:.7,10:.9,14:.9,20:0}),
                   LeftFoot=(-43,{0:0,7:0,8:.8,10:1,14:1,20:0}), RightFoot=(-43,{0:0,7:0,8:.8,10:1,14:1,20:0}))),
    # ---------------------------------------------------------------- the door
    # Stay Shut: the staff is set across, and it waits behind it.
    'ward.shut': blow(13, [(0,AXE+'idle',1),(4,AXE+'block idle',1),(16,AXE+'block idle',9),(24,AXE+'idle',12)], 'none', [2], cancel=8, settle=True, enter=True,
        stand=dict(front=26,back=25,reach=.95,flat=True), blade={0:BAR,2:46,3:66,4:62,16:61,20:36,24:BAR}, slide={0:0,4:4,16:4,24:0}, weapon_yaw={0:YAW,4:-6,16:-6,24:YAW},
        bend=dict(Spine={0:-4,3:4,4:0,10:2,16:2,24:-4}), point=arms(24, {4:-30,16:-32}, {4:22,16:20}, {4:-20,16:-22}, {4:30,16:28})),
    # Turned Away: the staff rolls over backwards and under with the blade it has met, and the long end comes round level out of the roll. While it stands upright
    # the shaft goes over from the plane of the picture into a level sweep, because there its heading does not show.
    'ward.refuse': blow(15, [(0,AXE+'idle',1),(4,ROUND,8),(8,ROUND,15),(9,ROUND,17),(10,STAB,30),(12,STAB,32),(17,STAB,33),(21,STAB,44),(28,AXE+'idle',12)], 'slash', [5], cancel=8,
        blade={0:BAR,2:54,4:68,6:36,8:-8,9:-9,10:8,12:4,17:-1,22:4,28:BAR}, slide={0:0,4:-6,9:-6,10:0,17:0,28:0}, weapon_yaw={0:YAW,2:-10,4:10,6:150,8:176,9:186,10:6,12:-12,17:-20,28:YAW},
        stance_yaw={0:50,4:52,8:66,9:68,10:40,12:28,17:24,28:50}, chest_yaw={0:43,4:50,8:90,9:94,10:16,12:-6,17:-16,28:43},
        bend=dict(Spine={0:-4,4:-18,9:-12,10:6,12:10,17:12,28:-4}),
        point=arms(28, {2:-40,4:-4,6:-130,8:-170,9:-172,10:6,12:8,17:2}, {2:20,4:12,6:120,8:178,9:178,10:12,12:8,17:2}, {4:-24,6:-90,8:-112,9:-112,10:-30,17:-40}, {4:20,6:-150,8:-176,9:-178,10:0,17:-6})),
    # Falling Gate: up to its full height on straight legs, held there, and let fall. It stays bent over the staff, breathes once, and drags it out of the boards.
    'ward.gate': blow(22, [(0,AXE+'idle',1),(13,AXE+'idle',10),(14,RAISED,39),(16,RAISED,42),(20,RAISED,46),(26,RAISED,48),(32,RAISED,55),(36,RAISED,61),(42,RAISED,69)], 'slash', [7], cancel=14,
        ground=['foot']*7+['body']*10+['foot']*5,
        blade={0:BAR,2:52,5:82,8:89,13:91,14:7,16:-15,20:-16,28:-14,32:-13,36:0,42:BAR}, slide={0:0,8:10,13:10,14:4,16:5,20:7,28:4,34:2,42:0}, weapon_yaw={0:YAW,6:-6,27:-8,42:YAW},
        bend=dict(Spine={0:-4,6:-14,13:-19,14:6,16:4,19:14,23:5,27:12,31:2,36:0,42:-4}),
        stance_yaw={0:50,5:48,13:46,14:44,16:40,27:40,42:50}, chest_yaw={0:43,5:30,13:28,14:14,16:6,23:10,27:4,42:43},
        point=arms(42, {5:28,13:34,14:-14,16:-44,20:-40,23:-50,27:-44,32:-62}, {5:46,13:52,14:0,16:-30,20:-34,23:-26,27:-32,32:-20}, {5:30,13:36,14:-10,16:-50,27:-52,32:-58}, {5:48,13:54,14:6,16:-30,27:-32,32:-26}, far=.92,
                   Head=(116,{0:0,4:.8,6:1,13:1,14:0}), # straight legs, then down on the rear knee with the front sole on the boards
                   LeftUpLeg=({0:-64,12:-64,14:-9,30:-9,36:-42},{0:0,5:.85,12:.9,30:.95,36:0}), LeftLeg=({0:-80,12:-80,14:-91,30:-91,36:-100},{0:0,5:.85,12:.9,30:.95,36:0}),
                   RightUpLeg=(-104,{0:0,5:.85,12:.9,14:0}), RightLeg=({0:-130,12:-130,14:-189,30:-189,36:-170},{0:0,5:.85,12:.9,30:.9,36:0}),
                   LeftFoot=(-43,{0:0,5:.9,12:1,30:1,36:0}), RightFoot=({0:-43,12:-43,14:-58,30:-58},{0:0,5:.9,12:1,30:.9,36:0}))),
    # Turning Gate: one step in behind two turns of the staff, the wall. Then it swings shut out of the last turn, and the bolt is shot. The disc is turned a little,
    # so that it passes the roof on the near side.
    'ward.wheel': blow(27, [(0,AXE+'idle',1),(4,WALK,1),(16,WALK,13),(18,ROUND,15),(19,ROUND,17),(20,STAB,29),(22,STAB,31),(26,STAB,17),(31,STAB,19.5),(32,STAB,34),(34,STAB,36),(39,STAB,37.5),(45,STAB,49),(52,AXE+'idle',12)], 'slash', [10,16], cancel=20,
        blade={0:BAR,2:56,4:90,16:810,18:728,19:726,20:728,22:724,26:724,31:726,32:730,34:730,39:727,45:724,52:720+BAR},
        slide={0:0,4:-20,16:-20,18:-8,20:3,22:2,26:-18,31:-25,32:18,34:20,39:19,45:8,52:0}, weapon_yaw={0:YAW,2:-22,4:-30,14:-30,16:60,18:152,19:182,20:6,22:-12,26:-8,39:-8,52:YAW}, hands=['both']*2+['right']*7+['both']*18,
        stance_yaw={0:50,4:44,16:44,19:66,20:36,22:28,26:58,31:62,32:40,39:36,52:50}, chest_yaw={0:43,4:28,10:36,16:28,19:92,20:16,22:0,26:58,31:64,32:30,39:26,52:43},
        bend=dict(Spine={0:-4,4:-12,16:-12,19:-10,20:4,22:8,26:-4,31:-8,32:-4,34:-2,52:-4}),
        point=dict(RightArm=({0:RA,2:-40,4:8,16:8,18:-170,19:-172,20:2,22:6,26:0,39:0,52:RA},{0:.9,4:.95,22:.95,26:0,39:0,52:.9}), RightForeArm=({0:RF,2:20,4:20,16:20,18:178,19:178,20:8,22:8,26:0,39:0,52:RF},{0:.9,4:.95,22:.95,26:0,39:0,52:.9}),
                   LeftArm=({0:LA,4:-24,16:-24,18:-112,19:-112,20:-40,26:-40,39:-40,52:LA},{0:.9,22:.9,26:0,39:0,52:.9}), LeftForeArm=({0:LF,4:44,16:44,18:-176,19:-178,20:-4,26:-4,39:-4,52:LF},{0:.9,22:.9,26:0,39:0,52:.9}),
                   Head=(104,{0:0,4:1,16:1,18:0}))),
}
