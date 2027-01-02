"""Offline stereo listening check. Mix real game clips at nominal levels, no new synthesis."""
import argparse
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import resample_poly
from bake import HERE, ROOT, MS, RATE

dest = HERE.parents[2] / "AudioReview"
dest.mkdir(exist_ok=True)
mix = np.zeros((RATE * 15, 2))


def spot(ms, name, pan=0, gain=.8, pitch=1, folder=None):
    path = folder / (name + ".wav") if folder else next(ROOT.glob("*/" + name + ".wav"))
    rate, pcm = wavfile.read(path)
    assert rate in (44100, RATE) and (pcm.ndim == 1 or pcm.shape[1] == 2)
    x = pcm / 32768
    if pitch != 1 or rate != RATE:
        x = resample_poly(x, RATE * 1000, rate * round(pitch * 1000))
    start = round(ms * MS)
    x = x[:len(mix) - start]
    if x.ndim == 1:
        x = x[:, None] * np.sqrt([.5 - pan / 2, .5 + pan / 2])
    else:
        x *= [min(1, 1 - pan), min(1, 1 + pan)]
    mix[start:start + len(x)] += x * gain
    return start + len(x)


def finish(name, fade=RATE):
    mix[-fade:] *= np.linspace(1, 0, fade)[:, None]
    gain = 1
    release = 1 - np.exp(-1 / (.085 * RATE))
    for i, peak in enumerate(np.max(abs(mix), axis=1)):
        gain += (1 - gain) * release
        if peak * gain > .84:
            gain = .84 / peak
        mix[i] *= gain
    wavfile.write(dest / name, RATE, np.rint(mix * 32767).astype("<i2"))


def raikon(start, before=None):
    """Twenty seconds of selected beats at 60 Hz. The optional snapshot holds the old Boss WAVs."""
    old = before is not None
    folder = before if old else ROOT / "Boss"

    def cue(frame, key, gain=.8, pan=.16, pitch=1):
        spot(start + scene + round(frame * 1000 / 60), "boss_raikon_" + key, pan, gain, pitch, folder)

    def tell(frame, key):
        trim = .64 if old else .74 if key.startswith("steel") else .90 if key == "eye" else .73
        cue(frame, "tell_" + key, .72 * trim)

    def blade(frame, variant, heavy=False):
        weight = "heavy" if heavy else "light"
        spot(start + scene + round((frame - (4 if heavy else 2)) * 1000 / 60),
             f"swing_cleaver_{weight}_0{variant}", .16, .45)
        if old:
            cue(frame, f"swing_0{variant}", .8 * .85)

    scene = 100
    for i, key in enumerate(("steel_01", "steel_02", "eye", "aura")):
        tell(i * 37, key)

    scene = 2800  # Kesa-Giri
    if old:
        cue(1, "charge_blade_01", .72 * .55)
    for i, (glint, cut) in enumerate(((9, 21), (26, 35), (51, 63))):
        tell(glint, "steel_0" + str(1 + i % 2))
        blade(cut, i + 1, i == 2)
    cue(52, "charge_blade_02" if old else "blade_static_01", .72 * .55 if old else .8)
    cue(65, "slam_fissure_01" if old else "slam_stone_01")

    scene = 4600  # Sheathe Cross
    if old:
        cue(1, "charge_blade_02", .72 * .55)
    cue(2, "ground_scrape", (.8 if old else .25) * .70)
    tell(12, "steel_02")
    if not old:
        cue(12, "saya", .8 * .65)
    tell(22, "steel_01")
    for i, frame in enumerate((24, 35)):
        blade(frame, i + 1)
        if not old:
            cue(frame, f"draw_0{i+1}", .45)

    scene = 5700  # Storm Kindling
    if old:
        cue(1, "charge_blade_01", .72 * .55)
    cue(6, "cloud_gather_01", .8 * .64)
    cue(14, "slam_fissure_02" if old else "plant")
    cue(30, "thunder_strike_01", .8 * .78)
    if not old:
        cue(30, "ignite", .8 * .72)

    scene = 7800  # Thunder Step
    if old:
        cue(1, "charge_blade_01", .72 * .55)
    cue(3, "charge_blade_02" if old else "boot_static", .72 * .55 if old else .8)
    cue(18, "blink_01", .8 * .68)
    spot(start + scene + 500, "swing_fist_light_01", -.17, .45)
    if old:
        cue(32, "swing_02", .8 * .85, -.17)
        blade(44, 3)
    else:
        cue(42, "swing_03", .45 * .85, -.17)

    scene = 9100  # Ascension, followed by the full three-cut Gale Sever
    cue(2, "cloud_gather_02", .8 * .64)
    tell(2, "aura")
    if old:
        cue(20, "thunder_strike_02", .8 * .88, pitch=.96)
    else:
        cue(20, "ascension")

    scene = 10700
    cue(20, "air_shear_01", .8 if old else .45)
    cue(38, "air_shear_02" if old else "gale_low", pan=0)
    cue(54, "air_shear_01" if old else "gale_cross", pan=-.16)
    cue(54, "mark_static" if old else "residue", .8 * (.60 if old else .78), -.16)

    scene = 11900  # Ascendant Rush kick
    spot(start + scene + 583, "swing_fist_heavy_01", -.12, .45)
    if old:
        cue(39, "swing_01", .8 * .85, -.12)
    cue(40, "arc_wheel" if old else "kick_arc", .8 * .80 if old else .8, -.12)

    scene = 12700  # Fulmination Drag
    cue(18, "ground_scrape" if old else "drag", .8 * (.70 if old else .74))
    for i in range(3):
        cue(43 + i * 6, ("slam_fissure" if old else "pillar") + f"_0{1+i%2}",
            .8 if old else .8 * .72, .15 - i * .15)

    scene = 14000  # Afterimage Feint, the pop stays behind
    cue(0, "blink_02", .8 * .68)
    if not old:
        cue(14, "decoy_pop")

    scene = 14500  # Zenith Guillotine
    cue(14, "mantle" if old else "zenith_rise")
    cue(14, "cloud_gather_01", .8 * .64)
    tell(24, "eye")
    if old:
        blade(37, 2, True)
        cue(34, "thunder_strike_03", .8 * .88, -.18, .96)
    else:
        cue(34, "meteor", .45, -.18)
    cue(38, "slam_fissure_02", pan=-.18)

    scene = 16100  # Final Overload
    cue(0, "overload_pull", .8 * .70)
    cue(0, "cloud_gather_02", .8 * .64)
    tell(2, "aura")
    cue(48, "overload", .8 * .98)
    tell(100, "eye")
    cue(124, "finisher", pan=-.17)


