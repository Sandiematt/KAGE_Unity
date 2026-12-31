"""Act III's rare weapons. Keep the air crest just ahead of the live window."""


def register(cue, layer):
    def add(key, count, peak, *layers):
        cue("Defence" if key.startswith("def_") else "Weapons", key, count, peak, *layers)

    for weight, at, rate, db in [("light", 27, 1.12, -6.5), ("heavy", 58, .83, -5)]:
        add("swing_kannuki_" + weight, 2, db,
            layer("air", -2, 1.44 * rate, 0, 135, 5300, 154, at),
            layer("lock", -8, .91 * rate, at, 490, 6200, 65))
        add("swing_hibari_" + weight, 2, db,
            layer("edge", -2, 1.38 * rate, 0, 820, 14200, 176, at),
            layer("sing", -14, 1.47 * rate, at, 1550, 10500, 118))
        add("swing_tetsugan_" + weight, 2, db,
            layer("air", -2, .61 * rate, 0, 53, 2190, 272, at),
            layer("grit", -6, .76 * rate, 0, 330, 6200, 213, at + 16))

        hit = -4 if weight == "light" else -2.4
        add("wpn_kannuki_hit_" + weight, 2, hit,
            layer("lock", 0, .77 * rate, length=90), layer("thump", -3, rate, length=164),
            layer("ring", -7, .61 * rate, 8, 370, 4900, 108))
        add("wpn_hibari_hit_" + weight, 2, hit,
            layer("wood", -3, 1.38 * rate, length=89), layer("thump", -2, rate, length=168),
            layer("ring", -6, 1.31 * rate, 2, 1060, 13000, 236))
        add("wpn_tetsugan_hit_" + weight, 2, hit,
            layer("stone", -1, .78 * rate, 0, 44, 2600, 364),
            layer("snap", -4, .55 * rate, 0, 410, 3900, 99),
            layer("thump", -3, .75 * rate), layer("grit", -8, .85, 37))

    # Iron seats twice, the latch just behind the bar.
    add("def_block_kannuki", 2, -3, layer("lock", 0, .79), layer("ring", -5, .52, length=122))
    add("def_parry_kannuki", 1, -1, layer("wood", -4, .73), layer("ring", 0, .71, length=218),
        layer("lock", -3, .66, 32))
    add("wpn_kannuki_open", 1, -5, layer("scrape", -5, 1.52, 0, 430, 8000, 74),
        layer("lock", 0, .92, 56), layer("wood", -4, .68, 73))
    add("swing_kannuki_release", 1, -5, layer("lock", -2, 1.14), layer("lock", -5, .72, 32),
        layer("air", 0, .9, 0, 80, 6200, 212, 58))

    # A stopped tick on guard, a short ring on parry, two beating edges held in the fork.
    add("def_block_hibari", 2, -3, layer("ring", -1, 1.41, length=118), layer("saya", -4, 1.29))
    add("def_parry_hibari", 1, -1, layer("ring", 0, 1.15, length=382), layer("sing", -7, 1.42, 19))
    add("wpn_hibari_bind", 1, -2, layer("lock", -2, 1.35), layer("ring", 0, 1.04, length=857),
        layer("ring", -6, 1.06, 7, 1020, 14500, 637), layer("grind", -10, 1.51, 76, 640, 5900, 98))
    add("swing_hibari_turn", 1, -5, layer("edge", -4, -1.52, 0, 830, 12000, 62, 22),
        layer("edge", -1, 1.27, 0, 720, 15100, 186, 58), layer("sing", -10, 1.47, 48, length=175))

    # A slab stops dead. Its splinters arrive after the first crack.
    add("def_block_tetsugan", 2, -3, layer("stone", 0, .76, 0, 72, 2600, 212), layer("wood", -2, .63))
    add("def_parry_tetsugan", 1, -1, layer("snap", -2, .71), layer("stone", 0, .61, length=327),
        layer("shards", -7, .59, 29, 630, 7400, 309))
    add("wpn_tetsugan_brace", 1, -4, layer("snap", 0, .59, length=109),
        layer("stone", -3, .48, 14, 43, 740, 241), layer("grit", -4, .63, 43))
