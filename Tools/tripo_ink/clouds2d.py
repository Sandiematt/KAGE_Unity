"""python clouds2d.py <folder of passes> <out folder> <form>[,<form>...]   packs the clouds' maps (light, ink, lightning, cover) into one picture and writes their cells"""
import sys, json, cv2, numpy as np; from ink2d import *
src, out, forms = sys.argv[1], sys.argv[2], sys.argv[3].split(','); SS = 2; ATL = (2048, 2048)
def scallop(b, r):          # an opening with a disc: every bump becomes round, every crease between two stays sharp
    r = max(1, int(r)); k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*r+1, 2*r+1)); q = np.pad(b.astype(np.uint8), r+2); return cv2.morphologyEx(q, cv2.MORPH_OPEN, k)[r+2:-r-2, r+2:-r-2] > 0
def maps(stem, w):          # at SS times the size it is packed at
    N, Z, m = load(stem); p_ = int(m.shape[1]*.03); N, Z, m = [np.pad(i, [(p_, p_), (p_, p_)]+([(0, 0)] if i.ndim == 3 else []), constant_values=v) for i, v in ((N, 0), (Z, Z[~m].max() if (~m).any() else Z.max()), (m, False))]; k = w*SS/m.shape[1]; size = (w*SS, max(8, round(m.shape[0]*k))); rs = lambda i: cv2.resize(i.astype(np.float32), size, interpolation=cv2.INTER_AREA if k < 1 else cv2.INTER_CUBIC)
    m2 = round_(rs(m) > .5, 2.5); m2 = clean(m2, 900); u = w*SS/100; m2 = scallop(m2, u*(3.4 if m2.shape[0] > .45*m2.shape[1] else 2.3)); m2 = clean(m2, int(u*u*60)); N = rs(smooth(N, m, 2)); Zf = rs(np.where(m, Z, Z[m].max())); N /= np.linalg.norm(N, axis=-1, keepdims=True)+1e-6; u = w*SS/100
    # billows: every swelling of the model towards the eye is found with its size (the strongest answer of a difference of two blurs), and painted as a round head, the far ones first. Each has light
    # on its own crown, dark at its own foot, and a pen line round the foot where it stands before the next
    q_ = 4; mS = cv2.resize(m2.astype(np.float32), None, fx=1/q_, fy=1/q_, interpolation=cv2.INTER_AREA) > .5; zS = -cv2.resize(Zf, (mS.shape[1], mS.shape[0]), interpolation=cv2.INTER_AREA); best = []
    for sg in np.array([1.9, 2.6, 3.5, 4.7, 6.2])*u/q_:
        d = (smooth(zS, mS, sg)-smooth(zS, mS, sg*1.6))/sg; r = int(sg*1.4); pk = (cv2.dilate(d.astype(np.float32), cv2.getStructuringElement(2, (2*r+1, 2*r+1))) <= d+1e-9) & mS & (d > 0); best += [(d[y, x], x*q_, y*q_, sg*q_*4., zS[y, x]) for y, x in np.argwhere(pk)]
    best.sort(reverse=True); cut_ = np.quantile([b_[0] for b_ in best], .3); heads = []
    for g_, x, y, r, z in best:
        if g_ > cut_ and all(np.hypot(x-X_, y-Y_) > (.5*(r+R_)) for X_, Y_, R_, _ in heads): heads.append((x, y, r, z))
    free = mS.copy(); yS, xS = np.mgrid[0:free.shape[0], 0:free.shape[1]].astype(np.float32)*q_
    for x, y, r, _ in heads: free[np.hypot(xS-x, yS-y) < r*.95] = False
    for _ in range(70):          # what no head covers yet gets heads as large as the room allows, so the whole cloud is billows
        d = cv2.distanceTransform(np.pad(free, 1).astype(np.uint8), 2, 5)[1:-1, 1:-1]; y, x = np.unravel_index(d.argmax(), d.shape); r = d[y, x]*q_
        if r < u*1.7: break
        R_ = min(max(r*1.6, u*3.), u*14); heads.append((x*q_, y*q_, R_, zS[y, x])); free[np.hypot(xS-x*q_, yS-y*q_) < R_*.92] = False
    heads.sort(key=lambda q: q[3]+.018*(q[1]/size[1]));          # far ones first; at one depth the lower one lies in front
    S = smooth(N, m2, u*1.1); S /= np.linalg.norm(S, axis=-1, keepdims=True)+1e-6; L = np.array([-.42, .3, .86]); L /= np.linalg.norm(L)
    nl = S@L; lum = np.where(nl > .1, .0, -.6)+.25*nl; pen = np.zeros(m2.shape, np.float32); wob = smooth(N[..., 0]+N[..., 2], m2, u*1.0)*.13
    for x, y, r, _ in heads:
        k_ = int(r*1.6)+2; w0 = (slice(max(0, int(y)-k_), int(y)+k_), slice(max(0, int(x)-k_), int(x)+k_)); yy, xx = np.mgrid[w0[0].start:min(size[1], w0[0].stop), w0[1].start:min(size[0], w0[1].stop)].astype(np.float32)
        rr = np.hypot((xx-x)/1.12, yy-y)/r*(1+wob[w0]*.35); own = ((y-yy)*.92+(x-xx)*.38)/r; i = (rr < 1) & m2[w0]; lum[w0][i] = (own+wob[w0])[i]; w_ = u*.2*np.clip(.62-own, 0, 1.3)/r; pen[w0][i] = (np.abs(rr-1+w_) < w_)[i]
    tone = lambda t, r_, small: round_(clean(scallop((lum > t) & m2, u*r_), int(u*u*small)), u*.15) & m2
    one, two = tone(-.16, .8, 14), tone(.5, .5, 9); two &= cv2.erode(one.astype(np.uint8), np.ones((3, 3), np.uint8), iterations=max(1, int(u*.18))) > 0; pen = pen > .5
    ramp = lambda b: np.clip(.5+(cv2.distanceTransform(b.astype(np.uint8), 2, 5)-cv2.distanceTransform((~b).astype(np.uint8), 2, 5))/(u*.7), 0, 1)
    light = np.maximum(np.minimum(.36+(ramp(one)-.5)*.5, .56), .66+(ramp(two)-.5)*.84)          # the shader cuts at .36 and .66: there its edges are these shapes'
    # lightning from behind: first where the cloud is thin (its edge), then in what looks down, last through its heart
    d = cv2.distanceTransform(m2.astype(np.uint8), cv2.DIST_L2, 5)/u; edge = np.exp(-d/2.1); down_ = np.clip(-S[..., 2]*.6+.35, 0, 1)*np.exp(-d/16)
    fold = smooth(np.clip((smooth(Zf, m2, u*.5)-smooth(Zf, m2, u*2.4))*9, 0, 1), m2, u*.3)
    glow = np.clip(np.maximum(edge, .15+.6*down_+.28*fold), 0, 1); glow = smooth(glow, m2, u*.6); glow = np.maximum(glow, edge)
    ln = round_(clean(pen, int(u*u*.8)), u*.1) & m2
    a = round_(grow(m2, max(2, int(u*.3))), 1.6); g = a & ~m2 | ln
    fill = lambda i, v: np.where(m2, i, v); px = np.dstack([fill(glow, 1), g*1., fill(light, 0), a*1.]).astype(np.float32)       # B G R A for cv2
    return px
