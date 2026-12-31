"""What Moro does between his blows, in both stances: he stands, drags himself along, runs, steps back, guards behind the pipe, is hit, falls, gets up, hangs in his own current, and kneels beaten.

His legs are drawn at other lengths than those of the takes, and he stands on clogs. So the steps that keep Kasane's soles on the deck (kasane_states.py) are worked out again here for them, as Gonryu's are.
"""
from pathlib import Path

from characters.moro import REARED, SLACK, STANCE
from characters.moro_poses import HANG, LIMP, MAGIC, REST, STING, unwound
from falls import falls, impaled


def arms(right, left, weight=.94):
    """(upper arm, forearm) of each arm: one pair, or one for every exposure."""
    out = {}
    for side,keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = (unwound([k[i] for k in keys]) if isinstance(keys,list) else keys[i], weight)
    return out


def gait():
    """Kasane's module once more, with other legs in it."""
    path = Path(__file__).with_name('kasane_states.py')
    text = path.read_text(encoding='utf8')
    for old, new in (('THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8','THIGH, SHIN, ANKLE = 20.18*1.10, 18.69*1.04, 13.2'),
                     ("FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']",f"FRONT, BACK = {STANCE['front']}, {STANCE['back']}"),
                     ("IDLE['stand']['reach']",str(STANCE['reach']))):
        assert old in text, 'kasane_states.py has changed: '+old
        text = text.replace(old,new)
    names = dict(__name__='characters.moro_gait',__file__=str(path))
    exec(compile(text,str(path),'exec'),names)
    return names


G = gait()
feet, strides, sway, STEPS, CYCLE = (G[n] for n in ('feet','strides','sway','STEPS','CYCLE'))
HELD, UP = REST['line'], REST['circuit']


def both(key, plain, second):
    """A clip in each of his stances."""
    return {key:plain, key+'@circuit':dict({**plain,**second},stance='circuit')}


