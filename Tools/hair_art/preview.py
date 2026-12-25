"""Draws a hairstyle or helmet on real drawings of Kage, as the game puts them together, and saves its gear file. No Blender.

  python Tools/hair_art/preview.py <id> [args]

  --poses Idle:0,Run:6,Parry   drawings to show: a clip's middle one, or picture n of it
  --close                      the head, large
  --silhouette                 black shapes at fight size
  --all                        every hairstyle there is, one to a row. Saves nothing
  --blow                       in the wind of a run
  --dash                       Idle through a dash and its stop: how the locks whip and settle
  --armor raiko_yoroi          over an armour that has a file
  --set KageOnikiri            on the drawings of another weapon
  --bare                       the bald head alone
  --look                       save nothing

It writes proof-<KAGE_PROOF>.png into the folder KAGE_OUT (D:/kage_renders/04-hairkit if it is not set) and Assets/Kage/Resources/Kage/Gear/Head/<id>.bytes.
"""
import json
import math
import os
import struct
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
import hairkit
from hairkit import BIND, HEAD, ROOT, Sway
sys.path.insert(0,str(ROOT/'Tools/armor_art/gear'))
import cloth_sim
import gearkit

SPRITES, PILOT = ROOT/'Assets/Kage/Art/Sprites', Path('D:/kage_renders/pilot')
CELL_MM = 172/1.07
PX = 768/CELL_MM                # sheet pixels to the mm
FINE = 4                        # samples a pixel each way
GROUND = (151,169,184)
POSES = 'Idle:0,Run:6,Run:32,Roll,Parry,AirDiveSlash,HitRecoil,Jump,Death:-1'
FEW = 'Idle:0,Run:6,Roll,Jump,HitRecoil'
# m/s he travels in the game while a clip plays: ahead, up. The sheets hold him still.
TRAVEL = dict(Run=(5.5,0),Walk=(2,0),Roll=(6,0),Jump=(3,2),AirDiveSlash=(4,-7),HitRecoil=(-3,0),Death=(-1,0))
MM = 49.24                      # rig mm to a metre of the game
# Clips in the air have no deck. In every other one gear stops at it, as his own body does (CONTRACT.md section 4, The deck).
AIR = ('Jump','Launched','AirDiveSlash','DropKick','AirPunch','GroundPound')
DECK = .70
NECK = 4


