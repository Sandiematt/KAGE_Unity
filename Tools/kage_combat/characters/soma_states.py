"""What Soma does between his blows, in both stances: he stands, walks, runs, steps back, guards, is hit, falls, gets up, and kneels.

His legs are drawn longer than those of the takes, so the steps that keep Kasane's soles on the deck (kasane_states.py) are worked out again here for his, as Shizune's are.
"""
from pathlib import Path

from characters.soma import AXE, GREAT, IDLE, MAGIC, SAYA, TWO
from falls import falls, impaled

UP, AHEAD = TWO['blade'], TWO['off_blade']


def gait():
    """Kasane's module once more, with other legs in it."""
    path = Path(__file__).with_name('kasane_states.py')
    text = path.read_text(encoding='utf8')
    for old, new in (('THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8','THIGH, SHIN, ANKLE = 20.18*1.17, 18.69*1.10, 5.8'),
                     ("FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']",'FRONT, BACK = 10, 9'),
                     ("IDLE['stand']['reach']",'.985')):
        assert old in text, 'kasane_states.py has changed: '+old
        text = text.replace(old,new)
    names = dict(__name__='characters.soma_gait',__file__=str(path))
    exec(compile(text,str(path),'exec'),names)
    return names


G = gait()
feet, strides, sway, STEPS, CYCLE = (G[n] for n in ('feet','strides','sway','STEPS','CYCLE'))


def arms(right, left, weight=.95):
    """Upper arm and forearm of each side: one pair, or one for each exposure."""
    out = {}
    for side, keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([key[i] for key in keys] if isinstance(keys,list) else keys[i], weight)
    return out


HANG, HIGH = ((-97,-90),(-86,-72)), ((122,100),(-34,2))         # his arms in One Cut, and in Two Breaths


def both(key, plain, two):
    """A clip in each of his stances."""
    n = len(plain['frames'])
    return {key:plain, key+'@two':{**{f:v for f,v in {**plain,**dict(blade=[UP]*n,off_blade=[AHEAD]*n,hands='right',carry=None,off_carry=None,right=None),**two}.items() if v is not None},'stance':'two'}}


CLIPS = {
    # He walks as he stands: his head at one height, his arms hanging, the long scabbard straight behind him. Only the hem moves.
    **both('Walk', dict(source=MAGIC+'Walk Forward', frames=STEPS, carry='back', loop=True, fps=12, cancel=0, period=CYCLE, wind=.05,
                        stance_yaw=3, chest_yaw=[18+b for b in sway(STEPS,3,2,1)], bend=dict(Spine=[-7+b for b in sway(STEPS,1.0,3)]),
                        point={**arms([(-97+b,-88+b) for b in sway(STEPS,5,2)],[(-88-b,-74-b) for b in sway(STEPS,5,2)]),**strides(STEPS)}),
           dict(blade=[UP+b for b in sway(STEPS,1.5,5)], off_blade=[AHEAD+b for b in sway(STEPS,2,3)], wind=.45, bend=dict(Spine=[-2+b for b in sway(STEPS,1.4,3)]), point={**arms(*HIGH),**strides(STEPS)})),
    # In One Cut a long low run with his right arm trailing. In Two Breaths the odachi trails and the short one leads.
    **both('Run', dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], carry='back', loop=True, cancel=0, period=22, wind=.5, bend=dict(Spine=6), point=arms((-138,-160),(-62,-20),.85)),
           dict(blade=[184,187,190,187,184,187,190], off_blade=[14,12,10,12,14,12,10], wind=.9, bend=dict(Spine=12), point=arms((-150,-172),(-40,6),.85))),
    # One gliding step back.
    **both('BackStep', dict(moves=['backflip'], source=IDLE, frames=[1,3,5,7,9,12,15,18], carry='back', cancel=6, enter=True, settle=True, wind=[.05,-.3,-.6,-.6,-.2,.05,.05,.05],
                            bend=dict(Spine=[-8,-2,5,3,-4,-10,-9,-8]), point={**arms(*HANG),**feet(**G['STEP'])}),
           dict(moves=[], wind=[.5,0,-.4,-.4,0,.3,.5,.5], bend=dict(Spine=[4,8,13,10,3,0,2,4]), point={**arms(*HIGH),**feet(**G['STEP'])})),
    # In One Cut the sheathed sword comes off his back and stands before him in both hands: no steel for a guard. In Two Breaths the blades cross.
    **both('Block', dict(source=IDLE, frames=[1,4,8,14], blade=[SAYA,100,82,80], carry=['back','hand','hand','hand'], sheath=[0,1,1,1], hands='both', cancel=0, enter=True, wind=.05,
                         stand=dict(front=[6,14,16,16],back=[6,14,15,15],reach=[.99,.975,.97,.97],flat=True), bend=dict(Spine=[-8,-4,-2,-2]), point=arms([(-60,60),(-40,40),(-46,28),(-46,28)],[(-70,30),(-60,30),(-66,24),(-66,24)])),
           dict(blade=[UP,86,60,58], off_blade=[AHEAD,96,116,118], stance_yaw=62, chest_yaw=58, stand=dict(front=25,back=23,reach=.94,flat=True), bend=dict(Spine=[4,0,-2,-2]), sheath=None, wind=.4,
                point=arms([HIGH[0],(20,70),(-42,32),(-46,30)],[HIGH[1],(-20,30),(-12,50),(-10,54)]))),
    **both('Parry', dict(source=IDLE, frames=[14,16,18,20,23,26], blade=[80,62,38,36,62,80], carry='hand', sheath=1, hands='both', cancel=3, stance_yaw=60, chest_yaw=[52,60,40,36,46,52], wind=.2,
                         stand=dict(front=17,back=16,reach=.968,flat=True), bend=dict(Spine=[-2,-6,6,7,2,-2]), point=arms([(-46,28),(-60,30),(-20,20),(-18,18),(-36,24),(-46,28)],[(-66,24),(-80,30),(-40,20),(-40,18),(-56,22),(-66,24)])),
           dict(blade=[58,76,104,108,78,58], off_blade=[118,90,30,24,80,118], sheath=None, stand=dict(front=25,back=23,reach=.94,flat=True), wind=.6,
                point=arms([(-46,30),(-30,50),(20,70),(26,74),(-10,50),(-46,30)],[(-10,54),(-16,44),(0,16),(4,12),(-6,36),(-10,54)]))),
    # His head goes back and a step catches him.
    **both('HitRecoil', dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], carry='back', left=['loose','open','open','loose','loose','loose','loose'], cancel=4, settle=True, wind=[.05,-.6,-.4,.1,.1,.05,.05],
                             stance_yaw=[50,42,40,40,42,46,50], chest_yaw=[43,32,28,28,31,38,43], head='free', bend=dict(Spine=[-8,-6,6,15,13,1,-8],Neck=[-1,12,7,-4,-3,-1,-1]),
                             point={**arms([(-97,-90),(-60,-10),(-50,10),(-64,-14),(-80,-50),(-92,-80),(-97,-90)],[(-86,-72),(-30,10),(-14,24),(-36,0),(-60,-40),(-80,-66),(-86,-72)],.92),**feet(**G['STAGGER'])}),
           dict(blade=[UP,120,108,114,126,136,UP], off_blade=[AHEAD,34,46,36,22,14,AHEAD], left=None, wind=[.5,-.4,-.3,.2,.4,.5,.5], bend=dict(Spine=[4,2,12,20,18,8,4],Neck=[0,13,8,-4,-3,0,0]),
                point={**arms([(122,100),(104,104),(96,106),(100,104),(112,102),(120,100),(122,100)],[(-34,2),(0,40),(8,50),(0,40),(-16,20),(-30,6),(-34,2)],.92),**feet(**G['STAGGER'])})),
    # Straight over backwards and flat on his back: the sheathed sword beside him, or a blade on either side.
    **falls(carry='back', nod=6, death=dict(dies=84), loser=dict(dies=28)),
    **{key+'@two':dict(clip,stance='two') for key,clip in falls(blade=(UP,2), off_blade=(AHEAD,-3), nod=6, hands='right', wind='calm', death=dict(dies=84), loser=dict(dies=28)).items()},
    'Impaled': impaled(carry='back', dies=57),
    'Impaled@two': dict(impaled(blade=(UP,-14), off_blade=(AHEAD,-20), hands='right', dies=57),stance='two',wind='calm'),
}

