"""What Takashi does between his blows, in his four stances: he walks, runs, steps back, guards, turns a blow aside, is hit, falls, springs up again, and kneels before his son.

Plain is the sword asleep at his hip, which is also how he stands inside the Susanoo. @drawn has it in his right hand, @domain the same with the sword on fire.
His legs are drawn longer than those of the takes, so the steps that keep a sole on the deck (kasane_states.py) are worked out again for his, as Soma's are.
"""
from pathlib import Path

from characters.takashi import DRAWN, FEET, IDLE, SHEATHED, SUSANOO
from falls import BACKWARD, falls, impaled

T, MAGIC, GREAT, SHIELD = 'Takashi/', 'Pro Magic Pack/Standing ', 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield '
KIP, STRUT = T+'Kip Up', T+'Domain Expansion Cast/Strut Walking'
UP = DRAWN['blade']


def gait():
    """Kasane's module once more, with his legs in it."""
    path = Path(__file__).with_name('kasane_states.py')
    text = path.read_text(encoding='utf8')
    for old, new in (('THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8','THIGH, SHIN, ANKLE = 20.18*1.20, 18.69*1.16, 5.8'),
                     ("FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']",f"FRONT, BACK = {FEET['front']}, {FEET['back']}"),
                     ("IDLE['stand']['reach']",str(FEET['reach']))):
        assert old in text, 'kasane_states.py has changed: '+old
        text = text.replace(old,new)
    names = dict(__name__='characters.takashi_gait',__file__=str(path))
    exec(compile(text,str(path),'exec'),names)
    return names


G = gait()
feet, strides, sway, STEPS, CYCLE = (G[n] for n in ('feet','strides','sway','STEPS','CYCLE'))
angles = lambda pose: tuple(tuple(pose['point'][side+bone][0] for bone in ('Arm','ForeArm')) for side in ('Right','Left'))
ONE, STEEL, GIANT = angles(SHEATHED), angles(DRAWN), angles(SUSANOO)         # his arms in each stance


def arms(right, left, weight=.95):
    """Upper arm and forearm of each side: one pair, or one for each exposure."""
    out = {}
    for side, keys in (('Right',right),('Left',left)):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([key[i] for key in keys] if isinstance(keys,list) else keys[i], weight)
    return out


def steel(clip, blade, **more):
    """The same clip with the sword in his hand, in both stances that have it there. more: what is different then. A field of point or bend replaces that bone alone."""
    out = {**clip,'hands':'right','left':'fist','right':'fist',**more,'blade':blade if isinstance(blade,list) else [blade]*len(clip['frames'])}
    for name in ('point','bend'):
        if name in more and name in clip:
            out[name] = {**clip[name],**more[name]}
    return {name:v for name,v in out.items() if v is not None}


def all_three(key, plain, sword, **domain):
    return {key:plain, key+'@drawn':{**sword,'stance':'drawn'}, key+'@domain':{**sword,**domain,'stance':'domain'}}


STAND = lambda front=FEET['front'], back=FEET['back'], reach=FEET['reach']: dict(front=front,back=back,reach=reach,flat=True,splay=FEET['splay'])
bob = lambda at, size, late: [round(at+b,2) for b in sway(STEPS,size,late)]

WALK = dict(source=MAGIC+'Walk Forward', frames=STEPS, loop=True, fps=12, cancel=0, period=CYCLE, wind=.5, left='open', right='fist', toes=(24,12),
            stance_yaw=3, chest_yaw=[18+b for b in sway(STEPS,4,2,1)], bend=dict(Spine=bob(-5,1.2,3)),
            point={**arms([(ONE[0][0]+b,ONE[0][1]+b) for b in sway(STEPS,6,2,1)],[(ONE[1][0]-b,ONE[1][1]-b) for b in sway(STEPS,7,2,1)]),**strides(STEPS)})
RUN = dict(source=MAGIC+'Sprint Forward', frames=[1,3,5,7,9,11,13,15,17], loop=True, cancel=0, period=17, wind=1.3, left='fist', right='fist', bend=dict(Spine=15), nod=8, sink=([8]*9,[1]*9),
           point=arms((-152,-176),(-58,-16),.8))
BACK = dict(moves=['backflip'], source=IDLE, frames=[1,3,5,7,9,12,15,18], cancel=6, enter=True, settle=True, wind=[.35,-.2,-.9,-1.,-.4,.1,.3,.35], left='open', right='fist',
            bend=dict(Spine=[-7,0,8,6,-2,-9,-9,-7]), point={**arms([ONE[0],(-130,-70),(-146,-92),(-140,-80),(-124,-60),(-112,-50),(-116,-56),ONE[0]],
                                                                  [ONE[1],(-52,-10),(-34,16),(-40,10),(-58,-16),(-74,-36),(-80,-46),ONE[1]]),**feet(**G['STEP'])})
