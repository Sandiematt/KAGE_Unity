"""Kage. His costume is hand-built in dynamics.py and head.py, not assembled from the catalogue."""
from moves import CLIPS

CHARACTER = dict(
    id='Kage',
    game='kage',
    size=1.07,      # CombatArena.Size must match
    stance=None,    # He is the original that stance.py was measured from.
    rate=45,
    smooth=None,    # Every clip, his attacks too.
    snap=False,
    out='kage-render',
    dest='KageCombat',
    manifest='kage_combat_anims.json',
    clips=CLIPS,
    dress=('dynamics','KageCostume'),
    weapon='katana',
    portrait=(.048,.006,.001),
    front=.56,
)
