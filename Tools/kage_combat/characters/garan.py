"""Garan, the Stormbroken, Act I's second sub-boss: a scarred giant under a fur mantle and broken iron, with horns, a rope
for a belt and a cleaver as long as his legs.

He fights with his fists and feet while the cleaver hangs on his back. As his second phase opens he takes it off his back
(garan.draw), and from then on it stays in his hands: every cut begins and ends in the armed stance, and the clips named
@storm are that stance, his steps, his guard and his falls with it. His models and his costume code are in garan_parts.py, which also
adds the clip fields palm, hands, roll and blows.
"""
from characters import breath

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/'
MAGIC = 'Pro Magic Pack/Standing '
CROSS, HOOK, UPPERCUT, ROUNDHOUSE = ('Unarmed/'+n for n in ('Cross Punch','Hook Punch','Uppercut','Roundhouse Kick'))
KICK = 'Unarmed/Standing Melee Attack Kick Ver. 1'
RUN = AXE+'unarmed run forward'
ROAR = AXE+'standing taunt battlecry'
DOWN = AXE+'standing melee attack downward'
CROUCH = AXE+'crouch to standing idle'
DISARM = AXE+'standing disarm over shoulder'
SLAM = MAGIC+'2H Magic Area Attack 01'
CLEAVE, WIDE, LOW = GREAT+'slash (2)', GREAT+'slash (3)', GREAT+'slash (5)'
FALLEN = 'Pro Sword and Shield Pack/sword and shield death (2)'
GUT = AXE+'standing react large gut'
CAST = GREAT+'casting'
REACH = MAGIC+'Block Start'

# From GaranPartSet and GaranPalette (sRGB), a step lighter where the ink would swallow them.
PAINT = dict(
    seam=(4,3,4), face=(26,20,20), skin=(72,57,53), scar=(134,100,90), white=(228,244,255), lash=(4,3,4),
    mane=(82,50,58), manelit=(131,84,82), manedark=(45,27,34),
    iron=(73,72,85), ironlit=(100,101,116), ironedge=(131,136,151), irondark=(36,34,43),
    fur=(98,88,97), furlit=(165,150,147), furdark=(60,54,68),
    horn=(179,148,116), hornlit=(242,213,163), hornshade=(121,89,77),
    rope=(153,107,75), ropelit=(210,167,117), ropedark=(91,52,43),
    cloth=(82,50,58), clothlit=(112,70,72), clothdark=(45,27,34), dark=(45,27,34),
    leather=(65,47,54), leatherdark=(36,26,31), sole=(52,42,46), ember=(255,106,82),
    steel=(88,98,115), steellit=(122,133,148), steeldark=(58,64,78), bevel=(189,202,208),
    brass=(151,114,84), brassdark=(96,70,54), grip=(65,47,54), griplit=(177,141,101))


def each(frames, **spans):
    """One value per exposure from {source time: value}, so a repeated drawing gets the same one. Between times it is eased."""
    out = {}
    for name,table in spans.items():
        keys = sorted(table.items())
        def at(f):
            if f<=keys[0][0]: return keys[0][1]
            for (a,u),(b,v) in zip(keys,keys[1:]):
                if f<=b: return u+(v-u)*(f-a)/(b-a)
            return keys[-1][1]
        out[name] = [round(at(f),2) for f in frames]
    return out


def clip(frames, bend=None, **fields):
    """A clip whose bends and other per-exposure fields are written as {source time: value}."""
    spec = dict(frames=frames)
    for name,value in fields.items():
        spec[name] = each(frames,x=value)['x'] if isinstance(value,dict) and name not in ('point','stand','blows') else value
    if 'point' in spec:
        spec['point'] = {bone:tuple(each(frames,x=v)['x'] if isinstance(v,dict) else v for v in aim) for bone,aim in spec['point'].items()}
    if bend:
        spec['bend'] = {bone:each(frames,x=v)['x'] if isinstance(v,dict) else v for bone,v in bend.items()}
    return spec


