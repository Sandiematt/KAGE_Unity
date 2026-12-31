"""What Nagi does between the blows, in both stances: stands, walks, runs, steps back, guards, is hit, falls, gets up, and kneels. The clips named @hush are those of the second phase.

Under the robe of The Toll no leg is seen, only the sandals under the hem. In The Hush the robe is tucked up. The steps that keep Kasane's soles on the deck (kasane_states.py) are worked out again here
for Nagi's legs, once for each stance, as Shizune's are."""
from pathlib import Path

from characters.nagi import AXE, GREAT, HUSH, IDLE, LONG, MAGIC, SHORT, TOLL
from falls import falls, impaled


def gait(name, front, back, reach):
    """Kasane's module once more, with other legs in it."""
    path = Path(__file__).with_name('kasane_states.py')
    text = path.read_text(encoding='utf8')
    for old, new in (('THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8','THIGH, SHIN, ANKLE = 20.18*1.10, 18.69*1.06, 5.8'),
                     ("FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']",f'FRONT, BACK = {front}, {back}'),
                     ("IDLE['stand']['reach']",str(reach))):
        assert old in text, 'kasane_states.py has changed: '+old
        text = text.replace(old,new)
    names = dict(__name__='characters.'+name,__file__=str(path))
    exec(compile(text,str(path),'exec'),names)
    return names


# The Toll walks upright; The Hush walks low, its hips a hand lower than any other's.
UP, DOWN = gait('nagi_gait',8,8,.985), gait('nagi_low_gait',24,22,.915)
STEPS, CYCLE, sway = UP['STEPS'], UP['CYCLE'], UP['sway']
# Kasane's step back made shorter: under a robe to the deck a long one would show the whole leg.
GLIDE = dict(UP['STEP'], near=[(x if i in (0,6,7) else x*.55,z,lean*.6) for i,(x,z,lean) in enumerate(UP['STEP']['near'])], far=[(x if i in (0,6,7) else x*.55,z,lean*.6) for i,(x,z,lean) in enumerate(UP['STEP']['far'])])


def arms(*keys, weight=.96):
    """Upper arm and forearm of the right and of the left: one row of four angles, or one for each exposure."""
    rows = list(zip(*keys)) if len(keys)>1 else [k for k in keys[0]]
    return {bone:(list(v) if len(keys)>1 else v, weight) for bone,v in zip(('RightArm','RightForeArm','LeftArm','LeftForeArm'),rows)}


HOLD, SLING = (-75,-24,-14,22), (-158,-172,-12,14)          # the arms of the two stances
BELL = dict(holds='left', left='fist', right='open')
BOUND = dict(stance='hush', holds='right', left='open', right='fist')

def _kneeling(clip):
    """The hand with the bell comes to rest ahead of the knee, or nobody would see where the bell went."""
    clip['point'].update(LeftArm=([-66,-58,-52,-50,-50],[.7,.9,.95,.95,.95]),LeftForeArm=([-30,-22,-24,-26,-26],[.7,.9,.95,.95,.95]))
    return clip


