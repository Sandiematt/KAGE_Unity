"""Takashi, the Master's Flow, the boss of Act III: a wide kasa with gold ribs, white hair, moustache and goatee on a face that is all shadow, a plum cloak lined with
crimson, and the ring-guard sword. His moves are in takashi_contract.py, and their clips in the modules of TABLES: a table later in the list wins.

Four stances, one for each way he is seen in the fight:
  Idle             phase I, its start: the sword in its scabbard at his left hip, both hands free
  Idle@drawn       phase I, from its middle: the ring-guard sword in his right hand, the scabbard empty
  Idle@susanoo     phase II: he stands inside the Susanoo (takashi_susanoo_parts.py), which holds the wave blade. His own sword is put away
  Idle@domain      phase III: his own body again, with plates of light on his shoulders, a clasp that burns, and the same sword on fire

His models and his costume are in takashi_parts.py, which puts together one module for each part of him: takashi_head.py (kasa, hair, face, ribbons), takashi_cloak.py (cloak,
capelet, clasp, the plates of phase III), takashi_robe.py (kosode, sleeves, obi, hakama, shins, sandals) and takashi_weapons.py (the three swords and the scabbard). What is
printed on his cloth is drawn by takashi_cloth.py. This file holds his proportions, his paints and his stances.

His height is the owner's (2027-01-01): nine tenths of Raikon's, from the deck to the tip of the hat. Raikon's stance is 307.7 px tall in a cell of 384, so his is 277.
"""
import importlib
import os
from pathlib import Path
from characters import breath
from stance import KAGE
from characters.takashi_timing import TIMING

TABLES = ('takashi_states', 'takashi_martial', 'takashi_sword', 'takashi_susanoo', 'takashi_domain')
# KAGE_TABLES=takashi_states,takashi_martial draws with those alone, while somebody else is in the middle of his.
TABLES = tuple(n for n in TABLES if n in os.environ.get('KAGE_TABLES',','.join(TABLES)).split(','))

BODY = 1.24                             # his body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton (raikon.py works it out)
RAIKON = 307.7                          # px from the deck to the top of Raikon's stance, in a cell of 384
TALL = .9*RAIKON                        # his own: 276.9
MM = 172/(1.07*BODY)/384                # mm of his model to a pixel of such a cell: .3376. He is 93.5 mm tall, hat and all

# The ring-guard sword, along +X from the middle of his right hand, the edge below, mm. On the owner's sheet the sword is 1945 px long and .985 of his height: 92 mm.
SHEET = 92/1945                         # mm to a pixel of the owner's sword sheets (2000 x 667), for the first sword and the burning one
BUTT, COLLAR, RING, RING_R, TIP = -8.5, 10.5, 18.3, 7.2, (83.5,7.4)
SAYA = 205.                             # the way the sword lies in its scabbard at his left hip, as blade counts it: back and a little down

# Sampled from the owner's sheets. Plum is the cloth of his kosode, hakama and obi, cloak the redder plum of the cloak and the capelet.
PAINT = dict(
    seam=(8,5,7), white=(255,255,255), face=(17,13,16), skin=(20,15,19), eye=(245,184,46),
    plum=(46,30,38), plumline=(30,18,25), cloak=(64,26,45), lining=(110,23,42), ribbon=(200,42,50),
    gold=(228,174,78), goldflat=(228,174,78), strap=(168,112,74), sock=(34,24,30), sole=(30,21,25),
    hair=(230,219,211), glove=(26,20,24), glovelit=(66,52,60),
    lacquer=(40,20,34), wrap=(28,21,26), steel=(44,32,42), hone=(238,234,230), ivory=(238,228,212), wine=(122,24,62), scarlet=(214,52,36),
    void=(5,3,5), molten=(255,206,70), blaze=(255,166,38), ember=(226,96,22), whitehot=(255,246,190))
