"""Kage's clips for the arenas with ledges: climbing, and a thing picked up, carried and thrown (SAN-317).

One set for all his weapons. The weapon is put away in every clip and his own sword stays in its scabbard, so no weapon's set has a copy: the game lays this
set beside whichever draws him (SpriteRoster.KageClimb, SpriteRoster.Beside). It has no character of its own and none of the clips a fighter must have.

The takes give his trunk, his head and the way his weight goes over. Neither pack has a climb, so his hands and feet are led along the chain by `plan`
(kage_climb_parts.py), as they are led to the thing he carries. That thing is never drawn. The points loadBack and loadFront of the manifest lie on its base,
15 mm to either side of the middle: it stands on them, and tips with them.

How the game times them is in docs/act3-sprite-moves/kage_climb_throw.md. Millimetres to metres: 1 m of the game is 49.2 mm here.
"""
from math import cos, pi, sin

from characters import breath
from characters.kage import CHARACTER as KAGE
from moves_body import CLIPS as BODY, CROUCH, SHIELD

MAGIC, ADVENTURE, AXE = 'Pro Magic Pack/', 'Action Adventure Pack/', 'Pro Melee Axe Pack/standing melee attack '
HEAVE, HURL, BURST = MAGIC+'Standing 2H Magic Attack 05', MAGIC+'Standing 2H Magic Attack 01', MAGIC+'Standing 2H Cast Spell 01'
IDLE, JUMP = SHIELD+'idle', SHIELD+'jump'
METRE = 49.2        # mm of the drawing
SOLE = 6.17         # the ankle over the deck, the boot flat on it

# How he stands: the ankles, the hips, and how far hips and chest are open to the camera (his Idle), and the same with a load in his arms.
STANDS = dict(footR=(-26,SOLE,0), footL=(26,SOLE,0), hips=(0,44.41), yaw=(54,48))
CARRIES = dict(footR=(-14,SOLE,0), footL=(13,SOLE,0), hips=(-1.5,44), yaw=(18,8))
# The thing before his chest: the middle of its base, its tip towards him, and where the two fists lie under it.
LOAD = (24,45,5,-11,-4)


def idle_arms(shares):
    """His arms as Idle hangs them, a share for each exposure."""
    return {bone:([angle]*len(shares),[weight*s for s in shares]) for bone,(angle,weight) in BODY['Idle']['point'].items()}


def yaws(*keys):
    """stance_yaw and chest_yaw from (hips, chest) an exposure."""
    return dict(stance_yaw=[k[0] for k in keys], chest_yaw=[k[1] for k in keys])


# ---- the chain -----------------------------------------------------------------
# He goes 1.1 m in one turn of both hands (Fighter.ClimbCycle), and the chain stands still: a fist or a boot that holds it goes down the drawing just as fast.
CYCLE = 24                      # frames of the loop
CLIMBED = 1.1*METRE             # mm in one turn
HOLDS = .54                     # the share of the turn each hand and each foot holds on


def hold(top, phase, ahead, off, extra=(), begins=0.):
    """A hand or a foot on the chain: down with it from top, then off it by `off` mm and up again. phase is where in the turn it takes hold."""
    keys, down = [], CLIMBED*HOLDS
    for i in range(7):          # held: a straight line, in keys close enough that the curve is one
        u = i/6*HOLDS
        keys.append((u,ahead,top-CLIMBED*u,*extra))
    for u,back,height in ((.2,.75,.06),(.5,1.,.5),(.8,.6,.97)):
        keys.append((HOLDS+u*(1-HOLDS),ahead+off*back,top-down+down*height,*extra))
    return sorted(((round((u+phase)%1*CYCLE,4),*rest) for u,*rest in keys),key=lambda k:k[0])


