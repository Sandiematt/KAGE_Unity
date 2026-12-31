"""Shizune's blows, from takes of the Combat Library re-aimed to the naginata. The signatures, The Correction, The Bow and the examination are in shizune_arts.py; the moves are those of
docs/act3-sprite-moves/shizune.md, and their hit points of shizune_reach.json."""
from characters.shizune import AXE, EXAM, GREAT, LESSON
from closeup import inside

STAB = 'Polearm/Bayonet Stab'
LOW, HORIZONTAL, DOWN = AXE+'melee attack 360 low', AXE+'melee attack horizontal', AXE+'melee attack downward'
KICK = AXE+'melee attack kick ver. 1'
REST, OVER = LESSON['blade'], EXAM['blade']
BESIDE, ABOVE = LESSON['slide'], EXAM['slide']
ONE = dict(hands='right', left='back')          # one hand on the haft, the other behind her: how she strikes in The Lesson


def lesson(source, frames, blade, slide, strikes, **more):
    n = len(frames)
    assert len(blade)==len(slide)==n, (source,n,len(blade),len(slide))
    return {**dict(source=source, frames=frames, blade=blade, slide=slide, strikes=strikes, cancel=n-3, kind='slash'), **ONE, **more}


def exam(source, frames, blade, slide, strikes, **more):
    return {**lesson(source,frames,blade,slide,strikes), **dict(stance='exam', hands='both', left='open', wind=.8), **more}


def aimed(n, **keys):
    """point for some exposures only: bone={exposure: degrees}. Between them it is eased, and the source has the arm where nothing is said."""
    out = {}
    for bone,table in keys.items():
        known = sorted(table)
        near = lambda k: min(known,key=lambda j:abs(j-k))
        out[bone] = [table.get(k,table[near(k)]) for k in range(n)], [.95 if k in table else 0. for k in range(n)]
    return out


