"""The Iron-Ring Duelist. The left hand leads. Count exposures from zero, two to a blow."""
from characters.akari_states import LOW, CHEEK, aim, pose, track

CROSS = 'Unarmed/Cross Punch'
QUAD = 'Unarmed/Quad Punch'
ELBOW = 'Unarmed/Elbow Uppercut Combo'
KNEE = 'Unarmed/Flying Knee Punch Combo'
PUNCH = 'Unarmed/Punching'
GUARD = 'Unarmed/Punch Combo'
FRONT, REAR = ('LeftHand',.5), ('RightHand',.5)
HEEL, BACK_HEEL = ('LeftFoot',.12), ('RightFoot',.12)
HIP = (-144,-29)


def splice(*takes):
    """An exposure every two ticks, even across a change of take or a held pose."""
    poses = [(name,f) for name,frames in takes for f in frames]
    return [(2*i,name,f) for i,(name,f) in enumerate(poses)], list(range(0,len(poses)*2,2))


def contacts(n, strikes, blows):
    """Change hands halfway from the last blow to the next."""
    limbs = [blows[0]]*n
    for a,b,limb in zip(strikes,strikes[1:],blows[1:]):
        change = (a+b+2)//2
        limbs[change:] = [limb]*(n-change)
    return limbs


def palms(n, start, end):
    return ['palm' if start<=i<=end else 'fist' for i in range(n)]


def box(source, frames, strikes, blows, rear, lead, hips, chest, bow, back, reach=.98,
        front=23, **fields):
    """Plant the soles. The rear heel stays behind as the weight goes onto the front knee."""
    n = len(frames)
    return pose(source,frames,kind='palm',strikes=strikes,limbs=contacts(n,strikes,blows),
                stance_yaw=hips,chest_yaw=chest,bend=dict(Spine=track(n,bow)),
                stand=dict(front=track(n,front),back=track(n,back),reach=track(n,reach),flat=True),
                point=aim(n,rear,lead,weight=.985),**fields)


def iron_snap():
    return box(CROSS,[22,25,28,31,34,35,37,39,42,45,46],[4],[REAR],
               {0:LOW,1:(-125,-18),2:(-97,10),3:(-48,9),4:(-14,-12),5:(-13,-13),6:(-22,5),8:(-114,-9),10:LOW},
               {0:CHEEK,2:(-40,38),4:(-112,23),5:(-123,19),7:(-85,32),10:CHEEK},
               {0:50,2:42,4:-10,5:-14,10:50},{0:43,2:23,4:-56,5:-59,10:43},
               {0:-6,2:-3,4:20,6:15,10:-6},{0:23,2:23,4:30,6:30,10:23},
               front={0:23,2:27,5:21,10:23},wind={0:.04,5:.22,10:.05},cancel=8)


# The four blows of the flurry. One shoulder is still coming back when the other goes.
FOUR = [1,6,10,13,15,16,17,19,21,22,24,27,29,30,31,32,34,36,37]
RIGHT = {0:LOW,3:(-125,-25),4:HIP,5:(-142,-16),6:(-109,9),7:(-55,16),
         8:(-18,-16),9:(-18,-17),10:(-31,8),11:(-105,12),12:HIP,13:(-148,-23),
         14:(-133,-9),15:(-94,11),16:(-46,7),17:(-14,-13),18:(-13,-14)}
LEFT = {0:CHEEK,2:(-74,40),3:(-52,25),4:(-20,-12),5:(-18,-14),6:(-29,14),7:(-86,40),
        8:(-115,18),9:(-121,8),10:(-85,20),11:(-51,28),12:(-18,-9),13:(-16,-10),
        14:(-28,17),15:(-67,29),16:(-99,34),17:(-125,6),18:(-131,-2)}
PELVIS = {0:50,2:30,4:56,5:58,8:2,9:-2,12:58,13:63,15:38,17:-16,18:-18}
TORSO = {0:43,2:24,4:57,5:63,8:-44,9:-49,12:61,13:64,15:34,17:-57,18:-63}
LEAN = {0:-6,2:0,4:12,5:13,8:20,9:21,12:16,13:18,15:9,17:24,18:25}


