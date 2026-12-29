"""python flowers2d.py <folder of passes> <out folder> blossom|petal   the blossom from four sides in a row, or the petal through one turn, flat and inked"""
import sys, glob, cv2, numpy as np; from ink2d import *
src, out, what = sys.argv[1:4]; P = dict(ink='#1b080f', shade='#a83a58', mid='#e98aa2', light='#fbd3da', gold='#d8b064', heart='#7c1733')
L = np.array([-.45, .5, .74]); L /= np.linalg.norm(L)
def picture(stem, size, scale, line, tone, heart=None):         # scale: pixels of the pass to a pixel of the cell, the same for all sides
    N, Z, m = load(stem); m = alone(m); H, W = m.shape; S = int(size*scale*1.0); N, Z, m = [np.pad(i, [(max(0, S-H)//2+8, max(0, S-H)-max(0, S-H)//2+8), (max(0, S-W)//2+8, max(0, S-W)-max(0, S-W)//2+8)]+([(0, 0)] if i.ndim == 3 else [])) for i in (N, Z, m)]
    H, W = m.shape; y, x = (H-S)//2, (W-S)//2; N, Z, m = N[y:y+S, x:x+S], Z[y:y+S, x:x+S], m[y:y+S, x:x+S]; Y, X = np.mgrid[0:S, 0:S].astype(np.float32); k = scale
    Ns = smooth(N, m, 2*k); Ns /= np.linalg.norm(Ns, axis=-1, keepdims=True)+1e-6; t = Ns@L+tone(X/S-.5, .5-Y/S); m2 = round_(m, .8*k)
    o = np.zeros((S, S, 3), np.float32); o[:] = hexc(P['ink']); o[m] = hexc(P['shade']); o[m & round_(clean(t > .36, int(9*k*k)), 1.1*k)] = hexc(P['mid']); o[m & round_(clean(t > .72, int(9*k*k)), 1.1*k)] = hexc(P['light']); g = np.zeros((S, S), bool)
    if heart:
        r = np.hypot(X/S-.5, Y/S-.5); h_ = m & (r < heart); o[h_] = hexc(P['heart']); g = m & (r < heart*1.7) & round_(clean((smooth(Z, m, .7*k)-smooth(Z, m, 5*k)) < -.012, int(4*k*k)), .5*k); o[g] = hexc(P['gold'])
    ln = round_(clean(edges(smooth(N, m, .7*k), Z, m, .02, .45, max(3, int(line*k) | 1)), int(12*k*k)), .6*k); o[ln & m & ~g] = hexc(P['ink']); a = round_(grow(m2, max(1, round(line*k))), .6*k); o[a & ~m] = hexc(P['ink'])
    return down(o, a, size)
if what == 'blossom':
    stems = [f'{src}/blossom{i}' for i in range(4)]; big = max(max(cv2.imread(s+'_n.png', -1).shape[:2]) for s in stems); sc = big/232
    sheet = np.hstack([picture(s, 256, sc, 2.6, lambda x, y: .55*(np.clip(np.hypot(x, y)*2.2, 0, 1)-.62), .085) for s in stems]); sheet[-16:, :16] = 255          # the white corner: SakuraSprites.White
else:
    stems = [f'{src}/petal{i:02d}' for i in range(24)]; big = max(max(cv2.imread(s+'_n.png', -1).shape[:2]) for s in stems); sc = big/104
    pics = [picture(s, 128, sc, 2.4, lambda x, y: .5*np.clip(y*1.6, -.5, .5)) for s in stems]; sheet = np.vstack([np.hstack(pics[r*6:r*6+6]) for r in range(4)])
cv2.imwrite(f'{out}/sakura_{what}.png', sheet); print(sheet.shape)
