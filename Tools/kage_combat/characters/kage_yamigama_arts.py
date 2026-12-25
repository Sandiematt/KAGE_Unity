"""Yamigama's own arts: Reaper's Lasso, the Tether Wheel, the Shadow Reap and the whole of Reaper's Requiem. Frames and blows: docs/legendary-arts.md.
The chain's fields (ring, orbit, wind, pin, nod, tumble and the older ones) are explained in kage_yamigama_parts.py.

Every exposure is a row, and rows() turns them into a clip on one splice, two source frames an exposure, as join() of kage_finishers.py does. A row is
e(take, frame, R, L, blade, chain, spine, yaw, ...):
  take, frame   the body under it all: his legs, his hips and how the trunk moves. Neighbouring rows of one take play it, others blend
  R, L          upper arm and forearm of the sickle's arm and of the chain's, degrees up from ahead. Numbers run on past a turn and never jump
  blade         the sickle's handle, the same way
  chain         (cast, swing, bow): mm the weight is out from the left fist, the way it is out, and the chain's bend
  spine         how far he is bowed, below 0 how far he leans back
  yaw           (hips, chest): how far they are open to the camera
  any other     a field of that exposure. aims: {bone: angle} or {bone: (angle, weight)} for a leg or a shoulder. bends: {bone: degrees}

calm=1 on a clip keeps the strip on the deck and not on his hips, so that a planted foot stays where it is. A take written over() is the same take under
another path: between it and its twin the hips don't travel, for a leap whose way the game goes itself.
"""
from characters.kage_finishers import BONES, SPLICE

MAGIC = 'Pro Magic Pack/Standing '
SHIELD = 'Pro Sword and Shield Pack/sword and shield '
IDLE = 'Pro Magic Pack/standing idle 02'
KNEE = 'Agile/Flying Knee Punch Combo'
LEAP = 'Standing Melee Run Jump Attack'         # its hips go up to 1.99 m
HAUL = MAGIC+'2H Magic Attack 05'               # both hands down to the deck, and something heavy up out of it
HURL = MAGIC+'2H Magic Attack 01'               # bent back over the shoulder, then both arms ahead with the body after them
SLAM = MAGIC+'2H Magic Area Attack 01'          # up with both arms, and down on the knee
BURST = MAGIC+'2H Magic Area Attack 02'         # sinks and gathers, then up with both arms open
REAP = MAGIC+'1H Magic Attack 02'               # over and down ahead, sinking into the knees
SCOOP = MAGIC+'1H Magic Attack 03'              # out of a crouch up over the head
PITCH = MAGIC+'Idle 04'                         # the knee drawn up, a long step, the great throw
GATHER = SHIELD+'power up'                      # both forearms crossed before the face, then thrown apart
PLUNGE = SHIELD+'casting'                       # down on the knee, the point into the deck

M = 49.24       # mm to the game's metre
# At rest, as in Idle (kage_yamigama.py)
R0, L0, BLADE0 = (-166,74), (-58,-14), 100
PLAIN = dict(ring=90, orbit=0, wind=0, pin=0, wx=2, wz=.07, nod=0, roll=0, taut=0, whip=0, ground='foot', air=0)


def over(take):
    """The same take under another path."""
    return './'+take


def e(take, frame, R=R0, L=L0, blade=BLADE0, chain=(19,-90,0), spine=2, yaw=(50,43), hold=1, aims=None, bends=None, **fields):
    """One exposure, or hold of them with the take running on half a source frame each."""
    unknown = set(fields)-set(PLAIN)-{'turn','weapon_yaw','grip'}
    assert not unknown, ('a row knows no', unknown)
    row = dict(take=take, R=R, L=L, blade=blade, chain=chain, spine=spine, yaw=yaw, aims=aims or {}, bends=bends or {}, fields=fields)
    return [dict(row, frame=round(frame+.5*k,2)) for k in range(hold)]


