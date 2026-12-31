"""Soma, the Silent Blademaster, fifth and last sub-boss of Act III: Takashi's last student, on the last stair. Slim, bareheaded, in plain old gold cloth, with an odachi
nearly as long as he is tall on his back, and a short sword in his belt that is tied shut until his second phase.

His models, his costume code and the clip fields of the two swords and the scabbard (saya, tied, slide, hands, left, right, spin, air, wind) are in soma_parts.py: its first
lines explain them. The cloth is drawn by soma_cloth.py. This file holds his proportions, his paints and his two stances. His other clips come from the modules named in
TABLES: a table later in the list wins. The moves are in docs/act3-sprite-moves/soma.md.
"""
import importlib
from pathlib import Path
from characters import breath
from stance import KAGE
from characters.soma_timing import TIMING

TABLES = ('soma_states', 'soma_one', 'soma_two', 'soma_attacks')

BODY = 1.24                             # his body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton (raikon.py works it out)
STREET = METRE/BODY                     # 39.7: mm of his to a metre of the street
BUTT, GUARD, TIP = -17.5, 4.6, 62.      # the odachi behind and ahead of his right hand, mm: 2.0 m of the street, 1.45 of it blade
SHORT_BUTT, SHORT_GUARD, SHORT_TIP = -5.2, 3.4, 28.     # the short sword: .84 m
PLEATS = (.03,.10,.195,.265,.335,.50,.70,.79,.875,.95)   # where the pleats of the hakama are pressed, across the drawing of one leg (soma_cloth.py): the folds of the cloth lie on the same lines

# Old gold is his cloth. Lemon is his collar and the one cord he owns: it carries the scabbard, and then it ties back his sleeves. All else is soot, walnut and steel.
PAINT = dict(
    seam=(9,7,5), white=(255,255,255), face=(17,13,14), skin=(27,21,21),
    kosode=(184,144,42), hakama=(181,141,41), plain=(182,142,41), lining=(92,66,20), lemon=(234,212,106),
    soot=(44,36,34), wrap=(50,40,36), wrapworn=(112,88,58), ray=(222,204,150), iron=(66,62,64), brass=(196,152,62), lacquer=(40,31,30), core=(170,134,84),
    steel=(204,210,213), hone=(251,252,251), spine=(118,124,132),
    hair=(66,48,37), sole=(26,21,21), glove=(27,21,22), glovelit=(66,53,50), wood=(206,178,118), umber=(50,40,36))
# Each paint in four tones: the deepest shade, the shade, (the paint itself,) and the light. Hard edges between them, as in a drawing.
TONES = dict(
    face=((8,6,8),(11,9,10),(58,47,46)), skin=((8,6,8),(17,13,14),(58,46,44)), glove=((8,6,8),(16,12,13),(54,43,41)), glovelit=((8,6,8),(30,24,24),(84,68,62)),
    plain=((96,70,18),(128,96,26),(210,172,68)), lining=((44,31,11),(66,47,16),(122,90,32)), lemon=((150,122,40),(198,170,70),(252,238,164)),
    soot=((18,14,14),(30,24,23),(82,68,62)), wrap=((20,15,14),(34,27,25),(92,76,66)), wrapworn=((52,38,26),(80,61,40),(158,130,90)), ray=((132,112,66),(180,160,106),(250,240,204)),
    iron=((24,22,25),(42,39,42),(136,132,134)), brass=((98,68,24),(150,112,42),(244,212,124)), lacquer=((15,11,12),(27,21,21),(98,80,72)), core=((94,68,38),(132,100,58),(206,172,116)),
    steel=((104,110,120),(150,157,164),(236,240,241)), spine=((58,62,70),(86,91,100),(160,166,172)),
    hair=((26,18,15),(44,31,25),(128,98,70)), sole=((8,7,8),(16,13,14),(52,44,43)), wood=((116,92,52),(162,134,82),(236,214,164)), umber=((20,15,14),(34,27,25),(92,76,66)))

IDLE = 'Pro Melee Axe Pack/standing idle'
MAGIC = 'Pro Magic Pack/Standing '
AXE = 'Pro Melee Axe Pack/standing '
GREAT = 'Great Sword Pack/great sword '
DRAW1, DRAW2 = 'Great Sword Pack/draw a great sword 1', 'Great Sword Pack/draw a great sword 2'
SAYA = 252.                             # the way the odachi lies in its scabbard on his back, as blade counts it: down and behind. A draw starts there and goes over his head


