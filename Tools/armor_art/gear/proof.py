"""Builds one gear, saves its file and draws it on real drawings of his, by the rule the game uses. Plain Python with numpy and Pillow: no Blender.

python Tools/armor_art/gear/proof.py <gear id> [args]          the arguments: README.md

What is drawn is read back from the saved file: what the game gets. KAGE_OUT is the folder (D:/kage_renders/02-gearkit if it is not set) and KAGE_PROOF the name of the pictures.
"""
import importlib
import os
import sys
import time
from pathlib import Path
import numpy as np

began = time.time()
here = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(here),str(here.parents[1]/'hair_art')]
import cloth_sim
import gearkit
import hairkit
import posefile

NECK, HEAD = 4, 5

INK_COLOUR = (4,3,3)


def linear(c):
    c = np.asarray(c,float)/255
    return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)


def cloths(m, places, turns, blow, deck):
    """(places, hulls) of every cloth of a model on a drawing."""
    if not m['cloths']:
        return []
    pose = tuple([tuple(map(float,p)) for p in rows] for rows in gearkit.joints(m,places,turns))
    x, *rest = pose[0][HEAD]
    found = []
    for c in m['cloths']:
        if m['kind']=='head':
            # What hangs behind the tails of his scarf doesn't come forward with his head, as in SpriteHeadAttachment.cs.
            behind = min(line[:,0].min() for line in c['chains'])-m['bind'][HEAD][0]>=hairkit.SCARF
            pose[0][HEAD] = (max(0.,x) if behind else x,*rest)
        c = {k:v.tolist() if isinstance(v,np.ndarray) else v for k,v in c.items()}
        c.update(bind=m['bind'].tolist(),chains=[line.tolist() for line in c['chains']])
        lines = (cloth_sim.stream if blow else cloth_sim.settle)(c,pose,deck=deck)
        found.append([np.array(rows,float).reshape(-1,3) for rows in cloth_sim.bend(c,lines)])
    return found


def shaded(part, normal, tris, rim, flat):
    """The linear colour of every facet, by section 5 of the contract: two bands, and the rim light where it catches."""
    first = tris[:,0]
    colour, flags = linear(part['colour'][first,:3]), part['flags'][first].astype(float)/255
    if flat:                # cloth has no normals: it keeps its colours, and what is marked for the rim light has all of it
        return colour*(1-flags[:,1:2])+linear(rim)*flags[:,1:2]
    n = normal[tris].sum(1)
    n /= np.maximum(1e-9,np.linalg.norm(n,axis=1,keepdims=True))
    toward = lambda d: n@(np.array(d)/np.linalg.norm(d))
    colour = colour*np.where((toward(gearkit.LIGHT)>gearkit.LIT) | (flags[:,0]>.5),1,gearkit.SHADE)[:,None]
    caught = (flags[:,1]*(toward(gearkit.BACK)>gearkit.CAUGHT))[:,None]
    return colour*(1-caught)+linear(rim)*caught


def triangles(m, cell, blow):
    """The corners (n, 3, 3) in mm and the colours (n, 3) of a model on one drawing: its fill and its ink."""
    parts, corners, colours, places = [], [], [], cell.places.copy()
    if m['kind']=='head':
        places[HEAD,0] += hairkit.back(places[HEAD,0],places[NECK,0])       # behind the scarf in a roll
    if len(m['place']):
        parts.append((*gearkit.posed(m,places,cell.turns,deck=cell.deck),m,False))
    for (v,hull),c in zip(cloths(m,places,cell.turns,blow,cell.deck),m['cloths']):
        parts.append((v,None,hull,c,True))
    for v,normal,hull,part,flat in parts:
        tris = part['index'].reshape(-1,3)
        inked = tris[(np.abs(part['hull']).sum(1)>1e-6)[tris].all(1)][:,::-1]
        corners += [v[tris],(v+hull)[inked]]
        colours += [shaded(part,normal,tris,m['rim'],flat),np.tile(linear(INK_COLOUR),(len(inked),1))]
    return corners, colours


def draw(cell, models, blow=False):
    """The gear of one cell at the four samples of every pixel: linear colour (4, h, w, 3) and x in mm (4, h, w), infinite where there is none.

    Back faces are left out, as in the game. Every facet is cut into the runs of samples it covers on each line, and the nearest one stays.
    """
    left, top, right, bottom = cell.window
    w, h = right-left, bottom-top
    found = [triangles(m,cell,blow) for m in models]
    corners = [c for f in found for c in f[0]]
    if not corners:
        return np.zeros((4,h,w,3),np.float32), np.full((4,h,w),np.inf)
    corners, paint = np.concatenate(corners), np.concatenate([c for f in found for c in f[1]])
    x, y, far = -corners[:,:,1]*posefile.PX-left, -corners[:,:,2]*posefile.PX-top, corners[:,:,0]
    colour, depth = zip(*(raster(x-right,y-down,far,paint,w,h) for right,down in posefile.SAMPLES))
    return np.stack(colour), np.stack(depth)


