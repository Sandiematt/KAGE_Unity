"""How most of Soma's clips are written: one line an exposure, each saying only what changes from the one before.

  k(5, src=(DRAW1,9), ra=96, rf=146)     at time 5 (30 a second) the take is at its frame 9 and his right arm goes there. The same time once more holds the pose
  b o y oy s    blade, off_blade, weapon_yaw, off_yaw, spin          F B R    stand: front, back, reach          H C L N nod    hips, chest, Spine, Neck, head, degrees
  ra rf la lf   upper arm and forearm, right and left                w wind   c oc carry, off_carry   h l r hands, left, right   air tied saya saya_aim
"""
from characters.soma import DRAW1, DRAW2, SAYA

NAMES = dict(b='blade', o='off_blade', y='weapon_yaw', oy='off_yaw', s='spin', H='stance_yaw', C='chest_yaw', w='wind', c='carry', oc='off_carry', h='hands', l='left', r='right')
# Where every move of each phase begins and ends.
STILL = dict(b=SAYA, F=3.5, B=3.5, R=.997, H=50, C=43, L=-8, N=-1, ra=-97, rf=-90, la=-86, lf=-72, w=.05, c='back', h='right', l='loose', r='loose')
OPEN = dict(b=140, o=12, F=28, B=25, R=.93, H=36, C=22, L=4, N=0, ra=122, rf=100, la=-34, lf=2, w=.5, h='right', l='loose', r='loose')


def k(t, **fields):
    return t, fields


def drawn(keys, start, **more):
    """The fields of a clip from its lines."""
    now, rows, source = dict(start), [], []
    for t,fields in keys:
        fields = dict(fields)
        take = fields.pop('src',None)
        if take:
            source.append((t,*take))
        now.update(fields)
        rows.append((t,dict(now)))
    column = lambda name: [row[name] for _,row in rows]
    out = dict(source=source, frames=[t for t,_ in rows], head_yaw=2, stand=dict(front=column('F'),back=column('B'),reach=column('R'),flat=True), bend=dict(Spine=column('L'),Neck=column('N')),
               point=dict(RightArm=(column('ra'),.95),RightForeArm=(column('rf'),.95),LeftArm=(column('la'),.95),LeftForeArm=(column('lf'),.95)))
    for name in dict.fromkeys(name for _,row in rows for name in row):
        if name in ('F','B','R','L','N','ra','rf','la','lf'):
            continue
        values = [row.get(name,rows[0][1].get(name,0)) for _,row in rows]          # a turn nobody has spoken of yet is none
        out[NAMES.get(name,name)] = values if name in ('b','o') or any(v!=values[0] for v in values) else values[0]
    out.setdefault('off_yaw',0)         # or the short sword would turn with the long one
    return {**out, **more}


# The draw up to the edge, and the way home. FOOT: how far his feet are open while the hand waits on the grip.
def draw(foot=22, back=21, reach=.955, **pose):
    """Four lines: the hand goes up, it closes, the foot is out, and it waits there."""
    at = {**dict(F=foot,B=back,R=reach,H=44,C=50,L=-4,la=-48,lf=-8,w=.15),**pose}
    return [k(0,src=(DRAW1,1)), k(5,src=(DRAW1,9),ra=96,rf=146,C=46,L=-6,r='grip'), k(9,src=(DRAW1,14),**{**at,'F':at['F']*.55,'B':at['B']*.55,'R':.985}), k(13,src=(DRAW1,16),**at), k(13)]


def home(t):
    """Three lines from time t: up over his head, home over his shoulder, and one line again."""
    return [k(t,src=(DRAW2,2),b=120,y=0,F=14,B=13,R=.97,H=42,C=36,L=-2,N=0,ra=96,rf=130,la=-60,lf=-30,w=.1,l='loose',h='right'),
            k(t+12,src=(DRAW1,14),b=SAYA,c='back',F=6,B=6,R=.99,H=48,C=42,L=-5,ra=112,rf=152,la=-80,lf=-50,w=.05), k(t+24,src=(DRAW1,1),**{n:v for n,v in STILL.items() if n not in ('c','b')})]
