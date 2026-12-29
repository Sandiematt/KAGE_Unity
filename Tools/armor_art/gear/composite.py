"""Puts his body over the gear proof.py draws, by the rule the game uses, and writes the contact sheet.

The gear is there first, with its depth. Then the body sheet is blended over it in linear light wherever it is not farther than the gear, for each of four samples
a pixel (CONTRACT.md, section 7). merge() is that rule for one drawing, for other tools: straight alpha in, straight alpha out.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
import posefile
import undress

GROUND = (146,164,180)
DECK, INKED = (122,140,157), (28,34,42)
CLOSER = 2.2        # a close cell is shown this many times larger
Image.MAX_IMAGE_PIXELS = None


STEPS = np.arange(256)/255
TO_LINEAR = np.where(STEPS<=.04045,STEPS/12.92,((STEPS+.055)/1.055)**2.4).astype(np.float32)
STEPS = np.arange(65536)/65535
TO_BYTE = np.round(np.where(STEPS<=.0031308,STEPS*12.92,1.055*STEPS**(1/2.4)-.055)*255).astype(np.uint8)


def linear(c):
    """sRGB bytes as linear light, 0 to 1."""
    return TO_LINEAR[np.asarray(c,np.uint8)]


def encoded(c):
    """Linear light as sRGB bytes."""
    return TO_BYTE[(np.clip(c,0,1)*65535+.5).astype(np.uint16)]


SHEETS = {}


def sheet(path):
    """A sheet of his. The last two stay open, the colour and the depth of one clip: a whole set of them is half a gigabyte."""
    if path not in SHEETS:
        while len(SHEETS)>1:
            SHEETS.pop(next(iter(SHEETS)))
        SHEETS[path] = Image.open(path)
    return SHEETS[path]


def body(cell, window, seen, dress=None):
    """His own drawing, without his old dress where the armour is a whole outfit (dress: undress.py), in a window round the foot pivot: (h, w, 4) bytes with straight alpha, and x in mm at the four samples of every pixel, (4, h, w).

    seen (4, h, w) says which samples have gear: the others need no depth and are infinite.
    """
    left, top, right, bottom = window
    entry = cell.home.clips[cell.clip]
    x, y, w, h = cell.image['rect']
    ax, ay = cell.image['anchor']
    page = sheet(cell.home.folder/entry['fileName'])
    up = page.height-y-h
    out = Image.new('RGBA',(right-left,bottom-top))
    spot = round(-ax*w)-left, round(ay*h)-h-top
    out.paste(page.crop((x,up,x+w,up+h)).convert('RGBA'),spot)
    deep = sheet(cell.home.folder/'Depth'/f'{cell.clip}.png')
    low = deep.height-y//2      # it is filled up at its top to whole blocks, so its rows count from below
    grey = np.asarray(deep.crop((x//2,low-h//2,(x+w)//2,low)).convert('L'))
    if dress:
        drawn, middle = np.array(out), np.full(seen.shape[1:],np.inf,np.float32)
        y, x = np.nonzero(drawn[:,:,3])
        middle[y,x] = smooth_depth(grey,x-spot[0]+.5,y-spot[1]+.5)
        hidden = [bool(v) for v in cell.image.get('hands',[0]*6)[2::3]]
        out = undress.undress(drawn,middle,left,top,posefile.PX,undress.volumes(cell.places,cell.turns,hidden,cell.blade()),dress)
    deep = np.full(seen.shape,np.inf,np.float32)
    for k,(aside,down) in enumerate(posefile.SAMPLES):
        y, x = np.nonzero(seen[k])
        deep[k,y,x] = smooth_depth(grey,x-spot[0]+.5+aside,y-spot[1]+.5+down)
    return np.asarray(out), deep


def smooth_depth(grey, x, y):
    """x in mm at places (pixels from the corner of a drawing) from its depth sheet, half as large: Depth() of KageBody.shader, sum for sum.

    Four texels lie round a place. Where they are of one surface their depth is blended. Where a near and a far one meet, the place is on the one with more of it.
    """
    v = np.pad(grey.astype(np.float32),2)
    x, y = (np.clip(p/2-.5,-1.5,n+.4) for p,n in ((x,grey.shape[1]),(y,grey.shape[0])))
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    f, g = x-i, y-j
    v = np.stack([v[j+2+b,i+2+a] for a,b in ((0,0),(1,0),(0,1),(1,1))])
    weight = (np.stack([(1-f)*(1-g),f*(1-g),(1-f)*g,f*g]).astype(np.float32)+1e-4)*(v>4.5)
    whole = weight.sum(0)
    low, high = np.where(weight>0,v,999).min(0), np.where(weight>0,v,0).max(0)
    nearer = weight*(v<(low+high)*.5)
    share = nearer.sum(0)
    weight = np.where(high-low>7,np.where(share*2>=whole,nearer,weight-nearer),weight)
    found = (weight*v).sum(0)/np.maximum(weight.sum(0),1e-9)
    found = np.where(whole>0,found,np.where(v.max(0)>.5,1,255))
    return np.clip((found-1)/254,0,1)*90-45


def merge(picture, depth, gear, gear_depth):
    """One drawing of his over gear. picture (h, w, 4) bytes and depth (4, h, w) mm as body() gives them, gear (4, h, w, 3) linear and gear_depth as
    proof.draw() does. Returns (h, w, 4) bytes, straight alpha."""
    there = np.isfinite(gear_depth)
    spot = there.any(0)             # everywhere else he is as he was
    alpha = picture[spot,3:].astype(np.float32)/255
    ink, under = linear(picture[spot,:3])*alpha, gear[:,spot]
    shows, there = (depth<=gear_depth)[:,spot,None], there[:,spot,None]
    light = np.where(shows,ink+under*(1-alpha),under).mean(0)
    cover = np.where(shows,alpha+there*(1-alpha),1).mean(0)
    out = picture.copy()
    out[spot] = np.concatenate([encoded(light/np.maximum(cover,1e-6)),np.round(cover*255).astype(np.uint8)],1)
    return out


def on_ground(picture, silhouette=False):
    """A straight-alpha picture on the plain ground, or as a black shape."""
    alpha = picture[:,:,3:].astype(np.float32)/255
    light = 0 if silhouette else linear(picture[:,:,:3])
    return Image.fromarray(encoded(light*alpha+linear(GROUND)*(1-alpha)))


def sheet_of(o, cells, drawn, out, name, dress=None):
    """Writes the pictures of a proof. drawn gives (colour, depth) of the gear of every cell. Returns how much of each cell the gear covers."""
    columns = min(len(cells),4)
    rows = -(-len(cells)//columns)
    w, h = (round(v*posefile.PX) for v in posefile.SPAN)
    font, small = (ImageFont.load_default(size) for size in (17,15))
    page = Image.new('RGB',(columns*(w+4)-4,rows*(h+4)-4),INKED)
    big = round(posefile.CLOSE*posefile.PX*CLOSER)
    near = Image.new('RGB',(columns*(big+4)-4,rows*(big+4)-4),INKED)
    covered = []
    for k,(cell,(gear,depth)) in enumerate(zip(cells,drawn)):
        picture = merge(*body(cell,cell.window,np.isfinite(depth),dress),gear,depth)
        at = k%columns, k//columns
        left, up = cell.window[:2]
        shown = np.array(on_ground(picture,'silhouette' in o))
        if 0<=-up<h:
            shown[-up,picture[-up,:,3]==0] = DECK
        shown = Image.fromarray(shown)
        ImageDraw.Draw(shown).text((7,4),cell.label,INKED,font)
        page.paste(shown,(at[0]*(w+4),at[1]*(h+4)))
        if 'close' in o:
            x0, y0, x1, y1 = cell.close()
            wide = np.pad(picture,((90,90),(90,90),(0,0)))
            crop = on_ground(wide[max(0,y0-up+90):y1-up+90,max(0,x0-left+90):x1-left+90]).resize((big,big),Image.Resampling.LANCZOS)
            ImageDraw.Draw(crop).text((7,4),cell.label,INKED,font,stroke_width=2,stroke_fill=GROUND)
            near.paste(crop,(at[0]*(big+4),at[1]*(big+4)))
        covered.append(np.isfinite(depth).mean())
    label = f'{o.id if "bare" not in o else "bare"}  head {o.head if o.head_file() else "bald"}  {o.set}'+('  blow' if 'blow' in o else '')
    ImageDraw.Draw(page).text((7,h-22),label,INKED,small,stroke_width=2,stroke_fill=GROUND)
    page.save(out/f'proof-{name}.png')
    if 'close' in o:
        near.save(out/f'proof-{name}-close.png')
    return covered


if __name__=='__main__':
    # The queue calls proof.py in Blender's Python, which has no Pillow, and then this file: the drawing is done here.
    import proof
    if 'save' not in posefile.options():
        proof.main()
