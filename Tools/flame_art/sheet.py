"""Packs the heat that burn.py rendered into the two flipbooks the game reads as 3D textures, a slice for each frame.

  py Tools/flame_art/sheet.py HEAT        writes Assets/Kage/Content/CoreUI/Fire/flames.png (pyre, row, jet, lick) and flame_burst.png

A slice of flames.png is 512 x 256, 32 of them in 4 columns and 8 rows; flame_burst.png has 32 slices of 192 x 192 in 8 columns. Rows are read from the top. CELLS is the same table as FlameKind in Flames.cs.
"""
import sys
from pathlib import Path
import cv2
import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[2]/'Assets/Kage/Content/CoreUI/Fire'
FRAMES = 32
SLICE = (512,256)
# x, y from the top left of a slice, wide, high
CELLS = dict(pyre=(0,0,144,256), row=(144,0,368,112), jet=(144,112,272,144), lick=(416,112,96,144), burst=(0,0,192,192))


def cell(folder, kind, frame):
    """One frame of a kind at the size it has in the sheet, 0 to 1. Softened by a hair, so that a tone's edge is a clean curve however large it is drawn."""
    _, _, w, h = CELLS[kind]
    raw = cv2.imread(str(Path(folder)/f'{kind}_{frame:02d}.png'),cv2.IMREAD_UNCHANGED).astype(np.float32)/65535
    raw = raw if raw.ndim==2 else raw[...,0]
    heat = cv2.resize(raw,(w,h),interpolation=cv2.INTER_AREA)
    if kind=='row':         # its two ends meet
        heat = cv2.GaussianBlur(np.hstack([heat[:,-8:],heat,heat[:,:8]]),(0,0),.7)[:,8:-8]
    else:
        heat = cv2.GaussianBlur(heat,(0,0),.7)
    y, x = np.indices(heat.shape,dtype=np.float32)
    # nothing at the rim of a cell but what goes on beyond it: below a standing fire, left of the jet, and at both ends of the row
    rim = np.minimum(y,h-1-y if kind=='burst' else 9)/3
    if kind not in ('row',):
        rim = np.minimum(rim,np.minimum(x if kind!='jet' else 9,w-1-x)/3)
    if kind=='jet':
        rim = np.minimum(rim,(h-1-y)/3)
    return heat*np.clip(rim,0,1)


def main(folder):
    OUT.mkdir(parents=True,exist_ok=True)
    w, h = SLICE
    book = np.zeros((8*h,4*w),np.float32)
    for f in range(FRAMES):
        for kind in ('pyre','row','jet','lick'):
            x, y, cw, ch = CELLS[kind]
            top, left = f//4*h, f%4*w
            book[top+y:top+y+ch,left+x:left+x+cw] = cell(folder,kind,f)
    Image.fromarray((np.clip(book,0,1)*255+.5).astype('uint8')).save(OUT/'flames.png',optimize=True)
    _, _, w, h = CELLS['burst']
    book = np.zeros((4*h,8*w),np.float32)
    for f in range(FRAMES):
        book[f//8*h:f//8*h+h,f%8*w:f%8*w+w] = cell(folder,'burst',f)
    Image.fromarray((np.clip(book,0,1)*255+.5).astype('uint8')).save(OUT/'flame_burst.png',optimize=True)
    for p in sorted(OUT.glob('*.png')):
        print(p.name,Image.open(p).size,p.stat().st_size//1024,'KB')


if __name__=='__main__':
    main(sys.argv[1])
