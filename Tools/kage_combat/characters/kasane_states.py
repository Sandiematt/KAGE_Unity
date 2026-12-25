"""What Kasane does between his attacks: he walks, runs, crouches, jumps, dodges, guards, parries, is hit, falls, gets up, and kneels beaten.

His Idle, The Ledger, is in kasane.py, and its carry is read from there: the sickle low in front with its hook up, the chain wound on the left forearm.
Walk holds all of it alike and everything else comes out of it and goes back into it, so nothing jumps where the game cuts from one to another.
In his second phase he fights in Balanced Accounts, the clips named @balanced: the sickle over his shoulder, the chain let out and its weight turning beside him.
The chain hangs by itself in the first stance (cast left out). In the second every clip says where the weight is (kasane_parts.py explains the fields).

His thighs are drawn longer than those of the takes, so their feet would slide and float with him. Every clip that stands on the deck says where his soles are (feet).
"""
from math import acos, atan2, cos, degrees, hypot, pi, radians, sin

from characters import breath
from characters.kasane import CLIPS as HIS     # only his Idle is in it as yet: kasane.py asks for this file after it
from falls import BACKWARD, CROUCH, DEATH, LANDS, falls, impaled

AXE = 'Pro Melee Axe Pack/'
MAGIC = 'Pro Magic Pack/'
GREAT = 'Great Sword Pack/great sword '
STANDING = AXE+'standing idle'

IDLE = HIS['Idle']
BLADE, TURN = IDLE['blade'][0], IDLE['weapon_yaw']      # how he carries the sickle
RIGHT, LEFT = (tuple(IDLE['point'][side+bone][0] for bone in ('Arm','ForeArm')) for side in ('Right','Left'))
FRONT, BACK = IDLE['stand']['front'], IDLE['stand']['back']


def arms(right, left, weight=.92, carry=(RIGHT,LEFT)):
    """The point fields of both arms from (upper arm, forearm) in degrees, one an exposure, or one for them all. None is how he carries them in his stance."""
    out = {}
    for side, keys, own in (('Right',right,carry[0]),('Left',left,carry[1])):
        for i,bone in enumerate(('Arm','ForeArm')):
            out[side+bone] = ([(k or own)[i] for k in keys] if isinstance(keys,list) else (keys or own)[i], weight)
    return out


THIGH, SHIN, ANKLE = 20.18*1.22, 18.69, 5.8     # his legs as they are drawn (legs in kasane_parts.py), and how high the ankle is over the sole, mm
FLAT = -42.8                                    # where the foot bone points when the sole is on the deck
STANDS = ANKLE+2.9+((IDLE['stand']['reach']*(THIGH+SHIN))**2-((FRONT+BACK)/2)**2)**.5       # how high his hips are in his Idle, 2.9 mm over their sockets
NEAR, FAR = (-BACK,0,0), (FRONT,0,0)            # his feet in his Idle


def leg(x, z):
    """The angles of thigh and shin that put an ankle x mm ahead of its hip socket and z mm above it, the knee forward."""
    d = min(hypot(x,z),(THIGH+SHIN)*.995)
    aim, knee = atan2(z,x), acos((THIGH**2+d*d-SHIN**2)/(2*THIGH*d))
    shin = degrees(atan2(d*sin(aim)-THIGH*sin(aim+knee),d*cos(aim)-THIGH*cos(aim+knee)))
    return degrees(aim+knee), shin-360 if shin>0 else shin         # never across 180, or an in-between swings it round the other way


def rests(lean):
    """How much higher his ankle is than on a flat sole while a foot stands on its toes (lean below 0) or on its heel, mm."""
    a = radians(lean)
    return (4.4 if lean>0 else -7.8)*sin(a)+ANKLE*(cos(a)-1)


def feet(high, near, far, seats):
    """The point field of legs that stand where they are told. high: how high his hips are in each exposure, mm. near (his right foot) and far: (ahead of his
    hips, height of the ankle over where it is on a flat sole, or None for a foot that rests on the deck, lean of the sole, heel down first is positive). seats:
    where the take has his hip sockets in that exposure, (ahead of his hips, below them) for the near one and then the far one."""
    out = {}
    for side,foot,k in (('Right',near,0),('Left',far,2)):
        angles = [leg(x-seat[k],ANKLE+(rests(lean) if z is None else z)-(h-seat[k+1])) for h,(x,z,lean),seat in zip(high,foot,seats)]
        out.update({side+'UpLeg':([round(a,1) for a,_ in angles],1),side+'Leg':([round(b,1) for _,b in angles],1),side+'Foot':([round(FLAT+lean,1) for _,_,lean in foot],1)})
    return out