def rows(*table, **whole):
    """The clip of a table of rows. whole holds the clip's own fields: kind, strikes, cancel and the rest."""
    table = [r for row in table for r in row]
    n = len(table)
    each = lambda pick: [round(pick(r),2) for r in table]
    spec = dict(source=[(k*SPLICE,r['take'],r['frame']) for k,r in enumerate(table)], frames=[k*SPLICE for k in range(n)], blade=each(lambda r: r['blade']),
                stance_yaw=each(lambda r: r['yaw'][0]), chest_yaw=each(lambda r: r['yaw'][1]))
    for i,name in enumerate(('cast','swing','bow')):
        spec[name] = each(lambda r: r['chain'][i])
    for name,plain in PLAIN.items():
        values = [r['fields'].get(name,plain) for r in table]
        if name=='ring' or any(v!=plain for v in values):
            spec[name] = values
    for name,field in (('turn','yaw'),('weapon_yaw','weapon_yaw')):
        if any(name in r['fields'] for r in table):
            spec[field] = [r['fields'].get(name,0) for r in table]
    grip = [r['fields'].get('grip',.95) for r in table]
    point = {'RightArm':([r['R'][0] for r in table],grip), 'RightForeArm':([r['R'][1] for r in table],grip),
             'LeftArm':([r['L'][0] for r in table],grip), 'LeftForeArm':([r['L'][1] for r in table],grip)}
    for bone in {b for r in table for b in r['aims']}:
        found = [r['aims'].get(bone) for r in table]
        found = [v if v is None or isinstance(v,tuple) else (v,.9) for v in found]
        # Where a row doesn't aim the bone, the angle of the nearest row that does stands by with no weight.
        known = [k for k,v in enumerate(found) if v]
        point[bone] = ([found[min(known,key=lambda j: abs(j-k))][0] for k in range(n)], [v[1] if v else 0 for v in found])
    spec['point'] = {b: point[b] for b in sorted(point,key=BONES.index)}
    bend = {'Spine': each(lambda r: r['spine'])}
    for bone in {b for r in table for b in r['bends']}:
        bend[bone] = [r['bends'].get(bone,0) for r in table]
    spec['bend'] = {b: bend[b] for b in sorted(bend,key=BONES.index)}
    spec.update(whole)
    return spec


def tuck(lean, thighs=(-20,-46), shins=(-128,-140), weight=.85):
    """Both legs drawn up under a body that has gone over by lean degrees."""
    return {b: (a-lean,weight) for b,a in zip(('RightUpLeg','RightLeg','LeftUpLeg','LeftLeg'),(thighs[0],shins[0],thighs[1],shins[1]))}


AHEAD = {'LeftShoulder': (0,.9)}        # the casting shoulder brought forward

# ---- Reaper's Lasso: two turns of the chain over his head, he round with it, and the weight thrown down over the foe. The game gives the height.
A = dict(ground='body', air=1)
LASSO = rows(
    e(KNEE,21,  (-164,90), (10,56),  112, (20,-90,0),  -4,  (46,40), ring=80, **A),
    e(KNEE,23,  (-160,130),(56,84),  140, (30,-190,4), -8,  (44,36), ring=40, turn=-30, weapon_yaw=30, **A),
    e(KNEE,25.5,(-158,172),(80,98),  166, (38,-320,5), -10, (40,34), ring=20, turn=-90, weapon_yaw=90, **A),
    e(KNEE,28,  (-158,184),(86,86),  174, (44,-500,6), -10, (40,34), ring=15, turn=-160, weapon_yaw=160, **A),
    e(KNEE,30.5,(-158,188),(82,98),  176, (47,-700,5), -8,  (40,34), ring=14, turn=-240, weapon_yaw=240, whip=1, **A),
    e(KNEE,33,  (-150,196),(88,84),  180, (47,-885,5), -12, (42,36), ring=14, turn=-318, weapon_yaw=318, whip=1, **A),
    e(KNEE,35.5,(-60,316), (116,146),330, (52,-940,8), -26, (30,6),  ring=62, turn=-360, weapon_yaw=360, whip=1, **A),
    e(KNEE,41,  (-150,206),(-16,-22),200, (1.15*M,-1118,0), 24, (62,70), ring=90, turn=-360, weapon_yaw=360, whip=1, aims=AHEAD, **A),
    e(KNEE,42.2,(-156,204),(-22,-28),196, (1.18*M,-1122,0), 28, (64,72), ring=90, turn=-360, weapon_yaw=360, whip=1, aims=AHEAD, **A),
    e(KNEE,43.6,(-160,190),(-50,-20),180, (60,-1128,-8), 24, (58,60), turn=-360, weapon_yaw=360, whip=1, **A),
    e(KNEE,45.4,(-164,160),(-96,8),  156, (46,-1140,-12),16, (50,44), turn=-360, weapon_yaw=360, **A),
    e(KNEE,47.4,(-166,128),(-84,2),  134, (30,-1160,-8), 14, (48,42), turn=-360, weapon_yaw=360, ground='body'),
    e(KNEE,49.4,(-166,100),(-58,0),  116, (21,-1172,0),  12, (48,42), turn=-360, weapon_yaw=360, ground='body'),
    e(KNEE,50.6,(-166,84), (-50,0),  106, (17,-1170,0),  10, (50,43), turn=-360, weapon_yaw=360, ground='body'),
    kind='slash', strikes=[4,7], cancel=11, settle=False, centre='still')

