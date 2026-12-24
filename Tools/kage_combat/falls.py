"""How every foe falls (the owner's rule, 2026-12-24): straight, over backwards and flat onto his back. Kage's own falls are in moves_body.py.

  falls(blade=(42,3), **fields)   Death, Launched, GetUp and KnockOutLoser of one foe, for his clip table

A blow tips him like a felled tree: trunk and legs stay in one line all the way down, his shoulders meet the deck first, his hips slam down after
them, his legs whip up once and drop, and he lies stretched out. Until then every foe folded in half in the air, and Kage's finishers left him
curled up in a ball on his neck.

The clips have the exposures of Kage's falls, because the game plays both with the same code (SpriteFall.cs): Launched is his lean from upright to
level and ends on the picture Death shows at 64.8 % (LANDS), the last seven exposures of Death are the landing, and GetUp starts on its last one.
KnockOutLoser is the whole fall from his feet, for a finisher that does not throw him.

A field given as a pair (standing, lying) is eased from the one to the other through each clip, on the way down and back up: the angle of a
weapon, an open fan. Anything else is passed on as it is. death, launched, getup and loser hold fields for that clip alone.

Launched has a rate of its own: a flight lasts longer than its ten exposures, and he is still seen 45 times a second.
"""
from moves_body import BACKWARD, CROUCH, DEATH, LANDS

# The lean of trunk and legs, degrees from upright: a launch throws him over quickly, a felled body starts slowly and gathers speed.
LAUNCH = [0,7,18,32,47,61,72,80,85]
TOPPLE = [0,5,8,7,8,11,15,21,30,43,60,77]
# From LANDS on, one key an exposure: shoulders down, hips down, the legs' whip, and still. The trunk's are Kage's (LANDING in moves_body.py):
# hips and spine lie on the deck. The legs are straight.
TRUNK = dict(Hips=(-12.7,17,19.3,15.8,10.5,.4,2.3), Spine1=(-7.4,-27.3,-25.3,-20.5,-12.9,2.9,1.1), Neck=(0,-3.6,-2.8,2.7,8.6,19.2,21.3))
LEGS = dict(RightUpLeg=(12,17,12,-1,-6,-4,-5), RightLeg=(6,8,4,-6,-8,-5,-6), RightFoot=(62,62,58,54,60,57,58),
            LeftUpLeg=(22,28,24,9,0,2,1), LeftLeg=(14,16,13,2,-7,-4,-5), LeftFoot=(70,70,66,58,64,61,62))
# His near arm goes down along his side, so that what it holds comes to lie on the deck beside him and does not hang over him.
SIDE = dict(RightArm=(20,22,8,-5,-7,-5,-6), RightForeArm=(12,14,4,-7,-7,-5,-6))
# How far over he is in each exposure, for the pairs: a weapon goes with the arm, a little behind the body.
SHARE = dict(
    Death=[0,.03,.08,.15,.23,.31,.4,.49,.58,.67,.75,.83,.9,.95]+[1]*6,
    Launched=[0,.03,.1,.22,.36,.5,.64,.77,.87,.95],
    GetUp=[1,1,.98,.9,.75,.55,.35,.2,.08,0],
    KnockOutLoser=[0,.02,.04,.06,.1,.16,.24,.34,.46,.6,.75,.88,.95]+[1]*6)


def _legs(lean, lag, spread):
    """Both legs in line with a trunk that leans back by lean, each exposure: lag behind it, the near leg ahead of the far one by spread."""
    near = [round(-90+a+b,1) for a,b in zip(lean,lag)]
    return dict(RightUpLeg=near, RightLeg=[a-6 for a in near], LeftUpLeg=[round(a+c,1) for a,c in zip(near,spread)],
                LeftLeg=[round(a+c*.7-4,1) for a,c in zip(near,spread)])


def _aims(table, landing, weight):
    """point fields from angles before he lands and the keys of LEGS from LANDS on."""
    return {bone: (angles+list(LEGS[bone][:landing]), weight) for bone,angles in table.items()}


def _mixed(value, key):
    """A pair eased by how far over he is, else the value itself."""
    if isinstance(value,tuple) and len(value)==2 and all(isinstance(v,(int,float)) for v in value):
        a, b = value
        return [round(a+(b-a)*w,3) for w in SHARE[key]]
    return value


