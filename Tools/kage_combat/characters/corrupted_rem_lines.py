"""How Corrupted Rem's attacks are written: one line for each moment that counts, in the move's own frames (60 a second, as corrupted_rem_contract.py counts them), each saying only
what changes. Everything between two lines is filled in here, an exposure for every two frames. After takashi_lines.py, for a leaner man with a shorter sword.

  k(18, src=(SLASH,19), ra=60, rf=20, b=14)     at frame 18 the take is at its frame 19 and his right arm goes there
  src=(take, frame)   between two lines of one take it plays; between two takes it blends. Say nothing and it plays on to the next line that names one
  e=      how he gets to this line from the one before: 's' soft at both ends (the default), 'in' slowly and then all at once, 'out' all at once and then slowly, 'lin' evenly
  hold=True   he stands in the pose of the line before until this one: one drawing, which breathes
  cut=True    nothing is drawn between the line before and this one: he was gone (a blink), and the exposure before it is the last of the old place
  tip=(x, z, b)   where the long point is to be, metres of the game ahead of his hips and over the deck, the blade at b degrees: the arm that goes with it
  fist=(x, z)     the same for his right fist      palm=(x, z)   for his left hand      claw=(x, z)   his left arm straight at a place his hand does not reach: there the claw lands
  sh=(x, z)       where his shoulders are on this line, where the sum below does not find them      ln   the degrees the take bows him by itself, where LEANS does not know
  b y r       blade, weapon_yaw, roll (1: the edge is up). Written as the blow goes through the room; drawn, the sword never points at us or shows its edge: see broad()
  F B R       stand: front, back, reach         p  1: his feet are planted so. 0: the take has his legs, as in a kick, a spin or a leap
  K           head_yaw: where he looks. 2 is at Kage, 180 behind him: his head is a painted profile, so nothing between. A turn of more than 60 is made in one exposure
  H C L N nod hips and chest toward us, Spine and Neck bowed, head bowed. H, C or nod None: as the take has it
  ra rf la lf upper arm and forearm, right and left, degrees up from forward. None lets the take have the arm
  rt rs rb lt ls lb   thigh, shin and foot, the same
  dn fw       sink: mm his hips go down and forward over feet that stay where they are
  up          mm from the deck to the lowest of him: he hangs there (phase III). 0 is the deck
  g           'foot', or 'body' for a leap, a fall and a knee        air  1: he is off the deck, which does not tip up his sword
  w           wind, -1.3 to 1.3: how his coat, hair and headband are blown back        h hands ('right', 'both')     hd  mm along the sword from his right hand to his left: 3.9 by the guard, as he stands; -6 at the end of the grip, for whatever goes over his head, or it does not reach; beyond the guard, 10, it holds the back of the blade     l r  his hands: 'fist', 'loose', 'open', 'claw', 'point'
"""
from math import acos, atan2, cos, degrees, hypot, radians, sin
from characters.corrupted_rem_contract import MOVES

T, S, D = 'Takashi/', 'Takashi/Susanoo/', 'Takashi/Domain Expansion Cast/'
GS, SS, AXE, MAGIC = 'Great Sword Pack/great sword ', 'Pro Sword and Shield Pack/sword and shield ', 'Pro Melee Axe Pack/standing ', 'Pro Magic Pack/Standing '
SPELL = 'akari:Standing '
IDLE = GS+'idle'

ARMS = dict(ra='RightArm',rf='RightForeArm',la='LeftArm',lf='LeftForeArm')
LEGS = dict(rt='RightUpLeg',rs='RightLeg',rb='RightFoot',lt='LeftUpLeg',ls='LeftLeg',lb='LeftFoot')
NAMES = dict(b='blade',y='weapon_yaw',r='roll',H='stance_yaw',C='chest_yaw',w='wind',h='hands',l='left',rr='right',nod='nod',K='head_yaw',air='air',hd='hold')
WORDS = ('h','l','rr','g')

UPPER, FORE, POINT = .252, .298, (1.05,2.2)    # metres of the game, as his costume draws them: to his elbow, on to the middle of his fist; from there to the long point, which lies 2.2 degrees over the blade's line
THIGH, SHIN, ANKLE, TRUNK, WIDE = 21.7, 16.6, 5.7, .427, .15
METRE = 49.24
# Degrees each take bows his back by itself in its blow, for the sum of where his shoulders are. ln=... on a line says otherwise.
LEANS = {SS+'slash (2)':9, SS+'slash':13, 'Agile/Thrust Slash':-8, AXE+'melee attack backhand':-15, GS+'slash (4)':-20, 'Agile/Stabbing':-28, GS+'casting':20, GS+'slash (5)':32, T+'Great Sword High Spin Attack':8,
         AXE+'melee attack horizontal':-12, T+'Withdrawing Sword':-14, T+'Stable Sword Inward Slash':6, T+'Stable Sword Outward Slash':10, SS+'slash (3)':4, GS+'jump attack':16, GS+'slash (2)':13, S+'Mutant Jump Attack':30,
         AXE+'melee combo attack ver. 2':0, D+'Floating':1}