def arms(right, left, weight=.96):
    """Upper arm and forearm of each side, degrees up from forward."""
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


# One Cut: he stands as one waits on a stair. Feet together, both hands empty, the long scabbard straight down his back. One line, and one line beside it.
ONE = dict(stand=dict(front=3.5,back=3.5,reach=.997,flat=True), bend=dict(Spine=-8,Neck=-1), point=arms((-97,-90),(-86,-72)), left='loose', right='loose', wind=.05)
# Two Breaths: everything that was shut is open. A long low stance, the short sword ahead of him, the odachi up behind his head. The scabbard is gone.
TWO = dict(blade=140., off_blade=12., weapon_yaw=0, off_yaw=0, stand=dict(front=28,back=25,reach=.93,flat=True), bend=dict(Spine=4), point=arms((122,100),(-34,2)),
           stance_yaw=36, chest_yaw=22, wind=.5)


def standing(pose, **more):
    swords = {name:[pose[name]]*32 for name in ('blade','off_blade') if name in pose}
    return dict(source=IDLE, frames=breath(1,28), loop=True, pendulum=True, calm=.2, fps=12, cancel=0, **{**pose,**swords}, **more)


CLIPS = {
    'Idle': standing(ONE),
    'Idle@two': standing(TWO, stance='two'),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)


def settled(clip):
    """A held pose has one value of each field, the one it ends on, as Shizune's: the renderer reads them by the source frame. And in One Cut the short sword stays where it is."""
    last = {f:i for i,f in enumerate(clip['frames'])}
    one = lambda v: [v[last[f]] for f in clip['frames']] if isinstance(v,list) and len(v)==len(clip['frames']) else v
    out = {k:v if k in ('frames','blade','off_blade','source','strikes','ground','limbs') else one(v) for k,v in clip.items()}
    for name in ('bend','stand'):
        if clip.get(name):
            out[name] = {k:one(v) for k,v in clip[name].items()}
    if clip.get('point'):
        out['point'] = {k:tuple(one(v) for v in pair) for k,pair in clip['point'].items()}
    if clip.get('stand'):
        # The left foot is always the front one. The renderer takes whichever is ahead in the take, and the draw and the cuts do not agree: his legs would change places in between.
        out['point'] = {'LeftUpLeg':(-70,1.),'RightUpLeg':(-110,1.),'LeftLeg':(-80,1.),'RightLeg':(-100,1.),**out.get('point',{})}
    if clip.get('stance')!='two':
        out.setdefault('off_carry','back')
    return out


CLIPS = {key:settled(clip) for key,clip in CLIPS.items()}
CHARACTER = dict(
    id='Soma',
    size=1.07*BODY,     # against Kage, who is 1.07
    canvas=1.9,         # the odachi
    rate=45,
    anchors=True,
    stance={**KAGE,'Idle@two':(36,22,1),'Block@two':(62,52,7)},     # One Cut turns to us as everybody does. Two Breaths is a long line, so he stands more in profile
    game='soma',
    sub_boss=True,
    out='soma-render',
    dest='Roster/Soma',
    manifest='soma_anims.json',
    clips=CLIPS,
    played=TIMING,      # his moves and their live frames, measured from the game's code (soma_timing.py)
    dress=('characters.soma_parts','SomaCostume'),
    weapon=dict(model='odachi', hilt=(GUARD,0), tip=(TIP,5.4), hold=(-12.5,-6.5), sling=dict(at=(0,0,0),along=(0,0,-1))),
    offhand=dict(model='kodachi', hilt=(SHORT_GUARD,0), tip=(SHORT_TIP,1.3), sling=dict(at=(0,0,0),along=(0,1,0))),
    portrait=(.075,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-.4,-.3)),
    limbs=dict(boot='waraji', thigh=4.9, shin=4.),
    pads=dict(Hips=7.5, Spine1=6.5, Spine2=7, Head=8.5, HeadTop_End=5, RightLeg=4.5, LeftLeg=4.5),
    lying=dict(Spine1=7, Spine2=8, Head=10),
)
