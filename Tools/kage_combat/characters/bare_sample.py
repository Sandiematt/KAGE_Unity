"""Not a fighter: bare hands and no weapon at all. Blade_Hilt and Blade_Tip then follow his right fist. Render it with --draft."""
from characters.order_ironclad import PAINT

CHARACTER = dict(
    id='BareSample',
    size=1.07*1.16,
    out='bare-render',
    clips={
        'Idle': dict(source='Pro Melee Axe Pack/unarmed idle', frames=[1,9,17,25,33,41,49,57], loop=True, fps=12, cancel=0,
                     stand=dict(front=20, back=19, reach=.95)),
        'hook': dict(source='Unarmed/Hook Punch', frames=[9,19,24,24,33,34,38,46], kind='palm', strikes=[4], cancel=6, limb=('RightHand',.4)),
    },
    weapon=None,
    paint={**PAINT, 'hair':(24,20,30), 'hairlit':(58,50,72)},
    head=dict(hair=True, offset=(0,-1,-3.5)),
    trunk=dict(rows=4, lace=14, waist=(9,8.4), chest=(11.5,9.6)),
    limbs=dict(boot='boot', thigh=6.3, shin=5.1, sleeve=4.6, forearm=4.4),
)
