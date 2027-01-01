"""Kage with Kurokiba, the bearded masakari (SAN-323): a great axe that wins by breaking a retreat.

He carries it low: the right hand by the butt at his hip, the left well up the haft, the poll by his rear shoulder (124) and the edge to the front.
What sets him apart from Onikiri, Iwakudaki and Tetsugan is the way back. The hook goes out as far as he can lean, over the foe and down behind him, and then he hauls:
head low, back bent, the beard coming home past his front foot. And his swings stay in the picture plane, so the head always shows its broad side.

lead names the part of the axe that lands (kage_kurokiba_parts.py). roll 180 turns the edge up, for the rising cut; the poll leads by itself when the head goes up unturned.
"""
import json
from pathlib import Path
import played
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, arms, one_hand, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
BOW = MAGIC+'2H Magic Attack 02'
REST = 124
CARRY = dict(RightArm=(-98,.9), RightForeArm=(8,.9))
PROWL = dict(front=30, back=30, reach=.87, flat=True)
ROOTED = dict(front=30, back=30, reach=.86, flat=True)

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(REST,3,fling=8)

CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[123,124,125,125,125,124], loop=True, fps=12, cancel=0, period=55, point=CARRY, stand=PROWL,
                 bend=dict(Spine=10)),
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[124,126,125,123,124,126,125,123], loop=True, fps=12, cancel=0, period=40, point=CARRY,
                 bend=dict(Spine=12)),
    # the head low ahead of him, edge down: a boar with its tusks out
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[-2,0,1,-1,0,1], loop=True, cancel=0, period=18, bend=dict(Spine=10),
                point=dict(RightArm=(-112,.85), RightForeArm=(-16,.85))),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,13,25,37,49], blade=[118,119,120,119,118], loop=True, fps=12, cancel=0, period=59, point=CARRY),
    'Jump': dict(source=AXE+'jump', frames=[10,16,20,24,28,37,43], blade=[123,128,119,108,106,118,125], cancel=1, point=arms(CARRY,[1,.8,.8,.8,.8,1,1])),
    # braced across the haft: fists wide apart, the head up before him
    'Block': dict(source=GREAT+'blocking (2)', frames=[1,5,9,13], blade=[108,86,72,70], cancel=0, stand=ROOTED),
    'Parry': dict(source=AXE+'block react large', frames=[1,7,10,13,22,37], blade=[70,50,40,52,64,70], cancel=3, stand=ROOTED),
    'HitRecoil': dict(source=GREAT+'impact (2)', frames=[5,9,13,17,22,28,37], blade=[124,117,108,101,105,116,124], cancel=4, settle=True, stand=PROWL,
                      point=arms(CARRY,[1,.7,.5,.5,.6,.9,1])),
    'BackStep': approved('BackStep',[124,121,118,116,117,120,123,124],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[REST]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Every heavy swing has four exposures of windup and four of what comes after it: the haft is lifted, the hips turn away and the head of the axe is left behind, it hangs there (the third and the
    # fourth are one pose that creeps on, and a blow held back stands in them), and then it comes all at once. After it the head stays where it bit, and he has to draw it home.
    # ---------------------------------------------------------------- the string (Weapon x3): the edge down, the poll up, the edge down
    # Short Chop: both fists over his head, the whole back behind them, and the rear foot comes through with it.
    'kurokiba.chop': dict(source=AXE+'melee combo attack ver. 1', kind='slash', frames=[36,42,47,48.5,56,58.5,58.7,58.9,59.3,60], strikes=[4], cancel=7, blade=[130,148,161,167,26,-22,-34,-36,-24,-10],
                          bend=dict(Spine=[0,-4,-11,-15,12,20,20,16,8,2])),
    # Poll Strike: from where the chop ended the head is ripped back up, its blunt side first, and he steps in under it.
    'kurokiba.poll': dict(source=AXE+'melee attack backhand', kind='slash', frames=[30,28.5,27,26,32.7,34.4,37,40,44,51], strikes=[4], cancel=7, lead='poll', enter=False, blade=[-40,-92,-138,-146,-14,24,70,104,116,126],
                          bend=dict(Spine=[10,15,19,21,4,-6,-11,-11,-5,0])),
    # Diagonal Hew: once over his head and down through him, his weight under it.
    'kurokiba.hew': dict(moves=['cleaver.hew'], source=[(0,AXE+'melee attack backhand',42),(4,AXE+'melee attack backhand',46),(7,SHIELD+'slash (4)',30),(9,SHIELD+'slash (4)',31),(13,AXE+'melee combo attack ver. 2',80),(17,AXE+'melee combo attack ver. 2',84),(24,AXE+'melee combo attack ver. 2',86),(36,AXE+'melee combo attack ver. 2',89)],
                         kind='slash', frames=[0,4,7,9,13,17,19,22,28,36], strikes=[4], cancel=7, enter=False, ground=['foot','foot',3,4]+['foot']*6, blade=[116,138,158,165,10,-32,-39,-40,-30,-8], bend=dict(Spine=[0,-6,-13,-17,8,9,10,9,4,2])),

    # ---------------------------------------------------------------- Weapon and a direction
    # The Hook: bent back like a bow and thrown out over him; the beard bites and stays there; and then all of him goes back on his heels with it.
    'kurokiba.hook': dict(source=[(0,BOW,16),(3,BOW,23),(6,BOW,28),(8,BOW,29),(12,BOW,41),(15,BOW,46),(18,BOW,47),(23,BOW,42),(28,BOW,34),(32,BOW,31),(42,AXE+'idle',10)], kind='slash', frames=[0,3,6,8,12,15,18,23,28,32,42], strikes=[4,7], cancel=9,
                          lead=['edge']*6+['hook']*5, blade=[128,142,154,159,10,2,0,-2,10,22,100], bend=dict(Spine=[0,-5,-10,-13,14,22,26,-4,-23,-20,2])),
    # The Execution, out of a hook that holds somebody: as high as he can get it, and straight down through him.
    'kurokiba.cleave': dict(source=AXE+'melee attack downward', kind='slash', frames=[9,13,17,18.5,25.5,29,31,33,39,50], strikes=[4], cancel=7, enter=False, blade=[112,146,168,176,12,-32,-40,-40,-24,60],
                            bend=dict(Spine=[0,-10,-18,-23,14,23,25,21,9,2])),
    # The Step In, off a hook that holds somebody who will not come: low along the axe to him, and the haft up into his chest.
    'kurokiba.haul': dict(source=[(0,GREAT+'slide attack',1),(3,GREAT+'slide attack',4),(6,GREAT+'slide attack',7),(9,GREAT+'slide attack',10),(18,GREAT+'slide attack',12),(28,AXE+'idle',10)], kind='palm', frames=[0,1,3,4.5,6,9,13,18,27], strikes=[4], cancel=6,
                          enter=False, lead='haft', ground=['foot',3,3,3]+['foot']*5, blade=[4,9,20,48,74,84,90,94,112], bend=dict(Spine=[0,5,12,12,8,0,0,2,4])),
    # Haft Check: both fists and the shaft between them, driven into his chest
    'kurokiba.check': dict(source=MAGIC+'2H Magic Attack 04', kind='palm', frames=[18,22,25,31,35,38,45,60], strikes=[3], cancel=5, ground=['foot','foot',2]+['foot']*5, lead='haft', blade=[116,108,102,78,78,82,92,112], bend=dict(Spine=[-4,-11,-17,12,19,17,8,4])),
    # Ankle Reap: once right round, folded over it, and the beard through the ankle
    'kurokiba.reap': dict(source=AXE+'melee attack 360 low', kind='low', frames=[8,13,18,19.5,30,35,37,40,45,53], strikes=[4], cancel=7, blade=[146,162,172,175,-16,-20,-14,0,24,90]),
    # Rising Edge: down on the knee with it, the edge turned over, and all the way up
    'kurokiba.rise': dict(source=MAGIC+'2H Magic Attack 05', kind='slash', frames=[14,16,18.4,19.2,31.5,40,46,53,66,80], strikes=[4], cancel=7, ground='foot', blade=[140,160,177,183,370,424,452,466,472,476], roll=[40,120,180,180,180,180,190,220,320,360]),
    # Executioner's Drop (Special): gathered, off both feet, and all of it down on him
    'kurokiba.drop': dict(source=AXE+'melee run jump attack', kind='slash', frames=[20,25,33,40,44,50,54,57,60,67,84], strikes=[5], cancel=8, ground=['foot','foot',12,18,16,4]+['foot']*5, blade=[116,112,140,160,171,48,-26,-34,-36,-24,20],
                          bend=dict(Spine=[6,15,-6,-12,-18,10,17,16,12,8,4])),
    # Falling Wedge, out of the air
    'kurokiba.wedge': dict(source=GREAT+'jump attack', kind='slash', frames=[22,26,29.5,33,36,40,57], strikes=[3], cancel=5, blade=[130,150,165,30,-38,-34,30], bend=dict(Spine=[0,-10,-16,14,24,18,4])),

    # ---------------------------------------------------------------- Punch: the haft choked up, one hand, the quick half of the weapon
    'cleaver.hack': dict(source=SHIELD+'slash', kind='slash', frames=[6,11,15,19,22,25,30,37], strikes=[3], cancel=5, hands=['both']+['right']*6+['both'], slide=[-6,-16,-18,-18,-18,-16,-12,-4], point=arms(CARRY,[.7,0,0,0,0,0,0,.8]),
                         blade=[128,146,162,16,-22,-26,0,100], bend=dict(Spine=[0,-6,-10,8,12,11,6,4])),
    'cleaver.hack2': dict(source=SHIELD+'slash (3)', kind='slash', frames=[10,15,18,23,26,29,34,42], strikes=[3], cancel=5, enter=False, hands='right', slide=[-18,-18,-18,-18,-18,-16,-12,-4], lead='poll', blade=[-60,-130,-152,2,64,92,108,118],
                          bend=dict(Spine=[10,14,17,4,-4,-5,-2,2]), point=arms(CARRY,[0,0,0,0,0,0,0,.8])),
    # the same knock with a long step under it
    'cleaver.stepHack': dict(source=SHIELD+'attack (3)', kind='slash', frames=[9,13,17,18.5,23,27,28,28.7,29.4,31], strikes=[4], cancel=7, hands=['both']+['right']*8+['both'], slide=[-6,-14,-18,-18,-18,-18,-18,-16,-12,-4], point=arms(CARRY,[.7]+[0]*8+[.8]),
                             blade=[128,150,166,171,14,-24,-28,-26,0,100]),
    'cleaver.lowHack': dict(source=SHIELD+'slash (5)', kind='low', frames=[7,12,15,19,22,25,31,38], strikes=[3], cancel=5, hands=['both']+['right']*6+['both'], slide=[-6,-16,-18,-18,-18,-16,-12,-4], point=arms(CARRY,[.7,0,0,0,0,0,0,.8]), blade=[124,142,156,2,-24,-26,0,100]),
    'cleaver.airChop': dict(source=SHIELD+'attack', kind='slash', frames=[19,23,27,33,37,41,55], strikes=[3], cancel=5, hands='right', slide=-18, blade=[120,144,160,14,-30,-26,60], bend=dict(Spine=[0,-6,-12,10,14,8,4])),

    # ---------------------------------------------------------------- Kick: the axe over his shoulder, the boot does the work
    'cleaver.kick': dict(source=AXE+'melee attack kick ver. 2', kind='kick', frames=[12,15,18,22,25,27,31,38], strikes=[3], cancel=5, limb=('RightFoot',.84), blade=[124,127,130,136,132,129,126,124], hands='right', point=arms(CARRY,[1,.95,.9,.7,.7,.8,.9,1])),
    'cleaver.pushKick': dict(source=GREAT+'kick (2)', kind='kick', frames=[10,15,18.5,23,28,31,35,43], strikes=[3], cancel=5, limb=('LeftFoot',.84), blade=[124,130,136,156,150,140,132,124], hands='right', point=arms(CARRY,[1,.9,.8,.5,.5,.6,.8,1])),
    'cleaver.lowKick': approved('Sweep',[124,127,130,130,130,127,125,124],CARRY,hands=one_hand(8)),
    'cleaver.airKick': approved('DropKick',[124,131,137,143,147,147,141,131,124],hands=one_hand(9)),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([124,127,131,135,139,141,141,139,135,131,127,125,124], [124,128,132,135,137,137,137,135,133,130,127,125,124], [124,128,132,136,138,138,137,134,130,126,124]))

# Back into his stance, and out of it, he steps: no foot slides through the deck (render.py, stepping). Not his approved kicks, and nothing in the air.
for _k, _c in CLIPS.items():
    if _k.startswith('kurokiba.') and _k!='kurokiba.wedge' or _k in ('cleaver.hack','cleaver.hack2','cleaver.stepHack','cleaver.lowHack','cleaver.kick','cleaver.pushKick'):
        _c['steps'] = True

# Where his feet are in every drawing, so that the foot he stands on keeps its place on the deck while the game carries him (render.py, planted). Written by plant_feet.py from its table of steps
# together with the travel in KurokibaMoves.Poses.cs: a clip whose frames, exposures or windows change is planted again.
for _k, _rows in json.loads(Path(__file__).with_name('kage_kurokiba_feet.json').read_text()).items():
    CLIPS[_k]['plant'] = _rows

# How long each move of KurokibaMoves.cs and of the family is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its
# drawings where the time goes. Once played_kage.json has an entry KageKurokiba (the exporter's), that one is taken and this table is not read.
MOVES = {**{'kurokiba.'+k:v for k,v in dict(
    chop=[44,[[15,17]]], poll=[46,[[16,18]]], hew=[56,[[21,25]]], hook=[56,[[18,20],[28,34]]], cleave=[56,[[20,24]]], haul=[42,[[12,15]]], check=[38,[[12,15]]], reap=[48,[[17,20]]], rise=[50,[[17,21]]],
    drop=[56,[[22,26]]], wedge=[44,[[12,28]]]).items()}, **{'cleaver.'+k:v for k,v in dict(
    hack=[36,[[12,14]]], hack2=[40,[[14,16]]], stepHack=[46,[[17,19]]], lowHack=[40,[[13,15]]], hew=[54,[[21,25]]], kick=[35,[[12,14]]], pushKick=[40,[[13,15]]], lowKick=[35,[[11,16]]],
    airKick=[44,[[6,34]]], airChop=[36,[[10,16]]]).items()}}


def timed():
    """This set's entry of played_kage.json: how many frames of a fight each exposure is on show, at the slowest anything plays it. What every weapon shares is Iwakudaki's."""
    shared = json.loads(Path(__file__).parents[1].joinpath('played_kage.json').read_text())['KageIwakudaki']
    found = {k:shared[k] for k in ('BackStep','GetUp','HitRecoil','Kunai','CompassHeel','ReturningHeel','TurningSideKick','Walk','Run')}
    him = dict(moves=MOVES,speed=1.)
    for key,clip in CLIPS.items():
        names = [m for m in (key,*clip.get('moves',())) if m in MOVES]
        if names:
            found[key] = [round(v,3) for v in played.stays(him,key,len(clip['frames']),clip.get('strikes',[]),names,0)]
    return found


CHARACTER = dict(BASE, id='KageKurokiba', anchors=True, clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-kurokiba-render',
                 dest='KageKurokiba', manifest='kage_kurokiba_anims.json', leaps=(*BASE['leaps'],'kurokiba.wedge','cleaver.airChop'),
                 dress=('characters.kage_kurokiba_parts','Kurokiba'), weapon=dict(model='kurokiba', hilt=(18,0), tip=(58.4,-10.6), hold=(14,21)))
