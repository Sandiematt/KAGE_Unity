"""Moro, the Conduit Warden, third sub-boss of Act III: the keeper of the pipes that feed the Echo System under the Fortress, and half pipe himself.

His models, his costume code and the clip fields of the lashes and the hank on his back (lash, off_lash, wound, lit, hands ...) are in moro_parts.py: its first
lines explain them. This file holds his proportions, his paints and his two stances. His other clips come from the modules named in TABLES: a later one wins.
"""
import importlib
from pathlib import Path
from characters import breath
from characters.moro_timing import TIMING
from stance import KAGE

TABLES = ('moro_states', 'moro_arts', 'moro_line', 'moro_circuit')

BODY = 1.44                             # his body scale in the game
METRE = 172/(5.12*1.9/2.98*1.07)        # 49.24: a metre of the game's skeleton (raikon.py works it out)
STREET = METRE/BODY                     # 34.2: mm of his to a metre of the street

# Amber #D98E1F is his cloth and sulphur #E3C229 his cable. Everything hard on him is black lacquer, bronze gone brown, or copper. The one cool colour is the glaze
# of his insulators, and of the current itself: nothing else in the act is green, so a line that is live is seen on a yellow deck.
PAINT = dict(
    seam=(6,4,4), white=(255,255,255), face=(24,20,20), skin=(42,34,32),
    cloth=(217,142,31), lining=(74,38,18), wrap=(44,34,32),
    cable=(227,194,41), twine=(40,30,26), rope=(120,78,40),
    lacquer=(40,31,33), lacquerlit=(66,50,50), bronze=(108,74,40), bronzelit=(172,124,64), copper=(172,92,52),
    glaze=(146,182,160), glazelit=(204,226,208), pane=(255,240,196), paneout=(255,255,255), panelive=(214,255,240),
    glove=(44,35,33), glovelit=(64,52,46), sole=(26,20,20))
# How deep and how bright each paint goes (RaikonCostume.brush).
DEPTH = dict(
    face=((8,5,5),(98,78,66)), skin=((8,5,5),(150,118,96)), glove=((6,4,4),(118,92,72)),
    cloth=((122,64,12),(250,196,92)), lining=((32,15,8),(128,76,38)), wrap=((14,10,10),(104,84,74)),
    cable=((122,80,12),(252,232,128)), twine=((12,8,8),(98,76,60)), rope=((58,34,16),(186,136,80)),
    lacquer=((10,7,8),(128,102,98)), lacquerlit=((20,14,15),(172,140,128)), bronze=((34,20,10),(218,166,96)), bronzelit=((86,54,24),(255,226,158)),
    copper=((74,32,18),(238,176,124)), glaze=((58,98,86),(226,246,232)), glazelit=((120,164,144),(255,255,255)), pane=((250,196,96),(255,255,236)), sole=((10,8,8),(60,48,46)))

IDLE = 'Bosses/Mutant Swiping'
STANCE = dict(front=21, back=22, reach=.955, flat=True)         # how he stands in Live Line
LOW = dict(front=31, back=27, reach=.945, flat=True)             # and in Short Circuit
# The lines at rest, metres of the street ahead of his hips and over the deck, from the fist to the copper.
SLACK = [(1.02,.26),(1.22,.06),(1.62,.05),(2.02,.10),(2.30,.42),(2.16,.80),(1.90,.88)]                  # it lies before him and lifts its head
ASLEEP = [(.86,1.12),(.92,.90),(.94,.70)]                                                                  # the end of the other, that he keeps in his small hand
REARED = [(1.36,.10),(1.72,.05),(2.16,.12),(2.44,.50),(2.26,.92),(1.96,.96)]
OVER = [(-.10,2.96),(-1.00,2.80),(-1.46,3.14),(-.92,3.62),(.30,3.62),(1.22,3.18),(1.58,2.54)]            # the other hangs over him like the sting of a scorpion


def aimed(right, left, weight=.94):
    return dict(RightArm=(right[0],weight),RightForeArm=(right[1],weight),LeftArm=(left[0],weight),LeftForeArm=(left[1],weight))


CLIPS = {
    # Live Line: bowed under the hank on his back, the great arm hanging before him, the line slack on the deck. The small hand feels the cable at his breast.
    'Idle': dict(source=IDLE, frames=breath(1,9), loop=True, pendulum=True, calm=.35, fps=12, cancel=0, stand=dict(STANCE), bend=dict(Spine=4,Spine1=6), point=aimed((-82,-50),(-46,44)),
                 lash=SLACK, off_lash=ASLEEP, stir=.6),
    # Short Circuit: the hank is off him and in his other hand. Low and long, the great fist on the deck, the second line standing over his back.
    'Idle@circuit': dict(source=IDLE, frames=breath(1,9), loop=True, pendulum=True, calm=.4, fps=12, cancel=0, stand=dict(LOW), bend=dict(Spine=10,Spine1=6), point=aimed((-34,-66),(74,98)),
                         stance='circuit', lash=REARED, off_lash=OVER, stir=1.),
}
for name in TABLES:
    if Path(__file__).with_name(name+'.py').exists():
        CLIPS.update(importlib.import_module('characters.'+name).CLIPS)
for clip in CLIPS.values():
    clip.setdefault('carry','hand')
    clip.setdefault('off_carry','hand')

CHARACTER = dict(
    id='Moro',
    size=1.07*BODY,     # against Kage, who is 1.07
    # In his second stance his breast is turned further to us than Kage's: it is what the coat hid.
    stance={**KAGE, 'Idle@circuit':(54,72,1)},
    canvas=2.1,         # the lines
    rate=45,
    anchors=True,       # points for effects in every drawing (README). guard is the mouth of the pipe on his great arm, scabbard the lamp
    game='moro',
    sub_boss=True,      # asks for a Kneel
    out='moro-render',
    dest='Roster/Moro',
    manifest='moro_anims.json',
    clips=CLIPS,
    played=TIMING,
    dress=('characters.moro_parts','MoroCostume'),
    weapon=dict(model='head_of_line', hilt=(0,0), tip=(4,0)),
    offhand=dict(model='head_of_line', hilt=(0,0), tip=(4,0)),
    portrait=(.095,-.004,.0),
    paint=PAINT,
    head=dict(face='face', offset=(0,-1.0,-1.4)),
    limbs=dict(boot='geta', thigh=8.0, shin=4.9, sleeve=5.4, forearm=4.6, hand='fist'),
    pads=dict(Hips=11, Spine1=12, Spine2=15, Head=9, HeadTop_End=5, RightLeg=8, LeftLeg=8, RightForeArm=9, LeftForeArm=6),
    lying=dict(Spine1=14, Spine2=18, Head=10),
)