# Each paint in four tones: the deepest shade, the shade, (the paint itself,) and the light. Hard edges between them, as in a drawing.
TONES = dict(
    face=((7,5,7),(11,8,10),(56,44,52)), skin=((8,6,8),(13,10,12),(60,46,56)), glove=((8,6,8),(15,11,14),(58,45,54)), glovelit=((8,6,8),(30,23,28),(92,74,84)),
    plum=((16,9,13),(29,18,24),(78,54,64)), plumline=((9,5,8),(18,10,15),(50,33,42)), cloak=((24,9,17),(40,15,28),(104,44,72)), lining=((48,8,18),(76,14,28),(150,38,60)),
    ribbon=((66,12,26),(106,18,36),(236,94,80)), gold=((104,66,22),(166,112,40),(255,240,184)), strap=((74,44,28),(118,74,48),(216,164,116)),
    sock=((11,7,10),(21,14,18),(70,52,62)), sole=((9,6,8),(18,12,15),(64,47,55)), hair=((130,116,125),(184,170,175),(247,238,230)),
    lacquer=((13,5,11),(25,11,21),(120,74,104)), wrap=((9,6,8),(17,12,15),(82,64,74)), steel=((15,9,14),(28,19,26),(98,78,94)), hone=((176,170,172),(208,202,202),(255,255,253)),
    ivory=((168,146,132),(208,192,176),(255,252,244)), wine=((52,8,28),(86,14,44),(172,50,96)), scarlet=((112,18,14),(164,32,24),(246,104,74)))
UNLIT = ('white','eye','goldflat','void','molten','blaze','ember','whitehot')     # one flat tone each, whichever way they face: what gives light itself

IDLE = 'Pro Melee Axe Pack/standing idle'


def arms(right, left, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward."""
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


# The owner's picture: feet far apart, the trunk upright, the weight between them. Front and back in mm from the hips.
FEET = dict(front=24,back=27,reach=.985,flat=True,splay=(24,70))
TOES = (108,10)         # the near foot, behind him, points at us
SHEATHED = dict(stand=FEET, bend=dict(Spine=-7), point=arms((-118,-58),(-80,-46)), right='fist', left='open', wind=.35)
DRAWN = dict(blade=15., weapon_yaw=0, stand=FEET, bend=dict(Spine=-7), point=arms((-176,-46),(-66,-65)), hands='right', left='fist', wind=.45, stance='drawn')
SUSANOO = dict(stand=FEET, bend=dict(Spine=-9), point=arms((-120,20),(-66,-14)), right='fist', left='open', wind=.7, stance='susanoo')
DOMAIN = dict(DRAWN,stance='domain',wind=.6)


def standing(pose, **more):
    sword = {'blade':[pose['blade']]*32} if 'blade' in pose else {}
    return dict(source=IDLE, toes=TOES, frames=breath(1,28), loop=True, pendulum=True, calm=.2, fps=12, cancel=0, **{**pose,**sword}, **more)


CLIPS = {'Idle': standing(SHEATHED), 'Idle@drawn': standing(DRAWN), 'Idle@susanoo': standing(SUSANOO), 'Idle@domain': standing(DOMAIN)}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)

CHARACTER = dict(
    id='Takashi',
    size=1.07*BODY,     # against Kage, who is 1.07
    canvas=1.9,         # the sword ahead of him and the cloak behind
    rate=45,
    anchors=True,
    stance=KAGE,
    game='takashi',
    sub_boss=True,
    played=TIMING,
    out='takashi-render',
    dest='Roster/Takashi',
    manifest='takashi_anims.json',
    clips=CLIPS,
    dress=('characters.takashi_parts','TakashiCostume'),
    weapon=dict(model='sword', hilt=(COLLAR,0), tip=TIP, hold=(-5.,-3.), sling=dict(at=(0,0,0),along=(0,0,-1))),
    portrait=(.075,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.4,-.3)),
    limbs=dict(boot='waraji', thigh=5.2, shin=3.7),
    pads=dict(Hips=8, Spine1=7, Spine2=8, Head=8.5, HeadTop_End=5, RightLeg=4.5, LeftLeg=4.5),
    lying=dict(Hips=8.5, Spine1=8.5, Spine2=10.5, Head=14, HeadTop_End=10),
)