def broad(yaw, most=38):
    """A sword that swings through the room is drawn long and broad all the way: it stays so near the picture, and what lies between passes between two drawings."""
    side = 180*round(yaw/180)
    return side+max(-most,min(most,yaw-side))


def known(stance):
    from characters import corrupted_rem
    return 'Idle@'+stance in corrupted_rem.CLIPS


def stance_of(stance):
    """Where every move of a phase begins and ends, in the letters above: out of his Idle, whoever draws that."""
    from characters import corrupted_rem
    idle = corrupted_rem.CLIPS['Idle@'+stance if stance and known(stance) else 'Idle']
    first = lambda v: v[0] if isinstance(v,list) else v
    stand, aim = idle.get('stand') or {}, {k:tuple(first(x) for x in v) for k,v in (idle.get('point') or {}).items()}
    arm = lambda bone: aim[bone][0] if bone in aim and aim[bone][1] else None
    ground = first(idle.get('ground','foot'))
    found = dict(b=first(idle.get('blade',0)), y=first(idle.get('weapon_yaw',0)) or 0, r=0, F=first(stand.get('front',15)), B=first(stand.get('back',15)), R=first(stand.get('reach',.985)), p=int(bool(stand)),
                H=first(idle.get('stance_yaw',50)), C=first(idle.get('chest_yaw',43)), L=first((idle.get('bend') or {}).get('Spine',0)), N=0, nod=first(idle.get('nod',0)) or 0, K=2, air=0, hd=first(idle.get('hold',corrupted_rem.AHEAD)), w=first(idle.get('wind',.3)),
                **{k:arm(v) for k,v in ARMS.items()}, **{k:None if stand else arm(v) for k,v in LEGS.items()}, dn=0, fw=0, up=ground if isinstance(ground,(int,float)) else 0,
                g='foot' if ground=='foot' or isinstance(ground,(int,float)) else ground, h=first(idle.get('hands','both')), l=first(idle.get('left','fist')), rr='fist')
    if stance=='hollow' and not known(stance):          # as long as nobody has drawn how he hangs there
        found.update(p=0, up=5, h='right', l='claw', b=-64, ra=-76, rf=-58, la=-104, lf=-84)
    return found


def shoulders(pose, side, own=9):
    """About where his shoulder is, metres ahead of his hips and over the deck. own: what the take bows him by, over L."""
    reach = (THIGH+SHIN)*firmer(pose['B'],pose['R'])
    high = (ANKLE+min((reach**2-min(reach,pose[f])**2)**.5 for f in ('F','B')))/METRE if pose['p'] else .9
    high += (pose['up']-pose['dn'])/METRE
    lean, turn = radians(pose['L']+own), radians(pose['C'] or 0)
    return TRUNK*sin(lean)-WIDE*sin(turn)*(1 if side=='r' else -1), high+TRUNK*cos(lean)


def firmer(back, reach):
    """How straight his legs have to be at least, that the knee of the back one stays over the deck."""
    while reach<.985:
        whole = (THIGH+SHIN)*reach
        high = max(0,whole**2-back**2)**.5
        along = (SHIN**2+whole**2-THIGH**2)/(2*whole)
        if ANKLE+along*high/whole-max(0,SHIN**2-along**2)**.5*back/whole>=7.2:
            break
        reach += .004
    return round(reach,4)


def hand(x, z, near, side='r', up=False):
    """Upper arm and forearm that bring a hand there, the elbow below (up: above) the line."""
    dx, dz = x-near[0], z-near[1]
    d = max(.07,min(UPPER+FORE-.003,hypot(dx,dz)))
    bend = degrees(acos(max(-1,min(1,(UPPER**2+d*d-FORE**2)/(2*UPPER*d)))))
    first = degrees(atan2(dz,dx))+(bend if up else -bend)
    elbow = UPPER*cos(radians(first)), UPPER*sin(radians(first))
    way = d/max(1e-6,hypot(dx,dz))
    return {side+'a':first, side+'f':degrees(atan2(dz*way-elbow[1],dx*way-elbow[0]))}


def k(frame, **fields):
    return frame, fields


def home(t, e='s', **more):
    """The last line of a move: he stands as he stood. round: whole turns he has made on the way, 1 for once round, with H, C and K 360 higher."""
    return k(t,e=e,home=True,**more)


