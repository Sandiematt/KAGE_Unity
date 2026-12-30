"""Blood Sun: an eye as wide as a room opens over the court. Ink lids with a crimson edge and thorns for lashes, a black sun inside with a corona and a rim of gold, and a slit that draws tight before
the cut. The great fan falls through it on one diagonal: its halves slide apart, thin, and are gone."""
from ink import *

OPEN = [.05, .16, .42, .80, 1.06, 1.0]          # six pictures as it opens, five while it looks, five once it is cut
W, H, METRE = 512, 256, 110
CUT = 38.                                       # degrees the cut leans


def lids(o):
    up = bezier([(-1.66, -.16), (-1.0, .30+.62*o), (.35, .30+1.02*o), (1.66, .30)], 48)
    low = bezier([(-1.66, -.16), (-.75, -.16-.50*o), (.75, -.10-.92*o), (1.66, .30)], 48)
    if o < .3:
        q = o/.3; flat = bezier([(-1.66, -.16), (-.5, .02), (.6, .10), (1.66, .30)], 48)
        up = [(lerp(a[0], b[0], q), lerp(a[1], b[1], q)) for a, b in zip(flat, up)]; low = [(lerp(a[0], b[0], q), lerp(a[1], b[1], q)) for a, b in zip(flat, low)]
    return up, low


def eye(o, slit, thin=1., look=0.):
    s = Sheet(); up, low = lids(o)
    if o > .1:
        s.fill(up+low[::-1], INK)
        c = (.04, .07)
        # corona, sun, rim, iris rays, slit
        for k in range(16):
            a = k*22.5+4; r = .72+(.17 if k % 2 else .0)
            leaf = bezier([polar(.42, a-9, c), polar(.66, a-13, c), polar(r, a+3, c)], 8)+bezier([polar(r, a+3, c), polar(.62, a+15, c), polar(.42, a+9, c)], 8)[1:]
            s.fill(grow(leaf, .012), SHADE); s.fill(leaf, BODY if k % 2 else LIT)
        for r, col in ((.55, LIT), (.50, BODY), (.44, GOLD), (.415, SHADE)): s.fill([polar(r, a*9, c) for a in range(40)], col)
        for k in range(20): s.fill([polar(.40, k*18-3.5, c), polar(.19+.05*(k % 3), k*18, c), polar(.40, k*18+3.5, c)], LIT if k % 2 else BODY)
        h, w = .37, .04+.12*slit
        for extra, col in ((.035, INK), (0, GOLD), (-.3*w, CORE)):
            s.fill(bezier([(c[0], c[1]+h+extra), (c[0]+(w+extra)*2, c[1]), (c[0], c[1]-h-extra)], 12)+bezier([(c[0], c[1]-h-extra), (c[0]-(w+extra)*2, c[1]), (c[0], c[1]+h+extra)], 12)[1:-1], col)
        s.rub([(-2, 1.2), *up, (2, 1.2)]); s.rub([(-2, -1.2), *low, (2, -1.2)])
    full = min(1, .35+o)
    for k in range(7):          # lashes
        barb(s, up, .20+.095*k, (.13+.10*math.sin((k+.5)/7*math.pi))*full, .11, back=-.35 if k > 3 else .35)
    lacquer(s, up, .15*full*thin, swell(.45, .60), ink=.022, gold=.11)
    back = low[::-1]
    lacquer(s, back, .085*full*thin, swell(.45, .55), ink=.02, gold=.12)
    return s


def picture(i):
    size, at = (W, H, METRE), (.5, .57)
    if i < 6: return eye(OPEN[i], 1.).paint(*size, at)
    if i < 11: return eye(1-.025*(i-6), .82-.205*(i-6)).paint(*size, at)
    q = (i-11)/4.35                                 # cut: two halves
    out = Image.new('RGBA', (W, H), (*INK, 0)); d = (math.cos(math.radians(CUT)), math.sin(math.radians(CUT))); n = (-d[1], d[0])
    for side in (1, -1):
        s = eye(.90-.25*q, 0, 1-.55*q)
        slide, gap = side*(.10+.26*out_cubic(q)), side*(.03+.10*out_cubic(q))
        move = lambda p: (p[0]+d[0]*slide+n[0]*gap, p[1]+d[1]*slide+n[1]*gap)
        s.laid = [([move(p) for p in poly], col) for poly, col in s.laid]
        # what lies on the other side of the cut goes, and the cut eats into each half
        eat = gap*1.0+side*(.62*smooth(.25, 1, q)**1.3)
        a, b = (n[0]*eat-d[0]*4, n[1]*eat-d[1]*4), (n[0]*eat+d[0]*4, n[1]*eat+d[1]*4)
        line = part([a, b], 0, 1, 160); jag = [(p[0]+n[0]*side*.13*q*(abs(math.sin(k*.42+side))-.5), p[1]+n[1]*side*.13*q*(abs(math.sin(k*.42+side))-.5)) for k, p in enumerate(line)]
        s.rub(jag+[(b[0]-n[0]*side*5, b[1]-n[1]*side*5), (a[0]-n[0]*side*5, a[1]-n[1]*side*5)])
        out.alpha_composite(s.paint(*size, at))
    return out


def build():
    page = Image.new('RGBA', (1024, 2048), (*INK, 0))
    for i in range(16): page.paste(picture(i), (i % 2*W, i//2*H))
    return {'T_AkariBloodEye01': page}
