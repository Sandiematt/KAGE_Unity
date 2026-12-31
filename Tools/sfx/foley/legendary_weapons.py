"""Act III's legendary weapons (Nisshoku, Ryujin, Tenkai). Keep air crests ahead of the live window.

Nisshoku answers itself: the moon is high and cool, the sun low and hot, and both together are a breath drawn in and one dark stroke.
Ryujin is dry wood and air until it lands. Only then does it crackle. Tenkai is always heard twice, the dark cut first and the bright one a moment after."""


def register(cue, layer):
    def add(key, count, peak, *layers):
        cue("Defence" if key.startswith("def_") else "Weapons", key, count, peak, *layers)

    # ---- Nisshoku
    add("swing_nisshoku_moon", 2, -6.5,
        layer("edge", -2, 1.62, 0, 1300, 15500, 168, 27), layer("air", -9, 1.5, 0, 260, 5200, 150, 27),
        layer("sing", -9, 1.74, 20, 2400, 13500, 236))
    add("swing_nisshoku_sun", 2, -5.5,
        layer("air", -1, .98, 0, 90, 3600, 226, 34), layer("edge", -5, .92, 0, 480, 8200, 186, 36),
        layer("grind", -13, .86, 10, 320, 3800, 176))
    add("swing_nisshoku_eclipse", 1, -4.5,
        layer("edge", -5, 1.58, 0, 1300, 14500, 134, 26), layer("edge", -4, .84, 0, 420, 7200, 206, 58),
        layer("air", -2, -.62, 0, 58, 2100, 262, 60), layer("sing", -13, -1.3, 0, 1500, 9000, 150))
    add("wpn_nisshoku_hit_moon", 2, -4,
        layer("snap", 0, 1.52, 0, 1450, 14000, 96), layer("thump", -3, 1.12, 1, 140, 1100, 150),
        layer("sing", -7, 1.86, 6, 2600, 14000, 292))
    add("wpn_nisshoku_hit_sun", 2, -2.8,
        layer("snap", -1, .94, 0, 620, 8600, 122), layer("thump", 0, .86, 1, 55, 900, 214),
        layer("ring", -8, .74, 4, 420, 5200, 236), layer("grind", -12, 1.04, 16, 500, 5200, 188))
    # The light goes out: both cuts at once, the weight, and then only a low bronze that hangs on.
    add("wpn_nisshoku_hit_eclipse", 1, -1.6,
        layer("snap", -1, 1.3, 0, 1100, 12500, 98), layer("snap", -1, .7, 0, 380, 5600, 142),
        layer("stone", -1, .66, 2, 42, 420, 420), layer("ring", -6, .44, 5, 150, 2400, 860),
        layer("sing", -13, 1.5, 36, 1800, 9500, 420))
    add("wpn_nisshoku_store", 1, -7,
        layer("saya", -5, 1.7, 0, 1800, 13000, 74), layer("sing", 0, 1.92, 14, 2600, 14500, 330))
    add("wpn_nisshoku_spend", 1, -3.4,
        layer("sing", -4, -1.7, 0, 2200, 13000, 96), layer("ring", -2, 1.12, 40, 620, 9800, 330),
        layer("thump", -2, .78, 40, 52, 760, 226), layer("sing", -6, 1.34, 48, 1300, 9800, 330))
    add("wpn_nisshoku_lost", 1, -9,
        layer("sing", -2, -1.42, 0, 1500, 8600, 170), layer("shards", -4, 1.34, 88, 1500, 9000, 210))
    add("def_block_nisshoku", 2, -3,
        layer("ring", 0, 1.18, 0, 760, 11000, 132), layer("lock", -5, 1.06, 12, 640, 7600, 92),
        layer("ring", -8, .76, 9, 360, 4600, 116))
    add("def_parry_nisshoku", 1, -1,
        layer("ring", 0, 1.42, 0, 900, 14500, 330), layer("ring", -2, .84, 9, 400, 7600, 380),
        layer("sing", -6, 1.62, 24, 1900, 12500, 330))

    # ---- Ryujin
    for weight, at, rate, db in [("light", 27, 1.14, -6.8), ("heavy", 58, .88, -5.2)]:
        add("swing_ryujin_" + weight, 2, db,
            layer("air", -1, 1.02 * rate, 0, 120, 4200, 214, at), layer("wood", -10, .96 * rate, 0, 220, 3600, 98),
            # three points, one after the other
            layer("edge", -7, 1.3 * rate, 0, 900, 11000, 112, at), layer("edge", -9, 1.42 * rate, 11, 1000, 12000, 104, at),
            layer("edge", -11, 1.22 * rate, 21, 800, 10500, 108, at))
        hit = -3.8 if weight == "light" else -2.2
        add("wpn_ryujin_hit_" + weight, 2, hit,
            layer("snap", 0, 1.1 * rate, 0, 800, 11000, 112), layer("thump", -1, .9 * rate, 1, 70, 900, 190),
            layer("spark", -4, 1.5 * rate, 14, 1500, 14500, 132 if weight == "light" else 214),
            layer("short", -7, 1.24 * rate, 42, 900, 11000, 120 if weight == "light" else 238))
    add("swing_ryujin_claim", 1, -4,
        layer("coil", -8, -1.5, 0, 700, 7200, 150, 96), layer("air", -1, .74, 0, 66, 3000, 262, 62),
        layer("edge", -4, 1.02, 0, 560, 9800, 170, 60))
    add("wpn_ryujin_hit_claim", 1, -1.2,
        layer("snap", 0, .78, 0, 380, 8200, 146), layer("clap", -3, 1.44, 2, 140, 9500, 620),
        layer("stone", -2, .74, 2, 42, 420, 380), layer("spark", -5, 1.2, 30, 1100, 13500, 330),
        layer("short", -7, 1.46, 118, 1300, 12500, 230))
    add("wpn_ryujin_butt", 2, -3,
        layer("ring", -3, .82, 0, 320, 4800, 190), layer("wood", 0, .78, 0, 160, 3400, 146), layer("thump", -1, .94, 1, 60, 860, 188))
    # The jaws: a growl drawn in, two rows of teeth, and the current that then holds him.
    add("wpn_ryujin_catch", 1, -2,
        layer("lock", 0, .7, 0, 340, 7600, 126), layer("lock", -1, .56, 38, 260, 5400, 138),
        layer("grind", -4, -.44, 10, 80, 1500, 420), layer("thump", -2, .7, 38, 46, 620, 230),
        layer("spark", -7, 1.34, 52, 1500, 13000, 300), layer("coil", -10, 1.3, 90, 700, 8800, 430))
    add("def_block_ryujin", 2, -3,
        layer("ring", -1, .94, 0, 520, 8000, 138), layer("wood", -1, .92, 0, 190, 4300, 130), layer("scrape", -9, 1.1, 14, 700, 7000, 130))
    add("def_parry_ryujin", 1, -1,
        layer("ring", 0, 1.08, 0, 600, 12500, 330), layer("lock", -2, .86, 26, 420, 7600, 122),
        layer("wood", -4, .84, 0, 180, 4400, 140), layer("ring", -8, 1.58, 34, 1500, 13500, 260))

    # ---- Tenkai
    for weight, at, rate, db in [("light", 30, 1.06, -6), ("heavy", 60, .8, -4.4)]:
        add("swing_tenkai_" + weight, 2, db,
            layer("air", 0, .72 * rate, 0, 55, 2300, 270, at), layer("edge", -5, .72 * rate, 0, 360, 5600, 190, at),
            layer("edge", -4, 1.62 * rate, 34, 1500, 15500, 168, at))
        hit = -3.4 if weight == "light" else -1.8
        add("wpn_tenkai_hit_" + weight, 2, hit,
            layer("snap", 0, .72 * rate, 0, 340, 6200, 140), layer("thump", 0, .76 * rate, 1, 46, 760, 236),
            layer("snap", -3, 1.72 * rate, 41, 1700, 15000, 100), layer("ring", -10, 1.34 * rate, 44, 1300, 10500, 230))
    add("swing_tenkai_step", 1, -4,
        layer("air", -2, -.66, 0, 60, 2600, 250, 150), layer("edge", -2, .78, 70, 380, 6600, 190, 70), layer("edge", -3, 1.6, 104, 1500, 15500, 170, 70))
    # The air tears, and something very low lies open behind it.
    add("wpn_tenkai_rift_open", 1, -4,
        layer("scrape", 0, -.74, 0, 360, 7200, 210), layer("saya", -5, .72, 150, 700, 7600, 140),
        layer("roll", -5, .5, 120, 40, 190, 900), layer("sing", -12, .62, 150, 420, 3200, 640))
    add("wpn_tenkai_rift_shut", 1, -7,
        layer("air", -3, -.9, 0, 110, 3600, 176, 128), layer("lock", 0, .92, 128, 420, 6800, 112), layer("thump", -4, .7, 128, 48, 520, 180))
    # Cut through, dark and bright, and shut on itself.
    add("wpn_tenkai_close", 1, -1.4,
        layer("edge", -1, .82, 0, 380, 7800, 170), layer("snap", 0, .66, 0, 300, 5600, 150), layer("snap", -2, 1.76, 38, 1700, 15500, 104),
        layer("stone", -2, .7, 4, 42, 420, 360), layer("air", -6, -.8, 60, 90, 3000, 180, 130), layer("lock", -3, .6, 192, 260, 5200, 150),
        layer("ring", -9, .52, 194, 200, 3200, 620))
    add("def_block_tenkai", 2, -2.8,
        layer("ring", 0, .7, 0, 300, 5600, 158), layer("snap", -5, .82, 0, 420, 5800, 100), layer("ring", -7, 1.52, 34, 1300, 11500, 120))
    add("def_parry_tenkai", 1, -1,
        layer("ring", 0, .76, 0, 340, 8400, 420), layer("ring", -2, 1.58, 36, 1300, 15000, 330), layer("lock", -4, .66, 18, 300, 5800, 134))