FISTS = dict(RightArm=(-104,.9),RightForeArm=(-52,.9),LeftArm=(-72,.8),LeftForeArm=(-12,.8))
PRONE, FLAT = [4,10,12,12], [-4,-24,-44,-44]      # his thighs up and his shins down, so that he lies flat on his chest
STOMP = (-46,-61,110,1)      # his right foot planted ahead and the left behind it: the bends of both thighs and shins
EQUIP = AXE+'unarmed equip over shoulder'
ARMED = GREAT+'idle'
LEAP = AXE+'standing melee run jump attack'
ROUND, SHINS = AXE+'standing melee attack 360 high', AXE+'standing melee attack 360 low'
# His left fist goes up and into the deck. The right hand keeps the cleaver behind him.
FIST = dict(LeftArm=({3:-40,8:60,15:96,28:-30,30:-34,41:-44,50:96,63:-30,65:-34,95:-50},{3:0,8:.7,15:.95,28:1,30:1,36:.7,41:.4,43:.5,50:.95,63:1,65:1,76:.4,90:0}),
            LeftForeArm=({3:0,8:110,15:128,28:-56,30:-60,41:-60,50:128,63:-56,65:-60,95:-40},{3:0,8:.7,15:.95,28:1,30:1,36:.7,41:.4,43:.5,50:.95,63:1,65:1,76:.4,90:0}),
            RightArm=({3:-60,8:-120,15:-130,30:-136,95:-90},{3:0,8:.7,15:.9,30:.9,36:.8,65:.9,76:.4,90:0}),
            RightForeArm=({3:-40,8:-130,15:-140,30:-150,95:-60},{3:0,8:.7,15:.9,30:.9,36:.8,65:.9,76:.4,90:0}))
# The leading boot comes back under his knee, so the fist lands ahead of it and is seen.
KNELT = dict(LeftUpLeg={15:0,28:26,30:28,36:14,43:0,50:0,63:26,65:28,76:8,86:0},LeftLeg={15:0,28:22,30:24,36:12,43:0,50:0,63:22,65:24,76:8,86:0},
             LeftFoot={15:0,28:-46,30:-50,36:-24,43:0,50:0,63:-46,65:-50,76:-14,86:0})
CHARGE = [0,3,3,3,3,3,3,3,6]+[8,11,14,17,20,23,26,29]*4+[8,11,14,17]

def armed(plain, **fields):
    """A clip of his with the cleaver in his hands."""
    return {**plain, **fields}