# ---- the Tether Wheel: the weight bites into the deck 2.1 m ahead, he hauls himself along the chain off his feet, over once round the scythe, and down
# on the cut. The game carries him 2 m ahead between exposure 7 and 13, evenly; wx is where the weight then stands before him.
TETHER = rows(
    e(HAUL,1,   R0, L0, 100, (19,-90,0), 2, (50,43)),
    e(HAUL,9,   (-160,84), (-84,-120), 108, (26,-176,5), -6, (46,34), whip=1),
    e(HAUL,13,  (-156,96), (-228,-236),120, (44,-236,9), -16,(34,10), whip=1),
    e(HAUL,15.5,(-152,110),(-268,-284),130, (70,-300,9), -18,(40,20), whip=1),
    e(HAUL,20,  (-150,150),(-392,-398),152, (80,-396,0), 14, (64,72), pin=1, wx=2.1, wz=.07, whip=1, aims=AHEAD),
    e(HAUL,21.2,(-152,160),(-396,-402),158, (80,-398,0), 18, (66,74), pin=1, wx=2.1, wz=.07, whip=1, aims=AHEAD),
    e(HAUL,40,  (-150,176),(-374,-378),168, (80,-398,0), -26,(60,60), pin=1, wx=2.1, wz=.07, nod=-6),
    e(HAUL,31,  (-160,182),(-392,-394),172, (80,-398,0), 4,  (46,32), pin=1, wx=2.1, wz=.07),
    e(LEAP,29.4,(-176,176),(-404,-402),168, (80,-398,0), 8,  (36,20), pin=1, wx=1.84, wz=.07, ground='natural', bends=dict(Hips=38), nod=-10,
      aims={'RightUpLeg':(-150,.7),'RightLeg':(-176,.7),'LeftUpLeg':(-134,.7),'LeftLeg':(-182,.7)}),
    e(over(LEAP),30.8,(-206,146),(-440,-416),136, (70,-406,0), 14, (30,10), pin=1, wx=1.53, wz=.07, ground='natural', bends=dict(Hips=78), aims=tuck(70)),
    e(LEAP,31.3,(-352,4),(-540,-500), 0, (50,-430,4), 26, (30,10), pin=0, wx=1.1, wz=.3, ground='natural', bends=dict(Hips=150), aims=tuck(140)),
    e(over(LEAP),30.8,(-514,-164),(-640,-596),-164, (38,-560,6), 28, (30,10), wx=1.1, wz=.3, ground='natural', bends=dict(Hips=244), aims=tuck(236)),
    e(LEAP,29.6,(-676,-314),(-728,-684),-318, (36,-720,5), 22, (34,16), wx=1.1, wz=.3, ground='natural', bends=dict(Hips=322),
      aims={'RightUpLeg':(-370,.6),'RightLeg':(-450,.6),'LeftUpLeg':(-400,.6),'LeftLeg':(-440,.6)}),
    e(PLUNGE,50.6,(-748,-392),(-860,-880),-396, (30,-800,2), 16, (40,24), bends=dict(Hips=360)),
    e(PLUNGE,53, (-756,-404),(-900,-912),-404, (26,-820,0), 18, (40,22), bends=dict(Hips=360)),
    e(PLUNGE,55, (-758,-406),(-906,-918),-406, (22,-812,0), 18, (40,22), bends=dict(Hips=360), nod=8),
    e(PLUNGE,64, (-756,-404),(-900,-908),-402, (20,-812,0), 16, (40,22), bends=dict(Hips=360), nod=8),
    e(PLUNGE,72, (-740,-380),(-872,-860),-380, (19,-810,0), 10, (42,26), bends=dict(Hips=360)),
    e(PLUNGE,77, (-690,-340),(-830,-790),-336, (22,-816,3), 4,  (44,32), bends=dict(Hips=360)),
    e(PLUNGE,81, (-610,-306),(-800,-752),-296, (24,-822,3), 0,  (46,38), bends=dict(Hips=360)),
    e(PLUNGE,85, (-548,-290),(-784,-738),-270, (21,-816,1), 0,  (48,41), bends=dict(Hips=360)),
    e(PLUNGE,89.5,(-526,-286),(-778,-734),-260, (19,-810,0), 2, (50,43), bends=dict(Hips=360)),
    kind='slash', strikes=[4,10,12], cancel=18, settle=True, calm=1, tumble=True)

