"""Raikon's first phase, Pure Samurai (SAN-204): thirteen attacks of a master swordsman, all steel and weight.

The plan of every move, with its takes, effects and what to watch, is docs/raikon-sprite-moves.md. Fields: moves.py and the first lines of raikon_parts.py.
How they are made:
- A splice runs in the time of the fight, 30 a second, so that hair, cape and skirt swing as long as he stands and have come to rest before a hold.
  A long hold breathes (breathe).
- legs() plants his feet where a take would put them together or cross them. None is the take's own step.
- A sword that goes home or comes out of the scabbard is a blade of -8 with weapon_yaw 250: it points away from us, past his far hip, and is not seen to go
  through his belly. From there it comes round his far side to 360, so these clips end at 368, which is the 8 of his Idle.
"""
from characters.raikon_states import BLADE, CARRY, TURN, arm, sinking

HIS = 'Pro Melee Axe Pack/standing idle'
S = 'raikon:Great Sword Slash'
S1 = 'raikon:Great Sword Slash(1)'
S2 = 'raikon:Great Sword Slash(2)'
S3 = 'raikon:Great Sword Slash(3)'
S4 = 'raikon:Great Sword Slash(4)'
HILT_STRIKE = 'raikon:Great Sword Attack'
CAST = 'raikon:Great Sword Casting'
SLIDE = 'raikon:Great Sword Slide Attack'
BLOCK = 'raikon:Great Sword Blocking'
PUSH_KICK = 'raikon:Sword And Shield Kick'
STRAIGHT = 'raikon:Punching(1)'
DUCK = 'raikon:Dodging'
HOP_BACK = 'raikon:Dodging Back'
LEVEL = 'Standing Melee Attack Horizontal'
THRUST = 'Thrust Slash'


def filled(keys):
    """keys with every None replaced by the nearest value, and the weight of each: 0 where there was none."""
    known = [i for i,k in enumerate(keys) if k is not None]
    return [keys[min(known,key=lambda j:(abs(j-i),j))] for i in range(len(keys))], [int(k is not None) for k in keys]


def legs(*keys):
    """The point fields of both legs, one key an exposure: (how high his hips are, right foot, left foot), a foot being mm ahead of his hips, or that and
    the height of the ankle and the lean of the sole. None leaves the exposure to its take."""
    keys, weights = filled(keys)
    foot = lambda f: f if isinstance(f,tuple) else (f,5.8,0)
    found = sinking([k[0] for k in keys],[foot(k[1]) for k in keys],[foot(k[2]) for k in keys])
    return {bone:(angles if isinstance(angles,list) else [angles]*len(keys),weights) for bone,(angles,_) in found.items()}


def arms(*keys, weight=.92):
    """The point fields of his sword arm from (upper arm, forearm) in degrees, one an exposure. 'idle' is the carry of his Idle, None the take's own arm."""
    keys, weights = filled([tuple(CARRY[bone][0] for bone in CARRY) if k=='idle' else k for k in keys])
    return {bone:([k[i] for k in keys],[weight*w for w in weights]) for i,bone in enumerate(('RightArm','RightForeArm'))}


STANCE = (44,-26,27)                    # his feet as in Idle
IAI = (34,(-37,6.5,-14),31)             # the crouch over the sheathed sword
GUARDED = (46,-20,18)
SHOVE = (42.5,(-31,6.6,-14),27.5)              # behind the hilt of the Tsuba Press, and where the cleave starts
GUARD_ARM = (-46,40)
SWEEP = (27.5,(-35,7.6,-34),27)         # as low as a man in armour gets, for the sweep and the cut that rises out of it

