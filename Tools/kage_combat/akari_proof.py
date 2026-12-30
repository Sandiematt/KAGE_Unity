"""Quick looks at Akari while she is being designed, and the sheets of her design proof.

  python akari_proof.py look <folder> [--full] Clip ...   render these clips and lay them side by side in <folder>/look.png. Drafts, 384 px a cell, unless --full
  python akari_proof.py render <folder>                   every picture the sheets need, at full size, one batch at a time
  python akari_proof.py sheets <folder>                   the sheets out of what is there:
      turnaround.png     front, three quarters, side and back
      line_up.png        beside Kage and Raikon at the scale the game draws them, all three out of the 384 px cells the game shows
      cells_384.png      Idle, Idle@crimson, Idle@demon and the three pose tests, pixel for pixel as in a sheet that optimize_sheets.py has shrunk
      against_the_painting.png     the painting, turned to face right, beside the sprite at the same height
      idle.gif, idle_crimson.gif, idle_demon.gif   the three idles as they breathe

Everything goes to the folder it is given, never to Assets.
"""
import json
import os
import subprocess
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

here = Path(__file__).resolve().parent
root = here.parents[1]
BLENDER = os.environ.get('BLENDER') or 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
GROUND, DARK, WORDS = (150,132,142,255), (26,20,30,255), (44,26,38,255)
CELL = 768
TURNS = (('TurnFront','Front'),('TurnThree','Three quarters'),('TurnSide','Side'),('TurnBack','Back'))
TESTS = (('TestWalk','Walk'),('TestKick','High kick'),('TestSpin','Spin'))
JOBS = (['TurnFront','TurnThree','TurnSide','TurnBack','Look','Look@crimson','Look@demon'],['Idle'],['Idle@crimson'],['Idle@demon'],['TestWalk','TestKick','TestSpin'])
STEPPED = ('Test',)         # clips whose exposures are enough: rendered as drafts, which are 384 px a cell already


def render(out, clips, *flags):
    """One Blender for these clips."""
    run = subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',str(here/'render.py'),'--','--character','Akari',*flags,*clips],
                         env={**os.environ,'KAGE_OUT':str(out)},capture_output=True,text=True,encoding='utf-8',errors='replace')
    if run.returncode:
        lines = (run.stdout+run.stderr).splitlines()
        first = next((i for i,l in enumerate(lines) if 'Traceback' in l),max(0,len(lines)-30))
        print('\n'.join(lines[first:first+40]))
        raise SystemExit(run.returncode)


def pictures(out, clip):
    """The drawings of a clip in the order they are played."""
    entry = json.loads((Path(out)/f'{clip}.json').read_text())
    return [Image.open(Path(out)/f'{clip}_{i:02d}.png').convert('RGBA') for i in entry['drawings']]


