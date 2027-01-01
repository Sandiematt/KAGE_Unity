"""The war hero's hands, ring guard and eclipse. See README.md for layer units."""

import numpy as np


def register(cue, layer):
    def add(key, count, db, *layers):
        cue("Boss", "boss_takashi_" + key, count, db, *layers)

    def bell(hz, duration, db=0, delay=0):
        def modes(t, rng):
            return (1 - np.exp(-t * 1250)) * sum(
                amp * np.sin(2 * np.pi * hz * ratio * t) * np.exp(-decay * t)
                for ratio, amp, decay in ((1, 1, 5), (1.006, .64, 6), (2.71, .38, 10), (5.36, .22, 21))
            )
        return layer(modes, db, delay=delay, length=duration)

    air = layer("air", -3, .72, 0, 78, 3550, 285, 33)
    bone = layer("wood", -3, .82, 0, 138, 3400, 160)
    weight = layer("thump", -1, .59, 0, 43, 440, 310)
    edge = layer("edge", -1, .93, 0, 147, 8200, 208, 29)
    lock = layer("lock", -4, .91, 0, 680, 9250, 139)
    grit = layer("grit", -8, .81, 10, 810, 4700, 160)
    add("one_coil", 2, -18, grit, layer("boot", -2, .82, 0, 80, 1350, 154))
    add("one_breath", 3, -12, air, layer("edge", -8, .59, 5, 700, 5600, 130, 33))
    add("one_knock", 3, -13, bone, layer("thump", -2, .91, 0, 82, 830, 153))
    add("one_break", 2, -10, weight, bone, layer("snap", -7, .76, 4, 810, 7000, 129))
    add("one_settle", 2, -20, grit, layer("air", -3, 1.2, 0, 153, 1740, 173, 26))
    add("one_armour", 2, -9, bone, layer("ring", -1, .83, 0, 290, 11200, 559), bell(790, 409, -9))
    add("one_grab", 1, -11, layer("lock", -2, .57), bell(1290, 359), bell(675, 191, -5, 41))
    add("one_lift", 1, -13, layer("wood", -3, .58), layer("air", -2, -.72, 0, 80, 4000, 366, 164))
    add("one_slam", 2, -6, weight, layer("stone", -3, .79, 8, 53, 4270, 640), bone, grit)
    add("flow_grip", 2, -17, lock, layer("wood", -2, 1.31, 7))
    add("flow_edge", 3, -11, air, edge, layer("grind", -8, 1.6, 10, 1100, 9300, 131))
    add("flow_steel", 2, -13, edge, layer("sing", -6, .84, 2, 810, 12200, 300))
    add("flow_return", 2, -19, layer("grind", -3, .8, 0, 710, 7200, 127), grit)
    add("flow_ring", 1, -10, bell(1580, 487), layer("sing", -6, 1.31, 0, 950, 14000, 440))
    add("flow_draw", 1, -6, weight, edge, layer("ring", -2, .68, 2, 270, 11200, 987), bell(571, 1090, -4))
    add("flow_click", 1, -9, lock, layer("saya", 0, .94), bell(1224, 161, -10))
    add("flow_hang", 1, -18, layer("sing", -2, -.81, 0, 960, 9100, 235, 183), bell(2580, 215, -8))
    add("flow_open", 2, -10, layer("snap", -4, 1.42), edge, layer("sing", -7, .69, 2, 370, 7600, 411))

    def void(t, rng):
        return np.sin(np.pi * t / 2.23) ** 1.55 * (
            np.sin(2 * np.pi * 57 * t) + .48 * np.sin(2 * np.pi * 114.6 * t) + .25 * np.sin(2 * np.pi * 173 * t))

    glass = layer("shards", -1, .78, 12, 580, 13700, 1190)
    add("stage_hum", 1, -23, layer(void, length=2220), layer("roll", -14, .41, 0, 70, 590, 2190))
    add("stage_sky", 1, -5, weight, layer("clap", -3, .69, 172, 48, 2820, 1680),
        layer("snap", -2, .55, 155), layer("shards", -1, .64, 268, 630, 15500, 1660), bell(168, 1920, -7, 188))
    add("stage_crack", 1, -6, glass, weight, layer("snap", -2, .71), bell(341, 1270, -4))
    add("stage_seal", 1, -9, layer("air", -4, -.42, 0, 75, 2760, 579, 204), bell(226, 1450), bone)
    add("stage_warning", 1, -10, lock, bell(437, 645), layer("air", -4, -.8, 0, 81, 2620, 338, 268))
    add("stage_word", 1, -8, weight, bell(197, 860), layer("ring", -6, .43, 8, 316, 6000, 813))
    add("stage_negative", 1, -15, layer("snap", 0, 1.73, 0, 490, 6210, 89), lock)
    add("stage_erase", 1, -6, edge, layer("clap", -3, .54, 30, 38, 418, 723), bell(719, 1020, -5, 54))