# ---- the Shadow Reap: he folds into his own shadow with the chain drawn round him, and rises behind the foe with both arms swept back. Sickle from above
# and weight from below cross in it, and are torn open again. The game hides him in 4 and 5 and turns him round.
SHADOW = rows(
    e(IDLE,5),
    e(BURST,21, (-146,76), (-60,16),  108, (24,-190,3), 8,  (50,40), ring=30, orbit=.6, wind=.5),
    e(BURST,30, (-118,70), (-70,52),  122, (26,-330,2), 18, (48,32), ring=16, orbit=1, wind=1.1, nod=10),
    e(BURST,39, (-98,58),  (-80,72),  136, (25,-470,0), 30, (44,26), ring=14, orbit=1, wind=1.5, nod=22),
    e(BURST,43, (-94,54),  (-84,76),  142, (23,-600,0), 38, (42,24), ring=14, orbit=1, wind=1.6, nod=26),
    e(BURST,45, (-94,54),  (-84,76),  144, (22,-700,0), 38, (42,24), ring=14, orbit=1, wind=1.4, nod=26),
    e(BURST,49, (-150,110),(-120,-60),150, (24,-840,4), 14, (36,14), ring=70, orbit=0, wind=0),
    e(HURL,27,  (-192,158),(-150,-152),156, (38,-874,5), -14,(26,2), nod=-6),
    e(HURL,30.5,(-202,164),(-160,-168),164, (46,-894,4), -22,(22,-6), nod=-8),
    e(HURL,37,  (-352,10), (-6,8),    16,  (24,-716,0), 14, (36,34)),
    e(HURL,39.5,(-376,-14),(22,32),   -14, (25,-692,0), 20, (40,40)),
    e(HURL,41.5,(-386,-28),(32,46),   -30, (24,-676,2), 24, (40,38), nod=5),
    e(BURST,55.5,(-346,18),(-58,-50), 14,  (34,-764,0), 0, (54,60), roll=1, nod=-2),
    e(BURST,57, (-328,48), (-108,-118),46, (42,-836,0), -12,(58,68), roll=1, nod=-6),
    e(BURST,60, (-324,56), (-120,-132),56, (44,-852,-4), -14,(58,70), roll=1, nod=-6),
    e(BURST,63, (-324,57), (-120,-130),58, (40,-850,-6), -13,(58,68), roll=1, nod=-5),
    e(BURST,67, (-338,60), (-106,-100),66, (34,-838,-6), -8, (56,60), roll=1),
    e(BURST,73, (-390,68), (-88,-62), 82,  (28,-824,-4), -2, (54,52), roll=0),
    e(BURST,80, (-452,74), (-72,-34), 94,  (22,-818,0), 2,  (52,46)),
    e(BURST,88, (-506,75), (-62,-18), 99,  (19,-812,0), 2,  (50,44)),
    e(BURST,98, (-526,74), (-58,-14), 100, (19,-810,0), 2,  (50,43)),
    kind='slash', strikes=[9,12], cancel=17, settle=True, calm=1)

# ---- Reaper's Requiem, 84 exposures of four frames, 5.6 seconds (docs/legendary-arts.md).
FOE = dict(pin=1, wx=2.0, wz=1.15)      # where the bound foe stands, chest high


def leaping(frames, table):
    """The rows of the leap: its take and its twin in turn, so that he goes up and comes down over one spot. At the top two rows play the one take
    backwards: he hangs, and drifts .17 m back, which the way up out of the kneel spends again."""
    twin = (1,0,1,0,1,1,0,1)
    return [e(over(LEAP) if t else LEAP,f,*row[:-1],ground='natural',**row[-1]) for t,f,row in zip(twin,frames,table)]