def exposures(out, clip):
    entry = json.loads((Path(out)/f'{clip}.json').read_text())
    n, total = entry['frameCount'], len(entry['drawings'])
    starts = entry.get('starts') or [min(total-1,-(-k*total//n)) for k in range(n)]
    return [Image.open(Path(out)/f"{clip}_{entry['drawings'][slot]:02d}.png").convert('RGBA') for slot in starts[:n]]


def beside(images, ground=GROUND):
    sheet = Image.new('RGBA',(sum(i.width for i in images),max(i.height for i in images)),ground)
    x = 0
    for im in images:
        sheet.alpha_composite(im,(x,0))
        x += im.width
    return sheet


def words(sheet, at, text, size=26, color=WORDS):
    try:
        font = ImageFont.truetype('segoeui.ttf',size)
    except OSError:
        font = ImageFont.load_default(size)
    ImageDraw.Draw(sheet).text(at,text,font=font,fill=color,anchor='ma')


def framed(im, wide, tall, floor, scale=1.):
    """A picture on its feet: the middle of its canvas at half of wide, its deck line at floor. scale is applied first."""
    if scale!=1:
        im = im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS)
    out = Image.new('RGBA',(wide,tall))
    x, y = round(wide/2-im.width/2), round(floor-im.height*.85)
    left, top = max(0,-x), max(0,-y)
    out.alpha_composite(im.crop((left,top,im.width,im.height)),(max(0,x),max(0,y)))
    return out


def shrunk(im):
    """As optimize_sheets.py halves a sheet: a box filter over premultiplied pixels."""
    return im.convert('RGBa').resize((im.width//2,im.height//2),Image.Resampling.BOX).convert('RGBA')


def approved(folder, clip='Idle', n=0, wide=520):
    """A drawing out of the project's own sheets, 384 px a cell, on its feet."""
    folder = root/'Assets/Kage/Art/Sprites'/folder
    library = json.loads(next(f for f in folder.glob('*_anims.json')).read_text(encoding='utf-8'))
    entry = next(c for c in library['clips'] if c['id']==clip)
    page = Image.open(folder/entry['fileName']).convert('RGBA')
    x, y, w, h = entry['images'][n]['rect']
    ax, ay = entry['images'][n]['anchor']
    out = Image.new('RGBA',(wide,400))
    out.alpha_composite(page.crop((x,page.height-y-h,x+w,page.height-y)),(round(wide/2-ax*w),round(350-(1-ay)*h)))
    return out


def turnaround(out):
    wide, tall = 680, 900
    sheet = Image.new('RGBA',(wide*4,tall),GROUND)
    for i,(clip,name) in enumerate(TURNS):
        sheet.alpha_composite(framed(pictures(out,clip)[0],wide,tall,800),(i*wide,0))
        words(sheet,(i*wide+wide//2,832),name)
    sheet.convert('RGB').save(out/'turnaround.png')


def line_up(out):
    """Every set of the game is drawn at the same size for the same cell, so equal cells stand at the game's own scale."""
    one = lambda clip: framed(shrunk(pictures(out,clip)[0]),560,400,350)
    row = [(approved('KageCombat'),'Kage'),(one('Idle'),'Akari, phase I'),(approved('Roster/Raikon'),'Raikon'),(one('Look@crimson'),'Akari, phase II'),(approved('Roster/Sayo'),'Sayo')]
    width = sum(im.width for im,_ in row)
    sheet = Image.new('RGBA',(width,900))
    for k,(ground,color) in enumerate(((GROUND,WORDS),(DARK,(214,190,204,255)))):
        sheet.paste(ground,(0,450*k,width,450*k+450))
        x = 0
        for im,name in row:
            sheet.alpha_composite(im,(x,450*k))
            words(sheet,(x+im.width//2,450*k+392),name,20,color)
            x += im.width
    sheet.convert('RGB').save(out/'line_up.png')


def cells(out):
    wide, tall = 520, 400
    still = [(shrunk(pictures(out,clip)[0]),name) for clip,name in (('Idle','Idle, phase I'),('Look@crimson','Idle@crimson, phase II'),('Look@demon','Idle@demon, phase III'))]
    rows = [still]+[[(im if im.width<CELL else shrunk(im),f'{name} {k+1}') for k,im in enumerate(exposures(out,clip))] for clip,name in TESTS]
    sheet = Image.new('RGBA',(wide*4,(tall+30)*sum(-(-len(row)//4) for row in rows)),GROUND)
    y = 0
    for row in rows:
        for i,(im,name) in enumerate(row):
            at = (i%4)*wide+(wide//2 if len(row)<4 else 0), y+(i//4)*(tall+30)
            sheet.alpha_composite(framed(im,wide,tall,360),at)
            words(sheet,(at[0]+wide//2,at[1]+384),name,18)
        y += (tall+30)*(-(-len(row)//4))
    sheet.convert('RGB').save(out/'cells_384.png')


def against_the_painting(out):
    """Both from the eye to the deck at one height."""
    art = Image.open(root/'docs/reference/akari_ten_rings_weapon.png').convert('RGBA').transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    entry = json.loads((out/'Look.json').read_text())
    mine = pictures(out,'Look')[0]
    eye = (entry['images'][0]['eye'][1]-.15)*CELL       # px over the deck
    scale = eye/(1372-225)                              # the painting's soles and her eye in it
    art = art.resize((round(art.width*scale),round(art.height*scale)),Image.Resampling.LANCZOS)
    sheet = Image.new('RGBA',(1500,860),GROUND)
    sheet.alpha_composite(art,(400-art.width//2,round(790-1372*scale)))
    sheet.alpha_composite(framed(mine,800,860,790),(700,0))
    words(sheet,(400,812),'The painting, mirrored')
    words(sheet,(1100,812),'The sprite')
    sheet.convert('RGB').save(out/'against_the_painting.png')


def loop(out, clip, name):
    frames = [framed(shrunk(im),520,400,350) for im in pictures(out,clip)]
    entry = json.loads((out/f'{clip}.json').read_text())
    flat = []
    for im in frames:
        ground = Image.new('RGBA',im.size,GROUND)
        ground.alpha_composite(im)
        flat.append(ground.convert('RGB'))
    seconds = entry['frameCount']/entry['fps']
    step = max(1,round(len(flat)/(seconds*25)))
    flat = flat[::step]
    flat[0].save(out/name,save_all=True,append_images=flat[1:],duration=round(1000*seconds/len(flat)),loop=0)


if __name__=='__main__':
    task, out, *clips = sys.argv[1:]
    out = Path(out).resolve()
    out.mkdir(parents=True,exist_ok=True)
    if task=='look':
        full = '--full' in clips
        clips = [c for c in clips if c!='--full']
        render(out,clips,*([] if full else ['--draft']))
        count = lambda c: len(json.loads((out/f'{c}.json').read_text())['images'])
        found = [Image.open(out/f'{c}_{i:02d}.png').convert('RGBA') for c in clips for i in range(count(c))]
        beside(found).convert('RGB').save(out/'look.png')
        print(out/'look.png',len(found),'drawings')
    elif task=='render':
        for job in JOBS:
            render(out,job,*(['--draft'] if job[0].startswith(STEPPED) else []))
    elif task=='sheets':
        for make in (turnaround,line_up,cells,against_the_painting):
            make(out)
        loop(out,'Idle','idle.gif')
        loop(out,'Idle@crimson','idle_crimson.gif')
        loop(out,'Idle@demon','idle_demon.gif')
        print('\n'.join(str(p) for p in sorted(out.glob('*.png')) if '_0' not in p.name and '_1' not in p.name))
    else:
        raise SystemExit(__doc__)