# Bare hands: the near forearm stands before his face, the far one lies under it, and he sinks behind them.
GUARD = dict(source=IDLE, frames=[1,4,8,14], cancel=0, enter=True, wind=[.35,.3,.25,.25], left='fist', right='fist', toes=(96,14),
             stand=STAND([24,25,27,27],[27,27,28,28],[.985,.97,.945,.94]), bend=dict(Spine=[-7,-2,3,3]),
             point=arms([ONE[0],(-40,20),(8,34),(10,36)],[ONE[1],(-60,10),(-52,44),(-50,46)]))
# The back of the near hand goes out and takes the blow past him.
TURNED = dict(source=IDLE, frames=[14,16,18,20,23,26], cancel=3, wind=[.25,.4,.8,.6,.4,.35], left='fist', right=['fist','open','open','open','fist','fist'], toes=(96,14), stance_yaw=[64,60,46,44,52,58],
              chest_yaw=[56,64,22,16,34,48], stand=STAND(27,28,[.94,.935,.95,.955,.96,.95]), bend=dict(Spine=[3,-3,5,6,2,1]),
              point=arms([(10,36),(-20,80),(16,20),(20,14),(6,30),(10,36)],[(-28,54),(-60,30),(-96,-60),(-104,-70),(-60,0),(-34,46)]))
STAGGER = dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], cancel=4, settle=True, wind=[.35,-1.,-.8,-.2,.2,.3,.35], left=['open','open','open','loose','fist','open','open'], right=['fist','open','open','loose','fist','fist','fist'],
               stance_yaw=[50,44,42,42,44,47,50], chest_yaw=[43,26,20,24,30,38,43], nod=[0,-38,-24,18,20,6,0], bend=dict(Spine=[-7,-24,-10,20,20,4,-7],Neck=[0,-12,-8,4,6,1,0]),
               point={**arms([ONE[0],(-50,-6),(-34,18),(-56,-6),(-92,-44),(-110,-54),ONE[0]],[ONE[1],(-20,20),(0,40),(-26,14),(-60,-30),(-76,-42),ONE[1]],.92),**feet(**G['STAGGER'])})

# His whole fall: falls.py. The hat is pushed over his face by the deck (Head.hat).
def down(**more):
    """His four falls. The take rolls his head about and the hat would turn its black inside to us, so how far it is bowed is told here: -90 is his face to the sky."""
    look = dict(Death=[0,-16,-22,-14,-4,2,4,6,4,0,-8,-26,-58,-78]+[-84]*6, Launched=[0,-20,-30,-40,-50,-60,-68,-74,-78,-78], GetUp=[-84]*10,
                KnockOutLoser=[0,-22,-26,-16,-12,-14,-20,-28,-38,-50,-64,-74]+[-78]+[-84]*6)
    clips = falls(nod=12, wind='calm', death=dict(dies=84), loser=dict(dies=28), **more)
    return {key:{**clip,'head':'level','nod':look[key]} for key,clip in clips.items()}



# He does not get up, he is up: his knees come over him, his heels shoot out, and he lands on both soles.
GETUP = dict(source=[(0,BACKWARD,92),(3,KIP,12),(5,KIP,18),(7,KIP,23),(8.5,KIP,26),(10,KIP,29),(12,KIP,33),(14,KIP,37),(16,KIP,42),(19,KIP,49),(23,KIP,56)],
             frames=[0,3,5,7,8.5,10,12,14,16,19,23], nod=[-84,-84,-80,-70,-64,-60,-50,-20,8,6,0], ground=['body']*7+['foot']*4, settle=True, wind=[0,.0,.1,.3,-.5,-1.,-.8,.2,.8,.6,.35], blend=[0], left='open', right='fist')

HUNG = dict(head='level',nod=[6,22,36,44,46])         # his head on the shaft of the spear

