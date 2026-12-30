"""The two pictures Akari's effects are painted with: her flames and the engraving of her ten rings.

  py Tools/kage_combat/akari_aura_atlas.py [--look folder] [--only flames|relief]

Assets/Kage/Art/Akari/Aura/Akari_Flames.png, 256 x 512, is a tile 1.6 metres wide and 3.2 high of flame tongues, white on black. Each tongue is drawn: it sways once, forks, and has one bright side. The
shader (Kage/AkariFlames) lets two layers of it rise, eats them away towards their rim and gives them the colours of her phase, so one tile serves all three.
Assets/Kage/Art/Akari/Aura/Akari_RingRelief.png, 512 x 128, goes three times round a ring. Red is the gold that stands out of the lacquer, green the light and shadow on its edges, half where it is flat. The upper
three quarters are the band, the lowest fifth the rim one looks down on, and between them lies an empty strip for what has no engraving.
--look writes the flames as the shader draws them in each phase, on a dark ground and on the pink of the court.
"""
import argparse, math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT/'Assets/Kage/Art/Akari/Aura'
W, H = 512, 1024                        # the flames are painted at twice the size they are kept in


def tongue(tile, rng, x, y, length, wide, sway, lean, side, forks, dim):
    """One tongue from its foot (x, y): rises, sways, bends over at the tip. side is where its bright edge lies."""
    n = 80; s = np.linspace(0,1,n)
    a = math.pi/2+lean+sway*np.sin(s*math.pi*2.1+rng.uniform(-.5,.5))*(.35+.65*s)+side*.75*np.clip((s-.70)/.30,0,1)**1.7
    px, py = x+np.cumsum(np.cos(a))*length/n, y-np.cumsum(np.sin(a))*length/n
    r = wide*np.clip(s/.30,0,1)**.8*np.clip((1-s)/.75,0,1)**1.05+.8
    x0, x1, y0, y1 = int(px.min()-wide-6), int(px.max()+wide+6), int(py.min()-wide-6), int(py.max()+wide+6)
    yy, xx = np.mgrid[y0:y1,x0:x1].astype(np.float32)
    best, idx = np.full(yy.shape,1e9,np.float32), np.zeros(yy.shape,int)
    for i in range(n):
        d = ((xx-px[i])**2+(yy-py[i])**2)/r[i]**2
        nearer = d<best; best[nearer] = d[nearer]; idx[nearer] = i
    tx, ty = np.cos(a)[idx], -np.sin(a)[idx]
    across = ((yy-py[idx])*tx-(xx-px[idx])*ty)/r[idx]*side
    lum = np.clip((1-np.sqrt(best))/.10,0,1)*(.72*np.exp(-((across-.66)/.24)**2)+.50*np.clip((across+1)/1.7,0,1)**1.1)
    lum *= np.clip(np.clip(s[idx]/.35,0,1)**1.2*(.55+.45*np.sin(np.clip(s[idx]*1.25,0,1)*math.pi))*1.25,0,1)*dim
    at = np.ix_(np.arange(y0,y1)%H,np.arange(x0,x1)%W)
    tile[at] = np.maximum(tile[at],lum)+.18*np.minimum(tile[at],lum)
    for _ in range(forks):
        i, off = int(rng.uniform(.25,.62)*n), rng.choice([-1,1])
        tongue(tile,rng,px[i],py[i],length*rng.uniform(.38,.62),wide*rng.uniform(.5,.75),rng.uniform(.2,.5),float(a[i]-math.pi/2+off*rng.uniform(.12,.34)),off,0,dim)


