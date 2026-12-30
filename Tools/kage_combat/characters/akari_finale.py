"""The two shifts and Tenfold Judgment. The game gives her height and the flying rings.

The beat numbers count sixtieths of a second. The strikes mark the casts for the sheets.
There is no contact with her body in any of the five moves.
"""
from characters.akari_states import CHEEK, IDLE, LOW, aim, pose, track

READY = IDLE['source']
BURST = 'akari:Standing 2H Magic Area Attack 02'
RISE = 'akari:Standing 2H Cast Spell 01'
CROUCH = 'akari:Female Crouch Pose'
OPEN = 'akari:Female Action Pose'
SPRING = 'akari:jump'
HANG = 'akari:Female Dynamic Pose'
CAST = 'akari:Standing 1H Magic Attack 02'
PUNCH = 'Unarmed/Punching'
DROP = 'akari:Standing 2H Magic Area Attack 01'
REST = 'akari:idle'


def orbit():
    # Coil over the planted feet. At the release the wrists fly apart and the outer four leave together.
    n = 36
    worn = [5]*18+[3]*18
    return pose([(0,READY,1),(5,BURST,9),(18,BURST,33),(30,BURST,47),(36,BURST,56),(43,BURST,64),
                 (60,BURST,74),(64,BURST,77),(70,READY,1)],list(range(0,72,2)),
                strikes=[18],limb=('LeftHand',.5),rings=worn,off_rings=worn,
                wind={0:.03,9:.1,16:.04,18:.72,22:.55,35:.18},
                stance_yaw={0:50,12:34,17:41,20:56,35:50},chest_yaw={0:43,8:18,15:11,18:69,21:76,35:43},
                stand=dict(front=23,back=23,flat=True,reach=track(n,{0:.985,11:.91,16:.88,19:.997,27:.99,35:.985})),
                bend=dict(Spine=track(n,{0:-6,11:5,16:12,19:-14,27:-9,35:-6})),
                point=aim(n,{0:LOW,5:(-155,-112),10:(-101,3),14:(-48,67),16:(-35,72),17:(-91,-17),
                             18:(-162,-157),20:(-202,-199),26:(-192,-187),31:(-159,-118),35:LOW},
                          {0:CHEEK,6:(-30,1),10:(-49,39),16:(-53,78),18:(22,26),20:(35,34),
                           26:(21,30),31:(-35,26),35:CHEEK},weight=.98))


def hannya():
    # The wrists empty on 40. Her near palm brushes up the face and uncovers the mask on 62.
    n = 63
    worn = [3]*20+[0]*43
    return pose([(0,READY,1),(8,CROUCH,1),(13,CROUCH,2),(17,RISE,18),(23,RISE,33),
                 (31,RISE,41),(35,RISE,47),(37,RISE,50),(40,OPEN,1),(53,OPEN,2),(62,READY,1)],
                list(range(n)),stance='crimson',rings=worn,off_rings=worn,mask=[0]*31+[1]*32,
                right=['fist']*23+['palm']*14+['fist']*26,strikes=[39],limb=('LeftHand',.5),
                wind={0:.18,10:.03,20:.35,30:.15,38:.4,40:.87,54:.42,62:.32},
                stance_yaw={0:50,13:38,28:41,38:52,62:50},chest_yaw={0:43,12:29,24:36,32:50,40:65,55:61,62:43},
                stand=dict(front=23,back=23,flat=True,reach=track(n,{0:.985,10:.82,16:.84,22:.91,34:.996,39:.912,48:.934,62:.985})),
                bend=dict(Spine=track(n,{0:-6,10:-28,17:1,23:6,32:-4,37:-12,40:-4,53:-9,62:-6})),
                point=aim(n,{0:LOW,8:(-94,-12),14:(-71,35),18:(-82,28),20:(-119,-31),24:(-77,31),
                             28:(-46,84),31:(-25,99),34:(12,102),37:(47,103),40:(-138,-158),
                             43:(-170,-177),52:(-157,-141),58:(-147,-99),62:LOW},
                          {0:CHEEK,9:(-35,2),15:(-50,35),20:(-30,-19),24:(-73,-4),31:(-127,-82),
                           36:(-84,35),39:(-6,-14),42:(-12,-18),52:(-24,-9),59:(-52,21),62:CHEEK},weight=.985))


