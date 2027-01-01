"""Kage with Shiranui, the twinblade staff: a hand on either side of its middle, one green flame low before the foe's shins and the other behind his own shoulder, and it never stops
turning. What one end began the other ends (made again on 2027-01-01, docs/act3-weapon-overhaul.md).

The take moves him: its feet, its hips and its shoulders. The clip only says how the staff goes round, and it goes round without a stop: the front end of a blow points at blade, the rear
one half a turn away, and a cut that ends at -60 is where the next one begins. weapon_yaw lays the wheel level, for the blows in which he goes round with it. Which end lands is worked out
by the renderer (blow='both': the one that is further ahead); the moves say the same with Blade and BladeN.

The model, and how the manifest gets both ends: kage_shiranui_parts.py. The moves, their frames, live ends and cues: docs/weapon-moves/shiranui.md.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from moves_body import laid

STAB, DODGE = 'Polearm/Bayonet Stab', 'Agile/Standing Dodge Backward'
FLOW = GREAT+'slash (2)'                # three cuts on the run, one out of the other: the string goes through it from end to end
WHIRL, ROUND, REAP, DOWN, DEEP = GREAT+'high spin attack', AXE+'melee attack 360 high', AXE+'melee attack 360 low', AXE+'melee combo attack ver. 2', GREAT+'slash (3)'

LEAP = SHIELD+'attack'                  # a run, a leap over head height and all of him down behind his hands
FRONT, BACK = 30, 26                    # mm from his hips to each foot
STAND = dict(front=FRONT, back=BACK, reach=.915, flat=True)
CARRY = -38                             # the front blade low ahead, the rear one up behind his shoulder
HOP = 2.4                               # mm between the deck and his lower foot, where the game carries him further than the take steps
RU, RF = -124, -30                      # his right arm at rest: upper arm, forearm


def arm(upper, fore, weight=.95):
    """The right arm aimed in the picture plane. The left one finds the shaft by itself."""
    return dict(RightArm=(upper,weight), RightForeArm=(fore,weight))


def home(take, first, last, over=6):
    """The take from first to last, times and source frames alike, and in over more frames back into the stance on the spot. After a blow with the rear foot in front that is a switch
    step: the feet change places in one low hop (steps)."""
    return dict(source=[(f,take,f) for f in (*range(first,last,30),last)]+[(last+over,GREAT+'idle',1)], steps=True)


GUARD = arm(RU,RF)
FALLS = laid(CARRY,-1,fling=-12)        # how the staff goes over with him and comes to rest (moves_body.py)

CLIPS = {
    # ---------------------------------------------------------------- between the blows
    # Low, and the staff rocks about its middle: it is never quite still.
    'Idle': dict(source=GREAT+'idle', frames=[1,11,21,32,42,52], blade=[CARRY,CARRY+7,CARRY+12,CARRY+8,CARRY,CARRY-5], loop=True, fps=12, cancel=0, period=62, calm=.8, stand=STAND, bend=dict(Spine=12), point=GUARD),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[-38,-31,-25,-30,-38,-31,-25,-30], loop=True, cancel=0, period=40, bend=dict(Spine=12), point=GUARD),
    # Low and level at his side, one blade before him and one behind.
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[-14,-12,-10,-12,-14,-12,-10], loop=True, cancel=0, period=22, bend=dict(Spine=8), hands='right', slide=-6,
                point=arm(-130,-30,.9)),
    'Crouch': dict(source='Pro Magic Pack/Crouch Idle', frames=[1,8,15,22,29,36], blade=[-12,-11,-10,-10,-11,-12], loop=True, fps=12, cancel=0, point=arm(-120,-6,.9)),
    'Jump': dict(source=GREAT+'jump (2)', frames=[3,8,13,18,23,28,34], blade=[CARRY,-20,-4,2,-6,-22,CARRY], cancel=1, ground='body', air=True, point=arm([RU,-112,-104,-100,-106,-116,RU],[RF,-16,0,4,-4,-18,RF],.9)),
    # The wrap goes up before his face, a blade over his brow and one before his knees.
    'Block': dict(moves=['spear.guardRaise','spear.counterGuard'], source=[(0,GREAT+'idle',1),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[CARRY,14,58,64], cancel=0,
                  stand=dict(STAND,reach=.94), point=arm([RU,-100,-74,-72],[RF,-14,12,14])),
    # The blow is met on the wrap and sets the staff going: once round before him, and home.
    'Parry': dict(source=AXE+'block react large', frames=[1,3,6,9,30,41], blade=[64,24,-60,-160,-330,CARRY-360], cancel=3, settle=True, stand=dict(STAND,reach=.94),
                  slide=[0,-4,-8,-8,-4,0], hands=['both','both','right','right','right','both'], point=arm([-72,-62,-36,-40,-90,RU],[14,12,6,6,-10,RF])),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[CARRY,-24,-10,-14,-28,CARRY], cancel=4, settle=True, stand=dict(STAND,reach=.95), bend=dict(Spine=[0,-20,-26,-20,-8,2]),
                      point=arm(RU,RF,[.9,.5,.4,.5,.8,.95])),
    'BackStep': dict(moves=['backflip'], source=DODGE, frames=[3,8,12,17,22,28,36,48], blade=[CARRY,-24,-12,-6,-6,-14,-28,CARRY], cancel=6, settle=True, bend=dict(Spine=[0,-4,-6,-6,-2,2,2,2]), point=GUARD),
    'Death': approved('Death',FALLS['Death'],{k:([v[0]]*20,[.95,.7,.4,.15]+[0]*16) for k,v in GUARD.items()},hands='right',slide=[0,-2,-4]+[-6]*17),
    'Launched': approved('Launched',FALLS['Launched'],{k:([v[0]]*10,[.95,.6,.25]+[0]*7) for k,v in GUARD.items()},hands='right',slide=[0,-3]+[-6]*8),
    'GetUp': approved('GetUp',FALLS['GetUp'],{k:([v[0]]*10,[0]*6+[.25,.55,.85,.95]) for k,v in GUARD.items()},hands=['right']*6+['both']*4,slide=[-6]*7+[-4,-2,0],moves=[]),
    'Kunai': dict(moves=['kunai'], source=GREAT+'idle', kind='palm', frames=[1,4,6,8,18], blade=[CARRY,-42,-44,-42,CARRY], strikes=[1], cancel=4, hands=['right']*5, limb=('LeftHand',.27), stand=STAND, bend=dict(Spine=[2,2,2,0,2]),
                  point=dict(RightArm=(RU,.95), RightForeArm=(RF,.95), LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]), LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),

    # ---------------------------------------------------------------- the string (Weapon x4): three cuts of one run and a whole turn
    # The front blade from behind his back over the shoulder and down through him, and the rear foot drives it.
    'shiranui.cut': dict(moves=['spear.crescentCleave'], **home(FLOW,10,29), kind='slash', frames=[10,17,23.5,26,29,32,35], strikes=[2], cancel=4, blow='both', blade=[60,132,10,-36,-60,-52,-42], sink=([2,6,8,8,5,0,0],[0,-3,7,8,4,0,0]), bend=dict(Spine=[0,-14,20,28,20,12,8])),
    # The wheel goes on: he runs through under it, folded over his front knee, and the rear blade comes down where the front one was.
    'shiranui.quick': dict(**home(FLOW,40,58), kind='slash', frames=[42,46,51.5,55,58,61,64], strikes=[2], cancel=4, blow='both', enter=False, blade=[-70,-104,-184,-218,-244,-310,-380], slide=[0,-3,-7,-7,-4,0,0], sink=([1,4,6,6,3,0,0],[0,0,4,4,2,0,0]), bend=dict(Spine=[0,-6,8,10,6,4,6]),
                           point=dict(RightArm=([0,0,-8,-24,0,0,0],[0,0,.35,.35,0,0,0]),RightForeArm=([0,0,0,-12,0,0,0],[0,0,.35,.35,0,0,0]))),
    # And back again: the front blade from the deck behind him and up through the foe, his whole back behind it.
    'shiranui.reverse': dict(moves=['spear.counterThrust','spear.vault'], **home(FLOW,66,90), kind='slash', frames=[68,74,80.5,84,88,93,96], strikes=[2], cancel=4, blow='both', enter=False, blade=[-196,-158,-8,34,66,20,-24], sink=([8,12,11,6,1,0,0],[0,0,9,7,2,0,0]), bend=dict(Spine=[0,4,14,2,-10,0,6])),
    # Once right round with the staff level about him: the front blade out of the turn, and as he drops into his knee the rear one after it.
    'shiranui.turn': dict(moves=['spear.twinFang'], source=[(13,ROUND,13),(33,ROUND,33),(37,DOWN,77),(43,DOWN,83),(50,DOWN,90),(58,GREAT+'idle',1)], steps=True, kind='spin', frames=[13,21,30.5,33,37,41.5,45,50,55], strikes=[2,5], cancel=7, blow='both', enter=False, head='free',
                          blade=[-14,-8,-4,-30,-108,-190,-216,-250,-370], weapon_yaw=[-30,110,358,380,360,360,360,360,360], hands=['both','right','right','right','both','both','both','both','both'], slide=[0,0,0,0,-4,-6,-6,-3,0], ground=['foot',HOP,'foot','foot',HOP,'foot','foot','foot','foot'], sink=([4,6,6,5,1,7,8,5,0],[0,0,10,9,2,9,11,9,0]), bend=dict(Spine=[0,0,8,4,-10,10,12,8,6])),
    # ---------------------------------------------------------------- Weapon and a direction
    # Round on the front foot and out of it with everything he has: one arm, one line, the front blade at the end of it.
    'shiranui.lunge': dict(moves=['spear.thrust','spear.lunge','spear.dashSkewer'], **home(SHIELD+'attack (2)',7,22,7), kind='thrust', frames=[8,11.5,17,18.5,20.5,25,29], strikes=[2], cancel=4, blow='both', blade=[-60,-150,-4,-2,-6,-24,-38], slide=[0,-4,5,5,3,0,0],
                           hands=['both','right','right','right','right','both','both'], sink=([3,5,7,8,6,2,0],[0,0,6,7,5,1,0]), bend=dict(Spine=[0,0,18,22,18,8,8])),
    # Away from him on one leg, and the whole wheel goes round where he stood.
    'shiranui.retreat': dict(source='Agile/Dodging Back', steps=True, ground=['foot','foot','foot',HOP,HOP,HOP,'foot'], kind='slash', frames=[11,16.5,21.5,25,31,38,46], strikes=[2], cancel=4, blow='both', slide=[0,-3,-7,-7,-3,0,0], blade=[-80,-128,-184,-228,-330,-390,-398], hands=['both','right','right','right','right','both','both'], sink=([4,7,6,3,0,0,0],[0,0,0,0,0,0,0]), bend=dict(Spine=[4,0,0,0,4,8,6])),
    # Down over the front knee, and the front blade goes round at the shins.
    'shiranui.sweep': dict(moves=['spear.sweep'], **home(REAP,13,39,8), kind='low', frames=[14,21,30.5,33.5,38,42,45], strikes=[2], cancel=4, blow='both', blade=[-30,-24,-20,-20,-20,-26,CARRY], ground=[HOP,HOP,'foot','foot','foot','foot','foot'], weapon_yaw=[-20,170,357,396,500,640,720], hands=['both','right','right','right','right','both','both'],
                           sink=([2,4,10,11,7,3,0],[0,0,4,5,3,1,0]), bend=dict(Spine=[0,0,16,16,6,4,6])),
    # Up out of the coil: the front blade lifts his guard, goes on over, and the rear one takes him off the ground.
    'shiranui.rise': dict(**home(GREAT+'slash (4)',9,34), kind='slash', frames=[10,15,21,23.5,28,31,34,40], strikes=[2,4], cancel=6, blow='both', canvas=1.7, blade=[-90,-160,-12,46,166,206,262,CARRY+360], hands=['both','both','both','both','right','right','both','both'], slide=[0,0,0,0,-7,-7,0,0], point=dict(RightArm=([0,0,0,0,30,30,0,0],[0,0,0,0,.35,.35,0,0]),RightForeArm=([0,0,0,0,24,34,0,0],[0,0,0,0,.35,.35,0,0])), sink=([6,11,9,5,1,0,0,0],[0,0,8,6,3,2,0,0]), bend=dict(Spine=[4,10,16,6,-8,-12,-6,6])),
    # In the air: the staff goes once round before him, one blade after the other down through the foe.
    'shiranui.wheel': dict(moves=['spear.airSweep'], source=GREAT+'jump attack', kind='spin', frames=[21,27,31.5,33.5,36.5,38.5,42], strikes=[2,4], cancel=6, settle=False, ground='body', blow='both', canvas=1.7, blade=[70,116,6,-50,-172,-214,-330],
                           hands=['both','both','both','right','right','both','both'], slide=[0,0,0,0,-7,-7,0], point=dict(RightArm=([0,0,0,0,-14,-24,0],[0,0,0,0,.35,.35,0]),RightForeArm=([0,0,0,0,0,-14,0],[0,0,0,0,.35,.35,0])), bend=dict(Spine=[0,-12,10,16,20,20,10])),
    # The Special: twice round on the run with the staff level about him, then off both feet with it over his head, and all of him down behind the front blade.
    'shiranui.sea': dict(source=[(2,WHIRL,2),(21,WHIRL,21),(27,LEAP,24),(34,LEAP,31),(39,DEEP,25),(45,DEEP,31),(52,GREAT+'idle',1)], steps=True, kind='spin', frames=[3,5.5,9,12,17,20.5,28,34,39.5,42.5,45,48.5,50], strikes=[2,4,8], cancel=10, blow='both', canvas=2.1, head='free',
                         blade=[-20,-8,-4,-4,-4,0,96,134,4,-26,-34,-36,-40], weapon_yaw=[-40,-120,2,36,180,216,360,360,360,360,360,360,360], hands=['both','right','right','right','right','right','both','both','right','right','both','both','both'],
                         slide=[0,0,0,0,-7,-7,0,0,8,8,3,0,0], point=dict(RightArm=([0,0,0,0,-4,-4,0,0,-6,-30]+[0]*3,[0,0,0,0,.35,.35,0,0,.35,.35]+[0]*3),RightForeArm=([0]*9+[-20]+[0]*3,[0,0,0,0,.35,.35,0,0,.35,.35]+[0]*3)),
                         ground=['foot','foot','foot',HOP,'foot',HOP,20,24,'foot','foot','foot','foot','foot'], sink=([2,6,8,5,8,4,0,0,12,13,8,2,0],[0,0,8,4,4,0,0,0,9,11,11,3,0]), bend=dict(Spine=[0,-6,14,10,6,0,-18,-24,18,24,18,8,8])),

    # ---------------------------------------------------------------- Punch: short work with the middle of it
    # The front blade put straight into him with the lead foot.
    'shiranui.jab': dict(moves=['spear.jab','spear.stepPoke'], **home(STAB,13,38), kind='thrust', frames=[14,20,30,33,37,41,44], strikes=[2], cancel=4, blow='both', blade=[-26,-8,2,0,-8,-24,CARRY], slide=[0,-4,6,6,4,1,0], sink=([2,5,4,4,3,1,0],[0,-3,7,7,5,1,0]), bend=dict(Spine=[6,2,10,12,10,8,8])),
    # Out of a long low step the rear blade up from under: the far end hooks up under the chin.
    'shiranui.hook': dict(moves=['spear.poke2'], **home(SHIELD+'attack (3)',14,30), kind='slash', frames=[15,19,24,26.5,29,33,36], strikes=[2], cancel=4, blow='both', enter=False, blade=[20,84,172,206,236,290,322], sink=([0,3,2,1,0,0,0],[0,0,6,6,3,0,0]), bend=dict(Spine=[0,4,4,-4,-6,0,4])),
    # The wrap itself: the staff stood upright and both fists put into his chest.
    'shiranui.shove': dict(**home('Pro Magic Pack/Standing 2H Magic Attack 01',19,47), kind='palm', frames=[20,31,36.5,40,45,49,52], strikes=[2], cancel=4, ground=['foot',HOP,'foot','foot','foot','foot','foot'], limb=[('LeftHand',.5),('RightHand',.5)], blade=[20,70,86,86,70,10,CARRY], sink=([2,3,8,8,6,2,0],[0,-4,11,12,8,2,0]), bend=dict(Spine=[0,-6,4,6,4,6,8])),
    # Down on his heels, the front blade at the shins.
    'shiranui.lowJab': dict(moves=['spear.lowPoke'], **home(SHIELD+'slash (5)',7,26,7), kind='low', frames=[8,13.5,18.5,21,25,29,32], strikes=[2], cancel=4, blow='both', blade=[-30,-22,-14,-14,-18,-28,CARRY], slide=[0,-5,6,6,2,0,0], bend=dict(Spine=[0,-4,14,14,10,6,6])),
    # Off his feet and down on the man on the floor, the staff steep.
    'shiranui.pin': dict(moves=['spear.skewer'], **home(SHIELD+'slash (4)',30,48,8), kind='thrust', frames=[31,36,41.5,43.5,46,51,54], strikes=[2], cancel=4, blow='both', ground=[6,7,'foot','foot','foot','foot','foot'], blade=[-60,-74,-50,-42,-42,-40,CARRY], bend=dict(Spine=[0,-6,8,6,2,4,8])),
    # In the air: a straight prod down past his own knees.
    'shiranui.airJab': dict(moves=['spear.airPoke','spear.airDive'], source=SHIELD+'attack', kind='thrust', frames=[24,30,34,36,38.5], strikes=[2], cancel=4, settle=False, ground='body', blow='both', blade=[10,-6,-30,-34,-36], slide=[0,-4,6,6,3], bend=dict(Spine=[0,-8,14,16,8])),

    # ---------------------------------------------------------------- Kick: he spins with the staff behind the leg
    # The lead foot off the floor and into his ribs.
    'shiranui.kick': dict(moves=['spear.kick'], **home('Bosses/Mma Kick(4)',4,26), kind='kick', frames=[5,11,17,20,24,28,31], strikes=[2], cancel=4, limb=('LeftFoot',.84), hands=['both','right','right','right','right','both','both'], ground=[HOP,HOP,'foot','foot','foot','foot','foot'], blade=[-50,-120,-160,-170,-150,-90,CARRY], slide=[0,-4,-6,-6,-4,0,0], sink=([2,5,6,6,4,1,0],[0,0,3,3,1,0,0])),
    # Round with his back to him and the heel comes over.
    'shiranui.heel': dict(**home('Capoeira/chapa giratoria 2',41,61), kind='kick', frames=[42,48,54,57,60,64,66], strikes=[2], cancel=4, limb=('RightFoot',.84), head='free', enter=False, hands=['both','right','right','right','right','both','both'], ground=[HOP,HOP,'foot','foot','foot','foot','foot'], blade=[-60,-140,-200,-230,-290,-350,CARRY-360], slide=[0,-4,-6,-6,-4,0,0], sink=([2,5,6,6,4,1,0],[0,0,3,3,1,0,0])),
    'shiranui.push': dict(moves=['spear.pushKick'], **home('Capoeira/bencao',7,26), kind='kick', frames=[8,13,18,21,24,28,31], strikes=[2], cancel=4, limb=('RightFoot',.84), hands=['both','right','right','right','right','both','both'], blade=[-30,-10,20,24,10,-10,CARRY], slide=[0,-4,-6,-6,-4,0,0], sink=([2,5,6,6,4,1,0],[0,0,3,3,1,0,0])),
    # Two steps, round, and the left foot comes out of the turn at the height of his head.
    'shiranui.gyre': dict(**home('Capoeira/armada',23,43), kind='kick', frames=[24,31,37.5,40,43,46,48], strikes=[2], cancel=4, limb=('LeftFoot',.84), head='free', hands=['both','right','right','right','right','both','both'], blade=[-60,-150,-220,-250,-310,-360,CARRY-360], slide=[0,-4,-6,-6,-4,0,0], sink=([2,5,6,6,4,1,0],[0,0,3,3,1,0,0])),
    'shiranui.lowKick': dict(moves=['spear.lowKick'], **home('Capoeira/rasteira 1',7,24), kind='kick', frames=[8,13,18,21,24,27,29], strikes=[2], cancel=4, limb=('LeftFoot',.84), hands=['both','right','right','right','right','both','both'], blade=[-20,10,40,44,30,0,CARRY], slide=[0,-4,-6,-6,-4,0,0]),
    # In the air: twice round on one leg.
    'shiranui.airKick': dict(moves=['spear.airKick'], source='akari:Hurricane Kick', kind='kick', frames=[6,10,14,17,22,27,30], strikes=[2,5], cancel=6, settle=False, ground='body', limb=('LeftFoot',.84), head='free', hands='right', blade=[-20,60,120,180,270,340,380], slide=-6),
}


def lifted(clip):
    """He comes in on a low skip: both feet are just off the deck in the windup, and the front one lands with the blow. After it a switch step brings him back into the stance. So no boot
    is drawn along the floor. The blows that come out of another one are on their feet already."""
    n, first, last = len(clip['frames']), min(clip['strikes']), max(clip['strikes'])
    ground = clip.get('ground','foot')
    ground = [ground]*n if isinstance(ground,str) else list(ground)
    into = range(first) if clip.get('enter',True) else ()
    return dict(clip,ground=[HOP if g=='foot' and (k in into or last+1<k<n-1) else g for k,g in enumerate(ground)])


CLIPS.update({k:lifted(c) for k,c in CLIPS.items() if c.get('steps')})
# The three kicks he has with every weapon (KageArts.cs): the staff goes round with him in his right fist
CLIPS.update(techniques([CARRY,-50,-36,-20,-10,-8,-8,-12,-24,-36,-40,CARRY,CARRY],[CARRY,-52,-36,-20,-10,-8,-8,-8,-14,-30,-42,-40,CARRY],[CARRY,-54,-50,-46,-42,-42,-46,-50,-46,-40,CARRY],slide=-6))

# How long each move of ShiranuiMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where
# the time goes. Once played_kage.json has an entry KageShiranui (the exporter's), that one is taken and this table is not read.
MOVES = {'shiranui.'+k:v for k,v in dict(
    cut=[22,[[8,9]]], quick=[22,[[7,8]]], reverse=[25,[[8,9]]], turn=[38,[[12,13],[18,20]]], lunge=[32,[[11,13]]], retreat=[30,[[9,11]]], sweep=[30,[[10,11]]], rise=[34,[[9,10],[15,17]]], wheel=[30,[[7,8],[13,15]]], sea=[44,[[9,10],[17,18],[28,30]]],
    jab=[18,[[7,8]]], hook=[22,[[8,9]]], shove=[24,[[8,10]]], lowJab=[19,[[7,8]]], pin=[26,[[10,12]]], airJab=[22,[[7,11]]],
    kick=[20,[[8,9]]], heel=[25,[[9,10]]], push=[24,[[9,11]]], gyre=[30,[[10,12]]], lowKick=[22,[[8,10]]], airKick=[28,[[6,7],[14,15]]]).items()}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Nichirin's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageNichirin']
    found = {k:v for k,v in shared.items() if k in CLIPS and len(v)==len(CLIPS[k]['frames'])}
    him = dict(moves=MOVES,speed=30/31)
    for key,spec in CLIPS.items():
        names = [m for m in (key,*spec.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(spec['frames']),spec.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageShiranui', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-shiranui-render', dest='KageShiranui',
                 manifest='kage_shiranui_anims.json', dress=('characters.kage_shiranui_parts','Shiranui'),
                 weapon=dict(model='staff', hilt=(27,0), tip=(47.2,0), hold=(14.5,17.5)), offhand=dict(model=None, hilt=(-11,0), tip=(-31.2,0)))
