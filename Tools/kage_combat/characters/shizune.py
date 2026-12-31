"""Shizune, the First Disciple, second sub-boss of Act III: Takashi's first pupil, upright and exact, in a teacher's long straw gold coat, a naginata in her hands.

Her models, her costume code and the clip fields of the coat and the naginata (open, slide, hands, left, right, spin, air) are in shizune_parts.py: its first lines explain
them. The cloth of the coat is drawn by shizune_cloth.py. This file holds her proportions, her paints and her two stances. Her other
clips come from the modules named in TABLES: a table later in the list wins. The moves are in docs/act3-sprite-moves/shizune.md.
"""
import importlib
from pathlib import Path
from characters import breath
from stance import KAGE
from characters.shizune_timing import TIMING

TABLES = ('shizune_states', 'shizune_attacks', 'shizune_arts')

BODY = 1.27                             # her body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton (raikon.py works it out)
STREET = METRE/BODY                     # 38.8: mm of hers to a metre of the street
BUTT, TIP = -41., 77.                   # the naginata behind and ahead of her right hand at slide 0, mm: 3.0 m of the street
BLADE = 45.                             # where its blade begins

# Straw gold is her coat and nothing else. What lies under it is umber down to black, her hair is iron grey, and ivory is kept for the collar and the ferrules.
PAINT = dict(
    seam=(9,6,5), white=(255,255,255), face=(17,13,14), skin=(28,21,21),
    coat=(217,184,92), umber=(78,48,27), lining=(98,62,35), kosode=(52,36,31), hakama=(38,28,28),
    ivory=(236,226,202), gold=(214,166,70), lacquer=(66,34,24), steel=(206,212,214), hone=(250,251,250), spine=(120,126,134),
    hair=(142,140,146), sole=(26,21,22), glove=(27,21,22), glovelit=(66,53,50), wood=(228,205,154))
# Each paint in four tones: the deepest shade, the shade, (the paint itself,) and the light. Hard edges between them, as in a drawing.
TONES = dict(
    face=((8,6,8),(11,9,10),(56,45,45)), skin=((8,6,8),(17,13,14),(56,44,43)), glove=((8,6,8),(16,12,13),(52,41,40)), glovelit=((8,6,8),(30,24,24),(84,68,62)),
    umber=((34,20,13),(54,33,19),(118,77,45)), lining=((42,26,16),(68,42,25),(138,92,54)), kosode=((20,14,14),(35,24,22),(82,59,49)), hakama=((14,10,12),(26,19,20),(52,39,38)),
    ivory=((134,112,84),(190,172,138),(255,250,236)), gold=((112,72,26),(168,118,44),(250,220,138)), lacquer=((26,14,11),(44,23,17),(122,70,46)),
    steel=((104,110,120),(150,157,164),(236,240,241)), spine=((58,62,70),(86,91,100),(160,166,172)),
    hair=((56,54,62),(96,94,102),(204,202,206)), sole=((8,7,8),(16,13,14),(52,44,43)), wood=((130,102,62),(184,156,106),(248,232,190)))

IDLE = 'Pro Melee Axe Pack/standing idle'
MAGIC = 'Pro Magic Pack/Standing '
AXE = 'Pro Melee Axe Pack/standing '
GREAT = 'Great Sword Pack/great sword '


def arms(right, left, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward."""
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


# The Lesson: she stands as one stands before a class. Feet under her, back straight, the naginata upright in one hand, the other hand behind her back.
LESSON = dict(blade=93., slide=-15., hands='right', left='back', open=0., weapon_yaw=0, stand=dict(front=9,back=8,reach=.992,flat=True), bend=dict(Spine=-9,Neck=-2),
              point=arms((-64,24),(-120,-150)))
# The Examination: the coat is undone and streams behind her. The naginata lies over her head in both hands, its point on Kage's eyes.
EXAM = dict(blade=-13., slide=4., hands='both', open=1., wind=.72, weapon_yaw=0, stand=dict(front=25,back=24,reach=.955,flat=True), bend=dict(Spine=-6),
            point=arms((124,82),(44,40)), stance_yaw=38, chest_yaw=20)


def standing(pose, **more):
    return dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.2, fps=12, cancel=0, **{**pose,'blade':[pose['blade']]*32}, **more)


CLIPS = {
    'Idle': standing(LESSON),
    'Idle@exam': standing(EXAM, stance='exam'),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)



def held(clip):
    """A pose that is held has one value of each field, the one it ends on: the renderer reads them by the source frame, and a hold is one frame of it. The blade alone may creep."""
    last = {f:i for i,f in enumerate(clip['frames'])}
    one = lambda v: [v[last[f]] for f in clip['frames']] if isinstance(v,list) and len(v)==len(clip['frames']) else v
    out = {k:v if k in ('frames','blade','source','strikes','ground','limbs') else one(v) for k,v in clip.items()}
    for name in ('bend','stand'):
        if clip.get(name):
            out[name] = {k:one(v) for k,v in clip[name].items()}
    if clip.get('point'):
        out['point'] = {k:tuple(one(v) for v in pair) for k,pair in clip['point'].items()}
    return out


CLIPS = {key:held(clip) for key,clip in CLIPS.items()}
CHARACTER = dict(
    id='Shizune',
    size=1.07*BODY,     # against Kage, who is 1.07
    canvas=2.1,         # the naginata
    rate=45,
    anchors=True,
    stance={**KAGE,'Idle@exam':(38,20,1),'Block@exam':(65,55,7)},     # The Lesson turns to us as everybody does. The Examination is a long line, so she stands more in profile
    game='shizune',
    sub_boss=True,
    out='shizune-render',
    dest='Roster/Shizune',
    manifest='shizune_anims.json',
    clips=CLIPS,
    played=TIMING,      # her moves and their live frames, measured from the game's code (shizune_timing.py)
    dress=('characters.shizune_parts','ShizuneCostume'),
    weapon=dict(model='naginata', hilt=(BLADE,0), tip=(TIP,4.2), hold=(12,32)),
    portrait=(.075,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.4,-.3)),
    limbs=dict(boot='tabi', thigh=5.2, shin=4.6),
    pads=dict(Hips=8, Spine1=6.5, Spine2=7, Head=8.5, HeadTop_End=5, RightLeg=4.5, LeftLeg=4.5),
    lying=dict(Spine1=7, Spine2=8, Head=13.5),
)