def flames():
    rng, tile = np.random.default_rng(11), np.zeros((H,W),np.float32)
    rows, cols = 5, 3
    for j in range(rows):
        for i in range(cols):
            tongue(tile,rng,(i+.5+(j%2)*.5+rng.uniform(-.22,.22))*W/cols,(j+rng.uniform(-.3,.3))*H/rows,rng.uniform(300,520),rng.uniform(34,64),rng.choice([-1,1])*rng.uniform(.35,.7),
                   rng.uniform(-.15,.15),rng.choice([-1,1]),rng.integers(1,4),rng.uniform(.75,1))
    # the air tears at them
    def air(sigma, pixels):
        v = nd.gaussian_filter(rng.standard_normal((H,W)),sigma,mode='wrap')
        return v/v.std()*pixels
    yy, xx = np.mgrid[0:H,0:W].astype(np.float32)
    tile = nd.map_coordinates(np.clip(tile,0,1),[yy+air(34,7),xx+air((44,26),13)],order=1,mode='grid-wrap')
    return nd.gaussian_filter(tile,1.1,mode='wrap').reshape(H//2,2,W//2,2).mean(axis=(1,3))


def relief():
    w, h, ss = 512, 128, 4
    band = 96
    img = Image.new('L',(w*3*ss,h*ss),0); d = ImageDraw.Draw(img)
    def line(pts, wide):
        """A tapering stroke, three times over, so that it meets itself at the seam."""
        for turn in (-1,0,1):
            for (x,y),q in zip(pts,wide):
                X, Y, q = (x+w*(1+turn))*ss, y*ss, q*ss
                d.ellipse((X-q,Y-q,X+q,Y+q),fill=255)
    def spiral(cx, cy, r, start, turns, way, wide):
        t = np.linspace(0,1,160); a = start+way*turns*2*math.pi*t; rr = r*(1-t)**.75+.8
        line(list(zip(cx+np.cos(a)*rr,cy+np.sin(a)*rr)),wide*(1-.55*t))
    for y0, y1 in ((3,10),(band-11,band-4)): d.rectangle((0,y0*ss,w*3*ss,y1*ss),fill=255)
    mid, waves = band/2, 4
    x = np.linspace(0,w,900,endpoint=False); vine = mid+21*np.sin(x/w*waves*2*math.pi)
    line(list(zip(x,vine)),np.full(900,4.2))
    for i in range(waves*2):
        up = -1 if i%2==0 else 1            # a scroll in each hollow of the vine, and a leaf behind it
        cx = (i+.5)*w/(waves*2)
        spiral(cx+3,mid+up*9,23,math.pi*(.5 if up<0 else -.5)+.5,1.2,-up,4.6)
        t = np.linspace(0,1,40)
        line(list(zip(cx-27+13*t,mid-up*(21-11*t**2))),6*np.sin(np.clip(t*1.05,0,1)*math.pi)+.4)
    # the rim: a line at each side and a row of studs
    d.rectangle((0,105*ss,w*3*ss,109*ss),fill=255); d.rectangle((0,122*ss,w*3*ss,126*ss),fill=255)
    for i in range(16): line([((i+.5)*w/16,115.5)],[3.6])
    img = np.asarray(img.crop((w*ss,0,2*w*ss,h*ss)),np.float32).reshape(h,ss,w,ss).mean(axis=(1,3))/255
    high = nd.gaussian_filter(img,1.4,mode=('nearest','wrap'))
    slope = nd.sobel(high,axis=0,mode='nearest')*.8+nd.sobel(high,axis=1,mode='wrap')*.5
    return img, np.clip(.5+slope*.22,0,1)


def save(name, *channels):
    rgb = [np.rint(np.clip(c,0,1)*255).astype(np.uint8) for c in channels]
    while len(rgb)<3: rgb.append(np.zeros_like(rgb[0]))
    OUT.mkdir(parents=True,exist_ok=True)
    Image.fromarray(np.dstack(rgb),'RGB').save(OUT/name,optimize=True)
    print(OUT/name, rgb[0].shape[::-1])


# ---- what the shader makes of the flames, for looking at them without Unity. The numbers are AkariAura.Drawing.cs's and Kage/AkariFlames's.
TONES = (('#D9568F','#FF8CC4','#FFE0F0','#8E2C5C',.95,2.9),('#C4123F','#FF2E5E','#FFA0B8','#5A0A24',1.1,3.1),('#A00A2A','#FF1540','#FF7890','#3A0414',1.5,3.6))


def look(tile, folder, t=1.3, px=130, wide=3.6, high=3.6):
    th, tw = tile.shape
    X, Y = np.meshgrid((np.arange(int(wide*px))+.5)/px-wide/2,high-.15-(np.arange(int(high*px))+.5)/px)
    def step(a, b, v): q = np.clip((v-a)/(b-a),0,1); return q*q*(3-2*q)
    def linear(c): v = np.array([int(c[i:i+2],16) for i in (1,3,5)])/255; return np.where(v<=.04045,v/12.92,((v+.055)/1.055)**2.4)
    rows = []
    for ground in ('#0A0610','#E9A9B9'):
        row = []
        for body, rim, core, ink, half, tall in TONES:
            img = np.ones((*X.shape,3))*linear(ground)
            for scale, speed, off, wob, k in ((1.25,.55,.13,.16,.7),(.8,.85,.57,.12,1.)):
                x = X/(1+.10*np.clip(Y,0,4))+wob*np.sin(Y*2.3-t*3.1+off*5)*(.2+.3*np.clip(Y,0,3))
                l = nd.map_coordinates(tile,[((-Y/(3.2*scale)+t*speed/scale+off*1.7)*th)%th,((x/(1.6*scale)+off)*tw)%tw],order=1,mode='grid-wrap')
                up = np.clip(Y/tall,0,1.2)
                cut = .05+.95*step(.35,1.1,np.abs(X)/(half*(1-.55*up**1.6)))+.95*step(.35,1.05,up)
                l = np.clip((l-cut)/np.maximum(.2,1-.55*cut),0,1)*step(-.05,.12,Y)*k
                a, m = step(.02,.5,l)[...,None]*.7, step(.05,.35,l)[...,None]
                img = img*(1-a)+(linear(ink)*(1-m)+linear(body)*m)*a+linear(rim)*(step(.25,.8,l)*.75)[...,None]+linear(core)*(step(.62,.98,l)*.8)[...,None]
            img = np.clip(img,0,1)
            row.append(np.where(img<=.0031308,img*12.92,1.055*img**(1/2.4)-.055))
        rows.append(np.concatenate(row,1))
    Path(folder).mkdir(parents=True,exist_ok=True)
    Image.fromarray((np.concatenate(rows,0)*255).astype(np.uint8)).save(Path(folder)/'flames.png')


if __name__=='__main__':
    ap = argparse.ArgumentParser(); ap.add_argument('--look'); ap.add_argument('--only'); a = ap.parse_args()
    if a.only!='relief':
        tile = flames(); save('Akari_Flames.png',tile)
        if a.look: look(tile,a.look)
    if a.only!='flames': save('Akari_RingRelief.png',*relief())
