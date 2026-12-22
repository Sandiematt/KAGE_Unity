"""Not a fighter: a giant with his weapon on his back while he punches, and in both hands while he swings it.

Copy from it for a slung weapon, bare fists, a wide canvas and a sub-boss's kneel. Render it with --draft.
"""
from characters.order_ironclad import PAINT

GREAT = 'Great Sword Pack/great sword '

CHARACTER = dict(
    id='SlungSample',
    size=1.07*1.35,
    canvas=1.25,        # the raised cleaver leaves the ordinary cell
    out='slung-render',
    sub_boss=True,
    clips={
        # Without blade a clip carries the weapon where sling puts it.
        'Idle': dict(source='Pro Melee Axe Pack/unarmed idle', frames=[1,9,17,25,33,41,49,57], loop=True, fps=12, cancel=0,
                     stand=dict(front=21, back=20, reach=.95)),
        'punch': dict(source='Unarmed/Cross Punch', frames=[9,19,24,24,33,34,38,46], kind='palm', strikes=[4], cancel=6,
                      limb=('RightHand',.4)),
        # Reaches over his shoulder and brings it round: on his back for two exposures, then in his hands.
        'cleaver.hack': dict(source=GREAT+'slash', frames=[6,8,10,19,20,22,25,29,34], kind='slash', strikes=[4], cancel=7,
                             carry=['back','back','hand','hand','hand','hand','hand','hand','hand'],
                             blade=[120,140,150,70,10,-30,-45,-26,20], weapon_yaw=[0,0,0,-12,0,0,0,0,0], settle=False),
        'Kneel': dict(source=GREAT+'crouching', frames=[1,5,9,13,17,21,25], stance_yaw=45, head='free', ground=['foot','foot','foot','body','body','body','body'], settle=False,
                      bend=dict(Neck=[0,4,8,14,20,26,30])),
    },
    weapon=dict(model='cleaver', hilt=(12,0), tip=(34.8,0), sling=dict(at=(7,14,9), along=(-.7,0,-.72))),
    paint={**PAINT, 'hair':(24,20,30), 'hairlit':(58,50,72)},
    head=dict(hair=True, offset=(0,-1,-3.5)),
    trunk=dict(rows=4, lace=14, waist=(9.8,9.2), chest=(13,10.6)),
    limbs=dict(boot='boot', thigh=6.9, shin=5.6, sleeve=5.2, forearm=4.9),
    belt=dict(width=1.7, drop=12.6, knot=-1.14),
)