wave = lambda low, high, phase: [round((low+high)/2+(high-low)/2*cos(2*pi*(k/8-phase)),2) for k in range(8)]
CLIMB = dict(
    source=[(0,SHIELD+'walk',1),(12,SHIELD+'run',2),(24,SHIELD+'walk',1)], frames=[0,3,6,9,12,15,18,21], period=CYCLE, loop=True, ground='natural', cancel=0,
    stance_yaw=wave(4,20,.3), chest_yaw=wave(-6,26,.05), head_yaw=2, nod=-12, bend=dict(Spine=wave(-9,-6,0)),
    plan=dict(period=CYCLE, hips=[(0,-13,43,1),(6,-13.6,42.2,1),(12,-13,43,1),(18,-13.6,42.2,1)], elbows=[(0,-.55,-1)],
              handR=hold(80,0,.6,-5,(1,)), handL=hold(80,.5,.6,-5,(1,)), footR=hold(33,.5,-2.5,-6,(14,1)), footL=hold(33,0,-2.5,-6,(14,1))))



# ---- over the edge, and through the deck -----------------------------------------
def rising(u):
    """How far under the ledge his feet still are, mm: Fighter.SwingUp takes them up over the first three quarters of its 18 frames."""
    return METRE*max(0.,1-u/.75)**2


# The clip is those 18 frames. Fists and boots stand on the deck while the drawing goes up past it.
TOP = 9                         # its frames at 30 a second
edge = lambda us, ahead, over, *rest: [(round(u*TOP,3),ahead,rising(u)+over,*rest) for u in us]
OVER = dict(
    source=[(0,JUMP,12),(3,ADVENTURE+'hard landing',9),(5,ADVENTURE+'hard landing',38),(9,IDLE,1)], frames=[0,1,2,3,4,5,6,7,8], fps=30, ground='natural', cancel=7,
    **yaws((14,10),(12,8),(10,6),(10,4),(14,8),(22,16),(34,28),(44,38),(52,46)), bend=dict(Spine=[4,10,12,0,-4,-6,-8,-8,-8]), point=idle_arms([0,0,0,0,0,.2,.6,.9,1]),
    plan=dict(hips=[(0,-12,44,1),(1.5,-10,45,1),(3,-5,40,1),(4.5,-2,28,1),(6,0,29,1),(7.5,0,40,1),(8.6,0,44.41,1)], elbows=[(0,-1,-.1)],
              handR=edge((0,.1,.2,.3,.4,.45),6,2.4,1)+[(5.6,6,8,0)], handL=edge((0,.1,.2,.3,.4,.5),13,2.4,1)+[(6,13,8,0)],
              footL=[(0,-2.5,14,16,1),(1.3,1,25,30,1),(2.4,10,34,10,1)]+edge((.36,.45,.55,.7,1),12,SOLE,0,1)[0:3]+[(6.6,18,SOLE+3,4,1),(8.4,26,SOLE,0,1),(9,26,SOLE,0,1)],
              footR=[(0,-3,5,20,1),(2,-9,6,42,1),(3.6,-13,9,48,1),(4.8,-14,12,34,1),(6,-16,SOLE+4,18,1),(7.4,-23,SOLE+1,6,1),(8.4,-26,SOLE,0,1),(9,-26,SOLE,0,1)]))
# Crouched, or standing, he lets the deck go: his boots draw up under him, his hands go up out of its way, and he reaches for the floor below in the pose
# his jump comes down in. The last picture holds until he lands.
DROP = dict(
    source=[(0,CROUCH,8),(4,ADVENTURE+'falling idle',4),(8,ADVENTURE+'falling idle',12),(14,JUMP,23)], frames=[0,1,2,4,6,8,11,14], ground='natural', cancel=2,
    **yaws((40,34),(34,28),(26,20),(18,12),(16,10),(16,9),(16,9),(16,9)), bend=dict(Spine=[0,2,4,4,2,0,0,0]),
    plan=dict(hips=[(0,0,34,1),(1.5,0,38,1),(4,0,44,1),(14,0,46.6,1)],
              handR=[(0,-6,38,1),(1.5,3,48,1),(4,5,79,1),(6.5,-4,78,1),(10,-13,62,1),(14,-8,50,1)],
              handL=[(0,15,38,1),(1.5,14,50,1),(4,12,79,1),(6.5,15,76,1),(10,20,64,1),(14,19,52,1)],
              footR=[(0,-14,SOLE,6,1),(1.5,-9,6,26,1),(4,-6,12,40,1),(7,-7,14,38,1),(10,-13,10,34,1),(14,-18,7,24,1)],
              footL=[(0,13,SOLE,0,1),(1.5,9,8,20,1),(4,8,19,26,1),(7,11,20,20,1),(10,15,14,16,1),(14,17,7.5,12,1)]))