REQUIEM = rows(
    # 0-9: the weight falls, and the chain is drawn round him. His head is bowed, his arms close.
    e(GATHER,1),
    e(GATHER,3,   (-150,76), (-52,2),   102, (21,-130,2), 3, (50,42), ring=60, orbit=.5, wind=.2, nod=4),
    e(GATHER,5,   (-124,82), (-50,32),  106, (25,-230,2), 5, (51,40), ring=24, orbit=1, wind=.5, nod=10),
    e(GATHER,7,   (-94,92),  (-48,66),  110, (27,-340,0), 7, (52,38), ring=16, orbit=1, wind=.8, nod=16),
    e(GATHER,8.6, (-70,102), (-47,94),  114, (28,-450,0), 9, (53,36), ring=15, orbit=1, wind=1.1, nod=20),
    e(GATHER,10,  (-57,109), (-48,116), 117, (28,-555,0), 10,(54,35), ring=14, orbit=1, wind=1.35, nod=23),
    e(GATHER,11,  (-51,113), (-50,126), 119, (28,-650,0), 11,(54,34), ring=14, orbit=1, wind=1.55, nod=25),
    e(GATHER,11.7,(-49,115), (-51,129), 120, (28,-735,0), 11,(54,34), ring=14, orbit=1, wind=1.7, nod=26),
    e(GATHER,12.2,(-48,116), (-52,131), 120, (28,-810,0), 12,(54,34), ring=14, orbit=1, wind=1.8, nod=26),
    e(GATHER,12.6,(-48,116), (-52,132), 120, (28,-875,0), 12,(54,34), ring=14, orbit=1, wind=1.8, nod=26),
    # 10-17: the arms open from crossed to wide, the ring of chain opens with them, his head comes up.
    e(GATHER,13.4,(-66,126), (-36,108), 122, (31,-950,0), 8, (56,42), ring=15, orbit=1, wind=1.55, nod=20),
    e(GATHER,14.6,(-104,146),(-16,76),  128, (37,-1040,0), 2,(58,54), ring=16, orbit=1, wind=1.2, nod=10),
    e(GATHER,16,  (-144,166),(-2,46),   134, (43,-1140,0),-4,(60,66), ring=17, orbit=1, wind=.85, nod=0),
    e(GATHER,17.6,(-170,176),(8,28),    138, (48,-1245,0),-8,(62,74), ring=18, orbit=1, wind=.55, nod=-8),
    e(GATHER,19.5,(-182,176),(14,22),   139, (51,-1350,0),-11,(62,78), ring=18, orbit=1, wind=.4, nod=-12),
    e(GATHER,23,  (-187,174),(17,23),   140, (52,-1450,0),-12,(62,79), ring=18, orbit=1, wind=.3, nod=-14),
    e(GATHER,28,  (-189,172),(19,25),   140, (52,-1545,0),-13,(62,79), ring=18, orbit=1, wind=.3, nod=-14),
    e(PITCH,107,  (-164,150),(44,66),   126, (48,-1650,2),-8,(60,60), ring=26, orbit=.7, wind=.15, nod=-6),
    # 18-21: the cast drawn back, the knee up, the sickle pointing at the foe.
    e(PITCH,112,  (-100,92), (84,116),  84,  (44,-1760,5),-8,(56,24), ring=60),
    e(PITCH,119,  (-44,36),  (112,144), 40,  (46,-1870,7),-10,(50,-8)),
    e(PITCH,127,  (-18,10),  (122,156), 14,  (50,-1962,8),-12,(48,-18)),
    e(PITCH,137,  (-14,4),   (112,150), 8,   (56,-2020,8),-12,(52,0), whip=1),
    # 22-25: the binding cast.
    e(PITCH,146.6,(-140,-150),(4,2),    168, (1.5*M,-2164,0),14,(66,74), whip=1, aims=AHEAD, **FOE),
    e(PITCH,150,  (-152,-164),(0,-2),   172, (1.5*M,-2164,0),18,(68,76), whip=1, aims=AHEAD, **FOE),
    e(PITCH,153,  (-154,-168),(0,-2),   172, (1.5*M,-2164,0),18,(68,76), whip=1, aims=AHEAD, **FOE),
    e(PITCH,158,  (-150,-160),(-4,0),   168, (1.5*M,-2164,0),14,(66,72), aims={'LeftShoulder':(0,.6)}, **FOE),
    # 26-29: he leans back with both fists on the chain and hauls it taut.
    e(PITCH,166,  (-104,-70),(-26,8),   130, (1.5*M,-2164,0),0, (58,56), **FOE),
    e(PITCH,172,  (-72,-8),  (-60,16),  96,  (1.5*M,-2164,0),-18,(54,46), nod=-4, **FOE),
    e(PITCH,176,  (-70,4),   (-76,18),  86,  (1.5*M,-2164,0),-27,(52,42), nod=-6, **FOE),
    e(PITCH,179,  (-68,6),   (-80,18),  84,  (1.5*M,-2164,0),-29,(52,42), nod=-6, **FOE),
    # 30-35: the first command. The sickle hand lifts, and falls.
    e(PITCH,186,  (-10,60),  (-74,12),  104, (1.5*M,-2164,0),-10,(54,52), **FOE),
    e(PITCH,195,  (70,112),  (-70,8),   138, (1.5*M,-2164,0),-12,(56,60), nod=-4, **FOE),
    e(REAP,18.5,  (2,-2),    (-84,-6),  2,   (1.5*M,-2164,0),12,(32,18), **FOE),
    e(REAP,20.5,  (-8,-12),  (-90,-10), -8,  (1.5*M,-2164,0),16,(28,12), **FOE),
    e(REAP,22.5,  (-10,-14), (-90,-10), -10, (1.5*M,-2164,0),16,(28,12), **FOE),
    e(REAP,25,    (-14,-18), (-86,-6),  -14, (1.5*M,-2164,0),15,(28,14), **FOE),
    # 36-41: the second. The hand is torn up.
    e(SCOOP,17,   (-60,-66), (-70,4),   -62, (1.5*M,-2164,0),20,(42,32), nod=6, **FOE),
    e(SCOOP,20.5, (-106,-118),(-62,8),  -112,(1.5*M,-2164,0),26,(46,38), roll=1, nod=8, **FOE),
    e(SCOOP,27,   (22,46),   (-88,-4),  58,  (1.5*M,-2164,0),-4,(26,14), roll=1, **FOE),
    e(SCOOP,31,   (66,80),   (-96,-10), 88,  (1.5*M,-2164,0),-14,(22,8), roll=1, nod=-8, **FOE),
    e(SCOOP,34,   (72,86),   (-96,-10), 94,  (1.5*M,-2164,0),-15,(22,8), roll=1, nod=-9, **FOE),
    e(SCOOP,38,   (74,90),   (-92,-6),  98,  (1.5*M,-2164,0),-14,(24,12), roll=1, nod=-8, **FOE),
    # 42-47: the third. The hand closes into a fist and comes down with all of him.
    e(HAUL,11,    (100,122), (-78,4),   124, (1.5*M,-2164,0),-16,(48,50), nod=-8, **FOE),
    e(HAUL,14.5,  (112,146), (-72,8),   146, (1.5*M,-2164,0),-20,(52,60), nod=-10, **FOE),
    e(HAUL,19.6,  (-14,-24), (-92,-14), -22, (1.5*M,-2164,0),18,(32,22), **FOE),
    e(HAUL,22,    (-34,-46), (-98,-20), -44, (1.5*M,-2164,0),24,(30,18), nod=6, **FOE),
    e(HAUL,25,    (-36,-48), (-98,-20), -46, (1.5*M,-2164,0),24,(30,18), nod=6, **FOE),
    e(HAUL,28.5,  (-36,-48), (-96,-16), -44, (1.5*M,-2164,0),22,(30,20), nod=6, **FOE),
    # 48-52: he lets the chain go and sinks into a crouch.
    e(HAUL,33,    (-40,-36), (-80,0),   -16, (62,-2180,-8),16,(36,28), wx=2.0, wz=.8),
    e(HAUL,37,    (-70,-60), (-66,14),  34,  (44,-2236,-8),12,(42,36)),
    e(LEAP,22,    (-116,-120),(-62,10), 90,  (32,-2296,-4),14,(44,40)),
    e(over(LEAP),24.4,(-150,-164),(-60,0),140, (27,-2340,0),20,(44,38), nod=6),
    e(LEAP,26,    (-160,-184),(-52,0),  162, (26,-2370,2),18,(44,38), nod=4),
    # 53-60: the leap, and the hang at the top of it with both arms wide.
    *leaping([28.2,30.2,32.2,34.4,39.4,37.6,41.4,45], [
        ((-172,-196),(-6,30),  168, (28,-2420,4), 0,   (42,36), dict(nod=-6)),
        ((-190,-208),(30,56),  162, (34,-2500,6), -8,  (44,44), dict(nod=-10)),
        ((-202,-212),(40,60),  154, (42,-2590,7), -12, (48,56), dict(nod=-12)),
        ((-206,-210),(40,54),  148, (48,-2680,6), -14, (54,68), dict(nod=-10, ring=60)),
        ((-207,-207),(36,48),  145, (52,-2780,4), -14, (56,74), dict(nod=-4, ring=40)),
        ((-208,-206),(36,46),  144, (54,-2880,4), -14, (56,74), dict(nod=0, ring=40)),
        ((-212,-210),(48,64),  142, (54,-2960,5), -18, (52,60), dict(nod=0, ring=60)),
        ((-228,-232),(92,116), 134, (56,-3040,8), -26, (44,36), dict(nod=2)),
    ]),
    # 61-62: down with both arms crossing, on the deck at the second.
    e(LEAP,48.4,  (-352,-358),(4,-6),   0,   (50,-3252,0), 14,(40,36), ground='natural', nod=6),
    e(SLAM,39.6,  (-396,-404),(-60,-44),-46, (34,-3290,0), 18,(40,34), nod=14),
    # 63-73: he kneels, still, his arms crossed over the blade.
    e(SLAM,41,    (-402,-410),(-68,-40),-50, (26,-3310,0), 20,(40,32), nod=20),
    e(SLAM,42,    (-403,-411),(-70,-38),-51, (22,-3322,0), 21,(40,32), nod=24),
    e(SLAM,43,    (-403,-411),(-70,-38),-51, (20,-3328,0), 21,(40,32), nod=27, hold=9),
    # 74-83: the chain wound in, and up into his stance.
    e(SLAM,49,    (-402,-408),(-66,-30),-48, (22,-3340,2), 19,(41,34), nod=22),
    e(SLAM,51.4,  (-406,-396),(-50,0),  -38, (28,-3400,4), 15,(42,36), nod=14),
    e(SLAM,54,    (-420,-376),(-28,34), -16, (34,-3540,6), 10,(44,38), nod=8, ring=70),
    e(SLAM,57,    (-440,-354),(-16,56), 12,  (36,-3720,6), 5, (46,40), nod=3, ring=60),
    e(SLAM,60.5,  (-466,-326),(-12,60), 54,  (34,-3900,6), 0, (48,42), ring=60),
    e(SLAM,65,    (-490,-306),(-22,44), 82,  (30,-4080,4), -2,(50,43), ring=70),
    e(SLAM,70,    (-506,-296),(-40,16), 92,  (24,-4240,2), 0, (50,43)),
    e(SLAM,75,    (-516,-291),(-52,-4), 97,  (20,-4380,0), 2, (50,43)),
    e(SLAM,82,    (-522,-288),(-57,-12),98,  (19,-4412,0), 2, (50,43)),
    e(SLAM,90,    (-526,-286),(-58,-14),100, (19,-4410,0), 2, (50,43)),
    kind='slash', strikes=[22,32,38,44,61], cancel=83, settle=True, calm=1)