def quad_flurry():
    return box(QUAD,FOUR+[38,40,43,47,53,61],[4,8,12,17],[FRONT,REAR,FRONT,REAR],
               {**RIGHT,19:(-15,1),21:(-75,25),22:(-115,-7),24:LOW},
               {**LEFT,20:(-86,21),22:(-52,30),24:CHEEK},
               {**PELVIS,20:3,24:50},{**TORSO,20:-36,24:43},{**LEAN,20:8,24:-6},
               {0:23,4:29,6:25,8:31,10:25,12:30,15:24,17:32,19:32,24:23},
               front={0:23,4:21,6:25,8:20,10:24,12:21,15:27,17:19,24:23},
               off_rings=[5]*12+[4]*5+[5]*8,rings=[5]*17+[4]*5+[5]*3,
               wind={0:.04,5:.2,9:.16,12:.21,15:.13,18:.29,24:.05},cancel=22)


def leg(side, keys, weight=.985):
    """Thigh, shin and boot, in degrees from ahead. A level sole is about -42."""
    return {side+bone:({i:v[j] for i,v in keys.items()},weight)
            for j,bone in enumerate(('UpLeg','Leg','Foot'))}


def elbow_sky():
    # The left elbow folds him. Sink, meet him with the right fist and go on up with it, off both heels, past her own head.
    source, frames = ELBOW,[8,12,15,18,21,23,26,31,36,40,43,45,48,51,54,56]
    n = len(frames)
    return pose(source,frames,kind='palm',strikes=[4,9],limbs=contacts(n,[4,9],[FRONT,REAR]),cancel=13,
                stance_yaw={0:50,2:27,4:64,6:52,8:2,9:-22,10:-34,11:-38,12:-34,13:6,15:50},
                chest_yaw={0:43,2:17,4:68,5:73,7:34,8:-8,9:-52,10:-64,11:-68,12:-60,13:-10,15:43},
                bend=dict(Spine=track(n,{0:-6,3:7,4:31,5:30,7:22,8:28,9:26,10:5,11:-3,12:-4,13:-2,15:-6})),
                wind={0:.04,4:.16,7:.1,9:.12,10:-.12,12:.1,15:.05},
                point=aim(n,{0:LOW,2:(-130,-31),4:HIP,6:(-121,-38),7:(-146,-74),8:(-109,-26),
                             9:(-32,13),10:(40,74),11:(66,79),12:(64,82),13:(-30,50),14:(-108,-6),15:LOW},
                          {0:CHEEK,2:(-54,48),3:(-30,67),4:(-34,75),5:(-33,83),6:(-39,78),
                           7:(-40,44),9:(-114,21),10:(-132,-8),12:(-134,-14),13:(-88,28),15:CHEEK},weight=.985,
                          **leg('Right',{0:(-106,-133,-42),1:(-107,-148,-42),2:(-109,-158,-46),3:(-108,-160,-48),4:(-107,-168,-48),
                                         5:(-105,-163,-48),6:(-103,-155,-48),7:(-104,-168,-52),8:(-105,-173,-60),9:(-102,-156,-68),
                                         10:(-112,-130,-78),11:(-110,-117,-85),12:(-109,-121,-83),13:(-99,-150,-60),14:(-103,-144,-46),15:(-106,-133,-42)}),
                          **leg('Left',{0:(-40,-88,-42),1:(-34,-93,-42),2:(-27,-92,-42),3:(-22,-98,-42),4:(-16,-117,-42),
                                        5:(-20,-115,-42),6:(-25,-110,-42),7:(-18,-111,-42),8:(-24,-108,-42),9:(-37,-100,-44),
                                        10:(-59,-84,-56),11:(-70,-74,-73),12:(-67,-78,-69),13:(-44,-101,-44),14:(-41,-96,-42),15:(-40,-88,-42)})))


CLIPS = {'akari.ironSnap': iron_snap(), 'akari.quadFlurry': quad_flurry(), 'akari.elbowSky': elbow_sky()}


