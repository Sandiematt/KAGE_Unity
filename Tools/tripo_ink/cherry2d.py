"""python cherry2d.py <folder>/<name> <out.png> [height]   the bare tree of tree_passes.py in ink, and in flower.
Its thin boughs are found by how thick the picture is there, finer twigs grow on from their ends, and single blossoms (blossoms.py) sit along all of it: deep ones behind the wood, light ones before it,
buds at the tips, a few fallen on the rock. The strong boughs stay bare, so the drawing of the tree shows through its flowers."""
import sys, cv2, numpy as np; from ink2d import *; from blossoms import full, halves, bud; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import dijkstra
stem, out, *rest = sys.argv[1:]; tall = int(rest[0]) if rest else 1500; rng = np.random.default_rng(12)
N, Z, m = load(stem); K = m.shape[0]/2400; px = lambda v: max(1, round(v*K)); T, S = px(150), px(140)          # room for the flowers that stand out over the wood: above it, and to either side
room = lambda im, v=0: np.pad(im, ((T, px(12)), (S, S))+((0, 0),)*(im.ndim-2), constant_values=v); N, Z, m = room(N), room(Z, 6), room(m); H, W = m.shape
Y = (np.arange(H)[:, None]-T)*np.ones((1, W)); X = (np.arange(W)[None]-S)*np.ones((H, 1)); rd = lambda k: room(cv2.imread(f'{stem}_{k}.png', -1).astype(np.float32)/65535)
albedo = rd('c')[..., :3].mean(-1); sun, open_ = rd('l')[..., 1], rd('o')[..., 1]; INK = hexc('#1a0911')
# ---- the wood and the rock
L = np.array([-.55, .42, .72]); L /= np.linalg.norm(L); Ns = smooth(N, m, 1.8*K); Ns /= np.linalg.norm(Ns, axis=-1, keepdims=True)+1e-6
v = smooth(Ns@L, m, 1.6*K)*.50+.26*smooth(sun, m, 3*K)+.34*smooth(open_, m, 3*K)-.10; ground = Y > 1880*K
grain = smooth(albedo, m, 1.0)/np.maximum(smooth(albedo, m, 9*K), 1e-3)-1; v += np.clip(grain, -.35, .35)*np.where(ground, .14, .30)                  # its own bark, as light and dark strokes
o = np.zeros((H, W, 3), np.float32); o[:] = INK
def planes(mask, tones):
    for t, c, n in tones: o[mask & round_(clean(v > t, n), 1.1*K)] = hexc(c)