# Beaten he sits on both knees as a pupil sits before his teacher. The odachi lies beside him, its grip toward Kage, and the short sword is in its scabbard.
KNEEL = dict(source=MAGIC+'Idle To Crouch', frames=[1,6,10,14,17], settle=False, ground=['foot','foot','body','body','body'], wind='calm', tied=1,
             stance_yaw=[36,38,40,40,40], chest_yaw=[22,26,30,30,30], nod=[0,4,10,20,24], bend=dict(Spine=[4,0,-4,-3,-2],Neck=[0,0,2,6,8]),
             point=dict(RightArm=([122,40,-60,-84,-86],.96),RightForeArm=([100,20,-20,-26,-28],.96),LeftArm=([-34,-50,-70,-82,-84],.96),LeftForeArm=([2,-10,-20,-26,-28],.96),
                        RightUpLeg=([-94,-70,-30,-10,-8],[0,.6,.96,.98,.98]),RightLeg=([-100,-120,-160,-176,-178],[0,.6,.96,.98,.98]),RightFoot=([-60,-90,-140,-172,-174],[0,.5,.95,.98,.98]),
                        LeftUpLeg=([-80,-60,-26,-6,-4],[0,.6,.96,.98,.98]),LeftLeg=([-95,-118,-158,-176,-178],[0,.6,.96,.98,.98]),LeftFoot=([-34,-80,-140,-172,-174],[0,.5,.95,.98,.98])))
CLIPS.update({
    'Kneel@two': dict(KNEEL,stance='two',blade=[UP,60,0,0,0],off_blade=[AHEAD,0,0,0,0],carry=['hand','hand','back','back','back'],off_carry=['hand','back','back','back','back'],laid=[0,0,1,1,1]),
    'Kneel': dict(KNEEL,tied=0,saya='back',carry='back',off_carry='back',laid=[0,0,1,1,1],
                  point={**KNEEL['point'],'RightArm':([-97,-90,-86,-86,-86],.96),'RightForeArm':([-86,-60,-34,-28,-28],.96),'LeftArm':([-86,-84,-84,-84,-84],.96),'LeftForeArm':([-70,-50,-32,-28,-28],.96)}),
})