def flying_knee(demon=False):
    # Tuck the left leg beneath her, set it down first, strike as the rear boot touches.
    source, frames = splice((KNEE,[1,8,15,19,24,28,30,32]),(CROSS,[30,33,35,37,39,41,44,46]))
    n = len(frames)
    return pose(source,frames,kind='palm',strikes=[5,9],limbs=[('RightLeg',0)]*8+[REAR]*8,
                **(dict(stance='demon') if demon else dict(rings=[5]*9+[4]*4+[5]*3)),
                centre='still',wind={0:.06,3:.25,6:.42,9:.3,12:.12,15:.05},cancel=13,
                stance_yaw={0:50,2:33,5:-35,6:-38,8:-3,9:-15,11:-18,15:50},
                chest_yaw={0:43,2:31,5:44,6:41,8:-18,9:-59,10:-63,15:43},
                bend=dict(Spine=track(n,{0:-6,2:16,4:5,5:-8,7:-16,9:26,10:27,15:-6})),
                point=aim(n,{0:LOW,2:(-151,-97),3:(-125,-55),5:(-149,-24),6:(-137,-22),
                             7:(-91,16),8:(-47,19),9:(-20,-19),10:(-18,-20),12:(-77,16),15:LOW},
                          {0:CHEEK,2:(-46,11),4:(-22,42),5:(-22,63),7:(-35,55),9:(-133,8),11:(-116,21),15:CHEEK},
                          **leg('Right',{0:(-105,-135,-42),2:(-95,-150,-53),3:(-57,-138,-83),4:(-13,-136,-97),
                                         5:(-7,-122,-87),6:(-4,-115,-82),7:(-24,-118,-84),8:(-81,-149,-74),
                                         9:(-117,-151,-53),11:(-118,-145,-45),15:(-106,-134,-42)}),
                          **leg('Left',{0:(-38,-87,-42),2:(-22,-120,-42),3:(-65,-111,-76),4:(-82,-138,-96),
                                        5:(-66,-154,-112),6:(-60,-151,-100),7:(-37,-118,-63),8:(-38,-93,-42),
                                        9:(-25,-100,-42),11:(-26,-98,-42),15:(-38,-87,-42)})))


def ankle_sweep():
    # Sit right down on the rear heel. Keep the toe of the sweeping boot clear of the floor.
    n = 13
    return pose('Capoeira/rasteira 1',[6,9,12,15,17,19,21,23,25,27,29,31,33],
                kind='kick',strikes=[5],limb=HEEL,cancel=10,centre='still',
                stance_yaw={0:50,3:20,5:59,7:68,12:50},chest_yaw={0:43,3:5,5:46,8:65,12:43},
                wind={0:.04,3:.16,6:.32,12:.05},
                point=aim(n,{0:LOW,2:(-128,-82),4:(-153,-115),6:(-154,-103),8:(-147,-80),12:LOW},
                          {0:CHEEK,2:(-44,13),4:(-16,34),6:(-21,31),8:(-28,16),12:CHEEK},
                          **leg('Left',{0:(-39,-88,-42),2:(-28,-93,-42),3:(-19,-76,-33),4:(-15,-41,-19),
                                        5:(-20,-32,4),6:(-19,-34,2),7:(-18,-42,-25),9:(-27,-96,-42),12:(-40,-88,-42)}),
                          **leg('Right',{0:(-107,-131,-42),2:(-68,-152,-42),4:(-17,-167,-49),
                                         5:(-19,-165,-56),6:(-22,-166,-54),8:(-24,-162,-48),10:(-85,-146,-45),12:(-107,-131,-42)})))


def axe_heel():
    # The knee leads up. Straighten above his head, then drop the heel past his shoulder.
    n = 16
    return pose('Capoeira/martelo 3',[16,18,21,23,26,29,31,33,36,38,40,42,44,46,49,52],
                kind='kick',strikes=[7],limb=HEEL,cancel=13,centre='still',
                stance_yaw={0:50,4:26,7:53,10:65,15:50},chest_yaw={0:43,4:8,7:29,10:58,15:43},
                wind={0:.05,4:.21,7:.31,11:.18,15:.05},
                point=aim(n,{0:LOW,3:(-103,46),5:(-153,-57),7:(-147,-45),9:(-161,-83),12:(-139,-57),15:LOW},
                          {0:CHEEK,3:(-25,32),5:(-44,34),7:(-23,21),10:(-21,19),15:CHEEK},
                          **leg('Left',{0:(-41,-88,-42),2:(-4,-109,-68),3:(36,-76,-68),4:(61,-14,-23),
                                        5:(50,38,10),6:(37,26,8),7:(-25,-36,-13),8:(-31,-43,-20),
                                        9:(-15,-50,-45),11:(-24,-108,-55),13:(-31,-97,-43),15:(-41,-88,-42)}),
                          **leg('Right',{0:(-106,-133,-42),2:(-78,-116,-46),4:(-78,-98,-50),6:(-80,-98,-49),
                                         8:(-74,-112,-42),10:(-61,-133,-43),12:(-77,-133,-43),15:(-106,-133,-42)})))


