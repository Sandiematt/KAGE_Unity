"""Phase 2, Storm Blade: the same swordsman, faster and wilder, the storm in his blade (SAN-205). The plan of every move is docs/raikon-sprite-moves.md.
Fields: moves.py and the first lines of raikon_parts.py.

His takes give the trunk, the arms and the timing. Where a take is too light on its feet for him, or drags a knee, his legs are planted by hand: footing()
says how high his hips are and where each foot stands. aim() does the same for an arm. An exposure left None there is the take's own.
"""
from math import cos, radians, sin

from characters.raikon_states import ANKLE, FLAT, SOCKET, leg, raised

S = 'raikon:Great Sword Slash'
S2 = 'raikon:Great Sword Slash(2)'
S3 = 'raikon:Great Sword Slash(3)'
S4 = 'raikon:Great Sword Slash(4)'
CAST = 'raikon:Great Sword Casting'
SLIDE = 'raikon:Great Sword Slide Attack'
POWER = 'raikon:Great Sword Power Up'
SIDE_KICK = 'raikon:Great Sword Kick(1)'
TWO_KICKS = 'raikon:Kicking(1)'
UPPERCUT = 'raikon:Back Flip To Uppercut'
TAKEDOWN = 'raikon:Double Leg Takedown - Attacker'
L_ELBOW = 'raikon:Elbow Uppercut Combo'
JABS = 'raikon:Punch Combo'
DASH = 'raikon:Punch To Elbow Combo'
LEVEL = 'Standing Melee Attack Horizontal'
STAB = 'Polearm/Bayonet Stab'

HEEL, TOE = (-4.8,-ANKLE), (7.8,-ANKLE)


def filled(keys):
    """The keys with every None replaced by the nearest one given, so that an angle does not wander while its weight is 0."""
    given = [i for i,k in enumerate(keys) if k]
    return [keys[min(given,key=lambda g:(abs(g-i),g))] for i in range(len(keys))]


def aim(side, *keys, weight=.92):
    """The point fields of an arm from (upper arm, forearm[, weight]) in degrees, one an exposure. None leaves the exposure to the take."""
    if not any(keys):
        return {}
    on = [(k[2] if len(k)>2 else weight) if k else 0 for k in keys]
    return {side+bone:([k[i] for k in filled(keys)],on) for i,bone in enumerate(('Arm','ForeArm'))}


def foot(x, lean=0, up=0):
    """An ankle over a foot whose flat ankle would stand x mm ahead of his hips. lean below 0 has him on the ball of the foot, above 0 on the heel.
    up is how far the foot is off the deck."""
    px, pz = HEEL if lean>0 else TOE
    c, s = cos(radians(lean)), sin(radians(lean))
    return x+px-(px*c-pz*s), up-(px*s+pz*c), lean


def footing(*keys):
    """The point fields of both legs from (height of his hips, near foot, far foot), one an exposure. None leaves the exposure to the take,
    and None for a foot leaves that leg to it."""
    out = {}
    for side,which in (('Right',1),('Left',2)):
        own = [k if k and k[which] else None for k in keys]
        on = [int(bool(k)) for k in own]
        if not any(on):
            continue
        found = [(*leg(k[which][0],k[which][1]-(raised(k[0],k[1],k[2])-SOCKET)),FLAT+k[which][2]) for k in filled(own)]
        for i,bone in enumerate(('UpLeg','Leg','Foot')):
            out[side+bone] = [round(f[i],1) for f in found],on
    return out


KNEEL = (33,foot(-13,-42),foot(22))        # down on the near knee, the far foot flat ahead of him
PLANT = (32,foot(-14,-42),foot(27))        # and further ahead, for a sword between his feet

