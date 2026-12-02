"""Garan (Act I sub-boss — Armoured Sumo / Tectonic Heavyweight) combat SFX.

Exports ``GARAN_ROWS`` matching ``bank.py``'s tuple schema:
``(key, variants, db, seconds, articulation, recipe)``.

Sonic identity: a 300-pound iron-clad rikishi cracking the stone floor.
- Seismic floor drops (35-92 Hz sub-bass) with heavy iron-greave/sode clanks
- Sharp granite fracture cracks and rolling rubble/gravel settle
- Flesh-and-leather Harite/Tsuppari open-palm slaps + low-mid air cannon blasts
- Scarred Raikon-vanguard static crackles woven subtly into heavy/Phase 2 beats
"""
from dsp_core import delay

# (align first contact, lock pitch) — matches bank.py constants
HIT = (True, False)
SWELL = (False, False)


def _seismic_drop(v, start_hz, end_hz, length):
    """Tectonic sub-bass floor drop with low rumble body."""
    return (v.thump(start_hz, end_hz, length * .88)
            + .54 * v.rumble(length)
            + .34 * v.band(620, length * .26, .85))


def _iron_greave(v, hz, length):
    """Heavy forged iron suneate/sode/tekko plate flex and dull armour clank."""
    return (v.plate(hz, length, .18)
            + .52 * v.knock(hz * 1.45, min(.14, length * .48))
            + .22 * v.steel(hz * 3.1, length * .42, .75))


def _granite_crack(v, length):
    """Sharp granite fracture transient followed by tumbling rubble and gravel."""
    return (.72 * v.knock(620, .068)
            + .56 * v.band(2350, .042, 1.1)
            + .34 * v.spark(.024, 4800)
            + .92 * v.stone(length)
            + .58 * delay(v.grains(length * .82, 65, 380, .032), .035)
            + .42 * delay(v.grains(length * .74, 110, 1950, .011), .022))


def _palm_slap(v, length, heavy=False):
    """Sumo open-palm slap transient + compressed low-mid air cannon blast."""
    slap = (.68 * v.knock(420 if not heavy else 340, .065)
            + .52 * v.band(1550 if not heavy else 1280, .032, .9)
            + .26 * v.band(3200, .018, 1.1))
    if heavy:
        cannon = (v.blow(132, 36, length * .86, 940)
                  + .92 * v.air(260, 1780, length * .74, .045, 1.1))
    else:
        cannon = (v.thump(196, 50, length * .82)
                  + .95 * v.air(380, 2100, length * .88, .040, 1.15))
    return slap + cannon


GARAN_ROWS = (
    # Storm Fist slam shockwave & Heavy Palm / Broken Static Palm cannon blast
    ("boss_garan_palm_shock", 2, -2.0, .56, HIT, lambda v:
        _palm_slap(v, .52, heavy=True)
        + .82 * _seismic_drop(v, 118, 36, .52)
        + .62 * delay(_granite_crack(v, .46), .018)
        + .36 * delay(v.electric(.19), .022)),

    # Tectonic earth-gathering rumble & chest-scar static hum (windups/tells)
    ("boss_garan_charge_earth", 2, -5.8, .56, SWELL, lambda v:
        v.rise(v.noise("bp", 88, .9) + .58 * v.noise("bp", 310, .85), .54)
        + .78 * v.grains(.52, 92, 540, .025)
        + .32 * v.rise(v.grains(.50, 120, 2900, .008), .50)),

    # Tsuppari Harite open-palm slap + compressed air cannon blast
    ("boss_garan_palm_wave", 2, -2.9, .36, HIT, lambda v:
        _palm_slap(v, .35, heavy=False)
        + .28 * _iron_greave(v, 285, .16)),

    # Shiko Raijin Stomp: 300-lb floor drop, iron suneate clank, granite crack & rubble
    ("boss_garan_shiko_stomp", 2, -1.2, .68, HIT, lambda v:
        1.15 * _seismic_drop(v, 92, 35, .65)
        + .74 * _iron_greave(v, 185, .34)
        + .82 * _granite_crack(v, .60)
        + .30 * delay(v.electric(.22), .038)),

    # Kyokushin Seiken dense iron-tekko knuckle/armour body punch
    ("boss_garan_seiken", 2, -2.6, .26, HIT, lambda v:
        v.blow(168, 46, .24, 1380)
        + .58 * _iron_greave(v, 310, .16)
        + .42 * v.knock(255, .11)),

    # Gedan Mawashi Geri heavy low shin kick + iron greave whip + floor grit skid
    ("boss_garan_gedan", 2, -2.8, .28, HIT, lambda v:
        v.blow(126, 40, .26, 980)
        + .48 * v.air(1150, 360, .22, .04, 1.1)
        + .46 * _iron_greave(v, 220, .18)
        + .34 * delay(v.grains(.18, 120, 920, .012), .035)),

    # Shiko floor fissure eruption: granite fracture, rock spikes, static snap & rubble
    ("boss_garan_fissure", 2, -1.6, .64, HIT, lambda v:
        1.05 * _granite_crack(v, .60)
        + .88 * _seismic_drop(v, 128, 37, .48)
        + .68 * delay(v.stone(.42), .115)
        + .38 * delay(v.electric(.18), .045)),

    # Phase 2 Bull Charge iron-shoulder rush launch
    ("boss_garan_charge_rush", 2, -2.2, .52, HIT, lambda v:
        .85 * _seismic_drop(v, 110, 42, .36)
        + .72 * _iron_greave(v, 205, .26)
        + .92 * v.air(240, 1480, .48, .06, 1.05)
        + .42 * delay(v.grains(.32, 95, 680, .016), .045)),

    # Armoured Clinch overhead body slam into stone
    ("boss_garan_clinch_slam", 2, -1.3, .62, HIT, lambda v:
        1.05 * v.blow(132, 36, .48, 960)
        + .95 * _seismic_drop(v, 96, 36, .58)
        + .68 * _iron_greave(v, 172, .36)
        + .36 * delay(_iron_greave(v, 248, .22), .068)
        + .78 * delay(_granite_crack(v, .50), .014)),
)
