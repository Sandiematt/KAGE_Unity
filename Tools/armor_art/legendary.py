"""The two legendary shop coats, patterned in the fighter's bind-pose pixels."""
import math
from kit import Path, band, curve, ccurve, diamond, disc, poly, ring, sample, star, tine
from components import add_far_sode, add_high_collar, add_kote, add_obi, add_suneate
from tailoring import crest, front_panel, POINT, SPLIT


def mantle(a, ivory):
    # Distinct cutting lines for the long train and its shorter, turned-back outer leaf.
    lining = Path(942, 247).q(959, 240, 967, 248).c(986, 369, 1115, 517, 1177, 637)
    lining.q(1133, 635, 1096, 699).q(1080, 680, 1070, 678).q(1046, 687, 1011, 731)
    lining.q(979, 636, 960, 467).q(950, 352, 942, 247)
    chains = [sample(curve(952, 249, 972, 457, 1021, 699), 6),
              sample(curve(962, 248, 1023, 451, 1148, 635), 6)]
    under = a.cloth('CapeLining', 'Chest', 45, lining.pts(), 'lining', chains, 'Cape', rim=False)
    under.add(tine(curve(958, 261, 1030, 500, 1139, 637), 2, 0, w_mid=16), 'coat', 1)
    under.add(band(sample(curve(1016, 721, 1047, 679, 1068, 674), 10), 3.3), 'gold', 1)

    # Wide fields of light and shadow cut into a wing or a forked thunderbolt.
    outer = Path(941, 245).q(955, 238, 969, 249).c(1000, 394, 1111, 498, 1212, 555)
    if ivory:
        outer.q(1179, 560, 1132, 600).q(1151, 594, 1169, 592)
        outer.q(1122, 618, 1080, 658).q(1086, 646, 1092, 632).q(1066, 652, 1040, 681)
    else:
        outer.to(1141, 589).to(1166, 596).to(1096, 631).to(1116, 640).to(1040, 687)
    outer.q(1037, 635, 997, 591).c(968, 496, 953, 381, 941, 245)
    cape = a.cloth('CapeOuter', 'Chest', 46, outer.pts(), 'coat', chains, 'Cape',
                   sd=4, hd=2, rim=False)
    # Silk breaks into broad planes from the shoulder clasp. Leave the lower outside
    # leaf clear for the crane or eclipse so the device survives at inventory scale.
    cape.add(tine(ccurve(956,258, 974,381, 1025,526, 1044,641),
                  3, 0, w_mid=37), 'lining', 1)
    cape.add(tine(ccurve(962,264, 982,370, 1033,484, 1129,554),
                  2, 0, w_mid=23), 'coat' if ivory else 'lining', 2)
    cape.add(tine(ccurve(955, 254, 985, 429, 1065, 566, 1044, 664), 2, 0, w_mid=24), 'lining', 1)
    cape.add(tine(ccurve(960, 248, 1011, 425, 1118, 520, 1204, 554), 2, 0, w_mid=13), 'coat', 2)
    cape.add(tine(ccurve(962, 268, 1010, 444, 1119, 541, 1180, 553), 2, 0, w_mid=4), 'gold', 1)
    if ivory:
        crest(cape, 'crane', 1080, 556, 30, 'lining', 'gold')
        for x, y, length in [(1052,529,30), (1061,533,38), (1070,536,44)]:
            cape.add(tine(curve(x,y, x+7,y+12, x+length,y+19), 2, 0, w_mid=5), 'gold', 1)
        for x, y, r in [(1061, 627, 17), (1081, 607, 17), (1103, 587, 16)]:
            for radius in (r, r - 6):
                cape.add(ring(x, y, radius, radius-3, 171, 325, 12), 'gold', 1)
    else:
        cape.add(disc(1081,553,24,n=24), 'ink', 1)
        cape.add(ring(1081, 553, 26, 20, 22, 300, 20), 'gold', 1)
        cape.add(ring(1081, 553, 32, 30, 194, 325, 14), 'edge', 2)
        cape.add(star(1089, 551, 16, 4), 'edge', 2)
        cape.add(poly(1044,667, 1074,607, 1071,622, 1105,588, 1086,615, 1090,613), 'edge', 2)
    # Catch light on the turned edge. These threads deform in the same mesh as the silk.
    cape.add(tine(ccurve(965, 251, 1000, 389, 1105, 497, 1206, 554),
                  1.6, 0, w_mid=4.5), 'glow', 2)
    # Two rows of enamel piping follow the scalloped wing or sawtooth storm hem.
    hem = ([(1045,664),(1074,630),(1083,624),(1113,603),(1157,580)]
           if ivory else [(1045,669),(1102,640),(1084,632),(1147,598),(1127,588),(1194,557)])
    cape.add(band(hem, 3.8), 'gold' if ivory else 'glow', 1)
    cape.add(band([(x-3,y-7) for x,y in hem], 2.1), 'edge', 2)