def impaled(**fields):
    """A sub-boss with Kage's spear or yari through its head (Impaled, Finishers.cs): both knees give at once, its arms fall, and its head hangs on the shaft.

    The game draws the shaft (FinisherProp.cs) where the manifest says his head is. A pair eases as in falls: from standing to how the weapon hangs.
    """
    share = [.1,.5,.85,1,1]
    n = len(share)
    clip = dict(source='Pro Sword and Shield Pack/sword and shield death (2)', frames=[15,37,48,57,63], head='free', settle=False, stance_yaw=[44,38,32,30,30],
                ground=['foot','foot','body','body','body'],
                bend=dict(Neck=[-14,2,8,12,14], Spine=[-6,2,4,2,0]),
                point=dict(RightArm=([-80,-88,-94,-95,-95],[.4,.7,.9,.95,.95]), RightForeArm=([-60,-76,-84,-86,-86],[.4,.7,.9,.95,.95]),
                           LeftArm=([-70,-82,-88,-89,-89],[.4,.7,.9,.95,.95]), LeftForeArm=([-50,-70,-80,-82,-82],[.4,.7,.9,.95,.95])))
    for name, value in fields.items():
        pair = isinstance(value,tuple) and len(value)==2 and all(isinstance(v,(int,float)) for v in value)
        clip[name] = [round(value[0]+(value[1]-value[0])*w,2) for w in share] if pair else value
    assert all(len(v)==n for v in clip.values() if isinstance(v,list))
    return clip