CLIPS = {'akari.shiftOrbit':orbit(), 'akari.shiftHannya':hannya()}

# The raised knee and pointed rear boot stay in place across both cuts in the air.
SUSPENDED = dict(RightUpLeg=-99, RightLeg=-112, RightFoot=-104, LeftUpLeg=14, LeftLeg=-116, LeftFoot=-106)
HIGH, LEAD = (109,101), (-16,-18)
DOWN = (-42,-55), (-33,-45)
BEATS = (40,68,94,118,130,152,163,174,194,228)


def requiem():
    n = 30
    # The jump take starts with both boots together. Keep her wide footing until she leaves the floor on 9.
    dip = dict(RightUpLeg=(-112,-95,-112),RightLeg=(-117,-155,-119),RightFoot=(-42,-42,-76),
               LeftUpLeg=(-51,-18,-38),LeftLeg=(-67,-94,-78),LeftFoot=(-42,-42,-68))
    legs = {bone:({0:a,3:b,5:c,10:SUSPENDED[bone]},1.) for bone,(a,b,c) in dip.items()}
    return pose([(0,READY,1),(4,SPRING,8),(6,SPRING,13),(12,SPRING,21),(19,SPRING,25),(28,HANG,1),(58,HANG,2)],
                list(range(0,60,2)),stance='demon',ground='body',settle=False,strikes=[12],limb=('LeftHand',.5),
                stance_yaw={0:50,4:34,9:36,29:38},chest_yaw={0:43,4:33,11:51,15:65,29:62},
                wind={0:.32,4:.12,9:-.37,12:.69,17:.38,29:.24},
                bend=dict(Spine=track(n,{0:-6,4:7,8:-6,14:-18,29:-13})),
                point=aim(n,{0:LOW,4:(-171,-180),6:(-137,-115),9:(-30,15),12:(69,92),
                             14:(120,107),20:(114,104),29:HIGH},
                          {0:CHEEK,4:(-89,-81),8:(-34,-23),12:(8,10),14:(-12,-14),29:LEAD},**legs))


