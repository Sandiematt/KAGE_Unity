"""python petal.py <blossomB.stl> <petal out.stl>   the lowest petal of the cut blossom as a clean sheet: its widths, its notch and its curl are measured on Tripo's, its foot, which is hidden in the blossom's heart, runs to a point"""
import sys, numpy as np
b = np.fromfile(sys.argv[1], np.uint8)[84:].reshape(-1, 50)[:, :48].copy().view('<f4').reshape(-1, 12)[:, 3:].reshape(-1, 3).astype(float)
c = (b.max(0)+b.min(0))/2; s = 1.06*max(np.ptp(b[:, 0]), np.ptp(b[:, 2]))/500; px = np.c_[(b[:, 0]-c[0])/s+250, 250-(b[:, 2]-c[2])/s]
k = (px[:, 1] > 330) & (px[:, 1] < 455) & (np.abs(px[:, 0]-228) < 66) & ~((px[:, 0] > 292) & (px[:, 1] < 345)) & ~((px[:, 0] < 160) & (px[:, 1] < 345)); p, y = px[k], b[k, 1]/s
base, tip = np.array([256., 268.]), np.array([226., 447.]); ax = tip-base; n = np.linalg.norm(ax); ax /= n; sd = np.array([-ax[1], ax[0]]); v = (p-base)@ax/n; u = (p-base)@sd/n
hv, W = np.array([0, .06, .14, .3, .5, .65, .8, .92, 1.]), np.array([.02, .09, .17, .29, .37, .39, .36, .27, .18])          # half widths read off the blossom's front picture, the foot drawn on to a point
Q = np.c_[np.ones(len(u)), u, v, u*u, u*v, v*v]; C = np.linalg.lstsq(Q, y/n, rcond=None)[0]; print('curl', C.round(2)); C[0] = C[1] = 0; C[3] = np.clip(C[3], -.6, .6)*1.3; C[5] = np.clip(C[5], -.5, .5); C[2] = -C[5]*.8
N = 26; U, V = np.meshgrid(np.linspace(-1, 1, N), np.linspace(0, 1, N)); g = np.linspace(0, 1, 201); sm = np.convolve(np.pad(np.interp(g, hv, W), 12, 'edge'), np.ones(25)/25, 'valid'); sm[:13] = np.interp(g[:13], hv, W); w = np.interp(V, g, sm); T = 1-.13*np.exp(-(U/.24)**2)-.07*np.abs(U)**2.5
x = U*w; z = V*T; h = C[2]*z+C[3]*x*x*2.2+C[4]*x*z+C[5]*z*z; t = .012; top_ = np.dstack([x, h-t, -z]).reshape(-1, 3); bot = np.dstack([x, h+t, -z]).reshape(-1, 3); f = []
for i in range(N-1):
    for j in range(N-1): a = i*N+j; f += [(a, a+1, a+N), (a+1, a+N+1, a+N)]
nt = N*N; g = [(a, b_, c_) for a, b_, c_ in f]+[(a+nt, c_+nt, b_+nt) for a, b_, c_ in f]; e = list(range(N))+[i*N+N-1 for i in range(1, N)]+[nt-1-i for i in range(1, N)]+[i*N for i in range(N-2, 0, -1)]
for a, b_ in zip(e, e[1:]+e[:1]): g += [(a, a+nt, b_), (b_, a+nt, b_+nt)]
P = np.vstack([top_, bot]); P[:, 2] *= -1; P = P-(P.max(0)+P.min(0))/2; P /= np.linalg.norm(P, axis=1).max(); tr = P[np.array(g)]; r = np.zeros(len(tr), dtype=[('n', '<f4', 3), ('v', '<f4', (3, 3)), ('a', '<u2')]); r['v'] = tr; open(sys.argv[2], 'wb').write(b'\0'*80+np.uint32(len(tr)).tobytes()+r.tobytes()); print(len(tr), np.ptp(P, 0).round(2))