def raster(x, y, far, paint, w, h):
    """Facets, given by their corners (n, 3) in pixels, drawn with one sample in the middle of each of (h, w) pixels: (h, w, 3) and (h, w)."""
    colour, depth = np.zeros((h*w,3),np.float32), np.full(h*w,np.inf)
    # The way round it, counted with y down: what faces the camera is below 0.
    size = (x[:,1]-x[:,0])*(y[:,2]-y[:,0])-(x[:,2]-x[:,0])*(y[:,1]-y[:,0])
    first, last = np.maximum(np.ceil(y.min(1)-.5),0).astype(int), np.minimum(np.ceil(y.max(1)-.5)-1,h-1).astype(int)
    keep = np.flatnonzero((size<-1e-9) & (last>=first) & (x.max(1)>0) & (x.min(1)<w))
    x, y, far, size, paint, first, rows = x[keep], y[keep], far[keep], size[keep], paint[keep], first[keep], (last-first+1)[keep]
    # x of the picture plane as a sum over the picture: far = a*x + b*y + c
    a = ((far[:,1]-far[:,0])*(y[:,2]-y[:,0])-(far[:,2]-far[:,0])*(y[:,1]-y[:,0]))/size
    b = ((x[:,1]-x[:,0])*(far[:,2]-far[:,0])-(x[:,2]-x[:,0])*(far[:,1]-far[:,0]))/size
    c = far[:,0]-a*x[:,0]-b*y[:,0]
    # one run of samples for each facet and line
    facet = np.repeat(np.arange(len(rows)),rows)
    line = np.arange(len(facet))-np.repeat(np.cumsum(rows)-rows,rows)+first[facet]
    level, low, high = line+.5, np.full(len(facet),-np.inf), np.full(len(facet),np.inf)
    for i,j in ((0,1),(1,2),(2,0)):
        dx, dy = (x[:,j]-x[:,i])[facet], (y[:,j]-y[:,i])[facet]
        with np.errstate(divide='ignore',invalid='ignore'):
            cross = x[facet,i]+dx*(level-y[facet,i])/dy
        low = np.where(dy>0,np.maximum(low,cross),low)          # its left side runs down, its right side up
        high = np.where(dy<0,np.minimum(high,cross),high)
    start = np.maximum(np.ceil(low-.5),0).astype(int)
    count = np.maximum(np.minimum(np.ceil(high-.5),w).astype(int)-start,0)
    facet, line = np.repeat(facet,count), np.repeat(line,count)
    along = np.arange(len(facet))-np.repeat(np.cumsum(count)-count,count)+np.repeat(start,count)
    x = a[facet]*(along+.5)+b[facet]*(line+.5)+c[facet]
    spot = line*w+along
    np.minimum.at(depth,spot,x)
    near = x<=depth[spot]
    colour[spot[near]] = paint[facet[near]]
    return colour.reshape(h,w,3), depth.reshape(h,w)


def build(name, afresh=True):
    """The file of a gear, written afresh if there is a model of it here."""
    if afresh and (here/f'{name}.py').exists():
        g = importlib.import_module(name).build()
        assert isinstance(g,gearkit.Gear), f'{name}.build() has to return its Gear'
        return g.save(posefile.RENDERS/'02-gearkit'/'sample.bytes' if g.id=='sample' else None)
    for folder in gearkit.FOLDERS.values():
        if (folder/f'{name}.bytes').exists():
            print(f'Drawing the file {name}.bytes as it is')
            return folder/f'{name}.bytes'
    raise SystemExit(f'There is no gear file {name}.bytes'+(' yet: leave --file out' if (here/f'{name}.py').exists() else f' and no model {name}.py in {here.as_posix()}'))


def main():
    o = posefile.options()
    models = [] if 'bare' in o else [gearkit.read(build(o.id,'file' not in o))]
    if 'save' in o:
        return
    dress = models[0]['dress'] if models else None
    head = o.head_file()
    if head and not (models and models[0]['kind']=='head'):
        models.append(gearkit.read(head))
    built = time.time()
    try:
        import composite
    except ImportError:
        print('Blender has no Pillow: composite.py draws')
        return
    out = Path(os.environ.get('KAGE_OUT') or posefile.RENDERS/'02-gearkit')
    name = os.environ.get('KAGE_PROOF') or 'proof'
    out.mkdir(parents=True,exist_ok=True)
    cells = o.cells()
    covered = composite.sheet_of(o,cells,(draw(cell,models,'blow' in o) for cell in cells),out,name,dress)
    if 'cells' in o:
        (out/'cells').mkdir(exist_ok=True)
        for cell in cells:
            cell.window = posefile.WHOLE
            colour, depth = draw(cell,models,'blow' in o)
            picture = composite.merge(*composite.body(cell,cell.window,np.isfinite(depth),dress),colour,depth)
            composite.Image.fromarray(picture).save(out/'cells'/f'{o.id}-{cell.clip}-{cell.n}.png')
        print('Cells in',(out/'cells').as_posix())
    print(f'{len(cells)} drawings of {o.set} from {", ".join(dict.fromkeys(c.home.folder.as_posix() for c in cells))}, head {head.stem if head else "bald" if o.head in ("none","bald") else "bald: there is no "+o.head+".bytes yet"}. '
          f'Building {built-began:.1f} s, drawing {time.time()-built:.1f} s')
    print('Gear drawn on',', '.join(f'{c.label} {v*100:.0f}%' for c,v in zip(cells,covered)),'of the cell')
    print('Look at',*(p.as_posix() for p in sorted(out.glob(f'proof-{name}*.png'))))


if __name__=='__main__':
    main()
