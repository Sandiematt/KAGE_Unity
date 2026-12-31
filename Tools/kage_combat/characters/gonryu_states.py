"""What Gonryu does between his blows, in both stances: he stands, walks, runs, steps back, guards, is hit, falls, gets up, and kneels beaten.

His legs are drawn longer than those of the takes, as Kasane's are, so their feet would slide and float with him. The steps that keep Kasane's soles on the deck (kasane_states.py)
are worked out again here for the length of these legs and for the way this man stands.
"""
from pathlib import Path

from characters.gonryu import OPEN, SHUT, STANCE
from falls import falls, impaled

AXE, MAGIC, GREAT = 'Pro Melee Axe Pack/', 'Pro Magic Pack/', 'Great Sword Pack/great sword '
STANDING = AXE+'standing idle'
CROUCH, CAST = AXE+'crouch to standing idle', GREAT+'casting'


def gait():
    """Kasane's module once more, with other legs in it."""
    path = Path(__file__).with_name('kasane_states.py')
    text = path.read_text(encoding='utf8')
    for old, new in (('THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8','THIGH, SHIN, ANKLE = 20.18*1.26, 18.69*1.12, 5.9'),
                     ("FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']",f"FRONT, BACK = {STANCE['front']}, {STANCE['back']}"),
                     ("IDLE['stand']['reach']",str(STANCE['reach']))):
        assert old in text, 'kasane_states.py has changed: '+old
        text = text.replace(old,new)
    names = dict(__name__='characters.gonryu_gait',__file__=str(path))
    exec(compile(text,str(path),'exec'),names)
    return names


G = gait()
feet, strides, sway, STEPS, CYCLE = (G[n] for n in ('feet','strides','sway','STEPS','CYCLE'))
RUNNING = {**G['RUNNING'], 'high':[h+2.6 for h in G['RUNNING']['high']]}


def arms(right, left, weight=.94):
    out = {}
    for side, keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([k[i] for k in keys] if isinstance(keys,list) else keys[i], weight)
    return out


HELD, FREE = SHUT['arms'], OPEN['arms']
REST, OVER = SHUT['blade'], OPEN['blade']


def both(key, plain, broken):
    """A clip in each of his stances."""
    return {key:plain, key+'@broken':dict({**plain,**broken},stance='broken')}