CLIPS = {
    # The blade to the sky, his chest thrown back under it, then down on one knee with all of it.
    'raikon.raijinArc': dict(source=[(0,CAST,8),(6,CAST,16),(10,CAST,26),(14,CAST,40),(18,CAST,52),(24,CAST,69),(26,CAST,72),(30,CAST,77),(36,CAST,111),(42,CAST,122),(46,CAST,133)],
        frames=[0,6,10,12,14,18,24,26,28,30,34,38,42,46], strikes=[6], moves=['raikon.skyfall'], kind='slash',
        ground=['foot','foot','foot','foot','foot','foot','foot','body','body','body','body','foot','foot','foot'],
        bend=dict(Spine=[0,-4,-8,-9,-10,-12,4,6,4,2,0,0,0,0]),
        blade=[40,70,94,98,102,124,-34,-44,-44,-44,-31,-2,27,40], wind='gust'),
    # Low behind the sword, one long stride into the blink, and out of it with the knee already up. The blade hangs back out of the way until the foot is
    # down, then cuts level.
    'raikon.thunderStep': dict(source=[(0,DASH,5),(5,DASH,12),(8,DASH,14),(14,DASH,24),(18,SIDE_KICK,19),(23,SIDE_KICK,25),(25,SIDE_KICK,27),(29,SIDE_KICK,33),(32,LEVEL,20),(36,LEVEL,29),(38,LEVEL,31),(40,LEVEL,33),(54,LEVEL,62)],
        frames=[0,4,7,8,11,14,18,20,23,25,29,32,36,38,40,45,50,54], strikes=[8,12], kind='kick',
        limbs=['foot','foot','foot','foot','foot','foot','foot','foot','foot','foot',None,None,None,None,None,None,None,None], hands='right',
        bend=dict(LeftUpLeg=[0,0,0,0,0,0,0,0,20,16,0,0,0,0,0,0,0,0], Spine=[0,4,8,9,12,14,10,5,0,0,0,0,0,0,0,0,0,0]),
        blade=[140,60,-6,-10,-14,-14,-6,0,6,6,4,4,2,0,6,20,34,40],
        weapon_yaw=[188,182,180,180,180,180,180,180,180,180,184,190,4,-8,-12,0,0,8],
        stance_yaw=[60,55,49,48,38,30,84,94,116,86,68,44,16,8,8,16,32,46], chest_yaw=[53,51,48,46,38,36,58,72,88,86,72,66,-18,-36,-32,-10,20,38],
        point=aim('Right',None,(-128,-140,.8),(-146,-166),(-148,-168),(-152,-172),(-152,-172),(-146,-164),(-142,-160),(-140,-158),(-140,-158),(-146,-164),None,None,None,None,None,None,None),
        wind='gust'),
    # Sinks onto a long lunge with the point at the deck behind him. The arm comes up from under him and takes him off his feet, his near knee driven up. The
    # game gives the height: his hips stay where they are while his feet change under him, and he lands deep, the other foot ahead.
    'raikon.skySplitter': dict(source=[(0,UPPERCUT,98),(5,UPPERCUT,106),(8,UPPERCUT,109),(14,UPPERCUT,117),(17,UPPERCUT,121),(20,UPPERCUT,123),(26,CAST,110),(34,CAST,118),(48,CAST,132)],
        frames=[0,4,7,8,8,14,17,19,20,25,29,34,39,44,48], strikes=[5], kind='slash', hands='right',
        ground=['foot','foot','foot','foot','foot','body','body','body','body','foot','body','foot','foot','foot','foot'],
        blade=[40,120,206,208,210,388,440,448,446,420,384,388,394,399,400], stance_yaw=[-20,-10,0,0,0,-14,-20,-10,0,14,20,22,26,32,40],
        chest_yaw=[-20,-4,14,20,20,-24,-34,-20,-6,16,22,24,28,34,40], bend=dict(Spine=[0,4,10,12,14,-4,-10,-8,-2,10,14,8,2,0,0]),
        point={**aim('Left',None,(-60,-10,.7),(-46,-6),(-44,-2),(-44,-2),(-70,-20,.6),None,None,None,None,None,None,None,None,None),
               **aim('Right',None,None,None,None,None,(4,24),(54,74),(60,80),(58,76),(-10,20,.8),(-60,-20,.7),(-84,-40,.6),None,None,None),
               **footing(None,None,None,None,None,(48,foot(8,-24),foot(-18,-44)),(50,foot(10,-30,17),foot(-12,-62)),(50,foot(12,-26,20),foot(-15,-66)),(49,foot(2,-20,6),foot(4,-30)),
                         (39,foot(-20,-30),foot(20)),(32,foot(-22,-46),foot(22)),(38,foot(-23,-30),foot(24)),None,None,None)}, wind='gust'),
    # The storm gathers in the open palm before his belt, the sword held out behind him, all his weight on the near leg. Then the whole of it goes into one step.
    'raikon.staticPalm': dict(source=[(0,JABS,8),(8,JABS,16),(13,JABS,20),(15,JABS,21),(20,JABS,23),(32,JABS,62)], frames=[0,4,7,8,8,8,13,15,16,18,23,28,32],
        strikes=[6], kind='palm', limb=('LeftHand',0.5), left='open', hands='right', blade=[40,112,200,200,202,204,190,188,186,170,116,64,40],
        bend=dict(Spine=[0,-4,-8,-9,-10,-11,14,17,16,12,4,0,0]),
        stance_yaw=[48,58,68,72,72,72,44,42,42,44,47,48,48], chest_yaw=[44,58,72,78,78,78,48,46,46,47,46,44,42],
        point={**aim('Left',(-96,-80,.3),(-104,-20),(-112,4),(-114,8),(-116,10),(-118,12),(-10,-4),(-8,-2),(-10,-4),(-28,-18,.8),(-64,-46,.6),(-80,-62,.5),(-80,-62,.4),weight=.95),
               **aim('Right',None,(-128,-120),(-150,-168),(-152,-170),(-154,-172),(-156,-174),(-160,-176),(-160,-176),(-158,-174),(-150,-164),(-130,-100),(-108,-38),(-122,-50)),
               **footing((47,foot(-25),foot(26)),(45.5,foot(-24),foot(22)),(42,foot(-20),foot(18,-14)),(41.5,foot(-20),foot(17,-18)),(41,foot(-20),foot(17,-20)),(40.5,foot(-20),foot(17,-22)),
                         (38,foot(-32,-30),foot(33)),(36.5,foot(-33,-34),foot(34)),(37,foot(-33,-32),foot(33)),(39.5,foot(-30,-22),foot(30)),(43,foot(-26,-8),foot(28)),(46,foot(-25),foot(27)),(47,foot(-25),foot(26)))},
        wind='gust'),
    # Left foot, and off it with the right before the left is down: two different kicks in one hop. Then the blade forehand from far behind, across him, and
    # backhand out of there. His hips swing with it and do not go round.
    'raikon.tempestWheel': dict(source=[(0,TWO_KICKS,5),(6,TWO_KICKS,13),(9,TWO_KICKS,16),(13,TWO_KICKS,20),(15,TWO_KICKS,22),(19,TWO_KICKS,26),(21,TWO_KICKS,29),(25,TWO_KICKS,37),(29,S,17),(34,S,24),(36,S,26),(40,S,24),(42,S,22),(54,S,4)],
        frames=[0,3,6,8,10,13,15,17,19,21,25,29,34,36,40,42,45,48,51,54], strikes=[5,8,12,14], kind='kick',
        limbs=['foot','foot','foot','foot','foot','foot','foot','foot','foot','foot','foot',None,None,None,None,None,None,None,None,None],
        ground=['foot','foot','foot','foot','foot','foot','natural','natural','natural','foot','foot','foot','foot','foot','foot','foot','foot','foot','foot','foot'],
        hands=['right']*11+['both']*5+['right']*4,
        bend=dict(LeftUpLeg=[0,0,0,0,10,18,14,0,0,0,0,0,0,0,0,0,0,0,0,0]),
        blade=[140,60,-10,-14,-14,-10,-8,-8,-6,-4,0,6,2,-12,4,24,28,34,39,40],
        weapon_yaw=[188,182,180,180,180,180,180,180,180,180,180,188,4,-34,-6,30,20,8,4,8],
        point={'RightUpLeg':([4]*9+[-9]*11,[0]*8+[.95,1,.3]+[0]*9), 'RightLeg':([-44]*9+[-11]*11,[0]*8+[.95,1,.3]+[0]*9),
               **aim('Left',None,None,None,None,None,None,None,None,None,None,None,None,None,None,None,None,(-56,-20,.8),(-60,-40),(-62,-46),(-62,-48)),
               **aim('Right',None,(-128,-130,.8),(-144,-162),(-146,-166),(-148,-168),(-150,-170),(-150,-170),(-148,-168),(-148,-168),(-150,-170),(-150,-166,.8),None,None,None,None,(-70,20,.5),(-104,-6,.8),(-116,-34,.9),(-122,-48,.9),None)}, wind='gust'),
    # The point goes to the deck behind him and stays there for two long, low strides. He steps past it, and it comes up from under him to above his head.
    'raikon.fulminationDrag': dict(source=[(0,TAKEDOWN,8),(5,TAKEDOWN,14),(8,TAKEDOWN,18),(20,TAKEDOWN,33),(24,S2,20),(28,S2,24),(30,S2,25),(34,S2,27),(46,S2,50)],
        frames=[0,4,7,8,11,14,17,20,24,28,30,32,34,37,40,43,46], strikes=[9], moves=['raikon.fulminationDrag.storm'], kind='slash',
        hands=['right','right','right','right','right','right','right','right','right','both','both','both','both','both','both','both','both'],
        blade=[40,120,222,227,228,228,228,230,292,426,442,444,436,420,408,402,400],
        stance_yaw=[42,46,50,54,56,56,54,52,34,-14,-26,-20,-8,10,24,34,40], chest_yaw=[34,40,46,48,50,46,40,46,34,-16,-26,-16,4,20,30,36,40],
        bend=dict(Spine=[0,6,10,12,16,18,18,16,14,-6,-10,-8,-4,0,0,0,0]),
        point={**aim('Right',None,(-126,-122,.8),(-116,-128),(-115,-127),(-116,-128),(-118,-130),(-117,-129),(-114,-124),(-96,-74),(20,60,.8),(30,80,.8),(30,80,.8),(20,70,.7),(-20,10,.5),(-50,-30,.4),(-70,-50,.4),None),
               **footing(None,(45,foot(-25,-10),foot(27)),(41,foot(-29,-22),foot(29)),(39,foot(-31,-30),foot(31)),
                         (37,foot(-30,-48,3),foot(14)),(39.5,foot(1,-30,9),foot(-22,-26)),(38,foot(33),foot(-32,-42)),(39.5,foot(2),foot(-8,-32,9)),
                         (39,foot(-24,-20),foot(26)),(44,foot(-28,-34),foot(25)),(45,foot(-27,-34),foot(24)),(45,foot(-27,-30),foot(24)),(45,foot(-26,-20),foot(24)),None,None,None,None)},
        wind='gust'),
    # Hurls the tachi, holds the tether with the open hand, leans on it and springs after it. He is down at the hilt, tears it out and carries it round him in
    # one whole circle. The sword is gone from exposure 6 to 11.
    'raikon.arcAnchor': dict(source=[(0,S,7),(8,S,15),(12,S,18),(16,S,25),(22,S,27),(30,DASH,16),(36,SLIDE,34),(40,SLIDE,38),(43,SLIDE,41),(45,SLIDE,42),(58,S,1)],
        frames=[0,4,8,10,11,12,16,18,20,22,27,30,36,40,43,45,47,49,51,53,55,58], strikes=[14], kind='spin',
        carry=['hand']*6+['none']*6+['hand']*10, right='open', hands=['auto']*6+['right']*16,
        blade=[40,70,150,168,174,178,0,0,0,0,0,0,-120,-180,-268,-350,-354,-348,-338,-330,-323,-320],
        stance_yaw=[34,46,58,62,63,64,-10,-14,-12,-6,6,12,34,40,34,20,16,18,24,30,36,40],
        chest_yaw=[30,58,82,92,94,96,-16,-22,-18,-10,8,16,40,50,38,12,8,12,22,30,36,40],
        bend=dict(Spine=[0,-2,-6,-8,-9,-10,8,12,10,6,8,14,12,2,-6,2,6,4,2,0,0,0]),
        point={**aim('Right',None,None,None,None,None,None,(-8,2),(-6,4),(-8,2),(-14,-4),(-40,10),(-56,14),(-86,-100),(-168,-176),(-268,-270),(-352,-350),(-366,-360),(-376,-368),(-390,-380),(-410,-396),(-430,-410),(-440,-422)),
               **footing(None,(45,foot(-25),foot(25)),(41.5,foot(-22),foot(20,-10)),(40.5,foot(-21),foot(19,-14)),(40,foot(-21),foot(19,-16)),(39.5,foot(-21),foot(19,-18)),
                         (38,foot(-31,-34),foot(31)),(36.5,foot(-32,-36),foot(32)),(37.5,foot(-31,-34),foot(31)),(39,foot(-29,-30),foot(29)),(36,foot(-28,-40),foot(24)),(33,foot(-32,-52),foot(16,-12)),
                         KNEEL,(35,foot(-18,-42),foot(24)),(40,foot(-24,-36),foot(27)),(41,foot(-28,-32),foot(29)),(41,foot(-28,-28),foot(29)),(42.5,foot(-27,-20),foot(28)),(44.5,foot(-26,-8),foot(27)),(46,foot(-25),foot(27)),(47,foot(-25),foot(26)),(47.5,foot(-25),foot(26)))},
        wind='gust'),
    # The tether pulls the tachi back into the open hand he threw it with, and its weight swings him round.
    'raikon.arcAnchor.recall': dict(source=[(0,S,26),(6,S,24),(12,S,14),(20,S,2)], frames=[0,2,4,6,9,12,14,16,18,20], strikes=[4], kind='none', enter=False,
        settle=True, right='open', carry=['none']*4+['hand']*6, blade=[0,0,0,0,110,120,96,70,50,41],
        point=aim('Right',(-10,0),(-6,6),(-4,8),(-4,8),None,None,None,None,None,None,weight=.9), wind='gust'),
    # Over the shoulder, one wide cut down and through, and out of the crouch it ends in a second one level at the shins.
    'raikon.galeSever': dict(source=[(0,S3,12),(4,S3,15),(6,S3,16),(11,S3,20),(13,S3,22),(19,S4,10),(22,S4,12),(27,S4,18),(29,S4,20),(44,S4,34)],
        frames=[0,3,5,6,6,11,13,16,19,23,27,29,31,34,37,40,42,44], strikes=[5], kind='slash',
        bend=dict(Spine=[0,-3,-7,-9,-10,8,12,6,0,0,0,0,0,0,0,0,0,0]),
        blade=[40,70,126,136,140,-36,-52,-60,-14,-6,-8,-10,-12,-16,-7,12,31,40], weapon_yaw=[8,0,0,0,0,0,0,40,146,158,6,-8,-10,-4,0,0,0,8],
        point={**aim('Right',None,None,None,None,None,None,None,None,None,None,(-34,-6,.85),(-34,-6,.85),(-32,-4,.5),None,None,None,None,None),
               **footing(None,(46,foot(-25),foot(24)),(42.5,foot(-22),foot(20,-10)),(41.5,foot(-21),foot(19,-14)),(41,foot(-21),foot(19,-16)),(39,foot(-30,-34),foot(32)),(37.5,foot(-31,-38),foot(33)),
                      None,None,(23,foot(36),None),(22,foot(36),None),(21.7,foot(37),None),(20.7,foot(39),None),(24.4,foot(41),None),(31,foot(17,-12,5),foot(20)),(37,foot(-10,-26,2),foot(24)),(41,foot(-22,-30),foot(26)),(45,foot(-25,-12),foot(26)))}, wind='gust'),
    # In his last phase there is a third, after a breath with the blade over his head: down in front of him on a long step.
    'raikon.galeSever.storm': dict(source=[(0,S3,12),(4,S3,15),(6,S3,16),(11,S3,20),(13,S3,22),(19,S4,10),(22,S4,12),(27,S4,18),(29,S4,20),(35,CAST,30),(40,S2,43),(42,S2,45),(52,S2,52)],
        frames=[0,3,5,6,6,11,13,16,20,23,27,29,35,40,42,43,45,47,49,51,52], strikes=[5], kind='slash',
        bend=dict(Spine=[0,-3,-7,-9,-10,8,12,6,0,0,0,0,-10,16,22,20,14,8,3,0,0]),
        blade=[40,70,126,136,140,-36,-52,-60,-14,-6,-8,-10,130,-22,-36,-38,-36,-22,3,28,40],
        weapon_yaw=[8,0,0,0,0,0,0,40,146,158,6,-8,0,0,0,0,0,0,0,0,8],
        point={**aim('Right',None,None,None,None,None,None,None,None,None,None,(-34,-6,.85),(-34,-6,.85),None,None,None,None,None,None,None,None,None),
               **footing(None,(46,foot(-25),foot(24)),(42.5,foot(-22),foot(20,-10)),(41.5,foot(-21),foot(19,-14)),(41,foot(-21),foot(19,-16)),(39,foot(-30,-34),foot(32)),(37.5,foot(-31,-38),foot(33)),
                      None,None,(23,foot(36),None),(22,foot(36),None),(21.7,foot(37),None),(46,foot(-22),foot(14,-24)),(37,foot(-31,-36),foot(33)),(35,foot(-32,-40),foot(34)),(35,foot(-32,-40),foot(34)),(37,foot(-31,-34),foot(33)),(40,foot(-29,-24),foot(31)),
                      (43.5,foot(-27,-10),foot(29)),(46.5,foot(-25),foot(27)),None)}, wind='gust'),
    # The hilt back to his hip, the point on his man, and the whole of him behind it.
    'raikon.raikoThrust': dict(source=STAB, frames=[13,16,18,18.5,19,19.5,35,37,37.5,41,46,51,55,58,61], strikes=[6], kind='thrust',
        blade=[40,-10,2,2,2,2,0,0,0,-4,1,12,25,35,40], bend=dict(Spine=[0,-4,-7,-8,-9,-10,14,16,16,10,4,0,0,0,0]),
        slide=[0,0,-.6,-1,-1.2,-1.5,3.5,4,4,3,1,0,0,0,0],
        hands=['right']*5+['both']*5+['right']*5,
        point={**aim('Right',None,None,None,None,None,None,(-22,4),(-18,4),(-18,4),(-30,0,.8),(-60,-14,.5),None,None,None,None),
               **footing(None,None,None,None,None,None,(32.5,foot(-31,-42),foot(33)),(31.5,foot(-32,-44),foot(34)),(31.5,foot(-32,-44),foot(34)),(32.5,foot(-31,-42),foot(33)),(35,foot(-28,-32),foot(32)),None,None,None,None)}, wind='gust'),
    # Turns in behind the near shoulder and drives the far elbow out ahead of him. Then the point goes down over his fists while he draws himself up, and the
    # storm in it goes into the deck under him. He stays bent over it.
    'raikon.raijinCoil': dict(source=[(0,L_ELBOW,8),(4,L_ELBOW,14),(7,L_ELBOW,19),(9,L_ELBOW,21),(15,POWER,16),(20,POWER,20),(25,SLIDE,22),(27,SLIDE,24),(41,SLIDE,24.5),(60,S,1)],
        frames=[0,3,5,7,9,12,15,17,19,20,21,27,34,41,41,41,41,41,41,48,52,56,60], breathe=[13], strikes=[3], kind='palm', limb=('LeftForeArm',0),
        hands=['right']*5+['both']*16+['right']*2, ground=['foot']*11+['body']*8+['foot']*4,
        blade=[40,120,196,204,206,250,268,270,270,270,270,272,272,272,272,272,272,272,272,292,336,380,400],
        stance_yaw=[34,20,18,74,82,56,26,22,20,20,20,30,32,32,32,32,32,32,32,34,36,38,40], chest_yaw=[30,8,0,86,96,58,22,16,14,14,14,28,30,30,30,30,30,30,30,32,34,38,40],
        bend=dict(Spine=[0,4,8,15,18,8,-4,-6,-8,-9,-10,10,13,26,26,26,26,26,26,14,4,0,0]),
        point={**aim('Right',None,(-130,-126,.8),(-146,-164),(-152,-170),(-152,-170),(-110,-40),(-30,20),(-16,30),(-6,38),(0,42),(8,50),(-34,6),(-38,4),(-38,4),(-38,4),(-38,4),(-38,4),(-38,4),(-38,4),(-52,-10),(-70,-24,.7),(-96,-42,.6),None),
               'LeftShoulder':([0]*23,[0,0,.25,.95,.95,.35]+[0]*17),
               **aim('Left',None,(-100,10,.8),(-120,30),(4,142),(8,148),(-50,70,.6),None,None,None,None,None,None,None,None,None,None,None,None,None,None,None,None,None),
               **footing(None,(44,foot(-24),foot(18,-12)),(42,foot(-22),foot(16,-20)),(41,foot(-29,-26),foot(29)),(40,foot(-30,-30),foot(30)),(44,foot(-24,-12),foot(22)),(47,foot(-14),foot(13)),(47.6,foot(-13),foot(12)),(48,foot(-13,-6),foot(12)),(48.3,foot(-13,-14),foot(12,-8)),(48.6,foot(-13,-24),foot(12,-20)),
                         PLANT,PLANT,PLANT,PLANT,PLANT,PLANT,PLANT,PLANT,(37,foot(-19,-36),foot(24)),(42,foot(-24,-20),foot(26)),(46,foot(-25,-6),foot(26)),None)},
        wind='gust'),
}
