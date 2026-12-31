"""What Shizune does between her blows, in both stances: she stands, walks, runs, steps back, guards, is hit, falls, gets up, and kneels.

Her legs are drawn longer than those of the takes, so the steps that keep Kasane's soles on the deck (kasane_states.py) are worked out again here for hers, as Gonryu's are.
"""
from pathlib import Path

from characters.shizune import AXE, EXAM, GREAT, IDLE, LESSON, MAGIC, arms
from falls import falls, impaled

REST, OVER = LESSON['blade'], EXAM['blade']
BESIDE, ABOVE = LESSON['slide'], EXAM['slide']


def gait():
    """Kasane's module once more, with other legs in it."""
    path = Path(__file__).with_name('kasane_states.py')
    text = path.read_text(encoding='utf8')
    for old, new in (('THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8','THIGH, SHIN, ANKLE = 20.18*1.15, 18.69*1.08, 5.8'),
                     ("FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']",'FRONT, BACK = 12, 11'),
                     ("IDLE['stand']['reach']",'.985')):
        assert old in text, 'kasane_states.py has changed: '+old
        text = text.replace(old,new)
    names = dict(__name__='characters.shizune_gait',__file__=str(path))
    exec(compile(text,str(path),'exec'),names)
    return names


G = gait()
feet, strides, sway, STEPS, CYCLE = (G[n] for n in ('feet','strides','sway','STEPS','CYCLE'))


def keyed_arms(right, left, weight=.95):
    """Upper arm and forearm of each side: one pair, or one for each exposure."""
    out = {}
    for side, keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([k[i] for k in keys] if isinstance(keys,list) else keys[i], weight)
    return out


HELD, HIGH = ((-64,24),(-120,-150)), ((124,82),(44,40))         # her arms in The Lesson, and in The Examination


def both(key, plain, exam):
    """A clip in each of her stances."""
    return {key:plain, key+'@exam':dict({**plain,**exam},stance='exam')}


