"""The painting's skirt and the sprite's, cut out at one scale and laid side by side.   py skirt_compare.py [folder with Look.json and Look_00.png]
Render first, in Tools/kage_combat:  py akari_proof.py look "<folder>" --full Look      Writes skirt_compare.png beside this file, and skirt_overlay.png: the painting's outline over the sprite."""
import json, sys
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter
here = Path(__file__).resolve().parent
sys.path.insert(0,str(here.parents[2]/'Tools/kage_combat')); sys.dont_write_bytecode = True
import akari_proof as a
O = Path(sys.argv[1]) if len(sys.argv)>1 else here/'skirt'
k = (json.loads((O/'Look.json').read_text())['images'][0]['eye'][1]-.15)*768/(1372-225)     # px of the sprite for one of the painting's
Z, BOX = 1.35, (230,490,930,1160)
art = Image.open(here/'refs/AKARI_facing_right.png').convert('RGB').crop(BOX)
g = Image.new('RGBA',(800,860),a.GROUND)
g.alpha_composite(a.framed(a.pictures(O,'Look')[0],800,860,790))
top = 790-(1372-BOX[1])*k
size = (round(700*Z),round(670*Z))
left, right = art.resize(size,3), g.convert('RGB').crop((round(400-370*k),round(top),round(400+330*k),round(top+670*k))).resize(size,3)
o = Image.new('RGB',(size[0]*2+20,size[1]),(255,255,255))
o.paste(left,(0,0)); o.paste(right,(size[0]+20,0)); o.save(here/'skirt_compare.png')
edge = left.convert('L').filter(ImageFilter.FIND_EDGES).point(lambda v: 255 if v>70 else 0)
over = right.copy(); over.paste((0,255,220),(0,0),edge); over.save(here/'skirt_overlay.png')
print(here/'skirt_compare.png')
