"""Not a fighter: a working example of plates, robe and hair on one character, to copy from.

A great sode and a gorget over a kosode, sash and split robe, with a long ponytail and brow hair that
bends with its locks. Render it with --draft. contract.py doesn't apply to it.
"""
from characters.order_ironclad import CLIPS, PAINT

# Paint names of cloth.py on the left, this character's on the right.
PLUM = dict(gi='plum', gidark='plumdark', gilight='plumlit', trim='crimson', rim='crimson', rimdark='wine', hakdark='plumdark')

CHARACTER = dict(
    id='MixSample',
    size=1.07,
    rate=None,
    out='mix-render',
    dest='',
    manifest='',
    clips={k:CLIPS[k] for k in ('Idle','Walk','cleaver.charge')},
    dress=('wardrobe','ArmorCostume'),
    weapon=dict(model='cleaver', hilt=(12,0), tip=(34.8,0)),
    portrait=(.06,-.002,.004),
    front=.56,
    paint={**PAINT, 'plum':(72,34,66), 'plumdark':(46,22,44), 'plumlit':(104,54,94), 'hair':(24,20,30), 'hairlit':(58,50,72),},
    head=dict(hair=True,offset=(0,-1,-3.5)),
    locks=[((-5,-6,12),(-5,-7,5),1.5),((6,0,13),(7,1,1),1.9)],
    throat=True,
    sode=dict(radius=7.4, length=12, rows=3, lace=5),
    limbs=dict(boot='boot', thigh=6.1, shin=5),
    soft=dict(torso=True, sleeves=True, sash=True, robe=dict(length=28), dye=PLUM),
    tails=[
        dict(name='Ponytail', root='Head', frame='Head', at=(6,9), links=12, step=3.3, phase=0, droop=.5, sag=1.7, curl=-1.1,
             wave=.3, lift=.9, force=(.12,.1), stiff=.22, drag=.78, layer='tail',
             widths=[1.0,1.7,2.2,2.5,2.6,2.6,2.5,2.4,2.2,1.9,1.4,.8,.03], paint=('hairlit','hair'), dye=dict(deep='seam')),
    ],
)