def rage_arts(kill=False):
    """The seventeen art classes in fight frames. Hit-stop and slow motion only delay later triggers."""
    global mix
    folder = ROOT / "RageArts"

    def render(name, prefix, last, stops, slow, events):
        global mix
        # FightClock counts the freeze against slow motion. The last hit starts both.
        final = max(stops)
        scale, duration = (.25, 54) if kill else slow
        slowed = duration - stops[final]

        def screen(frame):
            n = frame + sum(hold for at, hold in stops.items() if at < frame)
            if frame > final:
                elapsed = frame - final
                n += min(round(np.ceil(elapsed / scale)) - elapsed, slowed - int(slowed * scale))
            return n

        # Keep the whole tail, even when the player can already move again.
        mix = np.zeros(((screen(last) + 150) * (RATE // 60), 2))
        events = [(0, "art_cutin_freeze", .28)] + events
        if kill:
            events.append((final, "combat_ko"))
        variants = {}
        end = screen(last) * (RATE // 60)
        for frame, key, *args in events:
            intensity, pitch = (args + [1, 1])[:2]
            if not key.startswith(("art_", "hud_", "combat_")):
                key = f"art_{prefix}_{key}"
            take = key
            if (folder / (key + "_01.wav")).exists():
                count = len(list(folder.glob(key + "_??.wav")))
                variants[key] = variants.get(key, 0) % count + 1
                take = f"{key}_{variants[key]:02d}"
            trim = .8 if key == "art_earth_rise" else 1
            # Fighter.ArtSfx plays centred on Attack at 0.8. Same for the KO and screen cues.
            end = max(end, spot(screen(frame) * 1000 / 60, take, 0, .8 * trim * intensity, pitch))
        mix = mix[:end + RATE//20]
        finish("RageArts-" + name + ("-Kill" if kill else "") + ".wav", fade=RATE//20)

    cuts = [104, 111, 117, 122, 127, 131, 135, 139]
    render("SilentMoon", "shizuka", 264, {88: 6, **dict.fromkeys(cuts, 1), 202: 10}, (.28, 30), [
        (22, "hush", .8), (88, "line", .76),
        *((f, "cut", .44 + .045*i, .86 + .05*i) for i, f in enumerate(cuts)),
        (148, "flick", .63), (158, "slide", .65), (196, "click", .83), (202, "release")])

    render("HellSplitter", "onikiri", 252, {104: 9, 118: 3, 130: 3, 142: 3, 168: 10}, (.3, 30), [
        (6, "furnace", .73), *((f, "jolt", .48 + .17*i, 1.12 - .11*i) for i, f in enumerate([12, 28, 44])),
        (60, "leap", .85), (76, "molten", .69), (93, "plunge", .72), (104, "split", .88), (106, "slag", .76),
        *((f, "columns", .57 + .13*i, 1.14 - .12*i) for i, f in enumerate([118, 130, 142])),
        (156, "wrench", .73), (168, "burst"), (202, "crust", .75)])

    coils = [76, 87, 98, 108, 117]
    render("RisingWaterDragon", "mizuchi", 252, {64: 6, **dict.fromkeys(coils, 3), 166: 10}, (.3, 30), [
        (4, "surge", .72), (10, "wind", .76), (60, "roar", .66), (64, "bite", .68),
        *((f, "coil", .56 + .06*i, .94 + .07*i) for i, f in enumerate(coils)),
        (122, "climb", .77), (155, "dive", .65), (166, "crash"), (190, "drain", .68)])

    commands = [110, 130, 151]
    render("ReapersRequiem", "requiem", 288, {75: 5, 110: 5, 130: 6, 151: 7, 209: 10}, (.24, 25), [
        (0, "dark", .67, 1.19), *((f, "rise", .56 + .06*i, 1.06 - .04*i) for i, f in enumerate([31, 38, 45])),
        (75, "chains", .72, 1.25), *((f, "bind", .63 + .07*i, 1.08 + .06*i) for i, f in enumerate([81, 86, 91])),
        (96, "taut", .85), *((f, "clone_cut", .71 + .07*i, 1.12 + .06*i) for i, f in enumerate(commands)),
        *((f + 10, "ash", .6, 1 + .06*i) for i, f in enumerate(commands)),
        (168, "gather", .6), (182, "leap", .72), (192, "scythes", .78), (209, "finisher"), (209, "eclipse", .53)])

    # At standard spacing each travelling wave crosses the foe in its first frame.
    render("Earthsplitter", "earth", 360, {159: 8, 172: 4, 188: 4, 271: 11}, (.32, 30), [
        (8, "thud", .78), (16, "rise", .64), (16, "strain", .68),
        *((f, "slab", .45 + .1*i, 1.18 - .08*i) for i, f in enumerate([28, 44, 60, 76])),
        (108, "leap", .78), (142, "plunge", .75), (159, "smash", .75, .8), (159, "hud_screen_crack", .65),
        (172, "wave", .55, .95), (188, "wave", .67, .85), (188, "wrench", .69), (216, "whirl", .75),
        (271, "smash", .85, .66), (271, "columns", .66), (271, "depth", .72),
        *([(271, "hud_screen_shatter", .65)] if kill else [])])

    render("CrimsonMoon", "kagetsu", 162, {27: 5, 44: 5, 96: 8}, (.3, 20), [
        (14, "guard", .78), (21, "draw", .74), (27, "stroke", .84, .93), (44, "stroke", .84, 1.1),
        (54, "slide", .66), (68, "click", .8), (74, "breath", .62), (90, "lunge", .76),
        (96, "moon"), (150, "click", .48, .93)])

    strikes = [32, 41, 50, 59, 68, 77]
    render("ThousandSwallows", "tsubame", 165, {**dict.fromkeys(strikes[:-1], 2), 77: 4, 104: 8}, (.3, 19), [
        *((f, "arc", .44 + .012*f, .91 + .013*f) for f in [6, 12, 16, 20, 24, 28]),
        *((f, "ground", .6) for f in [4, 13, 22]),
        *((f, "strike", .65 + .04*i, .92 + .07*i) for i, f in enumerate(strikes)),
        (99, "static", .57), (104, "cross")])

    passes = [96, 116, 132, 146]
    render("HeavenlyWheel", "nichirin", 360, {68: 7, 96: 3, 116: 4, 132: 5, 146: 6, 168: 9, 263: 4, 267: 12}, (.3, 30), [
        (16, "plant", .78), (20, "spokes", .72), (48, "rip", .75), (68, "launch", .83),
        *((f - 6, "braid", .53 + .07*i, 1 + .07*i) for i, f in enumerate(passes)),
        *((f, "pass", .66 + .07*i, .94 + .09*i) for i, f in enumerate(passes)),
        *((f, "turn", .32 + .09*i, 1.2 - .11*i) for i, f in enumerate(passes)),
        (168, "zenith", .79), (216, "vault", .8), (242, "breath", .66), (255, "dive", .72), (263, "hub", .77),
        (267, "slam"), (267, "pillar", .82), (293, "sunset", .65), *([(267, "eclipse", .72)] if kill else [])])

    # ---- kannuki: Iron Gate ----
    render("IronGate", "kannuki", 162, {18: 5, 46: 3, 62: 4, 78: 5, 104: 9}, (.3, 21), [
        (7, "plant", .75), (18, "shut", .91), (46, "jab", .8), (62, "elbow", .86),
        (78, "drive", .92), (94, "spring", .83), (104, "break")])

    # ---- hibari: Lark's Turn ----
    render("LarksTurn", "hibari", 156, {18: 4, 42: 3, 58: 3, 72: 4, 102: 8}, (.3, 21), [
        (6, "step", .63), (18, "bite", .86), (29, "pass", .6, .92), (42, "first", .76),
        (50, "pass", .6, 1.04), (58, "second", .81), (65, "pass", .6, 1.18),
        (72, "third", .88), (89, "taut", .67), (102, "bell")])

    # ---- tetsugan: Oni Bulwark ----
    render("OniBulwark", "tetsugan", 174, {44: 4, 58: 5, 74: 6, 108: 10}, (.3, 24), [
        (6, "plant", .76), (18, "clamp", .84), (44, "shove", .83), (58, "drive", .9),
        (74, "wall", .95), (98, "wind", .83), (108, "break"), (132, "rubble", .59)])

    # ---- yamaneko: Night Prowl ----
    stalks = [64, 92, 116]
    render("NightProwl", "yamaneko", 240, {24: 5, 64: 4, 92: 4, 116: 5, 170: 10}, (.3, 30), [
        (4, "creep", .58), (24, "launch", .82), (36, "dark", .82),
        *((f, "dart", .5 + .06*i, .94 + .08*i) for i, f in enumerate([48, 76, 102])),
        *((f, "rip", .72 + .07*i, .94 + .07*i) for i, f in enumerate(stalks)),
        (139, "gaze", .72), (156, "plunge", .78), (170, "slam"), (170, "shut", .78)])

    # ---- shiranui: Hundred Lanterns ----
    wheel = [26, 48, 70, 92, 102]
    render("HundredLanterns", "shiranui", 258, {26: 4, 48: 4, 70: 4, 92: 3, 102: 4, 156: 6, 178: 10}, (.3, 27), [
        (5, "kindle", .62), *((f - 9, "whirl", .52 + .05*i, .92 + .09*i) for i, f in enumerate(wheel[:4])),
        *((f, "strike", .66 + .05*i, (1.08 if i in (1, 4) else .96) + .03*i) for i, f in enumerate(wheel)),
        *((f, "lantern", .42 + .05*i, .9 + .07*i) for i, f in enumerate(wheel)),
        (109, "hush", .55), (122, "dart", .66), (127, "crown", .76), (145, "surge", .74), (156, "pin", .8),
        (160, "domino", .74), (178, "lotus"), (192, "snuff", .6), (220, "spark", .4)])

    # ---- kurokiba: Boar's Snare ----
    render("BoarsSnare", "kurokiba", 264, {28: 6, 74: 4, 98: 5, 142: 6, 180: 10}, (.3, 27), [
        (13, "rouse", .66), (22, "lash", .72), (28, "trap", .86), (50, "drag", .8), (74, "haul", .82),
        (98, "rise", .84), (117, "leap", .7), (142, "wedge", .88), (148, "deck", .78), (164, "wake", .72),
        (180, "tusk"), (212, "cool", .58)])

    # ---- nisshoku: Total Eclipse ----
    render("TotalEclipse", "nisshoku", 348, {30: 4, 58: 6, 86: 7, 126: 4, 154: 8, 206: 7, 252: 12}, (.3, 30), [
        (6, "raise", .7), (30, "hook", .8), (46, "haul", .62), (58, "flare", .84), (86, "launch", .9), (112, "bounce", .68),
        (126, "wane", .8, 1.06), (130, "flip", .5), (144, "wheel", .72), (154, "wax", .9), (179, "leap", .78),
        (206, "dive", .9), (212, "deck", .86), *((f, "click", .6 + .12*i, 1 + .12*i) for i, f in enumerate([222, 229, 236])),
        (238, "turn", .78), (252, "totality"), (252, "corona", .78), *([(252, "shutter", .8)] if kill else [])])

    # ---- ryujin: Storm Sovereign ----
    shocks = [124, 150, 176]
    render("StormSovereign", "ryujin", 360, {32: 7, 88: 9, 124: 5, 150: 6, 176: 7, 258: 12}, (.3, 30), [
        (3, "slide", .7), (26, "haul", .78), (32, "prongs", .82), (62, "under", .6), (84, "fork", .74),
        (88, "catch", .86), (88, "rain", .62), (107, "awake", .8), (124, "jaws", .84),
        *((f, "rungs", .72 + .08*i, 1.05 - .07*i) for i, f in enumerate(shocks)),
        (214, "lever", .7), (226, "floor", .8), (228, "back", .58), (240, "part", .72), (252, "drive", .8),
        (258, "claim"), (258, "pillars", .88), *([(258, "split", .8)] if kill else [])])

    # ---- tenkai: Severed Horizon ----
    cuts = [126, 158, 186]
    render("SeveredHorizon", "tenkai", 372, {34: 7, 86: 5, 126: 4, 158: 4, 186: 6, 268: 12}, (.3, 30), [
        (8, "raise", .7), (34, "breach", .84), (34, "tear", .74), (82, "lunge", .74), (86, "pierce", .75),
        (96, "swallow", .76), (105, "orbit", .5), *((f, "rails", .7 + .07*i, 1.06 - .07*i) for i, f in enumerate(cuts)),
        *((f, "widen", .5 + .08*i, 1.1 - .1*i) for i, f in enumerate(cuts)),
        (245, "return", .62), (256, "shears", .7), (268, "sever"), (282, "point", .8),
        *([(268, "cleft", .78)] if kill else [])])


def akari():
    """Dry stereo proof. Nominal mix levels, no runtime jitter or stage bed."""
    def ring(ms, key, gain, pan=.15, pitch=1):
        spot(ms, "boss_akari_" + key, pan, gain, pitch, ROOT / "Boss")

    # Tell palette, then a clean miss and four progressively heavier contacts.
    for i, key in enumerate(("tell_gold_01", "tell_crimson_01", "purple_plant_01")):
        ring(150 + i * 520, key, .72 * (.64 if i < 2 else 1))
    ring(1880, "tell_gold_02", .46)
    spot(1997, "swing_fist_light_01", .15, .45)
    ring(2030, "wrist_01", .48)
    frozen = 0
    for i, (frame, tell, stop) in enumerate(((13, 3, 4), (23, 16, 4), (34, 26, 6), (47, 37, 9))):
        ms = 2600 + (frame / 1.12 + frozen) * 1000 / 60
        ring(ms - (frame - tell) * 1000 / 67.2, f"tell_gold_0{i%2+1}", .46)
        spot(ms - (67 if i == 3 else 33), "swing_fist_" + ("heavy_01" if i == 3 else f"light_0{i+1}"), .15, .45)
        ring(ms, ("wrist_02", "wrist_03", "ring_whip_01", "ring_whip_02")[i], .48)
        spot(ms, "unarmed_punch_" + ("heavy_01" if i == 3 else f"hit_0{i+1}"), .06, .71)
        force = (stop - 4) / 6
        ring(ms, "ring_clang_" + ("heavy_01" if i == 3 else f"mid_0{i+1}"), .8 * (.72 + .22*force), .06, 1-.07*force)
        frozen += stop

    # Returning orbit crosses the arena. Repeat the heavy hit in the mask with a darker decay.
    ring(4380, "ring_hold", .8)
    ring(4940, "ring_burst_01", .8)
    ring(4940, "ring_tail_01", .38 * .67, pitch=.91)
    ring(5840, "ring_whip_03", .40, .26)
    ring(6240, "ring_clang_light_01", .8, -.26)
    ring(6490, "ring_whip_01", .48, -.24)
    ring(6840, "ring_return_01", .41, .21)
    ring(7430, "purple_plant_02", .72, -.18)
    ring(7940, "purple_close_01", .8, -.18)
    ring(8020, "blade_catch_01", 1, -.08)
    ring(8740, "heart_gather", .8)
    ring(9470, "ring_clang_light_02", .8)
    ring(9680, "ring_burst_02", .8)
    ring(9680, "ring_tail_02", .38, pitch=.82)
    ring(10620, "tell_crimson_02", .46)
    ring(10930, "ring_clang_heavy_02", .75, -.12, .93)
    ring(10930, "ring_tail_03", .36, -.12, .82)
    ring(11700, "ring_hold", .8)
    # Uninterrupted Tenfold Judgment, including the safe floor and last gather.
    for i, frame in enumerate((0, 28, 54, 78, 90, 112, 123, 134, 154, 188)):
        ms = 12500 + frame * 1000 / 60
        ring(ms - 300, f"tell_gold_0{i%2+1}", .72 * .64 * .68, .18 - .04*i)
        if i < 9:
            ring(ms, "requiem_bell", .8, -.04, .9 + .045*i)
        else:
            ring(ms, "requiem_last", .8, -.04)
    ring(12500 + 110 * 1000 / 60, "ivory_floor", .72, -.16)
    ring(15100, "heart_gather", .8)
    ring(16200, "ring_step_01", .48)


parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--akari", action="store_true", help="Render Akari's rings and Tenfold Judgment")
parser.add_argument("--rage-arts", action="store_true", help="One 60 Hz reel per rage art")
parser.add_argument("--kill", action="store_true", help="Render the knock-out versions of the rage arts")
parser.add_argument("--raikon", action="store_true", help="Render just Raikon's tells and phase progression")
parser.add_argument("--before", type=Path, help="Prepend the original pass using a pre-edit Boss folder")
args = parser.parse_args()
if args.akari:
    mix = np.zeros((RATE * 18, 2))
    akari()
    finish("Akari.wav")
    raise SystemExit
if args.rage_arts or args.kill:
    rage_arts(args.kill)
    raise SystemExit
if args.raikon or args.before:
    mix = np.zeros((RATE * (40 if args.before else 20), 2))
    if args.before:
        raikon(0, args.before)
    raikon(20000 if args.before else 0)
    finish("Raikon-before-after.wav" if args.before else "Raikon.wav")
    raise SystemExit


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
finish("Kage-foley.wav")

# Boss reel. Let the lightning tails clear before the next exchange.
mix = np.zeros((RATE * 24, 2))
spot(100, "boss_raikon_cloud_gather_01", .14, .51)
spot(720, "boss_raikon_mark_static", -.21, .48)
spot(1140, "boss_raikon_thunder_strike_02", -.21, .70, .96)
spot(3030, "boss_raikon_ground_wave_01", .18)
spot(3880, "boss_raikon_cage", 0, .78, .92)
spot(5510, "boss_raikon_overload_pull", .14, .56)
spot(6310, "boss_raikon_overload", .14, .78)
spot(7577, "boss_raikon_finisher", -.12)

# Tsugumi's glass, Sayo's count and falling lines, Utsushi's masks and Kasane's chain.
spot(9000, "boss_tsugumi_vial_01", .2)
spot(9340, "boss_tsugumi_wings_01", .18)
spot(9850, "boss_tsugumi_quill_02", -.08)
spot(10160, "boss_tsugumi_recall_01", -.22)
spot(10540, "boss_tsugumi_shatter_01", .12)
spot(11400, "boss_sayo_tell_click_01", -.14, .46)
spot(11667, "boss_sayo_draw_02", -.14)
spot(11900, "boss_sayo_line", .02)
for i in range(3):
    spot(12000 + 333*i, "boss_sayo_tell_click_02", .16, .46)
    spot(12300 + 333*i, f"boss_sayo_fall_0{i+1}", -.14 + i*.12)
spot(13100, "boss_sayo_home_01", .16)
for i in range(3):
    spot(13700 + 167*i, f"boss_utsushi_mask_0{i+1}", .19)
spot(14320, "boss_utsushi_blink_out_01", .19)
spot(14550, "boss_utsushi_blink_in_02", -.16)
spot(14900, "boss_utsushi_echo_01", .16)
spot(15400, "boss_utsushi_fracture_01", -.16)
spot(16200, "boss_kasane_cast_01", -.13)
spot(16530, "boss_kasane_slack_02", -.13)
spot(17140, "boss_kasane_cast_02", -.13)
spot(17330, "boss_kasane_lock_01", .2)
spot(17500, "boss_kasane_haul_01", -.08)
spot(17900, "boss_kasane_sickle_02", -.1)
spot(18300, "boss_kasane_stamp_01", -.08)

spot(19300, "ui_nav_confirm", gain=.55)
spot(19650, "ui_toast_normal", gain=.55)
spot(20250, "ui_toast_alert", gain=.55)
spot(20850, "off_whiff_punish_01")
spot(21300, "off_punished_01")
spot(21800, "hud_stage_clear")
spot(22800, "hud_stage_fail")
finish("Kage-storm-and-Act-II.wav")
