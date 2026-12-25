"""Kage's pictures on the item cards, cut from the drawings the fights show him with:

  icon_a_<armour id>.png      256x256    him in the armour, from the head to the waist plates      build.py icons [ids], or icons.py [ids]
  hair_<hairstyle id>.png     240x192    his head with that hair                                   icons.py hair [ids]
  armory_ghost.png            1500x960   the faint shape of him behind a weapon in the Armory      icons.py ghost

  python Tools/armor_art/gear/icons.py [ids | hair [ids] | ghost | all]        (in the gear swarm through a `py` job)

It reads the saved armours in Resources/Kage/Gear/Armor and builds the hair from its style, so run it again after a piece has changed. No Blender:
Tools/hair_art/preview.py draws gear on his real drawings by the rule the game uses. The trophy armours are not drawn on the sprite Kage, and their cards stay
with build.py's old drawing. The helmets' cards are the drawings the helmets were made from.

A card is shown 40 to 62 pixels high (Armory, profile, results, a stage's spoils), where a whole figure would be a smudge. All eight armours are cut alike, and
so are the six hairstyles: the same Kage at the same size, and only the piece differs.
"""
import json
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path[:0] = [str(HERE),str(ROOT/'Tools/hair_art')]
import preview

ARMOURS = ('tachibana_yoroi','ronin_yoroi','yami_yoroi','shinsen_yoroi','raiko_yoroi','kagehira_yoroi','yurei_yoroi','mugen_yoroi')
HAIR = ('spike','messy_layers','low_ponytail','topknot','long_flowing','undercut')
CARDS = ROOT/'Assets/Kage/Resources/UI/Img'
# He stands at ease with the sword in its scabbard, so no blade lies across the armour: the throw begins so.
SET, CLIP, IMAGE = 'KageCombat', 'Throw', 0
# The cut of a card in mm: how far behind him and ahead of him, its top, and how wide he fades out at its foot and its sides. 49 mm are a metre. A soft light
# keeps black hair and dark iron from drowning in the dark cards: its middle, its reach, its colour and how strong it is.
ARMOUR = dict(size=(256,256),behind=37,ahead=27,top=100,fade=7,light=((-5,70),33,(196,140,96),.42))      # from his feet
HEAD = dict(size=(240,192),behind=34,ahead=16,top=27,fade=5,light=((-7,5),21,(196,140,96),.5))      # from his eyes
GHOST = (29,12,10)          # the old one's colour. The Armory shows it at a third


def figure(armour, head, window=(75,130,135), set=SET, clip=CLIP, image=IMAGE):
    """Kage with this armour, or none, and this head piece on one drawing: premultiplied colour in linear light at the sheet's pixels, from window's mm behind
    him, its top in mm over the deck, and as many mm wide and high as the third says. With him, where his eyes are: mm ahead and up."""
    preview.FINE = 2 if armour else 4       # an armour has many triangles: the four samples a pixel the game has
    drawings = preview.Drawings(set)
    pose = drawings.pose(clip,image)
    parts = preview.Armour(armour).triangles(pose,False,0) if armour else []
    piece = preview.hairkit.build(head)
    parts = parts+preview.triangles(piece,pose,preview.sway(piece,drawings,clip,image,False),False)
    behind, top, span = window
    side = round(span*preview.PX)
    eyes = drawings.clips[clip]['images'][image]['eyes']
    return preview.dressed(drawings,clip,image,(behind,top,side,side),parts), ((eyes[0]-.5)*preview.CELL_MM,(eyes[1]-.15)*preview.CELL_MM)


def smooth(t):
    t = np.clip(t,0,1)
    return t*t*(3-2*t)


