"""Kage with Ryujin, the dragon trident (SAN-325): a storm lancer, low and wide behind a level shaft, the right fist on the butt by his rear hip and the left one far out on the
braid, the fork at the height of the foe's lead shoulder. He holds the space before him, and whoever is in the air belongs to him.

It must not read as Mizuchi, whose shaft runs through his right hand. Here the right hand never leaves the butt: the left one slides (lead), or lets go of it altogether, as in
the impale after a catch. Each blow is a take of its own with its own footwork, hips and shoulders. The clip only says which way the shaft lies and where the left hand has it.
The table has two exposures of windup, the second the furthest coil, then contact: the shaft goes round, or through, between the two. hauled() below makes the heavy blows out of them: two metres of shaft are lifted,
drawn back, held there, and only then sent, and what comes after takes as long again.

The model and lead: kage_ryujin_parts.py. The moves, their frames and their cues: docs/weapon-moves/ryujin.md.
"""
import json
from pathlib import Path
import played
from characters.kage_hauled import SIX, hauled
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, SHIELD, approved, techniques
from moves_body import laid

MAGIC = 'Pro Magic Pack/Standing '
DODGE = 'Agile/Standing Dodge Backward'
REST = GREAT+'idle (3)'                 # its hands lie at the hip from 32 to 71
CUT, PASS, WHIRL, UPPER = GREAT+'slash', 'Agile/Thrust Slash', GREAT+'high spin attack', MAGIC+'1H Magic Attack 03'
SLIDE, SCYTHE, STRIDE = GREAT+'slide attack', GREAT+'slash (5)', GREAT+'slash (2)'
SPELL, JAVELIN, LEAP, AIR = MAGIC+'2H Cast Spell 01', MAGIC+'1H Magic Attack 01', GREAT+'jump attack', SHIELD+'attack'
PROD, LUNGE, WHIP, DIG, HAMMER, STABS = GREAT+'attack', 'Polearm/Bayonet Stab', MAGIC+'2H Magic Attack 02', MAGIC+'2H Magic Attack 05', MAGIC+'2H Magic Area Attack 01', 'Agile/Stabbing'
AREA = MAGIC+'2H Magic Area Attack 02'
SNAP, SIDE, FLIP, HOOK = AXE+'melee attack kick ver. 1', GREAT+'kick (2)', 'Bosses/Flip Kick(1)', 'Capoeira/rasteira 1'

FRONT, BACK = 29, 25                    # mm from his hips to each foot
STAND = dict(front=FRONT, back=BACK, reach=.92, flat=True)
HOP = 2.4                               # mm between the deck and his lower foot in the skip that brings him in, where the take stands on the spot
CARRY, LEAD = 14, 25                    # how the shaft rises to the fork, and where the left hand holds it
RU, RF = -128, -34                      # his right arm at rest: upper arm, forearm


def arm(upper, fore, weight=.95):
    """The right arm aimed in the picture plane. The left one finds the shaft by itself."""
    return dict(RightArm=(upper,weight), RightForeArm=(fore,weight))


GUARD = arm(RU,RF)
FALLS = laid(CARRY,8,fling=10)          # how the fork goes over with him and comes to rest (moves_body.py)
# Legs of a blow in the air: tucked, because physics gives the height
TUCKED = dict(RightUpLeg=(-28,.9), RightLeg=(-122,.9), LeftUpLeg=(-52,.9), LeftLeg=(-118,.9))


def one(count, *free):
    """hands: on these exposures the left one is off the braid."""
    return ['right' if k in free else 'both' for k in range(count)]


def home(take, last):
    """The take as far as the frame last. A third of a second later he is in the stance, and gets there from that pose by the shortest way (steps), not by the take's own.
    A key every five frames: between two that lie far apart the renderer blends and does not play the take (FAR in render.py)."""
    return [(k,take,k) for k in range(1,last,5)]+[(last,take,last),(last+10,REST,40)]