STATES = {
    **all_three('Walk', WALK, steel(WALK,[round(UP+b,2) for b in sway(STEPS,1.4,5)],point=arms(STEEL[0],[(STEEL[1][0]-b,STEEL[1][1]-b) for b in sway(STEPS,7,2,1)]))),
    **all_three('Run', RUN, steel(RUN,[196,194,192,194,196,198,200,198,196],point=arms((-156,-172),(-58,-16),.85))),
    **all_three('BackStep', BACK, steel(BACK,[UP,24,34,30,20,12,13,UP],moves=None,point=arms([STEEL[0],(-160,-30),(-150,-16),(-154,-20),(-166,-36),(-176,-48),(-176,-46),STEEL[0]],
                                                                                        [STEEL[1],(-44,-24),(-26,4),(-34,0),(-54,-30),(-66,-60),(-66,-65),STEEL[1]]))),
    # The blade goes up between them, his left hand on its grip, and the ring is before his breast.
    **all_three('Block', GUARD, steel(GUARD,[UP,48,70,72],hands='both',point=arms([STEEL[0],(-150,-10),(-118,6),(-116,8)],[STEEL[1],(-60,-10),(-44,8),(-42,10)]))),
    **all_three('Parry', TURNED, steel(TURNED,[72,98,34,16,44,70],hands='both',point=arms([(-116,8),(-130,30),(-50,10),(-30,4),(-80,6),(-112,8)],[(-42,10),(-60,20),(-30,4),(-24,2),(-34,6),(-42,10)]))),
    **all_three('HitRecoil', STAGGER, steel(STAGGER,[UP,62,74,60,40,24,UP],point=arms([STEEL[0],(-96,16),(-80,32),(-104,10),(-144,-20),(-166,-40),STEEL[0]],[STEEL[1],(-20,20),(0,40),(-26,14),(-60,-30),(-70,-56),STEEL[1]],.92))),
    **down(),
    **{key+'@domain':dict(clip,stance='domain',hands='right') for key,clip in down(blade=(UP,-6)).items()},
    'Impaled': dict(impaled(dies=57,wind='calm'),**HUNG),
    'Impaled@domain': dict(impaled(blade=(UP,-14),hands='right',dies=57),**HUNG,stance='domain',wind='calm'),
}
lying = down(blade=(UP,-6))
STATES.update({
    'Launched@drawn': dict(lying['Launched'],stance='drawn',hands='right'),
    # He lands with the end of Death: without this one the sword would be back in its scabbard for as long as he lies there.
    'Death@drawn': dict(lying['Death'],stance='drawn',hands='right'),
    'GetUp': GETUP,
    'GetUp@drawn': steel(GETUP,[-6,0,10,20,34,48,40,26,18,14,UP],stance='drawn'),
    'GetUp@domain': steel(GETUP,[-6,0,10,20,34,48,40,26,18,14,UP],stance='domain'),
})

# Inside the Susanoo he walks with his fists before him, as he stands there.
STATES['Walk@susanoo'] = dict(WALK,stance='susanoo',wind=.7,bend=dict(Spine=bob(-7,1.2,3)),
                              point={**arms([(GIANT[0][0]+b,GIANT[0][1]+b) for b in sway(STEPS,5,2,1)],[(GIANT[1][0]-b,GIANT[1][1]-b) for b in sway(STEPS,5,2,1)]),**strides(STEPS)})
STATES['Block@susanoo'] = dict(GUARD,stance='susanoo',wind=.6,point=arms([GIANT[0],(-40,20),(8,36),(10,38)],[GIANT[1],(-56,14),(-48,48),(-46,50)]))
# The stalk: one foot before the other, his shoulders still, and the sun hanging from his hand.
STATES['Walk@domain'] = dict(source=STRUT, frames=[1,4,7,10,13,16,19,22,25,28,31,34,37,40], loop=True, fps=12, cancel=0, period=43, wind=.55, left='loose', hands='right', stance='domain', toes=(18,10),
                             blade=[-17,-17.5,-18,-18.5,-19,-18.5,-18,-17.5,-17,-16.5,-16,-15.5,-16,-16.5], bend=dict(Spine=-3), point=arms((-122,-52),(-96,-80),.8))

# A beaten father before his son: one knee and one fist on the deck, and the hat hides what is in his face.
KNEEL = dict(source=MAGIC+'Idle To Crouch', frames=[1,5,9,13,17], settle=False, ground=['foot','foot','body','body','body'], wind='calm', stance_yaw=[50,48,46,44,44], chest_yaw=[43,42,40,36,34],
             nod=[0,8,22,42,52], bend=dict(Spine=[-7,2,20,42,50],Neck=[0,2,4,6,6]), left=['open','open','loose','loose','loose'], right='fist', toes=([108,80,40,10,0],10),
             point=dict(RightArm=([-118,-106,-94,-86,-84],.96),RightForeArm=([-58,-70,-84,-90,-90],.96),LeftArm=([-80,-74,-60,-44,-40],.96),LeftForeArm=([-46,-34,-20,-8,-6],.96),
                        RightUpLeg=([-110,-104,-84,-58,-50],[0,.6,.95,1,1]),RightLeg=([-112,-126,-156,-178,-182],[0,.6,.95,1,1]),RightFoot=([-60,-80,-110,-128,-130],[0,.6,.95,1,1]),
                        LeftUpLeg=([-66,-50,-21,0,4],[0,.6,.95,1,1]),LeftLeg=([-84,-90,-92,-92,-92],[0,.6,.95,1,1]),LeftFoot=([-43,-43,-43,-43,-43],[0,.6,.95,1,1])))
STATES.update({
    'Kneel': KNEEL,
    'Kneel@domain': dict(KNEEL,stance='domain',hands='right',blade=[UP,8,-4,-11,-14],point={**KNEEL['point'],'RightArm':([-176,-130,-100,-86,-84],.96),'RightForeArm':([-46,-60,-78,-88,-88],.96)}),
})
CLIPS = {key:dict(clip) for key,clip in STATES.items()}
