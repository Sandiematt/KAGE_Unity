"""Silk cuts and clan marks, in Kage's bind-pose reference pixels."""
import math
from kit import band, curve, diamond, disc, ellipse, poly, ring, sample, star, tine


def crest(piece, mark, cx, cy, size, silk, metal):
    """Scale one cut-paper emblem for a shoulder badge or the woven coat repeat."""
    def stamp(points, tone=metal, value=2):
        piece.add([(cx + x * size, cy + y * size) for x, y in points], tone, value)

    def cut(*coords):
        stamp(poly(*coords))

    if mark == 'reed':
        cut(-.7, .68, -.46, -.15, -.58, -.84, -.18, -.26, -.22, .35)
        cut(-.36, .68, .06, -.35, .78, -.72, .38, .04)
    elif mark == 'moon':
        stamp(ring(0, 0, 1, .72, 38, 285, 18))
        cut(-.25, .34, .86, -.62, .43, .21)
    elif mark == 'peaks':
        for x, y in [(-.5, .03), (.35, -.23)]:
            stamp([(x-.55, y+.45), (x, y-.46), (x+.55, y+.45), (x, y+.03)])
    elif mark in ('thunder', 'fork'):
        cut(.1, -1, .76, -1, .22, -.18, .7, -.23, -.48, .99, -.17, .21, -.68, .28)
        if mark == 'fork':
            cut(-.96, .06, -.45, -.82, -.13, -.82, -.58, .0)
    elif mark in ('flame', 'cinder'):
        cut(-.7, .43, -.87, -.14, -.46, .02, -.42, -.68, -.12, -.28, .38, -1,
            .2, -.17, .75, -.48, .58, .33, .12, .84, -.3, .97)
        stamp(poly(-.38, .54, -.19, .04, -.02, .3, .35, -.09, .15, .52, -.18, .78), silk, 1)
    elif mark == 'fault':
        cut(-.79, -.82, -.12, -.47, .05, -.58, .79, .23, .08, -.08, -.08, .14)
        cut(-.74, -.22, -.12, .25, .04, .12, .63, .84, -.1, .49, -.27, .61)
    elif mark == 'crane':
        cut(-1, -.72, -.33, -.42, -.1, -.04, .27, -.61, .62, -.78, .45, -.4, .96, -.48,
            .48, .04, .03, .33, -.31, .84, -.25, .26, -.72, .05)
        stamp(poly(-.83, -.55, -.38, -.28, -.12, .06, -.46, -.08), silk, 1)
    elif mark == 'eclipse':
        stamp(ring(0, 0, .92, .69, -70, 220, 20))
        stamp(star(.05, 0, .56, .17))
        stamp(diamond(-.63, -.65, .17, .29))
    elif mark == 'eye':
        cut(-1, .04, -.4, -.5, .27, -.53, 1, -.06, .38, .5, -.35, .48)
        stamp(disc(0, 0, .37, n=12), silk, 0)
        stamp(diamond(0, 0, .13, .28))
    elif mark == 'pages':
        for x, y in [(-.29, -.23), (.15, .12)]:
            stamp(poly(x-.52, y-.61, x+.5, y-.47, x+.4, y+.64, x-.62, y+.49), silk, 2)
            for offset in [-.20, .12]:
                stamp(poly(x-.31, y+offset, x+.27, y+offset+.09, x+.25, y+offset+.17, x-.32, y+offset+.08), metal, 0)
    elif mark == 'gate':
        cut(-.91, -.66, .9, -.66, .9, -.38, -.91, -.38)
        cut(-.62, -.37, -.35, -.37, -.35, .85, -.62, .85)
        cut(.33, -.37, .62, -.37, .62, .85, .33, .85)
        cut(-.82, -.07, .82, -.07, .82, .16, -.82, .16)
    elif mark == 'coil':
        for radius, start in [(1, 72), (.64, -96)]:
            stamp(ring(0, 0, radius, radius-.18, start, start+274, 18))
        stamp(diamond(0, 0, .21, .32))
    elif mark == 'blossom':
        for i in range(5):
            angle = i * 72 - 90
            theta = math.radians(angle)
            stamp(ellipse(.55*math.cos(theta), .55*math.sin(theta), .45, .26, angle, 10), silk, 2)
        stamp(disc(0, 0, .2, n=8))
    elif mark == 'shard':
        for x, y, w, h in [(-.55, .02, .29, .55), (.04, -.16, .35, .94), (.62, .1, .22, .56)]:
            stamp(diamond(x, y, w, h))
            stamp([(x, y-h), (x+w, y), (x, y+h)], silk, 1)
    elif mark == 'fan':
        cut(-.94, -.28, -.53, -.77, .14, -.86, .79, -.52, .96, -.13, .05, .79)
        for x in [-.55, 0, .56]:
            stamp(band([(x, -.53), (.04, .56)], .085), silk, 0)
    else:
        raise ValueError(mark)


