"""Shizune's sheets for the game: half scale, thinned and packed tight. A long haft makes wide pictures, so her set needs more care than most to stay under 200 MiB in BC7.

  KAGE_DEST=<staging> python pack.py --character Shizune --exposures --export      the full sheets, outside Assets
  python shizune_sheets.py <staging> <folder for the finished ones>

It is optimize_sheets.py with two things of its own: RATE, how many drawings a second a blow keeps at least outside its strike (every drawing of the strike itself stays, and nothing goes below the
30 of the slow clips), and a packer that fits the pictures into each other's gaps instead of onto shelves.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parent))
import optimize_sheets as sheets

RATE = 30       # the others have 34, and 205 MiB would be the price of 32
GAP = 4


def fit(sizes, wide, order):
    """Best short side fit of rectangles into a strip this wide. Returns their places and the height used, or None."""
    free, spots, top = [(0,0,wide,4096)], [None]*len(sizes), 0
    for i in order:
        w, h = sizes[i][0]+GAP, sizes[i][1]+GAP
        best = min(((y+h,min(fw-w,fh-h),x,y) for x,y,fw,fh in free if fw>=w and fh>=h),default=None)
        if best is None:
            return None
        x, y = best[2:]
        spots[i], top = (x,y), max(top,y+h)
        cut = []
        for fx,fy,fw,fh in free:
            if x>=fx+fw or x+w<=fx or y>=fy+fh or y+h<=fy:
                cut.append((fx,fy,fw,fh))
                continue
            if x>fx: cut.append((fx,fy,x-fx,fh))
            if x+w<fx+fw: cut.append((x+w,fy,fx+fw-x-w,fh))
            if y>fy: cut.append((fx,fy,fw,y-fy))
            if y+h<fy+fh: cut.append((fx,y+h,fw,fy+fh-y-h))
        cut = list(set(cut))
        free = [a for a in cut if not any(b!=a and b[0]<=a[0] and b[1]<=a[1] and b[0]+b[2]>=a[0]+a[2] and b[1]+b[3]>=a[1]+a[3] for b in cut)]
    return spots, top


def tight(sizes):
    """As pack() of optimize_sheets.py: ((width, height), rects), origins even, sides a multiple of 8 and no longer than 4096."""
    shelf = sheets_pack(sizes)
    best = shelf[0][0]*shelf[0][1], shelf
    area, least = sum((w+GAP)*(h+GAP) for w,h in sizes), max(w for w,h in sizes)+GAP
    ideal = max(least,area**.5)
    orders = [sorted(range(len(sizes)),key=key,reverse=True) for key in (lambda i:sizes[i][1],lambda i:sizes[i][0]*sizes[i][1],lambda i:max(sizes[i]))]
    for k in range(16):
        wide = min(4096,int(least+(max(ideal*1.7,least*1.6)-least)*k/15))//8*8
        if wide<least:
            continue
        for order in orders:
            found = fit(sizes,wide,order)
            if not found:
                continue
            spots, top = found
            used = max(x+w+GAP for (x,_),(w,_) in zip(spots,sizes))
            size = tuple((v+7)//8*8 for v in (used,top))
            if max(size)<=4096 and size[0]*size[1]<best[0]:
                best = size[0]*size[1], (size,[(x+2,y+2,w,h) for (x,y),(w,h) in zip(spots,sizes)])
    return best[1]


sheets_pack = sheets.pack


def selection():
    """select() of optimize_sheets.py with RATE in place of its own."""
    import inspect
    text = inspect.getsource(sheets.select)
    assert text.count('else 34')==1
    names = dict(vars(sheets))
    exec(text.replace('else 34',f'else {RATE}'),names)
    return names['select']


if __name__=='__main__':
    sheets.select, sheets.pack = selection(), tight
    source = next(Path(sys.argv[1]).glob('*_anims.json'))
    jobs = sheets.prepare(source,Path(sys.argv[2]),True)
    area = sum(w*h for *_,(w,h),depth in jobs if not depth)
    print(f'{len(jobs)} sheets, {area/1048576:.1f} MiB in BC7, {sum(-(-w//6)*-(-h//6)*16 for *_,(w,h),_ in jobs)/1048576:.1f} in ASTC 6x6',flush=True)
    if '--measure' not in sys.argv:
        with ProcessPoolExecutor(4) as pool:
            list(pool.map(sheets.convert,jobs))
