"""Flat cel tones and an ink contour from camera-space normals and depth (passes.py). The two-band shading and contour of the sprite tools, done on the picture."""
import cv2, numpy as np
hexc = lambda h: np.array([int(h[i:i+2], 16) for i in (5, 3, 1)], np.float32)
def load(stem):
    n = cv2.imread(stem+'_n.png', -1).astype(np.float32)/65535; z = cv2.imread(stem+'_z.png', -1).astype(np.float32)/65535
    a = n[..., 3]; m = a > .5; N = (n[..., 2::-1]*2-1); N[..., 1] *= -1        # x right, y to the eye, z up
    return N, 6-2*z[..., 0], m
def smooth(img, m, k):      # blur inside the shape only
    m = m.astype(np.float32); s = cv2.GaussianBlur(m, (0, 0), k)+1e-6; im = img if img.ndim == 3 else img[..., None]
    o = np.dstack([cv2.GaussianBlur(im[..., i]*m, (0, 0), k)/s for i in range(im.shape[2])]); return o if img.ndim == 3 else o[..., 0]
def edges(N, Z, m, jump, bend, w):          # where one form stands before another (depth), or meets it in a fold (normals)
    e = np.zeros(m.shape, bool)
    for dy, dx in ((0, 1), (1, 0), (1, 1), (1, -1)):
        q = lambda im, s: np.roll(im, (s*dy, s*dx), (0, 1)); both = m & q(m, 1) & q(m, -1)
        e |= both & (np.abs(q(Z, 1)+q(Z, -1)-2*Z) > jump); e |= both & (np.sum(q(N, 1)*q(N, -1), -1) < bend)
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (w, w)); return cv2.dilate(e.astype(np.uint8), k) > 0
def clean(b, n):          # drops specks and pinholes smaller than n pixels
    for v in (True, False):
        c, lab, st, _ = cv2.connectedComponentsWithStats((b == v).astype(np.uint8), connectivity=4); small = np.flatnonzero(st[:, 4] < n); b = np.where(np.isin(lab, small[small > 0]), not v, b)
    return b
def grow(m, r): return cv2.dilate(m.astype(np.uint8), cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*r+1, 2*r+1))) > 0
def down(rgb, a, w):       # colour weighted by alpha, so no dark or light fringe; what is clear keeps the ink's colour
    h = round(rgb.shape[0]*w/rgb.shape[1]); A = cv2.resize(a.astype(np.float32), (w, h), interpolation=cv2.INTER_AREA); C = cv2.resize(rgb*a[..., None], (w, h), interpolation=cv2.INTER_AREA)
    return np.dstack([np.where(A[..., None] > 1e-3, C/np.maximum(A, 1e-3)[..., None], hexc('#1d0a10')), A*255]).round().clip(0, 255).astype(np.uint8)
def round_(b, k=2.2): return cv2.GaussianBlur(b.astype(np.float32), (0, 0), k) > .5       # a mask with its stair-steps taken out
def alone(m): c, lab, st, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8), connectivity=4); return lab == 1+np.argmax(st[1:, 4])       # the largest piece only