CLIPS = {
    # Low, wide and hunched, fists hanging.
    'Idle': dict(source=AXE+'unarmed idle', frames=breath(1,29), loop=True, pendulum=True, calm=.4, fps=12, cancel=0,
                 stand=dict(front=20, back=19, reach=.94), bend=dict(Spine=7), point=FISTS),
    'Walk': dict(source=AXE+'unarmed walk forward', frames=[1,7,13,19,24,30,36], loop=True, cancel=0, period=41, bend=dict(Spine=7)),
    'Run': dict(source=RUN, frames=[1,5,9,13,17,21], loop=True, cancel=0, period=24, bend=dict(Spine=16)),
    # Both forearms up in front of the horns.
    'Block': dict(source=CROSS, frames=[1,3,5,7], cancel=0, stand=dict(front=18, back=17, reach=.93, flat=True), bend=dict(Spine=[4,8,11,11]),
                  point=dict(RightArm=(0,1),RightForeArm=(70,1),LeftArm=(-14,1),LeftForeArm=(74,1))),
    'HitRecoil': dict(source=GUT, frames=[1,6,10,16,16,16,25,36,44], cancel=6, settle=True, stance_yaw=50),
    # Folds, goes down on his knees like a felled tree, and forward on his face with the cleaver on top of him.
    'Death': dict(source=FALLEN, frames=[1,8,15,15,38,50,50,84,92,97,103,103], head='free', dies=100, ground=['foot']*4+['body']*8,
                  bend=dict(Neck=[0,0,0,0,0,0,0,-6,-22,-38,-44,-44],RightUpLeg=[0]*8+PRONE,LeftUpLeg=[0]*8+PRONE,RightLeg=[0]*8+FLAT,LeftLeg=[0]*8+[0,-6,-14,-14])),
    # A stride low under the blow, his shoulder first and his arms in front of his face.
    'Roll': dict(source='Pro Magic Pack/Crouch Walk Forward', frames=[1,6,11,16,21,26], cancel=5, enter=True, settle=True, bend=dict(Spine=[10,24,30,30,22,8]),
                 point=dict(RightArm=(-24,.9),RightForeArm=(40,.95),LeftArm=(-14,.9),LeftForeArm=(52,.95))),
    # Lifted off his feet doubled over the blow. It ends on the pose Death holds as he pitches forward (95).
    'Launched': dict(source=[(0,GUT,6),(5,GUT,14),(12,GUT,18),(22,FALLEN,95)], frames=[0,4,8,13,18,22], head='free', ground='body', stance_yaw=[46,40,32,22,14,8],
                     bend=dict(Hips=[2,20,44,50,18,0],Neck=[0,-4,-14,-26,-32,-33],RightUpLeg=[0,0,0,0,2,7],LeftUpLeg=[0,0,0,0,2,7],RightLeg=[0,0,0,0,-4,-14],LeftLeg=[0,0,0,0,0,-3])),
    # Pushes himself up off the deck, gets his knees under him and stands.
    'GetUp': dict(source=[(0,FALLEN,103),(6,FALLEN,97),(12,FALLEN,91),(18,FALLEN,84),(26,CROUCH,1),(40,CROUCH,17)], frames=[0,5,10,15,20,26,33,40], 
                  head='free', ground=['body']*6+['foot']*2, settle=True, bend=dict(Neck=[-44,-40,-32,-14,-4,0,0,0],RightUpLeg=[12,11,6,0,0,0,0,0],LeftUpLeg=[12,11,6,0,0,0,0,0],RightLeg=[-44,-26,-8,0,0,0,0,0],LeftLeg=[-14,-8,-2,0,0,0,0,0])),
    # Down on one knee with both fists on the deck, his head hanging.
    'Kneel': dict(source=[(0,CROUCH,14),(8,CAST,115),(14,CAST,112)], frames=[0,5,10,14], head='free', settle=False, 
                  stance_yaw=38, ground=['foot']+['body']*3, bend=dict(Neck=[0,10,20,24],LeftUpLeg=[0,10,23,24],LeftLeg=[0,-10,-23,-24])),

    # ---- fists and feet: the cleaver stays on his back
    'garan.stormFist': clip([5,12,12,19,19,19,19,19,19,19,22,27,30,33,33,33,33,33,42,42,52,64], source=DOWN, kind='palm', strikes=[11], cancel=17, limb=('RightHand',.8),
                            bend=dict(Spine={19:0,27:10,30:20,33:22,48:8,64:0})),
    # Right, left, right, left with open hands, walking him forward.
    'garan.tsuppari': clip([12,20,24,24,24,24,26,35,35,42,46,46,42,35,35,42,46,46,46,46,52,52,57,57,61], source=CROSS, kind='palm', strikes=[7,10,13,16], cancel=19, palm='both',
                           blows={0:('RightHand',.9),46:('LeftHand',.9)}, chest_yaw={12:50,24:70,35:-25,42:26,46:52,61:45}, stance_yaw={12:46,24:50,35:10,46:40,61:48},
                           bend=dict(Spine={12:10,24:24,35:14,46:14,61:4},LeftArm={35:0,42:-10,46:-60,52:-10,61:0},LeftForeArm={35:0,42:0,46:80,52:0})),
    # Coiled, then horns first behind both forearms. The bull rush lasts as long as the move's one long hit.
    'garan.charge': clip(CHARGE, source=[(0,CROSS,14),(3,CROSS,22),(6,RUN,1),(30,RUN,25)], kind='palm', strikes=list(range(9,45,2)), cancel=45, settle=False,
                         limb=('RightForeArm',.9), point=dict(RightArm=(-22,.9),RightForeArm=(24,.95),LeftArm=(-16,.9),LeftForeArm=(36,.95)), bend=dict(Spine={0:6,3:10,6:22,8:32,29:32})),
    'garan.chargeStop': clip([32,32,32,40,40,40,50,50,60], enter=False, source=HOOK, kind='palm', strikes=[1], cancel=4, limb=('RightArm',.5), bend=dict(Spine={32:16,50:8,60:0})),
    # Takes hold, heaves him overhead, turns round with him and slams him down behind.
    'garan.clinch': clip([2,5,7,7,7,7,10.5,16,18,20,23,25,28,28,34,42,50], moves=['throw'],
                         source=[(0,REACH,4),(7,REACH,15),(9,REACH,16),(16,CAST,31),(20,CAST,50),(25,CAST,72),(28,CAST,78),(40,CAST,122),(50,CAST,140)],
                         kind='palm', strikes=[3], cancel=14, limb=[('RightHand',.8),('LeftHand',.8)], palm='both', ground=['foot']*11+['body']*4+['foot']*2,
                         yaw={10.5:0,16:20,18:70,20:125,23:170,25:180,28:180,34:120,42:40,50:0}),
    'garan.clinchWhiff': clip([2,5,5,7,9,9,16,16,24], moves=['throwWhiff'], source=[(0,REACH,4),(7,REACH,15),(9,REACH,16),(24,REACH,2)],
                              kind='palm', strikes=[3], cancel=6, limb=[('RightHand',.8),('LeftHand',.8)], palm='both', bend=dict(Spine={5:4,7:14,9:20,24:4})),
    # Left fist, right palm, right shin.
    'garan.gedanCombo': clip([0,4,4,4,8,8,10,12,12,16,18,21,21,24,24,32,32,40],
                             source=[(0,CROSS,10),(4,CROSS,22),(8,CROSS,46),(12,CROSS,35),(16,KICK,13),(20,KICK,19),(24,KICK,26),(40,KICK,50)],
                             kind='palm', strikes=[4,7,11], cancel=14, blows={0:('LeftHand',.9),12:('RightHand',.9),16:('RightFoot',.6)}, palm=['none']*7+['right']*2+['none']*9,
                             chest_yaw={0:50,4:20,8:52,12:-25,16:30,21:60,40:45}, stance_yaw={0:48,4:40,8:42,12:10,16:20,21:40,40:48},
                             bend=dict(Spine={0:4,8:12,12:12,16:4,21:0},LeftArm={4:0,8:-60,12:0},LeftForeArm={4:0,8:80,12:0},RightUpLeg={16:0,21:42,24:36,30:0})),
    # A roar with the knee as high as his chest, and the whole of him comes down behind the foot.
    'garan.shikoStomp': clip([0,3,6,9,9,9,13,13,13,13,13,13,13,13,22,22,30],
                             source=[(0,ROAR,4),(4,ROAR,23),(10,ROAR,28),(13,ROAR,7),(17,ROAR,6),(30,ROAR,1)], kind='kick', strikes=[6], cancel=12, limb=('RightFoot',.6),
                             bend=dict(RightUpLeg={0:0,5:-60,8:-122,10:-127,13:STOMP[0],17:STOMP[0],26:0},RightLeg={0:0,5:50,8:64,10:66,13:STOMP[1],17:STOMP[1],26:0},RightFoot={10:0,13:106,17:106,26:0},
                                       LeftUpLeg={10:0,13:STOMP[2],17:STOMP[2],26:0},LeftLeg={10:0,13:STOMP[3],17:STOMP[3],26:0},LeftFoot={10:0,13:-50,17:-50,26:0})),
    'garan.brokenPalm': clip([12,12,22,22,22,22,27,32,34,34,34,34,42,42,54,66], moves=['garan.palm'], source=HOOK, kind='palm', strikes=[7], cancel=12, limb=('RightHand',.9), palm='right',
                             bend=dict(Spine={22:0,32:10,36:10,50:0})),
    # A heel to the shin, then both fists from over his head.
    'garan.hammerDrop': clip([0,3,6,6,9,9,12,16,20,20,20,25,27,29,29,38,48],
                             source=[(0,KICK,10),(6,KICK,16),(9,KICK,19),(12,KICK,26),(20,SLAM,32),(25,SLAM,39),(29,SLAM,41),(48,SLAM,64)],
                             kind='palm', strikes=[4,11], cancel=14, ground=['foot']*11+['body']*5+['foot'], blows={0:('RightFoot',.6),16:[('RightHand',.8),('LeftHand',.8)]},
                             bend=dict(RightUpLeg={3:0,9:40,12:30,16:0},RightArm={20:0,25:-24,29:-10,38:0},LeftArm={20:0,25:-24,29:-10,38:0})),
    'garan.faultSteps': clip([0,3,5,9,9,12,12,12,5,9,9,9,12,12,12,12,12,20,20,30],
                             source=[(0,ROAR,4),(5,ROAR,24),(9,ROAR,28),(12,ROAR,7),(30,ROAR,1)], kind='kick', strikes=[5,12], cancel=15, limb=('RightFoot',.6),
                             bend=dict(RightUpLeg={0:0,5:-90,9:-127,12:STOMP[0],20:0},RightLeg={0:0,5:50,9:66,12:STOMP[1],20:0},RightFoot={9:0,12:106,20:0},
                                       LeftUpLeg={9:0,12:STOMP[2],20:0},LeftLeg={9:0,12:STOMP[3],20:0},LeftFoot={9:0,12:-50,20:0})),
    'garan.gateLift': clip([5,10,10,10,12,15,18,20,20,20,29,29,35,41], moves=['garan.lift'], source=UPPERCUT, kind='palm', strikes=[5], cancel=9, limb=('LeftHand',.9),
                           stance_yaw={5:25,10:21,12:36,15:52,18:68,20:74,29:66,35:49,41:48}, chest_yaw={5:13,10:-4,12:20,15:52,18:72,20:78,29:68,35:34,41:42},
                           bend=dict(Spine={10:6,12:12,15:15,18:2,24:0},LeftArm={12:0,15:-25,18:0},LeftForeArm={12:0,15:30,18:0})),
    # The roundhouse, brought down to his shins.
    'garan.ironReap': clip([12,12,21,21,21,25,29,33,33,37,37,42,48,60,60,76], source=ROUNDHOUSE, kind='kick', strikes=[6], cancel=11, limb=('RightFoot',.8),
                           bend=dict(RightUpLeg={17:0,21:6,25:34,29:66,33:62,37:34,42:0})),

    # A straight right, then a left from the hip up under the chin.
    'garan.seiken': clip([0,6,6,10,10,13.5,17,17,22,25,27,27,36,48], source=[(0,CROSS,12),(6,CROSS,24),(10,CROSS,35),(17,UPPERCUT,10),(27,UPPERCUT,20),(48,UPPERCUT,41)],
                         kind='palm', strikes=[3,8], cancel=11, blows={0:('RightHand',.9),17:('LeftHand',.9)},
                         stance_yaw={0:46,6:50,10:10,17:21,22:44,25:66,27:72,36:64,48:48}, chest_yaw={0:50,6:70,10:-25,17:-5,22:44,25:70,27:76,36:66,48:42},
                         bend=dict(Spine={0:4,6:24,10:14,17:6,19:12,22:15,25:2,31:0},LeftArm={19:0,22:-25,25:0},LeftForeArm={19:0,22:30,25:0})),

    # Kage is under his guard: he sinks with his arm folded across him, holds it, and drives elbow and shoulder through him off his back leg.
    'garan.shoulder': clip([0,4,8,8,8,16,20,20,28,36,46], source=[(0,CROSS,12),(8,CROSS,22),(16,'Polearm/Bayonet Stab',33),(20,'Polearm/Bayonet Stab',37),(34,'Polearm/Bayonet Stab',50),(46,CROSS,10)], kind='palm', strikes=[5], cancel=9, limb=('RightArm',1.),
                           stance_yaw={0:46,8:34,16:16,20:14,34:40,46:48}, chest_yaw={0:50,8:66,16:4,20:0,34:36,46:50}, bend=dict(Spine={0:6,8:-6,16:20,20:24,34:12,46:6}),
                           point=dict(RightArm=({0:-104,8:-124,16:-6,20:-4,34:-70,46:-104},{0:.8,8:.95,16:.98,20:.98,34:.7,46:.9}),RightForeArm=({0:-52,8:44,16:164,20:166,34:30,46:-52},{0:.8,8:.95,16:.98,20:.98,34:.7,46:.9}),
                                      LeftArm=({0:-72,8:-60,16:-120,20:-124,34:-90,46:-72},{0:.7,8:.8,16:.85,20:.85,34:.6,46:.8}),LeftForeArm=({0:-12,8:30,16:-60,20:-62,34:-20,46:-12},{0:.7,8:.8,16:.85,20:.85,34:.6,46:.8}))),
    'cleaver.kick': clip([13,17,17,20,22,22,28,36,45], moves=['garan.gateKick'], source=KICK, kind='kick', strikes=[3], cancel=6, limb=('RightFoot',.8)),
    'cleaver.lowKick': clip([13,17,17,20,22,22,28,36,45], moves=['garan.shin'], source=KICK, kind='kick', strikes=[3], cancel=6, limb=('RightFoot',.8), bend=dict(RightUpLeg={16:0,20:36,22:36,36:0})),

    # ---- the cleaver off his back, once and for all: his hand over his shoulder, the weight of it swung round, and a roar
    'garan.draw': clip([1,7,13,19,24,28,32,35,39,43,47,51,51,51,57,63,69,75,81,88,95], source=[(1,EQUIP,1),(26,EQUIP,26),(51,EQUIP,51),(63,ROAR,20),(75,ROAR,32),(95,ARMED,1)],
                       kind='none', strikes=[11], cancel=18, stance='storm', settle=True, blade={1:244,32:244,36:190,40:120,44:64,51:24,63:58,75:62,95:36}, carry=['back']*6+['hand']*15,
                       hands=['right']*11+['both']*10, bend=dict(Spine={1:4,51:14,57:10,66:-10,78:-8,95:5})),
}
# Kage's knockout finisher lands (FinisherDirector): the head snaps back, the knees go and he drops onto his back. The boxers'
# take of FinisherKnockoutBlow; the roll over the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                          ground=['foot']*7+['body']*7, blend=[10])