def halo(a, ivory):
    metal = 'gold' if ivory else 'edge'
    frame = a.flat('HaloFrame', 'Head', -12, ring(899,144,141,137,166,384,54),
                   metal, which=2)
    frame.add(ring(899,144,123,121,166,384,54), metal, 1)
    for i in range(19):
        angle = math.radians(167 + i*12)
        x, y = math.cos(angle), math.sin(angle)
        def mark(r, t):
            return (899 + x*r - y*t, 144 + y*r + x*t)
        frame.add([mark(135,0), mark(128,3.3), mark(124,0), mark(129,-3.3)], metal, 2)
        frame.add([mark(131,8), mark(127,11), mark(127,7)], metal, 1)
    for angle in (180,270,360):
        x = 899 + 139*math.cos(math.radians(angle))
        y = 144 + 139*math.sin(math.radians(angle))
        frame.add(star(x,y,20 if angle==270 else 13,3.7), 'glow', 2)
        frame.add(diamond(x,y,3,4), metal, 0)


def shoulder(a, ivory):
    add_far_sode(a, 'lining', 'gold')
    a.cel('Sleeve', 'ArmNU', 107, poly(888,267, 939,258, 952,314, 951,382, 920,390, 896,377),
          'ink', rim=False).add(tine(curve(940,285, 930,334, 948,373), 3, 0, w_mid=12), 'lining', 2)
    if not ivory:
        plate = a.cel('EclipseSode', 'ArmNU', 107,
                      poly(883,263, 901,243, 938,234, 956,251, 970,287, 945,281, 910,297, 895,279),
                      'lining', sd=3, hd=2, rim=False)
        plate.add(band([(886,264),(903,246),(937,237),(953,252),(965,281)], 3.6), 'gold', 2)
        plate.add(band([(898,278),(911,292),(944,277),(963,282)], 3), 'glow', 1)
        plate.add(ring(924,264,14,11.5,24,342,25), 'glow', 2)
        plate.add(star(924,264,18,3.4), 'glow', 2)
        for x,y in [(893,264),(938,243),(957,275)]:
            plate.add(diamond(x,y,2.6,3.3), 'gold', 2)
        return
    for control, tip, width in [
            ((937, 266), (970, 311), 20), ((948, 250), (988, 286), 24),
            ((945, 225), (1007, 258), 27)]:
        spine = curve(892, 262, *control, *tip)
        shape = tine(spine, 9, 0, w_mid=width)
        plate = a.cel('SodeFeather', 'ArmNU', 107, shape, 'gold',
                      sd=2.5, hd=1.6, rim=False)
        plate.add(tine(spine, 1.5, 0, w_mid=5), 'gold', 2)
        for j, (x, y) in enumerate(sample(spine, 6)[2:5]):
            plate.add(poly(x-4,y-2, x+3,y+1, x+5,y+8-j), 'gold', 0)
    a.cel('SodeClasp', 'ArmNU', 107, disc(897, 261, 9), 'gold', rim=False)
    a.flat('SodeJewel', 'ArmNU', 107, diamond(897, 261, 5, 7), 'glow', which=2, glow=2.7)