# ---- a thing in his arms ----------------------------------------------------------
def feet(*keys):
    """Both boots: (time, right (forward, up, pitch), left)."""
    return dict(footR=[(t,*r,1) for t,r,_ in keys], footL=[(t,*l,1) for t,_,l in keys])


CARRIED = CARRIES['footR'], CARRIES['footL']
STOOD = STANDS['footR'], STANDS['footL']


def heel(foot, pitch):
    """The boot that stands at foot with its heel off the deck: it turns about the ball, 7 mm ahead of the ankle, which stays where it is."""
    a = pitch*pi/180
    return foot[0]+7-7*cos(a)+SOLE*sin(a), 7*sin(a)+SOLE*cos(a), pitch


def walked(foot, *moves):
    """One boot. It stands still but for its moves: (from, to, where, lift) is a step, over the deck by lift halfway, and without a lift it turns on its ball."""
    keys = [(0,*foot,1)]
    for begins,ends,where,*lift in moves:
        if begins>keys[-1][0]:
            keys.append((begins,*foot,1))
        if lift:
            keys.append(((begins+ends)/2,(foot[0]+where[0])/2,max(foot[1],where[1])+lift[0],(foot[2]+where[2])/2,1))
        keys.append((ends,*where,1))
        foot = where
    return keys+[(keys[-1][0]+30,*foot,1)]


PICK = dict(
    source=[(0,IDLE,1),(6,HEAVE,24),(10,HEAVE,30),(16,HEAVE,42),(22,IDLE,1)], frames=[0,2,4,6,8,10,12,14,16,18,20,22], cancel=10, ground='natural',
    **yaws((54,48),(40,30),(26,12),(20,4),(20,2),(20,2),(20,3),(20,4),(18,6),(18,8),(18,8),(18,8)),
    bend=dict(Spine=[-8,6,24,36,38,36,24,10,-4,-10,-9,-8]), point=idle_arms([1,.6,.2]+[0]*9),
    plan=dict(hips=[(0,0,44.41,1),(3,-6,32,1),(6,-9,19,1),(9,-9.5,18.5,1),(13,-7,30,1),(17,-3,44.6,1),(19,-2,43.2,1),(22,*CARRIES['hips'],1)],
              load=[(0,33,.4,0,-14,-8),(8,33,.4,0,-14,-8),(10.5,31,8,5,-13,-6),(13.5,27,27,12,-12,-5),(17,24,47.5,9,-11,-4),(19,24,43.8,4,-11,-4),(22,*LOAD)],
              grip=[(0,0),(1,0),(6.5,1),(22,1)], held=(8,22),
              footR=walked(STOOD[0],(.3,3.3,heel(CARRIED[0],20),3),(12,15,CARRIED[0])), footL=walked(STOOD[1],(2.7,6.3,(4,SOLE,0),3.5),(14,18,CARRIED[1],3.5))))

BREATH = breath(1,14,24)
CARRY = dict(
    source=IDLE, frames=BREATH, loop=True, fps=12, pendulum=True, calm=.35, cancel=0, ground='natural', stance_yaw=18, chest_yaw=8, bend=dict(Spine=-8),
    plan=dict(hips=[(1,*CARRIES['hips'],1),(14,CARRIES['hips'][0],44.7,1)], load=[(1,*LOAD),(14,LOAD[0],LOAD[1]+1.3,LOAD[2]+1,*LOAD[3:])], **feet((1,*CARRIED),(14,*CARRIED))))
