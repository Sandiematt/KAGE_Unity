"""Full cherry blossoms, half open ones and buds, each a small picture (BGRA, 0 to 255, colour times alpha): five broad notched petals bent over one another, with the proportions of the Tripo petal
(Sakura_Petal.stl: 1.24 times as long as wide, notched, cupped by a sixth of its length), turned to any side. `python blossoms.py out.png` lays the set out on one sheet."""
import cv2, numpy as np
hexc = lambda h: np.array([int(h[i:i+2], 16) for i in (5, 3, 1)], np.float32)
RIM, PALE, ROSE, DEEP, HEART, LINE, GOLD, CALYX = map(hexc, ('#ffe9ec', '#fbc6d1', '#f08ea6', '#cf4a6d', '#9c1f45', '#a5365a', '#f2c879', '#5a1a30'))
def turn(rx, ry, rz):
    a, b, c = np.radians([rx, ry, rz]); ca, sa, cb, sb, cc, sc = np.cos(a), np.sin(a), np.cos(b), np.sin(b), np.cos(c), np.sin(c)
    return np.array([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]) @ np.array([[1, 0, 0], [0, ca, -sa], [0, sa, ca]]) @ np.array([[cc, -sc, 0], [sc, cc, 0], [0, 0, 1]])
def petal(rng, lift, wide):
    """A sheet of points: along it 0 at the heart to 1, across it -1 to 1. x out, y across, z to the eye."""
    n, k = 26, 17; u = np.linspace(0, 1, n)[:, None]; v = np.linspace(-1, 1, k)[None]; w = wide*np.sin(np.pi*np.clip(u, 0, 1)**.78*.86+.05)**.72
    notch = .13*np.exp(-(v/.23)**2)*np.clip((u-.55)/.45, 0, 1)**2; round_ = .10*np.abs(v)**2.6*u; x = u*(1-notch-round_)+.05; y = v*w*.5
    z = lift*u**1.5+.17*(v*v)*np.sin(np.pi*u)+.035*np.sin(3.1*v+rng.uniform(0, 6))*u
    return np.stack([x, y*1.0+0*u, z], -1)
