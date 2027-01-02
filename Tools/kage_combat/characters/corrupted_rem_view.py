"""A pose of Corrupted Rem in a second or two, without Blender: the same parts, laid by the same code (corrupted_rem_flat.py), only without the swing of the chains.

  py corrupted_rem_view.py <out.png> [pose ...] [--mm 11] [--beside]       --beside: with the owner's picture of the stance to the left. --mm: pixels to a mm

The poses are in corrupted_rem_poses.json: what the rig said of them when Blender last drew them (KAGE_POSES=<file> with a render writes one for every drawing).
"""
import json
import sys
from pathlib import Path
import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent))
sys.dont_write_bytecode = True
from characters.corrupted_rem_coat import Coat
from characters.corrupted_rem_flat import HERE as SHEETS, PLACE, Figure
from characters.corrupted_rem_head import Head
from characters.corrupted_rem_legs import Legs
from characters.corrupted_rem_order import ORDER, drawn, placed
from characters.corrupted_rem_trunk import Trunk

POSES = HERE/'corrupted_rem_poses.json'
BESIDE = dict(family='side',siphon='side',hollow='side',side='side',empty='wide',wide='wide',front='front',back='back')


class View(Head, Trunk, Coat, Legs, Figure):
    def __init__(self):
        for name in ('head','trunk','coat','legs','sword'):
            self.open_sheet(name)
        self.pixels, self.sheets_ = {}, {}

    def hang(self, part, path, stiff, drag):
        """As the chain swung when Blender last ran the pose."""
        swung = self.pose_now.get('swung',{}).get(part,())
        return [p+np.array(d) for p,d in zip(path,swung)] if len(swung)==len(path) else path

    def sword_at(self, hand):
        return self.pose_now['sword']

    def lay(self, name, part, mapping):
        self.laid.append((name,part,mapping))

    def parts_laid(self, pose):
        """Which drawing lies in each place: {place: part}."""
        self.take(pose)
        return {name.split('|')[0]+('|'+name.split('|')[1] if name.split('|')[-1] in ('Right','Left') else ''):part for name,part,_ in self.laid}

    def take(self, pose):
        self.J, self.A = {n:np.array(v) for n,v in pose['J'].items()}, pose['A']
        self.D = pose.get('D') or {n:0. for n in pose['J']}
        self.fields, self.wind, self.now, self.clip, self.sword = pose['fields'], pose['wind'], pose['now'], pose.get('clip',{}), None
        self.pose_now = pose
        self.laid = []
        drawn(self)

    def picture(self, pose, k=11., window=(-48,-2,62,97)):
        """RGBA of a pose, k px to a mm, of the window (ahead, up, ahead, up)."""
        self.take(pose)
        f0, u0, f1, u1 = window
        W, H = round((f1-f0)*k), round((u1-u0)*k)
        out = np.zeros((H,W,4),np.uint8)
        for name,part,mapping in sorted(self.laid,key=lambda t: ORDER.index(t[0])):
            d = self.parts_of[part]
            if part not in self.pixels:
                x, y, w, h = d['px']
                if d['sheet'] not in self.sheets_:
                    self.sheets_[d['sheet']] = np.asarray(Image.open(SHEETS/f"corrupted_rem_{d['sheet']}.png").convert('RGBA'))
                self.pixels[part] = self.sheets_[d['sheet']][y:y+h,x:x+w]
            px = self.pixels[part]
            h, w = px.shape[:2]
            # A net of places is carried, and every pixel between them with it.
            n, m = max(2,int(d['wide']/.6)), max(2,int(d['high']/.6))
            gx, gy = np.meshgrid(np.linspace(0,1,n),np.linspace(0,1,m))
            net = mapping(placed(d,gx.ravel(),gy.ravel()))
            net = net.reshape(m,n,net.shape[1])
            # Where a part is drawn larger than it was traced, a pixel of it fills several.
            far = np.maximum(np.hypot(*(net[:-1,1:,:2]-net[:-1,:-1,:2]).transpose(2,0,1))*(n-1)/w,np.hypot(*(net[1:,:-1,:2]-net[:-1,:-1,:2]).transpose(2,0,1))*(m-1)/h)*k
            ys, xs = np.where(px[...,3]>107)
            times = np.clip(np.ceil(far[np.minimum((ys/h*(m-1)).astype(int),m-2),np.minimum((xs/w*(n-1)).astype(int),n-2)]*1.1),1,9).astype(int)
            sx, sy, rx, ry = [], [], [], []
            for t in np.unique(times):
                on = times==t
                for a in range(t):
                    for b in range(t):
                        sx.append(xs[on]), sy.append(ys[on]), rx.append(xs[on]+(a+.5)/t), ry.append(ys[on]+(b+.5)/t)
            if not sx:
                continue
            xs, ys = np.concatenate(sx), np.concatenate(sy)
            tx, ty = np.clip(np.concatenate(rx)/w*(n-1),0,n-1), np.clip(np.concatenate(ry)/h*(m-1),0,m-1)
            i, j = np.minimum(tx.astype(int),n-2), np.minimum(ty.astype(int),m-2)
            a, b = (tx-i)[:,None], (ty-j)[:,None]
            q = (net[j,i]*(1-a)+net[j,i+1]*a)*(1-b)+(net[j+1,i]*(1-a)+net[j+1,i+1]*a)*b
            if q.shape[1]>2:          # where it folds over itself, the nearer last
                near = np.argsort(q[:,2],kind='stable')
                q, ys, xs = q[near], ys[near], xs[near]
            X, Y = ((q[:,0]-f0)*k).astype(int), ((u1-q[:,1])*k).astype(int)
            on = (X>=0)&(X<W)&(Y>=0)&(Y<H)
            out[Y[on],X[on]] = np.concatenate([px[ys[on],xs[on],:3],np.full((on.sum(),1),255,np.uint8)],1)
        return Image.fromarray(out)


def painting(name, k, window):
    from characters.corrupted_rem_trace import PICTURE, REFERENCE
    x0, deck, s = PLACE[name]
    f0, u0, f1, u1 = window
    cut = Image.open(REFERENCE/PICTURE[name]).convert('RGBA').transform((round((f1-f0)*k),round((u1-u0)*k)),Image.Transform.EXTENT,(x0+f0*s,deck-u1*s,x0+f1*s,deck-u0*s),Image.Resampling.BICUBIC)
    paper = Image.new('RGBA',cut.size,(247,233,220,255))
    paper.alpha_composite(cut)
    return paper.convert('RGB')


if __name__=='__main__':
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    k = float(args.pop(args.index(sys.argv[sys.argv.index('--mm')+1]))) if '--mm' in sys.argv else 9.
    poses = json.loads(POSES.read_text())
    to, names = args[0], args[1:] or list(poses)
    view, tiles, window = View(), [], (-48,-2,62,97)
    for name in names:
        im = view.picture(poses[name],k*2,window).resize((round(110*k),round(99*k)),Image.Resampling.LANCZOS)
        tile = Image.new('RGBA',im.size,(247,233,220,255))
        tile.alpha_composite(im)
        if '--beside' in sys.argv and BESIDE.get(name):
            tiles.append(painting(BESIDE[name],k,window))
        tiles.append(tile.convert('RGB'))
    sheet = Image.new('RGB',(sum(t.width for t in tiles),tiles[0].height))
    x = 0
    for t in tiles:
        sheet.paste(t,(x,0))
        x += t.width
    sheet.save(to)
    print(to,sheet.size)