def build(make, ivory):
    palette = {
        'rim': '#DFD8EA' if ivory else '#B97CE5',
        'coat': ('#9993A6', '#E7DFD3', '#FFF8EB') if ivory else ('#20182F', '#463058', '#89669A'),
        'cloth': ('#9591A6', '#E8E3EB', '#FFFCF7') if ivory else ('#391642', '#733482', '#C177CF'),
        'lining': ('#565568', '#9A97AF', '#CDC7D7') if ivory else ('#2C193D', '#4D315C', '#845290'),
        'edge': ('#BA7833', '#EDAC56', '#FFE2A0') if ivory else ('#73388D', '#B966CD', '#F7AFFC'),
        'gold': ('#925326', '#E5A54C', '#FFE3A3'),
        'ink': ('#13121E', '#242331', '#444255'),
        'glow': ('#DC7F30', '#FFC365', '#FFF2C5') if ivory else ('#953EC2', '#DA76FF', '#FFE6FF'),
    }
    a = make('yurei_yoroi' if ivory else 'mugen_yoroi', 'yurei' if ivory else 'mugen', 'legendary',
             'Ivory crane mantle with wave embroidery and gilded feathers.' if ivory else
             'Violet eclipse mantle with star embroidery and a living lightning train.',
             palette, aura='spirit' if ivory else 'void')
    mantle(a, ivory)
    # A narrow silk streamer turns back at the tip. Its painted highlight travels with the spring.
    spine = ccurve(957,252, 1004,358, 1114,401, 1167,384)
    streamer = a.cloth('CapeStreamer', 'Chest', 47, tine(spine, 8, 0, w_mid=17),
                       'cloth', [sample(spine, 5)], 'Tails', sd=2, hd=1, rim=False)
    streamer.add(tine(spine, 2, 0, w_mid=4), 'gold', 2)
    halo(a, ivory)
    add_high_collar(a, 'coat', 'edge', 'lining', height='mid')
    a.cel('Do', 'Chest', 53, poly(809,254, 872,244, 948,256, 956,363, 883,380, 803,364), 'ink', rim=False)
    for name, start, mid, end, width in [
            ('HaoriLapelF',(815,254),(856,294),(927,359),25),
            ('HaoriLapelN',(908,244),(866,302),(808,365),31)]:
        spine = curve(*start, *mid, *end)
        lapel = a.cel(name, 'Chest', 56, tine(spine, width, width*.72), 'coat', sd=3, hd=1.5, rim=False)
        lapel.add(tine([(x-7,y) for x,y in spine], 2, 2, w_mid=3), 'gold', 1)
        for x,y in sample(spine, 4)[1:-1]:
            lapel.add(diamond(x,y,3,4.8), 'gold', 1)
    for x, y in [(824,281), (835,294)]:
        a.cel('LapelStud', 'Chest', 58, diamond(x,y,4,5.5), 'gold', rim=False)
    a.cel('ChestPin','Chest',60,disc(857,309,8.5),'gold',rim=False)
    a.flat('ChestPinStone','Chest',61,diamond(857,309,4.3,6),'glow',which=2,glow=2.9)
    shoulder(a, ivory)
    sash = add_obi(a, 'ink', 'gold', 'gold', style='ring', glow_tone='glow', glow=2.7)
    for x in (861, 878, 895, 912, 929):
        if ivory:
            sash.add(tine(curve(x-6, 380, x-1, 389, x+6, 384), 1, 0, w_mid=3.2), 'gold', 1)
        else:
            sash.add(diamond(x, 383, 4, 2.5), 'gold', 1)

    # The waist panels separate with the hips, independent of the shoulder mantle.
    for name, order, x, sweep, length, width in [
            ('HaoriTailBack',36,943,133,296,75), ('HaoriTailNear',66,919,79,304,83)]:
        spine = curve(x,398, x+sweep*.19,575, x+sweep,398+length)
        shape = tine(spine, 32, width, n=16)
        panel = a.cloth(name, 'Hips', order, shape, 'lining' if order==36 else 'coat',
                        [sample(spine,6)], 'Haori', rim=False)
        panel.add(tine(spine, 4, 0, w_mid=10), 'lining', 0)
        x1,y1 = spine[-1]
        hem = [(x1-width*.40,y1+3), (x1,y1-7), (x1+width*.40,y1-24)]
        panel.add(band(hem, 4), 'gold', 1)
        # A woven border across the turned hem: nested waves or hooked storm clouds.
        for k in range(3):
            hx = x1 + (k-1)*16
            hy = y1 - 15 - k*5
            if ivory:
                for radius in (10, 6):
                    panel.add(ring(hx, hy, radius, radius-2, 184, 340, 12), 'gold', 1)
            else:
                panel.add(tine(ccurve(hx-9,hy+2, hx-10,hy-13, hx+10,hy-13, hx+5,hy-4),
                               2.5, 1.2, w_mid=3.4), 'edge', 2)
        crest(panel, 'crane' if ivory else 'eclipse', x1-4, y1-47, 18, 'lining','gold')
    front_panel(a, 'crane' if ivory else 'eclipse', 'ink', 'lining', 'gold', 297, 45, -9,
                SPLIT if ivory else POINT)
    for i, (x,length) in enumerate([(814,74), (836,87), (860,83), (884,67)]):
        tip = x-6+i*3
        y = 398+length
        p = a.cel('Kusazuri', 'Hips', 68+i, poly(x-7,396, x+8,396, tip+9,y-9, tip,y, tip-9,y-9),
                  'coat' if ivory else 'lining', rim=False, sd=2, hd=1)
        p.add(band([(x,400),(tip,y-12)],2.5),'gold',1)
        p.add(diamond(tip,y-10,5,7),'gold',2)
    add_kote(a,'ink','gold','lining',with_tekko=True)
    add_suneate(a,'ink','gold','lining',ornate=True,glow_tone='glow',glow=2)
    for bone, order, dx in [('FootN', 63, 0), ('FootF', 31, 120)]:
        def shifted(*xy):
            return [(x+dx,y) for x,y in poly(*xy)]
        boot = a.cel('BootBinding', bone, order, shifted(814,754, 855,755, 860,787, 849,794,
                     824,783, 809,785), 'ink', sd=2, hd=1, rim=False)
        boot.add(shifted(814,760, 853,765, 854,769, 814,764), 'gold', 1)
        boot.add(shifted(814,773, 843,779, 853,775, 855,778, 844,783, 812,778), 'gold', 0)
        boot.add(diamond(842+dx,778,3,4.2),'gold',2)
        # The far boot toe sits ten pixels nearer the ankle in the bind drawing.
        toe = (12 if dx else 0) + dx
        boot.add(poly(776+toe,808, 803+toe,808, 818+dx,811, 778+toe,811), 'gold', 1)
    return a