def front_panel(armor, mark, field, lining, metal, length, width, sweep, hem):
    """Folded tabard, cut from the front hip; the eased side seam opens below the tassets."""
    def at(u, v):
        flare = .55 + .45 * v
        # Follow the near thigh toward the knee. The bias at the hem is specific to each cut.
        axis = 850 - 14 * v + sweep * v * v
        return (axis + u * width * flare, 395 + length * v)

    perimeter = [(-.91, 0), (.92, 0), (.86, .33), (1, .61), *hem, (-.89, .46)]
    cloth = armor.cloth('HaoriTailFront', 'Hips', 65, [at(u, v) for u, v in perimeter], field,
                        [sample([at(0, 0), at(0, 1)], 5)], 'Haori', sd=4, hd=1.8, rim=False)
    # A broad shadow under the turned edge and a narrow lit face describe the pleat at card scale.
    cloth.add([at(u, v) for u, v in [(-.78, .04), (-.52, .15), (-.36, .63),
                                     (-.44, .88), (-.84, .78)]], lining, 0)
    cloth.add([at(u, v) for u, v in [(-.49, .15), (-.27, .46), (-.28, .72),
                                     (-.42, .88), (-.37, .62)]], field, 2)
    # Face the complete hem with lining, following the points of the individual pattern.
    face = [at(u * .94, v - .02) for u, v in hem]
    seam = [at(u * .87, v - .125) for u, v in hem]
    cloth.add(face + list(reversed(seam)), lining, 1)
    cloth.add(band(seam, 3.2), metal, 1)
    x, y = at(.20, .64)
    crest(cloth, mark, x, y, width * .54, lining, metal)
    if armor.tier == 'legendary':
        for u, v, r in [(-.38, .47, 4), (.38, .78, 4), (.36, .53, 2.7)]:
            x, y = at(u, v)
            cloth.add(star(x, y, r, r*.36), metal, 2)
    else:
        near = next((p for p in armor.pieces if p.name == 'HaoriTailNear'), None)
        if near:
            # Work on the sprung side panel itself. Anchor the fold at the belt and leave
            # room below the woven badge for the bound hem to turn toward the viewer.
            root, tip = near.chains[0][0], near.chains[0][-1]
            dx, dy = tip[0] - root[0], tip[1] - root[1]
            pleat = curve(root[0]-8, root[1]+4, root[0]+dx*.18-9, root[1]+dy*.55,
                          tip[0]-17, tip[1]-8)
            near.add(tine(pleat, 2, 0, w_mid=21), near.tone, 0)
            near.add(tine([(x+6,y) for x,y in pleat], 1, 0, w_mid=4), near.tone, 2)
            bx, by = root[0] + dx*.78 + 3, root[1] + dy*.77
            near.add(diamond(bx, by, 18, 25), lining, 0)
            crest(near, mark, bx, by, 13, field, metal)
    return cloth


def fit_cuirass(armor):
    """Cut the leading edge back to Kage's sloping chest, easing to zero at the belt and armhole."""
    def fit(points):
        def grade(x, y):
            front = max(0, min(1, (871 - x) / 65))
            upper = max(0, min(1, (365 - y) / 109))
            return (x + 16 * front * upper, y)
        return [grade(x, y) for x, y in points]

    for piece in armor.pieces:
        if piece.bone == 'Chest' and 51 <= piece.order <= 62 and piece.kind != 'cloth':
            piece.outline = fit(piece.outline)
            piece.detail = [(fit(points), tone, value, alpha) for points, tone, value, alpha in piece.detail]