CLIPS.update({'akari.flyingKnee': flying_knee(), 'akari.ankleSweep': ankle_sweep(), 'akari.axeHeel': axe_heel()})


def crimson_palm():
    # Show the heel of the right palm inside her guard before she drives it out.
    return box(PUNCH,[1,2,3,4,5,6,7,9,11,12,13,15,17,19,22,25,27],[8],[REAR],
               {0:LOW,2:(-122,-7),4:(-83,43),6:(-77,40),7:(-49,9),8:(-14,-7),
                9:(-11,-9),10:(-20,-13),12:(-39,4),14:(-98,10),16:LOW},
               {0:CHEEK,2:(-39,29),4:(-22,24),6:(-16,32),7:(-64,45),8:(-143,-17),10:(-153,-28),
                12:(-128,8),14:(-71,34),16:CHEEK},
               {0:50,4:61,6:53,8:-18,10:-22,16:50},{0:43,4:68,6:56,8:-64,10:-67,16:43},
               {0:-6,4:-9,6:1,8:30,9:32,11:27,16:-6},
               {0:23,4:21,6:23,8:32,11:32,16:23},reach={0:.985,4:.95,6:.91,8:.956,11:.95,16:.985},
               front={0:23,4:26,7:26,8:18,11:18,16:23},right=palms(17,3,13),
               wind={0:.04,5:.14,7:.2,9:.38,13:.17,16:.05},cancel=14)


def weave_snap():
    # Slip outside the blow, plant the back heel and bring the hook over his guard.
    clip = box(*splice(('Capoeira/esquiva 2',[11,14,16,17,15]),('Unarmed/Hook Punch',[38,40,42,44,47,50,53,55,56])),
               [5],[FRONT],
               {0:LOW,2:(-137,-34),3:(-149,-36),4:(-153,-58),5:HIP,7:(-142,-15),10:(-109,14),13:LOW},
               {0:CHEEK,2:(-30,57),3:(-28,64),4:(-26,47),5:(-6,-33),6:(-1,-40),7:(-5,-47),
                9:(-57,13),11:(-71,42),13:CHEEK},
               {0:50,2:22,3:19,5:58,7:67,13:50},{0:43,2:3,3:-8,5:68,7:74,13:43},
               {0:-6,2:1,3:7,4:25,5:24,6:27,8:17,13:-6},
               {0:23,2:16,3:16,5:31,7:31,13:23},reach={0:.985,2:.979,3:.98,5:.973,7:.98,13:.985},
               front={0:23,2:29,3:29,5:18,7:18,13:23},wind={0:.04,2:-.12,3:-.12,5:.25,7:.28,13:.05},cancel=11)
    # The slip was recorded with the other foot forward. Keep her left boot in front through the splice.
    clip['point'].update(RightUpLeg=(-104,.99),RightLeg=(-138,.99),LeftUpLeg=(-34,.99),LeftLeg=(-89,.99))
    return clip


CLIPS.update({'akari.crimsonPalm': crimson_palm(), 'akari.weaveSnap': weave_snap()})


