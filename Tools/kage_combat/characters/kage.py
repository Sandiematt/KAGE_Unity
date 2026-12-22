"""Kage. His costume is hand-built in dynamics.py and head.py, not assembled from the catalogue."""
from moves import CLIPS

CHARACTER = dict(
    id='Kage',
    game='kage',
    size=1.07,      # CombatArena.Size must match
    stance_yaw=None,  # The hand-posed original defines the target for the roster.
    rate=45,
    out='kage-render',
    dest='KageCombat',
    manifest='kage_combat_anims.json',
    clips=CLIPS,
    dress=('dynamics','KageCostume'),
    weapon='katana',
    portrait=(.048,.006,.001),
    front=.56,
)
