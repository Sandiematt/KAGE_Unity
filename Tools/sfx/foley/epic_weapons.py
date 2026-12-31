"""Act III's epic weapons (Yamaneko, Shiranui, Kurokiba). Keep air crests ahead of the live window."""


def register(cue, layer):
    def add(key, count, peak, *layers):
        cue("Defence" if key.startswith("def_") else "Weapons", key, count, peak, *layers)

    for weight, at, rate, db in [("light", 27, 1.12, -6.5), ("heavy", 58, .83, -5)]:
        # Yamaneko: three close high claw-rips staggered by ~14 ms over a tight air pull.
        add("swing_yamaneko_" + weight, 2, db,
            layer("edge", -2, 1.56 * rate, 0, 1100, 15200, 158, at),
            layer("edge", -7, 1.82 * rate, 13, 1600, 16000, 134, at),
            layer("scrape", -9, 1.48 * rate, 8, 2200, 13500, 122, at),
            layer("air", -8, 1.32 * rate, 0, 180, 4800, 170, at))

        # Shiranui: turning staff air rush with wood-haft turn and hollow spectral lantern flutter.
        add("swing_shiranui_" + weight, 2, db,
            layer("air", -2, 1.04 * rate, 0, 150, 4400, 215, at),
            layer("wood", -10, 1.24 * rate, 0, 280, 4600, 95),
            layer("spark", -7, 1.18 * rate, 0, 1200, 10200, 178, at),
            layer("edge", -11, 1.28 * rate, 16, 680, 11400, 154, at))

        hit = -4 if weight == "light" else -2.4
        # Yamaneko hit: immediate sharp triple-claw rip + tight body thump.
        add("wpn_yamaneko_hit_" + weight, 2, hit,
            layer("snap", 0, 1.46 * rate, 0, 1350, 13000, 108),
            layer("scrape", -3, 1.52 * rate, 0, 1450, 12500, 146),
            layer("thump", -2, 1.06 * rate, 2, 140, 1100, 162),
            layer("snap", -6, 1.72 * rate, 21, 1850, 14500, 96))

        # Shiranui hit: crisp blade cut + flaring jade-lantern hiss + hollow staff resonance.
        add("wpn_shiranui_hit_" + weight, 2, hit,
            layer("snap", -1, 1.18 * rate, 0, 950, 11500, 118),
            layer("thump", -2, .94 * rate, 1, 110, 950, 176),
            layer("spark", -4, 1.12 * rate, 3, 760, 11200, 218 if weight == "light" else 274),
            layer("ring", -8, .86 * rate, 6, 520, 4800, 195 if weight == "light" else 255))

        # Kurokiba: a broad head pushes its air ahead of it, and horn rasps along the edge behind.
        add("swing_kurokiba_" + weight, 2, db,
            layer("air", -1, .79 * rate, 0, 78, 2900, 236, at),
            layer("edge", -6, .74 * rate, 0, 430, 6800, 178, at + 6),
            layer("scrape", -13, .71 * rate, 0, 380, 3600, 148, at + 14))
        # Kurokiba hit: the bite of a wedge in wood, the body under it, one splinter after.
        add("wpn_kurokiba_hit_" + weight, 2, hit,
            layer("wood", 0, .74 * rate, 0, 160, 4200, 138), layer("snap", -2, .88 * rate, 0, 520, 7400, 116),
            layer("thump", -1, .82 * rate, 1, 48, 880, 214), layer("shards", -11, .92 * rate, 26, 700, 6400, 168))

    # Yamaneko special swings, defence, and chase-ready cue.
    add("swing_yamaneko_pounce", 1, -5,
        layer("boot", -3, 1.18, 0, 80, 5600, 135),
        layer("air", -2, 1.16, 0, 110, 5200, 224, 54),
        layer("edge", -3, 1.48, 12, 1150, 15200, 165, 58),
        layer("scrape", -7, 1.58, 22, 1900, 14000, 132, 58))
    add("swing_yamaneko_chase", 1, -4.5,
        layer("edge", -4, -1.48, 0, 1100, 14500, 74, 24),
        layer("edge", -1, 1.64, 0, 1250, 16000, 178, 44),
        layer("scrape", -5, 1.66, 10, 2100, 14500, 148, 46),
        layer("sing", -10, 1.58, 34, 1800, 11500, 152))
    add("def_block_yamaneko", 2, -3,
        layer("scrape", 0, 1.54, 0, 1500, 13500, 126),
        layer("ring", -3, 1.31, 0, 900, 12500, 108),
        layer("lock", -5, 1.46, 26, 1100, 9600, 86))
    add("def_parry_yamaneko", 1, -1,
        layer("ring", 0, 1.26, 0, 780, 14000, 255),
        layer("scrape", -2, 1.62, 0, 1800, 15000, 142),
        layer("shards", -5, 1.48, 22, 1600, 14500, 198))
    add("wpn_yamaneko_chase_ready", 1, -4.5,
        layer("lock", -2, 1.48, 0, 1400, 11000, 78),
        layer("saya", -4, 1.42, 6, 1600, 12000, 118),
        layer("sing", -5, 1.66, 18, 2100, 12800, 184))

    # Kurokiba. The hook out is a pass that rises and stops short; home, the same air runs backwards under a dragging rasp.
    add("swing_kurokiba_reach", 1, -5.5,
        layer("air", -1, .96, 0, 96, 3900, 218, 40),
        layer("edge", -5, 1.04, 0, 620, 9800, 152, 44))
    add("swing_kurokiba_haul", 1, -4.5,
        layer("air", -2, -.72, 0, 70, 2600, 268, 176),
        layer("scrape", 0, .66, 18, 260, 4200, 262, 150),
        layer("wood", -9, .58, 0, 140, 2200, 170))
    # The beard shuts behind him: two teeth of a trap, and the haft takes the weight.
    add("wpn_kurokiba_catch", 1, -2.5,
        layer("lock", 0, .81, 0, 420, 7600, 118), layer("lock", -2, .63, 43, 300, 5200, 132),
        layer("thump", -3, .74, 43, 46, 620, 226), layer("scrape", -7, -.82, 62, 340, 4400, 196))
    add("wpn_kurokiba_step", 1, -4,
        layer("grind", -6, .72, 0, 210, 2400, 188), layer("boot", 0, .74, 78, 52, 3400, 236),
        layer("thump", -3, .7, 78, 44, 520, 218))
    # A miss: nothing is on it. Dead wood, then the head sinks.
    add("wpn_kurokiba_slack", 1, -8.5,
        layer("wood", 0, .52, 0, 110, 1500, 176), layer("air", -4, .5, 0, 60, 1100, 330, 96),
        layer("grit", -5, .58, 118, 240, 2600, 196), layer("wood", -8, .44, 164, 100, 1100, 168))
    add("wpn_kurokiba_knock", 2, -2.6,
        layer("stone", -2, 1.06, 0, 90, 2400, 176), layer("wood", 0, .66, 0, 150, 3300, 152),
        layer("ring", -9, .58, 2, 300, 2600, 148), layer("thump", -2, .9, 1, 52, 760, 196))
    add("def_block_kurokiba", 2, -3,
        layer("wood", 0, .69, 0, 140, 3800, 158), layer("snap", -6, .8, 0, 480, 5200, 92),
        layer("ring", -7, .72, 0, 380, 4600, 126))
    add("def_parry_kurokiba", 1, -1,
        layer("ring", 0, .83, 0, 420, 8600, 288), layer("wood", -1, .62, 0, 150, 3600, 168),
        layer("lock", -3, .74, 34, 380, 6200, 128))

    # Shiranui special answer swing, defence, and fast-answer-open cue.
    add("swing_shiranui_quick", 1, -4,
        layer("saya", -4, 1.46, 0, 1200, 11500, 72),
        layer("spark", -2, -1.52, 0, 1300, 12800, 86, 20),
        layer("edge", -1, 1.42, 0, 760, 15000, 168, 30),
        layer("air", -4, 1.24, 0, 160, 5600, 178, 30),
        layer("sing", -9, 1.34, 24, 920, 7200, 178))
    add("def_block_shiranui", 2, -3,
        layer("wood", 0, .88, 0, 180, 5200, 140),
        layer("ring", -3, .96, 0, 620, 8200, 134),
        layer("spark", -6, 1.24, 11, 1100, 8600, 118))
    add("def_parry_shiranui", 1, -1,
        layer("ring", 0, 1.02, 0, 560, 11500, 315),
        layer("wood", -3, 1.06, 0, 220, 5800, 128),
        layer("spark", -4, 1.36, 14, 1400, 12800, 246),
        layer("air", -6, 1.18, 20, 220, 6400, 188, 62))
    add("wpn_shiranui_ready", 1, -4.5,
        layer("spark", -2, 1.54, 0, 1700, 12500, 146),
        layer("sing", -3, 1.32, 10, 1350, 8800, 214),
        layer("lock", -7, 1.22, 0, 900, 7500, 72))