WALKS = {k:v for k,v in BODY['Walk'].items() if k!='blade'}
CARRY_WALK = dict(WALKS, stance_yaw=8, chest_yaw=8, bend=dict(Spine=-9), plan=dict(load=[(1,*LOAD)], sway=.7, sway_at=44))
JUMPS = {k:v for k,v in BODY['Jump'].items() if k not in ('blade','settle')}
CARRY_JUMP = dict(
    JUMPS, source=[(3,JUMP,3),(23,JUMP,23),(28,IDLE,1)], 
    # his front knee stays under what he carries
    point=dict({k:v for k,v in JUMPS['point'].items() if 'Arm' not in k}, LeftUpLeg=([-34,-22,-16,-20,-34,-30,-48],[.6,.8,.85,.8,.7,.4,.2])),
    **yaws((14,4),(12,2),(10,2),(10,2),(12,4),(14,6),(18,8)), bend=dict(Spine=[-9,-15,-22,-23,-18,-11,-8]),
    # it lags behind him: low as he leaves the deck, light over the top, heavy again as he comes down
    plan=dict(hips=[(3,0,40,0),(23,0,40,0),(28,*CARRIES['hips'],1)], sway=1, sway_at=44,
              load=[(3,27,46,5,-11,-4),(5,27,46.5,7,-11,-4),(8,27,48.5,8,-11,-4),(12,27,49.5,7,-11,-4),(18,26,48.5,5,-11,-4),(23,25,45,3,-11,-4),(28,*LOAD)],
              footR=[(3,0,0,0,0),(23,-15,SOLE,0,0),(25,-15,SOLE,0,1),(28,*CARRIED[0],1)], footL=[(3,0,0,0,0),(23,14,SOLE+5,0,0),(25,14,SOLE+2,0,1),(27,*CARRIED[1],1),(28,*CARRIED[1],1)]))

# Forward: he sinks and draws it in against him, then drives it out from the chest with the whole body behind it.
THROW = dict(
    source=[(0,IDLE,1),(4,HURL,27),(8,HURL,31),(13,HURL,38),(20,HURL,46),(28,IDLE,1)], frames=[0,2,4,6,8,10,12,14,17,20,24,28], strikes=[6], cancel=9, ground='natural',
    **yaws((18,8),(20,14),(22,22),(22,26),(22,24),(18,8),(14,-8),(14,-10),(20,0),(32,18),(46,38),(54,48)),
    bend=dict(Spine=[-8,-6,-3,0,0,-5,-12,-15,-15,-12,-9,-8]), point=idle_arms([0]*9+[.3,.75,1]),
    plan=dict(hips=[(0,*CARRIES['hips'],1),(4,-5,39,1),(8,-6,37.5,1),(12,3,39.5,1),(15,5,38.5,1),(20,3,40,1),(26,0,44.2,1),(28,0,44.41,1)],
              load=[(0,*LOAD),(4,20,39,13,-10,-3),(7.5,19,38.5,16,-10,-3),(10,28,47,8,-11,-4),(12,40,55,-3,-12,-6),(14,46,58,-9,-12,-7),(28,46,58,-9,-12,-7)],
              grip=[(0,1),(13,1),(17,.85),(22,0),(28,0)], held=(0,11.9),
              footR=walked(CARRIED[0],(.3,4.5,STOOD[0],3),(8.5,12,heel(STOOD[0],18)),(20,25,STOOD[0])), footL=walked(CARRIED[1],(4.7,10.7,STOOD[1],6))))
