"""python branch2d.py <folder of passes> <out folder>   the flowering branch, flat and inked. The table says where its blossoms and buds are in the picture of this one model (950 px wide)."""
import sys, cv2, numpy as np; from ink2d import *
N, Z, m = load(sys.argv[1]+'/branchF'); H, W = m.shape; K = W/950; Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
B = [(273,92,52),(335,98,54),(387,130,47),(250,150,45),(357,237,40),(405,228,45),(465,250,41),(407,290,47),(648,182,45),(588,242,46),(655,252,53),(695,288,45),(802,295,49),(860,265,45),(872,320,46),(835,350,50),(547,465,52),(595,492,45),(515,522,41),(318,612,43),(420,620,49),(372,658,48),(865,565,53),(748,607,45),(805,580,41),(803,635,49)]
D = [(197,216,18),(220,232,18),(250,228,18),(348,335,18),(373,345,18),(675,331,18),(808,427,19),(835,422,17),(860,408,18),(564,566,18),(595,566,18),(405,723,19),(434,716,18),(463,705,19),(455,660,18),(835,710,17),(855,725,18),(880,710,18)]
c = cv2.imread(sys.argv[1]+'/branchF_c.png', -1).astype(np.float32)/65535; score, thick = c[..., 2], c[..., 1]*.2
rad = np.full(m.shape, 9, np.float32); 
for x, y, r in B: rad = np.minimum(rad, np.hypot(X-x*K, Y-y*K)/(r*K))
bud = np.zeros(m.shape, bool)
for x, y, r in D: bud |= np.hypot(X-x*K, Y-y*K) < r*K
petal = m & (rad < 1) & ((score > .12) | (thick < .03) | (rad < .55)); petal = clean(petal, 500) & m; bud &= m & ~petal; heart = petal & (rad < .235); wood = m & ~petal & ~bud
Ns = smooth(N, m, 2.2); Ns /= np.linalg.norm(Ns, axis=-1, keepdims=True)+1e-6; L = np.array([-.45, .5, .74]); L /= np.linalg.norm(L); lit = Ns@L
# petals: darker towards the heart; wood: ink with one lighter plane
t = lit+.55*(np.clip(rad, 0, 1)-.62); bands = [round_(clean(t > v, 260), 3) for v in (.36, .72)]; m2 = round_(m); heart = round_(heart); wl = smooth(lit, m, 3)
P = dict(ink='#1b080f', shade='#a83a58', mid='#e98aa2', light='#fbd3da', wood='#2c1218', wood2='#57252a', gold='#d8b064', heart='#7c1733', bud='#c8405f', bud2='#f09cb0')
o = np.zeros((H, W, 3), np.float32); o[:] = hexc(P['ink'])
o[petal] = hexc(P['shade']); o[petal & bands[0]] = hexc(P['mid']); o[petal & bands[1]] = hexc(P['light'])
o[heart] = hexc(P['heart']); dots = heart & round_(clean(wl > .62, 60)); o[dots] = hexc(P['gold'])
o[bud] = hexc(P['bud']); o[bud & round_(wl > .62)] = hexc(P['bud2'])
o[wood] = hexc(P['wood']); w2 = round_(clean(wl > .5, 300), 3); o[wood & w2] = hexc(P['wood2']); rim = wood & (Ns[..., 2] > .62) & ~(Ns[..., 1] > .74); o[round_(clean(rim, 300), 2.6) & wood] = hexc(P['gold'])
lines = edges(smooth(N, m, 1.1), Z, m, .012, .55, 5); cls = np.zeros(m.shape, np.uint8); cls[petal] = 1; cls[bud] = 2; cb = np.zeros(m.shape, bool); g = cv2.morphologyEx(cls, cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)) > 0
o[round_(clean(lines | grow(g & m, 2), 120), 1.7) & m & ~dots] = hexc(P['ink'])
a = round_(grow(m2, 5)); o[a & ~m] = hexc(P['ink'])
r = down(o, a, 1200); cv2.imwrite(sys.argv[2]+'/sakura_branch.png', r); print(r.shape)