pad = 24; cells, x, y, row = [], pad, pad, 0; atlas = np.zeros((ATL[1], ATL[0], 4), np.float32); atlas[..., 1] = 1; spec = []
for f in forms:
    name, w = f.split(':'); w = int(w); px = maps(f'{src}/{name}', w); H = px.shape[0]//SS; spec.append((name, w, H, px))
for name, w, H, px in sorted(spec, key=lambda s: -s[2]):
    if x+w+pad > ATL[0]: x, y, row = pad, y+row+pad*2, 0
    small = cv2.resize(px, (w, H), interpolation=cv2.INTER_AREA); assert y+H+pad <= ATL[1], f'{name}: the picture is full at {y+H}'
    atlas[y:y+H, x:x+w] = small; aa = small[..., 3]; under = []
    for i in range(33):
        c = aa[:, min(w-1, max(0, round(i/32*(w-1))-2)):round(i/32*(w-1))+3].max(1); r = np.flatnonzero(c > .5); under.append(round(1-(r[-1]+1)/H, 3) if len(r) else 1.)
    b = 6; cells.append(dict(name=name, x=(x-b)/ATL[0], y=1-(y+H+b)/ATL[1], w=(w+2*b)/ATL[0], h=(H+2*b)/ATL[1], aspect=round((w+2*b)/(H+2*b), 4), under=under)); x += w+pad*2; row = max(row, H)
used = min(ATL[1], int(np.ceil((y+row+pad)/4)*4)); order = {f.split(':')[0]: i for i, f in enumerate(forms)}; cells.sort(key=lambda c: order[c['name']])
if used <= ATL[1]//2: used = ATL[1]//2; atlas = atlas[:used]; [c.update(y=1-(1-c['y'])*2, h=c['h']*2) for c in cells]
for c in cells: [c.update({k: round(c[k], 6)}) for k in 'xywh']
cv2.imwrite(out+'/storm_clouds.png', (atlas*255).round().clip(0, 255).astype(np.uint8)); open(out+'/storm_clouds_cells.json', 'w').write(json.dumps(dict(forms=cells), indent=1)); print(atlas.shape, 'rows used', used, [(c['name'], c['aspect']) for c in cells])
