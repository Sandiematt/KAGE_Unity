"""Nagi's blows, from takes of the Combat Library re-aimed to the bell. The three tolls, both signatures and the vow are in nagi_arts.py, and The One Note in nagi_note.py; the moves are those of
docs/act3-sprite-moves/nagi.md, and their hit points of nagi_reach.json.

A blow is a table of moments, {time: {name: value}}, as in closeup.py, with these names besides:
  a              all four angles of the arms at once: (right upper arm, right forearm, left upper arm, left forearm)
  f b r          stand: front, back, reach
  holds left right iron    a word stays until the next one
Everything not named at a moment is eased between those that name it. toll() and hush() begin and end in the stance."""
from characters.nagi import AXE, GREAT, HUSH, LONG, MAGIC, SHORT, TOLL
from closeup import inside

BACKHAND, SPIN, DOWN, COMBO, KICK = AXE+'melee attack backhand', AXE+'melee attack 360 low', AXE+'melee attack downward', AXE+'melee combo attack ver. 3', AXE+'melee attack kick ver. 2'
STAND = AXE+'idle'
CASTING, SLIDE, WHIRL, RUN, SPELL = GREAT+'casting', GREAT+'slide attack', GREAT+'high spin attack', GREAT+'run (2)', 'Great Sword Pack/spell cast'
LIFT, PALMS, RINGS, UP, PUSH, CROUCH = MAGIC+'2H Magic Attack 01', MAGIC+'2H Magic Attack 02', MAGIC+'2H Magic Attack 05', MAGIC+'1H Magic Attack 03', MAGIC+'2H Magic Attack 04', MAGIC+'Idle To Crouch'
SPELLS = MAGIC+'2H Cast Spell 01'
WORDS = ('holds','left','right','iron')


def arms_of(pose):
    p = pose['point']
    return tuple(p[n][0] for n in ('RightArm','RightForeArm','LeftArm','LeftForeArm'))


REST = dict(a=arms_of(TOLL), spine=-6, neck=2, chest=34, hips=44, f=5, b=5, r=.994, cord=SHORT, loose=1, swing=-90, round=0, near=0, wind=.12)
LOW = dict(a=arms_of(HUSH), spine=13, neck=8, chest=26, hips=40, f=30, b=26, r=.90, cord=LONG, loose=1, swing=-90, round=0, near=0, wind=.2)


def moments(frames, keys, **more):
    """The fields of a clip from its moments."""
    names, table = {name for k in keys.values() for name in k}, {}
    for t,k in keys.items():
        k = dict(k)
        if 'a' in k:
            k.update(zip(('ra','rf','la','lf'),k.pop('a')))
        table[t] = k
    words = {w:[next((k[w] for t,k in sorted(table.items(),reverse=True) if t<=f and w in k),None) for f in frames] for w in WORDS if w in names}
    plain = {t:{n:v for n,v in k.items() if n not in WORDS} for t,k in table.items()}
    if any('set' in k for k in plain.values()):
        for t in (min(plain),max(plain)):
            plain[t].setdefault('set',0)
    # What one moment leaves out is on its way between the two that name it: closeup lets go of a limb there, and Nagi's arms are always led.
    for n in {n for k in plain.values() for n in k}-{'src','blow'}:
        known = sorted(t for t in plain if n in plain[t])
        for t,k in plain.items():
            if n not in k:
                a, b = max([u for u in known if u<t],default=known[0]), min([u for u in known if u>t],default=known[-1])
                k[n] = plain[a][n] if a==b else plain[a][n]+(plain[b][n]-plain[a][n])*(t-a)/(b-a)
    spec = inside(frames,plain)
    spec['point'] = {bone:(aim,.96) for bone,(aim,_) in spec['point'].items()}
    spec['stand'] = dict(front=spec.pop('f'),back=spec.pop('b'),reach=[round(v,3) for v in spec.pop('r')],flat=True)
    # Before a word is first said, the clip's own holds.
    words = {w:[v if v is not None else more.get(w,'belt') for v in said] for w,said in words.items()}
    if 'holds' in words:
        words['grip'] = [float(h=='right') for h in words['holds']]
    return {**spec, **more, **words}


def toll(take, frames, keys, strikes, kind='slash', **more):
    """A blow of the first phase, on one take. The left fist holds the bell and the right hand is free."""
    first, last = frames[0], frames[-1]
    keys = {first:{**REST,'src':(take,first)}, **keys, last:{**REST,'src':(take,last)}}
    return moments(frames,keys,**{**dict(kind=kind,strikes=strikes,cancel=len(frames)-3,holds='left',left='fist',right='open'),**more})