# His hips over one cycle of the walk, mm forward by source frame, for feet that stand still on the deck. Of the walks this one goes furthest with each step:
# at the pace of the game he takes one in half a second.
HIPS = [0,2.86,5.86,8.83,11.62,14.35,17.1,19.89,22.67,25.62,28.64,31.16,33.42,35.67,38.1,41.04,44.26,47.8,51.6,55.39,58.94,62.14,64.99,67.96,70.65,73.07,75.16,77.16,79.07,
        81.18,83.51,86.17,89.01,91.62,93.99]
CYCLE = 35
STEPS = [1]+[round(1+CYCLE*k/16,2) for k in range(1,15)]+[34]       # the first and the last have to be whole
SEATS = [(-.4,2.2,6.4,2.9),(-.7,2.4,6.5,2.8),(-1,2.6,6.7,2.8),(-1.4,2.6,6.9,2.8),(-1.7,2.5,7.1,2.7),(-1.6,2.7,7.2,2.6),(-1.5,2.9,7.2,2.2),(-1.4,3.1,7.2,2.1),(-1.1,3.1,7,2.2),
         (-1,2.9,6.8,2.4),(-.9,2.6,6.6,2.9),(-.5,2.5,6.3,3),(.1,2.4,5.9,3),(.3,2.2,6,2.9),(.1,2.1,6.2,2.9),(-.2,2.1,6.4,2.9)]
TOUCH = dict(Left=.255, Right=.755)     # the share of a cycle at which each heel comes down
SINKS = [(0,.1),(.16,-1),(.34,-.7),(.62,.35),(.82,.6),(1,.1)]      # how his weight goes down on a foot and up over it, from one landing to the next


def between(keys, t):
    """A curve through (time, value) that comes to rest in each of them."""
    for (a,u),(b,v) in zip(keys,keys[1:]):
        if t<=b:
            t = (t-a)/(b-a)
            return u+(v-u)*t*t*(3-2*t)
    return keys[-1][1]


