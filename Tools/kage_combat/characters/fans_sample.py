"""Not a fighter: a weapon in each hand, robes and long hair, with a model of her own from fans_sample_parts.py.

Both fans export their points: Blade_Hilt and Blade_Tip for the right one, Off_Hilt and Off_Tip for the left.
Render it with --draft.
"""
from characters.mix_sample import CHARACTER as MIX

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
FAN = dict(model='fan', hilt=(6,0), tip=(26,0))

CHARACTER = dict(
    id='FansSample',
    size=1.07*1.24,
    canvas=1.15,
    out='fans-render',
    clips={
        'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], blend=[3,7], loop=True, fps=12, cancel=0,
                     blade=[-24,-24,-22,-20,-20,-21,-22,-24], off_blade=[62,62,60,58,58,59,60,62],
                     stand=dict(front=22, back=22, reach=.97, flat=True)),
        # Both fans cut, one after the other. The hit is where the further one ends.
        'fan.cut': dict(source=SHIELD+'slash', frames=[15,15,19,21,21,39,45], kind='slash', strikes=[2], cancel=4, blow='both',
                        blade=[132,132,-10,-30,-30,0,-24], off_blade=[70,70,40,20,20,50,62]),
    },
    weapon=FAN,
    offhand=FAN,
    # A closed gown and obi in place of MixSample's split robe and sash.
    soft={**{k:v for k,v in MIX['soft'].items() if k not in ('robe','sash')}, 'gown':dict(length=34)},
    **{k:MIX[k] for k in ('paint','head','locks','limbs','tails')},
)
