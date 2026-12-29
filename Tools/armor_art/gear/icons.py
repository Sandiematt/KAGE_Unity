"""Kage's pictures on the item cards, cut from the drawings the fights show him with:

  icon_a_<armour id>.png      256x256    him in the armour, from the head to the waist plates      build.py icons [ids], or icons.py [ids]
  hair_<hairstyle id>.png     240x192    his head with that hair                                   icons.py hair [ids]

  python Tools/armor_art/gear/icons.py [ids | hair [ids] | all]        (in the gear swarm through a `py` job)

It reads the saved armours in Resources/Kage/Gear/Armor and builds the hair from its style, so run it again after a piece has changed. No Blender:
the armours are drawn by proof.py and composite.py, the hair by Tools/hair_art/preview.py, on his real drawings and by the rule the game uses. The eight trophies of
the later acts are not drawn on the sprite Kage yet, and their cards stay with build.py's old drawing. The helmets' cards are the drawings the helmets were made from.

A card is shown 40 to 62 pixels high (Armory, profile, results, a stage's spoils), where a whole figure would be a smudge. All ten armours are cut alike, and
so are the six hairstyles: the same Kage at the same size, and only the piece differs.
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path[:0] = [str(HERE),str(ROOT/'Tools/hair_art')]
import composite
import gearkit
import posefile
import preview
import proof

ARMOURS = ('tachibana_yoroi','ronin_yoroi','yami_yoroi','shinsen_yoroi','raiko_yoroi','kagehira_yoroi','yurei_yoroi','mugen_yoroi',
           'ikazuchi_do','shiden_yoroi')
HAIR = ('spike','messy_layers','low_ponytail','topknot','long_flowing','undercut')
CARDS = ROOT/'Assets/Kage/Resources/UI/Img'
# He stands at ease with the sword in its scabbard, so no blade lies across the armour: the throw begins so.
SET, CLIP, IMAGE = 'KageCombat', 'Throw', 0
# The cut of a card in mm: how far behind him and ahead of him, its top, and how wide he fades out at its foot and its sides. 49 mm are a metre. A soft light
# keeps black hair and dark iron from drowning in the dark cards: its middle, its reach, its colour and how strong it is.
ARMOUR = dict(size=(256,256),behind=37,ahead=27,top=100,fade=7,light=((-5,70),33,(196,140,96),.42))      # from his feet
HEAD = dict(size=(240,192),behind=34,ahead=16,top=27,fade=5,light=((-7,5),21,(196,140,96),.5))      # from his eyes


def figure(armour, head, window=(75,130,135), set=SET, clip=CLIP, image=IMAGE):
    """Kage with this armour, or none, and this head piece on one drawing: premultiplied colour in linear light at the sheet's pixels, from window's mm behind
    him, its top in mm over the deck, and as many mm wide and high as the third says. With him, where his eyes are: mm ahead and up."""
    behind, top, span = window
    side = round(span*preview.PX)
    if armour:
        # the picture of the proofs: an armour that is a whole outfit takes the old dress off him
        cell = posefile.Cell(posefile.find(set,clip),clip,image,'')
        left, over = round(-behind*posefile.PX), round(-top*posefile.PX)
        cell.window = left,over,left+side,over+side
        models = [gearkit.read(gearkit.FOLDERS[kind]/f'{id}.bytes') for kind,id in (('armor',armour),('head',head))]
        colour, depth = proof.draw(cell,models)
        picture = composite.merge(*composite.body(cell,cell.window,np.isfinite(depth),models[0]['dress']),colour,depth)
        alpha = picture[:,:,3:].astype(np.float32)/255
        light, eyes = np.concatenate([composite.linear(picture[:,:,:3])*alpha,alpha],2), cell.image['eyes']
    else:
        preview.FINE = 4
        drawings = preview.Drawings(set)
        pose = drawings.pose(clip,image)
        piece = preview.hairkit.build(head)
        parts = preview.triangles(piece,pose,preview.sway(piece,drawings,clip,image,False),False)
        light, eyes = preview.dressed(drawings,clip,image,(behind,top,side,side),parts), drawings.clips[clip]['images'][image]['eyes']
    return light, ((eyes[0]-.5)*preview.CELL_MM,(eyes[1]-.15)*preview.CELL_MM)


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
    """The cards of these armours, or of all ten."""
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


if __name__=='__main__':
    what, rest = sys.argv[1] if len(sys.argv)>1 else '', sys.argv[2:]
    if what=='all':
        done = write()+write_hair()
    else:
        done = write_hair(rest) if what=='hair' else write(sys.argv[1:])
    print('wrote',*done)
