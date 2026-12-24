"""Offline stereo listening check. Mix real game clips at nominal levels, no new synthesis."""
import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly
from bake import HERE, ROOT, MS, RATE

dest = HERE.parents[2] / "AudioReview"
dest.mkdir(exist_ok=True)
mix = np.zeros((RATE * 15, 2))


def spot(ms, name, pan=0, gain=.8, pitch=1):
    path = next(ROOT.glob("*/" + name + ".wav"))
    rate, pcm = wavfile.read(path)
    assert rate == RATE and pcm.ndim == 1
    x = pcm / 32768
    if pitch != 1:
        x = resample_poly(x, 100, round(pitch * 100))
    start = ms * MS
    x = x[:len(mix) - start]
    mix[start:start + len(x)] += x[:, None] * gain * np.sqrt([.5 - pan / 2, .5 + pan / 2])


for ms in (0, 9000):
    spot(ms, "amb_wind_taiko_loop", 0, .29)
for i in range(4):
    spot(155 + 203 * i, "move_run_step_0" + str(i + 1), -.26 + i * .04, .08, 1.18)
spot(987, "move_dash_ground_01", -.09, .5)
spot(1500, "tell_light_01", .25, .72)
spot(1717, "swing_blade_light_01", .18, .45)
spot(1750, "def_block_blade_01", .08)
spot(1750, "def_chip_01", .08)
spot(2380, "tell_heavy_01", .24, .72)
spot(2563, "swing_cleaver_heavy_02", .16, .45)
spot(2630, "def_parry_kage_01", .04, 1)
spot(3600, "swing_draw_light_01", -.12, .45)
spot(3633, "def_armour_hit_01", .18)
spot(3633, "wpn_shizuka_hit_light_01", .18, .3)
spot(4200, "swing_blade_heavy_02", -.15, .45)
spot(4267, "def_guard_break_foe_02", .16, 1)
for i, ms in enumerate((5340, 5660, 5940, 6220, 6490, 6840)):
    side = -.16 + i * .056
    heavy = i == 5
    spot(ms - (67 if heavy else 33), "swing_blade_" + ("heavy" if heavy else "light") +
         "_0" + str(1 + i % 3), side, .45)
    spot(ms, "wpn_mumei_hit_" + ("heavy_01" if heavy else "light_0" + str(1 + i % 3)),
         side + .04, .8 * (.88 + .02 * i), 1 + i * .0125)
    if i in (2, 5):
        spot(ms, "off_combo_edge_01", side, .8 * i / 6, 1 + i * .14 / 6)
spot(6840, "body_stagger_02", .2)
spot(7670, "move_dash_air_01", .16, .5)
spot(8090, "swing_chain_heavy_02", .19, .45)
spot(8157, "kind_clashring_01", .03, 1)
spot(9120, "tell_danger_01", -.27, .72)
spot(9303, "swing_spear_heavy_03", -.18, .45)
spot(9370, "def_parry_perfect_02", -.05, 1)
spot(10700, "swing_fist_light_01", .09, .45)
spot(10733, "unarmed_punch_hit_03", -.05)
spot(11070, "swing_fist_heavy_02", .07, .45)
spot(11137, "unarmed_kick_heavy_02", -.12)
spot(11650, "move_land_heavy_01", -.21, .25)
spot(12250, "boss_garan_charge_earth_02", .09, .46)
spot(12600, "swing_maul_heavy_02", .09, .45)
spot(12667, "ultimate_stomp_01", .04, 1)
spot(12667, "wpn_iwakudaki_hit_blunt_01", .04, .8)
mix[-RATE:] *= np.linspace(1, 0, RATE)[:, None]
gain = 1
release = 1 - np.exp(-1 / (.085 * RATE))
for i, peak in enumerate(np.max(abs(mix), axis=1)):
    gain += (1 - gain) * release
    if peak * gain > .84:
        gain = .84 / peak
    mix[i] *= gain
wavfile.write(dest / "Kage-foley.wav", RATE, np.rint(mix * 32767).astype("<i2"))

