"""Shizune's design sheets (SAN-343).

  python shizune_proof.py render <folder> [Clip ...]   every exposure of these clips at full size, without the drawings between them. All that the sheets need by default
  python shizune_proof.py sheets <folder>              Screenshots/review/act3-sprites/shizune-design.png and shizune-close.png out of what is there

render runs this same file inside Blender: render.py with --draft's exposures and the full resolution.
"""
import json
import os
import subprocess
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
CLIPS = ['Idle','Idle@exam','Kneel','shizune.correction','shizune.correction.answer','shizune.wholeCircle','shizune.unbrokenLine']
SKY, SUN, RIDGES, GROUND, WORDS = ((210,174,79),(235,212,136),(246,234,184)), (255,251,234), ((220,194,122),(196,165,90)), (74,58,20), (60,42,14)


def inside():
    """In Blender."""
    path = here/'render.py'
    code = path.read_text(encoding='utf-8')
    for old,new in (("half = draft or '--tween' in args",'half = False'),("if key == 'Idle' and n == 0 and not half",'if False and not half')):
        assert old in code, old
        code = code.replace(old,new)
    sys.argv.append('--draft')
    exec(compile(code,str(path),'exec'),{'__name__':'__main__','__file__':str(path)})


def render(out, clips):
    from akari_proof import BLENDER
    run = subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',__file__,'--','--character','Shizune',*(clips or CLIPS)],
                         env={**os.environ,'KAGE_OUT':str(out)},capture_output=True,text=True,encoding='utf-8',errors='replace')
    if run.returncode:
        raise SystemExit(run.stdout[-3000:]+run.stderr[-2000:])


def exposure(out, clip, k):
    from PIL import Image
    entry = json.loads((Path(out)/f'{clip}.json').read_text())
    n, total = entry['frameCount'], len(entry['drawings'])
    starts = entry.get('starts') or [min(total-1,-(-i*total//n)) for i in range(n)]
    return Image.open(Path(out)/f"{clip}_{entry['drawings'][starts[k]]:02d}.png").convert('RGBA')


def scene(wide, tall, floor, sun):
    """Act III's sky behind the fights, small and plain: a sun, two low ridges, and the deck."""
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter
    t = np.linspace(0,1,floor)
    sky = np.stack([np.interp(t,[0,.55,1],[c[k] for c in SKY]) for k in range(3)],1)
    im = Image.fromarray(np.repeat(sky[:,None],wide,1).round().astype('uint8'),'RGB')
    glow = Image.new('L',im.size)
    x, y, r = sun
    ImageDraw.Draw(glow).ellipse([x-r*1.35,y-r*1.35,x+r*1.35,y+r*1.35],fill=70)
    im.paste(Image.new('RGB',im.size,SUN),mask=glow.filter(ImageFilter.GaussianBlur(r*.28)))
    big = Image.new('L',(im.width*2,im.height*2))
    ImageDraw.Draw(big).ellipse([2*(x-r),2*(y-r),2*(x+r),2*(y+r)],fill=235)
    im.paste(Image.new('RGB',im.size,SUN),mask=big.resize(im.size,Image.Resampling.LANCZOS))
    for k,(paint,high) in enumerate(zip(RIDGES,(64,34))):
        line = [(i,floor-high-(16*np.sin(i/170+k*2)+9*np.sin(i/61+k))) for i in range(0,wide+8,8)]
        shape = Image.new('L',(wide*2,floor*2))
        ImageDraw.Draw(shape).polygon([(2*x_,2*y_) for x_,y_ in [(0,floor),*line,(wide,floor)]],fill=255)
        im.paste(Image.new('RGB',im.size,paint),mask=shape.resize(im.size,Image.Resampling.LANCZOS))
    out = Image.new('RGB',(wide,tall),GROUND)
    out.paste(im,(0,0))
    return out.convert('RGBA')


def put(sheet, im, x, floor, scale=1.):
    """A picture on its feet, its hips over x."""
    from PIL import Image
    if scale!=1:
        im = im.convert('RGBa').resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.LANCZOS).convert('RGBA')
    left, top = round(x-im.width/2), round(floor-im.height*.85)
    cut = im.crop((max(0,-left),max(0,-top),im.width,im.height))
    sheet.alpha_composite(cut,(max(0,left),max(0,top)))


def sheets(out):
    from akari_proof import approved, words
    from PIL import Image
    folder = here.parents[1]/'Screenshots/review/act3-sprites'
    light = (246,234,184,255)
    # At the scale of the game: 384 px to a cell, as a sheet holds them.
    wide, bands = 2080, []
    def band(tall, sun, row):
        floor = tall-62
        im = scene(wide,tall,floor,sun)
        for picture,x,name in row:
            put(im,picture,x,floor,.5 if picture.width>700 else 1)
            words(im,(x,floor+16),name,20,light)
        bands.append(im)
    one = lambda clip,k=0: exposure(out,clip,k)
    band(660,(1180,250,120),[(one('Idle'),240,'The Lesson: her stance'),(one('shizune.correction',3),720,'She meets a string she knows'),(one('shizune.correction.answer',4),1190,'and corrects it'),(one('Kneel',4),1740,'Beaten')])
    band(560,(980,210,110),[(one('Idle@exam'),330,'The Examination: her stance'),(one('shizune.wholeCircle',8),930,'The Whole Circle, signature of The Lesson'),(one('shizune.unbrokenLine',11),1640,'The Unbroken Line, signature of The Examination')])
    others = [('KageCombat','Kage'),('Roster/Sayo','Sayo'),('Roster/Kuroe','Kuroe')]
    row = [(approved(f),190+300*i,name) for i,(f,name) in enumerate(others)]
    # approved() cuts its pictures to 520 by 400 with the deck at 350
    im = scene(wide,560,498,(1010,200,110))
    for picture,x,name in row+[(approved('Roster/OrderGuard'),1080,'Fortress Guard')]:
        im.alpha_composite(picture,(x-260,498-350))
        words(im,(x,514),name,20,light)
    for clip,x,name in (('Idle',1370,'Shizune, The Lesson'),('Idle@exam',1780,'Shizune, The Examination')):
        put(im,one(clip),x,498,.5)
        words(im,(x,514),name,20,light)
    bands.append(im)
    whole = Image.new('RGB',(wide,sum(b.height for b in bands)))
    y = 0
    for b in bands:
        whole.paste(b.convert('RGB'),(0,y))
        y += b.height
    whole.save(folder/'shizune-design.png')
    # Close: twice the size of a sheet, both stances.
    im = scene(1900,1130,1060,(800,360,210))
    put(im,one('Idle'),430,1060,1.25)
    put(im,one('Idle@exam'),1220,1060,1.25)
    words(im,(430,1078),'The Lesson',26,light)
    words(im,(1220,1078),'The Examination',26,light)
    im.convert('RGB').save(folder/'shizune-close.png')


if __name__=='__main__':
    if 'bpy' in sys.modules:
        inside()
    elif sys.argv[1]=='render':
        render(sys.argv[2],sys.argv[3:])
    else:
        sheets(sys.argv[2])
