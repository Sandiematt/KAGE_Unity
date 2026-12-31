"""How Moro's blows are written (moro_line.py, moro_circuit.py): a take for his feet and hips, and for each exposure a letter for how his body stands, the angles of both arms, and where his lines are.

  move(take, frames, body, great, small, lash, ...)

  body    a letter for each exposure: BODY says how wide and how low he stands, how far he bows, and how far hips and chest are turned to us
  great   (upper arm, forearm) of the great arm, degrees up from ahead: 90 is up, 180 behind him. None: as in the stance. small: the same for the small one
  A field given as None is left to the take: stand for a kick, whose feet are its own.
  lash    a line as moro_parts.py reads it, ahead and up in metres of the street. None: as in the stance. to() makes one from a hand to a copper
"""
from characters.moro import ASLEEP, OVER, REARED, SLACK

MAGIC, AXE, GREAT = 'Pro Magic Pack/Standing ', 'Pro Melee Axe Pack/standing ', 'Great Sword Pack/great sword '
#           front back reach  Spine Spine1  hips chest
BODY = dict(I=(21,22,.955,4,6,50,43), J=(31,27,.945,10,6,54,72),       # his two stances
            C=(22,26,.925,-2,0,50,56), D=(31,29,.935,10,8,38,26),      # wound up on the back foot, and behind a blow
            V=(29,27,.955,2,3,42,34), S=(31,30,.92,14,12,40,28),       # the same upright, and sunk over the front leg
            T=(22,24,.985,-9,-7,46,50), L=(25,27,.875,4,6,50,52),      # at his full height, and down on the back leg
            P=(28,28,.93,2,4,48,46))                                   # planted
FLAT = -42.8                                                             # how his foot points when the clog stands level
REST = dict(line=((-82,-50),(-46,44)), circuit=((-34,-66),(74,98)))    # his arms in each stance
HANG = dict(hand=[(.03,-.25),(.04,-.52)])                              # the end of the sleeping line, out of whatever place the small hand is in
LIMP = dict(hand=[(.18,-.30),(.60,-.60),(1.10,-.62)])                  # a line nobody holds up
STING = dict(hand=[(round(a-.51,2),round(b-2.48,2)) for a,b in OVER])  # the second line over him, wherever that hand is


def to(hand, copper, bow=0.):
    """A line from about where a hand is to a copper. bow: how far its middle stands over the straight way, metres (below it by a minus)."""
    (x,y), (a,b) = hand, copper
    long = max(.01,((a-x)**2+(b-y)**2)**.5)
    nx, ny = -(b-y)/long, (a-x)/long
    if ny<0:
        nx, ny = -nx, -ny
    at = lambda t,k: (round(x+(a-x)*t+nx*bow*k,3),round(max(.05,y+(b-y)*t+ny*bow*k),3))
    return [at(.33,.85),at(.66,.9),(a,b)]


def unwound(angles):
    """The same angles, each written the shorter way round from the one before. An arm that goes from behind him to over his head goes there over his back, and not once round under him."""
    out = [angles[0]]
    for a in angles[1:]:
        out.append(a+360*round((out[-1]-a)/360))
    return out


def stamp(ups, downs, side='Left'):
    """Legs of his own for a clip whose feet are not planted: thigh and shin of one leg for every exposure, degrees up from ahead, and the other under him."""
    other = 'Right' if side=='Left' else 'Left'
    return {side+'UpLeg':(ups,.96), side+'Leg':(downs,.96), side+'Foot':(FLAT,1.), other+'UpLeg':(-108,.96), other+'Leg':(-124,.96), other+'Foot':(FLAT,1.)}


def move(take, frames, body, great, small, lash, off=None, stance=None, kind='slash', strikes=(), cancel=None, lit=None, **more):
    n = len(frames)
    second = stance=='circuit'
    rest, home = REST['circuit' if second else 'line'], (REARED if second else SLACK)
    assert len(body)==len(great)==len(small)==n, (take,n,len(body),len(great),len(small))
    rows = [BODY[k] for k in body]
    column = lambda i: [r[i] for r in rows]
    arms = {}
    for side,keys,own in (('Right',great,rest[0]),('Left',small,rest[1])):
        keys = [k or own for k in keys]
        for i,bone in enumerate(('Arm','ForeArm')):
            arms[side+bone] = (unwound([k[i] for k in keys]),.94)
    lines = lambda each,own: [own if e is None else e for e in (each if isinstance(each,list) else [each]*n)]
    clip = dict(source=take, frames=list(frames), kind=kind, strikes=list(strikes), cancel=cancel or n-1, stand=dict(front=column(0),back=column(1),reach=column(2),flat=True),
                bend=dict(Spine=column(3),Spine1=column(4)), stance_yaw=column(5), chest_yaw=column(6), point=arms, lash=lines(lash,home), off_lash=lines(off,STING if second else HANG))
    if second:
        clip['stance'] = stance
    if lit is not None:
        clip['lit'] = lit
    elif not second and strikes:
        # The lantern says it before the blow does.
        first, last = strikes[0], strikes[-1]
        clip['lit'] = [.15 if k==0 or k==n-1 else min(1,.4+.6*k/max(1,first)) if k<first else 1 if k<=last+1 else .5 for k in range(n)]
    legs = more.pop('legs',None)
    if legs:
        clip['point'] = {**arms,**legs}
    clip.update(more)
    return {name:value for name,value in clip.items() if value is not None}