def strides(frames, drop=2.4, down=.60):
    """The point field of his legs through one cycle of the walk. The heel comes down first, he sinks drop mm on that foot, and each sole stays where it is until the
    other one has taken him: down is the share of a cycle a foot is on the deck. The take is made for shorter thighs: with his the planted foot slides."""
    stride = HIPS[-1]*CYCLE/(CYCLE-1)

    def where(f):
        """How far his hips have come at a source frame, cycles before and after this one included."""
        n, t = int((f-1)//1), (f-1)%1
        a, b = (HIPS[k%CYCLE]+stride*(k//CYCLE) for k in (n,n+1))
        return a+(b-a)*t
    heel, toe = (-4.4,-ANKLE), (7.8,-ANKLE)
    turned = lambda p, a: (p[0]*cos(radians(a))-p[1]*sin(radians(a)),p[0]*sin(radians(a))+p[1]*cos(radians(a)))

    def planted(s, at):
        """The ankle and the lean of a foot whose flat ankle stands at, s from its landing (0) to its last touch (1)."""
        lean = 16*(1-s/.13) if s<.13 else 0 if s<.58 else -34*((s-.58)/.42)**1.6
        p = heel if lean>0 else toe
        r = turned(p,lean)
        return at+p[0]-r[0], p[1]-r[1], lean
    high, soles = [], dict(Right=[],Left=[])
    for f in frames:
        share = (f-1)/CYCLE
        high.append(STANDS-1.2+drop*between(SINKS,((share-TOUCH['Left'])*2)%1))
        for side,lands in TOUCH.items():
            s = (share-lands)%1
            begin = f-s*CYCLE
            # where he puts it: as far ahead of his hips as it will be behind them when it leaves the deck
            spot = where(begin+down*CYCLE*.5)+2
            if s<=down:
                x, z, lean = planted(s/down,spot)
            else:
                q = (s-down)/(1-down)
                (x0,z0,a0), (x1,z1,a1) = planted(1,spot), planted(0,spot+stride)
                e = q*q*(3-2*q)
                x, z = x0+(x1-x0)*e, z0+(z1-z0)*e+2.6*sin(pi*q)
                lean = a0+(a1-a0)*e-14*sin(pi*min(1,q*2.2))*(1-q)
            soles[side].append((x-where(f),z,lean))
    return feet(high,soles['Right'],soles['Left'],SEATS)


def sway(frames, size, late, beats=2):
    """A bend that is size degrees at its most late frames after each foot has come down (beats=1: after the far one), and as much the other way between."""
    return [round(size*cos(2*pi*beats*(f-1-TOUCH['Left']*CYCLE-late)/CYCLE),2) for f in frames]


# The run: the take's own soles, under hips that ride higher.
RUNNING = dict(high=[43.4,45.9,45,40.7,43.1,46.7,46.2,41.4],
               near=[(-13.2,2.3,-7),(-20,7.1,-63),(-20.7,10.1,-99),(-12.6,12.7,-101),(-4.5,7.2,-69),(7.5,3.1,0),(12.5,.5,11),(.8,.2,9)],
               far=[(-5.7,6.8,-68),(6.7,3.9,-13),(15.3,1.3,16),(6.1,.1,5),(-7.3,.8,1),(-15.5,4.6,-61),(-18.7,10.1,-88),(-13.3,11,-102)],
               seats=[(2.8,3.1,3.3,2.8),(3.3,3.5,2.7,2.6),(3.6,3.4,2.7,2.3),(3.6,3,3.1,2.3),(2.5,3,3.5,2.9),(2.2,3,3.4,3.4),(2.4,2.9,3.5,3.2),(2.9,2.8,3.6,2.7)])
# One long, low lunge in under a blow: off the near foot, down on the far one with all he weighs, and the near one drawn up behind it.
UNDER = dict(high=[STANDS-1,38,36.8,36.4,36.2,STANDS-2], near=[NEAR,(-32,2.6,-34),(-31,5,-52),(-25,6,-50),(-21,2.4,-22),NEAR],
             far=[FAR,(27,3,6),(31,2.2,14),(31,.6,12),(28,0,0),FAR],
             seats=[(-2.5,3.3,6.1,3.9),(-3.1,4,6.8,3.2),(-4.1,4,7.4,3.2),(-3.4,3.7,6.9,3.4),(-2.8,3.2,6.3,4),(-1.7,2.9,5.4,4.3)])
# Up off both feet and down on both. In the air he draws them up under him.
VAULT = dict(high=[35,50,67.5,64.5,55,38,39], near=[(-20,0,0),(-16,8.8,-60),(-4.7,31.9,-21),(-.3,36.5,-28),(-8,22.3,-50),(-21,0,0),NEAR],
             far=[(25,0,0),(26,11,-22),(21.4,34.2,-26),(18.2,38.2,-26),(21,20.2,-16),(25,0,0),FAR],
             seats=[(-4,3.5,8,2.6),(-2.9,3.8,8.1,1.4),(-2.9,5.1,7.9,1.1),(-1.3,4.2,7.8,0),(-1.5,4.3,7,1.7),(-1.5,5.2,5.5,2.2),(-3.2,4,7.2,2.9)])
# One step back, hips first: the rear leg goes out behind him to its full length while his chest is still over the front foot, takes all of him, and the front heel
# drags home. In the game his hips go back all the while.
STEP = dict(high=[STANDS,STANDS-4,STANDS-6.2,STANDS-5.8,STANDS-5,STANDS-3.4,STANDS-1.4,STANDS],
            near=[NEAR,(-33,2.4,-14),(-40,1.2,2),(-36.5,0,0),(-31,0,0),(-26,0,0),NEAR,NEAR], far=[FAR,(30,0,0),(32,None,-8),(33,None,16),(31,None,10),(27,0,0),FAR,FAR],
            seats=[(-4,3.3,8.1,2.5)]*8)
# Driven back on his heels: the rear foot goes back to catch him, and comes up again after it.
STAGGER = dict(high=[STANDS,STANDS-1,STANDS-3.5,STANDS-5.5,STANDS-4,STANDS-2,STANDS], near=[NEAR,(-26,2,-6),(-31,.5,4),(-30,0,0),(-28,0,0),(-25,0,0),NEAR],
               far=[FAR,(25,None,8),(24,None,14),(25,None,8),FAR,FAR,FAR],
               seats=[(1,2.6,5.2,2.9),(1.4,2.6,5.8,1.7),(1.9,1.8,6,.4),(.7,2.3,6.9,0),(1,2.3,6.7,.2),(1.4,2.4,5.8,1.7),(1.1,2.6,5.2,2.8)])
# Down onto the near knee.
KNEELING = dict(high=[STANDS,STANDS-.5,STANDS-2.2,STANDS-4.6,STANDS-6,STANDS-6.4,STANDS-6.5], near=[NEAR,(-22,None,-8),(-20,None,-18),(-18,None,-30),(-17,None,-36),(-16.5,None,-38),(-16,None,-38)],
                far=[FAR,(25,0,0),(24,0,0),(23.5,0,0),(23,0,0),(23,0,0),(23,0,0)],
                seats=[(-4.6,3.1,8.5,2),(-4.6,3,8.4,2.2),(-4.2,2.9,8.2,2.4),(-2.9,2.8,7.5,2.9),(-1.9,3.1,6.5,3.4),(-2.1,3.7,6.1,3.4),(-2,3.9,6,3.3)])
# His knees give under him, and how he comes up again onto the feet he stands on.
GIVING = dict(high=[STANDS-1,STANDS-.6,STANDS-1,STANDS-1.6,STANDS-2.8,STANDS-4,STANDS-5.4,STANDS-8,28,21.5,15.5],
              near=[NEAR,(-24,None,-2),(-24,None,-6),(-23,None,-10),(-22,None,-16),(-20,None,-24),(-17,None,-32),(-11,None,-34),(3,None,-24),(14,None,-6),(24,0,0)],
              far=[FAR,(26,None,8),(26,None,12),(26,None,8),(26,None,2),(26.5,0,0),(28,0,0),(30,0,0),(31,None,6),(32,None,16),(34,None,30)],
              seats=[(-1.5,2.6,7.9,.9),(-.6,2.5,7.4,.9),(.4,2.3,6.9,.8),(0,2.3,7,.8),(.5,2.2,6.6,.9),(1,2,6.2,1),(2,1.8,5.6,1),(2.8,1.7,5.1,1.1),(5.2,1.2,2.7,1.8),(9.2,-1.5,-1.3,3.7),(8.2,-4.5,.3,3.3)])
# Up again without a swing: he draws his heels in, pushes himself up on the sickle hand until he sits, gets the near knee under him, and stands up over the front foot.
RISING = dict(high=[11,13.6,14.6,12.6,20,31.6,33.8,35.4,38,STANDS-1],
              near=[(36,None,48),(30,None,22),(25,None,4),(22,None,-4),(14,None,-10),(-9,None,-40),(-17,None,-34),(-21,None,-20),(-23.5,None,-5),NEAR],
              far=[(40,None,54),(35,None,34),(31,None,12),(29,0,2),(27,0,0),(25.5,0,0),(25,0,0),(25.5,0,0),FAR,FAR],
              seats=[(-.2,-4.2,5,-2.8),(-1.6,-5.5,4.5,-2.5),(-1.1,-7,4.6,-.5),(4.8,-5.5,2.5,2.5),(7.5,-.7,-.2,2.8),(1.8,.7,3.9,2.9),(-3.9,2,8,3),(-3.8,2.4,8,2.8),(-3.9,2.8,8.1,2.5),(-3.9,3.2,8,2.6)])
# where the take has his hip sockets as both his knees give
SPENT = [(-1.3,2.8,6.4,3.3),(.7,2.6,5.9,2.2)]


# ---- how he goes down -----------------------------------------------------------------------------------------------
# Where his arms are once his shoulders meet the deck, one key an exposure of the landing (falls.py): the sickle arm along his side, the other one beside it.
SIDE = [(20,12),(22,14),(6,2),(-14,-14),(-22,-20),(-18,-16),(-20,-18)]
OFF = [(30,20),(34,24),(16,10),(0,-2),(-10,-10),(-9,-9),(-10,-10)]
WOUND = dict(Death=[None,(-24,58),(-6,58),(-14,34),(-40,4),(-66,-34),(-80,-62),(-84,-74),(-84,-76),(-78,-68),(-54,-46),(-2,-8),(20,10),*OFF],
             Launched=[None,(-20,56),(4,54),(22,48),(36,50),(46,54),(54,58),(58,60),(52,46),OFF[0]],
             GetUp=[OFF[-1],(-4,-6),(8,6),(14,14),(-2,14),(-50,10),(-52,14),(-54,24),(-50,38),(-47,48),None],
             KnockOutLoser=[None,(-30,56),(-22,50),(-34,30),(-46,8),(-48,-8),(-34,-8),(-14,8),(8,26),(28,40),(38,46),(38,38),*OFF])
# Where the weight lies once that hand is low: on the deck ahead of it (cast and swing), and before that it hangs.
SPILLED = dict(Death=[None]*8+[-62,-36,-28,-66,-62,-60,-60,-48,-28,-16,-16,-14], Launched=[None]*8+[-66,-60], GetUp=[-14,-18,-34,-42,-66]+[None]*6,
               KnockOutLoser=[None]*11+[-64,-60,-60,-48,-28,-16,-16,-14])
# His knees give, and the sickle drags the arm down after them until he goes over.
DRAGGED = dict(Death=[None,(-84,-58),(-76,-50),(-72,-40),(-76,-46),(-80,-50),(-82,-52),(-82,-52),(-80,-48),(-74,-42),(-60,-32),(-36,-18),(-6,0),*SIDE],
               Launched=[None,(-76,-46),(-52,-18),(-24,6),(-2,20),(10,28),(18,32),(22,32),(24,24),SIDE[0]],
               GetUp=[SIDE[-1],(-22,-22),(-26,-26),(-34,-30),(-70,-50),(-86,-60),(-94,-60),(-96,-58),(-93,-54),(-90,-49),None],
               KnockOutLoser=[None,(-92,-56),(-94,-58),(-94,-58),(-92,-56),(-86,-48),(-74,-38),(-56,-24),(-36,-8),(-14,8),(6,16),(18,16),*SIDE])
# From over his shoulder it goes on over, and lies out beyond his head.
BEYOND = [(172,158),(176,166),(184,176),(195,190),(200,197),(197,194),(198,195)]
FLUNG = dict(Death=[None,(204,92),(206,116),(204,124),(200,126),(196,130),(192,134),(188,138),(184,142),(180,146),(176,150),(172,154),(170,156),*BEYOND],
             Launched=[None,(204,92),(204,112),(198,126),(192,134),(187,144),(180,150),(175,155),(172,156),BEYOND[0]],
             GetUp=[BEYOND[-1],(198,192),(200,184),(204,172),(214,150),(214,126),(210,108),(206,94),(203,84),(200,74),None],
             KnockOutLoser=[None,(204,90),(206,112),(204,122),(204,124),(202,126),(198,130),(192,134),(184,140),(174,142),(164,138),(156,138),*BEYOND])


LANDED = [79 if f==72 else f for f in DEATH]     # at 72 the take turns his face away for one exposure
UP = [1,1,.97,.92,.75,.5,.3,.2,.1,.04,0]        # how much of the way he lies is left in each exposure of his get-up


def down(right, left, carry, **fields):
    """falls() with his arms taken from how he carries them all the way to the deck and his feet from where he stands, and a get-up of his own."""
    n = len(DEATH)-8
    clips = falls(tilt=2, nod=6, sag=10, death=dict(frames=LANDED, blend=[13,14]),
                  loser=dict(source=[(0,BACKWARD,2),(2,BACKWARD,8),(4,BACKWARD,13),(22,BACKWARD,13),(24,BACKWARD,LANDS),(26,BACKWARD,79),(28,BACKWARD,82),(30,BACKWARD,84),(32,BACKWARD,86),
                                     (34,BACKWARD,89),(36,BACKWARD,92)], blend=[n-1,n,n+1]), **fields)
    legs = [side+bone for side in ('Right','Left') for bone in ('UpLeg','Leg','Foot')]
    lies = {bone:clips['Death']['point'][bone][0][-1] for bone in legs}
    back = {bone:keys[-1] for bone,keys in clips['Death']['bend'].items()}
    for key in ('Death','Launched','KnockOutLoser'):
        clips[key]['point'] = point = {**clips[key]['point'],**arms(right[key],left[key],carry=carry)}
        for bone,(angles,_) in feet(**GIVING).items():
            old, weights = (list(v) for v in point[bone])
            if key=='Death':            # his feet as told until he sits, and then over with him
                old[:11], weights[:12] = angles, [1]*12
                old[11] = round((old[10]+old[12])/2,1)
            else:                       # out of his stance into the line of the fall: at once, or stiff as a tree on his heels
                still, till = (0,2) if key=='Launched' else (1,6)
                for i in range(till):
                    t = max(0,i-still)/(till-still)
                    old[i] = round(angles[0]+(old[till]-angles[0])*t*t*(3-2*t),1)
                weights = [1]*len(weights)
            point[bone] = old, weights
        # low on the deck the chain between his hands is drawn in, or its loop would hang through it
        low = dict(Death=8,Launched=7,KnockOutLoser=10)[key]
        clips[key]['taut'] = [round(min(1,max(0,(k-low+2)/3))*.7,2) for k in range(len(clips[key]['frames']))]
    eased = lambda v: [round(v[0]+(v[1]-v[0])*w,2) for w in UP] if isinstance(v,tuple) else v
    clips['GetUp'] = dict(source=[(0,BACKWARD,92),(6,BACKWARD,74),(10,BACKWARD,57),(13,CROUCH,2),(20,CROUCH,17)], frames=[0,2,4,6,8,10,11.5,13,15,17,20], head='free', settle=True,
                          ground=['body']*7+['foot']*4, taut=[.7]*5+[.6,.4,.2]+[0]*3, bend=dict(Hips=[back['Hips'],back['Hips'],3,2]+[0]*7, Spine1=[back['Spine1'],back['Spine1'],2,4,8,16,14,6,2,0,0],
                                                                Neck=[back['Neck'],30,24,18,12,8,4,0,0,0,0]),
                          point={**arms(right['GetUp'],left['GetUp'],carry=carry),**{bone:([lies[bone]]+angles,1) for bone,(angles,_) in feet(**RISING).items()}},
                          **{name:eased(v) for name,v in fields.items()})
    for key,clip in clips.items():
        clip['cast'], clip['swing'] = [None if a is None else 15 for a in SPILLED[key]], [-90 if a is None else a for a in SPILLED[key]]
    return clips


def hung(right, left, **fields):
    """impaled() on both knees: his feet from where he stands, and then his shins flat on the deck behind him."""
    told = feet([STANDS-3,33.5],[NEAR,(-21,None,-30)],[(25,0,0),(14,None,-26)],SPENT)
    lie = dict(Right=[(-80,-170,-152),(-76,-177,-165),(-76,-178,-166)],Left=[(-66,-164,-146),(-70,-176,-164),(-70,-177,-165)])
    legs = {side+bone:(told[side+bone][0]+[k[i] for k in keys],1) for side,keys in lie.items() for i,bone in enumerate(('UpLeg','Leg','Foot'))}
    return impaled(dies=57, ground=['foot']*2+['body']*3, point={**arms(right,left),**legs}, **fields)


# ---- Balanced Accounts ----------------------------------------------------------------------------------------------
OVER, OUT = (198,66), (-46,-16)         # the sickle arm folded back over the shoulder, and the far fist low ahead of him with the chain let out of it
RAISED = 128                            # the sickle over his shoulder, its hook forward over the helmet
HANG = 27                               # mm of chain under that fist: half a metre of it, and what is left of its swing


def turning(count, turns=1, wide=14, deep=4):
    """The weight on its way round under his fist, count exposures of a loop: a slow flat ring seen from the side, near the camera on the way back."""
    way = [2*pi*turns*k/count for k in range(count)]
    at = [(wide*sin(a),-HANG-deep*cos(a)) for a in way]
    return dict(cast=[round(hypot(x,z),2) for x,z in at], swing=[round(degrees(atan2(z,x)),2) for x,z in at], before=[round((1+cos(a))/2,2) for a in way], coil=0)


CLIPS = {
    # Everybody walks in Kage's stance (stance.py), closer to profile than he stands: his arms reach differently so that sickle and fist stay where his Idle has them.
    # A man who weighs what he is worth: each foot comes down flat, his whole trunk sinks after it and his head after that, and only then does the next one leave the deck.
    'Walk': dict(source=MAGIC+'Standing Walk Forward', frames=STEPS, blade=[BLADE+b for b in sway(STEPS,-1.6,5)], weapon_yaw=TURN, roll=1, loop=True, fps=12, cancel=0, period=CYCLE,
                 cast=17, swing=[-88+b for b in sway(STEPS,24,4)], stance_yaw=3, chest_yaw=[18+b for b in sway(STEPS,5,2,1)], bend=dict(Spine=[0+b for b in sway(STEPS,3.4,3)],Neck=sway(STEPS,-2.6,5)), point={**arms((-96,-49),(-32,42)),**strides(STEPS)}),
    # Head down and shoulder first behind the wound chain, the sickle dragged after him.
    'Run': dict(source=AXE+'unarmed run forward', frames=[1,4,7,10,13,16,19,22], blade=[194,197,200,197,194,197,200,197], roll=0, loop=True, cancel=0, period=24, wind=.6, bend=dict(Spine=14),
                point={**arms((-128,-150),(-34,40),.85),**feet(**RUNNING)}),
    # Lower on the same two feet, the wound arm in front of him.
    'Crouch': dict(IDLE, frames=breath(1,28,16), blade=[BLADE+10]*16, stand=dict(front=FRONT+1, back=BACK+1, reach=.885, flat=True), bend=dict(Spine=12),
                   point=arms((-84,-34),(-36,60))),
    # Up from both feet with a great heave, and down into a deep knee: the last two exposures are the landing.
    'Jump': dict(source=AXE+'standing jump', frames=[14,18,22,27,31,38,47], blade=[-14,-32,-18,2,8,-4,BLADE], weapon_yaw=TURN, roll=1, cancel=1, enter=True, settle=True,
                 point={**arms([(-92,-52),(-104,-72),(-84,-48),(-60,-18),(-54,-10),(-90,-46),None],[(-56,40),(-16,66),(-6,70),(-20,60),(-14,68),(-54,36),None]),**feet(**VAULT)}),
    # In under the blow behind his wound forearm, shoulder first, the hook held low ahead of him.
    'Roll': dict(source=MAGIC+'Crouch Walk Forward', frames=[1,6,11,16,21,26], blade=[BLADE,-8,-4,-4,-10,BLADE], weapon_yaw=TURN, roll=1, cancel=5, enter=True, settle=True,
                 bend=dict(Spine=[4,20,28,28,16,2]),
                 point={**arms([None,(-104,-48),(-116,-46),(-116,-46),(-104,-46),None],[None,(-22,56),(-12,64),(-12,64),(-26,58),None]),**feet(**UNDER)}),
    # One short, solid shift: he sits back off the front foot, the rear one reaches out and takes all of him, and the front heel drags home.
    'BackStep': dict(moves=['backflip'], source=STANDING, frames=[1,3,5,7,9,12,15,18], blade=[BLADE,-8,6,8,-10,-26,-24,BLADE], weapon_yaw=TURN, roll=1, cancel=6, cast=[15,16,18,18,16,15,15,15], swing=[-90,-64,-34,-38,-84,-112,-100,-90], enter=True, settle=True,
                     bend=dict(Spine=[-3,7,17,14,3,-10,-7,-3],Neck=[0,-4,-9,-8,0,8,5,0]),
                     point={**arms([None,(-76,-30),(-60,-18),(-58,-16),(-78,-36),(-96,-56),(-92,-52),None],[None,(-34,50),(-18,44),(-16,46),(-34,56),(-52,54),(-48,53),None]),
                            **feet(**STEP)}),
    # The crescent stood up in front of his face, its thorned back to the blow, and the wound forearm behind the haft.
    'Block': dict(source=STANDING, frames=[1,4,8,14], blade=[BLADE,4,37,32], weapon_yaw=[TURN,4,0,0], roll=1, cancel=0, enter=True,
                  stand=dict(front=24, back=26, reach=.90, flat=True), bend=dict(Spine=[-3,4,10,8]), point=arms([None,(-70,-20),(-36,15),(-39,13)],[None,(-40,56),(-32,60),(-34,60)])),
    # Out of the guard and back into it: he sits back, and strikes the blow aside with that back.
    'Parry': dict(source=STANDING, frames=[14,16,18,20,23,26], blade=[32,37,12,0,20,32], weapon_yaw=0, roll=1, cancel=3, stance_yaw=68, chest_yaw=[59,66,46,42,52,59],
                  stand=dict(front=24, back=26, reach=.90, flat=True), bend=dict(Spine=[8,-2,14,16,11,8]),
                  point=arms([(-39,13),(-38,18),(-16,8),(-12,0),(-28,8),(-39,13)],[(-34,60),(-28,62),(-60,30),(-62,26),(-46,46),(-34,60)])),
    # The blow throws his chest back and his head after it, the rear leg catches him, and his weight rolls forward again.
    'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,4,8,13,19,27,37], blade=[BLADE,-32,-36,-20,-10,-15,BLADE], weapon_yaw=TURN, roll=1, cancel=4, settle=True, stance_yaw=[50,46,44,44,46,48,50],
                      chest_yaw=[43,36,30,30,34,40,43], head='free', bend=dict(Spine=[-3,-4,4,14,15,5,-3],Neck=[0,18,8,-7,-4,6,0]),
                      point={**arms([None,(-84,-66),(-62,-44),(-56,-26),(-78,-34),(-90,-48),None],[None,(-22,58),(4,66),(-4,60),(-34,50),(-48,48),None],.86),
                             **feet(**STAGGER)}),
    # Straight over backwards and flat on his back, the sickle flat on the deck beside him.
    **down(DRAGGED, WOUND, (RIGHT,LEFT), blade=(BLADE,-4), weapon_yaw=(TURN,10), roll=(1,.84)),
    'Impaled': hung([(-86,-52),(-90,-70),(-94,-84),(-95,-86),(-95,-86)],[(-50,34),(-70,-30),(-88,-80),(-89,-82),(-89,-82)],
                    blade=(BLADE,-36), weapon_yaw=(TURN,10), roll=(1,.84)),
    # Beaten: down on one knee, the sickle's hook in the deck and his weight on it, his head hanging.
    'Kneel': dict(source=MAGIC+'Standing Idle To Crouch', frames=[1,3,5,8,11,14,17], head='free', settle=False, enter=True, ground=['foot']*4+['body']*3,
                  stance_yaw=[50,48,46,42,38,36,36], blade=[BLADE,-30,-42,-54,-60,-62,-62], roll=[1,.85,.25,0,0,0,0],
                  bend=dict(Spine=[-3,0,4,9,14,17,18],Neck=[0,4,8,14,19,22,23]),
                  point={**arms([None,(-80,-40),(-64,-28),(-50,-24),(-46,-30),(-46,-32),(-46,-32)],[None,(-54,34),(-72,-4),(-84,-40),(-88,-56),(-90,-60),(-90,-60)]),
                         **feet(**KNEELING)},
                  # and the chain runs off his arm onto the deck
                  cast=[15,15,18,26,38,45,46], swing=[-90,-84,-70,-50,-35,-29,-28], bow=[0,0,-1,-3,-6,-8,-8], coil=[1,1,.9,.6,.3,.15,.15]),
}
OPEN = (OVER,OUT)
CLIPS.update({
    # Taller, on the rear leg, his chest open: the sickle waits over his shoulder, and the weight goes round beside him without hurry.
    'Idle@balanced': dict(source=STANDING, frames=[1]+[round(1+55*k/32,3) for k in range(1,31)]+[54], blade=[RAISED]*32, weapon_yaw=0, roll=0, loop=True, period=55, calm=.4, fps=12, cancel=0,
                          stand=dict(front=FRONT-2, back=BACK, reach=.965, flat=True),
                          # he leans a hair against the pull of it, and the hand that turns it goes round with it
                          bend=dict(Spine=[round(-6-.8*sin(2*pi*k/32),2) for k in range(32)]), point=arms(OVER,[(OUT[0],round(OUT[1]+2.5*sin(2*pi*(k+4)/32),1)) for k in range(32)]), **turning(32)),
    'Walk@balanced': dict({k:v for k,v in CLIPS['Walk'].items() if k not in ('cast','swing')}, blade=[RAISED+b for b in sway(STEPS,2,5)], weapon_yaw=0, roll=0, bend=dict(Spine=[-3+b for b in sway(STEPS,3.4,3)],Neck=sway(STEPS,-2.6,5)),
                          point={**arms((199,76),(-28,-22)),**strides(STEPS)}, **turning(16)),
    # The sickle stays where it is, and the weight streams after him.
    'Run@balanced': dict(CLIPS['Run'], blade=[132,135,138,135,132,135,138,135], roll=0, bend=dict(Spine=12), point={**arms((196,80),(-112,-60),.9),**feet(**RUNNING)},
                         cast=[36]*8, swing=[-152,-158,-164,-158,-152,-158,-164,-158], before=1, coil=0),
    'Jump@balanced': dict(CLIPS['Jump'], blade=[134,146,132,122,124,140,RAISED], weapon_yaw=0, roll=0, coil=0,
                          point={**CLIPS['Jump']['point'],**arms([(204,80),(208,92),(200,70),(190,56),(192,60),(204,84),None],[(-70,-30),(-40,20),(-26,30),(-34,16),(-24,30),(-70,-30),None],carry=OPEN)},
                          cast=[28,34,32,28,30,26,HANG], swing=[-96,-104,-78,-64,-84,-74,-90]),
    'Roll@balanced': dict(CLIPS['Roll'], blade=[RAISED,138,146,146,138,RAISED], weapon_yaw=0, roll=0, coil=0,
                          point={**CLIPS['Roll']['point'],**arms([None,(204,96),(208,116),(208,116),(204,92),None],[None,(-40,20),(-26,40),(-26,40),(-40,10),None],carry=OPEN)},
                          cast=[HANG,28,25,25,27,HANG], swing=[-90,-116,-140,-146,-118,-90]),
    'BackStep@balanced': dict(CLIPS['BackStep'], moves=[], blade=[RAISED,120,110,112,124,138,133,RAISED], weapon_yaw=0, roll=0, coil=0,
                              point={**CLIPS['BackStep']['point'],**arms([None,(190,54),(178,44),(180,48),(196,66),(206,82),(202,74),None],[None,(-34,-2),(-14,14),(-14,14),(-38,-6),(-56,-28),(-51,-21),None],carry=OPEN)},
                              cast=[HANG]*8, swing=[-90,-60,-30,-32,-76,-116,-104,-90]),
    # Down off his shoulder into the same guard, the chain drawn tight across him behind it.
    'Block@balanced': dict(CLIPS['Block'], blade=[RAISED,90,42,32], weapon_yaw=0, roll=[0,.35,1,1], coil=0, point=arms([None,(240,42),(320,17),(321,13)],[None,(-42,34),(-32,58),(-34,60)],carry=OPEN),
                           taut=[0,.6,1,1], cast=[HANG]*4, swing=[-90,-108,-82,-90]),
    'Parry@balanced': dict(CLIPS['Parry'], coil=0, taut=1, cast=[HANG]*6, swing=[-90,-104,-58,-64,-100,-90]),
    # The sickle arm is flung wide behind him, and the weight flies on ahead without him.
    'HitRecoil@balanced': dict(CLIPS['HitRecoil'], blade=[RAISED,142,162,172,162,138,RAISED], weapon_yaw=0, roll=0, coil=0,
                               point={**CLIPS['HitRecoil']['point'],**arms([None,(201,94),(196,122),(196,134),(208,130),(204,92),None],[None,(-20,20),(6,36),(-4,30),(-36,0),(-50,-20),None],.88,OPEN)},
                               cast=[HANG,33,36,36,33,HANG,HANG], swing=[-90,-64,-22,-34,-92,-112,-90]),
    # The weight goes on ahead as he is thrown back, and then only hangs from his fist until it lies on the deck.
    **{key+'@balanced':dict(clip, cast=[HANG,HANG,25,20]+clip['cast'][4:] if key!='GetUp' else clip['cast'][:7]+[18,22,25,HANG],
                            swing=[-90,-66,-44,-62]+clip['swing'][4:] if key!='GetUp' else clip['swing'])
       for key,clip in down(FLUNG, WOUND, OPEN, blade=(RAISED,181), weapon_yaw=(0,0), roll=(0,.16), coil=0).items()},
    'Impaled@balanced': hung([(208,50),(244,-10),(262,-72),(265,-86),(265,-86)],[(-52,-22),(-72,-50),(-88,-80),(-89,-82),(-89,-82)],
                             blade=[122,36,-16,-34,-36], weapon_yaw=(0,10), roll=[0,.2,.7,.84,.84], coil=0, cast=[HANG,25,21,20,20], swing=[-86,-80,-94,-90,-90]),
    'Kneel@balanced': dict(CLIPS['Kneel'], blade=[RAISED,84,16,-38,-58,-62,-62], roll=0, coil=0, cast=[HANG,27,27,31,40,45,46], swing=[-90,-80,-66,-48,-34,-29,-28], bow=[0,0,-1,-3,-6,-8,-8],
                           point={**CLIPS['Kneel']['point'],**arms([None,(232,46),(272,8),(306,-18),(314,-30),(314,-32),(314,-32)],[None,(-60,-20),(-76,-30),(-84,-44),(-88,-56),(-90,-60),(-90,-60)],carry=OPEN)}),
})