def breaths(since, stay, take):
    """Instead of one held picture after his last blow: his chest heaves, his arms sink with it, and his clothes come to rest, since the clip's own time runs on."""
    n, rows = max(1,round((stay['at']-since)/13)), []
    for i in range(1,n+1):
        pose, full = dict(stay['pose']), i%2
        pose['w'] = pose['w']*.3+.12
        if full:
            pose['L'] -= 5
            pose.update({limb:pose[limb]+by for limb,by in (('ra',-2.5),('rf',-4.5),('la',-2.5),('lf',-5)) if pose[limb] is not None})
            if pose['nod'] is not None:
                pose['nod'] -= 5
        rows.append(dict(at=since+(stay['at']-since)*i/n,e='s',hold=False,src=(take[0],round(take[1]+.8*full,3)),cut=False,pose=pose))
    return rows


HOME = 16       # frames of a move he takes to be back in his stance
EASE = dict(s=lambda t: t*t*(3-2*t), lin=lambda t: t, out=lambda t: 1-(1-t)**2.2, **{'in':lambda t: t**2.2})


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


def drawn(name, keys, stance=None, start='', move=None, limbs=None, **more):
    """A clip from its lines. stance: None, 'siphon' or 'hollow'. start: the stance he comes out of, where it is another one. limbs: {which blow: the limb it lands with}, for
    those that are not the sword's."""
    move = move or next(table[name] for table in MOVES.values() if name in table)
    at, strikes = exposures(move)
    stay = stance_of(stance)
    now, rows, last = dict(stay) if start=='' else stance_of(start), [], None
    from characters import corrupted_rem
    idle = corrupted_rem.CLIPS['Idle@'+stance if stance and known(stance) else 'Idle']
    of = (idle['source'],idle['frames'][0]) if isinstance(idle['source'],str) else tuple(idle['source'][0][1:])
    for frame,fields in keys:
        fields = dict(fields)
        ease, hold, take, cut = fields.pop('e','s'), fields.pop('hold',False), fields.pop('src',None), fields.pop('cut',False)
        ends, whole = fields.pop('home',False), 360*fields.pop('round',0)
        if ends:
            take = of
            fields = {**stay,**{a:stay[a]+whole for a in ('H','C','K') if whole and stay[a] is not None},**fields}
        last = take[0] if take else last
        own = fields.pop('ln',LEANS.get(last,9))
        aims = {a:fields.pop(a) for a in ('tip','fist','palm','claw','sh') if a in fields}
        unknown = set(fields)-set(now)
        assert not unknown, (name,frame,unknown)
        if fields.get('h')=='both':          # a hand on the grip is a fist
            fields.setdefault('l','fist')
        pose = {**now,**fields}
        for a,to in aims.items():
            if a=='sh':
                continue
            side = 'r' if a in ('tip','fist') else 'l'
            near = aims.get('sh') or shoulders(pose,side,own)
            if a=='tip':
                way = radians(to[2]+POINT[1])
                fields['b'] = to[2]
                fields.update(hand(to[0]-POINT[0]*cos(way),to[1]-POINT[0]*sin(way),near))
            elif a=='claw':
                fields['la'] = fields['lf'] = degrees(atan2(to[1]-near[1],to[0]-near[0]))
            else:
                fields.update(hand(*to,near,side))
        pose.update(fields)
        if pose['h']=='both' and not {'la','lf'}&set(fields) and None not in (pose['ra'],pose['rf']):        # his left hand goes where the grip is
            x, z = aims.get('sh') or shoulders(pose,'r',own)
            x, z = (o+UPPER*f(radians(pose['ra']))+FORE*f(radians(pose['rf']))+pose['hd']/METRE*f(radians(pose['b']))*(-1 if f is cos and abs(pose['y'])>90 else 1) for o,f in ((x,cos),(z,sin)))
            fields.update(hand(x,z,aims.get('sh') or shoulders(pose,'l',own),'l'))
        for limb in (*ARMS,*LEGS):          # the shorter way round
            if fields.get(limb) is not None and now[limb] is not None:
                fields[limb] += 360*round((now[limb]-fields[limb])/360)
        if 'b' in fields and not cut and abs(fields['b']-now['b'])>250:       # and the sword never goes right round on its way
            fields['b'] += 360*round((now['b']-fields['b'])/360)
        now.update(fields)
        rows.append(dict(at=frame,e=ease,hold=hold,src=take,cut=cut,pose=dict(now)))
    # He stays as the move has left him and then goes back at once: a still pose breathes over a third of its drawings, a slow way home costs every one of them.
    if len(rows)>1 and ends and rows[-1]['at']-rows[-2]['at']>HOME+5:
        rows.insert(-1,dict(rows[-2],at=rows[-1]['at']-HOME,hold=True,src=None,cut=False))
        if rows[-3]['hold']:
            rows.pop(-3)
    if len(rows)>2 and ends and rows[-2]['hold']:
        rows[-2:-1] = breaths(rows[-3]['at'],rows[-2],next(row['src'] for row in reversed(rows[:-1]) if row['src']))
    n = len(at)
    nearest = [min(range(n),key=lambda i:abs(at[i]-row['at'])) for row in rows]
    if nearest[-1]<n-1:
        rows.append(dict(rows[-1],at=at[-1],hold=True,src=None,cut=False))
        nearest.append(n-1)
    assert nearest==sorted(set(nearest)) and nearest[0]==0, (name,'two lines on one exposure',[r['at'] for r in rows],nearest)
    # Which two lines an exposure lies between, and how far along it is. And the clip's own time: it stands still while he does.
    spots, frames = [(0,0,1.)], [0]
    for i in range(1,n):
        j = next(j for j,m in enumerate(nearest) if m>=i)
        a, b = nearest[j-1], nearest[j]
        spots.append((j-1,j,1. if rows[j]['hold'] else float(i==b) if rows[j]['cut'] else EASE[rows[j]['e']]((i-a)/(b-a))))
        frames.append(frames[-1]+(not rows[j]['hold'] and not (rows[j]['cut'] and i<b)))
    # The takes: where one take runs from line to line every exposure has its own frame of it, so that the ease is in the body as well.
    named = [(j,row['src']) for j,row in enumerate(rows) if row['src'] and not row['hold']]
    source = {frames[nearest[named[0][0]]]:named[0][1]}
    for (i,(path,f)),(j,(to,g)) in zip(named,named[1:]):
        if path==to and abs(g-f)<=40 and not rows[j]['cut']:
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
                out.append(v if t>=1 or field in ('l','rr') and t>.5 else u)
            elif u is None or v is None:
                out.append(u if v is None else v)
            elif field=='K' and abs(v-u)>60:         # he looks at Kage as long as he can, and then his head is round: always a profile
                out.append(v if t>.5 else u)
            else:
                out.append(round(u+(v-u)*t,4))
        return out

    def weight(field, most=.95):
        return [round(most*((rows[a]['pose'][field] is not None)*(1-t)+(rows[b]['pose'][field] is not None)*t),3) for a,b,t in spots]
    flat = lambda v: v[0] if all(x==v[0] for x in v) else v
    clip = dict(source=[(t,*source[t]) for t in sorted(source)], frames=frames, strikes=strikes or [n-3], cancel=n-3, settle=True, enter=True, breathe=True,
                kind='slash' if move['hits'] else 'none', bend=dict(Spine=flat(column('L')),Neck=flat(column('N'))), point={})
    if stance and known(stance):
        clip['stance'] = stance
    # His left foot is always the front one: the renderer takes whichever is ahead in the take, and two takes do not agree.
    firm = column('p')
    if any(firm):
        clip['stand'] = dict(splay=(idle.get('stand') or {}).get('splay',(16,42)),front=column('F'),back=column('B'),reach=[firmer(b,r) for b,r in zip(column('B'),column('R'))],flat=True)
        clip['toes'] = tuple(flat([round(way*v,2) for v in firm]) for way in idle.get('toes',(34,8)))
        if any(v<1 for v in firm):
            clip['stand']['firm'] = firm
        clip['point'].update({bone:(a,flat([float(v) for v in firm])) for bone,a in (('LeftUpLeg',-70),('RightUpLeg',-110),('LeftLeg',-80),('RightLeg',-100))})
    for short,bone in {**ARMS,**LEGS}.items():
        if any(row['pose'][short] is not None for row in rows):
            values, weights = [v or 0 for v in column(short)], weight(short)
            if short in LEGS and bone in clip['point']:         # where the feet are not planted
                weights, values = [max(w,f) for w,f in zip(weights,firm)], [v if w>f else clip['point'][bone][0] for v,w,f in zip(values,weights,firm)]
            clip['point'][bone] = (flat(values),flat(weights))
    for short,field in NAMES.items():
        values = column(short)
        if short in ('y','r'):
            values = [broad(v or 0) if short=='y' else round(v or 0) for v in values]
        if short=='b':
            clip['blade'] = values
        elif any(v is None for v in values):
            assert all(v is None for v in values), (name,short,'is the take\'s in some lines and not in others')
            clip[field] = None
        elif short=='hd':
            if any(v!=corrupted_rem.AHEAD for v in values):
                clip['hold'] = values
        elif short not in ('r','nod','air') or any(values):
            clip[field] = flat(values)
    clip['ground'] = [u if u else g for u,g in zip(column('up'),column('g'))]
    if any(column('dn')) or any(column('fw')):
        clip['sink'] = (column('dn'),column('fw'))
    if limbs:
        clip['limbs'] = [next((limb for i,limb in limbs.items() if e-strikes[i] in (0,1)),None) for e in range(n)]
    if start not in ('',stance):
        clip['enter'] = False           # the renderer would bring him out of the stance he ends in
    return {**clip, **more}