CLIPS = {
    # Nagi walks as if on water: the head at one height, the bell without a sound, and only the hem moves.
    'Walk': dict(source=MAGIC+'Walk Forward', frames=STEPS, loop=True, fps=12, cancel=0, period=CYCLE, stance_yaw=30, chest_yaw=[32+b for b in sway(STEPS,1.5,2,1)], wind=.2, **BELL,
                 bend=dict(Spine=[-6+b for b in sway(STEPS,.6,3)],Neck=2), point={**arms(HOLD),**UP['strides'](STEPS,drop=1.0)}),
    # The palm goes ahead and feels the air. Each foot is set down before it is trusted.
    'Walk@hush': dict(source=MAGIC+'Walk Forward', frames=STEPS, loop=True, fps=12, cancel=0, period=CYCLE, stance_yaw=20, chest_yaw=[22+b for b in sway(STEPS,3,2,1)], wind=.3, **BOUND,
                      bend=dict(Spine=[15+b for b in sway(STEPS,1.4,3)],Neck=[8+b for b in sway(STEPS,-1.2,5)]), point={**arms(*[(-158+a,-172+a,-12+b,14+b) for a,b in zip(sway(STEPS,3,4,1),sway(STEPS,2,6))]),**DOWN['strides'](STEPS,drop=1.8)}),
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], loop=True, cancel=0, period=22, wind=.7, **BELL, bend=dict(Spine=3), point=arms((-96,-50,-22,14),weight=.92)),
    'Run@hush': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], loop=True, cancel=0, period=18, wind=.9, loose=.6, swing=-184, **BOUND, bend=dict(Spine=8,Neck=4), point=arms((-162,-188,-20,14),weight=.94)),
    # One gliding step back, and both sleeves come after it.
    'BackStep': dict(moves=['backflip'], source=IDLE, frames=[1,3,5,7,9,12,15,18], cancel=6, enter=True, settle=True, wind=[.12,-.3,-.7,-.7,-.3,.1,.12,.12], **BELL, bend=dict(Spine=[-6,2,9,6,-2,-7,-7,-6]),
                     point={**arms(HOLD,(-60,-10,-4,20),(-40,0,2,12),(-44,-2,0,12),(-60,-12,-8,18),(-72,-20,-14,22),HOLD,HOLD),**UP['feet'](**GLIDE)}),
    'BackStep@hush': dict(source=IDLE, frames=[1,3,5,7,9,12,15,18], cancel=6, enter=True, settle=True, wind=[.2,-.3,-.6,-.6,-.2,.1,.2,.2], **BOUND, bend=dict(Spine=[13,20,26,22,16,11,12,13],Neck=[8,2,-4,0,4,8,8,8]),
                          point={**arms(SLING,(-150,-160,-4,14),(-138,-140,2,12),(-140,-142,2,12),(-150,-160,-6,14),(-158,-172,-12,14),SLING,SLING),**DOWN['feet'](**DOWN['STEP'])}),
    # The bell before the breast, a palm behind it. What strikes it makes it ring.
    'Block': dict(source=IDLE, frames=[1,4,8,14], cancel=0, enter=True, stand=dict(front=[5,8,11,11],back=[5,9,12,12],reach=[.994,.985,.975,.975],flat=True), loose=[1,.4,0,0], swing=-90, near=[0,.4,1,1], **BELL,
                  stance_yaw=[44,46,48,48], chest_yaw=[34,38,42,42], bend=dict(Spine=[-6,-3,0,0]), point=arms(HOLD,(-60,10,4,34),(-40,34,16,48),(-40,34,16,48)), wind=.12),
    # Both hands on the sling, the wrapped bell drawn up between him and Nagi.
    'Block@hush': dict(source=IDLE, frames=[1,4,8,14], cancel=0, enter=True, stand=dict(front=[30,30,29,29],back=[26,27,28,28],reach=[.90,.90,.905,.905],flat=True), cord=[LONG,20,8,8], loose=[1,.5,0,0], swing=[-90,-90,-90,-90], near=[0,.4,1,1],
                       bend=dict(Spine=[13,10,8,8],Neck=[8,6,4,4]), point=arms(SLING,(-110,-60,-6,20),(-28,30,0,34),(-28,30,0,34)), wind=.2, **BOUND),
    # The palm meets the blow and sends it aside, no more than that.
    'Parry': dict(source=IDLE, frames=[14,16,18,20,23,26], cancel=3, stance_yaw=[46,40,34,34,40,44], chest_yaw=[40,18,4,4,20,34], stand=dict(front=[9,12,14,14,10,7],back=[9,11,12,12,9,7],reach=[.98,.97,.965,.965,.975,.988],flat=True), **BELL,
                  bend=dict(Spine=[0,2,5,5,0,-5]), point=arms((-50,20,6,34),(-20,20,-30,10),(4,14,-60,-20),(6,16,-60,-20),(-30,0,-36,6),(-66,-16,-18,20)), wind=[.12,.3,.6,.4,.2,.12]),
    'Parry@hush': dict(source=IDLE, frames=[14,16,18,20,23,26], cancel=3, stance_yaw=[42,44,46,46,42,40], chest_yaw=[34,50,64,62,42,28], stand=dict(front=30,back=27,reach=.90,flat=True), **BOUND,
                       bend=dict(Spine=[10,8,6,6,10,13],Neck=[6,5,4,4,7,8]), point=arms((-150,-160,-20,40),(-154,-168,0,30),(-160,-176,12,18),(-160,-176,14,20),(-158,-172,0,18),(-158,-172,-10,14)), wind=[.2,.3,.6,.4,.3,.2]),
    # The body gives, the feet come after, and the calm closes over it again.
    'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], cancel=4, settle=True, stance_yaw=[44,42,40,40,42,43,44], chest_yaw=[34,30,26,26,30,33,34], head='free', wind=[.12,-.7,-.5,.1,.2,.12,.12], **BELL,
                      bend=dict(Spine=[-6,-6,6,17,15,1,-6],Neck=[2,12,7,-4,-3,0,2]), point={**arms(HOLD,(-40,20,10,50),(-30,30,16,56),(-44,20,4,44),(-60,0,-8,32),(-72,-20,-14,24),HOLD,weight=.92),**UP['feet'](**UP['STAGGER'])}),
    'HitRecoil@hush': dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], cancel=4, settle=True, stance_yaw=[40,38,36,36,38,39,40], chest_yaw=[26,20,16,16,20,24,26], head='free', wind=[.2,-.7,-.5,.1,.3,.2,.2], **BOUND,
                           bend=dict(Spine=[13,2,10,24,24,16,13],Neck=[8,16,10,-2,0,6,8]), point={**arms(SLING,(-130,-120,30,70),(-124,-110,40,80),(-136,-130,20,60),(-150,-156,0,30),(-157,-170,-10,16),SLING,weight=.92),**DOWN['feet'](**DOWN['STAGGER'])}),
    # Straight over backwards. The bell comes down beside the fist that never lets go of it.
    **falls(cord=(SHORT,3.), nod=9, **BELL),
    **{key+'@hush':dict(clip,stance='hush') for key,clip in falls(cord=(LONG,12.), nod=9, holds='right', left='open', right='fist').items()},
    'Impaled': _kneeling(impaled(cord=(SHORT,1.), **BELL)),
    'Impaled@hush': dict(impaled(cord=(LONG,8.), holds='right', left='open', right='fist'),stance='hush'),
    # Down on one knee. The cloth is off the bell again: it stands on the deck, and a palm lies on it so that it will not sound.
    'Kneel': dict(source=MAGIC+'Idle To Crouch', stance='hush', frames=[1,6,10,14,17], settle=False, stance_yaw=[42,42,42,42,42], chest_yaw=[30,30,30,30,30], ground=['foot']*2+['body']*3, wind='calm', holds='left', left='loose', right='loose',
                  bound=0, tuck=[1,.8,.6,.5,.5], cord=SHORT, set=1, set_at=22, nod=[0,8,16,24,27], bend=dict(Spine=[4,6,10,14,15],Neck=[4,8,14,20,22]),
                  point=dict(RightArm=([-70,-60,-52,-46,-45],.96),RightForeArm=([-30,-34,-38,-41,-41],.96),LeftArm=([-60,-66,-72,-78,-78],.96),LeftForeArm=([-30,-20,-10,-2,-2],.96),
                             RightUpLeg=([-94,-96,-100,-102,-102],[0,.5,.95,.97,.97]),RightLeg=([-100,-140,-174,-189,-189],[0,.5,.95,.97,.97]),RightFoot=([-60,-80,-92,-98,-98],[0,.4,.9,.95,.95]),
                             LeftUpLeg=([-80,-50,-22,-11,-10],[0,.5,.95,.97,.97]),LeftLeg=([-95,-94,-91,-89,-89],[0,.5,.95,.97,.97]),LeftFoot=([-34,-36,-40,-44,-44],[0,.5,1,1,1]))),
}