class Drawings:
    """The bald drawings of one set with their depth and the joints of his: from the project, and what isn't there yet from the pilot folder."""
    def __init__(self, name):
        self.clips, self.poses, self.pages = {}, {}, {}
        for folder in (PILOT/name,SPRITES/name):
            for file in folder.glob('*_pose.bytes'):
                poses = self.read(file.read_bytes())
                for c in json.loads(next(folder.glob('*_anims.json')).read_text())['clips']:
                    if c['id'] in poses:
                        self.clips[c['id']], self.poses[c['id']] = dict(c,folder=folder), poses[c['id']]
        if not self.clips:
            sys.exit(f'{name} has no bald drawings yet, neither in {SPRITES} nor in {PILOT}')

    @staticmethod
    def read(data):
        assert data[:4]==b'KPOS'
        _, bones, clips = struct.unpack_from('<3i',data,4)
        at, found = 16, {}
        for _ in range(clips):
            n = data[at]
            name = data[at+1:at+1+n].decode()
            images, = struct.unpack_from('<i',data,at+1+n)
            at += 5+n
            v = np.frombuffer(data,'<i2',images*bones*7,at).reshape(images,bones,7).astype(float)
            found[name] = np.concatenate([v[...,:3]/100,v[...,3:]/32767],2)
            at += images*bones*14
        return found

    def pose(self, clip, i):
        """(places, turns) of the 18 joints: mm, quaternions x y z w."""
        p = self.poses[clip][i]
        return p[:,:3], p[:,3:]

    def page(self, clip):
        """The clip's sheet and its depth, half the size, counted from the bottom left corner as the rects are."""
        if clip not in self.pages:
            folder = self.clips[clip]['folder']
            self.pages[clip] = (Image.open(folder/self.clips[clip]['fileName']).convert('RGBA'),Image.open(folder/'Depth'/f'{clip}.png').convert('L'))
        return self.pages[clip]

    def cut(self, clip, i):
        """One drawing: its colour, its depth in mm at twice the size, read as the game reads it, and where its left upper pixel lies, mm (y,z)."""
        page, deep = self.page(clip)
        im = self.clips[clip]['images'][i]
        (x,y,w,h), (ax,ay) = im['rect'], im['anchor']
        low = deep.height-y//2
        return (linear(np.asarray(page.crop((x,page.height-y-h,x+w,page.height-y)))),
                smooth_depth(np.asarray(deep.crop((x//2,low-h//2,(x+w)//2,low))),w,h),(ax*w/PX,(h-ay*h)/PX))

    def picture(self, clip, i, window):
        """The drawing inside a window (y at its left, z at its top, mm; pixels wide and high): premultiplied colour in linear light, depth in mm at
        twice the size, and by how many mm it was moved right and down to keep the sheet's pixels whole."""
        colour, deep, (y,z) = self.cut(clip,i)
        y0, z1, wide, high = window
        left, top = (y0-y)*PX, (z1-z)*PX
        ox, oy = round(left), round(top)
        body, depth = np.zeros((high,wide,4),np.float32), np.full((2*high,2*wide),np.inf,np.float32)
        h, w = colour.shape[:2]
        x0, x1, t0, t1 = max(0,ox), min(wide,ox+w), max(0,oy), min(high,oy+h)
        if x0<x1 and t0<t1:
            body[t0:t1,x0:x1] = colour[t0-oy:t1-oy,x0-ox:x1-ox]
            depth[2*t0:2*t1,2*x0:2*x1] = deep[2*(t0-oy):2*(t1-oy),2*(x0-ox):2*(x1-ox)]
            body[...,:3] *= body[...,3:]
        return body, depth, ((ox-left)/PX,(oy-top)/PX)


# The game blends in linear light, in the picture it puts together and on the stage. So does every average here.
LIGHT = np.array([v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in np.arange(256)/255],np.float32)


def smooth_depth(grey, w, h):
    """x in mm at four places in each of (h, w) pixels, (2h, 2w), from a depth sheet half as large: Depth() of KageBody.shader, sum for sum.

    Four texels lie round a place. Where they are of one surface their depth is blended. Where a near and a far one meet, the place is on the one with more of it.
    """
    v = np.pad(grey.astype(np.float32),1)
    ty, tx = ((np.arange(2*n)+.5)/4-.5 for n in (h,w))
    iy, ix = np.floor(ty).astype(int), np.floor(tx).astype(int)
    fy, fx = (ty-iy)[:,None], (tx-ix)[None]
    iy, ix = np.minimum(iy+1,v.shape[0]-2), np.minimum(ix+1,v.shape[1]-2)
    v = np.stack([v[iy+j][:,ix+i] for j,i in ((0,0),(0,1),(1,0),(1,1))])
    weight = (np.stack([(1-fx)*(1-fy),fx*(1-fy),(1-fx)*fy,fx*fy]).astype(np.float32)+1e-4)*(v>4.5)
    whole = weight.sum(0)
    low, high = np.where(weight>0,v,999).min(0), np.where(weight>0,v,0).max(0)
    nearer = weight*(v<(low+high)*.5)
    weight = np.where(high-low>7,np.where(nearer.sum(0)*2>=whole,nearer,weight-nearer),weight)
    found = (weight*v).sum(0)/np.maximum(weight.sum(0),1e-9)
    found = np.where(whole>0,found,np.where(v.max(0)>.5,1,255))
    return (np.clip((found-1)/254,0,1)*90-45).astype(np.float32)


def linear(pixels):
    """RGBA bytes to linear light, the alpha 0 to 1."""
    out = LIGHT[pixels]
    out[...,3] = pixels[...,3]/np.float32(255)
    return out


def srgb(v):
    v = v.clip(0,1)
    return (np.where(v<=.0031308,v*12.92,1.055*v**(1/2.4)-.055)*255).round().astype(np.uint8)


def rotate(q, v):
    """Vectors (n,3) turned by a quaternion x y z w."""
    u, w = q[:3], q[3]
    t = 2*np.cross(u,v)
    return v+w*t+np.cross(u,t)


def lean(q):
    up = rotate(q,np.array([[0.,0.,1.]]))[0]
    return math.atan2(up[1],up[2])


# ---- motion -------------------------------------------------------------------------------------

def between(drawings, clip, i):
    """The head at a moment between two drawings: place and lean."""
    last = len(drawings.poses[clip])-1
    a, b, part = min(last,int(i)), min(last,int(i)+1), i-int(i)
    (p,q), (r,s) = drawings.pose(clip,a), drawings.pose(clip,b)
    k, l = lean(q[HEAD]), lean(s[HEAD])
    l += round((k-l)/(2*math.pi))*2*math.pi
    return p[HEAD,1]+(r[HEAD,1]-p[HEAD,1])*part, p[HEAD,2]+(r[HEAD,2]-p[HEAD,2])*part, k+(l-k)*part


def sway(piece, drawings, clip, i, blow):
    """The drift of the locks at picture i, played there from up to a second before it, at 45 drawings a second and 60 steps."""
    locks, out = Sway(piece), []
    (ahead,rise), steps = (5.5,0) if blow else TRAVEL.get(clip,(0,0)), 60
    loop, n = clip in ('Idle','Run','Walk'), len(drawings.poses[clip])
    for k in range(steps+1):
        at = i-(steps-k)*.75
        y, z, turn = between(drawings,clip,at%n if loop else max(0,at))
        go = k if loop or blow else max(0,k-steps+i/.75)
        out = locks.step((y-ahead*MM/60*go,z+rise*MM/60*go),turn)
    return out


def dashed(step):
    """Metres he has gone `step` sixtieths after he began to stand: a dash of a fifth of a second from step 40 on."""
    return 14/60*max(0,min(12,step-39))


def hang(cloth, pose, blow, air, step=None):
    """The vertices of a tail, mm in the cell: at rest, in the wind of a run, or at a step of a dash."""
    places, turns = [tuple(map(float,p)) for p in pose[0]], [tuple(map(float,q)) for q in pose[1]]
    if min(p[0] for p in cloth['chains'][0])-BIND[HEAD][0]>=hairkit.SCARF:
        # His scarf's tails stand at one depth wherever his head goes, so what hangs behind them doesn't come forward with it either.
        places[HEAD] = (max(0.,places[HEAD][0]),*places[HEAD][1:])
    pose = places, turns
    if step is not None:
        *_, chains = cloth_sim.play(cloth,[pose]*(step+1),60.,lambda t: (dashed(round(t*60)),0.))
    else:
        chains = (cloth_sim.stream if blow else cloth_sim.settle)(cloth,pose,deck=None if air else 0.)
    return np.array(cloth_sim.bend(cloth,chains)[0])


# ---- pictures -----------------------------------------------------------------------------------

def triangles(piece, pose, drifts, blow=False, air=False, step=None):
    """What a head piece draws: lists of (corner places (n,3,3) in cell mm, linear colours (n,3), solid). The flat ones come back to front."""
    pose, deck = (pose[0].copy(),pose[1]), -1e3 if air else DECK
    pose[0][HEAD,0] += hairkit.back(pose[0][HEAD,0],pose[0][NECK,0])
    place, turn = pose[0][HEAD], pose[1][HEAD]
    found = []
    if piece.vertices:
        v = np.array([p[:3] for p in piece.vertices],float)
        drift = np.array(drifts or [(0,0)]*16,float)
        lock = np.array([[i for i,_ in p[5]] for p in piece.vertices])
        weight = np.array([[w for _,w in p[5]] for p in piece.vertices])/255
        v[:,1:] += (drift[lock]*weight[...,None]).sum(1)
        v = place+rotate(turn,v)
        v[:,2] = v[:,2].clip(deck)
        t = np.array(piece.triangles)
        colour = np.array([p[3] for p in piece.vertices],np.uint8)
        order = np.argsort(-np.array([p[0] for p in piece.vertices])[t[:,0]],kind='stable')
        found.append((v[t[order]],LIGHT[colour[t[order,0]]],False))
    for tail in piece.tails:
        c, at = tail.cloth, hang(tail.cloth,pose,blow,air,step)
        at[:,2] = at[:,2].clip(deck)
        t = np.array(c['triangles'])
        found.append((at[t],LIGHT[np.array(c['colour'],np.uint8)[t[:,0],:3]],False))
    return found


class Armour:
    """An armour's file, posed and shaded as the game does it (CONTRACT.md, sections 4 and 5)."""
    def __init__(self, id):
        path = ROOT/f'Assets/Kage/Resources/Kage/Gear/Armor/{id}.bytes'
        if not path.exists():
            sys.exit(f'There is no {path} yet')
        self.m = gearkit.read(path)

    def triangles(self, pose, blow, deck):
        m = self.m
        rows = [(*gearkit.posed(m,*pose,deck=deck),m)] if len(m['place']) else []
        joints = tuple([tuple(map(float,p)) for p in q] for q in gearkit.joints(m,*pose))
        for c in m['cloths']:
            plain = {k:v.tolist() if isinstance(v,np.ndarray) else v for k,v in c.items()}
            plain.update(bind=m['bind'].tolist(),chains=[line.tolist() for line in c['chains']],floor=c['floor'] and deck is not None)
            chains = (cloth_sim.stream if blow else cloth_sim.settle)(plain,joints,deck=deck)
            v, hull = gearkit.on_deck(*(np.array(p,float).reshape(-1,3) for p in cloth_sim.bend(plain,chains)),deck)
            rows.append((v,None,hull,c))
        found, unit = [], lambda d: np.array(d)/np.linalg.norm(d)
        for v,normal,hull,part in rows:
            t = part['index'].reshape(-1,3)
            colour, flags = LIGHT[part['colour'][t[:,0],:3]], part['flags'][t[:,0]]
            if normal is not None:
                n = normal[t].sum(1)
                n /= np.maximum(1e-9,np.linalg.norm(n,axis=1,keepdims=True))
                colour = colour*np.where((n@unit(gearkit.LIGHT)>gearkit.LIT) | (flags[:,0]>127),1,gearkit.SHADE)[:,None]
                caught = ((n@unit(gearkit.BACK)>gearkit.CAUGHT) & (flags[:,1]>127))[:,None]
                colour = np.where(caught,LIGHT[list(m['rim'])],colour)
            inked = t[(np.abs(part['hull']).sum(1)>1e-6)[t].all(1)][:,::-1]
            corners = np.concatenate([v[t],(v+hull)[inked]])
            colour = np.concatenate([colour,np.tile(LIGHT[[4,3,3]],(len(inked),1))])
            a, b, c = corners[:,0], corners[:,1], corners[:,2]
            front = np.cross(b-a,c-a)[:,0]<0        # the camera looks along +x
            found.append((corners[front],colour[front],True))
        return found


def flat_samples(sx, sy, size):
    """Which triangle is on each sample, painted one over the other: rows, columns, triangle."""
    # Pillow paints every pixel an edge touches, which makes a shape half a pixel fatter all round: so it paints three times as fine.
    x0, x1 = (int(v) for v in np.clip((sx.min()-1,sx.max()+2),0,size[1]))
    t0, t1 = (int(v) for v in np.clip((sy.min()-1,sy.max()+2),0,size[0]))
    if x0>=x1 or t0>=t1:
        return np.zeros((3,0),int)
    ids = Image.new('I',((x1-x0)*3,(t1-t0)*3))
    pen = ImageDraw.Draw(ids)
    flat = np.abs((sx[:,1]-sx[:,0])*(sy[:,2]-sy[:,0])-(sx[:,2]-sx[:,0])*(sy[:,1]-sy[:,0]))<.02     # pressed to a line by the deck
    for i,corner in enumerate(((np.stack([sx,sy],2)-(x0,t0))*3-.5).reshape(-1,6).tolist()):
        if not flat[i]:
            pen.polygon(corner,fill=i+1)
    ids = np.asarray(ids)[1::3,1::3]
    yy, xx = np.nonzero(ids)
    return yy+t0, xx+x0, ids[yy,xx]-1


def solid_samples(sx, sy, size):
    """Every sample of every triangle, for a solid whose depth sorts it."""
    l, r = np.floor(sx.min(1)).clip(0,size[1]).astype(int), np.ceil(sx.max(1)).clip(0,size[1]).astype(int)
    u, d = np.floor(sy.min(1)).clip(0,size[0]).astype(int), np.ceil(sy.max(1)).clip(0,size[0]).astype(int)
    wide = r-l
    count = wide*(d-u)
    hit = np.repeat(np.arange(len(sx)),count)
    k = np.arange(len(hit))-np.repeat(np.cumsum(count)-count,count)
    xx, yy = l[hit]+k%np.maximum(1,wide[hit]), u[hit]+k//np.maximum(1,wide[hit])
    side = [(sx[hit,j]-sx[hit,i])*(yy+.5-sy[hit,i])-(sy[hit,j]-sy[hit,i])*(xx+.5-sx[hit,i]) for i,j in ((0,1),(1,2),(2,0))]
    inside = np.minimum.reduce(side)>=0
    inside |= np.maximum.reduce(side)<=0
    return yy[inside], xx[inside], hit[inside]


def draw(parts, window, shift):
    """Linear colour and depth in mm of the parts at FINE samples a pixel. The nearest wins."""
    y0, z1, wide, high = window
    size = high*FINE, wide*FINE
    colour, depth = np.zeros((*size,3),np.float32), np.full(size,np.inf,np.float32)
    k = PX*FINE
    for corners,paint,solid in parts:
        # to samples: right is -y, down is -z
        sx, sy = (y0-corners[...,1]+shift[0])*k, (z1-corners[...,2]+shift[1])*k
        yy, xx, hit = (solid_samples if solid else flat_samples)(sx,sy,size)
        if not len(yy):
            continue
        # the plane of each triangle, x over the picture
        a, b, c = corners[:,0], corners[:,1], corners[:,2]
        n = np.cross(b-a,c-a)
        n[np.abs(n[:,0])<1e-6*np.abs(n).sum(1)+1e-12] = (1,0,0)
        y, z = y0-(xx+.5)/k+shift[0], z1-(yy+.5)/k+shift[1]
        x = a[hit,0]-(n[hit,1]*(y-a[hit,1])+n[hit,2]*(z-a[hit,2]))/n[hit,0]
        x = np.clip(x,corners[...,0].min(1)[hit],corners[...,0].max(1)[hit]).astype(np.float32)
        near = x<=depth[yy,xx]
        yy, xx, hit, x = yy[near], xx[near], hit[near], x[near]
        if solid:           # the last one written stays, so the nearest comes last
            order = np.argsort(-x,kind='stable')
            yy, xx, hit, x = yy[order], xx[order], hit[order], x[order]
        depth[yy,xx], colour[yy,xx] = x, paint[hit]
    return colour, depth


def dressed(drawings, clip, i, window, parts):
    """One cell: the gear first, his drawing over it by depth. Premultiplied RGBA in linear light at the sheet's pixels."""
    body, near, shift = drawings.picture(clip,i,window)
    parts = [p for p in parts if len(p[0])]
    if not parts:
        return body
    # only where the gear is
    y0, z1, wide, high = window
    every = np.concatenate([p[0].reshape(-1,3) for p in parts])
    x, t = (y0-every[:,1]+shift[0])*PX, (z1-every[:,2]+shift[1])*PX
    l, r = (int(v) for v in np.clip((x.min()-2,x.max()+3),0,wide))
    u, d = (int(v) for v in np.clip((t.min()-2,t.max()+3),0,high))
    if l>=r or u>=d:
        return body
    w, h = r-l, d-u
    colour, depth = draw(parts,(y0-l/PX,z1-u/PX,w,h),shift)
    over = np.stack([np.asarray(Image.fromarray(body[u:d,l:r,c]).resize((w*FINE,h*FINE),Image.BILINEAR)) for c in range(4)],2)
    deep = near[2*u:2*d,2*l:2*r].repeat(FINE//2,0).repeat(FINE//2,1)
    gear = np.isfinite(depth)
    out = np.where(gear[...,None],colour,0)
    out = np.concatenate([out,gear[...,None].astype(np.float32)],2)
    over = over*(~gear | (deep<=depth))[...,None]
    out = over+out*(1-over[...,3:])
    body[u:d,l:r] = out.reshape(h,FINE,w,FINE,4).mean((1,3))
    return body


def cell(picture, scale, label, black):
    if black:
        a = picture[...,3:]
        flat = LIGHT[[214,219,224]]*(1-a)+LIGHT[[12,12,14]]*a
    else:
        flat = picture[...,:3]+LIGHT[list(GROUND)]*(1-picture[...,3:])
    im = Image.fromarray(srgb(flat))
    if scale!=1:
        im = im.resize((round(im.width*scale),round(im.height*scale)),Image.LANCZOS)
    ImageDraw.Draw(im).text((8,6),label,fill=(20,24,30),font=ImageFont.load_default(15))
    return im


def grid(cells, columns):
    w, h = max(c.width for c in cells), max(c.height for c in cells)
    page = Image.new('RGB',(columns*(w+4)-4,-(-len(cells)//columns)*(h+4)-4),(60,66,74))
    for k,c in enumerate(cells):
        page.paste(c,(k%columns*(w+4),k//columns*(h+4)))
    return page


def main():
    global FINE
    args = sys.argv[1:]
    value = lambda name, default=None: args.pop(args.index(name)+1) if name in args[:-1] else default
    poses, name, armour = value('--poses'), value('--set','KageCombat'), value('--armor')
    flags = {a for a in args if a.startswith('--')}
    ids = [a for a in args if not a.startswith('--')]
    unknown = flags-{'--poses','--set','--armor','--close','--silhouette','--all','--blow','--dash','--bare','--look'}
    if unknown or len(ids)!=1 and '--all' not in flags:
        sys.exit(f'{"Unknown: "+" ".join(unknown) if unknown else "Name one head piece."}\n{__doc__}')
    pieces, broken = [], 0
    for id in hairkit.styles() if '--all' in flags else ids:
        try:
            pieces.append(hairkit.build(id))
        except Exception as fault:
            if '--all' not in flags:
                raise
            print(f'{id} does not build: {type(fault).__name__}: {fault}')
    for piece in pieces:
        size = len(piece.bytes())
        print(f'{piece.id}: {len(piece.shapes)} shapes, {len(piece.locks)} locks, {len(piece.tails)} tails, {len(piece.triangles)} triangles, {size/1024:.0f} KB')
        for note in piece.notes:
            print('  LOOK:',note)
        if '--all' not in flags:
            print('saved',piece.save()) if '--look' not in flags else None
    drawings = Drawings(name)
    close, black, blow = '--close' in flags, '--silhouette' in flags, '--blow' in flags
    many = len(pieces)>1 or '--all' in flags
    wanted = []
    for part in (poses or ('Idle:0' if '--dash' in flags else FEW if many else POSES)).split(','):
        clip, _, n = part.partition(':')
        if clip not in drawings.poses:
            print(f'No bald drawings of {clip} yet. There are:',*drawings.poses)
            continue
        count = len(drawings.poses[clip])
        wanted.append((clip,int(n)%count if n else count//2))
    scale = (1.1 if many else 1.6) if close else 1 if black else .6 if many else .8
    under = Armour(armour) if armour else None
    if under:
        FINE = 2            # the four samples a pixel the game has: an armour has many more triangles
    cells = []
    for piece in pieces:
        for clip,i in wanted:
            pose = drawings.pose(clip,i)
            h, air = pose[0][HEAD], clip in AIR or '.air' in clip
            # y at the left edge, z at the top, and the size in the sheet's pixels
            window = (h[1]+38,h[2]+32,310,290) if close else (pose[0][0][1]+58,max(h[2]+34,92),560,510)
            label = f'{piece.id}  ' if many else ''
            for moment,step,drifts in dash(piece,drawings,clip,i) if '--dash' in flags else [('',None,sway(piece,drawings,clip,i,blow))]:
                parts = [] if '--bare' in flags else triangles(piece,pose,drifts,blow,air,step)
                if under:
                    parts = under.triangles(pose,blow,None if air else 0)+parts
                picture = dressed(drawings,clip,i,window,parts)
                cells.append(cell(picture,scale,f'{label}{clip} {i} {moment}',black))
    folder = Path(os.environ.get('KAGE_OUT') or 'D:/kage_renders/04-hairkit')
    folder.mkdir(parents=True,exist_ok=True)
    path = folder/f"proof-{os.environ.get('KAGE_PROOF') or 'local'}.png"
    grid(cells,len(cells)//len(pieces) if many else 4 if len(cells)>6 and close else min(5,len(cells)) if not close else 3).save(path)
    print('picture',path)


def dash(piece, drawings, clip, i):
    """Moments of a dash from a stand and its sudden stop: (label, step of a sixtieth, drifts)."""
    locks, out = Sway(piece), []
    y, z, turn = between(drawings,clip,i)
    for step in range(91):
        drifts = locks.step((y-dashed(step)*MM,z),turn)
        if step in (39,42,45,51,53,56,60,66,74,90):
            out.append((f'{(step-39)/60:+.2f} s',step,drifts))
    return out


if __name__=='__main__':
    main()