o[m] = hexc('#260e19'); planes(m & ~ground, ((.30, '#43202a', 60), (.50, '#6b3a40', 60), (.70, '#9a6260', 70))); planes(m & ground, ((.30, '#40212f', 80), (.52, '#6a4050', 90), (.76, '#94677a', 90)))
rim = clean(m & (Ns[..., 0] < -.70) & (Ns[..., 2] > -.35) & (sun > .10), 60); o[m & round_(rim, 1.2*K)] = hexc('#dc929e'); o[m & ground & round_(rim, 1.2*K)] = hexc('#a5687c')
cracks = clean((grain < -.17) & m, 40); lines = edges(smooth(N, m, 1.1*K), Z, m, .010, .42, 3); D = cv2.distanceTransform(m.astype(np.uint8), cv2.DIST_L2, 5)
o[m & (D > 9*K) & round_(clean(lines | cracks, 90), 1.0)] = hexc('#1a0911')
thick = cv2.dilate(D, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*px(16)+1,)*2)); crown = m & ((Y < 1560*K) | (X < 1150*K))
# ---- how far each place is from the root, along the wood: which way is outwards
q = 6; small = cv2.resize(m.astype(np.uint8), (W//q, H//q), interpolation=cv2.INTER_AREA) > 0; ids = -np.ones(small.shape, int); ys, xs = np.nonzero(small); ids[ys, xs] = np.arange(len(ys)); I, J, C = [], [], []
for dy, dx, c in ((0, 1, 1), (1, 0, 1), (1, 1, 1.41), (1, -1, 1.41)):
    a = ids[max(0, -dy):small.shape[0]-dy, max(0, -dx):small.shape[1]-max(0, dx)]; b = ids[dy:, max(0, dx):small.shape[1]-max(0, -dx)]; k = (a >= 0) & (b >= 0); I += [a[k]]; J += [b[k]]; C += [np.full(k.sum(), c)]
I, J, C = map(np.concatenate, (I, J, C)); near = np.argmin(np.hypot(ys-(1800*K+T)/q, xs-(1760*K+S)/q)); root = ids[ys[near], xs[near]]
far = dijkstra(coo_matrix((C, (I, J)), (len(ys),)*2), directed=False, indices=root); F = np.full(small.shape, -1.0); F[ys, xs] = np.where(np.isfinite(far), far, -1)
def onward(y, x, r=11):
    cy, cx = int(y/q), int(x/q); y0, x0 = max(0, cy-r), max(0, cx-r); w = F[y0:cy+r+1, x0:cx+r+1]
    if w.size == 0 or w.max() <= 0: return None
    here = F[max(0, cy-1):cy+2, max(0, cx-1):cx+2].max(); w = np.where((w > 0) & (np.abs(w-here) < r*1.8), w, -1); i = np.unravel_index(np.argmax(w), w.shape); d = np.array([i[1]+x0-cx, i[0]+y0-cy], float); n = np.hypot(*d); return (d/n, w.max()-here) if n > 0 else None
def places(pts, step):
    grid = {}; got = []
    for i in rng.permutation(len(pts)):
        y, x = pts[i]; g = (int(y//step), int(x//step))
        if any((y-b)**2+(x-d)**2 < step*step for gy in (-1, 0, 1) for gx in (-1, 0, 1) for b, d in grid.get((g[0]+gy, g[1]+gx), ())): continue
        grid.setdefault(g, []).append((y, x)); got.append((y, x))
    return got
ridge = crown & (D >= cv2.dilate(D, np.ones((5, 5), np.uint8))-.6) & (D > 1.5) & (thick < 17*K); spine = np.argwhere(ridge)
# ---- finer twigs, on from the ends and out of the sides
twigs = []
def grow_twig(y, x, d, length, w, depth=0):
    a = np.arctan2(d[1], d[0]); p = np.array([x, y], float); pts = [p.copy()]; step = 9*K; bend = rng.normal(0, .035); n = max(3, int(length/step))
    for i in range(n):
        a += bend+rng.normal(0, .10)+(.012 if np.cos(a) < 0 else -.012)*0; p = p+step*np.array([np.cos(a), np.sin(a)]); pts.append(p.copy())
        if depth < 2 and i > 1 and rng.random() < (.17 if depth == 0 else .10): s = rng.choice([-1, 1]); b = a+s*rng.uniform(.5, .95); grow_twig(p[1], p[0], (np.cos(b), np.sin(b)), length*(1-i/n)*rng.uniform(.5, .8)+20*K, w*.7, depth+1)
    twigs.append((np.array(pts), w))
ends = 0
for y, x in places(spine, 34*K):
    way = onward(y, x)
    if way is None: continue
    d, more = way; tip = more < 3.5
    if tip: ends += 1; [grow_twig(y, x, (np.cos(t), np.sin(t)), rng.uniform(80, 190)*K, 5.4*K) for t in np.arctan2(d[1], d[0])+rng.normal(0, .42, rng.integers(1, 3))]
    elif rng.random() < .33: t = np.arctan2(d[1], d[0])+rng.choice([-1, 1])*rng.uniform(.55, 1.15); grow_twig(y, x, (np.cos(t), np.sin(t)), rng.uniform(60, 150)*K, 4.6*K)
fine = np.zeros((H, W), np.uint8)
for p, w in twigs:
    for i in range(len(p)-1): cv2.line(fine, tuple((p[i]*8).astype(int).tolist()), tuple((p[i+1]*8).astype(int).tolist()), 255, max(2, round(w*(1-.72*i/len(p)))), cv2.LINE_AA, 3)
print(len(twigs), 'twigs,', ends, 'ends')
# ---- what is laid down, from the back to the front
A = np.zeros((H, W), np.float32)
def over(rgb, al, s): o[s] = o[s]*(1-al[..., None])+rgb; A[s] = np.maximum(A[s], al)
bank = {}
def tile(kind, size):
    size = int(round(size/8)*8); size = max(16, size)
    if (kind, size) not in bank: bank[kind, size] = full(size) if kind == 'full' else halves(size) if kind == 'half' else [bud(size, 1), bud(size, 2, True)]
    return bank[kind, size]
def lay(y, x, kind, size, tint, turn=None, pick=None):
    t = tile(kind, size*K); t = t[rng.integers(len(t)) if pick is None else pick]; n = t.shape[0]; a = rng.uniform(0, 360) if turn is None else turn; anchor = (n/2, n/2) if kind != 'bud' else (n/2, n-1)
    M = cv2.getRotationMatrix2D(anchor, a, 1); big = int(n*1.5); M[:, 2] += big/2-np.array(anchor); r = cv2.warpAffine(t, M, (big, big), flags=cv2.INTER_LINEAR); y0, x0 = int(y-big/2), int(x-big/2)
    ya, xa, yb, xb = max(0, y0), max(0, x0), min(H, y0+big), min(W, x0+big)
    if ya >= yb or xa >= xb: return
    r = r[ya-y0:yb-y0, xa-x0:xb-x0]; al = np.clip(r[..., 3]/255, 0, 1); c = r[..., :3]; deep, k = tint; c = c+(al[..., None]*hexc('#fff3f3')-c)*max(0, -k)*(c[..., 2:]/255 > .72*al[..., None]); k = max(0, k); over(c*(1-k)+al[..., None]*deep*k*.62+c*deep/255*k*.55, al, (slice(ya, yb), slice(xa, xb)))
along = [tuple(p) for p in spine[::3]]+[(p[1], p[0]) for t, _ in twigs for p in t[1:]]; along = np.array([p for p in along if 0 <= p[0] < H and 0 <= p[1] < W])
spots = places(along, 47*K); rng.shuffle(spots); PLUM = hexc('#7d2450'); WARM = hexc('#c2406c'); tree = o.copy(); o[:] = INK
heavy = cv2.boxFilter(((thick > 20*K) & m).astype(np.float32), -1, (px(70),)*2); reach = cv2.GaussianBlur(cv2.resize(((ridge | (fine > 0))).astype(np.float32), (W//4, H//4), interpolation=cv2.INTER_AREA), (0, 0), 26*K); reach = cv2.resize(reach/reach.max(), (W, H)); at = lambda im, y, x: im[min(H-1, max(0, int(y))), min(W-1, max(0, int(x)))]
back = [(y+rng.normal(0, 26*K), x+rng.normal(0, 26*K)) for y, x in places(along, 60*K) if at(reach, y, x) > .30]
for y, x in back: lay(y, x, 'full', rng.uniform(80, 112), (PLUM, rng.uniform(.60, .85)))
twig = fine.astype(np.float32)/255; over(INK*twig[..., None]*1.0, twig, (slice(None), slice(None))); solid = grow(round_(m, 1.0), px(3)).astype(np.float32); solid = cv2.GaussianBlur(solid, (0, 0), .8); wood = np.where(m[..., None], tree, INK); o[:] = o*(1-solid[..., None])+wood*solid[..., None]; A = np.maximum(A, solid)
front = [(y+rng.normal(0, 15*K), x+rng.normal(0, 15*K)) for y, x in spots]; front = [p for p in front if at(heavy, *p) < .20 and rng.random() < .55+.75*at(reach, *p)]
for y, x in sorted(front, key=lambda p: rng.random()): r = at(reach, y, x); lay(y, x, 'half' if rng.random() < .10 else 'full', rng.uniform(74, 100)+16*r, (WARM, float(np.clip(rng.normal(.04+.30*r-.16*(y-T > 1000*K), .20), -.55, .58))))
buds = 0
for p, w in twigs:
    d = p[-1]-p[-3 if len(p) > 3 else 0]; a = np.degrees(np.arctan2(-d[1], d[0]))-90
    if rng.random() < .85: lay(p[-1][1], p[-1][0], 'bud', rng.uniform(40, 56), (WARM, 0), a+rng.normal(0, 14)); buds += 1
    for i in range(2, len(p)-1, 3):
        if rng.random() < .22: lay(p[i][1], p[i][0], 'bud', rng.uniform(34, 46), (WARM, 0), a+rng.choice([-1, 1])*rng.uniform(35, 70)); buds += 1
floor = np.argwhere(m & (Y > 1870*K) & (Y < 2080*K) & (Ns[..., 2] > .80) & (open_ > .55)); fell = places(floor, 96*K)[:9]
for y, x in fell: lay(y, x, 'full', rng.uniform(56, 78), (WARM, .12), pick=int(rng.choice([9, 10])), turn=rng.uniform(-20, 20))
print(len(back), 'behind,', len(front), 'before,', buds, 'buds,', len(fell), 'fallen')
a = A > .5; a = np.maximum(A, 0); hh, ww = tall, round(W*tall/H/4)*4; print('the model lies in it at', round(S/W, 4), round(T/H, 4), 'and is', round((W-2*S)/W, 4), round((H-T-px(12))/H, 4), 'of it'); al = cv2.resize(a, (ww, hh), interpolation=cv2.INTER_AREA); C = cv2.resize(o*a[..., None], (ww, hh), interpolation=cv2.INTER_AREA)
cv2.imwrite(out, np.dstack([np.where(al[..., None] > 1e-3, C/np.maximum(al, 1e-3)[..., None], hexc('#7d2450')), al*255]).round().clip(0, 255).astype(np.uint8)); print(hh, ww)