# Up: down under it, then all of him bursts straight, and it leaves his hands over his head.
THROW_UP = dict(
    source=[(0,IDLE,1),(5,BURST,27),(8,BURST,32),(12,BURST,42),(18,BURST,47),(28,IDLE,1)], frames=[0,2,4,6,8,10,12,14,17,20,24,28], strikes=[6], cancel=9, ground='natural',
    **yaws((18,8),(18,6),(18,4),(18,4),(18,4),(18,4),(18,6),(20,10),(24,16),(32,26),(46,40),(54,48)), head_yaw=2, nod=[0,4,6,2,-4,-14,-20,-22,-20,-12,-3,0],
    bend=dict(Spine=[-8,-2,2,2,-2,-6,-7,-7,-7,-8,-8,-8]), point=idle_arms([0]*9+[.25,.75,1]),
    plan=dict(hips=[(0,*CARRIES['hips'],1),(5,-6,30,1),(8,-6,28.5,1),(11,-4,45,1),(12.5,-4,50.5,1),(14,-4,50.5,1),(18,-2,45.5,1),(24,0,44,1),(28,0,44.41,1)],
              load=[(0,*LOAD),(5,22,31,10,-11,-4),(8,21.5,29.5,12,-11,-4),(10,23,50,6,-10,-3),(11.2,20,72,2,-8,0),(12,17,85,0,-7,3),(14,16,91,-2,-7,3),(17.5,19,86,-2,-7,3),(21,27,62,0,-8,0),(28,30,46,0,-8,0)],
              grip=[(0,1),(18,1),(25,0),(28,0)], held=(0,11.9),
              footR=walked(CARRIED[0],(9,12.3,heel(CARRIED[0],32)),(14.5,18,CARRIED[0]),(18.5,23,STOOD[0],3)), footL=walked(CARRIED[1],(9,12.3,heel(CARRIED[1],30)),(14.5,18,CARRIED[1]),(22.5,27,STOOD[1],3.5))))
# Down, from a ledge: up before his face, and over the edge with both arms and his back.
THROW_DOWN = dict(
    source=[(0,IDLE,1),(5,HURL,25),(8,HURL,30),(13,AXE+'downward',29),(18,AXE+'downward',33),(28,IDLE,1)], frames=[0,2,4,6,8,10,12,14,17,20,24,28], strikes=[6], cancel=9, ground='natural',
    **yaws((18,8),(18,8),(18,8),(18,8),(18,6),(16,2),(14,0),(14,0),(18,6),(28,20),(46,40),(54,48)),
    bend=dict(Spine=[-8,-9,-8,-6,-2,10,20,22,16,4,-6,-8]), point=idle_arms([0]*9+[.3,.75,1]),
    plan=dict(hips=[(0,*CARRIES['hips'],1),(4,-3,42,1),(8,-4,45,1),(12,-3,37,1),(15,-3,35,1),(20,-2,39,1),(26,0,44.2,1),(28,0,44.41,1)],
              load=[(0,*LOAD),(3.5,22,47,8,-11,-4),(8,20,69,14,-10,-3),(10,31,58,-4,-11,-5),(12,35.5,36,-24,-11,-5),(14,35,28,-32,-12,-7),(28,35,28,-32,-12,-7)],
              grip=[(0,1),(13,1),(17,.8),(22,0),(28,0)], held=(0,11.9),
              footR=walked(CARRIED[0],(.3,4.5,STOOD[0],3),(8,12,heel(STOOD[0],14)),(20,25,STOOD[0])), footL=walked(CARRIED[1],(20.5,26,STOOD[1],3.5))))

CLIPS = {'Climb': CLIMB, 'ClimbTop': OVER, 'DropThrough': DROP, 'PickUp': PICK, 'CarryIdle': CARRY, 'CarryWalk': CARRY_WALK, 'CarryJump': CARRY_JUMP,
         'ThrowObject': THROW, 'ThrowUp': THROW_UP, 'ThrowDown': THROW_DOWN}
CHARACTER = dict(KAGE, id='KageClimb', game='', weapon=None, clips=CLIPS, dress=('characters.kage_climb_parts','Climber'), canvas=1.15,
                 out='kage-climb-render', dest='KageClimb', manifest='kage_climb_anims.json')