NECK = dict(hands='right', behind=1.)       # the bar behind his neck, one hand on it
CLIPS = {
    # He walks as he weighs: each foot flat, the trunk after it, and only then the next.
    **both('Walk', dict(source=MAGIC+'Standing Walk Forward', frames=STEPS, blade=[REST+b for b in sway(STEPS,-1.2,5)], loop=True, fps=12, cancel=0, period=CYCLE, stance_yaw=3,
                        chest_yaw=[18+b for b in sway(STEPS,4,2,1)], bend=dict(Spine=[4+b for b in sway(STEPS,3.2,3)],Neck=sway(STEPS,-2.4,5)), point={**arms((-104,-30),(-54,-4)),**strides(STEPS)}),
           dict(blade=[OVER+b for b in sway(STEPS,1.6,5)], point={**arms((-172,98),(-66,-8)),**strides(STEPS)}, **NECK)),
    # Shut in: head down behind the bar, held low across him. Broken out: bent over it, dragging it after him.
    **both('Run', dict(source=AXE+'unarmed run forward', frames=[1,4,7,10,13,16,19,22], blade=[6,4,2,4,6,4,2,4], loop=True, cancel=0, period=24, bend=dict(Spine=13),
                       point={**arms((-112,-20),(-66,-4),.9),**feet(**RUNNING)}),
           dict(blade=[190,193,196,193,190,193,196,193], hands='right', bend=dict(Spine=17), point={**arms((-128,-160),(-50,20),.88),**feet(**RUNNING)})),
    # One heavy shift back, no more: a man like this does not hop.
    **both('BackStep', dict(moves=['backflip'], source=STANDING, frames=[1,3,5,7,9,12,15,18], blade=[REST,6,10,12,8,2,1,REST], cancel=6, enter=True, settle=True,
                            bend=dict(Spine=[2,8,15,13,6,-2,0,2],Neck=[0,-4,-8,-7,-2,3,2,0]), point={**arms((-112,-22),(-62,-6)),**feet(**G['STEP'])}),
           dict(moves=[], blade=[OVER,158,154,156,162,168,167,OVER], bend=dict(Spine=[-3,4,12,10,2,-6,-5,-3],Neck=[0,-4,-8,-7,-2,3,2,0]),
                point={**arms((-168,98),[(-58,8),(-36,26),(-20,34),(-24,30),(-46,14),(-62,2),(-60,6),(-58,8)]),**feet(**G['STEP'])}, **NECK)),
    # The bar stood across him, from his knee to over his head. In the second stance it comes down off his neck into the same guard.
    **both('Block', dict(source=STANDING, frames=[1,4,8,14], blade=[REST,42,74,78], cancel=0, enter=True, stand=dict(front=25,back=25,reach=.925,flat=True), bend=dict(Spine=[2,6,9,8]),
                         point=arms([(-112,-22),(-84,-2),(-62,18),(-60,18)],[(-62,-6),(-34,24),(-14,46),(-14,46)])),
           dict(blade=[OVER,124,86,78], behind=[1,.3,0,0], hands=['right','right','both','both'], point=arms([(-168,98),(-110,70),(-64,22),(-60,18)],[(-58,8),(-34,30),(-14,46),(-14,46)]))),
    **both('Parry', dict(source=STANDING, frames=[14,16,18,20,23,26], blade=[78,60,30,34,60,78], cancel=3, stance_yaw=68, chest_yaw=[59,66,46,42,52,59], stand=dict(front=25,back=25,reach=.925,flat=True),
                         bend=dict(Spine=[8,-2,12,13,10,8]), point=arms([(-60,18),(-66,20),(-34,8),(-32,6),(-48,14),(-60,18)],[(-14,46),(-18,44),(-20,14),(-22,12),(-18,34),(-14,46)])), dict()),
    # The blow throws his chest back and his head after it, the rear leg catches him. The boards hardly let him bend.
    **both('HitRecoil', dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], blade=[REST,16,22,14,6,2,REST], cancel=4, settle=True, stance_yaw=[50,46,44,44,46,48,50], chest_yaw=[43,38,33,33,36,40,43],
                             head='free', bend=dict(Spine=[2,-4,2,9,10,6,2],Neck=[0,14,8,-5,-3,4,0]),
                             point={**arms([(-112,-22),(-96,-12),(-88,-4),(-94,-10),(-104,-18),(-110,-22),(-112,-22)],[(-62,-6),(-42,12),(-34,20),(-42,12),(-54,0),(-60,-6),(-62,-6)],.9),**feet(**G['STAGGER'])}),
           dict(canvas=2.4, blade=[OVER,176,186,184,176,168,OVER], bend=dict(Spine=[-3,-10,-4,6,8,2,-3],Neck=[0,18,10,-6,-4,5,0]), behind=[1,.5,.2,.3,.6,1,1], hands='right',
                point={**arms([(-168,98),(-160,120),(-156,140),(-158,132),(-164,112),(-168,100),(-168,98)],[(-58,8),(-14,30),(10,40),(0,34),(-34,16),(-54,8),(-58,8)],.9),**feet(**G['STAGGER'])})),
    # Straight over backwards and flat on his back, the bar along him.
    **falls(blade=(REST,1), nod=7, sag=5, tilt=3, canvas=2.0, hands='right', death=dict(dies=84), loser=dict(dies=28)),
    **{key+'@broken':dict(clip,stance='broken') for key,clip in
       falls(blade=(OVER,181), nod=7, sag=5, tilt=3, canvas=2.4, hands='right', death=dict(dies=84), loser=dict(dies=28), behind=(1.,0.)).items()},
    'Impaled': impaled(blade=(REST,-20), hands='right', dies=57),
    'Impaled@broken': dict(impaled(blade=(OVER,190), hands='right', dies=57, behind=(1.,0.)),stance='broken'),
}
# Beaten: down on one knee behind the standing bar, a hand hanging on it and his head under them.
KNEEL = dict(source=[(0,CROUCH,14),(8,CAST,115),(14,CAST,112)], frames=[0,4,8,11,14], settle=False, head='free', stance_yaw=40, chest_yaw=44, ground=['foot']+['body']*4,
             blade=[70,84,88,89,89], plant=1., bend=dict(Neck=[0,4,8,10,11],Spine=[2,4,5,6,6],LeftUpLeg=[0,8,18,23,24],LeftLeg=[0,-8,-18,-23,-24]),
             point=dict(RightArm=([-60,-30,-10,0,2],.94),RightForeArm=([10,14,16,18,18],.94),LeftArm=([-60,-70,-76,-79,-80],.9),LeftForeArm=([0,-20,-34,-40,-41],.9)),
             hands='right', left='loose')
CLIPS.update({'Kneel':dict(KNEEL), 'Kneel@broken':dict(KNEEL,stance='broken')})