# ---- Two of his string drawn again with the whole body in them. Exposures, strikes and cancels are the old clips', so played_kage.json holds for them,
# and the finisher (kage_yamigama.py) keeps the old ones it is cut from.
# Iron Whip Lash: bent right back over his heel, the sickle put out ahead against it, and all of him thrown after the chain.
LASH = rows(
    e(HURL,6,   (-150,74), (-44,14),  98, (21,-110,2), 0,   (48,40), whip=1),
    e(HURL,17,  (-112,62), (12,74),   84, (24,-172,5), -8,  (44,26), whip=1),
    e(HURL,24,  (-74,44),  (72,120),  64, (29,-234,8), -16, (38,10), whip=1),
    e(HURL,28,  (-46,30),  (104,146), 50, (36,-276,9), -22, (34,0),  whip=1),
    e(HURL,31,  (-38,24),  (114,152), 44, (44,-306,8), -25, (32,-6), whip=1),
    e(HURL,38,  (-142,-156),(10,14),-158, (1.32*M,-349,0), 4, (64,74), whip=1, aims=AHEAD),
    e(HURL,41,  (-150,-166),(6,8),  -168, (1.34*M,-352,0), 10, (66,78), whip=1, aims=AHEAD),
    e(HURL,43.5,(-154,-178),(-10,-2),-180,(68,-367,-3), 12, (62,68), whip=1, aims={'LeftShoulder':(0,.5)}),
    e(HURL,49,  (-160,-206),(-46,8),-204, (46,-386,-10),8,  (56,56), whip=1),
    e(HURL,56,  (-165,-242),(-78,14),-232,(27,-426,-7), 4,  (52,48), whip=1),
    e(HURL,65,  (-166,-272),(-68,-2),-252,(20,-462,2),  2,  (50,44), whip=1),
    e(HURL,76,  (-166,-286),(-58,-14),-260,(19,-450,0), 2,  (50,43), whip=1),
    kind='thrust', strikes=[5], cancel=8, settle=True, calm=1)