CLIPS = {
    # ================================================================ The Lesson
    # The haft drops level at her hip, her fist goes back past the coat, and one long thrust runs out of it.
    'shizune.measure': lesson(STAB, [12,15,19,19,19,33,36,37,41,47,53,57], [93,44,5,2,2,-3,-3,-1,5,34,76,93], [-15,-13,-13,-14,-14,8,10,6,-1,-9,-13,-15], [5], kind='thrust', wind=[.12,.12,.12,.12,.12,.6,.7,.5,.3,.2,.12,.12]),
    # She turns her back, the blade scrapes round behind her, and it comes round at the ankles.
    'shizune.hem': lesson(LOW, [8,11,13,13,13,16,32,34,34,40,46,52,61], [93,30,-12,-16,-17,-13,-20,-22,-21,-12,24,66,93], [-15,-9,-2,-2,-2,2,10,10,8,-1,-9,-13,-15], [6], kind='low',
                          weapon_yaw=[0,110,180,180,180,172,0,0,0,0,0,0,0], wind=[.12,.3,.3,.2,.2,.4,.8,.8,.5,.3,.2,.12,.12]),
    # She looks up before she moves. A steep cut into the sky.
    'shizune.eyesUp': lesson(GREAT+'slash (2)', [66,69,72,72,74,79,82,84,88,92,97,104], [93,20,-16,-20,-20,34,62,74,80,84,90,93], [-15,-8,-6,-6,-6,0,2,2,0,-6,-12,-15], [5],
                             stance_yaw=[50,30,16,14,12,8,8,10,16,28,38,50], chest_yaw=[43,26,14,12,10,-4,-6,-2,8,20,30,43], head_yaw=2, wind=[.12,.1,.1,.1,.1,.7,.8,.6,.4,.2,.12,.12]),
    # Flat behind her shoulder at the height of her chin, and flat across at the height of a head.
    'shizune.ruledLine': lesson(HORIZONTAL, [9,12,16,19,19,23,28,30,33,39,48,57,65], [93,46,6,0,0,0,0,0,-2,-10,16,62,93], [-15,-8,0,0,0,0,2,2,0,-6,-11,-14,-15], [6], weapon_yaw=[0,80,168,180,180,150,8,-4,-22,-54,-34,-8,0],
                                 point=aimed(13,RightArm={6:2,7:2},RightForeArm={6:0,7:0}), wind=[.12,.2,.2,.2,.2,.5,.9,.9,.6,.4,.2,.12,.12]),
    # Straight up on one arm to its full length, held there, and down. The blade stays in the deck.
    'shizune.fallingLeaf': lesson(DOWN, [5,9,13,17,19,19,21,25,27,29,31,31,40,50,58], [93,93,94,96,97,97,97,30,-9,-17,-17,-17,-6,54,93], [-15,-8,2,6,6,6,6,2,0,0,0,0,-6,-13,-15], [7],
                                  point=dict(RightArm=([-64,-10,66,98,102,102,96,20,-30,-40,-42,-42,-50,-62,-64],[.9,.8,.9,.95,.95,.95,.9,.5,0,0,0,0,0,.6,.95]),RightForeArm=([24,60,84,86,86,86,84,24,-20,-20,-20,-20,0,20,24],[.9,.8,.9,.95,.95,.95,.9,.5,0,0,0,0,0,.6,.95])),
                                  bend=dict(Spine=[-9,-10,-10,-10,-10,-10,-10,0,6,8,8,8,2,-6,-9]), wind=[.12,.12,.12,.12,.12,.12,.12,.6,.8,.5,.3,.12,.12,.12,.12]),
    # Measure, and before the haft is home the same thrust again at his shins.
    'shizune.onceMore': lesson([(0,STAB,12),(3,STAB,15),(7,STAB,19),(12,STAB,19),(14,STAB,33),(17,STAB,37),(23,STAB,24),(28,STAB,20),(30,STAB,33),(33,STAB,37),(39,STAB,43),(54,STAB,57)], [0,3,7,12,12,14,17,23,28,28,30,33,36,44,54],
                               [93,44,5,2,2,-3,-3,-6,-12,-13,-22,-24,-22,24,93], [-15,-13,-13,-14,-14,8,8,-8,-12,-12,9,10,4,-9,-15], [5,10], kind='thrust', wind=[.12,.12,.12,.12,.12,.6,.5,.2,.2,.2,.7,.7,.4,.2,.12],
                               bend=dict(Spine=[-9,-6,0,0,0,0,0,6,12,12,18,19,16,2,-9])),
    # A step back, the coat shut before her like a page. The cut comes out from behind it.
    'shizune.turnThePage': lesson(GREAT+'slash (3)', [3,8,12,16,19,19,24,30,33,36,42,49,56], [93,50,18,4,2,2,1,1,-6,-12,24,70,93], [-15,-8,-2,0,0,0,2,10,10,5,-7,-13,-15], [7], weapon_yaw=[0,90,150,180,180,180,130,10,-4,-16,-8,0,0],
                                   stance_yaw=[50,30,10,-10,-16,-16,0,24,34,40,44,44,50], chest_yaw=[43,16,-6,-30,-36,-36,-12,30,44,50,46,40,43], head_yaw=2, wind=[.12,-.6,-.9,-.5,-.2,0,.2,.8,.8,.5,.3,.12,.12]),

    # ---- chest to chest
    # The sandal on his instep, and while he looks down the foot of the haft in his ribs.
    'shizune.footnote': inside([0,4,8,8,8,11,14,19,24,24,27,30,35,42,50], {
        0: dict(src=(AXE+'idle',1), blade=REST, slide=BESIDE, chest=43, hips=50, ra=-64, rf=24, la=-120, lf=-150, spine=-9),
        8: dict(src=(AXE+'melee attack kick ver. 2',19), rt=36, rs=-72, ra=-60, rf=30, blade=97, slide=-15, chest=40, hips=44, spine=-8, blow=('RightFoot',.6)),
        11: dict(src=(AXE+'melee attack kick ver. 2',19), rt=-46, rs=-70, sole=38, lt=-104, ls=-120, ra=-62, rf=28, blade=100, slide=-15, chest=34, hips=30, spine=4),
        14: dict(src=(AXE+'melee attack kick ver. 2',20), rt=-46, rs=-72, sole=40, lt=-104, ls=-122, ra=-62, rf=28, blade=101, slide=-15, chest=32, hips=28, spine=6),
        24: dict(src=(STAB,19), ra=-140, rf=-20, blade=162, slide=6, chest=52, hips=42, spine=-2, blow=('RightHand',.8)),
        27: dict(src=(STAB,34), ra=-26, rf=-4, blade=176, slide=16, chest=2, hips=22, spine=6),
        30: dict(src=(STAB,36), ra=-22, rf=0, blade=177, slide=16, chest=-2, hips=20, spine=7),
        40: dict(src=(STAB,48), ra=-70, rf=10, blade=130, slide=-4, chest=24, hips=36, spine=-4),
        50: dict(src=(AXE+'idle',1), ra=-64, rf=24, la=-120, lf=-150, blade=REST, slide=BESIDE, chest=43, hips=50, spine=-9)}, kind='kick', strikes=[5,10], cancel=12, **ONE),
    # The sleeve comes up between their faces and hides the hand. The back of it comes out of the cloth.
    'shizune.sleeve': inside([0,4,8,12,12,12,15,17,20,26,33,40], {
        0: dict(src=(AXE+'idle',1), blade=REST, slide=BESIDE, chest=43, hips=50, ra=-64, rf=24, la=-120, lf=-150, spine=-9),
        8: dict(src=(STAB,16), la=14, lf=84, ra=-70, rf=30, blade=98, slide=-15, chest=30, hips=40, spine=-8, blow=('LeftHand',.9)),
        12: dict(src=(STAB,19), la=24, lf=88, ra=-72, rf=30, blade=99, slide=-15, chest=30, hips=38, spine=-9),
        15: dict(src=(STAB,33), la=14, lf=10, ra=-80, rf=30, blade=100, slide=-15, chest=74, hips=44, spine=0),
        17: dict(src=(STAB,35), la=14, lf=8, ra=-80, rf=30, blade=100, slide=-15, chest=78, hips=46, spine=2),
        26: dict(src=(STAB,46), la=-30, lf=20, ra=-72, rf=26, blade=96, slide=-15, chest=60, hips=46, spine=-4),
        40: dict(src=(AXE+'idle',1), ra=-64, rf=24, la=-120, lf=-150, blade=REST, slide=BESIDE, chest=43, hips=50, spine=-9)}, kind='palm', strikes=[6], cancel=9, hands='right', left=['back','loose']+['open']*8+['loose','back']),
    # The haft upright in both hands, for the only time in this phase, and out.
    'shizune.yourDistance': dict(source=GREAT+'attack', frames=[1,4,8,11,11,14,17,19,23,29,37], blade=[REST,86,84,84,84,80,78,78,80,88,REST], slide=[-15,-13,-12,-12,-12,-10,-10,-10,-12,-14,-15], kind='palm', strikes=[5], cancel=8, limb=[('RightHand',.6),('LeftHand',.6)],
        hands=['right']+['both']*8+['right']*2, left=['back']+['loose']*8+['back']*2, point=dict(RightArm=([-64,-90,-112,-116,-116,-30,-14,-14,-40,-60,-64],.95),RightForeArm=([24,34,40,42,42,4,-4,-4,14,22,24],.95),
        LeftArm=([-120,-70,-96,-100,-100,-4,8,8,-40,-100,-120],[.95,.8,.9,.9,.9,.95,.95,.95,.8,.8,.95]),LeftForeArm=([-150,30,60,64,64,14,8,8,10,-110,-150],[.95,.8,.9,.9,.9,.95,.95,.95,.8,.8,.95])),
        bend=dict(Spine=[-9,-10,-12,-13,-13,4,9,9,2,-6,-9]), wind=[.12,.12,.12,.12,.12,.6,.7,.5,.3,.12,.12]),

    # ================================================================ The Examination
    # One slant from over the back shoulder. She stops. The other slant.
    'shizune.crossOut': exam([(0,GREAT+'slash',7),(5,GREAT+'slash',12),(9,GREAT+'slash',15),(12,GREAT+'slash',15),(15,GREAT+'slash',19),(18,GREAT+'slash',22),(26,AXE+'melee combo attack ver. 1',72),(34,AXE+'melee combo attack ver. 1',80),(44,AXE+'melee combo attack ver. 1',81),
                              (47,AXE+'melee combo attack ver. 1',87),(50,AXE+'melee combo attack ver. 1',89),(60,AXE+'melee combo attack ver. 1',96),(74,AXE+'melee combo attack ver. 1',106)],
                             [0,5,9,12,12,15,18,20,27,34,34,47,50,53,62,74], [-13,70,116,122,122,28,-10,-16,110,164,164,-3,-11,-12,-10,-13], [4,2,0,0,0,6,9,8,2,-2,-2,7,9,8,5,4], [5,11],
                             weapon_yaw=[0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0], head_yaw=2, wind=[.72,.6,.5,.5,.5,1.,1.,.8,.6,.35,.35,1.,1.,.9,.8,.72]),
    # Down on her back heel, and a reap that never leaves the deck.
    'shizune.underline': exam(GREAT+'slash (5)', [2,5,11,14,14,14,19,22,24,27,33,38,44], [-13,20,4,-7,-10,-10,-8,-14,-18,-19,-16,-12,-13], [4,2,0,-2,-2,-2,2,8,9,8,5,4,4], [7], kind='low',
                              weapon_yaw=[0,60,140,180,180,180,120,8,0,0,0,0,0], head_yaw=2, wind=[.72,.5,.5,.4,.4,.4,.7,1.,1.,.8,.6,.7,.72]),
    # A turn with the blade upright, and it meets him on the way down.
    'shizune.skyward': exam(GREAT+'slash (4)', [15,17,19,21,21,24,26,28,32,38,46,55], [-13,-28,-34,-36,-36,34,64,80,88,92,40,-13], [4,0,-4,-5,-5,2,3,3,2,2,3,4], [5], head_yaw=2,
                            stance_yaw=[38,30,24,20,18,14,14,16,22,28,34,38], chest_yaw=[20,18,16,14,12,0,-4,0,8,12,16,20], wind=[.72,.5,.4,.4,.4,1.,1.1,.9,.8,.7,.7,.72]),
    # She runs with it trailing. The point swings ahead of her, and the whole run is behind it.
    'shizune.openingQuestion': exam([(0,GREAT+'run (2)',1),(18,GREAT+'run (2)',19),(24,STAB,20),(27,STAB,31),(30,STAB,35),(33,STAB,38),(42,STAB,46),(54,STAB,57)], [0,4,8,12,16,20,24,24,27,30,33,42,54],
                                     [-13,120,186,188,188,150,4,1,-3,-3,-1,1,-13], [4,2,0,0,0,-4,-8,-9,9,11,9,5,4], [8], kind='thrust', hands=['both']+['right']*5+['both']*7, wind=[.72,.9,1.1,1.2,1.2,1.1,.8,.7,1.2,1.2,1.,.8,.72]),
    # Across at the head, back at the ribs, both arms up. She stops. Then it falls.
    'shizune.runningHand': exam(AXE+'melee combo attack ver. 2', [15,18,21,21,27,30,37,41,45,49,60,68,70,70,74,78,81,86,94,103,112],
                                 [-13,60,4,0,2,3,2,0,-2,-4,80,100,104,106,60,24,-10,-16,-17,-15,-13], [4,2,0,0,4,3,0,0,7,7,2,2,2,2,3,2,1,1,2,3,4], [4,8,15], head_yaw=2,
                                 weapon_yaw=[0,60,170,180,20,0,-150,-180,-20,0,0,0,0,0,0,0,0,0,0,0,0], hands=['both','both','both','both','both','both','right','right','both','both']+['both']*11,
                                 point=aimed(21,RightArm={11:104,12:106,13:106},RightForeArm={11:88,12:90,13:90},LeftArm={11:70,12:72,13:72},LeftForeArm={11:92,12:94,13:94}),
                                 wind=[.72,.6,.5,.5,1.,1.,.8,.7,1.,.9,.6,.35,.35,.35,.8,1.2,1.2,.9,.7,.7,.72]),
    # She turns on the way in, twice: one at the head, one at the feet.
    'shizune.twoLeaves': exam([(0,GREAT+'high spin attack',1),(7,GREAT+'high spin attack',9),(14,GREAT+'high spin attack',22),(17,GREAT+'high spin attack',29),(20,GREAT+'high spin attack',33),(28,LOW,12),(34,LOW,18),(38,LOW,28),(40,LOW,32),(43,LOW,34),(52,LOW,46),(64,LOW,60)],
                               [0,4,7,11,14,17,20,24,28,34,34,40,43,46,54,64], [-13,40,4,0,0,-3,-4,-6,-12,-17,-18,-21,-23,-22,-12,-13], [4,2,0,0,4,9,9,4,0,0,0,10,11,9,5,4], [5,11], kind='spin',
                               weapon_yaw=[0,40,110,180,250,352,366,450,520,540,540,712,720,724,722,720], hands=['both']*8+['right']*6+['both']*2, wind=[.72,.6,.6,.6,.9,1.1,1.,.8,.6,.5,.6,1.1,1.1,.8,.7,.72]),
    # The foot of the haft planted, up over it and over him, a turn in the air, and down on where he stood.
    'shizune.overTheClass': exam([(0,GREAT+'jump attack',6),(8,GREAT+'jump attack',13),(12,GREAT+'jump attack',17),(16,GREAT+'jump attack',22),(24,GREAT+'jump attack',27),(28,GREAT+'jump attack',30),(31,GREAT+'jump attack',33),(34,GREAT+'jump attack',36),(44,GREAT+'jump attack',42),(56,GREAT+'jump attack',52)],
                                  [0,5,10,12,16,20,24,28,31,34,38,46,56], [-13,60,102,100,70,96,114,118,34,-6,-17,-16,-13], [4,-10,-24,-24,-10,0,0,0,2,3,3,4,4], [8], ground=['foot','foot','foot','foot','body','body','body','foot','foot','foot','foot','foot','foot'],
                                  stance_yaw=[38,34,30,30,34,36,38,38,38,38,38,38,38], chest_yaw=[20,22,26,26,24,20,18,18,24,28,28,24,20], head_yaw=2, air=[0,0,0,0,1,1,1,0,0,0,0,0,0],
                                  point=aimed(13,RightArm={4:100,5:108,6:112,7:112},RightForeArm={4:84,5:88,6:90,7:90},LeftArm={4:60,5:64,6:66,7:66},LeftForeArm={4:78,5:82,6:84,7:84}), wind=[.72,.4,.3,.3,.9,1.1,1.1,.9,1.1,1.,.8,.7,.72]),
    # A deep crouch, the highest leap there is, and straight down with both arms.
    'shizune.fullStop': exam(AXE+'melee run jump attack', [17,21,25,25,25,30,34,38,43,47,51,54,57,64,64,76,90,104], [-13,40,72,74,74,96,110,112,108,102,30,-10,-19,-19,-19,-18,-16,-13], [4,0,-2,-2,-2,0,0,0,0,0,2,3,3,3,3,3,4,4], [10],
                              ground=['foot']*5+['body']*5+['foot']*8, air=[0]*5+[1]*5+[0]*8, head_yaw=2, stance_yaw=[38,36,34,34,34,34,34,34,34,34,34,34,34,34,34,36,38,38], chest_yaw=[20,22,24,24,24,20,18,18,18,20,26,28,28,28,28,26,22,20],
                              wind=[.72,.4,.3,.3,.3,.9,1.1,1.1,.9,1.,1.3,1.2,.9,.5,.4,.5,.7,.72]),
    # ---- chest to chest
    # The haft under his jaw, then the knee.
    'shizune.margin': inside([0,4,8,8,8,11,14,19,24,24,27,30,34,41,50], {
        0: dict(src=(AXE+'idle',1), blade=OVER, slide=ABOVE, chest=20, hips=38, ra=124, rf=82, la=44, lf=40, spine=-6),
        8: dict(src=(STAB,19), ra=-116, rf=16, la=-60, lf=60, blade=64, slide=-10, chest=34, hips=38, spine=-4, blow=('LeftHand',.8)),
        11: dict(src=(STAB,31), ra=-34, rf=30, la=4, lf=60, blade=80, slide=-10, chest=48, hips=40, spine=4),
        14: dict(src=(STAB,33), ra=-30, rf=34, la=8, lf=64, blade=82, slide=-10, chest=50, hips=42, spine=5),
        24: dict(src=(AXE+'melee attack kick ver. 2',16), ra=-60, rf=40, la=-10, lf=70, rt=-20, rs=-120, blade=94, slide=-10, chest=30, hips=34, spine=-6, blow=('RightLeg',0)),
        27: dict(src=(AXE+'melee attack kick ver. 2',19), ra=-66, rf=36, la=-20, lf=62, rt=18, rs=-104, blade=100, slide=-10, chest=24, hips=22, spine=-10),
        30: dict(src=(AXE+'melee attack kick ver. 2',20), ra=-68, rf=34, la=-24, lf=60, rt=24, rs=-100, blade=102, slide=-10, chest=22, hips=20, spine=-12),
        40: dict(src=(AXE+'melee attack kick ver. 2',38), ra=-10, rf=50, la=10, lf=50, blade=50, slide=-2, chest=22, hips=34, spine=-6),
        50: dict(src=(AXE+'idle',1), ra=124, rf=82, la=44, lf=40, blade=OVER, slide=ABOVE, chest=20, hips=38, spine=-6)}, kind='palm', strikes=[5,10], cancel=12, stance='exam', hands='both', wind=.6),
    # The elbow up beside her head, and straight down.
    'shizune.dogEar': inside([0,4,8,12,12,12,15,17,20,27,34,42], {
        0: dict(src=(AXE+'idle',1), blade=OVER, slide=ABOVE, chest=20, hips=38, ra=124, rf=82, la=44, lf=40, spine=-6),
        8: dict(src=(STAB,16), ra=150, rf=60, la=70, lf=164, blade=158, slide=0, chest=22, hips=36, spine=-10, blow=('LeftArm',1.)),
        12: dict(src=(STAB,18), ra=156, rf=56, la=84, lf=176, blade=162, slide=0, chest=18, hips=34, spine=-12),
        15: dict(src=(STAB,33), ra=150, rf=60, la=-4, lf=150, blade=166, slide=0, chest=62, hips=42, spine=10),
        17: dict(src=(STAB,35), ra=150, rf=62, la=-22, lf=140, blade=168, slide=0, chest=66, hips=44, spine=15),
        27: dict(src=(STAB,46), ra=140, rf=70, la=-10, lf=80, blade=120, slide=2, chest=44, hips=42, spine=2),
        42: dict(src=(AXE+'idle',1), ra=124, rf=82, la=44, lf=40, blade=OVER, slide=ABOVE, chest=20, hips=38, spine=-6)}, kind='palm', strikes=[6], cancel=9, stance='exam', hands=['both']+['right']*10+['both'], left='fist', wind=.6),
    # The knee to her belt, both hands on the haft, and a sole in his chest.
    'shizune.dismissed': dict(source=KICK, frames=[11,13,15,15,15,18,20,22,23,28,36,46], blade=[OVER,24,40,42,42,46,48,48,46,30,4,OVER], slide=[4,2,0,0,0,0,0,0,0,2,4,4], kind='kick', strikes=[5], cancel=9, limb='foot', stance='exam', hands='both', wind=[.72,.5,.4,.4,.4,.9,1.,.9,.7,.6,.7,.72],
        point=dict(RightArm=([124,40,10,8,8,6,6,6,10,40,100,124],.95),RightForeArm=([82,70,64,62,62,60,60,60,62,66,78,82],.95),LeftArm=([44,20,6,4,4,2,2,2,4,16,36,44],.95),LeftForeArm=([40,46,50,50,50,50,50,50,50,46,42,40],.95))),
}