CLIPS = {
    # ---------------------------------------------------------------- between the blows
    'Idle': dict(source=REST, frames=[34,40,46,52,58,64], blade=[CARRY,CARRY+1,CARRY+2,CARRY+2,CARRY+1,CARRY], loop=True, fps=12, cancel=0, period=36, calm=.7, stand=STAND, bend=dict(Spine=11), point=GUARD, lead=LEAD),
    'Walk': dict(source=GREAT+'walk', frames=[1,6,11,16,21,26,31,36], blade=[14,15,16,15,14,15,16,15], loop=True, cancel=0, period=41, bend=dict(Spine=11), point=GUARD, lead=LEAD),
    # Over the shoulder with the dragon's head behind him, both fists before his chest.
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[157,160,158,157,160,158], loop=True, cancel=0, period=18, lead=11, point=arm(-58,16,.9)),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,10,19,28,37,46], blade=[12,13,14,14,13,12], loop=True, fps=12, cancel=0, period=51, point=arm(-128,-30,.9), lead=22),
    'Jump': dict(source=AXE+'jump', frames=[7,13,19,25,31,37,45], blade=[CARRY,10,24,34,26,14,CARRY], cancel=1, ground='body', air=True, lead=22, point=arm([RU,-134,-118,-108,-112,-124,RU],[RF,-40,-14,-4,-10,-26,RF],.9)),
    # The shaft goes across him, from his hip to the fork over his brow.
    'Block': dict(moves=['spear.guardRaise','spear.counterGuard'], source=[(0,REST,34),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,3,7,10], blade=[CARRY,42,64,68], cancel=0,
                  stand=dict(STAND,reach=.92), point=arm([RU,-108,-92,-90],[RF,-24,-10,-8]), lead=[LEAD,26,27,27]),
    # The blow is met on the braid and turned down between the horns.
    'Parry': dict(source=AXE+'block react large', frames=[1,3,6,9,30,41], blade=[68,48,24,30,40,CARRY], cancel=3, settle=True, stand=dict(STAND,reach=.92),
                  point=arm([-90,-70,-60,-66,-104,RU],[-8,2,-4,-8,-20,RF]), lead=[27,25,22,22,24,LEAD]),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[3,7,11,17,29,45], blade=[CARRY,26,38,32,22,CARRY], cancel=4, settle=True, stand=dict(STAND,reach=.92), bend=dict(Spine=[0,-20,-26,-20,-8,4]),
                      point=arm(RU,RF,[.9,.5,.4,.5,.8,.95]), lead=22),
    'BackStep': dict(moves=['backflip'], source=DODGE, frames=[3,8,12,17,22,28,36,48], blade=[CARRY,12,8,6,7,11,15,CARRY], cancel=6, settle=True, bend=dict(Spine=[2,-2,-4,-4,0,2,4,4]), point=GUARD, lead=[LEAD,22,20,20,20,22,24,LEAD]),
    'Death': approved('Death',FALLS['Death'],hands='right'), 'Launched': approved('Launched',FALLS['Launched'],hands='right'),
    'GetUp': approved('GetUp',FALLS['GetUp'],{k:([v[0]]*10,[0]*6+[.25,.55,.85,.95]) for k,v in GUARD.items()},hands=['right']*6+['both']*4,lead=LEAD,moves=[]),
    'Kunai': dict(moves=['kunai'], source=REST, kind='palm', frames=[34,37,39,41,51], blade=[CARRY,21,23,21,CARRY], strikes=[1], cancel=4, hands=['right']*5, limb=('LeftHand',.27), stand=STAND, bend=dict(Spine=[4,4,4,2,4]),
                  point=dict(RightArm=(RU,.95), RightForeArm=(RF,.95), LeftArm=([212,-24,-22,-52,0],[1,1,1,1,0]), LeftForeArm=([196,14,14,0,0],[1,1,1,1,0]))),

    # ---------------------------------------------------------------- the string (Weapon x3)
    # The fork over his right shoulder and down across the foe, the lead foot stamping in under it.
    'ryujin.check': dict(source=home(CUT,26), kind='slash', frames=[7,13,18,21,26,36], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot','foot','foot'], sink=([0, 3, 8, 10, 9, 0],[0, 0, 5, 7, 5, 0]), steps=True, blend=[4], bend=dict(Spine=[2,-14,18,30,24,10]), blade=[52,128,12,-26,-32,0], lead=[24,20,18,18,20,LEAD]),
    # Out of that low carry: the rear foot passes, and the shaft goes through with the whole right side behind it.
    'ryujin.thrust': dict(moves=['spear.thrust','spear.stepPoke'], source=[(0,PASS,11),(6,PASS,17),(15,PASS,26),(18,PASS,29),(24,PASS,35),(36,REST,40)], kind='thrust', frames=[0,6,15,18,24,36], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot',HOP,'foot'], sink=([0, 2, 10, 11, 7, 0],[0, 0, 5, 6, 4, 0]), steps=True, blend=[4], bend=dict(Hips=[0,-4,12,12,8,0], Spine=[2,-10,18,20,14,4], RightArm=[0,0,-14,-14,0,0]), blade=[4,8,2,2,6,CARRY], lead=[32,34,12,12,18,LEAD]),
    # Once right round with the fork trailing behind him, sunk to the deck, and up under the foe with it.
    'ryujin.prongs': dict(moves=['spear.twinFang','spear.crescentCleave'], source=[(0,WHIRL,10),(10,WHIRL,20),(13,WHIRL,23),(16,UPPER,19),(23,UPPER,26),(27,UPPER,30),(31,UPPER,34),(42,UPPER,46),(54,REST,40)], kind='spin', frames=[1,7,12,16,23,27,31,42,54], strikes=[4], cancel=6, ground=[HOP,HOP,HOP,HOP,'foot','foot','foot',HOP,'foot'], sink=([0, 0, 0, 0, 4, 3, 3, 2, 0],[0, 0, 0, 0, 4, 4, 3, 2, 0]), steps=True, blend=[3,7], bend=dict(Spine=[10,14,10,26,14,-10,-12,0,4]),
                          blade=[4,0,-8,-14,18,52,58,40,CARRY], weapon_yaw=[-30,-130,-250,-318,-360,-360,-360,-360,-360], lead=[20,16,16,18,14,14,16,20,LEAD]),

    # ---------------------------------------------------------------- Weapon and a direction
    # On both knees under whatever comes, the shaft level at his hip, and up onto one foot with all of it.
    'ryujin.impale': dict(moves=['spear.dashSkewer'], source=[(0,SLIDE,4),(5,SLIDE,9),(12,SLIDE,18),(20,SLIDE,28),(29,SLIDE,37),(32,SLIDE,40),(37,SLIDE,43),(49,REST,38),(56,REST,42)], kind='thrust', frames=[0,5,12,20,29,32,37,49], strikes=[4], cancel=6, steps=True, blend=[6], ground=[HOP,'body','body','body','body','body','body','foot'], bend=dict(Spine=[12,8,-6,-6,26,28,20,4], RightArm=[0,20,40,0,-16,-16,0,0]), blade=[12,4,2,4,4,5,10,CARRY], lead=[LEAD,30,34,34,12,12,20,LEAD]),
    # The fork goes back over his shoulder and the rear side comes through with the gold end.
    'ryujin.butt': dict(moves=['spear.vault'], source=home(STABS,36), kind='palm', frames=[12,19,26,29,36,46], strikes=[2], cancel=4, limb=('RightHand',.5), ground=[HOP,HOP,'foot','foot',HOP,'foot'], sink=([0, 2, 12, 13, 11, 0],[0, 0, 4, 5, 3, 0]), steps=True, blend=[4], bend=dict(LeftUpLeg=[0, 0, -16, -16, -12, 0], Spine=[0,-12,14,18,12,4], Hips=[0,-4,10,10,6,0]), stance_yaw=[44,56,6,2,10,46], chest_yaw=[44,70,-40,-52,-30,42], blade=[70,130,184,188,186,36], lead=[18,18,22,22,20,LEAD]),
    # On his haunches, and the whole shaft round before him a hand over the deck.
    'ryujin.sweep': dict(moves=['spear.sweep','spear.poke2'], source=home(SCYTHE,20), kind='low', frames=[2,6,11,14,20,30], strikes=[2], cancel=4, ground=[HOP,HOP,HOP,HOP,'foot','foot'], steps=True, blend=[4], bend=dict(Spine=[4,-4,16,20,16,4]), blade=[0,-10,-14,-14,-10,CARRY], weapon_yaw=[60,140,20,-44,-60,0], lead=[20,14,14,14,16,LEAD]),
    # Sunk behind the fork, and up off both legs with it, the horns open to the sky.
    'ryujin.fork': dict(source=home(SPELL,46), kind='thrust', frames=[17,28,38.5,42,46,56], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot','foot','foot'], sink=([0, 0, 9, 5, 4, 0],[0, 0, 5, 4, 3, 0]), steps=True, blend=[4], bend=dict(Spine=[10,20,4,-8,-10,4]), blade=[4,-6,46,66,68,24], lead=[26,28,18,16,18,LEAD]),
    # What a catch goes on into: he levers the foe down before him, draws the shaft back past his ear, and throws all of it through him with one arm.
    'ryujin.claim': dict(source=[(0,SPELL,44),(5,JAVELIN,12),(12,JAVELIN,19),(21,JAVELIN,28),(26,JAVELIN,33),(33,JAVELIN,40),(42,JAVELIN,49),(52,JAVELIN,59)], kind='thrust', frames=[0,5,12,21,26,33,42,52], strikes=[3], cancel=5, enter=False, ground=['foot','foot',HOP,'foot','foot','foot','foot','foot'], sink=([0, 0, 3, 12, 13, 11, 4, 0],[0, 0, 0, 3, 4, 3, 1, 0]), steps=True, blend=[0,1], hands=one(8,3,4,5), bend=dict(RightArm=[0,0,14,-42,-46,-36,-6,0], LeftUpLeg=[0, 0, 0, -16, -18, -14, -4, 0], Hips=[0,0,-6,14,16,12,4,0], Spine=[-10,-6,-14,18,20,16,8,4]),
                         blade=[68,36,4,3,2,4,12,CARRY], lead=[18,28,34,14,14,14,20,LEAD]),
    # Special: off both feet with the fork behind his head, and down out of the leap into the deck with it.
    'ryujin.storm': dict(source=[(0,LEAP,7),(7,LEAP,14),(12,LEAP,19),(18,LEAP,25),(22,LEAP,29),(27,STRIDE,54),(29,STRIDE,56),(33,STRIDE,57),(45,REST,40)], kind='slash', frames=[0,7,12,18,22,27,29,33,45], strikes=[5], cancel=7, steps=True, blend=[4,7], ground=[HOP,HOP,20,42,38,17,'foot','foot','foot'],
                         sink=([0,0,0,0,0,0,8,7,0],[0,0,0,0,0,0,6,5,0]), bend=dict(Hips=[0,0,-6,-12,-6,10,0,0,0], Spine=[8,0,-12,-26,-20,-6,8,6,4], RightArm=[0,0,0,0,0,-62,-6,0,0], LeftUpLeg=[0,0,0,0,0,34,0,0,0], LeftLeg=[0,0,0,0,0,22,0,0,0], RightUpLeg=[0,0,0,0,0,-22,0,0,0]), blade=[30,60,98,136,110,-46,-33,-32,CARRY], lead=[22,22,18,16,16,12,12,14,LEAD]),

    # ---------------------------------------------------------------- the trident out of his hands
    # Tidal Harpoon: all of it past his ear and away, one arm, and the whole body after it. From the fifth exposure on it is in the air and not in this picture
    'ryujin.harpoon': dict(source=[(k,JAVELIN,k) for k in range(6,50,4)]+[(50,JAVELIN,50),(60,REST,40)], kind='thrust', frames=[6,12,18.5,26,29,33,37,42,50,60], strikes=[3], cancel=7, ground=['foot','foot',HOP,HOP,'foot','foot','foot','foot','foot','foot'],
                           sink=([0,2,3,9,12,13,13,11,4,0],[0,0,0,3,3,4,4,3,1,0]), steps=True, blend=[8], carry=['hand']*4+['none']*6, hands=['both','both']+['right']*7+['both'], bend=dict(Spine=[0,-6,-14,8,16,20,20,16,6,0]),
                           blade=[10,6,3,2,2,2,2,4,10,CARRY], lead=[22,28,34,14,14,14,14,16,20,LEAD]),
    # Lightning Recall: the empty hand out after it, a jerk back to his ear, and it is there
    'ryujin.recall': dict(source=[(0,JAVELIN,30),(4,JAVELIN,26),(8,JAVELIN,22),(12,JAVELIN,18),(16,JAVELIN,14),(20,JAVELIN,12),(32,REST,40)], kind='thrust', frames=[0,4,8,12,16,20,32], strikes=[4], cancel=5, ground=[HOP]+['foot']*6, steps=True, blend=[5],
                          sink=([4,7,7,8,10,8,0],[0,2,1,1,2,1,0]), carry=['none']*4+['hand']*3, hands=['right']*5+['both']*2, bend=dict(Spine=[10,14,4,-6,-10,2,4]), blade=[CARRY,CARRY,CARRY,CARRY,38,24,CARRY], lead=[LEAD,LEAD,LEAD,LEAD,28,27,LEAD]),
    # Storm Blink: both fists on the shaft where it stands in the deck, and it comes up out of the ground through whoever is there
    'ryujin.blink': dict(source=[(k,AREA,k) for k in range(36,72,4)]+[(72,AREA,72),(84,REST,40)], kind='slash', frames=[36,38,42,44,48,53,58,63,72,84], strikes=[4], cancel=7, enter=False, ground=['foot','foot','foot','foot','foot',4,3,'foot','foot','foot'], steps=True, blend=[8],
                         sink=([8,10,10,9,6,0,0,0,2,0],[0,0,0,0,2,2,1,0,0,0]), bend=dict(Spine=[26,28,24,18,2,-14,-18,-14,-4,4]), blade=[-80,-80,-78,-70,-12,56,82,84,58,CARRY], lead=[20,18,16,16,14,14,16,18,22,LEAD]),

    # ---------------------------------------------------------------- in the air
    'ryujin.plunge': dict(moves=['spear.airSweep','spear.airDive'], source=AIR, kind='thrust', frames=[20,25,32,34,36], strikes=[2], cancel=4, settle=False, ground='body', air=True, bend=dict(Hips=[0,-8,16,20,14], Spine=[0,-12,14,16,12]), blade=[40,82,-46,-54,-50], lead=[22,22,16,16,18]),
    'ryujin.airJab': dict(moves=['spear.airPoke'], source=PASS, kind='thrust', frames=[51,56,63.5,65,69], strikes=[2], cancel=4, settle=False, ground='body', air=True, point=TUCKED, bend=dict(Spine=[0,-8,20,22,12]), blade=[14,2,-12,-14,-8], lead=[26,32,14,14,18]),

    # ---------------------------------------------------------------- Punch: short work with the fork
    'ryujin.jab': dict(source=home(PROD,24), kind='thrust', frames=[6,11,17,18.5,24,34], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot','foot','foot'], sink=([0, 3, 12, 13, 8, 0],[0, 0, 4, 5, 3, 0]), steps=True, blend=[4], bend=dict(RightUpLeg=[0, 0, 24, 24, 14, 0], LeftUpLeg=[0, 0, -8, -8, -4, 0], Spine=[2,-12,16,18,10,4], RightArm=[0,20,-20,-22,0,0]), stance_yaw=[46,56,18,14,30,46], chest_yaw=[44,70,-4,-10,20,43], blade=[16,16,6,6,12,CARRY], lead=[28,32,14,14,20,LEAD]),
    # Bent back with the horns behind his head, and the whole back throws them down over a guard.
    'ryujin.rake': dict(source=home(WHIP,53), kind='slash', frames=[13,27,39.5,44,53,63], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot','foot','foot'], sink=([0, 2, 10, 12, 10, 0],[0, 0, 4, 6, 5, 0]), steps=True, blend=[4], bend=dict(Spine=[0,-8,16,28,18,8]), blade=[70,138,2,-32,-28,4], lead=[20,18,18,18,20,LEAD]),
    'ryujin.step': dict(moves=['spear.lunge','spear.counterThrust'], source=home(LUNGE,43), kind='thrust', frames=[13,19,31,35,43,53], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot',HOP,'foot'], sink=([0, 3, 7, 8, 6, 0],[0, 0, 3, 4, 3, 0]), steps=True, blend=[4], bend=dict(Hips=[0,-4,10,10,6,0], Spine=[2,-8,18,20,12,4], RightArm=[0,20,-24,-26,-10,0]), stance_yaw=[46,58,14,10,20,46], chest_yaw=[44,72,-14,-20,4,43], blade=[12,8,0,0,6,CARRY], lead=[28,33,14,13,16,LEAD]),
    'ryujin.lowJab': dict(moves=['spear.lowPoke'], source=home(DIG,33), kind='low', frames=[12,17,24,27,33,43], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot','foot','foot'], steps=True, blend=[4], bend=dict(Spine=[2,-6,8,10,6,4], RightArm=[0,20,-10,-10,0,0]), stance_yaw=[48,56,20,16,30,46], chest_yaw=[46,68,-6,-12,20,43], blade=[10,2,-18,-18,-10,8], lead=[28,32,16,16,20,LEAD]),
    'ryujin.pin': dict(moves=['spear.skewer','spear.jab'], source=home(HAMMER,48), kind='thrust', frames=[24,31,38,41,48,58], strikes=[2], cancel=4, ground=[HOP,HOP,'foot','foot',HOP,'foot'], steps=True, blend=[4], blade=[30,-20,-52,-56,-50,10], lead=[22,24,18,18,20,LEAD]),

    # ---------------------------------------------------------------- Kick: the shaft in his right fist, out of the way
    'ryujin.kick': dict(moves=['spear.kick'], source=home(SNAP,28), kind='kick', frames=[11,15.5,20,22,28,38], strikes=[2], cancel=4, limb=('RightFoot',.84), ground=[HOP,HOP,'foot','foot',HOP,'foot'], sink=([2, 5, 9, 9, 6, 0],[0, 0, 0, 0, 0, 0]), steps=True, blend=[4], bend=dict(Spine=[4,2,-14,-14,-4,4], RightUpLeg=[0,0,-4,-4,0,0]), hands=one(6,1,2,3,4), blade=[34,52,60,58,46,CARRY], lead=LEAD),
    'ryujin.push': dict(moves=['spear.pushKick'], source=home(SIDE,31), kind='kick', frames=[8,14,21.5,25,31,41], strikes=[2], cancel=4, limb=('LeftFoot',.84), head='free', ground=[HOP,HOP,'foot','foot','foot','foot'], sink=([2, 6, 10, 10, 6, 0],[0, 0, 0, 0, 0, 0]), steps=True, blend=[4], hands=one(6,1,2,3,4), blade=[30,60,86,88,74,CARRY], lead=LEAD),
    # Over the planted fork: head over heels along the shaft, and the heels come down first.
    'ryujin.vault': dict(source=[(0,FLIP,16),(4,FLIP,20),(8,FLIP,24),(12,FLIP,28),(17,FLIP,33),(22.5,FLIP,38.5),(26,FLIP,42),(31,FLIP,47),(44,REST,40)], kind='kick', frames=[0,4,8,12,17,22.5,26,31,44], strikes=[5], cancel=7, limb=('RightFoot',.84), head='free', hands=one(9,2,3,4,5,6,7), steps=True, blend=[7], ground=[HOP,HOP,12,18,20,14,8,HOP,'foot'], air=True,
                         blade=[-20,-50,-76,-104,-140,-190,-220,-300,-346], lead=LEAD),
    'ryujin.lowKick': dict(moves=['spear.lowKick'], source=home(HOOK,28), kind='kick', frames=[7,12.5,18.5,21,28,38], strikes=[2], cancel=4, limb=('LeftFoot',.84), ground=[HOP,HOP,'foot','foot','foot','foot'], sink=([0, 2, 4, 4, 3, 0],[0, 0, 0, 0, 0, 0]), steps=True, blend=[4], hands=one(6,1,2,3,4), blade=[30,50,66,68,56,CARRY], lead=LEAD),
    'ryujin.airKick': approved('DropKick',[20,34,48,58,60,58,48,34,CARRY],hands='right',air=True),
}
# The heavy blows at the pace of two metres of iron
for _k, _at, _ground in (('check',SIX,['foot','foot',HOP,HOP]+['foot']*6), ('thrust',SIX,['foot',HOP,HOP,HOP]+['foot']*4+[HOP,'foot']), ('butt',SIX,['foot','foot',HOP,HOP]+['foot']*4+[HOP,'foot']),
                         ('sweep',SIX,['foot','foot',HOP,HOP,HOP]+['foot']*5), ('fork',SIX,['foot',HOP,HOP,HOP]+['foot']*6), ('rake',SIX,['foot','foot',HOP,HOP]+['foot']*6),
                         ('step',SIX,['foot',HOP,HOP,HOP]+['foot']*4+[HOP,'foot']), ('pin',SIX,['foot','foot',HOP,HOP]+['foot']*4+[HOP,'foot']),
                         ('prongs',[0,1,2,2.9,3,4,5,6,6.5,7,8],[HOP]*5+['foot']*4+[HOP,'foot']), ('impale',[0,1,2,2.9,3,4,5,5.5,6,7],[HOP]+['body']*8+['foot']),
                         ('claim',[0,1,1.93,2,3,4,4.5,5,6,7],['foot','foot',HOP,HOP]+['foot']*6), ('storm',[0,.93,1,2,3,4,5,6,6.5,7,8],['foot','foot',HOP,20,42,38,17]+['foot']*4)):
    CLIPS['ryujin.'+_k] = hauled(CLIPS['ryujin.'+_k],_at,_ground)

# The three kicks he has with every weapon (KageArts.cs): the trident goes round with him in his right fist
CLIPS.update(techniques([CARRY,40,70,100,124,132,134,132,116,90,60,36,CARRY],[CARRY,44,76,110,138,142,142,140,132,110,78,44,CARRY],[CARRY,30,48,64,74,76,74,66,50,32,CARRY],lead=LEAD))

# How long each move of RyujinMoves.cs is, and its hit windows. Change them there and here together, then draw the clip again: a clip gets its drawings where
# the time goes. Once played_kage.json has an entry KageRyujin (the exporter's), that one is taken and this table is not read.
MOVES = {'ryujin.'+k:v for k,v in dict(
    check=[36,[[12,14]]], thrust=[38,[[13,15]]], prongs=[46,[[16,19]]], impale=[44,[[16,19]]], butt=[34,[[12,13]]], sweep=[40,[[14,17]]], fork=[42,[[12,17]]], claim=[42,[[14,17]]], storm=[46,[[18,21]]],
    harpoon=[44,[]], recall=[34,[]], blink=[48,[[14,18]]],
    plunge=[40,[[10,28]]], airJab=[28,[[8,14]]],
    jab=[28,[[10,11]]], rake=[36,[[13,15]]], step=[36,[[13,15]]], lowJab=[28,[[10,11]]], pin=[38,[[14,17]]],
    kick=[27,[[9,10]]], push=[30,[[10,12]]], vault=[38,[[14,16]]], lowKick=[27,[[9,10]]], airKick=[28,[[6,15]]]).items()}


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


CHARACTER = dict(BASE, id='KageRyujin', clips=CLIPS, played=timed(), borrow=BORROWS, lender='KageCombat', canvas=1.8, out='kage-ryujin-render', dest='KageRyujin', manifest='kage_ryujin_anims.json',
                 leaps=(*BASE['leaps'],'ryujin.plunge','ryujin.airJab','ryujin.airKick'), dress=('characters.kage_ryujin_parts','Ryujin'),
                 weapon=dict(model='dragon_trident', hilt=(46,0), tip=(68.9,0), hold=(8.5,34)))
