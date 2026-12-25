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
    creep=True,     # A held pose sinks on into itself or follows through, as a sub-boss's does.
    enter=True,     # An attack comes out of the Idle stance over its first exposure, and one of these, in the air, out of his jump.
    leaps=('AirDiveSlash','DropKick','AirPunch','AirSlam','twin.airJab','twin.airKick','twin.airSpin','twin.dive','chain.airJab','chain.airKick',
           'chain.airReap','chain.shadowFall','spear.airPoke','spear.airDive','spear.airSweep','cleaver.airKick','cleaver.airChop',
           'cleaver.airPlunge','tachi.airKick','tachi.airHilt','tachi.airCleave'),
    out='kage-render',
    dest='KageCombat',
    manifest='kage_combat_anims.json',
    clips=CLIPS,
    layers=True,    # Drawn without hair, with depth sheets and poses: his hair and armour are gear (layers.py). Not his tachi and the yari (contract.UNLAYERED).
    dress=('dynamics','KageCostume'),
    weapon='katana',
    portrait=(.048,.006,.001),
    front=.56,
)
