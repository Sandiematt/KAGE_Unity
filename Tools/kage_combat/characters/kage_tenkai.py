"""Kage with Tenkai, the split heaven: Kuro, black, in his right hand and Shiro, white, in his left (kage_tenkai_parts.py). Two great swords, and he moves as if he
had all the time there is. What is quick about him is the rift.

He stands with one line through him: the black one up behind his shoulder, the white one down before his knee. Kuro is the Weapon button's, heavy and
from above; Shiro is the Punch button's, level and far; played in turn, the two end together.
off_blade, off_yaw and off_roll are the white one's.

How the blades lie in the attacks comes from the wrists of the takes: in the Mixamo hand the blade runs along +X of the right one and along -X of the left one.
A blade that goes round keeps counting (128 and 488 are the same line), so that it is drawn the way it goes.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
KURO, SHIRO = 128, -48      # the two of the stance
CARRY = dict(RightArm=(-158,.92), RightForeArm=(74,.92), LeftArm=(-46,.92), LeftForeArm=(-2,.92))
OPEN = dict(front=27, back=28, reach=.93, flat=True)
BRACED = dict(front=26, back=28, reach=.92, flat=True)

# How the two go over with him and come to rest (moves_body.py)
FALLS, OFF_FALLS = laid(KURO,3), laid(SHIRO,0,fling=30)


def arms(weights, right=None, left=None):
    """The arms of the stance, a share of the way at each exposure. right and left: shares of their own for one of them."""
    return {bone:([angle]*len(weights),[round(w*full,3) for w in ((right if 'Right' in bone else left) or weights)]) for bone,(angle,full) in CARRY.items()}


CLIPS = {
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], blade=[128,128,129,130,130,129,129,128], off_blade=[-48,-48,-47,-46,-46,-47,-47,-48],
                 loop=True, fps=12, cancel=0, blend=[3,7], stand=OPEN, bend=dict(Spine=8), point=CARRY),
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, blade=[128,129,130,130,129,128,128,129,130,130,129],
                 off_blade=[-48,-49,-50,-49,-48,-47,-48,-49,-50,-49,-48], loop=True, fps=12, cancel=0, bend=dict(Spine=8), point=CARRY),
    # both streaming out behind him, the black one over his shoulder
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], blade=[156,154,153,155,156,154,153,155], off_blade=[192,194,195,193,192,194,195,193],
                loop=True, cancel=0, bend=dict(Spine=12), point=dict(RightArm=(-160,.92), RightForeArm=(96,.9), LeftArm=(-138,.92), LeftForeArm=(-158,.9))),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], blade=[140,141,142,143,143,142,141,140], off_blade=[-22,-21,-20,-20,-20,-20,-21,-22],
                   loop=True, fps=12, cancel=0, point=CARRY),
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,22,25], blade=[128,140,156,152,140,126,128], off_blade=[-48,-70,-104,-100,-74,-46,-48], cancel=1,
                 point=arms([1,.9,.8,.8,.8,.9,1])),
    # The two crossed before him, from his brow to his knee
    'Block': dict(source=SHIELD+'block idle', frames=[1,8,15,22], blade=[104,74,64,62], off_blade=[20,88,112,116], cancel=0, stand=BRACED, bend=dict(Spine=4),
                  point=dict(RightArm=(-44,.94), RightForeArm=(18,.94), LeftArm=(-62,.94), LeftForeArm=(24,.94))),
    'Parry': dict(source=SHIELD+'block', frames=[16,15,13,11,8,6], blade=[62,38,16,28,48,62], off_blade=[116,136,156,146,128,116], cancel=3, stand=BRACED, bend=dict(Spine=[4,-4,-8,-4,2,4]),
                  point=dict(RightArm=([-44,-34,-26,-32,-40,-44],.94), RightForeArm=([18,30,40,32,22,18],.94), LeftArm=([-62,-40,-20,-34,-54,-62],.94), LeftForeArm=([24,50,74,60,34,24],.94))),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], blade=[128,146,160,154,140,128], off_blade=[-48,-20,2,-8,-34,-48], cancel=4, settle=True,
                      stand=dict(front=26, back=28, reach=.93), point=arms([1,.6,.5,.5,.7,1])),
    'BackStep': approved('BackStep',[128,134,140,142,140,134,130,128],arms([1]*8),off_blade=[-48,-40,-30,-26,-30,-38,-44,-48],moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms([1,.75,.45,.2]+[0]*16),off_blade=OFF_FALLS['Death']),
    'Launched': approved('Launched',FALLS['Launched'],off_blade=OFF_FALLS['Launched']),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms([0]*6+[.25,.55,.85,1]),off_blade=OFF_FALLS['GetUp']),
    # the white one turned back along his forearm, and the knife thrown past it
    'Kunai': approved('Kunai',[128]*5,dict(RightArm=(-158,.92), RightForeArm=(74,.92)),off_blade=[190,200,204,200,250],moves=['kunai'],stand=OPEN),

    # Each stroke of these has four exposures of windup, the last two nearly one pose, and four of what comes after: two great swords do not hurry. Only the rift is quick.
    # ---------------------------------------------------------------- Weapon: Kuro, from above and from behind
    # Black Cut: the rear foot comes through, and Kuro from behind his shoulder with all of him behind it
    'tenkai.check': dict(source=[(0,SHIELD+'attack (2)',11),(10,SHIELD+'attack (2)',21),(20,SHIELD+'idle',1)], kind='slash', frames=[0,1.5,3,3.8,7,8.4,9.2,9.9,14,20], strikes=[4], cancel=7,
                         blade=[128,160,196,206,52,-4,-34,-42,40,128], off_blade=[-48,-72,-110,-126,-160,-168,-166,-158,-100,-48], point=arms([.3]+[0]*7+[.5,.92])),
    # Nightfall: drawn back to the full length of his arm, and the whole of the black one through him while the white one goes back
    'tenkai.night': dict(source=AXE+'melee attack horizontal', kind='slash', frames=[6,11,15,17,27,29.5,31,33,39,54], strikes=[4], cancel=7, enter=False,
                         blade=[128,164,200,208,34,-16,-36,-38,20,128], off_blade=[-48,-58,-68,-74,-150,-172,-174,-166,-110,-48], bend=dict(Spine=[0,-7,-14,-17,14,21,21,17,6,0]), point=arms([.3]+[0]*7+[.5,.92])),
    # Overhead Breach: bent back like a bow with the two far behind his head, off both feet, and down over a long lunge with all of him, one across the other, to the deck
    'tenkai.breach': dict(source=GREAT+'high spin attack', kind='slash', frames=[17,20,22.5,24,28,31,36,39,42,48,55], strikes=[5], cancel=8, blow='both', enter=False, ground=['foot','foot','foot','foot',8]+['foot']*6,
                          bend=dict(Hips=[4,-2,-8,-11,-14,6,28,28,25,12,0], Spine=[8,-4,-15,-20,-26,4,28,28,25,14,6]),
                          blade=[170,190,204,211,207,70,-13,-25,-29,-16,128], off_blade=[60,118,172,190,192,58,-19,-31,-37,-44,-48], point=arms([0]*9+[.45,.92])),
    # Long Thrust: Kuro laid level by his cheek and driven out over a deep lunge, Shiro flung back
    'tenkai.lunge': dict(source=[(0,SHIELD+'attack (3)',14),(13,SHIELD+'attack (3)',27),(24,SHIELD+'idle',1)], kind='thrust', frames=[0,2,4.5,5.5,9,11,12,13,18,24], strikes=[4], cancel=7,
                         blade=[128,64,18,10,0,-6,-6,-4,50,128], off_blade=[-48,-90,-132,-144,-172,-178,-176,-170,-110,-48], point=arms([.3]+[0]*7+[.5,.92])),
    # Low Draw: down on the knee he slides on, and Kuro level round him just over the deck
    'tenkai.draw': dict(source=GREAT+'slide attack', kind='low', frames=[25,28,31,32.5,37,40,42,44,49,56], strikes=[4], cancel=7,
                        blade=[52,22,0,-8,-14,-7,-4,6,70,128], weapon_yaw=[180,184,182,180,4,0,-8,-10,-4,0], off_yaw=0, off_blade=[-48,-36,-22,-16,-100,-150,-162,-164,-110,-48], point=arms([.3]+[0]*7+[.5,.92])),
    # Vertical Split: both from behind his heels, straight up through him
    'tenkai.rise': dict(source=GREAT+'slash (4)', kind='slash', frames=[13,16,18.5,20,23,27,31,36,43,50], strikes=[4], cancel=7, blow='both',
                        blade=[128,180,236,256,346,430,464,476,486,488], roll=[0,70,140,180,180,180,180,150,60,0], off_blade=[312,276,254,250,316,412,450,450,380,312], off_roll=[0,70,140,180,180,180,180,150,60,0],
                        point=arms([.3]+[0]*7+[.5,.92])),

    # ---------------------------------------------------------------- Punch: Shiro, level and far, and his feet with it
    # White Draw: from behind his hip, level, all the way across
    'tenkai.white': dict(source=GREAT+'slash (3)', kind='slash', frames=[8,13,19,21,29,32,33.5,35,41,50], strikes=[4], cancel=7, blow='off',
                         blade=[128,138,148,152,160,166,166,160,140,128], off_blade=[-132,-84,-30,-14,2,-4,-6,-4,-22,-48], off_yaw=[180,186,190,192,6,-16,-30,-34,-14,0], bend=dict(Spine=[0,-6,-11,-14,15,20,20,15,6,0]), point=arms([.3]+[0]*7+[.5,.92])),
    # Rising Split: Shiro follows up from behind him through the knee, over the other foot, and Kuro goes round behind
    'tenkai.split': dict(source=SHIELD+'attack (3)', kind='slash', frames=[27,29,31.5,32.5,36,38,39.5,41.5,45,51], strikes=[4], cancel=7, blow='off', enter=False,
                         blade=[-40,-70,-112,-124,-166,-180,-190,-200,-222,-232], off_blade=[204,222,258,272,376,424,438,440,380,312], off_roll=[0,80,160,180,180,180,180,180,90,0], point=arms([0]*7+[.2,.6,.92])),
    # White Horizon: once right round with the two at the length of his arms, and the white one lands. Held back, the air is torn where it went
    'tenkai.horizon': dict(source=AXE+'melee attack 360 high', kind='spin', frames=[13,16,20,21,34.5,37,39,42,46,53], strikes=[4], cancel=7, blow='off', enter=False, bend=dict(Spine=[4,0,-6,-9,10,14,14,10,4,0]),
                           blade=[10,8,6,6,8,10,12,20,40,52], weapon_yaw=[120,70,4,-6,-174,-186,-200,-206,-192,-180], off_blade=[0,-6,-10,-10,4,8,8,4,-20,-48], off_yaw=[-60,-110,-176,-186,-354,-366,-380,-386,-370,-360], point=arms([0]*8+[.5,.92])),
    # White Reach: one straight line from his rear heel to the needle point
    'tenkai.reach': dict(source=GREAT+'attack', kind='thrust', frames=[4,8,11,12,17,19,20.5,22,27,36], strikes=[4], cancel=7, blow='off',
                         blade=[128,142,154,158,170,176,176,170,146,128], off_blade=[-48,-30,-8,-4,0,0,-1,-5,-30,-48], bend=dict(Spine=[0,-8,-15,-18,18,24,24,20,8,0]), point=arms([.3]+[0]*7+[.5,.92])),
    # Pearl Reaping: down on the knee, and level through the ankles
    'tenkai.pearl': dict(source=GREAT+'slash (5)', kind='low', frames=[1,5,8,9.5,14,17,18.5,20,24,30], strikes=[4], cancel=7, blow='off',
                         blade=[128,138,148,152,160,166,166,158,140,128], off_blade=[-132,-72,-28,-18,-14,-12,-12,-14,-30,-48], off_yaw=[180,184,186,188,4,-10,-22,-26,-10,0], point=arms([.3]+[0]*7+[.5,.92])),
    # Parting Pearl: he is on his way out already, and it is what he leaves them with
    'tenkai.fade': dict(source=SHIELD+'slash (3)', kind='slash', frames=[23,25.5,28,29,34,37,39,41,45,51], strikes=[4], cancel=7, blow='off',
                        blade=[128,150,166,170,176,176,170,160,140,128], off_blade=[-132,-64,-22,-10,0,2,2,-4,-26,-48], off_yaw=[180,184,190,192,8,-12,-24,-26,-10,0], point=arms([.3]+[0]*7+[.5,.92])),

    # ---------------------------------------------------------------- what he does with a rift
    # Dual-Horizon Sever: the two crossed before him and everything in him gathered behind the cross; then they are flung apart, and every place he has torn goes with them
    'tenkai.sever': dict(source=[(0,SHIELD+'block idle',1),(6,SHIELD+'block idle',8),(12,SHIELD+'block idle',15),(16,SHIELD+'block idle',20),(22,SHIELD+'attack (2)',18),(25,SHIELD+'attack (2)',21),(29,SHIELD+'attack (2)',23),(33,SHIELD+'attack (2)',25),(46,SHIELD+'idle',1)], kind='slash',
                         frames=[0,6,12,16,22,25,29,33,46], strikes=[4], cancel=7, blow='both', sink=([2,7,12,14,16,18,18,14,2],[0,-1,-2,-2,5,6,6,4,0]), bend=dict(Spine=[4,12,20,24,-2,-8,-9,-4,2]),
                         blade=[112,76,64,60,-14,-20,-21,-10,128], off_blade=[20,86,112,118,196,201,202,214,312],
                         point=dict(RightArm=([-150,-44,-44,-46,-8,-10,-11,-40,-158],[.5,.94,.94,.94,.9,.9,.9,.7,.92]), RightForeArm=([74,18,18,20,-4,-6,-7,20,74],[.5,.94,.94,.94,.9,.9,.9,.7,.92]),
                                    LeftArm=([-46,-62,-62,-64,-168,-171,-172,-140,-46],[.5,.94,.94,.94,.9,.9,.9,.7,.92]), LeftForeArm=([-2,24,24,22,-174,-178,-179,-120,-2],[.5,.94,.94,.94,.9,.9,.9,.7,.92]))),
    # Falling Cleave
    'tenkai.cleave': dict(source=GREAT+'jump attack', kind='slash', frames=[18,22,26,30,33,36,39,44], strikes=[3], cancel=6, blow='both', enter=False,
                          blade=[134,176,226,84,-14,-52,-50,20], off_blade=[-40,120,206,56,-34,-66,-60,-48], point=arms([.3,0,0,0,0,0,.2,.6])),
    # Hanging Retreat: one cut across where he stood, and he is gone behind it
    'IronGuard': dict(moves=['tenkai.retreat'], source='Agile/Standing Dodge Backward', frames=[5,8,11,14,17,20,24,30,38], cancel=6, settle=True,
                      blade=[150,60,-40,-64,-64,-60,-30,60,128], off_blade=[-48,40,150,196,200,190,150,20,-48],
                      point=dict(RightArm=([-150,-20,-30,-30,-34,-60,-100,-140,-158],[.5,.8,.8,.8,.8,.8,.8,.9,.92]), RightForeArm=([80,10,0,10,14,30,60,74,74],[.5,.8,.8,.8,.8,.8,.8,.9,.92]))),
    # Rift Step: behind both points, and he is through the place before the foot is down
    'tenkai.step': dict(source=[(0,'Agile/Thrust Slash',11),(17,'Agile/Thrust Slash',28),(28,SHIELD+'idle',1)], kind='thrust', enter=False, frames=[0,3,6,10,14,17,22,28], strikes=[3], cancel=5, blow='both',
                        blade=[-30,-8,2,2,-2,-4,56,128], off_blade=[-44,-10,4,6,2,-20,-60,-48], point=arms([0]*6+[.5,.92])),
    # Closing Cut, and Crossed Heavens up close: the two shut like shears, Kuro from above and Shiro from under his knee, and meet in the place
    'tenkai.close': dict(moves=['tenkai.cross'], source=GREAT+'slash', kind='slash', frames=[8,10.5,13,14,17,20,22,25,31,38], strikes=[4], cancel=7, blow='both', enter=False,
                         blade=[-34,60,140,172,66,-6,-20,-20,50,128], off_blade=[314,272,234,216,296,372,388,386,344,312], off_roll=[0,100,170,180,180,180,180,180,80,0], point=arms([0]*8+[.5,.92])),
    # Tearing Sky, the Special: coiled low over the rear leg, half turned away, both trailing on the deck behind him; and off it with one knee high, both at full stretch over his head
    'tenkai.sky': dict(source=GREAT+'slash (2)', kind='slash', frames=[60,64,68,70,75,80,84,88,91,97,106], strikes=[5], cancel=8, blow='both', enter=False, ground=['foot','foot','foot','foot','foot','foot',9,15,12,'foot','foot'],
                       chest_yaw=[40,8,-34,-50,-30,20,30,30,32,36,43], bend=dict(Hips=[4,22,46,58,54,30,2,-6,-4,4,0], Spine=[8,28,46,54,46,24,-6,-12,-8,2,6]),
                       blade=[52,14,-12,-28,-26,38,72,94,100,116,128], weapon_yaw=[180,180,180,180,120,0,0,0,0,0,0], roll=[0,0,0,0,90,180,180,180,150,90,0],
                       off_blade=[-132,-76,-44,-32,-28,22,58,80,76,50,-48], off_yaw=[180,180,180,180,110,0,0,0,0,0,0], off_roll=[0,0,0,0,90,180,180,180,150,90,0],
                       point=dict(RightArm=([-158,-150,-142,-136,-128,4,62,80,-158,-158,-158],[.3,.6,.85,1,1,.7,.3,0,.2,.4,.92]), RightForeArm=([74,170,-166,-166,-158,22,72,86,74,74,74],[.3,.6,.85,1,1,.7,.3,0,.2,.4,.92]),
                                  LeftArm=([-46,-84,-114,-122,-112,-6,57,76,-46,-46,-46],[.3,.6,.9,1,1,.7,.3,0,.2,.4,.92]), LeftForeArm=([-2,-120,-152,-160,-150,12,68,84,-2,-2,-2],[.3,.6,.9,1,1,.7,.3,0,.2,.4,.92]))),

    # The guards: a short blow with the white one's, then the black one's
    'tachi.pommel': dict(source='Unarmed/Combo Punch', kind='palm', frames=[7,10,13,15,19,25], strikes=[2], cancel=4, limb=('LeftHand',.27),
                         blade=[128,132,138,138,132,128], off_blade=[20,96,112,112,60,-48], stand=dict(front=[27,28,28,28,28,27], back=[28,34,40,40,34,28], reach=.94)),
    'tachi.hiltRise': dict(source='Unarmed/Combo Punch', kind='palm', frames=[21,25,28,31,36,44], strikes=[2], cancel=4, limb=('RightHand',.27), enter=False,
                           blade=[120,110,74,72,96,128], off_blade=[90,60,10,-10,-40,-48], stand=dict(front=[27,28,28,28,28,27], back=[28,34,40,40,34,28], reach=.94)),
    # from further off, over the rear foot: the black guard behind the whole of him
    'tachi.stepPommel': dict(source=[(0,SHIELD+'attack (2)',11),(9,SHIELD+'attack (2)',20),(20,SHIELD+'idle',1)], kind='palm', frames=[0,3,5,7,9,13,20], strikes=[3], cancel=5, limb=('RightHand',.27),
                             blade=[128,146,140,104,92,104,128], off_blade=[-48,-90,-130,-160,-166,-110,-48], point=arms([.3,0,0,0,0,.4,.92])),
    'tachi.lowPommel': approved('PalmStrike2',[150,150,70,64,64,120,128],dict(LeftArm=([-46]*7,.92), LeftForeArm=([-2]*7,.92)),off_blade=[-30,-30,-20,-20,-20,-40,-48],
                                stand=dict(front=26, back=27, reach=.87)),
    # both points down into a foe on the floor
    'tachi.groundStab': dict(source=MAGIC+'2H Magic Area Attack 01', kind='slash', frames=[24,28,33,38,42,46,58,70], strikes=[3], cancel=5, blow='both',
                             blade=[128,150,-60,-78,-84,-84,-10,128], off_blade=[-48,-10,-54,-70,-76,-76,-60,-48], point=arms([.3]+[0]*5+[.3,.92])),
    'tachi.airHilt': approved('AirPunch',[128,124,80,60,60,90,120,128],off_blade=[-48,-30,-20,-20,-20,-30,-44,-48]),
    'tachi.kick': approved('FrontKick',[128,132,142,146,142,132,128],arms([1]*7),off_blade=[-48,-60,-88,-92,-86,-62,-48],moves=['tachi.pushKick']),
    'tachi.heelDrop': approved('HighKick',[128,134,142,146,146,134,128],arms([1]*7),off_blade=[-48,-66,-96,-104,-100,-64,-48],frames=[12,15,20,24,24,29,38]),
    'tachi.lowKick': approved('Sweep',[128,134,140,144,144,138,130,128],{k:v for k,v in arms([1]*8).items() if 'Right' in k},off_blade=[-48,150,168,172,165,150,10,-48]),
    'tachi.airKick': approved('DropKick',[128,136,144,150,154,154,146,134,128],off_blade=[-48,60,130,160,170,170,150,20,-48]),
}
# His own three kicks (KageArts.cs), the two flying round with him
CLIPS.update(techniques([128,134,140,144,146,146,146,144,140,136,132,130,128],[128,134,140,144,146,146,146,144,140,136,132,130,128],[128,134,140,146,148,148,146,142,136,130,128],hands=None,
                        off_blade=[[-48,0,70,120,150,160,160,150,120,80,30,-20,-48],[-48,0,70,110,136,146,146,136,110,70,20,-24,-48],[-48,-10,50,90,104,104,96,70,30,-20,-48]]))

# Back into his stance he goes in one low hop, and no foot slides through the deck for it (render.py, stepping). Nothing in the air.
for _k, _c in CLIPS.items():
    if _k.startswith(('tenkai.','tachi.','IronGuard')) and 'air' not in _k and _k!='tenkai.cleave':
        _c['steps'] = True

# Where his feet are in every drawing, and how high his hips, so that the foot he stands on keeps its place while the game carries him (render.py, planted). One plan writes these
# rows and the travel in TenkaiMoves.cs: a clip whose frames, exposures or windows change is planted again.
_feet = Path(__file__).with_name('kage_tenkai_feet.json')
for _k, _steps in (json.loads(_feet.read_text()) if _feet.exists() else {}).items():
    CLIPS[_k].update(_steps)        # plant, and ground: a skip is off the deck

# How long each move of TenkaiMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where the time
# goes. Once played_kage.json has an entry KageTenkai (the exporter's), that one is taken and this table is not read.
MOVES = {**{'tenkai.'+k:v for k,v in dict(
    check=[42,[[15,17]]], night=[48,[[18,21]]], breach=[52,[[19,22]]], lunge=[46,[[17,19]]], draw=[46,[[16,19]]], rise=[50,[[17,20]]], cleave=[42,[[12,26]]],
    white=[40,[[14,17]]], split=[44,[[16,18]]], horizon=[52,[[19,22]]], reach=[44,[[16,18]]], pearl=[42,[[15,18]]], fade=[42,[[14,16]]], cross=[50,[[18,21]]],
    step=[34,[[9,13]]], retreat=[36,[]], close=[44,[]], sever=[62,[[32,35]]], sky=[54,[[20,23]]]).items()}, **{'tachi.'+k:v for k,v in dict(
    pommel=[22,[[8,10]]], hiltRise=[24,[[8,10]]], stepPommel=[26,[[9,11]]], lowPommel=[22,[[7,9]]], groundStab=[34,[[13,16]]], kick=[28,[[10,14]]], pushKick=[30,[[10,14]]],
    lowKick=[26,[[8,12]]], heelDrop=[35,[[10,14]]], airHilt=[32,[[9,15]]], airKick=[42,[[6,32]]]).items()}}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Tsubame's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageTsubame']
    found = {k:shared[k] for k in ('BackStep','GetUp','Kunai','CompassHeel','ReturningHeel','TurningSideKick','Walk','Run','HitRecoil') if len(shared.get(k,()))==len(CLIPS[k]['frames'])}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageTenkai', anchors=True, clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.75, out='kage-tenkai-render',
                 dest='KageTenkai', manifest='kage_tenkai_anims.json', leaps=(*BASE['leaps'],'tenkai.cleave'),
                 dress=('characters.kage_tenkai_parts','Tenkai'), weapon=dict(model='kuro', hilt=(5,0), tip=(56,0)), offhand=dict(model='shiro', hilt=(5,0), tip=(56,0)))