SECOND = dict(lash=REARED, off_lash=STING)
CLIPS = {
    # He walks as if he had to pull the rest of him after him: the great arm swings, the lines come behind.
    **both('Walk', dict(source=MAGIC+'Walk Forward', frames=STEPS, loop=True, fps=12, cancel=0, period=CYCLE, stance_yaw=3, chest_yaw=[18+b for b in sway(STEPS,5,2,1)], stir=.7,
                        bend=dict(Spine=[10+b for b in sway(STEPS,3.4,3)],Spine1=[8+b for b in sway(STEPS,1.6,3)],Neck=sway(STEPS,-2.4,5)),
                        point={**arms([(-82+b,-52+b) for b in sway(STEPS,5,1)],(-48,42)),**strides(STEPS)}, lash=SLACK, off_lash=HANG),
           dict(bend=dict(Spine=[16+b for b in sway(STEPS,3.0,3)],Spine1=[8+b for b in sway(STEPS,1.4,3)],Neck=sway(STEPS,-2.4,5)), point={**arms([(-38+b,-64+b) for b in sway(STEPS,4,1)],(74,98)),**strides(STEPS)}, **SECOND)),
    # Bent double, the great fist all but on the stones, both lines after him.
    **both('Run', dict(source='Pro Melee Axe Pack/unarmed run forward', frames=[1,4,7,10,13,16,19,22], loop=True, cancel=0, period=24, bend=dict(Spine=18,Spine1=8), stir=.5,
                       point={**arms((-116,-124),(-60,20),.9),**feet(**G['RUNNING'])}, lash=[(-.9,.35),(-1.3,.08),(-1.9,.05),(-2.4,.05)], off_lash=HANG),
           dict(bend=dict(Spine=22,Spine1=8), point={**arms((-116,-124),(-20,30),.9),**feet(**G['RUNNING'])}, off_lash=dict(hand=[(-.5,.3),(-1.3,.2),(-2.1,-.1),(-2.6,-.5)]))),
    # One shift back, no more: with all that on him he does not hop.
    **both('BackStep', dict(moves=['backflip'], source=MAGIC+'idle', frames=[1,3,5,7,9,12,15,18], cancel=6, enter=True, settle=True, bend=dict(Spine=[4,10,16,14,8,2,2,4],Spine1=[6,8,10,8,6,4,5,6],Neck=[0,-4,-8,-7,-2,3,2,0]),
                            point={**arms([HELD[0],(-70,-40),(-52,-28),(-50,-26),(-60,-36),(-74,-46),(-80,-50),HELD[0]],[HELD[1],(-30,56),(-16,66),(-18,64),(-30,54),(-40,48),(-44,46),HELD[1]]),**feet(**G['STEP'])}, lash=SLACK, off_lash=HANG),
           dict(moves=[], point={**arms([UP[0],(-30,-50),(-26,-40),(-26,-40),(-28,-50),(-32,-60),(-34,-64),UP[0]],[UP[1],(80,104),(90,112),(90,112),(84,106),(78,100),(76,99),UP[1]]),**feet(**G['STEP'])}, **SECOND)),
    # The pipe of the great arm stood across him, his head behind it.
    **both('Block', dict(source=MAGIC+'idle', frames=[1,4,8,14], cancel=0, enter=True, stand=dict(front=24,back=26,reach=.92,flat=True), bend=dict(Spine=[4,8,11,10],Spine1=[6,8,9,8]),
                         point=arms([HELD[0],(-50,30),(-34,72),(-32,74)],[HELD[1],(-40,50),(-30,60),(-30,60)]), lash=[SLACK]+[dict(hand=[(.22,-.25),(.36,-.80),(.55,-1.35)])]*3, off_lash=HANG),
           dict(point=arms([UP[0],(-44,30),(-34,72),(-32,74)],[UP[1],(40,80),(0,64),(-4,62)]), lash=[REARED]+[dict(hand=[(.22,-.25),(.36,-.80),(.55,-1.35)])]*3, off_lash=[STING]+[dict(hand=[(-.2,.2),(-.7,.1),(-1.0,-.5)])]*3)),
    **both('Parry', dict(source=MAGIC+'idle', frames=[14,16,18,20,23,26], cancel=3, stance_yaw=68, chest_yaw=[59,66,44,40,50,59], stand=dict(front=24,back=26,reach=.92,flat=True), bend=dict(Spine=[10,0,12,13,11,10],Spine1=[8,4,8,8,8,8]),
                         point=arms([(-32,74),(-44,80),(-8,38),(-6,34),(-22,60),(-32,74)],[(-30,60),(-40,50),(-60,20),(-62,18),(-44,44),(-30,60)]), lash=dict(hand=[(.22,-.25),(.36,-.80),(.55,-1.35)]), off_lash=HANG),
           dict(off_lash=dict(hand=[(-.2,.2),(-.7,.1),(-1.0,-.5)]))),
    # The blow throws his head back; what hangs on him goes on.
    **both('HitRecoil', dict(source=MAGIC+'React Large From Front', frames=[1,4,8,13,19,27,37], cancel=4, settle=True, stance_yaw=[50,47,45,45,47,49,50], chest_yaw=[43,36,32,33,37,41,43], head='free',
                             bend=dict(Spine=[4,-8,-6,4,10,7,4],Spine1=[6,-4,-2,6,9,7,6],Neck=[0,12,6,-5,-3,4,0]),
                             point={**arms([HELD[0],(-60,-20),(-48,-10),(-60,-24),(-76,-44),(-82,-52),HELD[0]],[HELD[1],(10,70),(20,76),(-4,60),(-30,50),(-42,46),HELD[1]],.9),**feet(**G['STAGGER'])}, lash=SLACK, off_lash=HANG,
                             lit=[.15,-.5,-.7,-.2,.0,.1,.15]),
           dict(chest_yaw=[72,60,50,50,58,68,72], point={**arms([UP[0],(-20,0),(-14,6),(-22,-20),(-30,-50),(-34,-64),UP[0]],[UP[1],(110,130),(120,136),(104,120),(88,106),(78,100),UP[1]],.9),**feet(**G['STAGGER'])}, lit=[.8,-.3,-.6,.2,.6,.8,.8], **SECOND)),
    # Straight over backwards, the lines limp beside him and the lantern out.
    **falls(nod=6, sag=6, tilt=9, canvas=2.1, lash=LIMP, off_lash=HANG, lit=(.15,-1.), death=dict(dies=84), loser=dict(dies=28)),
    **{key+'@circuit':dict(clip,stance='circuit') for key,clip in falls(nod=6, sag=5, tilt=5, canvas=2.1, lash=LIMP, off_lash=LIMP, lit=(.8,-1.), death=dict(dies=84), loser=dict(dies=28)).items()},
    'Impaled': impaled(lash=LIMP, off_lash=HANG, lit=(.15,-1.), dies=57),
    'Impaled@circuit': dict(impaled(lash=LIMP, off_lash=LIMP, lit=(.8,-1.), dies=57),stance='circuit'),
    # The current comes home. It throws him up straight for the only time in the fight, the great arm held out by its own line, the small one flung up; then he hangs in it.
    'moro.grounded': dict(source=MAGIC+'React Death Forward', frames=[1,8,13,17,22,26,30,34], kind='none', strikes=[2], settle=True, enter=False, head='free', cancel=8, stance_yaw=[50,46,42,40,42,46,50,50], chest_yaw=[43,40,46,50,48,46,44,43],
                          stand=dict(front=[27,26,27,27,26,24,22,21],back=[27,26,26,26,26,24,22,22],reach=[.93,.98,.985,.985,.97,.94,.92,.955],flat=True), bend=dict(Spine=[10,-6,-10,-9,-2,12,20,4],Spine1=[10,-2,-6,-5,2,10,14,6]),
                          point=arms([(-26,-34),(-22,-20),(-20,-14),(-22,-16),(-40,-30),(-66,-60),(-74,-70),(-82,-50)],[(-70,-60),(40,80),(78,112),(70,120),(20,60),(-60,-40),(-80,-70),(-46,44)]),
                          lash=[[(1.7,.5),(2.1,.10),(2.5,.05),(2.92,.05)],[(1.9,.8),(2.2,.25),(2.5,.06),(2.90,.05)],[(1.95,.95),(2.25,.42),(2.55,.10),(2.9,.05)],[(1.95,.92),(2.25,.40),(2.55,.10),(2.9,.05)],
                                [(1.8,.6),(2.15,.2),(2.5,.06),(2.88,.05)],[(1.1,.12),(1.6,.05),(2.2,.05),(2.7,.05)],[(.95,.06),(1.5,.05),(2.1,.05),(2.6,.05)],SLACK],
                          off_lash=HANG, lit=[1,1,1,1,.7,-.8,-1,.15]),
    # Beaten: on one knee, the great arm the only thing that holds him up, his lines dead on the deck and the lantern out.
    'Kneel': dict(source='Pro Magic Pack/Crouch To Standing Idle', frames=[26,19,13,7,2], settle=False, head='free', stance_yaw=44, chest_yaw=46, ground=['foot']+['body']*4,
                  bend=dict(Spine=[6,12,18,22,23],Spine1=[6,10,14,16,16],Neck=[0,6,12,17,18]), point=arms([(-80,-60),(-66,-70),(-58,-80),(-52,-86),(-50,-88)],[(-50,-30),(-66,-60),(-76,-80),(-80,-86),(-81,-88)]),
                  lash=[(1.20,.06),(1.62,.05),(2.05,.05),(2.50,.05)], off_lash=LIMP, lit=[.15,-.2,-.6,-1,-1]),
}
CLIPS['Kneel@circuit'] = dict(CLIPS['Kneel'],stance='circuit',off_lash=[(.50,.10),(.10,.05),(-.70,.05),(-1.40,.05)])
G_ = CLIPS['moro.grounded']
CLIPS['moro.grounded.circuit'] = dict(G_,stance='circuit',chest_yaw=[56,50,52,56,58,60,64,72],stand=dict(G_['stand'],front=[27,26,27,27,26,26,28,31],back=[27,26,26,26,26,25,26,27],reach=[.93,.98,.985,.985,.97,.94,.92,.945]),
                                       bend=dict(Spine=[10,-6,-10,-9,-2,12,20,10],Spine1=[10,-2,-6,-5,2,10,14,6]),
                                       point=arms([(-24,-34),(-22,-20),(-20,-14),(-22,-16),(-40,-30),(-60,-60),(-60,-70),UP[0]],[(-10,-24),(50,84),(84,116),(76,124),(20,60),(-60,-40),(-70,-60),UP[1]]),lash=G_['lash'][:-1]+[REARED],
                                       off_lash=[[(1.7,.7),(2.2,.25),(2.75,.05)],[(1.2,2.2),(1.9,1.4),(2.7,.10)],[(1.0,2.5),(1.9,1.6),(2.75,.08)],[(1.0,2.5),(1.9,1.6),(2.75,.08)],[(1.2,1.4),(1.9,.6),(2.7,.05)],LIMP,LIMP,STING],lit=[1,1,1,1,.7,-.8,-1,.8])