# Hems listed from the back edge to the front edge.
SLANT = [(1, .78), (-.62, 1), (-1, .94)]
SPLIT = [(1, .88), (.42, .99), (.08, .83), (-.56, 1), (-1, .88)]
POINT = [(1, .82), (-.15, 1), (-1, .84)]
SQUARE = [(1, .92), (.74, 1), (-.85, .96), (-1, .89)]


def fit_shoulder(armor, width, lift):
    """Grade all overlapping plates and their inlays together about the upper-arm seam."""
    def fit(pts):
        return [(916 + (x - 916) * width, 265 + (y - 265) * lift) for x, y in pts]

    for p in armor.pieces:
        if p.bone != 'ArmNU' or not p.name.startswith('Sode'):
            continue
        p.outline = fit(p.outline)
        p.detail = [(fit(pts), tone, value, alpha) for pts, tone, value, alpha in p.detail]


def tailor_act_one(armors):
    # Cloth colours, hem proportions and shoulder ease are selected per garment.
    cuts = [
        ('ronin', 'reed', 'leather', 'cloth', 'rope', 147, 32, 4, SLANT, .76, .78),
        ('yami', 'moon', 'plate', 'cloth', 'accent', 180, 35, 12, POINT, .79, .88),
        ('shinsen', 'peaks', 'enamel', 'lacquer', 'cloth', 190, 46, -8, SQUARE, .87, .90),
        ('raiko', 'thunder', 'lacquer', 'cloth', 'gold', 228, 45, 16, SLANT, .91, .91),
        ('kagehira', 'flame', 'lacquer', 'cloth', 'gold', 234, 42, -7, SPLIT, .93, .90),
        ('half_do', 'fault', 'iron_dark', 'lace', 'glow', 189, 48, 9, SLANT, .92, .93),
        ('vanguard_plate', 'fork', 'steel', 'violet', 'silver', 217, 42, -4, POINT, .91, .94),
    ]
    designs = {a.look: a for a in armors}
    for look, mark, field, lining, metal, length, width, sweep, hem, sx, sy in cuts:
        a = designs[look]
        cap_name = {'ronin': 'Sode', 'yami': 'SodeUpper'}.get(look, 'SodeTier1')
        cap = next(p for p in a.pieces if p.name == cap_name)
        # Reserve a clean field on the crown; the articulated lames retain their edge binding.
        cap.detail.clear()
        if look == 'ronin':
            # A repaired leather patch on a strapped shoulder, with three coarse stitches.
            cap.add(poly(884, 259, 912, 247, 951, 258, 945, 293, 907, 306, 886, 291), 'leather', 1)
            for x in (896, 906, 916):
                cap.add(band([(x, 286), (x+6, 291)], 2.4), 'rope', 1)
        elif look == 'raiko':
            # Lightning conductor forged into the top plate, hooked toward the rear.
            cap.add(poly(879, 262, 901, 242, 921, 242, 939, 218, 935, 240, 968, 230,
                         951, 253, 923, 262, 905, 278), 'gold', 1)
            cap.add(poly(897, 253, 920, 247, 934, 230, 923, 254, 905, 262), 'gold', 2)
        elif look == 'kagehira':
            cap.add(poly(880, 259, 909, 248, 923, 232, 924, 243, 954, 221, 948, 242,
                         975, 229, 957, 257, 922, 270, 891, 273), 'iron', 1)
            cap.add(poly(909, 259, 932, 244, 927, 252, 955, 237, 941, 255, 923, 262), 'gold', 2)
        else:
            cap.add(poly(884, 259, 911, 246, 943, 243, 952, 255, 922, 284, 894, 282), field, 0)
            crest(cap, mark, 921, 264, 15, lining, metal)
        fit_shoulder(a, sx, sy)
        front_panel(a, mark, field, lining, metal, length, width, sweep, hem)
