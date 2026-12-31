"""Shizune's signatures, The Correction, the knock of the haft, The Bow and The Last Examination, from takes of the Combat Library. Her other blows are in shizune_attacks.py."""
from characters.shizune import AXE, EXAM, GREAT, IDLE, LESSON, MAGIC
from characters.shizune_attacks import DOWN, HORIZONTAL, LOW, aimed, exam, lesson
from characters.shizune_states import KNEEL

HIGH = AXE+'melee attack 360 high'
RISE = AXE+'melee attack backhand'
LONG = GREAT+'slash (2)'
POWER = GREAT+'power up'
REST, OVER = LESSON['blade'], EXAM['blade']
ASKED = dict(blade=100, slide=-5)         # how she stands between two questions

CLIPS = {
    # The Whole Circle: she lets the haft run out to its foot, and draws one full turn round herself at the height of a head.
    'shizune.wholeCircle': dict(source=HIGH, breathe=True, frames=[9,12,15,17,17,17,20,26,30,32,35,41,47,55,65], blade=[93,60,18,0,0,0,0,0,1,0,-2,-26,-30,50,93], kind='spin', strikes=[8], cancel=12, canvas=2.3,
        head_yaw=[2,40,87,130,130,130,182,257,347,358,362,362,362,362,362], weapon_yaw=[0,70,150,190,190,190,214,256,345,366,420,440,520,660,720],
        slide=[-15,-4,8,16,18,18,18,18,18,18,12,2,-4,-12,-15], hands='right', left=['back']*2+['open']*10+['back']*3, wind=[.12,.12,.2,.2,.2,.2,.5,.9,1.0,.9,.6,.4,.2,.12,.12],
        point=aimed(15,RightArm={8:0,9:0},RightForeArm={8:2,9:2})),
    # The Correction. First the shut door: the point goes down before her, and what he throws runs off the haft.
    'shizune.correction': dict(source=AXE+'block idle', breathe=True, frames=[1,3,6,6,6,6,24], blade=[93,-40,-62,-64,-64,-64,93], kind='none', strikes=[1], cancel=5, settle=True,
        stand=dict(front=13,back=12,reach=.985,flat=True), slide=[-15,-8,-8,-8,-8,-8,-15], hands=['right','both','both','both','both','both','right'], left=['back']+['loose']*5+['back'],
        bend=dict(Spine=-8), stance_yaw=48, chest_yaw=44, weapon_yaw=0,
        point=dict(RightArm=([-64,30,40,40,40,40,-64],.96),RightForeArm=([24,54,58,58,58,58,24],.96),LeftArm=([-120,-30,-26,-26,-26,-26,-120],.96),LeftForeArm=([-150,10,14,14,14,14,-150],.96))),
    # Then the answer out of it: the blade comes up from the deck in one hand, and the other is back behind her before it is done.
    'shizune.correction.answer': dict(source=RISE, frames=[20,24,26,26,29,32,34,38,46,60,69], blade=[-64,-50,-28,-28,0,36,54,62,66,84,93], kind='slash', strikes=[4], cancel=8,
        slide=[-8,-2,2,2,14,10,6,4,0,-10,-15], hands=['both','both']+['right']*9, left=['loose']*2+['back']*9, stance_yaw=[48,40,30,28,14,6,4,10,20,34,50], chest_yaw=[44,36,20,16,-4,-14,-16,-6,12,28,43], head_yaw=2, bend=dict(Spine=[-8,2,4,4,2,-6,-12,-12,-10,-9,-9]),
        point=aimed(11,RightArm={4:-30,5:6},RightForeArm={4:-8,5:22}), weapon_yaw=0, wind=[.12,.2,.3,.3,.5,.7,.6,.4,.3,.2,.12]),
    # The knock: the haft a hand's breadth up, and its foot down on the deck. A string of his is known.
    'shizune.noted': dict(source=IDLE, frames=[1,4,7,9,12,16,20], blade=[93,93,93,92,92,93,93], kind='none', strikes=[3], cancel=5, settle=True, slide=[-15,-13,-12,-19,-19,-17,-15], hands='right', left='back',
        stand=dict(front=9,back=8,reach=[.992,.996,.997,.985,.985,.99,.992],flat=True), stance_yaw=50, chest_yaw=43, bend=dict(Spine=[-9,-11,-12,-6,-6,-8,-9]), nod=[0,-4,-5,6,7,3,0],
        point=dict(RightArm=([-64,-50,-46,-66,-66,-65,-64],.96),RightForeArm=([24,34,38,18,18,21,24],.96),LeftArm=(-120,.96),LeftForeArm=(-150,.96))),
    # The Unbroken Line: a level cut, a coil in which she only holds (the beat that breaks), the long lunge out of it, and a rising cut that ends it.
    'shizune.unbrokenLine': exam(LONG, [8,14,20,20,24,27,33,46,46,46,46,50,54,58,66,75,75,79,82,86,96,106],
        [-13,60,150,156,40,-2,-8,-4,-2,-2,-2,0,-1,2,20,-26,-28,20,60,76,30,-13], [4,2,0,0,4,6,2,2,4,6,6,10,11,9,5,2,2,10,9,5,3,4], [4,11,17],
        breathe=True, weapon_yaw=[0,0,0,0,0,0,80,178,178,178,178,30,4,-20,0,0,0,0,0,0,0,0], hands=['both']*7+['right']*7+['both']*8, head_yaw=2, wind=[.72,.6,.6,.6,.9,1.,.8,.6,.35,.35,.35,1.2,1.3,1.,.8,.7,.7,1.,1.,.9,.8,.72],
        point=aimed(22,RightArm={11:-8,12:-8},RightForeArm={11:0,12:0})),

    # The Bow. The haft lifted, its foot down on the deck. Feet together, and she bows to him, once. The cord, the coat, and the naginata over her head.
    'shizune.bow': dict(source=POWER, frames=[13,16,19,19,20,24,30,36,40,46,54,60,66,74,82,94], blade=[93,93,93,93,92,92,91,91,91,91,90,90,80,40,0,OVER], kind='none', strikes=[4], cancel=16, settle=True, stance='exam',
        open=[0,0,0,0,0,0,0,0,0,0,.1,.7,1,1,1,1], slide=[-15,-12,-10,-10,-18,-18,-16,-16,-16,-16,-15,-14,-10,-4,2,4], hands=['right']*13+['both']*3, left=['back','loose','loose','loose']+['loose']*6+['open']*3+['loose']*3,
        stand=dict(front=[9,7,6,6,6,6,6,6,6,6,7,10,14,20,24,25],back=[8,6,5,5,5,5,5,5,5,5,6,10,14,20,23,24],reach=[.992,.996,.998,.998,.988,.99,.99,.99,.99,.99,.996,.99,.98,.97,.96,.955],flat=True),
        stance_yaw=[50]*10+[46,40,38,38,38,38], chest_yaw=[43]*6+[40,37,37,40,40,30,26,22,20,20], bend=dict(Spine=[-9,-11,-12,-12,-6,-6,18,42,44,20,-10,-16,-14,-9,-7,-6],Neck=[-2,-3,-3,-3,2,2,4,6,6,2,-4,-6,-4,0,0,0]), nod=[0,-3,-4,-4,5,6,18,30,31,14,-4,-8,-4,0,0,0],
        wind=[.12,.12,.12,.12,.12,.12,.12,.12,.12,.12,.4,1.2,1.2,1.,.8,.72],
        point=dict(RightArm=([-64,-48,-42,-42,-66,-66,-60,-52,-52,-60,-58,-50,-30,30,90,124],.96),RightForeArm=([24,36,40,40,18,18,20,22,22,22,26,30,40,66,80,82],.96),
                   LeftArm=([-120,-104,-96,-96,-96,-96,-92,-84,-84,-80,-46,-150,-130,-40,20,44],.95),LeftForeArm=([-150,-60,-40,-40,-40,-40,-44,-50,-50,-20,96,-160,-120,0,34,40],.95))),

    # ================================================================ The Last Examination
    # The naginata stood on the deck, both hands on it, the coat rising round her.
    'shizune.lastExamination': dict(source=POWER, breathe=True, frames=[8,13,18,30,30,30,52,60], blade=[OVER,40,84,91,91,91,94,100], kind='none', strikes=[3], cancel=8, settle=False, stance='exam', slide=[4,-2,-10,-14,-15,-15,-10,-5], hands='both',
        stand=dict(front=[25,18,12,9,9,9,10,11],back=[24,17,11,8,8,8,9,10],reach=[.955,.97,.985,.992,.992,.992,.992,.992],flat=True), stance_yaw=40, chest_yaw=[20,24,30,34,34,34,32,30], bend=dict(Spine=[-6,-6,-8,-9,-9,-9,-10,-10]), nod=[0,2,6,10,10,8,0,0],
        wind=[.72,.6,.4,.3,.5,.8,.9,.8], point=dict(RightArm=([124,40,-30,-62,-62,-62,-50,-40],.96),RightForeArm=([82,60,34,24,24,24,30,36],.96),LeftArm=([44,10,-30,-40,-40,-40,-40,-40],.95),LeftForeArm=([40,40,56,66,66,66,60,56],.95))),
    # Three questions out of the same pose. Where the blade waits is the question: flat at her ear,
    'shizune.question.high': dict(source=HORIZONTAL, breathe=True, frames=[9,12,16,19,19,19,23,28,30,33,40,50,58], blade=[100,50,6,0,0,0,0,0,0,-3,-14,40,100], kind='slash', strikes=[7], cancel=10, settle=False, stance='exam', slide=[-5,-2,0,0,0,0,4,12,12,8,0,-3,-5],
        weapon_yaw=[0,80,168,180,180,180,150,8,-4,-22,-40,-10,0], hands=['both']*6+['right']*5+['both']*2, left='open', wind=[.8,.6,.4,.3,.3,.3,.7,1.2,1.2,.9,.7,.7,.8], point=aimed(13,RightArm={7:2,8:2},RightForeArm={7:0,8:0})),
    # behind her heel on the deck,
    'shizune.question.low': dict(source=LOW, breathe=True, frames=[8,11,13,13,13,13,16,32,34,34,42,50,60], blade=[100,30,-16,-21,-22,-22,-16,-20,-21,-20,-10,50,100], kind='low', strikes=[7], cancel=10, settle=False, stance='exam', slide=[-5,-2,0,0,0,0,6,19,19,14,2,-3,-5],
        weapon_yaw=[0,110,180,180,180,180,172,0,0,0,0,0,0], hands='right', left='open', wind=[.8,.6,.4,.3,.3,.3,.7,1.2,1.2,.9,.7,.7,.8]),
    # or upright at the full length of her arm.
    'shizune.question.fall': dict(source=DOWN, breathe=True, frames=[5,9,13,17,19,19,19,21,25,27,29,31,31,42,56], blade=[100,97,96,97,97,97,97,96,30,-8,-16,-16,-16,40,100], kind='slash', strikes=[8], cancel=12, settle=False, stance='exam', slide=[-5,0,4,6,6,6,6,6,4,4,4,4,4,-2,-5],
        hands='right', left='open', point=dict(RightArm=([-40,10,70,98,102,102,102,96,20,-30,-40,-42,-42,-46,-40],[.9,.8,.9,.95,.95,.95,.95,.9,.5,0,0,0,0,.6,.95]),RightForeArm=([36,64,84,86,86,86,86,84,24,-20,-20,-20,-20,20,36],[.9,.8,.9,.95,.95,.95,.95,.9,.5,0,0,0,0,.6,.95])),
        bend=dict(Spine=[-10,-10,-10,-10,-10,-10,-10,-10,0,6,8,8,8,-2,-10]), wind=[.8,.6,.4,.3,.3,.3,.3,.4,1.1,1.2,.9,.6,.5,.7,.8]),
    # He has been asked. She lowers the naginata and looks at him.
    'shizune.lastExamination.close': dict(source=IDLE, breathe=True, frames=[1,5,14,14,24], blade=[100,66,56,56,OVER], kind='none', strikes=[2], cancel=4, settle=True, stance='exam', slide=[-5,-8,-10,-10,4], hands=['both','right','right','right','both'], left='loose', wind=[.8,.5,.4,.4,.72],
        stand=dict(front=[11,10,9,9,25],back=[10,9,8,8,24],reach=[.992,.992,.992,.992,.955],flat=True), stance_yaw=42, chest_yaw=[30,32,34,34,20], bend=dict(Spine=[-10,-9,-9,-9,-6]),
        point=dict(RightArm=([-40,-66,-74,-74,124],.96),RightForeArm=([36,14,8,8,82],.96),LeftArm=([-40,-80,-94,-94,44],.95),LeftForeArm=([56,-40,-80,-80,40],.95))),
    # "That one I did not teach you."
    'shizune.passed': dict(KNEEL, breathe=True, frames=[1,8,14,17,17,17,17,12,3], kind='none', strikes=[4], cancel=9, settle=True, stance='exam', open=[1,.9,.75,.65,.6,.6,.6,.8,1], blade=[100,96,92,90,90,90,90,60,OVER], slide=[-5,-9,-11,-11,-10,-10,-10,-6,4],
        stance_yaw=[42,42,40,38,38,38,38,39,40], chest_yaw=[34,34,32,30,30,30,30,26,20], ground=['foot','foot','body','body','body','body','body','foot','foot'], nod=[0,6,14,22,25,25,24,8,0], bend=dict(Spine=[-9,-6,-3,0,1,1,1,-3,-6]), wind=[.8,.5,.3,.12,.12,.12,.12,.4,.72],
        point={bone:([*v[0],v[0][-1],v[0][-1],v[0][1],v[0][0]],[*v[1],v[1][-1],v[1][-1],v[1][1],v[1][0]] if isinstance(v[1],list) else v[1]) for bone,v in KNEEL['point'].items()}),
}
