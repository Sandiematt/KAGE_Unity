"""Nagi, the Stilled Bell, fourth sub-boss of Act III: a blind bell monk, very still, in a saffron robe whose sleeves reach the deck, under a hood of straw, with a bronze
bell as big as a head on a cord. Its tongue was torn out when the Fortress took its vow of silence. Nagi is the calm when the wind drops.

The models, the costume code and the clip fields of the bell and the robe (cord, swing, loose, bow, holds, bare, hood, tuck, bound, left, right, wind, air) are in
nagi_parts.py: its first lines explain them. The cloth is drawn by nagi_cloth.py. This file holds the proportions, the paints and the two stances. The other clips come from
the modules named in TABLES: a table later in the list wins. The moves are in docs/act3-sprite-moves/nagi.md.
"""
import importlib
from pathlib import Path
from characters import breath
from characters.nagi_timing import TIMING
from stance import KAGE

TABLES = ('nagi_states', 'nagi_attacks', 'nagi_note', 'nagi_arts')

BODY = 1.30                             # body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton (raikon.py works it out)
STREET = METRE/BODY                     # 37.9 mm to a metre of the street
MOUTH = 21.5                            # from the loop the bell hangs by to its mouth, mm
SHORT, LONG = 7., 30.                   # the cord from the fist to that loop: in The Toll, and the sling of The Hush

# Saffron is the robe and nothing else. Its second colour is soot with the green of old bronze in it, and the bell's own green is found on nobody else in the act.
PAINT = dict(
    seam=(9,7,6), white=(255,255,255), face=(17,14,14), skin=(27,22,21),
    robe=(224,154,26), kesa=(38,46,42), soot=(38,46,42), lining=(118,58,20), under=(34,36,36),
    ivory=(230,219,192), straw=(172,130,72), strawlit=(204,164,100), strawdark=(116,80,42), cordage=(44,50,44),
    bronze=(82,86,62), verd=(82,138,118), worn=(196,140,66), hollow=(20,24,22), iron=(74,74,80), gold=(206,152,72),
    sole=(26,21,20), glove=(27,22,21), glovelit=(66,55,50), wood=(178,140,84))
# Each paint in four tones: the deepest shade, the shade, (the paint itself,) and the light. Hard edges between them, as in a drawing.
TONES = dict(
    face=((8,6,7),(11,9,10),(58,48,46)), skin=((8,6,7),(17,14,14),(56,46,43)), glove=((8,6,7),(16,13,13),(52,42,40)), glovelit=((8,6,7),(30,25,24),(84,70,62)),
    soot=((14,18,16),(25,31,28),(72,86,76)), lining=((58,26,10),(84,40,14),(156,84,34)), under=((12,13,14),(22,24,25),(64,68,66)),
    ivory=((136,116,86),(186,168,134),(252,246,230)), straw=((74,48,24),(126,90,46),(216,178,112)), strawlit=((110,76,40),(160,122,68),(238,206,142)), strawdark=((48,30,16),(80,54,28),(150,110,62)),
    cordage=((16,20,18),(28,34,30),(92,102,88)), bronze=((26,32,28),(50,56,44),(140,142,98)), verd=((32,66,58),(56,102,88),(150,200,176)), worn=((96,58,24),(148,98,42),(246,208,132)),
    hollow=((8,10,10),(13,16,15),(40,48,42)), iron=((24,24,28),(46,46,52),(142,142,148)), gold=((108,68,26),(160,110,44),(248,214,136)), sole=((8,7,7),(16,13,13),(52,44,42)), wood=((92,64,34),(136,102,58),(220,186,126)))

IDLE = 'Pro Melee Axe Pack/standing idle'
MAGIC = 'Pro Magic Pack/Standing '
AXE = 'Pro Melee Axe Pack/standing '
GREAT = 'Great Sword Pack/great sword '


def arms(right, left, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward."""
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


# The Toll: feet together under the robe, nothing moves. The bell hangs from the left hand, held out ahead, and the right palm waits a finger's breadth from the bronze.
TOLL = dict(holds='left', left='fist', right='open', stand=dict(front=5,back=5,reach=.994,flat=True), bend=dict(Spine=-6,Neck=2),
            point=arms((-75,-24),(-14,22)), stance_yaw=44, chest_yaw=34, wind='calm')
# The Hush: low and long, one ear ahead of everything. The left palm feels the air, and behind the right hip the bell hangs on its sling, bound, just off the deck.
HUSH = dict(holds='right', left='open', right='fist', stand=dict(front=30,back=26,reach=.90,flat=True), bend=dict(Spine=13,Neck=8),
            point=arms((-158,-172),(-12,14)), stance_yaw=40, chest_yaw=26, wind=.2)


def standing(pose, **more):
    return dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.12, fps=12, cancel=0, **pose, **more)


CLIPS = {
    'Idle': standing(TOLL),
    'Idle@hush': standing(HUSH, stance='hush'),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Nagi',
    size=1.07*BODY,     # against Kage, who is 1.07
    canvas=1.9,         # the sleeves and the bell. A clip that lets the bell out asks for more
    rate=45,
    anchors=True,
    game='nagi',
    sub_boss=True,
    played=TIMING,      # the moves and their live frames, measured from the game's code (nagi_timing.py)
    out='nagi-render',
    dest='Roster/Nagi',
    manifest='nagi_anims.json',
    clips=CLIPS,
    # Nagi's own turn toward the camera in the two stances. The other clips are held to Kage's
    stance={**KAGE,'Idle':(44,34,1),'Idle@hush':(40,26,1),'Walk':(30,32,3),'Walk@hush':(20,22,3),'Block':(47,40,7),'Block@hush':(66,56,7)},
    dress=('characters.nagi_parts','NagiCostume'),
    weapon=dict(model='bell', hilt=(0,0), tip=(MOUTH,0)),
    portrait=(.08,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.4,-.3)),
    limbs=dict(boot='sandal', thigh=5.2, shin=4.2),
    pads=dict(Hips=8, Spine1=6.5, Spine2=7, Head=8.5, HeadTop_End=5, RightLeg=4.5, LeftLeg=4.5),
    lying=dict(Spine1=8, Spine2=10, Head=10),
)