def hush(take, frames, keys, strikes, kind='slash', **more):
    """A blow of the second, on the sling: the right fist holds it and the left hand listens."""
    first, last = frames[0], frames[-1]
    keys = {first:{**LOW,'src':(take,first)}, **keys, last:{**LOW,'src':(take,last)}}
    return moments(frames,keys,**{**dict(kind=kind,strikes=strikes,cancel=len(frames)-3,holds='right',left='open',right='fist',stance='hush'),**more})


CLIPS = {
    # ================================================================ The Toll
    # The cord slips through the fist and the bell sinks behind the hem. Then the whole weight of it comes round and up.
    'nagi.weight': toll(BACKHAND, [9,13,17,20,21,27,34,36,39,45,52,59,67], {
        17: dict(a=(-116,-34,-150,-168), chest=62, hips=52, spine=-10, neck=6, cord=30, loose=0, swing=-52, round=150, f=8, b=8, r=.985, wind=.2),
        21: dict(a=(-120,-38,-158,-176), chest=66, hips=54, spine=-11, neck=7, cord=34, loose=0, swing=-48, round=172, f=9, b=9, r=.98, wind=.15),
        27: dict(a=(-92,-30,-80,-40), chest=30, hips=44, spine=0, cord=38, swing=-24, round=88, f=12, b=10, r=.97, wind=.5),
        34: dict(a=(-130,-150,-8,2), chest=-4, hips=34, spine=8, neck=0, cord=42, swing=-1, round=8, f=16, b=13, r=.955, wind=.8),
        36: dict(a=(-134,-156,-4,4), chest=-8, hips=32, spine=7, cord=43, swing=2, round=-6, f=16, b=13, r=.955, wind=.8),
        45: dict(a=(-118,-120,-20,10), chest=8, hips=36, spine=2, cord=34, loose=.2, swing=-40, round=-30, f=13, b=11, r=.965, wind=.5),
        52: dict(cord=20, loose=.7, swing=-76, round=-10, f=9, b=8, wind=.3)}, [6], canvas=2.7),
    # The bell scrapes round behind over the stone, and comes round at the ankles.
    'nagi.threshold': toll(SPIN, [7,11,15,19,20,26,30,32,35,39,44,48,52], {
        15: dict(a=(-54,-20,-134,-150), chest=60, hips=50, spine=10, neck=6, cord=26, loose=0, swing=-62, round=140, f=14, b=12, r=.95, wind=.2),
        20: dict(a=(-50,-14,-142,-158), chest=66, hips=54, spine=12, neck=6, cord=32, loose=0, swing=-44, round=176, f=17, b=15, r=.93, wind=.15),
        26: dict(a=(-70,-40,-84,-70), chest=30, hips=42, spine=20, cord=40, swing=-26, round=84, f=22, b=18, r=.90, wind=.5),
        30: dict(a=(-150,-170,-44,-30), chest=2, hips=34, spine=28, neck=-6, cord=46, swing=-13, round=6, f=27, b=22, r=.87, wind=.8),
        32: dict(a=(-154,-174,-42,-28), chest=0, hips=32, spine=28, neck=-6, cord=47, swing=-13, round=-6, f=27, b=22, r=.87, wind=.8),
        39: dict(a=(-130,-140,-50,-20), chest=12, hips=36, spine=20, cord=34, loose=.1, swing=-34, round=-34, f=22, b=18, r=.90, wind=.4),
        44: dict(a=(-100,-80,-36,0), spine=8, cord=20, loose=.6, swing=-70, round=-20, f=14, b=12, r=.95, wind=.3)}, [6], kind='low', canvas=2.7),
    # As high as both arms reach, held, and down with its mouth on the deck.
    'nagi.nightfall': toll(CASTING, [1,14,26,34,39,45,57,68,76,82,90,100,114,130], {
        14: dict(a=(20,50,20,60), chest=36, hips=44, spine=-8, neck=4, cord=SHORT, loose=.3, swing=-60, f=6, b=6, r=.99),
        26: dict(a=(84,86,80,84), chest=30, hips=42, spine=-12, neck=8, loose=0, swing=30, f=8, b=7, r=.99, wind=.15),
        39: dict(a=(98,98,94,96), chest=30, hips=42, spine=-16, neck=10, loose=0, swing=66, f=9, b=8, r=.99, wind=.12),
        45: dict(a=(98,98,94,96), chest=30, hips=42, spine=-16, neck=10, loose=0, swing=70, f=9, b=8, r=.99, wind=.12),
        57: dict(a=(66,58,62,54), chest=26, hips=40, spine=2, neck=2, swing=36, set=0, f=14, b=12, r=.96, wind=.7),
        68: dict(a=(-4,-16,-2,-14), chest=24, hips=38, spine=22, neck=-8, swing=-40, set=.35, set_at=52, f=23, b=20, r=.89, wind=.9),
        76: dict(a=(-34,-48,-32,-46), chest=24, hips=38, spine=32, neck=-10, swing=-90, set=1, set_at=52, f=28, b=24, r=.86, wind=.5),
        100: dict(a=(-36,-50,-34,-48), chest=24, hips=38, spine=32, neck=-8, swing=-90, set=1, set_at=52, f=28, b=24, r=.86, wind=.15),
        114: dict(a=(-60,-40,-30,-10), spine=14, swing=-90, set=0, set_at=40, f=16, b=14, r=.93)}, [7], cancel=11, canvas=2.3),
    # The mouth of the bell turns up, and the bell goes up after him.
    'nagi.swallow': toll(LIFT, [7,10,13,16,17,20,22,25,29,34,43,55,61], {
        13: dict(a=(-40,-20,-30,20), chest=36, hips=44, spine=12, neck=-14, loose=0, swing=10, f=13, b=12, r=.94),
        17: dict(a=(-46,-26,-40,30), chest=38, hips=45, spine=16, neck=-20, loose=0, swing=46, f=16, b=15, r=.92),
        20: dict(a=(-60,-40,20,50), chest=24, hips=40, spine=2, neck=-10, cord=8, swing=40, f=12, b=11, r=.96, wind=.5),
        22: dict(a=(-80,-60,56,60), chest=10, hips=36, spine=-4, neck=-8, cord=9, swing=46, f=9, b=8, r=.99, wind=.7),
        25: dict(a=(-88,-70,64,66), chest=6, hips=34, spine=-6, neck=-8, cord=11, swing=54, f=8, b=7, r=.994, wind=.6),
        34: dict(a=(-84,-60,60,70), chest=14, hips=38, spine=-9, neck=-4, cord=12, loose=0, swing=76, f=8, b=7, r=.99, wind=.3),
        43: dict(a=(-78,-40,24,60), chest=26, hips=42, spine=-7, cord=12, loose=.4, swing=-40, round=0, f=6, b=6)}, [6], kind='slash', canvas=2.3),
    # Low, and the bell does not come to rest: it climbs from the shins to the brow.
    'nagi.twoTolls': toll(PUSH, [1,5,9,12,14,18,22,26,30,33,36,40,44,50,58,66,76], {
        5: dict(a=(-100,-20,-30,-8), chest=40, spine=6, loose=.4, f=9, b=9, r=.975),
        9: dict(a=(-134,22,-26,-34), chest=44, hips=44, spine=12, loose=0, f=13, b=12, r=.945),
        12: dict(a=(-138,26,-26,-36), chest=45, hips=44, spine=13, loose=0, f=14, b=13, r=.94),
        14: dict(a=(-76,-50,-26,-44), chest=8, hips=42, spine=24, loose=0, swing=-80, near=1, f=20, b=17, r=.91, wind=.35),
        18: dict(a=(-74,-48,-26,-44), chest=7, hips=42, spine=26, loose=0, swing=-78, near=1, f=21, b=18, r=.90, wind=.45),
        26: dict(a=(-100,0,6,20), chest=24, hips=43, spine=4, loose=0, swing=-90, near=.4, f=12, b=11, r=.96, wind=.2),
        33: dict(a=(-112,56,34,52), chest=24, spine=-12, loose=0, swing=-90, near=0, f=7, b=6, r=.98),
        36: dict(a=(-114,60,35,53), chest=24, spine=-12, loose=0, swing=-90, near=0, f=7, b=6, r=.98),
        40: dict(a=(-42,34,38,50), chest=6, spine=-4, loose=0, swing=-72, near=1, f=14, b=12, r=.965, wind=.3),
        44: dict(a=(-40,34,38,50), chest=6, spine=-3, loose=0, swing=-68, near=1, f=15, b=13, r=.96, wind=.4),
        58: dict(a=(-68,10,12,34), chest=26, spine=-5, loose=.5, swing=-86, near=.4, f=9, b=8, r=.985, wind=.15)}, [4,10], kind='palm', cancel=14),
    # The ring is on its way back, and the palm is lifted already.
    'nagi.answer': toll(SPELL, [1,3,5,6,7,10,12,15,19,23,27,32], {
        3: dict(a=(-120,30,-14,14), chest=48, spine=-8, loose=.4),
        5: dict(a=(-146,48,-8,10), chest=58, spine=-10, loose=0),
        7: dict(a=(-150,52,-7,9), chest=60, spine=-10, loose=0),
        10: dict(a=(-40,0,-4,2), chest=0, spine=6, loose=0, swing=-62, near=1, f=15, b=13, r=.96, wind=.6),
        12: dict(a=(-38,2,-4,2), chest=-2, spine=7, loose=0, swing=-58, near=1, f=15, b=13, r=.96, wind=.6),
        19: dict(a=(-66,-10,-8,10), chest=16, spine=0, loose=.4, swing=-80, near=.7, f=9, b=8, r=.98, wind=.3)}, [5], kind='palm', cancel=8),
    # ---- chest to chest
    # The rim set on his breastbone, as gently as a cup; and then the palm on the bell, through him.
    'nagi.coldRim': toll(SPELLS, [1,5,9,12,13,17,20,24,29,30,35,37,43,52,60], {
        5: dict(a=(-90,-30,-30,30), chest=44, spine=-7, loose=.4, swing=-40),
        9: dict(a=(-104,-20,-70,40), chest=54, spine=-9, loose=0, swing=-12, f=8, b=8, r=.985),
        13: dict(a=(-108,-16,-78,40), chest=57, spine=-9, loose=0, swing=-8, f=9, b=8, r=.985),
        17: dict(a=(-118,-10,-30,8), chest=26, spine=4, loose=0, swing=-3, f=16, b=13, r=.955, wind=.3),
        20: dict(a=(-126,0,-30,8), chest=26, spine=4, loose=0, swing=-3, f=16, b=13, r=.955),
        29: dict(a=(-158,34,-32,10), chest=46, spine=0, loose=0, swing=-3, near=.3, f=16, b=13, r=.955),
        30: dict(a=(-160,36,-32,10), chest=46, spine=0, loose=0, swing=-3, near=.3, f=16, b=13, r=.955),
        35: dict(a=(-48,2,-24,4), chest=-2, hips=36, spine=12, loose=0, swing=0, near=1, f=21, b=17, r=.93, wind=.7),
        37: dict(a=(-46,4,-22,4), chest=-4, hips=35, spine=13, loose=0, swing=0, near=1, f=21, b=17, r=.93, wind=.6),
        43: dict(a=(-56,0,-30,14), chest=14, spine=5, loose=.2, swing=-30, near=1, f=15, b=13, r=.96, wind=.3),
        52: dict(near=.2, loose=.8, swing=-86)}, [5,10], kind='thrust', cancel=12),
    # One stroke beside his ear. Both arms are over him.
    'nagi.byTheEar': toll(COMBO, [8,12,16,19,20,24,27,30,34,40,46,54,60], {
        12: dict(a=(-90,10,-10,50), chest=44, spine=-8, loose=.3, swing=-60),
        16: dict(a=(-116,60,10,78), chest=50, spine=-10, loose=0, swing=-36, f=8, b=8, r=.985),
        20: dict(a=(-120,64,14,80), chest=52, spine=-10, loose=0, swing=-30, f=9, b=8, r=.985),
        24: dict(a=(-36,46,26,22), chest=14, hips=38, spine=4, loose=0, swing=-8, near=1, f=16, b=13, r=.955, wind=.6),
        27: dict(a=(-32,44,27,20), chest=10, hips=37, spine=5, loose=0, swing=-6, near=1, f=17, b=14, r=.95, wind=.6),
        34: dict(a=(-50,30,16,34), chest=20, spine=0, loose=.1, swing=-50, near=.8, f=13, b=11, r=.965, wind=.3),
        46: dict(near=0, loose=.8, swing=-88)}, [5], kind='slash', cancel=9),
    # Both sleeves gather, and he slides out to where the rings are.
    'nagi.makeRoom': toll(PALMS, [4,8,15,22,24,39,42,46,53,59,66,74,80], {
        15: dict(a=(-120,-40,-100,-20), chest=48, spine=-14, neck=6, loose=.6, f=8, b=9, r=.98, wind=.2),
        24: dict(a=(-150,-30,-140,-10), chest=54, spine=-18, neck=8, loose=.5, f=7, b=12, r=.975, wind=.12),
        39: dict(a=(-10,-2,-10,0), chest=22, spine=20, neck=-6, loose=0, swing=-100, near=1, f=26, b=22, r=.895, wind=.9),
        46: dict(a=(-8,0,-8,2), chest=20, spine=23, neck=-8, loose=0, swing=-94, near=1, f=27, b=23, r=.89, wind=.8),
        59: dict(a=(-36,-6,-20,12), chest=28, spine=4, loose=.6, swing=-90, near=.6, f=13, b=11, r=.965, wind=.3)}, [5], kind='palm', cancel=9, limb=[('RightHand',.9),('LeftHand',.9)]),

    # ================================================================ The Hush
    # The bell rises over the fallen hood, hangs there, and drops on the mark.
    'nagi.plummet': hush(DOWN, [9,12,16,19,20,23,27,29,31,35,40,46,53,60], {
        12: dict(a=(-150,-120,0,24), chest=20, spine=6, cord=28, loose=0, swing=-150, f=26, b=24, r=.93),
        16: dict(a=(70,80,20,40), chest=14, spine=-8, neck=-6, cord=26, loose=0, swing=-262, f=18, b=18, r=.97, wind=.3),
        20: dict(a=(92,92,30,46), chest=12, spine=-12, neck=-6, cord=28, loose=0, swing=-274, f=17, b=17, r=.975, wind=.15),
        23: dict(a=(60,48,10,20), chest=6, spine=2, neck=0, cord=32, loose=0, swing=-318, f=24, b=20, r=.94, wind=.7),
        27: dict(a=(-2,-14,-130,-150), chest=-2, hips=34, spine=20, neck=-4, cord=50, loose=0, swing=-373, f=29, b=31, r=.92, wind=1.),
        29: dict(a=(-24,-34,-140,-160), chest=-4, hips=33, spine=26, neck=-6, cord=58, loose=0, swing=-382, f=28, b=32, r=.93, wind=.9),
        40: dict(a=(-26,-36,-120,-120), chest=0, hips=34, spine=26, neck=-4, cord=57, loose=0, swing=-382, f=28, b=32, r=.93, wind=.3),
        46: dict(a=(-70,-80,-60,-40), chest=12, spine=20, cord=36, loose=.2, swing=-430, f=29, b=31, r=.92),
        53: dict(loose=.9, swing=-450)}, [6], canvas=2.7),
    # A slide on the knee, the bell sweeping ahead at the ankles.
    'nagi.undertow': hush(SLIDE, [2,4,6,8,9,13,19,24,28,32,36,41,46], {
        6: dict(a=(-154,-160,-50,-66), chest=30, spine=20, neck=0, cord=30, loose=0, swing=-160, f=26, b=31, r=.92, wind=.2),
        9: dict(a=(-158,-166,-52,-70), chest=32, spine=22, neck=0, cord=30, loose=0, swing=-164, f=26, b=32, r=.93, wind=.15),
        13: dict(a=(-90,-80,-100,-120), chest=10, hips=36, spine=16, neck=0, cord=26, loose=0, swing=-164, round=90, f=34, b=30, r=.945, wind=.9),
        19: dict(a=(-46,-26,-150,-166), chest=-2, hips=32, spine=14, neck=2, cord=14, loose=0, swing=-168, round=176, f=36, b=31, r=.97, wind=1.),
        24: dict(a=(-42,-22,-152,-168), chest=-4, hips=32, spine=14, neck=2, cord=15, loose=0, swing=-168, round=186, f=36, b=31, r=.97, wind=.9),
        32: dict(a=(-60,-40,-110,-110), chest=8, spine=16, cord=20, loose=0, swing=-160, round=220, f=31, b=27, r=.88, wind=.5),
        41: dict(loose=.9, swing=-90, round=220)}, [6], kind='low', canvas=2.7),
    # Two level circles: a short one, and the whole sling.
    'nagi.slackWater': hush(COMBO, [12,15,18,21,22,26,29,32,36,40,43,47,50,54,58,62,66,70], {
        15: dict(a=(-140,-150,-6,20), chest=30, spine=10, cord=18, loose=0, swing=-150, round=0, wind=.25),
        18: dict(a=(-150,-164,0,24), chest=36, spine=8, cord=14, loose=0, swing=-172, round=0, wind=.3),
        22: dict(a=(-152,-168,0,24), chest=40, spine=7, cord=14, loose=0, swing=-176, round=0, wind=.3),
        26: dict(a=(-90,-60,-40,-20), chest=16, spine=8, cord=16, loose=0, swing=-178, round=90, wind=.7),
        29: dict(a=(-14,-6,-120,-130), chest=-4, hips=34, spine=10, cord=18, loose=0, swing=-180, round=176, f=31, b=26, r=.90, wind=.8),
        32: dict(a=(-12,-2,-124,-136), chest=-8, hips=32, spine=10, cord=19, loose=0, swing=-181, round=196, f=31, b=26, r=.90, wind=.7),
        40: dict(a=(-150,-150,-20,10), chest=36, spine=6, cord=34, loose=0, swing=-176, round=320, f=30, b=26, r=.91, wind=.5),
        47: dict(a=(-154,-168,-4,18), chest=42, spine=4, cord=42, loose=0, swing=-176, round=366, f=30, b=27, r=.91, wind=.5),
        50: dict(a=(-80,-50,-50,-40), chest=14, spine=8, cord=50, loose=0, swing=-178, round=450, f=32, b=27, r=.89, wind=.9),
        54: dict(a=(-16,-8,-130,-150), chest=-8, hips=32, spine=13, cord=56, loose=0, swing=-179, round=534, f=30, b=31, r=.92, wind=1.),
        58: dict(a=(-14,-6,-134,-156), chest=-12, hips=30, spine=13, cord=58, loose=0, swing=-179, round=550, f=30, b=31, r=.92, wind=.9),
        62: dict(a=(-50,-40,-80,-70), chest=8, spine=13, cord=44, loose=0, swing=-150, round=600, f=30, b=31, r=.92, wind=.5),
        66: dict(loose=.7, swing=-100, round=640, cord=34)}, [6,13], cancel=15, canvas=2.9),
    # High, chest, a stop with the bell overhead, and down.
    'nagi.longBreath': hush(WHIRL, [1,4,8,11,13,15,18,21,24,26,28,30,32,34,37,40,42,45,48,52,55], {
        4: dict(a=(-150,-160,-6,20), chest=34, spine=8, cord=24, loose=0, swing=-150, round=0, left='fist'),
        8: dict(a=(-168,-190,4,26), chest=42, spine=2, cord=20, loose=0, swing=-190, round=0, f=26, b=24, r=.93, wind=.3),
        11: dict(a=(-100,-240,-30,0), chest=20, spine=2, cord=26, loose=0, swing=-184, round=90, f=26, b=23, r=.93, wind=.8),
        13: dict(a=(20,14,-110,-120), chest=-4, hips=32, spine=4, cord=31, loose=0, swing=-180, round=174, f=26, b=22, r=.935, wind=.9),
        15: dict(a=(22,16,-116,-126), chest=-8, hips=31, spine=4, cord=31, loose=0, swing=-180, round=190, f=26, b=22, r=.935, wind=.8),
        18: dict(a=(-150,-168,-20,10), chest=36, spine=6, cord=34, loose=0, swing=-176, round=330, f=27, b=24, r=.925, wind=.5),
        21: dict(a=(-152,-170,-10,16), chest=42, spine=5, cord=36, loose=0, swing=-175, round=364, f=27, b=24, r=.925, wind=.5),
        24: dict(a=(-18,-10,-124,-140), chest=-4, hips=32, spine=11, cord=35, loose=0, swing=-181, round=532, f=31, b=26, r=.90, wind=1.),
        26: dict(a=(-16,-8,-128,-146), chest=-8, hips=30, spine=12, cord=34, loose=0, swing=-181, round=548, f=31, b=26, r=.90, wind=.9),
        28: dict(a=(20,60,-40,0), chest=8, spine=0, cord=30, loose=0, swing=-250, round=540, f=20, b=18, r=.96, wind=.4),
        30: dict(a=(84,88,20,44), chest=14, spine=-10, neck=-6, cord=26, loose=0, swing=-270, round=540, f=14, b=14, r=.985, wind=.15),
        37: dict(a=(92,94,26,48), chest=16, spine=-13, neck=-6, cord=26, loose=0, swing=-276, round=540, f=13, b=13, r=.988, wind=.1),
        40: dict(a=(50,40,0,10), chest=6, spine=4, neck=0, cord=32, loose=0, swing=-214, round=540, f=24, b=20, r=.94, wind=.8),
        42: dict(a=(-14,-26,-130,-150), chest=-2, hips=33, spine=22, neck=-4, cord=36, loose=0, swing=-160, round=540, f=29, b=31, r=.92, wind=1.),
        45: dict(a=(-26,-36,-138,-158), chest=-4, hips=33, spine=26, neck=-6, cord=38, loose=0, swing=-154, round=540, f=28, b=32, r=.93, wind=.7),
        48: dict(a=(-30,-40,-120,-120), chest=0, hips=34, spine=26, cord=38, loose=0, swing=-150, round=540, f=28, b=32, r=.93, wind=.3),
        52: dict(loose=.6, swing=-110, round=540, left='open')}, [4,8,15], cancel=18, canvas=2.6),
    # A run to the mark, and the open palm into whoever stands there.
    'nagi.whereYouStood': hush(RUN, [1,3,5,7,8,11,14,17,20,23,26,29,33,37,42], {
        1: dict(LOW,src=(RUN,1)),
        5: dict(a=(-158,-172,4,16), src=(RUN,2), chest=22, spine=20, neck=2, f=30, b=24, r=.88, wind=.2),
        8: dict(a=(-160,-176,6,16), src=(RUN,3), chest=18, spine=24, neck=0, f=31, b=24, r=.88, wind=.3),
        11: dict(a=(-162,-186,-40,60), src=(RUN,6), chest=36, spine=24, neck=0, f=28, b=31, r=.91, loose=.5, swing=-180, wind=.9),
        14: dict(a=(-162,-190,-80,60), src=(RUN,12), chest=44, spine=22, neck=0, f=29, b=31, r=.91, loose=.4, swing=-186, wind=1.),
        17: dict(a=(-160,-186,-110,40), src=(RUN,16), chest=46, spine=18, neck=2, f=31, b=31, r=.91, loose=.5, swing=-184, wind=.9),
        20: dict(a=(-150,-170,2,6), src=(RUN,19), chest=62, hips=46, spine=14, neck=4, f=33, b=31, r=.92, loose=.6, swing=-160, wind=.8),
        23: dict(a=(-148,-168,4,6), src=(RUN,19), chest=64, hips=46, spine=15, neck=4, f=33, b=31, r=.92, loose=.7, swing=-140, wind=.6),
        33: dict(a=(-150,-168,-20,20), src=(RUN,19), chest=48, hips=44, spine=18, neck=10, f=32, b=29, r=.90, loose=1, wind=.25),
        42: dict(LOW,src=(RUN,19))}, [8], kind='palm', cancel=11, limb=('LeftHand',.9), flat_feet=None),
    # The bound bell on the deck, and the palm.
    'nagi.unheardLow': hush(RINGS, [10,13,16,19,21,25,29,33,37,41,46], {
        13: dict(a=(-120,-60,-30,-20), chest=26, spine=16, holds='left', left='fist', right='open', cord=12, loose=1),
        16: dict(a=(-126,0,-60,-46), chest=36, spine=20, neck=2, cord=SHORT, set=1, set_at=26, f=24, b=32, r=.935),
        21: dict(a=(-140,30,-62,-50), chest=42, spine=18, neck=4, cord=SHORT, set=1, set_at=26, f=23, b=33, r=.955),
        25: dict(a=(-74,-40,-62,-50), chest=16, spine=30, neck=-2, cord=SHORT, set=1, set_at=26, f=23, b=33, r=.955, wind=.4),
        33: dict(a=(-72,-38,-62,-50), chest=16, spine=30, neck=0, cord=SHORT, set=1, set_at=26, f=23, b=33, r=.955),
        37: dict(a=(-100,-80,-40,-20), chest=22, spine=22, holds='right', left='open', right='fist', cord=16, set=0, set_at=20, f=27, b=30, r=.91)}, [4], kind='palm', cancel=8),
    # The bound bell drawn up against the breast.
    'nagi.unheard': hush(RINGS, [38,43,48,53,56,62,66,70,76,82,93], {
        43: dict(a=(-110,-30,-40,40), chest=36, spine=8, holds='left', left='fist', right='open', cord=8, loose=.4, f=26, b=24, r=.93),
        48: dict(a=(-130,30,-36,60), chest=50, spine=0, neck=6, cord=3, loose=0, swing=-90, near=.6, f=22, b=22, r=.95),
        56: dict(a=(-140,44,-36,62), chest=56, spine=-2, neck=8, cord=3, loose=0, swing=-90, near=.6, f=22, b=23, r=.945),
        62: dict(a=(-56,0,-14,18), chest=8, spine=14, neck=2, cord=5, loose=0, swing=-66, near=1, f=30, b=26, r=.90, wind=.6),
        70: dict(a=(-58,-2,-14,18), chest=10, spine=13, neck=4, cord=5, loose=0, swing=-74, near=1, f=30, b=26, r=.90, wind=.3),
        82: dict(a=(-110,-90,-20,14), chest=20, spine=13, holds='right', left='open', right='fist', cord=20, loose=1, near=0)}, [4], kind='palm', cancel=8),
    # The sling goes down behind the heel, and the bell straight up on its cord.
    'nagi.updraught': hush(UP, [12,14,16,18,19,23,26,28,31,37,42,46,50], {
        14: dict(a=(-150,-150,-6,24), chest=30, spine=12, neck=-6, cord=26, loose=0, swing=-120),
        19: dict(a=(-148,-146,0,30), chest=36, spine=8, neck=-14, cord=28, loose=0, swing=-138, f=28, b=31, r=.915),
        23: dict(a=(-70,-50,-50,-20), chest=16, spine=10, neck=-10, cord=30, loose=0, swing=-50, f=30, b=26, r=.90, wind=.7),
        26: dict(a=(12,16,-100,-110), chest=-2, hips=33, spine=2, neck=-6, cord=20, loose=0, swing=30, f=22, b=19, r=.955, wind=1.),
        28: dict(a=(40,44,-108,-120), chest=-6, hips=32, spine=-5, neck=-6, cord=31, loose=0, swing=47, f=17, b=16, r=.975, wind=.9),
        37: dict(a=(62,70,-90,-90), chest=2, spine=-8, neck=-4, cord=28, loose=0, swing=84, f=16, b=15, r=.98, wind=.4),
        42: dict(a=(20,-20,-50,-30), chest=14, spine=4, cord=28, loose=.4, swing=200, f=22, b=20, r=.95),
        46: dict(loose=.9, swing=262)}, [6], kind='slash', canvas=2.5),
    # ---- chest to chest
    # The iron out of the belt: into the ribs, and up under the jaw.
    'nagi.tongue': hush(COMBO, [12,15,18,20,21,26,29,33,37,38,43,47,52,58,66], {
        15: dict(a=(-158,-172,-104,-60), chest=30, spine=13, left='fist', iron='hand'),
        18: dict(a=(-158,-172,-136,-14), chest=42, spine=8, f=28, b=26, r=.91),
        21: dict(a=(-158,-172,-142,-8), chest=20, spine=7, f=28, b=26, r=.91),
        26: dict(a=(-154,-168,-22,-8), chest=66, hips=46, spine=14, f=30, b=31, r=.92, wind=.6),
        29: dict(a=(-154,-168,-20,-6), chest=68, hips=47, spine=15, f=30, b=31, r=.92, wind=.5),
        37: dict(a=(-156,-170,-116,-50), chest=40, spine=17, f=28, b=32, r=.93),
        38: dict(a=(-156,-170,-118,-50), chest=40, spine=17, f=28, b=32, r=.93),
        43: dict(a=(-150,-164,6,56), chest=66, hips=48, spine=2, neck=2, f=24, b=21, r=.945, wind=.7),
        47: dict(a=(-150,-164,18,68), chest=70, hips=48, spine=-3, neck=2, f=21, b=19, r=.96, wind=.5),
        58: dict(a=(-154,-168,-50,10), chest=40, spine=10, iron='belt', left='open')}, [5,10], kind='palm', cancel=12, limb=('LeftHand',1.)),
    # The heel draws a line on the deck and takes his foot. Then a shoulder.
    'nagi.lowTide': hush(KICK, [1,5,9,12,13,17,20,24,28,29,33,36,40,43], {
        5: dict(a=(-156,-170,0,20), chest=30, spine=10, f=24, b=24, r=.92),
        9: dict(a=(-154,-168,4,24), chest=34, spine=6, f=14, b=26, r=.92),
        13: dict(a=(-154,-168,4,24), chest=36, spine=5, f=12, b=27, r=.915),
        17: dict(a=(-150,-164,-10,14), chest=20, hips=30, spine=-4, neck=6, f=34, b=16, r=.985, wind=.6),
        20: dict(a=(-150,-164,-12,14), chest=18, hips=28, spine=-5, neck=6, f=34, b=16, r=.98, wind=.5),
        28: dict(a=(-154,-170,-64,96), chest=36, spine=12, neck=4, f=28, b=26, r=.90),
        33: dict(a=(-150,-166,-14,138), chest=70, hips=50, spine=24, neck=0, f=28, b=32, r=.93, wind=.7),
        36: dict(a=(-150,-166,-12,140), chest=72, hips=50, spine=25, neck=0, f=28, b=32, r=.93, wind=.5)}, [5,10], kind='kick', cancel=12, limbs=[('LeftFoot',.6)]*8+[('LeftArm',1.)]*6),
    # Both palms to Nagi's own breast, and then to his.
    'nagi.beStill': hush(PUSH, [10,14,18,22,23,31,36,44,62,79,84,88,92], {
        14: dict(a=(-130,-100,-60,60), chest=30, spine=10, right='open', cord=14),
        18: dict(a=(-110,60,-90,80), chest=32, spine=0, neck=8, cord=12, f=24, b=24, r=.935),
        23: dict(a=(-114,70,-94,86), chest=32, spine=-3, neck=10, cord=12, f=22, b=25, r=.935),
        31: dict(a=(-12,0,-10,2), chest=26, spine=20, neck=0, cord=12, f=28, b=32, r=.93, wind=.8),
        44: dict(a=(-10,2,-8,4), chest=24, spine=22, neck=0, cord=12, f=28, b=32, r=.93, wind=.5),
        79: dict(a=(-60,-40,-10,10), chest=26, spine=16, cord=20, right='fist', f=29, b=31, r=.92)}, [5], kind='palm', cancel=9, limb=[('RightHand',.9),('LeftHand',.9)]),
    # One ear and one palm on the deck.
    'nagi.listen': hush(CROUCH, [1,5,9,13,17,19,21,23,25,27,29,30,31], {
        9: dict(a=(-150,-164,-50,-40), chest=22, spine=34, neck=10, f=25, b=32, r=.93),
        17: dict(a=(-150,-168,-70,-64), chest=18, spine=62, neck=14, f=22, b=34, r=.95, wind=.12, head_yaw=60),
        25: dict(a=(-150,-168,-70,-64), chest=18, spine=62, neck=14, f=22, b=34, r=.95, wind=.12, head_yaw=60),
        1: dict(LOW,src=(CROUCH,1),head_yaw=2), 31: dict(LOW,src=(CROUCH,31),head_yaw=2)}, [4], kind='palm', cancel=10),
    # Heard: Nagi is up again.
    'nagi.listen.up': hush(CROUCH, [25,27,29,31], {
        25: dict(LOW,src=(CROUCH,25),a=(-150,-168,-70,-64), chest=18, spine=62, neck=14, f=22, b=34, r=.95, head_yaw=60),
        29: dict(a=(-156,-170,-20,20), spine=24, f=28, b=29, r=.90, head_yaw=20),
        31: dict(LOW,src=(CROUCH,31),head_yaw=2)}, [1], kind='palm', enter=False, settle=True, cancel=2),
}
CLIPS['nagi.whereYouStood'].pop('flat_feet')