CLIPS = {
    # She walks as she stands: her head at one height, the haft upright, one hand behind her. Only the coat moves.
    **both('Walk', dict(source=MAGIC+'Walk Forward', frames=STEPS, blade=[REST+b for b in sway(STEPS,.8,5)], slide=BESIDE, hands='right', left='back', loop=True, fps=12, cancel=0, period=CYCLE,
                        stance_yaw=3, chest_yaw=[18+b for b in sway(STEPS,3,2,1)], bend=dict(Spine=[-7+b for b in sway(STEPS,1.2,3)]), point={**keyed_arms(*HELD),**strides(STEPS)}),
           dict(blade=[OVER+b for b in sway(STEPS,1.2,5)], slide=ABOVE, hands='both', left='loose', wind=.6, bend=dict(Spine=[-5+b for b in sway(STEPS,1.6,3)]), point={**keyed_arms(*HIGH),**strides(STEPS)})),
    # The Lesson has no run worth the name: a long low stride under a still coat. In The Examination the naginata trails behind her.
    **both('Run', dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[66,64,62,64,66,64,62], slide=-6, hands='right', left='loose', loop=True, cancel=0, period=22, wind=.4, bend=dict(Spine=4),
                       point=keyed_arms((-70,10),(-60,20),.8)),
           dict(blade=[186,189,192,189,186,189,192], slide=4, wind=1., bend=dict(Spine=12), point=keyed_arms((-128,-160),(-40,20),.85))),
    # One gliding step back, the coat shutting before her.
    **both('BackStep', dict(moves=['backflip'], source=IDLE, frames=[1,3,5,7,9,12,15,18], blade=[REST,88,84,82,86,90,93,REST], slide=BESIDE, hands='right', left='back', cancel=6, enter=True, settle=True, wind=[.12,-.2,-.5,-.5,-.2,.1,.12,.12],
                            bend=dict(Spine=[-9,-3,4,2,-4,-10,-9,-9]), point={**keyed_arms(*HELD),**feet(**G['STEP'])}),
           dict(moves=[], blade=[OVER,-10,-6,-4,-8,-14,-14,OVER], slide=ABOVE, hands='both', left='loose', wind=[.72,.2,-.2,-.2,.2,.5,.7,.72], bend=dict(Spine=[-6,2,8,6,-1,-8,-7,-6]), point={**keyed_arms(*HIGH),**feet(**G['STEP'])})),
    # The haft across her, both hands on it. She hardly gives.
    **both('Block', dict(source=IDLE, frames=[1,4,8,14], blade=[REST,84,76,74], slide=[BESIDE,-12,-10,-10], hands=['right','both','both','both'], left=['back']+['loose']*3, cancel=0, enter=True,
                         stand=dict(front=14,back=14,reach=.97,flat=True), bend=dict(Spine=[-9,-4,0,0]), point=keyed_arms([(-64,24),(-60,20),(-56,16),(-56,16)],[(-120,-150),(-40,30),(-20,44),(-20,44)])),
           dict(stance_yaw=68, chest_yaw=59, blade=[OVER,30,70,74], slide=[ABOVE,-4,-10,-10], hands='both', left='loose', stand=dict(front=21,back=20,reach=.95,flat=True), bend=dict(Spine=[-6,-3,0,0]),
                point=keyed_arms([(124,82),(20,60),(-52,20),(-56,16)],[(44,40),(20,46),(-14,46),(-20,44)]))),
    **both('Parry', dict(source=IDLE, frames=[14,16,18,20,23,26], blade=[74,54,28,30,56,74], slide=-10, hands='both', cancel=3, stance_yaw=60, chest_yaw=[52,60,40,36,44,52], stand=dict(front=15,back=14,reach=.965,flat=True),
                         bend=dict(Spine=[0,-6,6,7,2,0]), point=keyed_arms([(-56,16),(-64,20),(-34,10),(-32,8),(-48,14),(-56,16)],[(-20,44),(-10,54),(-24,18),(-26,16),(-22,34),(-20,44)])),
           dict(stand=dict(front=21,back=20,reach=.95,flat=True), wind=.7)),
    # Her head goes back, a step catches her, and her back is straight again before the feet are still.
    **both('HitRecoil', dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], blade=[REST,104,112,106,98,94,REST], slide=[BESIDE,-10,-8,-9,-12,-14,BESIDE], hands='right', left=['back','open','open','loose','loose','back','back'], cancel=4,
                             settle=True, stance_yaw=[50,42,40,40,42,43,50], chest_yaw=[43,32,28,28,31,34,43], head='free', wind=[.12,-.6,-.4,.1,.2,.12,.12], bend=dict(Spine=[-9,-7,6,17,15,1,-9],Neck=[-2,12,7,-4,-3,-2,-2]),
                             point={**keyed_arms([(-64,24),(-40,50),(-34,60),(-42,48),(-54,34),(-62,26),(-64,24)],[(-120,-150),(-30,10),(-10,26),(-30,10),(-70,-50),(-110,-130),(-120,-150)],.92),**feet(**G['STAGGER'])}),
           dict(blade=[OVER,20,44,36,10,-8,OVER], slide=ABOVE, left='loose', wind=[.72,-.4,-.3,.2,.5,.7,.72], bend=dict(Spine=[-6,-6,7,19,17,3,-6],Neck=[0,14,8,-5,-3,0,0]),
                point={**keyed_arms([(124,82),(100,96),(90,100),(98,94),(110,88),(120,84),(124,82)],[(44,40),(10,40),(20,50),(10,40),(20,40),(38,40),(44,40)],.92),**feet(**G['STAGGER'])})),
    # Straight over backwards and flat on her back, the naginata along her side.
    **falls(blade=(REST,2), slide=(BESIDE,-2), open=(0.,.7), nod=9, hands='right', death=dict(dies=84), loser=dict(dies=28)),
    **{key+'@exam':dict(clip,stance='exam') for key,clip in
       falls(blade=(OVER,2), slide=(ABOVE,-2), open=(1.,.8), nod=9, hands='right', wind='calm', death=dict(dies=84), loser=dict(dies=28)).items()},
    'Impaled': impaled(blade=(REST,-14), slide=(BESIDE,-8), hands='right', dies=57),
    'Impaled@exam': dict(impaled(blade=(OVER,-14), slide=(ABOVE,-8), hands='right', dies=57),stance='exam',wind='calm'),
}
# Down on one knee as a pupil kneels, her back still straight, the naginata upright beside her, her head bowed to whoever has passed.
KNEEL = dict(source=MAGIC+'Idle To Crouch', frames=[1,6,10,14,17], settle=False, stance_yaw=[50,42,40,38,38], chest_yaw=[43,34,32,30,30], ground=['foot']*2+['body']*3, wind='calm',
             blade=[93,92,91,90,90], slide=[-15,-14,-13,-11,-10], hands='right', left='loose', nod=[0,6,14,22,25], bend=dict(Spine=[-9,-6,-3,0,1]),
             point=dict(RightArm=([-64,-52,-40,-30,-28],.96),RightForeArm=([24,28,32,38,40],.96),LeftArm=([-120,-100,-84,-70,-68],.96),LeftForeArm=([-150,-100,-50,-24,-20],.96),
                        RightUpLeg=([-94,-96,-100,-102,-102],[0,.5,.95,.97,.97]),RightLeg=([-100,-140,-172,-190,-191],[0,.5,.95,.97,.97]),RightFoot=([-60,-84,-100,-108,-110],[0,.4,.9,.95,.95]),
                        LeftUpLeg=([-80,-50,-22,-11,-10],[0,.5,.95,.97,.97]),LeftLeg=([-95,-94,-91,-89,-89],[0,.5,.95,.97,.97]),LeftFoot=([-34,-36,-40,-44,-44],[0,.5,1,1,1])))
CLIPS.update({'Kneel':dict(KNEEL,open=[0,.2,.4,.55,.55]),
              'Kneel@exam':dict(KNEEL,stance='exam',open=[1,.9,.75,.6,.6],blade=[OVER,40,82,90,90],slide=[ABOVE,-4,-10,-11,-10],
                                point={**KNEEL['point'],'RightArm':([124,40,-20,-30,-28],.96),'RightForeArm':([82,60,36,38,40],.96),'LeftArm':([44,0,-60,-70,-68],.96),'LeftForeArm':([40,20,-20,-24,-20],.96)})})