def judgment():
    # One exposure every two frames. Every beat has a lift, a hard downstroke and a short follow-through.
    n = 125
    right,left = {0:HIGH,12:(126,107)}, {0:LEAD,12:(-9,8)}
    turn,bow,wind = {0:62},{0:-13},{0:.24}
    sources = [(0,HANG,2),(13,HANG,2)]
    limbs = []
    for i,beat in enumerate(BEATS[:-1]):
        at = beat/2
        near = i%2==0
        arm,other = (right,left) if near else (left,right)
        until = (beat+BEATS[i+1])//4
        limbs.extend([('RightHand' if near else 'LeftHand',.5)]*(until-len(limbs)))
        arm[at-3] = (111,98) if near else (49,62)
        arm[at] = (-19,-47) if near else (-13,-34)
        arm[at+1] = (-38,-61) if near else (-24,-46)
        other[at] = (-64,18) if near else (-130,-45)
        turn.update({at-3:56,at:26 if near else 68})
        bow.update({at-3:-12,at:6,at+2:4})
        wind.update({at-3:.25,at:.57,at+2:.39})
        take = PUNCH if near else CAST
        sources.extend([(at-3,take,7 if near else 16),(at,take,12 if near else 22),(at+2,take,14 if near else 25)])
    # Hang over the last ring for a long breath. Both arms drive it down.
    sources.extend([(104,HANG,1),(110,HANG,2),(114,CAST,22),(120,CAST,26),(124,CAST,27)])
    right.update({104:(79,94),110:(125,111),112:(103,94),114:(-18,-36),117:DOWN[0],124:DOWN[0]})
    left.update({104:(41,60),110:(61,68),112:(47,60),114:(-2,-19),117:DOWN[1],124:DOWN[1]})
    turn.update({104:49,110:66,114:23,124:32})
    bow.update({104:-11,110:-21,114:14,117:17,124:10})
    wind.update({103:.24,110:.08,114:.86,120:.56,124:.31})
    legs = {bone:(angle,1.) for bone,angle in SUSPENDED.items()}
    limbs.extend([(('RightHand',.5),('LeftHand',.5))]*(n-len(limbs)))
    # Breathe on the long upbeats. The quick pairs and triple have no pause.
    frames = list(range(n))
    chest = track(n,turn)
    for first,last in ((1,13),(26,31),(40,44),(53,56),(70,73),(104,110),(118,124)):
        for k in range(first,last):
            frames[k],chest[k] = last,chest[last]
    return pose(sources,frames,fps=30,stance='demon',enter=False,settle=False,ground='body',limbs=limbs,breathe=True,
                strikes=[t//2 for t in BEATS],stance_yaw=38,chest_yaw=chest,wind=wind,
                bend=dict(Spine=track(n,bow)),point=aim(n,right,left,weight=.985,**legs))


def spent():
    # On one knee at 14. Her weight stays there through 64, then moves slowly onto the forward sole.
    n = 65
    # Tuck the back toe under to get up. The front heel bears the weight from the landing.
    rise = dict(RightUpLeg=(-100,-104,-105,-113),RightLeg=(-193,-183,-155,-127),RightFoot=(-176,-128,-66,-42),
                LeftUpLeg=(2,-5,-33,-48),LeftLeg=(-97,-97,-90,-79),LeftFoot=(-42,-42,-42,-42))
    legs = {bone:({0:SUSPENDED[bone],3:SUSPENDED[bone],7:a,38:a,46:b,53:c,59:d},{0:1,59:1,63:0})
            for bone,(a,b,c,d) in rise.items()}
    # Her front thigh follows, so that knee and heel both rest on the deck all the way up.
    level = {7:2,26:3,34:4,38:6,42:7,44:0,46:-5,48:-16,50:-25,53:-33,56:-42,59:-48,62:-58}
    legs['LeftUpLeg'] = {0:SUSPENDED['LeftUpLeg'],3:SUSPENDED['LeftUpLeg'],**level},{0:1,59:1,63:0}
    return pose([(0,CAST,27),(3,DROP,30),(6,DROP,39),(9,DROP,45),(20,DROP,48),(32,DROP,52),
                 (39,REST,1),(48,REST,15),(54,REST,28),(62,READY,1),(64,READY,2)],
                list(range(n)),fps=30,stance='demon',enter=False,ground=['body']*49+['foot']*16,
                strikes=[7],limb=('LeftHand',.5),wind={0:.31,5:-.23,8:.47,16:.11,39:.06,56:.16,64:.32},
                stance_yaw={0:38,7:31,21:38,45:38,61:50},chest_yaw={0:32,7:25,14:34,39:38,60:43},
                bend=dict(Spine=track(n,{0:10,4:2,8:4,18:0,31:4,39:31,44:26,48:31,56:7,62:-6})),
                point=aim(n,{0:DOWN[0],4:(-90,-80),8:(-86,-81),29:(-87,-83),42:(-94,-71),51:(-121,-46),63:LOW},
                          {0:DOWN[1],5:(-28,-20),9:(-50,-41),28:(-56,-37),40:(-57,-29),51:(-49,6),63:CHEEK},**legs))


CLIPS.update({'akari.requiem':requiem(), 'akari.requiem.judgment':judgment(), 'akari.requiem.spent':spent()})