def card(armour, head, cut, eyes=False):
    """A card of him. It is made smaller in linear light, so that a thin bright edge keeps its weight, and he fades out at its foot and where cloth runs off its
    sides. With eyes, the cut is measured from them and not from his feet."""
    window = behind, top, _ = 75, 130, 135
    light, (ahead,up) = figure(armour,head,window)
    if not eyes:
        ahead = up = 0
    (w,h), k = cut['size'], preview.PX
    wide = cut['behind']+cut['ahead']
    high = wide*h/w
    x, y = (behind+ahead-cut['behind'])*k, (top-up-cut['top'])*k
    small = np.stack([np.asarray(Image.fromarray(np.ascontiguousarray(light[:,:,c])).resize((w,h),Image.Resampling.LANCZOS,(x,y,x+wide*k,y+high*k)))
                      for c in range(4)],2).clip(0,1)
    left, down = (np.arange(w)+.5)*wide/w, (np.arange(h)+.5)*high/h
    small *= (smooth((high-down)/cut['fade'])[:,None]*(smooth(left/cut['fade'])*smooth((wide-left)/cut['fade']))[None,:])[:,:,None]
    if 'light' in cut:
        (x0,y0), reach, tint, strong = cut['light']
        far = np.hypot(left[None,:]-cut['behind']-x0,cut['top']-down[:,None]-y0)/reach
        glow = strong*smooth(1-far)[:,:,None]
        small = small+np.concatenate([glow*preview.LIGHT[list(tint)],glow],2)*(1-small[:,:,3:])
    cover = small[:,:,3:]
    colour = preview.srgb(np.where(cover>.004,small[:,:,:3]/np.maximum(cover,1e-4),0).clip(0,1))
    return Image.fromarray(np.concatenate([np.asarray(colour,np.uint8)[:,:,:3],np.round(cover*255).astype(np.uint8)],2))


def write(ids=(), folder=CARDS):
    """The cards of these armours, or of all eight."""
    ids = list(ids or ARMOURS)
    for id in ids:
        assert id in ARMOURS, f'{id} is not drawn on the sprite Kage'
        card(id,'spike',ARMOUR).save(Path(folder)/f'icon_a_{id}.png')
    return ids


def write_hair(ids=(), folder=CARDS):
    ids = list(ids or HAIR)
    for id in ids:
        assert id in HAIR, f'{id} is no hairstyle'
        card(None,id,HEAD,True).save(Path(folder)/f'hair_{id}.png')
    return ids


def write_ghost(folder=CARDS):
    """His shape with an arm stretched out ahead of him, as if he held the weapon that turns before him: the throw of a kunai."""
    name, clip, image = 'KageBare', 'Kunai', 6
    home = preview.SPRITES/name
    entry = next(c for c in json.loads(next(home.glob('*_anims.json')).read_text(encoding='utf8'))['clips'] if c['id']==clip)
    if 'headAnchor' in entry['images'][image]:      # a bald drawing needs its hair
        shape = figure(None,'spike',(75,115,150),name,clip,image)[0][:,:,3]
    else:
        page = Image.open(home/entry['fileName']).convert('RGBA')
        x, y, w, h = entry['images'][image]['rect']
        shape = np.asarray(page.crop((x,page.height-y-h,x+w,page.height-y)))[:,:,3].astype(np.float32)/255
    rows, columns = (np.flatnonzero((shape>.5).any(a)) for a in (1,0))
    shape = np.pad(shape[rows[0]:rows[-1]+1,columns[0]:columns[-1]+1],4)
    # as high as the old one, his feet and his back where they were
    scale = 950/(rows[-1]-rows[0]+1)
    big = Image.fromarray(np.round(shape*255).astype(np.uint8)).resize((round(shape.shape[1]*scale*2),round(shape.shape[0]*scale*2)),Image.Resampling.BICUBIC)
    big = np.asarray(big.filter(ImageFilter.GaussianBlur(3))).astype(np.float32)/255
    sharp = Image.fromarray(np.round(smooth((big-.42)/.16)*255).astype(np.uint8)).resize((big.shape[1]//2,big.shape[0]//2),Image.Resampling.LANCZOS)
    alpha = Image.new('L',(1500,960))
    pad = round(4*scale)
    alpha.paste(sharp,(107-pad,957-sharp.height+pad))
    ghost = Image.new('RGBA',alpha.size,GHOST+(255,))
    ghost.putalpha(alpha)
    ghost.save(Path(folder)/'armory_ghost.png')
    return ['ghost']


if __name__=='__main__':
    what, rest = sys.argv[1] if len(sys.argv)>1 else '', sys.argv[2:]
    if what=='all':
        done = write()+write_hair()+write_ghost()
    else:
        done = write_hair(rest) if what=='hair' else write_ghost() if what=='ghost' else write(sys.argv[1:])
    print('wrote',*done)