# ---- with the cleaver in his hands ----------------------------------------------------------------------------------
CLIPS.update({
    # Wide and low, the cleaver out in front of him.
    'Idle@storm': dict(source=ARMED, frames=breath(1,31), loop=True, pendulum=True, calm=.6, fps=12, cancel=0, blade=[36]*32,
                       stand=dict(front=21, back=20, reach=.93), bend=dict(Spine=6)),
    'Walk@storm': dict(source=GREAT+'walk', frames=[1,7,13,19,25,31,36], loop=True, cancel=0, period=41, blade=[38,40,41,40,38,39,40], bend=dict(Spine=8)),
    # Bent forward, dragging it behind him.
    'Run@storm': armed(CLIPS['Run'], blade=[196,198,200,198,196,198], hands='right', bend=dict(Spine=20)),
    # The flat of it across him like a door.
    'Block@storm': dict(source=GREAT+'blocking', frames=[1,3,5,7], cancel=0, blade=[40,62,84,88], stand=dict(front=19, back=18, reach=.92), bend=dict(Spine=[6,8,10,10])),
    'HitRecoil@storm': armed(CLIPS['HitRecoil'], blade=[34,10,-8,-16,-16,-16,0,20,34], hands='right'),
    'Roll@storm': armed(CLIPS['Roll'], blade=[60,150,178,184,170,80], hands='right', point=dict(LeftArm=(-14,.9),LeftForeArm=(52,.95))),
    'Death@storm': armed(CLIPS['Death'], blade=[34,20,6,6,-14,-22,-22,-6,0,2,2,2], hands='right'),
    'Launched@storm': armed(CLIPS['Launched'], blade=[30,44,52,40,14,0], hands='right'),
    'GetUp@storm': armed(CLIPS['GetUp'], blade=[2,0,-4,-8,-10,10,28,36], hands=['right']*5+['both']*3),
    'Kneel@storm': armed(CLIPS['Kneel'], blade=[30,14,2,0], hands='right'),
    # Flung over his head as he goes down on his back.
    'KnockOutLoser@storm': armed(CLIPS['KnockOutLoser'], blade=[34,44,50,40,30,20,14,20,40,80,130,160,172,176], hands='right'),
})
CUTS = {
    # A step, and down across him.
    'cleaver.hack': clip([3,7,8,8,11,15,20,28,38], moves=['garan.hew'], source=[(0,ARMED,1),(8,CLEAVE,23),(23,CLEAVE,38),(38,ARMED,1)],
                         kind='slash', strikes=[4], cancel=6, blade={0:36,4:90,8:130,11:-3,15:-36,20:-30,28:4,38:36}, chest_yaw={0:43,8:36,11:10,15:0,20:5,28:24,38:43}),
    # Level, from behind his hip to right across the front of him.
    'cleaver.hack2': clip([2,6,8,8,14,17,17,25,32,40,50], moves=['garan.arc'], source=[(0,ARMED,1),(6,WIDE,19),(18,WIDE,31),(25,WIDE,38),(50,ARMED,1)],
                          kind='spin', strikes=[4], cancel=7, blade={0:36,6:8,8:0,14:12,17:4,25:20,40:34,50:36}, weapon_yaw={0:0,6:172,8:180,14:0,50:0}, chest_yaw={0:43,6:-95,8:-90,14:-5,17:8,25:33,50:43}),
    'cleaver.overhead': clip([2,4,5,5,5,5,6.5,8,12,15,15,15,26,33,41,51], moves=['garan.fall'], source=[(0,ARMED,1),(5,GREAT+'slash',17),(26,GREAT+'slash',38),(51,ARMED,1)],
                             kind='slash', strikes=[7], cancel=12, bend=dict(Spine={5:0,8:22,15:8,26:0},RightArm={6.5:0,8:-13,12:0},LeftArm={6.5:0,8:-13,12:0}),
                             blade={0:36,4:140,5:150,6.5:70,8:0,12:-30,15:-34,18:-24,26:10,33:26,51:36}, chest_yaw={0:43,5:29,6.5:0,8:5,12:0,18:0,26:6,51:43}),
    # Dragged low behind him, then ripped up through everything in front.
    'cleaver.slam': clip([3,8,11,11,11,17,20,22,23,23,23,29,33,41,51], moves=['garan.rend'], source=[(0,ARMED,1),(8,CLEAVE,41),(33,CLEAVE,66),(51,ARMED,1)],
                         kind='slash', strikes=[6], cancel=10, blade={0:36,8:212,11:212,17:250,20:375,22:410,23:440,26:470,29:480,33:460,41:416,51:396}, roll={0:0,8:180,29:180,41:0},
                         chest_yaw={0:43,8:-100,11:-100,17:-60,20:0,22:4,23:6,29:92,33:100,41:60,51:43}),
    # The same answer with the iron in his hands: drawn back over his shoulder, and the pommel rammed into Kage's chest.
    'garan.pommel': clip([0,4,8,8,8,16,20,20,28,36,46], source=[(0,ARMED,1),(8,'Polearm/Bayonet Stab',19),(16,'Polearm/Bayonet Stab',33),(20,'Polearm/Bayonet Stab',37),(34,'Polearm/Bayonet Stab',50),(46,ARMED,1)],
                         kind='palm', strikes=[5], cancel=9, limb=('RightHand',.8), blade={0:36,4:110,8:166,16:186,20:188,28:150,36:80,46:36}, chest_yaw={0:43,8:56,16:10,20:6,34:30,46:43}, bend=dict(Spine={0:5,8:-4,16:16,20:20,34:10,46:5}),
                         point=dict(RightArm=({0:-80,8:-150,16:-12,20:-8,34:-60,46:-80},{0:0,8:.9,16:.95,20:.95,34:.4,46:0}),RightForeArm=({0:0,8:60,16:-2,20:0,34:0,46:0},{0:0,8:.9,16:.95,20:.95,34:.4,46:0}))),
    'cleaver.lowHack': clip([2,6,8,8,12,15,22,30,40], moves=['garan.hamstring'], source=[(0,ARMED,1),(6,LOW,10),(18,LOW,22),(40,ARMED,1)], kind='low', strikes=[4], cancel=6,
                            blade={0:36,6:-25,8:-32,12:-9,15:-5,22:4,30:26,40:36}, weapon_yaw={0:0,6:180,8:180,12:0,40:0}, chest_yaw={0:43,6:12,8:-9,12:0,15:5,22:20,40:43}),
    # The same level cut, carried round and up over his horns, and down on the deck.
    'garan.storm': clip([2,6,8,8,14,17,21,28,28,28,29.5,31,35,38,38,48,55,63,73],
                        source=[(0,ARMED,1),(6,WIDE,19),(18,WIDE,31),(28,GREAT+'slash',17),(41,GREAT+'slash',30),(48,GREAT+'slash',37),(73,ARMED,1)],
                        kind='slash', strikes=[4,11], cancel=16, bend=dict(Spine={28:0,31:22,38:8,48:0},RightArm={29.5:0,31:-13,35:0},LeftArm={29.5:0,31:-13,35:0}),
                        blade={0:36,6:8,8:0,14:12,17:4,21:70,28:150,29.5:70,31:0,35:-30,38:-34,48:8,63:30,73:36}, weapon_yaw={0:0,6:172,8:180,14:0,73:0},
                        chest_yaw={0:43,6:-95,8:-90,14:-5,17:8,21:12,28:29,29.5:0,31:5,35:0,41:0,48:6,73:43}),
    # He sinks with it behind him, leaps, and the cleaver comes down first. The game gives the height.
    'garan.fallingGate': clip([3,8,8,8,8,14,20,25,29,32,35,40,42,42,42,42,42,46,52,57,62,67,71,75], source=[(0,ARMED,1),(8,LEAP,22),(30,LEAP,44),(52,LEAP,66),(75,ARMED,1)],
                              kind='slash', strikes=[11], cancel=19, blade={0:36,8:200,14:178,20:160,32:146,35:104,40:-2,42:-23,46:-20,57:4,75:36},
                              ground=['foot']*5+['body']*13+['foot']*6, head='level'),
    # Two whole turns: through the middle, and then along the deck.
    'garan.tempest': clip([3,9,12,12,15,21,25,27,31,36,39,55,57,57,57,62,69,74,79,83,86,88],
                          source=[(0,ARMED,1),(9,ROUND,14),(27,ROUND,32),(36,SHINS,13),(69,SHINS,46),(88,ARMED,1)], kind='spin', strikes=[6,11], cancel=16,
                          blade={0:36,9:4,12:0,21:0,25:6,27:2,36:-8,39:-8,55:-10,57:-10,69:4,79:26,88:36}, weapon_yaw={0:0,9:168,12:190,15:214,21:256,25:345,27:372,31:475,36:530,39:545,55:720,88:720},
                          head_yaw={0:2,9:87,12:130,15:182,21:257,25:347,27:358,31:362,88:362}),

    # ---- the ground
    'garan.faultFist': clip([3,8,15,15,15,15,28,30,30,30,30,35,41,47,53,58], source=[(0,ARMED,1),(8,SLAM,23),(15,SLAM,30),(30,SLAM,45),(41,SLAM,56),(58,ARMED,1)],
                            kind='palm', strikes=[6], cancel=12, limb=('LeftHand',.9), hands='right', blade={0:36,8:140,15:166,28:172,30:172,41:120,53:44,58:36},
                            ground=['foot']*6+['body']*5+['foot']*5, point=FIST, bend=dict(Spine={3:4,15:-8,28:26,30:30,35:26,47:8,58:5}, **KNELT)),
    'garan.walkingFaults': clip([3,8,15,15,15,15,28,30,30,36,43,50,50,50,63,65,65,65,65,70,76,81,86,91,95],
                                source=[(0,ARMED,1),(8,SLAM,23),(15,SLAM,30),(30,SLAM,45),(36,SLAM,51),(43,GREAT+'walk',10),(50,SLAM,30),(65,SLAM,45),(76,SLAM,56),(95,ARMED,1)],
                                kind='palm', strikes=[6,14], cancel=20, limb=('LeftHand',.9), hands='right', blade={0:36,8:140,15:166,28:172,50:166,63:172,65:172,76:120,88:44,95:36},
                                ground=['foot']*6+['body']*3+['foot']*5+['body']*6+['foot']*5, point=FIST,
                                bend=dict(Spine={3:4,15:-8,28:26,30:30,36:20,43:4,50:-8,63:26,65:30,70:26,81:8,95:5}, **KNELT)),
    # Both fists over his horns with the cleaver in the right one, and all of him into the deck.
    'garan.quake': clip([3,9,17,24,24,24,24,24,24,27,37,39,39,39,39,39,39,43,48,54,61,68,75], source=[(0,ARMED,1),(14,SLAM,20),(24,SLAM,30),(39,SLAM,45),(50,SLAM,56),(75,ARMED,1)],
                        kind='palm', strikes=[10], cancel=18, limb=[('RightHand',.8),('LeftHand',.8)], hands='right', blade={0:36,14:120,24:136,37:168,39:170,50:110,64:40,75:36},
                        ground=['foot']*10+['body']*9+['foot']*4, bend=dict(RightArm={24:0,31:-24,37:-12,48:0},LeftArm={24:0,31:-24,37:-12,48:0})),
}
CLIPS.update({key:dict(cut,stance='storm') for key,cut in CUTS.items()})

CHARACTER = dict(
    id='Garan',
    size=1.07*1.35,     # against Kage, who is 1.07
    canvas=1.6,         # the cleaver
    game='garan',
    sub_boss=True,
    out='garan-render',
    dest='Roster/Garan',
    manifest='garan_anims.json',
    clips=CLIPS,
    dress=('characters.garan_parts','GaranCostume'),
    weapon=dict(model='cleaver', hilt=(7,0), tip=(61.5,-1), hold=(-11.5,8), sling=dict(at=(-1,14,6), along=(.12,.14,-.98))),
    portrait=(.06,-.004,.0),
    paint=PAINT,
    head=dict(face='face', hair='mane', crest='brow', offset=(0,-2.2,-1.6)),
    limbs=dict(boot='boot', thigh=7.9, shin=5.5, sleeve=4.8, forearm=4.4),
    pads=dict(Hips=10.5, Spine1=9.5, Spine2=11, Head=8, RightLeg=7, LeftLeg=7),
)