def blossom(size, rx, ry, rz, open_=1.0, seed=0):
    rng = np.random.default_rng(seed); S = size*4; o = np.zeros((S, S, 3), np.float32); a = np.zeros((S, S), np.float32); R = turn(rx, ry, rz); c = S/2; k = S*.44; cells = []; outlines = []
    L = np.array([-.45, .55, .70]); L /= np.linalg.norm(L)
    for i in range(5):
        t = i*2*np.pi/5+rng.normal(0, .07); P = petal(rng, .20+(1-open_)*1.05+rng.normal(0, .05), .98+rng.normal(0, .05)); s = 1-(1-open_)*.12+rng.normal(0, .03); ct, st = np.cos(t), np.sin(t); q = P*s
        if open_ < 1: q = q*np.array([.45+.55*open_, 1, 1])
        q = np.stack([q[..., 0]*ct-q[..., 1]*st, q[..., 0]*st+q[..., 1]*ct, q[..., 2]+.012*i], -1) @ R.T
        n = np.cross(q[1:, :-1]-q[:-1, :-1], q[:-1, 1:]-q[:-1, :-1]); n /= np.linalg.norm(n, axis=-1, keepdims=True)+1e-9; n *= np.where(n[..., 2:] < 0, -1, 1); light = n@L; depth = q[..., 2].mean()
        u = np.linspace(0, 1, q.shape[0]); v = np.linspace(-1, 1, q.shape[1]); pts = np.stack([c+q[..., 0]*k, c-q[..., 1]*k], -1); cells.append((depth, i, pts, light, u, v))
    for depth, i, pts, light, u, v in sorted(cells, key=lambda d: d[0]):
        edge = np.concatenate([pts[:, 0], pts[-1], pts[::-1, -1]]).round().astype(np.int32); mask = np.zeros((S, S), np.uint8)
        for r in range(pts.shape[0]-1):
            for j in range(pts.shape[1]-1):
                f = u[r]; g = 1.0*(f > .80)+0*f; tone = light[r, j]*.62+.50*f-.10*abs(v[j])
                col = DEEP if f < .16 else ROSE if tone < .50 else PALE if tone < .86 else RIM
                quad = np.array([pts[r, j], pts[r, j+1], pts[r+1, j+1], pts[r+1, j]]).round().astype(np.int32); cv2.fillConvexPoly(o, quad, col.tolist()); cv2.polylines(o, [quad], True, col.tolist(), 1); cv2.fillConvexPoly(mask, quad, 1)
        mask = cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((3, 3), np.uint8)); w = max(1, round(S*.011))
        for j in (4, 8, 12): cv2.polylines(o, [pts[2:19 if j == 8 else 14, j].round().astype(np.int32)], False, (ROSE*.45+DEEP*.55).tolist(), max(1, w//2), cv2.LINE_AA)      # its veins
        cv2.polylines(o, [edge], False, LINE.tolist(), w, cv2.LINE_AA); line = np.zeros((S, S), np.uint8); cv2.polylines(line, [edge], False, 1, w); a = np.maximum(a, np.maximum(mask, line))
    heart = (np.array([[0, 0, .06]]) @ R.T)[0]; h = (int(c+heart[0]*k), int(c-heart[1]*k)); face = max(.35, abs(R[2, 2]))
    if open_ > .7 and R[2, 2] > 0:
        cv2.ellipse(o, h, (round(S*.062), round(S*.062*face)), 0, 0, 360, HEART.tolist(), -1, cv2.LINE_AA)
        for i in range(11):
            t = i*2*np.pi/11+rng.normal(0, .12); d = np.array([np.cos(t)*.25, np.sin(t)*.25, .19])*rng.uniform(.8, 1.12) @ R.T; e = (int(c+d[0]*k), int(c-d[1]*k)); cv2.line(o, h, e, HEART.tolist(), max(1, round(S*.007)), cv2.LINE_AA); cv2.circle(o, e, max(1, round(S*.013)), GOLD.tolist(), -1, cv2.LINE_AA)
    r = cv2.resize(np.dstack([o*a[..., None], a*255]), (size, size), interpolation=cv2.INTER_AREA); return r
def bud(size, seed=0, half=False):
    """A bud with its calyx, the stalk end at the bottom middle."""
    rng = np.random.default_rng(seed); S = size*4; o = np.zeros((S, S, 3), np.float32); a = np.zeros((S, S), np.uint8); c = S//2; t = np.linspace(0, 2*np.pi, 60)
    w = .25 if not half else .33; p = np.stack([c+np.sin(t)*S*w*(1-.22*np.cos(t)), S*.40-np.cos(t)*S*.30], -1).round().astype(np.int32); cv2.fillPoly(o, [p], ROSE.tolist(), cv2.LINE_AA); cv2.fillPoly(a, [p], 1)
    q = np.stack([c-S*.05+np.sin(t)*S*w*.55, S*.35-np.cos(t)*S*.21], -1).round().astype(np.int32); cv2.fillPoly(o, [q], PALE.tolist(), cv2.LINE_AA)
    for d in (-.10, .08): cv2.ellipse(o, (int(c+d*S), int(S*.44)), (int(S*.10), int(S*.25)), 8*d*10, 200, 330, DEEP.tolist(), max(1, S//60), cv2.LINE_AA)
    cv2.polylines(o, [p], True, LINE.tolist(), max(1, S//45), cv2.LINE_AA); k = np.array([[c-S*.13, S*.62], [c, S*.78], [c+S*.13, S*.62], [c+S*.07, S*.70], [c, S*.60], [c-S*.07, S*.70]]).round().astype(np.int32); cv2.fillPoly(o, [k], CALYX.tolist(), cv2.LINE_AA); cv2.fillPoly(a, [k], 1)
    cv2.line(o, (c, int(S*.72)), (c, S), CALYX.tolist(), max(2, S//22), cv2.LINE_AA); cv2.line(a, (c, int(S*.72)), (c, S), 1, max(2, S//22)); return cv2.resize(np.dstack([o*a[..., None].astype(np.float32), a.astype(np.float32)*255]), (size, size), interpolation=cv2.INTER_AREA)
SIDES = [(0, 0), (12, 14), (-16, 10), (20, -18), (-10, -24), (34, 8), (-38, -6), (8, 40), (-14, -42), (48, 20), (-50, 14), (26, -44)]
def full(size): return [blossom(size, rx, ry, 72*((i*.37) % 1), 1.0, i) for i, (rx, ry) in enumerate(SIDES)]
def halves(size): return [blossom(size, rx, ry, 72*((i*.61) % 1), .42, 40+i) for i, (rx, ry) in enumerate(((62, 0), (70, 25), (58, -28), (74, 8)))]
if __name__ == '__main__':
    import sys; s = 230; tiles = full(s)+halves(s)+[bud(s, 1), bud(s, 2, True)]; sheet = np.zeros((s*3, s*6, 3), np.float32); sheet[:] = hexc('#6a2a4c')
    for i, t in enumerate(tiles): y, x = i//6*s, i % 6*s; sheet[y:y+s, x:x+s] = sheet[y:y+s, x:x+s]*(1-t[..., 3:]/255)+t[..., :3]
    cv2.imwrite(sys.argv[1], sheet)
