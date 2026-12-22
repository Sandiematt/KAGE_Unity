"""Kage. His costume is hand-built in dynamics.py and head.py, not assembled from the catalogue."""
from moves import CLIPS

CHARACTER = dict(
    id='Kage',
    size=1.07,      # CombatArena.Size must match
    rate=45,
    out='kage-render',
    dest='KageCombat',
    manifest='kage_combat_anims.json',
    clips=CLIPS,
    dress=('dynamics','KageCostume'),
    weapon='katana',
    portrait=(.038,.003,.002),
    front=.56,
)
