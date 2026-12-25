"""Iwakudaki's new blows and its rage art, for Kage (docs/legendary-arts.md): a table that kage_iwakudaki.py merges into its own. Not a fighter.

Each is one long clip cut together with pose and join (kage_finishers.py), four fight frames an exposure or less.

The hammer weighs forty kilos, so it leads and he follows: his hips turn before it changes its way, a slam stops it dead and he sinks into it, and
getting it moving again costs him.

Its angle runs on without a jump, however often it goes round. A blow from below can't go straight underneath him, or the head would cut through the
deck: it goes past the camera, weapon_yaw 0 to -180 with the angle left at 206. From there on front() writes the angle it has in the picture. Where the
haft stands upright (90) or hangs straight down (-90) the yaw comes back to 0 unseen, and roll turns the weapon back about its haft meanwhile (180 upright,
-180 hanging). A clip has
to end at 206 with no yaw, as his idle does, or it would settle the long way round. In the air the strip stays on the deck line (ground='body', air=1) and
the game gives the height.

No take has a man who drags forty kilos, or one who sinks behind them with his feet nailed to the deck. There planted() poses the legs: it holds each foot
where it stands while the hips go where they are told. fast and crown (kage_iwakudaki_parts.py) nail the head of the hammer to the deck the same way.
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin

from characters.kage_finishers import join, pose, span
from characters.kage_heavy import AXE, AXES, GREAT, arms

CARRY = dict(RightArm=(-88,.9), RightForeArm=(-26,.9))
STILL = GREAT+'idle'
RISE = GREAT+'slash (2)'        # 64 to 94 both hands from low behind, the hips right round, up over the head on one leg
SCOOP = GREAT+'slash (4)'       # 11 to 35: a long lunge, and up out of it
CAST = GREAT+'casting'          # 15 to 46 both arms overhead, to 145 up from one knee
CHOP = GREAT+'slash'            # 14 to 24
SPIN = GREAT+'high spin attack'
LEAP = AXE+'melee run jump attack'      # 26 to 30 off the deck, 35 tucked, 43 to 47 bent back like a bow, 49 the way down
JUMP = AXE+'jump'

THIGH, SHIN, SOCKET = 30., 18.7, 1.7        # mm: his legs as they are drawn, and how far their sockets lie under the hips
HEEL, FOOT = 2., 8.                         # the ball of a foot over the deck, and from it to the ankle


def ease(a, b, n, power=1.):
    """n values from a to b, both in. A power over 1 starts slowly."""
    return [a+(b-a)*(i/max(1,n-1))**power for i in range(n)]


def planted(hips, left, right, weight=1.):
    """The legs of a stand, for point: hips [(ahead, up)], and of each foot [(ahead, off the deck, how steep it stands)], all in mm and one an exposure; a
    single foot stays where it is. ahead counts from one spot on the deck for all of them, so a foot that is on it stays on it."""
    n = len(hips)
    spots = lambda foot: foot if isinstance(foot,list) else [foot]*n
    weights = weight if isinstance(weight,list) else [weight]*n
    out = {}
    for side, foot in (('Left',spots(left)),('Right',spots(right))):
        up, low, sole = [], [], []
        for (x,h), (fx,off,steep) in zip(hips,foot):
            dx, dz = fx-FOOT*cos(radians(steep))+FOOT*cos(radians(32))-x, HEEL+off+FOOT*sin(radians(steep))-(h-SOCKET)
            d = min(hypot(dx,dz),(THIGH+SHIN)*.998)
            line = degrees(atan2(dz,dx))
            thigh = line+degrees(acos(max(-1,min(1,(THIGH**2+d*d-SHIN**2)/(2*THIGH*d)))))
            knee = THIGH*cos(radians(thigh)), THIGH*sin(radians(thigh))
            reach = d*cos(radians(line))-knee[0], d*sin(radians(line))-knee[1]
            shin = degrees(atan2(reach[1],reach[0]))
            up.append(round(thigh,1)), low.append(round(shin if shin<90 else shin-360,1)), sole.append(-steep)
        out.update({side+'UpLeg':(up,weights), side+'Leg':(low,weights), side+'Foot':(sole,weights)})
    return out


def both(right, fore, weight=.95):
    """His right arm, upper and lower. The left hand finds the haft by itself."""
    return dict(RightArm=(right,weight), RightForeArm=(fore,weight))


def fixed(crown, count):
    """The head nailed to the deck at the exposures of crown {exposure: mm ahead of his hips}, and free at the others (fast and crown, kage_iwakudaki_parts.py)."""
    near = lambda k: crown[min(crown,key=lambda e:abs(e-k))]
    return dict(fast=[int(k in crown) for k in range(count)], crown=[round(near(k),2) for k in range(count)])


def front(*angles, turns=0):
    """The angles the hammer has in the picture, as blade writes them once it has gone past the camera (weapon_yaw -180)."""
    return [180-a+360*turns for a in angles]


def shaken(values, size, still=0):
    """The strain in him: every other value a little over, the next a little under."""
    return [v+size*(-1)**i if i>=still else v for i,v in enumerate(values)]


def tremor_drag():
    """The Tremor Drag: 32 exposures. Out of the smash's haul (0) the head falls into the deck behind him (2); three hauls (the lead foot comes down at
    4, 9 and 14), each ending in the pose of the one before; the coil; low past him and up through the foe (20). It goes right round, over his head and
    down behind him again."""
    # one haul: out with the lead foot, down on it, the weight over it, the rear foot drawn up. 22 mm, .45 m
    hips = [(4,39),(10,37.5),(14,34),(18.5,33),(22,38)]
    lead = [(15,7,38),(33,4,24),(33,0,32),(33,0,32),(33,0,32)]
    rear = [(-13,0,50),(-13,0,62),(-13,0,74),(-7,1,70),(9,0,44)]
    haul = lambda: pose(STILL, [1]*5, blade=222, point={**planted(hips,lead,rear), **both([-126,-138,-146,-140,-124],[-118,-134,-144,-136,-112])}, bend=dict(Spine=[50,54,48,38,42]))
    return join(
        pose(SPIN, [26], blade=154, bend=dict(Spine=-9)),
        pose(STILL, [1], blade=186, point={**planted([(0,40)],(11,0,32),(-13,0,44)), **both(-118,-104,.7)}, bend=dict(Spine=26)),
        haul(), haul(), haul(),
        # planted: the hips go first, the head still lies on the deck
        pose(RISE, [64,68,73], blade=[222,222,216], weapon_yaw=[0,-4,-34], point={**planted([(0,35),(3,35),(6,37)],(11,0,32),(-13,0,50),[.8,.4,0]), **both([-128,-136,-142],[-120,-134,-146],[.95,.92,.75])},
             bend=dict(Spine=[34,28,18])),
        # through him, up, and one breath upright over his head
        pose(RISE, [79.5,83,86.5,89], blade=front(-22,44,90)+[90], weapon_yaw=[-168,-180,-180,0], roll=[0,0,0,180], bend=dict(Spine=[12,0,-8,-12])),
        # it pulls him back on his heels and thuds down behind him
        pose(RISE, [92,94,97,99,101,103,105,107], blade=[122,168,212,214,212,209,207,206], roll=180, point=arms(CARRY,[0,.3,.7,.8,.9,1,1,1]),
             bend=dict(Spine=[-10,-2,14,20,18,14,11,10])),
        kind='slash', strikes=[20], cancel=26, enter=False)


def meteor_vault():
    """The Meteor Vault: 25 exposures. The head comes over off his shoulder and is planted ahead of him (3), he goes over it on his hands (4 to 12), and it
    is torn out behind him, goes right round after him and comes down with all of him under it (13)."""
    hips = [(0,38),(3,33),(4,31),(4,30.5),(4,30.5),(3.5,31),(3,31.5),(1,33),(-1,36),(-2,40),(-2,42),(-1,42)]
    n = len(hips)
    return join(
        pose(CHOP, [14,17,20,24], blade=[510,456,374,308], slide=[0,0,4,10], bend=dict(Hips=[0,0,0,0], Spine=[-6,0,8,16])),
        pose(JUMP, [18,21,25,28,28,25,22,20], ground='body', air=1, blade=[302,292,281,270,257,236,192,134], slide=[10,12,12,12,12,10,6,2],
             point=dict(RightArm=([-48,-66,-82,-90,-100,-122,-168,-214],.95), RightForeArm=([-40,-60,-80,-90,-100,-124,-172,-226],.95)),
             bend=dict(Hips=[22,62,116,166,208,252,292,326])),
        pose(LEAP, [49], ground='body', air=1, blade=68, point=both(-256,-270), bend=dict(Hips=348)),
        pose(STILL, [1]*n, blade=[-14,-40,-46,-46,-46,-46,-46,-34,16,104,176,206],
             point={**planted(hips,(26,0,32),[(-32,0,66)]*7+[(-31,0,62),(-26,2,56),(-19,3,48),(-15,0,38),(-14,0,34)]),
                    **both([a-360 for a in (-20,-46,-54,-55,-55,-54,-52,-44,-24,-50,-80,-88)],[a-360 for a in (-4,-12,-17,-18,-18,-17,-15,-6,18,0,-20,-26)])},
             slide=[-4,-8,-8,-8,-8,-8,-8,-8,-4,0,0,0], bend=dict(Hips=360, Spine=[30,40,43,43,42,41,40,28,10,6,8,10])),
        kind='slash', strikes=[13], cancel=20, enter=False, canvas=2.7, **fixed({14+i:74-x for i,(x,_) in enumerate(hips[1:7])},25))


def piledriver():
    """The Piledriver: 30 exposures. Out of the top of Rising Anvil the hammer falls right round behind him and under (0 to 3) into an uppercut out of a long
    lunge (4); its own swing takes him off the deck after the foe (7); at the top he turns it head down in both hands, his heels drawn up behind him, and
    comes down behind it, through the foe and into the deck (17)."""
    legs = lambda r, s, l, m: dict(RightUpLeg=(r,1), RightLeg=(s,1), LeftUpLeg=(l,1), LeftLeg=(m,1))
    hips = [(0,41),(0,36),(0,34),(0,33.3),(0,33.3),(0,33.6),(0,34),(0,36),(-1,38),(-1,40),(-1,41),(-1,42),(-1,42)]
    n = len(hips)
    return join(
        pose(SCOOP, [10,12,15,19], blade=[-276,-222,-160,-154], weapon_yaw=[0,0,0,-40],
             point=dict(RightArm=([62,30,0,0],[.95,.5,0,0]), RightForeArm=([84,70,0,0],[.95,.5,0,0])), bend=dict(Spine=[-6,2,14,14])),
        pose(SCOOP, [23.5,26,29], blade=front(-14,48,84,turns=-1), weapon_yaw=[-168,-180,-180], bend=dict(Spine=[6,-8,-12])),
        # hanging from it on the way up
        pose(JUMP, [18,20,23], ground='body', air=1, blade=front(94,98,90,turns=-1), weapon_yaw=-180,
             point={**both([80,84,78],[88,94,92]), **legs([-114,-112,-86],[-130,-144,-156],[-86,-70,-42],[-134,-130,-128])}, bend=dict(Spine=[-10,-10,-6])),
        # turned over at the top, and cocked over his head
        pose(JUMP, [26,28,28,27], ground='body', air=1, blade=front(46,-22,-72,-90,turns=-1), weapon_yaw=-180, slide=[0,-2,-4,-4],
             point={**both([56,34,38,48],[74,46,58,78]), **legs([-66,-74,-98,-116],[-154,-168,-188,-206],[-22,-30,-52,-76],[-122,-134,-154,-178])}, bend=dict(Spine=[2,4,-4,-12])),
        # all of him behind it
        pose(JUMP, [28,28,29], ground='body', air=1, blade=-90, weapon_yaw=0, roll=-180, slide=[-4,-4,-3],
             point={**both([44,20,-4],[70,40,14]), **legs([-122,-134,-118],[-208,-206,-176],[-84,-98,-70],[-184,-190,-150])}, bend=dict(Spine=[-4,16,26])),
        # through the foe and into the deck, astride it, and he sinks
        pose(STILL, [1]*n, blade=[-90,-90,-90,-90,-90,-90,-90,-84,-50,30,120,184,206], roll=-180,
             point={**planted(hips,(17,0,32),[(-11,0,54)]*8+[(-11,0,50),(-12,1,46),(-13,1,42),(-14,0,38),(-14,0,34)]),
                    **both([-66,-73,-78,-80,-80,-79,-76,-58,-30,-34,-60,-84,-88],[26,18,13,11,11,12,15,32,24,24,10,-20,-26])},
             bend=dict(Spine=[14,26,33,35,35,34,31,16,2,-4,2,8,10])),
        kind='slash', strikes=[4,17], cancel=23, enter=False, **fixed({17+i:28-x for i,(x,_) in enumerate(hips[:8])},30))


def earthsplitter():
    """Earthsplitter: 90 exposures, 6 seconds. The head thuds down before him (2); dragged up off the deck by the whole of him, shaking (4 to 21), held
    still over his head (22 to 24); off the deck (27), bent back like a bow, and the first slam (39), where it stops dead; wrenched out of the deck (47 to 53),
    whirled overhead once (54 to 62), up on his toes, and down onto his knee, the second slam (67). He stands up over the broken ground and shoulders it."""
    left, right = (14,0,32), (-9,0,40)
    # the lift: 0 to 6 it won't come, then the arms go up with it, straight
    spine = [52,55,57,57,55,52,47,41,34,27,19,12,5,-1,-5,-8,-9,-10]
    arm = [-84,-82,-80,-77,-74,-70,-64,-55,-44,-31,-16,0,16,34,52,70,85,96]
    fore = [-46,-46,-46,-45,-44,-42,-38,-32,-24,-13,0,14,30,48,66,84,100,112]
    up = [-48,-48,-48,-48,-47,-46,-44,-40,-33,-24,-13,0,15,32,50,70,90,106]
    rise = [(-1,32),(-4,32.5),(-6,33),(-7,33),(-7,33),(-7,33),(-6,33.5),(-6,34),(-5,34.5),(-5,35),(-4,36),(-4,37),(-3,38),(-2,39.5),(-1,41),(-1,42),(0,43),(0,44)]
    lift = len(spine)
    # the first slam: a long lunge that sinks. The head stays where it struck until 51
    down = [(0,38),(4,33),(6,31),(6,30.5),(6,30),(6,30.5),(6,30.5),(5.5,31)]
    pull = [(3,32.5),(-1,34),(2,32.5),(-3,34),(-5,36),(-6,39),(-4,42)]
    sway = [(-3,43),(-5,42),(-4,41),(0,40),(4,41),(5,42),(3,43),(0,44),(-2,44)]
    kneel = [(4,34),(8,30.5),(9,29.7),(9,29.4),(9,29.4),(9,29.4),(9,29.4),(9,29.4),(9,29.4)]
    stand = [(8,30),(6,32),(4,34),(2,37),(0,40),(-1,43),(-1,44)]
    near, far = (-32,0,64), (26,0,32)
    # where the head lies in the deck, counted like the feet: ahead of the spot the hips' own path starts from
    nailed = {3+i:64.5-x for i,(x,_) in enumerate([(0,0)]+rise[:7])}
    nailed.update({40+i:75-x for i,(x,_) in enumerate(down[1:]+pull[:5])})
    nailed.update({68+i:78-x for i,(x,_) in enumerate(kneel[1:]+stand[:3])})
    return join(
        pose(STILL, [1]*4, blade=[-26,-32,-46,-48], weapon_yaw=[180,110,0,0], point={**planted([(0,42),(1,39),(2,34),(0,32)],left,right), **both([-88,-80,-70,-80],[-26,-24,-30,-44])},
             bend=dict(Spine=[10,20,42,50])),
        pose(STILL, [1]*lift, blade=shaken(up,1.2), slide=[-6]*8+ease(-6,0,10), point={**planted([(x,h+.35*(-1)**i) for i,(x,h) in enumerate(rise)],left,right), **both(shaken(arm,1),shaken(fore,1))},
             bend=dict(Spine=shaken(spine,1.6))),
        pose(STILL, [1]*3, blade=[116,121,122], point={**planted([(0,44.5),(-.5,45),(-.5,45)],left,right), **both([102,105,105],[122,127,128])}, bend=dict(Spine=[-13,-15,-15])),
        # down on his heels, and off the deck
        pose(STILL, [1]*2, blade=[128,132], point={**planted([(0,36),(3,32)],left,right), **both([108,108],[132,134])}, bend=dict(Spine=[8,16])),
        pose(LEAP, [29,31,33,36,39,42,44,45,46,47,48,50], ground='body', air=1, blade=[124,132,146,164,180,194,204,208,206,192,160,96],
             point=both([100,106,112,118,122,126,128,128,126,120,108,84],[120,130,140,150,158,164,168,170,168,156,132,92],.9),
             bend=dict(Spine=[0,-4,-8,-10,-12,-12,-12,-12,-10,-4,4,10])),
        # the first slam, and nothing moves but what hangs from him
        pose(STILL, [1]*8, blade=[-14,-40,-44,-45,-45,-45,-45,-45], point={**planted(down,far,near), **both([-20,-46,-54,-56,-56,-55,-55,-55],[-4,-12,-17,-19,-19,-18,-18,-18])},
             slide=-8, bend=dict(Spine=[30,41,45,46,46,45,45,44])),
        # wrenched: once in vain, then out
        pose(STILL, [1]*7, blade=[-46,-46,-46,-46,-40,0,46], point={**planted(pull,far,[near,near,near,near,(-32,0,58),(-30,0,50),(-25,1,46)]), **both([-52,-36,-48,-28,-20,0,44],[-16,-6,-12,0,6,24,70])},
             slide=[-8]*5+[-6,-2], bend=dict(Spine=[42,28,40,22,10,-4,-8])),
        # once round over his head, the hips against it
        pose(STILL, [1]*9, blade=[56,38,28,22,20,22,28,40,58], weapon_yaw=[0,40,90,140,190,240,290,330,360],
             point={**planted(sway,(26,0,32),[(-20,0,44)]*9), **both([78,84,88,92,94,92,88,84,84],[88,92,94,98,100,98,94,92,96])}, bend=dict(Spine=[-6,0,6,8,4,-4,-8,-10,-10])),
        # up on his toes under it
        pose(STILL, [1]*4, blade=[90,120,146,122], weapon_yaw=360, point={**planted([(-2,46),(-3,49),(-3,50),(2,46)],[(26,0,40),(26,0,56),(26,0,60),(26,2,46)],[(-20,0,54),(-20,0,64),(-20,0,66),(-20,0,60)]),
             **both([92,102,108,100],[104,122,134,118])}, bend=dict(Spine=[-12,-16,-18,-4])),
        # and all of it into the deck
        pose(STILL, [1]*9, blade=[-16,-44,-48,-48,-48,-48,-48,-48,-48], weapon_yaw=360, point={**planted(kneel,(26,0,32),[(-24,0,66)]+[(-33,0,74)]*8), **both([-22,-48,-57,-59,-59,-59,-59,-59,-59],[-6,-14,-19,-21,-21,-21,-21,-21,-21])},
             slide=-8, bend=dict(Spine=[34,48,53,54,54,53,53,53,53])),
        # up over the broken ground, and onto his shoulder with it
        pose(STILL, [1]*7, blade=[-48,-47,-45,-36,-4,64,130], weapon_yaw=360, point={**planted(stand,(26,0,32),[(-33,0,72),(-33,0,68),(-32,0,60),(-26,1,52),(-19,2,44),(-15,0,38),(-14,0,34)]),
             **both([-60,-62,-64,-66,-58,-34,-40],[-21,-22,-24,-24,-14,20,50])}, slide=[-8,-8,-8,-7,-5,-2,0], bend=dict(Spine=[50,43,34,22,10,0,-4])),
        pose(STILL, [1]*7, blade=[158,163,164,164,164,172,192], weapon_yaw=360, hands=['right']*6+['both'],
             point={**planted([(-1,44.5)]*5+[(-1,44),(-1,43)],(26,0,32),(-14,0,34),[1,1,1,1,1,.6,.2]), **both(-50,64,[.8]*5+[.6,.2])}, bend=dict(Spine=[-6,-8,-8,-8,-8,-2,4])),
        kind='slash', strikes=[39,67], cancel=89, **fixed(nailed,90))


def smash(clips):
    """The Crushing Overhead Smash, its slam drawn again: hauled up as before (0 to 6), then down into a long lunge, where the head stops dead and stays
    until he heaves it out (11). The Tremor Drag comes out of its exposure 2.8 (HammerMoves), so the haul has to stay as it is."""
    hips = [(0,38),(3,33.5),(4,32),(3.5,32.5),(0,36),(-1,42)]
    return join(
        span(clips, 'iwakudaki.smash', 0, 6, 7),
        pose(STILL, [1]*6, blade=[-20,-42,-44,-44,20,168], slide=[-4,-7,-7,-7,-3,0],
             point={**planted(hips,(24,0,32),[(-29,0,62),(-30,0,66),(-30,0,66),(-30,0,66),(-24,1,52),(-14,0,34)]), **both([-24,-50,-58,-57,-24,-84],[-6,-14,-19,-18,20,-20])},
             bend=dict(Spine=[28,38,42,41,8,6])),
        kind='slash', strikes=[7], cancel=10, moves=clips['iwakudaki.smash']['moves'], **fixed({8:69,9:68,10:68.5},13))


def meteor_sunder(clips):
    """Meteor Sunder, its crash drawn again: off the deck as before (0 to 6), and down onto one knee behind the head."""
    hips = [(0,37),(6,31.5),(7.5,30),(7.5,30),(2,36),(-1,42)]
    return join(
        span(clips, 'iwakudaki.meteorSunder', 0, 6, 7),
        pose(STILL, [1]*6, blade=[-16,-44,-50,-50,18,170], slide=[-4,-8,-8,-8,-3,0],
             point={**planted(hips,(24,0,32),[(-26,0,66),(-34,0,74),(-34,0,74),(-34,0,74),(-26,1,58),(-14,0,34)]), **both([-20,-48,-58,-58,-20,-84],[-4,-14,-20,-20,24,-20])},
             bend=dict(Spine=[34,48,54,53,10,6])),
        kind='slash', strikes=[7], cancel=11, **fixed({8:70,9:68.5,10:68.5},13))


def haymaker(clips):
    """The Battering Haymaker, its follow-through drawn again: the head goes on past the foe and round behind him, and takes his hips and his rear foot
    with it, before he can lean against it and haul it back over."""
    return join(
        span(clips, 'iwakudaki.haymaker', 0, 6, 7),
        pose(RISE, [25,29,34,38,92,102], blade=[-2,0,6,12,72,168], weapon_yaw=[12,-24,-104,-150,-90,0], bend=dict(Spine=[12,14,12,10,0,4]), point=arms(CARRY,[0,0,0,0,0,.6])),
        kind='spin', strikes=[7], cancel=10)


def string(clips):
    """The blows of his string whose landing was dull beside the new ones. Same exposures and strikes as before, so the game's timing holds."""
    return {'iwakudaki.smash': smash(clips), 'iwakudaki.meteorSunder': meteor_sunder(clips), 'iwakudaki.haymaker': haymaker(clips)}


def arts():
    return {'iwakudaki.tremorDrag': tremor_drag(), 'iwakudaki.meteorVault': meteor_vault(), 'iwakudaki.piledriver': piledriver(), 'Earthsplitter': earthsplitter()}