def falls(death=None, launched=None, getup=None, loser=None, tilt=0, nod=0, sag=0, **fields):
    """The four clips.

    What he wears decides how he lies: tilt raises his shoulders off the deck by as many degrees about his hips, nod his head, for a big helmet or a
    mane, and sag lowers his legs for a seat that lies high.
    """
    on = lambda keys, more: tuple(keys[:1])+tuple(round(v+more,1) for v in keys[1:])
    body = {**TRUNK, 'Hips':on(TRUNK['Hips'],tilt), 'Neck':on(TRUNK['Neck'],nod)}
    limbs = {bone: keys if 'Foot' in bone else on(keys,-sag) for bone,keys in LEGS.items()}
    held = lambda key: {name:_mixed(v,key) for name,v in fields.items()}
    lie = {bone:keys[-1] for bone,keys in body.items()}
    # ---- knocked out where he stands: as the source has it until his knees would give, for the crouch the game takes from it, then the landing
    before = len(DEATH)-len(TRUNK['Hips'])
    down = dict(source=BACKWARD, frames=DEATH, head='free', ground=['foot' if f<50 else 'body' for f in DEATH], blend=[14],
                bend={bone:[0]*(before-1)+[keys[0]]+list(keys) for bone,keys in body.items()},
                point={bone:([keys[0]]*before+list(keys),[0]*(before-2)+[.5]+[1]*(len(DEATH)-before+1)) for bone,keys in {**limbs,**SIDE}.items()})
    # ---- off his feet: his chest thrown back, and over
    lag, spread = [0,14,18,18,17,15,13,11,10], [0,26,24,20,16,14,12,11,10]
    line = _legs(LAUNCH,lag,spread)
    fly = dict(rate=60, source=[(0,BACKWARD,2),(3,BACKWARD,10),(16,BACKWARD,13),(18,BACKWARD,LANDS)], frames=[0,2,4,6,8,10,12,14,16,18],
               head='free', ground='body', blend=[8],
               bend=dict(Hips=[-a for a in LAUNCH]+[body['Hips'][0]], Spine1=[0,0,2,4,6,8,10,12,13,body['Spine1'][0]],
                         Neck=[0,-6,-4,0,4,8,12,15,17,body['Neck'][0]]),
               point={**{bone:(angles+[limbs[bone][0]],[0,.5,.85]+[1]*7) for bone,angles in line.items()},
                      'RightFoot':([-20,-8,8,22,36,46,54,58,60,limbs['RightFoot'][0]],[0,.3,.6]+[1]*7),
                      'LeftFoot':([-10,8,24,38,50,58,64,68,70,limbs['LeftFoot'][0]],[0,.3,.6]+[1]*7),
                      # his arms are left behind the blow, and trail over him
                      'LeftArm':([0,-6,10,24,36,46,54,60,64,0],[0,.5,.9,.9,.9,.9,.9,.9,.8,0]),
                      'LeftForeArm':([0,14,26,36,44,52,58,64,68,0],[0,.5,.9,.9,.9,.9,.9,.9,.8,0]),
                      'RightArm':([0,-50,-26,-6,6,14,20,24,24,SIDE['RightArm'][0]],[0,.5,.9,.9,.9,.9,.9,.9,1,1]),
                      'RightForeArm':([0,-24,-4,12,22,28,32,32,24,SIDE['RightForeArm'][0]],[0,.5,.9,.9,.9,.9,.9,.9,1,1])})
    # ---- up from the last picture of Death: heels drawn in, over them, and up out of the crouch (as Kage's)
    leg = {bone:keys[-1] for bone,keys in limbs.items()}
    rise = dict(source=[(0,BACKWARD,92),(6,BACKWARD,74),(10,BACKWARD,57),(13,CROUCH,2),(20,CROUCH,17)], frames=[0,2,4,6,8,10,13,15,17,20],
                head='free', ground=['body']*6+['foot']*4, settle=True,
                bend={bone:[a,b,c]+[0]*7 for bone,(a,b,c) in dict(Hips=(lie['Hips'],10.5,11), Spine1=(lie['Spine1'],-12.9,-14), Neck=(lie['Neck'],8.6,-2)).items()},
                point={bone:([a,b,c]+[c]*7,[1,1,.55]+[0]*7) for bone,(a,b,c) in dict(
                    RightUpLeg=(leg['RightUpLeg'],14,40), RightLeg=(leg['RightLeg'],-32,-10), RightFoot=(leg['RightFoot'],40,40),
                    LeftUpLeg=(leg['LeftUpLeg'],24,48), LeftLeg=(leg['LeftLeg'],-45,-5), LeftFoot=(leg['LeftFoot'],35,40),
                    RightArm=(SIDE['RightArm'][-1],0,10), RightForeArm=(SIDE['RightForeArm'][-1],10,30)).items()})
    # ---- a finisher's: his head snaps back, he stands a breath, and goes over stiff as a tree on his heels
    lag, spread = [0,0,0,0,2,4,6,8,9,10,10,10], [30,30,30,30,30,30,29,27,24,20,16,12]
    line = _legs(TOPPLE,lag,spread)
    n = len(TOPPLE)
    topple = dict(source=[(0,BACKWARD,2),(2,BACKWARD,8),(4,BACKWARD,13),(22,BACKWARD,13),(24,BACKWARD,LANDS),(26,BACKWARD,72),(28,BACKWARD,82),(30,BACKWARD,84),
                          (32,BACKWARD,86),(34,BACKWARD,89),(36,BACKWARD,92)],
                  frames=[2*k for k in range(n+7)], head='free', ground=['foot']*(n-1)+['body']*8, blend=[n-1,n+1],
                  bend=dict(Hips=[-a for a in TOPPLE]+list(body['Hips']), Spine1=[0,0,0,0,0,2,3,4,6,8,10,12]+list(body['Spine1']), Neck=[0,-10,-14,-6,0,2,4,6,8,11,14,16]+list(body['Neck'])),
                  point={**{bone:(angles+list(limbs[bone]),[0,.1,.25,.4,.55,.7,.85]+[1]*12) for bone,angles in line.items()},
                         'RightFoot':([-30,-30,-30,-28,-24,-18,-10,2,16,32,46,58]+list(limbs['RightFoot']),[0]*4+[.2,.4,.6,.8]+[1]*11),
                         'LeftFoot':([-10,-10,-8,-4,0,6,14,24,36,48,58,66]+list(limbs['LeftFoot']),[0]*4+[.2,.4,.6,.8]+[1]*11),
                         'LeftArm':([-90,-70,-60,-62,-60,-50,-34,-14,8,28,44,54]+[0]*7,[0,.3,.4,.4,.5,.6,.7,.8,.85,.85,.8,.6]+[0]*7),
                         'LeftForeArm':([-60,-50,-40,-42,-40,-30,-14,6,26,42,54,60]+[0]*7,[0,.3,.4,.4,.5,.6,.7,.8,.85,.85,.8,.6]+[0]*7),
                         'RightArm':([-100,-96,-92,-92,-90,-82,-70,-54,-34,-14,6,18]+list(SIDE['RightArm']),[0,.2,.4,.5,.6,.7,.8,.85,.9,.9,.95]+[1]*8),
                         'RightForeArm':([-70,-60,-50,-50,-48,-42,-34,-22,-6,8,16,16]+list(SIDE['RightForeArm']),[0,.2,.4,.5,.6,.7,.8,.85,.9,.9,.95]+[1]*8)})
    out = {}
    for key, clip, own in (('Death',down,death),('Launched',fly,launched),('GetUp',rise,getup),('KnockOutLoser',topple,loser)):
        clip = {**clip,**held(key)}
        for name, value in (own or {}).items():
            clip[name] = {**clip[name],**value} if name in ('bend','point') and name in clip else value
        out[key] = {name:v for name,v in clip.items() if v is not None}
    return out
