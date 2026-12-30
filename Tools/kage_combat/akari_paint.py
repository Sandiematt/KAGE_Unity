"""The tables that turn a drawing of Akari's from the paints of phase I into those of II and III, so that one sheet serves every phase (AkariPaint.cs, Kage/Repaint).

  KAGE_OUT=<folder> blender -b --factory-startup --python-exit-code 1 -P render.py -- --character Akari Paint1Rings Paint2Rings Paint3Rings Paint1Mask Paint2Mask Paint3Mask
  py akari_paint.py <folder>          fits them, writes Resources/Kage/AkariPaint.bytes, and prints how far a repainted drawing is from the rendered one

The three renders of a pose differ in nothing but their paints, so every pixel says where its colour goes. A table is a cube of SIZE colours a side, red first, then green,
then blue, four bytes each. Both what it is asked and what it answers are the square root of the linear light, which spreads the dark paints out. Run it again after PAINT or
PHASES of characters/akari.py changed.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.sparse import coo_matrix, diags, identity, kron, vstack
from scipy.sparse.linalg import lsqr

SIZE, SMOOTH = 24, .02
OUT = Path(__file__).resolve().parents[2]/'Assets/Kage/Resources/Kage/AkariPaint.bytes'


def root(srgb):
    c = srgb/255.
    return np.sqrt(np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4))


def srgb(rooted):
    c = np.clip(rooted,0,1)**2
    return 255*np.where(c<=.0031308,c*12.92,1.055*c**(1/2.4)-.055)


def pixels(folder, name):
    return np.asarray(Image.open(folder/f'{name}_00.png').convert('RGBA'),float)


def corners(colors):
    """The eight lattice points round each colour, and the share of each."""
    at = np.clip(colors,0,1)*(SIZE-1)
    low = np.minimum(at.astype(int),SIZE-2)
    part = at-low
    index, share = [], []
    for k in range(8):
        step = np.array([k&1,k>>1&1,k>>2&1])
        cell = low+step
        index.append(cell[:,0]+SIZE*(cell[:,1]+SIZE*cell[:,2]))
        share.append(np.prod(np.where(step,part,1-part),axis=1))
    return np.stack(index,1), np.stack(share,1)


def look_up(table, colors):
    index, share = corners(colors)
    return (table[index]*share[...,None]).sum(1)


def fit(source, target, weight):
    """The table that takes source to target, and bends as little as it can between the paints it knows."""
    n, count = SIZE**3, len(source)
    index, share = corners(source)
    known = coo_matrix((share.ravel()*np.repeat(weight,8),(np.repeat(np.arange(count),8),index.ravel())),(count,n))
    bend, one = diags([1,-2,1],[0,1,2],(SIZE-2,SIZE)), identity(SIZE)
    rows = vstack([known]+[SMOOTH*m for m in (kron(one,kron(one,bend)),kron(one,kron(bend,one)),kron(bend,kron(one,one)))]).tocsr()
    grid = np.stack(np.meshgrid(*[np.linspace(0,1,SIZE)]*3,indexing='ij'),-1)[...,::-1].reshape(-1,3)
    out = np.empty((n,3))
    for c in range(3):          # what a colour is moved by, not what it becomes: where no paint is near, it stays as it is
        out[:,c] = lsqr(rows,np.concatenate([(target-source)[:,c]*weight,np.zeros(rows.shape[0]-count)]),atol=1e-7,btol=1e-7,iter_lim=600)[0]
    return np.clip(grid+out,0,1)


def main(folder):
    tables = b''
    for phase in (2,3):
        a, b = [], []
        for kit in ('Rings','Mask'):
            one, other = pixels(folder,f'Paint1{kit}'), pixels(folder,f'Paint{phase}{kit}')
            solid = (one[...,3]>250)&(other[...,3]>250)
            a.append(one[solid][:,:3]); b.append(other[solid][:,:3])
        a, b = np.concatenate(a), np.concatenate(b)
        found, back, count = np.unique(a.astype(int),axis=0,return_inverse=True,return_counts=True)
        mean = np.stack([np.bincount(back.ravel(),b[:,c])/count for c in range(3)],1)
        table = fit(root(found.astype(float)),root(mean),np.sqrt(count/count.max())+.02)
        table = np.round(table*255)/255
        gone = np.abs(srgb(look_up(table,root(found.astype(float))))-mean).max(1)[back.ravel()]
        print(f'phase {phase}: {len(found)} colours; a repainted pixel is {gone.mean():.1f} of 255 off on average, {np.percentile(gone,95):.0f} at the 95th percentile (unpainted: {np.abs(a-b).max(1).mean():.1f})')
        tables += np.concatenate([np.round(table*255),np.full((SIZE**3,1),255)],1).astype(np.uint8).tobytes()
        for kit in ('Rings','Mask'):
            one = pixels(folder,f'Paint1{kit}')
            shown = one.copy(); shown[...,:3] = srgb(look_up(table,root(one[...,:3].reshape(-1,3)))).reshape(one.shape[:2]+(3,))
            sheet = Image.fromarray(np.concatenate([one,shown,pixels(folder,f'Paint{phase}{kit}')],1).round().astype(np.uint8))
            ground = Image.new('RGBA',sheet.size,(150,132,142,255)); ground.alpha_composite(sheet); ground.convert('RGB').save(folder/f'repaint_{phase}_{kit}.png')
    OUT.write_bytes(tables)
    print(f'{OUT.name}: {len(tables)} bytes. The sheets repaint_*.png show phase 1, repainted, rendered')


if __name__=='__main__':
    main(Path(sys.argv[1]))
