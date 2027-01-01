"""How Takashi's sword, Susanoo and domain clips are written: one line for each moment that counts, in the move's own frames (60 a second, as takashi_contract.py counts them),
each saying only what changes. Everything between two lines is filled in here, an exposure for every two frames. (His states and bare hands are written with takashi_keys.py.)

  k(18, src=(SLASH,19), ra=60, rf=20, b=14)     at frame 18 the take is at its frame 19 and his right arm goes there
  src=(take, frame)   between two lines of one take it plays; between two takes it blends. Say nothing and it plays on to the next line that names one
  e=      how he gets to this line from the one before: 's' soft at both ends (the default), 'in' slowly and then all at once, 'out' all at once and then slowly, 'lin' evenly
  hold=True   he stands in the pose of the line before until this one: one drawing, or a breath with breathe
  b y r       blade, weapon_yaw, roll (1: the edge is up)        bd   mm of the blade that are out of the scabbard (bared)
  F B R       stand: front, back, reach         p  1: his feet are planted so. 0: the take has his legs, as in a kick, a spin or a leap
  K           head_yaw: where he looks, for a turn in which he cannot keep his eyes on Kage
  H C L N nod hips and chest toward us, Spine and Neck bowed, head bowed. H or C None: as the take has it
  ra rf la lf upper arm and forearm, right and left, degrees up from forward. None lets the take have the arm
  rt rs rb lt ls lb   thigh, shin and foot, the same
  dn fw       sink: mm his hips go down and forward over feet that stay where they are
 **tip(x, z, b)     where the point of the sword is to be, metres of the game ahead of his hips and over the deck, the blade at b: the arm that goes with it
 **hand(x, z)       the same for his right fist. near=(x, z) is his shoulder, where he does not stand upright
  sm          stream: 1, the cloak is blown out behind him, to 0, it hangs
  st          1: the sword stands in the deck
  w           wind        c carry ('hand' or 'back')     h hands     l left     rr right      air       g ground      tr tl toes, right and left
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin
from characters.takashi_contract import MOVES

T, S, D = 'Takashi/', 'Takashi/Susanoo/', 'Takashi/Domain Expansion Cast/'
GS, SS, AXE, MAGIC = 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield ', 'Pro Melee Axe Pack/standing ', 'Pro Magic Pack/Standing '
IDLE = AXE+'idle'
DRAW, SHEATHE, INWARD, OUTWARD = T+'Withdrawing Sword', T+'Sheathing Sword', T+'Stable Sword Inward Slash', T+'Stable Sword Outward Slash'

ARMS = dict(ra='RightArm',rf='RightForeArm',la='LeftArm',lf='LeftForeArm')
LEGS = dict(rt='RightUpLeg',rs='RightLeg',rb='RightFoot',lt='LeftUpLeg',ls='LeftLeg',lb='LeftFoot')
NAMES = dict(b='blade',y='weapon_yaw',r='roll',bd='bared',H='stance_yaw',C='chest_yaw',w='wind',c='carry',h='hands',l='left',rr='right',air='air',g='ground',nod='nod',K='head_yaw',sm='stream',st='stuck')
WORDS = ('c','h','l','rr','g')


def pose(of):
    """Where every move of a stance begins and ends, in the letters above."""
    feet, p = of['stand'], of['point']
    return dict(b=of.get('blade',205.), y=0, r=0, bd=0, F=feet['front'], B=feet['back'], R=feet['reach'], H=50, C=43, L=of['bend']['Spine'], N=0, nod=0, w=of['wind'],
                ra=p['RightArm'][0], rf=p['RightForeArm'][0], la=p['LeftArm'][0], lf=p['LeftForeArm'][0], **dict.fromkeys(LEGS), dn=0, fw=0, p=1, K=2, sm=1, st=0,
                c='hand' if 'blade' in of else 'back', h=of.get('hands','right'), l=of['left'], rr=of.get('right','fist'), air=0, g='foot', tr=108, tl=10)


def still(stance):
    from characters import takashi
    return pose({'drawn':takashi.DRAWN,'susanoo':takashi.SUSANOO,'domain':takashi.DOMAIN,'one':takashi.SHEATHED}[stance])


SHOULDER, UPPER, FORE, BLADE = (.06,1.38), .33, .30, 2.11           # metres of the game


def hand(x, z, near=SHOULDER, up=False, side='r'):
    """Upper arm and forearm that bring his fist there, the elbow below (up: above) the line."""
    dx, dz = x-near[0], z-near[1]
    d = max(.05,min(UPPER+FORE-.004,hypot(dx,dz)))
    bend = degrees(acos(max(-1,min(1,(UPPER**2+d*d-FORE**2)/(2*UPPER*d)))))
    first = degrees(atan2(dz,dx))+(bend if up else -bend)
    elbow = UPPER*cos(radians(first)), UPPER*sin(radians(first))
    way = d/max(1e-6,hypot(dx,dz))
    return {side+'a':first, side+'f':degrees(atan2(dz*way-elbow[1],dx*way-elbow[0]))}


def tip(x, z, b, near=SHOULDER, up=False):
    return dict(hand(x-BLADE*cos(radians(b+5)),z-BLADE*sin(radians(b+5)),near,up),b=b)


def k(frame, **fields):
    return frame, fields


def home(t, e='s', stance='drawn', **more):
    """The last line of a move: he stands as he stood."""
    return k(t,src=(IDLE,1),e=e,**{**still(stance),**more})


HOME = 16       # frames of a move he takes to be back in his stance
EASE = dict(s=lambda t: t*t*(3-2*t), lin=lambda t: t, out=lambda t: 1-(1-t)**2.2, **{'in':lambda t: t**2.2})


def wide(mm):
    """A foot this far from his hips: beyond 29 mm it gains less and less. His leg is 46, and a foot at 40 would set him down on his skirt."""
    return mm if mm<=29 else 29+(mm-29)*.5


def exposures(move):
    """The frame of the move each exposure begins on, and the strikes. Two exposures to a blow, one to every two frames of the rest."""
    hits, total = [(h[0],h[1]) for h in move['hits']], move['total']
    if not hits:
        n = total//2
        return [i*total/n for i in range(n)], []
    at, strikes, now = [], [], 0
    for a,b in hits:
        n = max(1,round((a-now)/2))
        at += [now+(a-now)*i/n for i in range(n)]
        strikes.append(len(at))
        at += [a,a+(b+1-a)/2]
        now = b+1
    n = max(2,round((total-now)/2))
    return at+[now+(total-now)*i/n for i in range(n)], strikes


def drawn(name, keys, stance='drawn', start=None, move=None, limbs=None, **more):
    """A clip from its lines. start: the stance he comes out of, where it is another one. limbs: {which blow: the limb it lands with}, for those that are not the sword's."""
    move = move or next(table[name.split('@')[0]] for table in MOVES.values() if name.split('@')[0] in table)
    at, strikes = exposures(move)
    now, rows = still(start or stance), []
    for frame,fields in keys:
        fields = dict(fields)
        ease, hold, take = fields.pop('e','s'), fields.pop('hold',False), fields.pop('src',None)
        unknown = set(fields)-set(now)
        assert not unknown, (name,frame,unknown)
        for limb in (*ARMS,*LEGS):          # the shorter way round
            if fields.get(limb) is not None and now[limb] is not None:
                fields[limb] += 360*round((now[limb]-fields[limb])/360)
        now.update(fields)
        rows.append(dict(at=frame,e=ease,hold=hold,src=take,pose=dict(now)))
    # He stays as the move has left him and then goes back at once: a still pose breathes over a third of its drawings, a slow way home costs every one of them.
    if len(rows)>1 and rows[-1]['src']==(IDLE,1) and rows[-1]['at']-rows[-2]['at']>HOME+5:
        rows.insert(-1,dict(rows[-2],at=rows[-1]['at']-HOME,hold=True,src=None))
        if rows[-3]['hold']:
            rows.pop(-3)
    n = len(at)
    nearest = [min(range(n),key=lambda i:abs(at[i]-row['at'])) for row in rows]
    if nearest[-1]<n-1:
        rows.append(dict(rows[-1],at=at[-1],hold=True,src=None))
        nearest.append(n-1)
    assert nearest==sorted(set(nearest)) and nearest[0]==0, (name,'two lines on one exposure',[r['at'] for r in rows],nearest)
    # Which two lines an exposure lies between, and how far along it is. And the clip's own time: it stands still while he does.
    spots, frames = [(0,0,1.)], [0]
    for i in range(1,n):
        j = next(j for j,m in enumerate(nearest) if m>=i)
        a, b = nearest[j-1], nearest[j]
        spots.append((j-1,j,1. if rows[j]['hold'] else EASE[rows[j]['e']]((i-a)/(b-a))))
        frames.append(frames[-1]+(not rows[j]['hold']))
    # The takes: where one take runs from line to line every exposure has its own frame of it, so that the ease is in the body as well.
    named = [(j,row['src']) for j,row in enumerate(rows) if row['src'] and not row['hold']]
    source = {frames[nearest[named[0][0]]]:named[0][1]}
    for (i,(path,f)),(j,(to,g)) in zip(named,named[1:]):
        if path==to and abs(g-f)<=40:
            whole = rows[j]['at']-rows[i]['at']
            for e in range(nearest[i]+1,nearest[j]):
                p, q, t = spots[e]
                u = (rows[p]['at']+(rows[q]['at']-rows[p]['at'])*t-rows[i]['at'])/whole
                source[frames[e]] = path, round(f+(g-f)*min(1,max(0,u)),3)
        source[frames[nearest[j]]] = to, g

    def column(field):
        out = []
        for a,b,t in spots:
            u, v = rows[a]['pose'][field], rows[b]['pose'][field]
            if field in WORDS:
                out.append(v if t>=1 or field=='l' and t>.5 else u)
            elif u is None or v is None:
                out.append(u if v is None else v)
            else:
                out.append(round(u+(v-u)*t,4))
        return out

    def weight(field, most=.95):
        return [round(most*((rows[a]['pose'][field] is not None)*(1-t)+(rows[b]['pose'][field] is not None)*t),3) for a,b,t in spots]
    flat = lambda v: v[0] if all(x==v[0] for x in v) else v
    sword = any(row['pose']['c']=='hand' for row in rows)
    clip = dict(source=[(t,*source[t]) for t in sorted(source)], frames=frames, strikes=strikes or [n-3], cancel=n-3, stance=stance, settle=True, enter=True, breathe=True,
                kind='slash' if move['hits'] else 'none', bend=dict(Spine=flat(column('L')),Neck=flat(column('N'))), point={}, toes=(flat(column('tr')),flat(column('tl'))))
    # His left foot is always the front one: the renderer takes whichever is ahead in the take, and two takes do not agree.
    firm = column('p')
    if any(firm):
        clip['stand'] = dict(front=[wide(v) for v in column('F')],back=[wide(v) for v in column('B')],reach=column('R'),flat=True,splay=(24,70))
        if any(v<1 for v in firm):
            clip['stand']['firm'] = firm
            clip['toes'] = tuple([round(v*w,2) for v,w in zip(column(side),firm)] for side in ('tr','tl'))
        clip['point'].update({bone:(a,flat([float(v) for v in firm])) for bone,a in (('LeftUpLeg',-70),('RightUpLeg',-110),('LeftLeg',-80),('RightLeg',-100))})
    for short,bone in {**ARMS,**LEGS}.items():
        if any(row['pose'][short] is not None for row in rows):
            values, weights = [v or 0 for v in column(short)], weight(short)
            if short in LEGS and bone in clip['point']:         # where the feet are not planted
                weights, values = [max(w,f) for w,f in zip(weights,firm)], [v if w>f else clip['point'][bone][0] for v,w,f in zip(values,weights,firm)]
            clip['point'][bone] = (flat(values),flat(weights))
    for short in NAMES:
        values = column(short)
        if short=='b':
            if sword:
                clip['blade'] = values
        elif short=='c':
            clip['carry'] = values if sword else 'back'
        elif short=='g':
            clip['ground'] = values
        elif any(v is None for v in values):
            assert all(v is None for v in values), (name,short,'is the take\'s in some lines and not in others')
            clip[NAMES[short]] = None
        elif short=='w':
            clip['wind'] = flat([min(1.3,v) for v in values])          # above that the cloak goes over his head
        elif short not in ('r','bd','air','nod','sm','st') or any(v!=(short=='sm') for v in values):
            clip[NAMES[short]] = flat(values)
    if any(column('dn')) or any(column('fw')):
        clip['sink'] = (column('dn'),column('fw'))
    if limbs:
        clip['limbs'] = [next((limb for i,limb in limbs.items() if e-strikes[i] in (0,1)),None) for e in range(n)]
    if (start or stance)!=stance:
        clip['enter'] = False           # the renderer would bring him out of the stance he ends in
    return {**clip, **more}