CLIPS = {
    # Three cuts: down from the shoulder, back up along the same line, and after a long moment with the blade in the sky the whole of him comes down with it.
    'raikon.kesaGiri': dict(source=[(0,S,8),(10,S,18),(17,S,25),(19,S,27),(23,S,28),(29,S,24),(31,S,23),(38,CAST,20),(48,CAST,36),(56,S1,29),(58,S1,31),(61,S1,31.6),(75,S1,51)],
        frames=[0,3,6.5,9,10,17,19,23,26,29,31,36,40,43,46,48,56,57.5,60,61,65.5,70,75], strikes=[5,9,16], moves=['raikon.kesaGiri.storm'], kind='slash', hands=['right']+['both']*21+['right'],
        blade=[BLADE,62,120,132,136,-20,-44,-56,-42,46,62,92,104,108,110,112,-32,-44,-47,-46,-24,8,BLADE],
        weapon_yaw=[TURN,4]+[0]*13+[4,24,26,26,26,18,12,TURN], point=arms(*[None]*17,(-46,-30),(-48,-32),None,(-62,-26),(-98,-42),'idle'), wind='calm',
        bend=dict(Spine=[0,-2,-6,-8,-9,6,8,8,6,0,-3,-4,-5,-6,-7,-8,2,3,3,3,2,0,0])),
    # The hilt into the chest from a turn of the hips, and the boot after it before he has got his breath back.
    'raikon.pommelKick': dict(source=[(0,STRAIGHT,1),(4,STRAIGHT,5),(8,STRAIGHT,11),(10,STRAIGHT,13),(16,PUSH_KICK,12),(20,PUSH_KICK,17),(22,PUSH_KICK,19),(34,PUSH_KICK,30),(40,PUSH_KICK,36)],
        frames=[0,3,5,8,10,13,16,19,21,24,28,32,36,40], strikes=[3,7], kind='kick', blade=[BLADE,110,168,176,176,172,166,162,162,160,140,90,BLADE,BLADE], weapon_yaw=[TURN,-4,-14,-16,-16,-16,-14,-12,-12,-12,-8,0,6,TURN],
        hands='right', limbs=[('RightHand',.5)]*5+['foot']*9,
        bend=dict(Spine=[0,-5,-7,8,10,4,-2,-4,-4,-1,4,3,0,0], RightUpLeg=[0,0,0,0,0,0,12,18,13,14,20,6,0,0], RightLeg=[0,0,0,0,0,0,12,22,25,18,16,4,0,0]),
        point=legs(None,(43.5,-24,24),(42.5,-25,25),(41.5,(-31,6.8,-16),27),(41.3,(-31,7,-18),27.5),None,None,None,None,None,None,None,None,None), wind='calm'),
    # The sword goes home, he sinks over it and is still. Then it is out at the end of a lunge across the stage.
    'raikon.crimsonFlash': dict(source=[(0,HIS,1),(16,HIS,5),(18,S,54),(24,S,58),(42,HIS,4)],
        frames=[0,2,4,6.5,9,11.5,14,16,18,19.5,21,22.5,25,29,33,37,42], strikes=[8,10], moves=['raikon.crimsonFlash.storm','raikon.thunderSwing'], kind='spin',
        carry=['hand']*3+['back']*4+['hand']*10, hands=['right','right']+['draw']*6+['right']*4+['auto']*4+['right'],
        blade=[180-BLADE,84,-8,-8,-8,-8,-8,-8,0,4,8,11,14,17,23,32,BLADE], weapon_yaw=[180+TURN,200,250,250,250,250,250,250,364,360,358,356,356,358,362,366,360+TURN],
        stance_yaw=[50,44,38,36,34,34,33,20,-16,-18,-16,-12,-8,4,22,40,48], chest_yaw=[43,36,26,18,14,14,13,4,-30,-30,-26,-20,-12,2,18,34,42],
        bend=dict(Spine=[-6,-2,8,16,19,20,21,24,18,17,15,13,11,8,3,-3,-6]),
        point={**arms('idle',(-6,22),(-10,-50),(-20,-110),(-20,-120),(-20,-120),(-20,-120),(-10,-60),(-26,-8),(-24,-6),(-24,-4),(-26,-4),(-32,-8),(-46,-16),(-76,-30),(-106,-44),'idle'),
               **legs(STANCE,(43,-28,28),(39,-33,30),(36,(-36,6,-8),31),(34.6,(-37,6.5,-14),31),(34,(-37,6.5,-14),31),(33.4,(-37,6.5,-14),31),(33.6,(-36,8,-26),31),
                      (33,(-39,9.5,-38),33),(33,(-40,9.6,-40),33.5),(33.4,(-40,9.5,-40),33.5),(34,(-39.5,9.2,-38),33.5),(35.5,(-37,8,-30),33),(39,(-32,6.6,-14),31),(42,(-28,5.8,-2),29),(43.6,-26,27.5),STANCE)}, wind='calm'),
    # Down on one knee, the blade laid flat behind him, and round at the shins.
    'raikon.lowSweep': dict(source=[(0,S4,6),(6,S4,12),(12,S4,13),(16,S4,21),(18,S4,22),(26,S4,26),(37,S3,34),(43,S3,38)], frames=[0,2.5,5,7,9,11,16,18,21,25,30,35.5,43], strikes=[6],
        moves=['tachi.sweep'], kind='low', hands=['right']+['auto']*11+['right'], bend=dict(Spine=[0,2,4,5,6,6,8,8,7,5,3,0,0]), blade=[180-BLADE,66,-4,-5,-6,-7,-23,-24,-21,-10,10,28,BLADE], weapon_yaw=[180+TURN,180,166,156,150,146,8,-4,-6,-4,0,6,TURN],
        point=legs(STANCE,(35,(-30,6.8,-18),26),(30,(-33,7.4,-30),26),(28.6,(-33.5,7.6,-33),26),(28.2,(-33.5,7.6,-33),26),(28,(-34,7.6,-34),26),SWEEP,SWEEP,(27.7,(-35,7.6,-34),27),
                   (29.5,(-34.5,7.4,-31),27),(34.5,(-32.5,6.9,-20),27),(40.5,(-28,6,-6),27),STANCE), wind='calm'),
    # Off the knee of the sweep and up through him.
    'raikon.risingCut': dict(source=[(0,S4,22),(3,S2,20),(7,S2,25),(9,S2,26),(12,S2,28),(27,S2,51)], frames=[0,3,7,9,11.5,15,19,23,27], strikes=[2],
        kind='slash', enter=False, hands=['auto']*4+['both']*4+['right'], blade=[-24,-34,52,76,82,76,60,46,BLADE], weapon_yaw=[-4,-2,0,0,0,2,4,6,TURN],
        point={**arms(None,None,None,None,(28,62),(6,46),(-34,10),(-80,-24),(-110,-46)), **legs(SWEEP,(33.5,(-33,7.6,-32),28),None,None,None,None,None,None,None)}, wind='calm'),
    # The blade upright before his face and he behind it like a post.
    'raikon.ironGuard': dict(source=[(0,HIS,1),(4,BLOCK,3),(14,BLOCK,13),(24,BLOCK,18),(28,HIS,5)], frames=[0,2,4.5,9,14,14,14,14,14,14,20,23,26,28], strikes=[1], breathe=True,
        moves=['raikon.redlineCounter','raikon.redlineCounterShort'], kind='none', settle=True, enter=True, blade=[BLADE,66,88,91,92,92,92,92,92,92,84,68,52,BLADE],
        weapon_yaw=[TURN,4]+[0]*8+[0,2,6,TURN], hands=['right']+['both']*11+['right']*2, stance_yaw=58, chest_yaw=50, bend=dict(Spine=[-6,-2,2,-1,3,3,3,3,3,3,5,4,0,-4]),
        point={**arms('idle',(-66,-6),GUARD_ARM,(-48,37),GUARD_ARM,GUARD_ARM,GUARD_ARM,GUARD_ARM,GUARD_ARM,GUARD_ARM,(-54,14),(-74,-16),(-104,-40),'idle'),
               'LeftArm':([-62]+[-104]*12+[-62],[.95]+[0]*11+[.95,.95]),'LeftForeArm':([-48]+[-32]*12+[-48],[.95]+[0]*11+[.95,.95]),
               **legs(STANCE,(45,-23,22),*[GUARDED]*9,(45.5,-22,21),(45,-24,24),STANCE)}, wind='calm'),
    # The answer: out of the guard on a short step, thrown back and cut down through him.
    'raikon.ironGuardSlash': dict(source=[(0,BLOCK,13),(3,S3,17),(5,S3,20),(7,S3,22),(9,S3,23),(20,S3,38)], frames=[0,3,5,7,9,13,17,20], strikes=[2],
        moves=['raikon.redlinePunish'], kind='slash', enter=False, blade=[92,140,-22,-34,-28,-6,20,BLADE], weapon_yaw=[0,0,0,0,0,2,6,TURN], hands=['both']*7+['right'],
        stance_yaw=[58,20,-10,-20,-24,-14,14,44], chest_yaw=[50,20,-10,-22,-26,-12,14,40], bend=dict(Spine=[3,-6,6,10,8,4,0,0]),
        point={**arms(GUARD_ARM,None,None,None,None,None,None,None), **legs(GUARDED,None,None,None,None,None,None,None)}, wind='calm'),
    # A hop back with the sword going home, a coil over it, one arm at full length, and both hands back down across the first cut.
    'raikon.sheatheCross': dict(source=[(0,HOP_BACK,16),(4,HOP_BACK,23),(8,HOP_BACK,33),(10,HOP_BACK,38),(12,HIS,3),(14,HIS,5),(18,S2,25),(20,S2,26),(24,S3,16),(28,S3,20),(30,S3,22),(46,S3,38)],
        frames=[0,2.5,5,8,10.5,12.5,14,18,19.5,21.5,24,28,29.5,31,35,39,43,46], strikes=[7,11], moves=['raikon.sheatheCross.storm'], kind='slash',
        carry=['hand']*3+['back']*3+['hand']*12, hands=['right','right']+['draw']*5+['right','right']+['both']*8+['right'],
        blade=[180-BLADE,84,-8,-8,-8,-8,-8,4,16,100,146,-14,-26,-32,-20,2,26,BLADE], weapon_yaw=[180+TURN,200,246,250,250,250,250,362,360,360,360,360,360,360,360,362,366,360+TURN],
        slide=[0]*7+[6,6]+[0]*9, stance_yaw=[50,50,54,58,56,52,40,-16,-10,0,10,-10,-20,-24,-20,-8,18,44], chest_yaw=[43,44,44,40,36,30,18,-24,-14,0,10,-10,-20,-26,-22,-8,18,41],
        bend=dict(Spine=[-2,-4,-4,2,10,15,18,14,10,-3,-6,6,8,8,6,3,0,0]),
        point={**arms('idle',(-40,40),(-14,-60),(-24,-110),(-24,-120),(-22,-120),(-10,-60),(-14,0),(-6,10),None,None,None,None,None,None,None,None,None),
               **legs(None,None,None,(43,-20,(20,11,8)),(40,(-24,6,-8),24),(37.5,(-28,6.4,-13),27),(37.5,(-28,8,-24),27),(38.5,(-33,8.6,-32),30),(39.5,(-33,8.4,-30),29.5),(42.5,(-28,7,-16),25),
                      None,None,None,None,None,None,None,None)}, wind='calm'),
    # Both fists at his collar and the hilt shoved into the chest. What follows a hit is the cleave.
    'raikon.tsubaPress': dict(source=HILT_STRIKE, frames=[2,5,8,11,16,17,18,22,28,35], strikes=[4], moves=['raikon.tsubaPress.storm'], kind='palm', hands=['right']+['both']*8+['right'],
        limb=('RightHand',.5), blade=[BLADE,84,130,146,144,142,136,96,52,BLADE], bend=dict(Spine=[0,-5,-9,-10,10,12,10,5,2,0]),
        point=legs(None,(44,-24,25),(42.5,-25,25),(41.5,-26,26),SHOVE,SHOVE,(42.7,(-30,6.3,-10),27.5),(43.4,-27,27),(44,-25,26),None), wind='calm'),
    # Out of the shove: a step in with the hilt rising beside his cheek, held, and down to the deck with his whole back.
    'raikon.overheadCleave': dict(source=[(0,HILT_STRIKE,17),(4,S1,10),(10,S1,16),(18,S1,20),(24,S1,28),(27,S1,31),(33,S1,31.6),(47,S1,51)],
        frames=[0,4,7,10,12.5,15,17,18,24,26,29,33,33,36,40,44,47], strikes=[8], moves=['raikon.overheadCleave.storm','raikon.stormBreak'], kind='slash', enter=False, hands=['both']*16+['right'],
        blade=[142,122,110,112,116,118,119,120,-30,-44,-47,-46,-46,-34,-4,24,BLADE], bend=dict(Spine=[12,2,-3,-5,-6,-7,-8,-8,2,3,3,3,3,2,1,0,0]),
        point={**legs(SHOVE,*[None]*16), **arms(*[None]*9,(-36,-26),(-41,-30),None,None,(-54,-34),(-74,-34),(-102,-44),'idle')},
        stance_yaw=[24,28,30,28,26,26,26,24,-40,-44,-42,-42,-42,-32,-6,22,46], chest_yaw=[20,30,36,36,36,36,36,34,-34,-44,-42,-42,-42,-32,-4,20,42],
        weapon_yaw=[0]*7+[4,24,26,26,26,26,22,16,10,TURN], wind='calm'),
    # The bait is a true level cut from far behind him. It breaks off, he skids in under it with the sword at his hip, and the point comes out in one line.
    'raikon.whirlwindFeint': dict(source=[(0,LEVEL,6),(6,LEVEL,14),(9,LEVEL,18),(12,DUCK,20),(16,DUCK,22),(20,THRUST,26),(23,THRUST,30),(25,THRUST,31),(31,THRUST,37),(44,LEVEL,62)],
        frames=[0,3,5.5,8.5,12,16,20,23,25,27,31,35,40,44], strikes=[7], kind='thrust', hands='right', blade=[180-BLADE,66,4,6,4,2,0,3,3,3,8,20,34,BLADE],
        weapon_yaw=[180+TURN,184,186,192,60,4,0,0,0,0,0,2,6,TURN], bend=dict(Spine=[0,-3,-5,-4,10,14,8,12,12,11,8,5,0,0]), slide=[0,0,0,0,0,-4,-6,6,7,7,4,0,0,0],
        stance_yaw=[50,60,64,66,40,34,34,4,0,0,6,18,34,46], chest_yaw=[50,60,66,70,36,30,40,-10,-14,-14,0,16,32,42],
        point={**arms(None,None,None,None,(-120,-30),(-140,-24),(-158,-14),(-26,6),(-24,6),(-24,6),(-44,-4),(-80,-26),(-110,-44),'idle',weight=.85),
               **legs(None,None,None,(41,-28,27),(38.5,(-30,6.2,-8),30),(37,(-32,6.8,-14),32),(36.8,(-32,7,-18),31),(36,(-37,8.6,-30),32),(35.6,(-37.5,8.8,-32),32.5),(35.8,(-37.5,8.8,-32),32.5),
                      (37.5,(-35,7.6,-22),32),(41,(-29,6,-6),30),(43,-26,28),STANCE)}, wind='calm'),
    # The helmet splitter: the blade to the sky, held there while he comes on, and into the deck. It is stuck, and he hangs on it.
    'raikon.kabutoWari': dict(source=[(0,CAST,8),(5,CAST,16),(9,CAST,24),(19,CAST,34),(21,S1,20),(26,S1,28),(28,S1,31),(46,S1,32.4),(56,S1,38),(68,S1,52)],
        frames=[0,4,7.5,11,14,16.5,19,21,26,28,36,46,46,46,46,46,46,50,59,68], strikes=[8], breathe=True, kind='slash', hands=['right']+['both']*18+['right'],
        blade=[BLADE,72,96,100,102,103,104,114,-36,-50,-58,-60,-60,-60,-60,-60,-60,-52,-6,BLADE], bend=dict(Spine=[0,-2,-4,-5,-6,-7,-8,-4,2,3,3,6,6,6,6,6,6,3,1,0]),
        stance_yaw=[44,30,20,16,16,16,16,6,-20,-22,-24,-26,-26,-26,-26,-26,-26,-25,-4,46], chest_yaw=[42,34,28,24,24,24,24,10,-24,-28,-30,-32,-32,-32,-32,-32,-32,-28,-2,42],
        weapon_yaw=[TURN,4]+[0]*5+[4,24]+[26]*9+[14,TURN], point=arms(*[None]*8,(-29,-20),(-29,-19),(-33,-24),*[None]*6,(-44,-31),(-84,-36),'idle'), wind='calm'),
    # Torn out of the deck and up through him.
    'raikon.kabutoWari.rise': dict(source=[(0,S1,32),(4,SLIDE,37),(8,SLIDE,42),(10,SLIDE,43),(13,SLIDE,44),(27,S3,38)], frames=[0,4,8,10,13,17,22,27],
        strikes=[2], kind='slash', enter=False, hands=['both']*2+['right']*6, blade=[-58,-70,58,80,84,70,50,BLADE], bend=dict(Spine=[4,6,0,-4,-5,-2,0,0]),
        point={**arms(None,(-56,-44),(30,72),(48,84),(46,80),(-10,34),(-70,-16),'idle'), **legs(None,None,None,None,None,(43,-21,20),(44,-24,24),STANCE)}, weapon_yaw=[26,16,0,0,0,2,6,TURN], wind='calm'),
}
