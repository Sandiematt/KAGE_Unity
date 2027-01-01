"""How Takashi's states and his bare-handed blows are written: one line an exposure, each saying only what changes from the one before (after soma_keys.py).

  k(5, src=(JAB,12), ra=-20, rf=10)     at time 5 (30 a second) the take is at its frame 12, and his right arm is aimed. The same time once more holds the pose
  src       (take, source frame)
  H C       how far his hips and his chest are turned to us, degrees. None leaves them to the take
  L N       degrees his trunk and his neck are bowed            nod  his head
  ra rf la lf   upper arm and forearm, right and left, degrees up from forward. aw: how firmly, 0 leaves them to the take
  ru rl rt lu ll lt   thigh, shin and foot, right and left. rw, lw: how firmly
  g         'foot', 'body', or mm between the deck and his lowest point
  down ahead    sink: mm his hips go down and forward over feet that stay where they are
  b y       blade and weapon_yaw           w wind       h l r  hands, left, right       stream  how far the cloak is blown out behind him
"""
NAMES = dict(b='blade', y='weapon_yaw', H='stance_yaw', C='chest_yaw', w='wind', c='carry', h='hands', l='left', r='right', g='ground')
BEND = dict(L='Spine', N='Neck')
POINT = dict(ra=('RightArm','aw'), rf=('RightForeArm','aw'), la=('LeftArm','aw'), lf=('LeftForeArm','aw'), ru=('RightUpLeg','rw'), rl=('RightLeg','rw'), rt=('RightFoot','rw'),
             lu=('LeftUpLeg','lw'), ll=('LeftLeg','lw'), lt=('LeftFoot','lw'))
# How he stands between his moves, as far as a blow's first and last exposure need it: the rest is his Idle's (enter, settle).
STILL = dict(ra=-118, rf=-58, la=-80, lf=-46, aw=0., ru=0, rl=0, rt=0, rw=0., lu=0, ll=0, lt=0, lw=0., L=0, N=0, w=.35, r='fist', l='fist', g='foot')


def k(t, **fields):
    return t, fields


def drawn(keys, start=STILL, **more):
    """The fields of a clip from its lines."""
    now, rows, source = dict(start), [], []
    for t,fields in keys:
        fields = dict(fields)
        take = fields.pop('src',None)
        if take:
            source.append((t,*take))
        now.update(fields)
        rows.append((t,dict(now)))
    column = lambda name: [row.get(name,start.get(name,0)) for _,row in rows]
    out = dict(source=source, frames=[t for t,_ in rows])
    bend = {bone:column(name) for name,bone in BEND.items() if any(column(name))}
    if bend:
        out['bend'] = bend
    point = {bone:(column(name),column(weight)) for name,(bone,weight) in POINT.items() if any(column(weight))}
    if point:
        out['point'] = point
    if any(column('down')) or any(column('ahead')):
        out['sink'] = column('down'), column('ahead')
    known = {*BEND,*POINT,'aw','rw','lw','down','ahead'}
    for name in dict.fromkeys(name for _,row in rows for name in row if name not in known):
        values = column(name) if name in start else [row.get(name,next(r[name] for _,r in rows if name in r)) for _,row in rows]
        out[NAMES.get(name,name)] = values if name in ('b','g') or any(v!=values[0] for v in values) else values[0]
    return {**out, **more}


def even(total, keys, each=4, start=STILL, **more):
    """A move without a blow of its own: the game spreads its exposures evenly over its frames. So its lines are written by frame of the move, k(22, ...), and an exposure is made of them
    for every so many frames. What lies between two lines is eased from the one to the other."""
    now, rows, source, was = dict(start), [], [], None
    for f,fields in keys:
        fields = dict(fields)
        take = fields.pop('src',None)
        if take:
            source.append((f/2,*take))
        now.update(fields)
        rows.append((f,dict(now)))
    lines = []
    for f in range(0,total,each):       # each is even: the renderer counts in whole thirtieths
        (a,u),(b,v) = next(((p,q) for p,q in zip(rows,rows[1:]) if f<=q[0]),(rows[-1],rows[-1]))
        t = 0. if b==a else min(1.,(f-a)/(b-a))
        t = t*t*(3-2*t)
        at = {}
        for name in dict.fromkeys((*u,*v)):
            p, q = u.get(name,start.get(name,0)), v.get(name,start.get(name,0))
            at[name] = p+(q-p)*t if isinstance(p,(int,float)) and isinstance(q,(int,float)) else (q if t>=.5 else p)
        lines.append((f//2,at))
    clip = drawn(lines,start,**more)
    return {**clip,'source':source}