def trapping_hands():
    # Beat his guard down with the right, come over it on the left. Catch him between
    # the two forearms and turn both palms out, one above the other.
    source, frames = splice(('Unarmed/Elbow Punching',[10,13,16,18,20,22,24,26,28,31,35,40]),
                            (GUARD,[38,41,42,43,45,47,50,53,57,60]))
    return box(source,frames,[3,7,13],[REAR,FRONT,(REAR,FRONT)],
               {0:LOW,1:(-95,10),2:(-53,28),3:(-2,-32),4:(4,-45),5:(-21,-47),
                6:(-58,9),7:(-96,-13),8:(-115,-14),10:(-87,14),11:(-73,17),12:(-48,7),
                13:(-21,-12),14:(-20,-15),15:(-25,-23),17:(-58,1),19:(-111,-9),21:LOW},
               {0:CHEEK,2:(-61,39),3:(-92,41),5:(-62,51),6:(-46,76),7:(-49,54),8:(-44,60),
                9:(-41,77),11:(-56,46),12:(-29,14),13:(-8,-4),14:(-9,-5),
                15:(-11,-13),17:(-36,16),19:(-58,31),21:CHEEK},
               {0:50,3:4,4:0,7:55,8:61,11:37,13:19,15:16,21:50},
               {0:43,2:7,3:-41,4:-47,7:58,8:67,11:35,13:4,14:1,21:43},
               {0:-6,3:27,5:26,7:58,8:59,9:35,11:3,13:45,14:47,16:33,21:-6},
               {0:23,3:29,5:29,7:29,11:24,13:32,16:32,21:23},
               reach={0:.985,3:.958,7:.851,8:.858,10:.918,13:.965,16:.955,21:.985},
               front={0:23,2:26,3:20,7:20,11:26,13:19,16:19,21:23},
               right=palms(22,10,18),left=palms(22,10,18),
               wind={0:.04,3:.18,7:.21,11:.08,14:.31,17:.18,21:.05},cancel=19)


# The lock and the answer meet on the same pair of crossed forearms.
BRACE_R, BRACE_L = (6,-47), (-47,43)


def iron_bridge():
    return box(GUARD,[1,3,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19],[2],[REAR],
               {0:LOW,1:(-54,2),2:BRACE_R,4:(3,-49),8:BRACE_R,9:(5,-48),10:(-21,-61),
                12:(-104,-83),14:(-145,-89),16:LOW},
               {0:CHEEK,1:(-34,24),2:BRACE_L,4:(-49,44),8:BRACE_L,9:(-47,45),10:(-43,21),
                12:(-68,-27),14:(-77,-12),16:CHEEK},
               {0:50,2:33,5:29,9:33,12:54,16:50},{0:43,2:23,5:19,9:23,12:46,16:43},
               {0:-6,2:6,5:3,9:6,12:15,16:-6},{0:23,2:22,9:22,12:26,16:23},
               reach={0:.985,2:.91,5:.896,9:.91,12:.93,16:.985},front={0:23,2:26,9:26,16:23},
               wind={0:.04,2:.12,8:.07,10:.13,16:.04})


def bridge_answer():
    return box(*splice((GUARD,[1,5,8]),(ELBOW,[16,19,21,22]),(CROSS,[26,30,34,35,37,39,42,44,46])),
               [4,9],[FRONT,REAR],
               {0:LOW,1:BRACE_R,2:(7,-48),3:(-24,-65),4:(-105,-38),5:HIP,6:(-131,-17),
                7:(-101,11),8:(-48,18),9:(-15,-13),10:(-13,-16),11:(-18,-12),13:(-83,22),15:LOW},
               {0:CHEEK,1:BRACE_L,2:(-42,67),3:(-42,85),4:(-49,65),5:(-47,69),6:(-46,58),
                7:(-67,41),8:(-97,24),9:(-135,1),10:(-144,-12),12:(-99,18),15:CHEEK},
               {0:50,1:33,2:29,4:61,5:65,7:35,9:-16,11:-18,15:50},
               {0:43,1:23,2:13,4:66,5:71,7:26,9:-58,10:-63,15:43},
               {0:-6,1:6,2:3,4:31,5:33,7:9,9:21,10:23,15:-6},
               {0:23,1:22,4:29,6:28,7:25,9:32,11:32,15:23},
               reach={0:.985,1:.91,4:.883,7:.96,9:.975,15:.985},
               front={0:23,1:26,4:20,7:26,9:19,11:19,15:23},
               rings=[5]*9+[4]*4+[5]*3,wind={0:.05,4:.2,7:.12,10:.29,15:.05},cancel=13)


CLIPS.update({'akari.trappingHands': trapping_hands(), 'akari.ironBridge': iron_bridge(),
              'akari.ironBridge.answer': bridge_answer()})
