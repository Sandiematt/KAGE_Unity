"""Not a fighter: a working example of plates, robe and hair on one character, to copy from.

A great sode and a gorget over a kosode, sash and split robe, with a long ponytail and brow hair that
bends with its locks. Render it with --draft. contract.py doesn't apply to it.
"""
import parts as p
from characters.order_ironclad import CLIPS, PAINT

HAIR = [
    p.piece('hair', [(690,262),(680,215),(700,178),(735,158),(785,156),(822,178),(842,215),(838,262),(812,300),(790,262),(770,232),(730,226)],
            marks=[('hairlit',[(700,196),(740,170),(785,168),(812,186),(780,178),(738,182),(706,212)])], soft=True, hair=True),
    p.piece('hair', [(700,190),(740,196),(722,232),(716,282),(700,240)], hair=True),
    p.piece('hair', [(800,215),(838,215),(842,300),(822,352),(812,296)], hair=True),
]
FACE = [p.piece('black', [(683,256),(689,268),(694,271),(688,284),(683,293),(698,297),(703,310),(717,328),(727,334),
                          (753,330),(800,318),(822,262),(800,215),(700,225)], rims=[(0,8,3,'dark')])]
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
    weapon=dict(parts=p.CLEAVER, hilt=(114,0), tip=(330,0)),
    portrait=(.06,-.002,.004),
    front=.56,
    paint={**PAINT, 'plum':(72,34,66), 'plumdark':(46,22,44), 'plumlit':(104,54,94), 'hair':(24,20,30), 'hairlit':(58,50,72),},
    px=.1055,
    skull=(-1,-3.5),
    shoulder=(-5,2),
    head=[HAIR[2:], FACE, HAIR[:2], p.GLOWING_EYE],
    locks=[((722,215),(716,284),14),((824,260),(822,352),16)],
    throat=p.GORGET,
    sode=p.GREAT_SODE,
    limbs=dict(thigh=p.HAKAMA_LEG, shin=p.SUNEATE, boot=p.ARMOURED_BOOT),
    soft=dict(torso=True, sleeves=True, sash=True, robe=dict(length=28), dye=PLUM),
    tails=[
        dict(name='Ponytail', root='Head', frame='Head', at=(6,9), links=12, step=3.3, phase=0, droop=.5, sag=1.7, curl=-1.1,
             wave=.3, lift=.9, force=(.12,.1), stiff=.22, drag=.78, layer='tail',
             widths=[1.0,1.7,2.2,2.5,2.6,2.6,2.5,2.4,2.2,1.9,1.4,.8,.03], paint=('hairlit','hair'), dye=dict(deep='seam')),
    ],
)