# Cyclone Chain Arc: the chain goes round flat over his head while he winds round and rears up under it, and the whole of it comes down over the front.
CYCLONE = rows(
    e(SLAM,4,   (-164,78), (-40,20),  102, (22,-110,2), 0,   (50,42), ring=80, whip=1),
    e(SLAM,9,   (-160,100),(12,64),   116, (30,-180,5), 2,   (50,44), ring=50, whip=1),
    e(SLAM,12.5,(-156,134),(58,86),   138, (38,-292,6), 2,   (46,36), ring=26, whip=1),
    e(SLAM,16,  (-152,166),(80,98),   158, (44,-420,6), 0,   (42,28), ring=17, whip=1),
    e(SLAM,20,  (-150,184),(86,84),   170, (47,-548,6), -4,  (42,30), ring=15, whip=1),
    e(SLAM,23.5,(-150,192),(82,98),   176, (49,-674,6), -8,  (46,40), ring=15, whip=1),
    e(SLAM,26.5,(-136,208),(88,86),   190, (50,-796,6), -12, (46,42), ring=16, whip=1),
    e(SLAM,29.5,(-96,262), (106,124), 250, (51,-896,6), -20, (40,24), ring=34, whip=1),
    e(SLAM,32.5,(-46,328), (120,152), 330, (54,-950,8), -28, (32,2),  ring=74, whip=1),
    e(SLAM,36.4,(-140,206),(16,24),   200, (1.5*M,-1060,3), 4, (64,74), whip=1, aims=AHEAD),
    e(SLAM,38.2,(-154,198),(-16,-18), 194, (1.6*M,-1094,0),18,(66,78), whip=1, aims=AHEAD),
    e(SLAM,39.2,(-158,190),(-32,-28), 186, (66,-1106,-4), 22,  (62,68), whip=1),
    e(SLAM,44,  (-160,176),(-58,-6),  172, (44,-1126,-10),18,  (56,54), whip=1),
    e(SLAM,53,  (-164,138),(-84,16),  146, (28,-1152,-7), 10,  (52,46), whip=1),
    e(SLAM,62,  (-166,100),(-70,-2),  116, (20,-1180,3),  4,   (50,44), whip=1),
    e(SLAM,75,  (-166,76), (-58,-14), 101, (19,-1170,0),  2,   (50,43), whip=1),
    kind='slash', strikes=[9], cancel=13, settle=True, calm=1)

CLIPS = {'chain.lasso': LASSO, 'chain.tether': TETHER, 'chain.shadowReap': SHADOW, 'ReaperRequiem': REQUIEM, 'chain.lash': LASH, 'chain.cyclone': CYCLONE}

for _name,_count in (('chain.lasso',14),('chain.tether',22),('chain.shadowReap',21),('ReaperRequiem',84),('chain.lash',12),('chain.cyclone',16)):
    assert len(CLIPS[_name]['frames'])==_count, (_name,len(CLIPS[_name]['frames']),'exposures, and docs/legendary-arts.md has',_count)
