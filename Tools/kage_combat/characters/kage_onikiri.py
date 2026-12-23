"""Kage with Onikiri. A first draft: three clips, to prove that his costume can hold a solid weapon."""
from characters.kage import CHARACTER as KAGE

# Kage's own None would keep each source's turn. The axe and great sword packs need turning into his stance (stance.py).
BASE = {k:v for k,v in KAGE.items() if k!='stance'}

AXE = 'Pro Melee Axe Pack/standing '

CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[46,47,48,48,48,47], loop=True, fps=12, cancel=0, period=55),
    'Block': dict(source=AXE+'block idle', frames=[1,5,9,14], blade=[84,85,85,84], cancel=0),
    'cleaver.cleave': dict(source=AXE+'melee attack downward', kind='slash', frames=[13,17,21,25,27,31,39,47], strikes=[3], cancel=6,
                           blade=[100,130,140,20,-20,-24,0,40], settle=True),
}

CHARACTER = dict(BASE, id='KageOnikiri', clips=CLIPS, canvas=1.4, out='kage-onikiri-render', dest='KageOnikiri',
                 manifest='kage_onikiri_anims.json', dress=('characters.kage_onikiri_parts','Onikiri'),
                 weapon=dict(model='cleaver', hilt=(4,0), tip=(38,-1), hold=(-8,8)))
