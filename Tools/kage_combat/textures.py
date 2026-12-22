"""Deterministic stage, target and linear brush textures. Requires Pillow and numpy.

Name any of masks, arena, dummy or shadow to rebuild only those.
"""
import math
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageColor, ImageDraw, ImageFilter

assets = Path(__file__).resolve().parents[2]/'Assets/Kage'
art = assets/'CombatLab/Art'
paint = assets/'Resources/Kage/Ink'  # the game's too
rng = np.random.default_rng(419)
rand = rng.uniform
sin,cos,pi = math.sin,math.cos,math.pi
wanted = sys.argv[1:] or ['masks','arena','dummy','shadow']

def noise(w,h,cols,rows):
    seed = rng.random((rows,cols),dtype=np.float32)
    return np.asarray(Image.fromarray(seed).resize((w,h),Image.Resampling.BICUBIC))-.5

def mask(folder,name,a):
    Image.fromarray(np.uint8(np.clip(a,0,1)*255)).save(folder/(name+'.png'))

def smooth(points,steps=10):
    # Catmull-Rom through the control points.
    pts=[np.array(a,float) for a in (points[0],*points,points[-1])]
    out=[]
    for a,b,c,d in zip(pts,pts[1:],pts[2:],pts[3:]):
        for i in range(steps):
            t=i/steps
            out.append(tuple(.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3)))
    return out+[tuple(pts[-1])]

def taper(count,thick,end,start=None):
    # Brush pressure: press in quickly, then lift toward the end.
    return [max(end,thick*math.sin(pi*min(1,.22+.78*i/(count-1)))) if start is None
            else start+(end-start)*i/(count-1) for i in range(count)]

class Brush:
    def __init__(self,canvas,scale,offset=0):
        self.d=ImageDraw.Draw(canvas,'RGBA')
        self.scale=scale
        self.offset=offset

    def xy(self,x,y):
        return (round((x+self.offset)*self.scale),round(y*self.scale))

    def fill(self,points,c):
        self.d.polygon([self.xy(x,y) for x,y in points],c)

    def line(self,points,c,width=1):
        self.d.line([self.xy(x,y) for x,y in points],c,max(1,round(width*self.scale)),joint='curve')

    def wash(self,x,y,rx,ry,c):
        self.d.ellipse((self.xy(x-rx,y-ry),self.xy(x+rx,y+ry)),c)

    def stroke(self,points,thick,c):
        # Variable-pressure stroke through a chain of control points.
        left,right=[],[]
        for i,(x,y) in enumerate(points):
            a,b=points[max(0,i-1)],points[min(len(points)-1,i+1)]
            dx,dy=b[0]-a[0],b[1]-a[1]
            r=thick[i]/max(.001,math.hypot(dx,dy))
            left.append((x+dy*r,y-dx*r))
            right.append((x-dy*r,y+dx*r))
        self.fill(left+right[::-1],c)

if 'masks' in wanted:
    v,u = np.mgrid[0:1:256j,0:1:512j]
    mask(art,'Crescent',1-abs(v-.5)*2/(.002+np.sin(np.pi*u)**.65))
    mask(paint,'Bristles',.5+.47*noise(512,256,9,180)+.31*noise(512,256,38,250)
         +.37*noise(512,256,4,42)+.18*noise(512,256,210,250))

if 'arena' in wanted:
    rng = np.random.default_rng(419)
    rand = rng.uniform
    w,h = 2304,1296
    X,Y = np.meshgrid(np.arange(w),np.arange(h))
    cloud = noise(w,h,6,15)*9+noise(w,h,10,60)*5
    mist = np.clip((Y+cloud*7)/800,0,1)
    sky = np.array([194,166,148])+mist[:,:,None]*np.array([56,68,53])
    # Everything below is drawn at S times the design size and reduced at the end,
    # so every silhouette keeps a smooth brush edge.
    S = 4
    img = Image.fromarray(np.uint8(sky)).resize((w*S,h*S),Image.Resampling.BICUBIC)
    # Vermilion sun with a slow hand-pressed wobble in place of a noisy rim.
    box = (1160-206,421-206,1160+206,421+206)
    v,u = np.mgrid[0:412*S,0:412*S]/S-206
    rim = 196+sum(a*np.sin(k*np.arctan2(v,u)+b) for k,a,b in ((3,.7,.4),(7,.45,2.1),(17,.25,1.2)))
    cover = np.clip((rim-np.hypot(u,v))*S*.7+.5,0,1)
    tone = np.asarray(Image.fromarray(np.float32(mist[box[1]:box[3],box[0]:box[2]])).resize((412*S,412*S),Image.Resampling.BICUBIC))
    sun = np.stack([211+tone*20,53+tone*40,44+tone*26],axis=-1)
    img.paste(Image.fromarray(np.uint8(sun)),(box[0]*S,box[1]*S),Image.fromarray(np.uint8(cover*255)))
    p = Brush(img,S)

    def pine(x,y,size,c):
        # Distant conifer: a tapering stem with drooping, feathered boughs.
        p.stroke([(x,y),(x+.01*size,y-size*.5),(x,y-size*1.04)],[size*.022,size*.013,.05],c)
        for j in range(15):
            a = (j+rand(.2,.9))/15
            b = rand(.2,.36)*size*a**.8*(-1 if j%2 else 1)
            t = y-size*(1.02-a*.88)
            sag = abs(b)*rand(.2,.42)
            p.stroke(smooth([(x,t),(x+b*.5,t+sag*.45),(x+b,t+sag)],8),
                     taper(17,size*.034*(.35+a),.05),c)

    for j,c in enumerate(['#c3b09c','#a3968d','#807e7a','#4a5355']):
        heights = np.array([[452,385,577,431,592,638,570,398,514,298,435],
                           [576,491,658,581,656,762,649,559,455,571,397],
                           [515,633,559,724,751,798,777,696,688,528,462],
                           [631,697,745,793,860,858,820,814,714,649,576]])[j]
        ridge = np.interp(np.arange(w),np.linspace(0,w,len(heights)),heights)
        for n,a in [(38,72),(149,28),(470,11),(1220,4)]:
            ridge += noise(w,1,n,1)[0]*a
        p.fill(list(zip(range(w),ridge.tolist()))+[(w,h),(0,h)],c)
        for x in range(0,w,3):
            y = ridge[x]
            if j<3:
                p.line([(x,y),(x-rand(0,85),y+rand(0,130))],(75,64,49,14),rand(1,5))
            else:
                pine(x,y+18,rand(10,90)*(.3+abs(x-1152)/1200),c)
        for iy in range(300*S,930*S):
            y=iy/S
            p.d.line((0,iy,w*S,iy),(248,231,203,int(230*np.clip((y-415-j*55)/300,0,1))))
    wide = Image.new('RGB',(3072*S,h*S),'#221e25')
    wide.paste(img,(384*S,0))
    del sky, cloud, mist, X, Y, u, v, rim, cover, tone, sun, img

    p=Brush(wide,S,384)
    # Long trailing kasumi clouds with pale scalloped crowns.
    for cx,cy,r in [(420,445,370),(1730,470,260),(840,518,190),(1342,400,147),
                    (680,665,230),(1580,724,376),(2030,577,308),(638,354,140)]:
        lobes=[(rand(-.8,.8),rand(.1,.38),rand(.028,.125)) for _ in range(19)]
        for phase in range(4):
            pts=[]
            for i in range(181):
                t=(i/90-1)
                crest=max([0]+[a*math.sqrt(1-((t-x)/b)**2) for x,b,a in lobes if abs(t-x)<b])
                pts.append((cx+r*t,cy-r*(crest*.86+.004*sin(40*t))*(1-t*t)+phase*4))
            p.fill(pts+[(cx+1.4*r,cy+4+phase*4),(cx-.9*r,cy+4+phase*4)],(255,239,200,32))
            if not phase:p.line(pts,(255,238,208,154),1.1)
        for _ in range(13):
            x,y=rand(cx-r,cx+r),cy+rand(0,26)
            p.wash(x,y,rand(20,r*.86),rand(.3,2.3),(255,243,207,74))

    # Distant cranes painted as paired, tapering brush strokes.
    for i in range(10):
        x,y=rand(1340,1620),rand(266,375)
        r=rand(6,17)
        for sign in (-1,1):
            p.stroke([(x,y),(x+sign*r*.37,y-r*.49),(x+sign*r,y-r*.64)],[1.1,r*.098,.1],'#573e3a')

    def needles(x,y,size,color):
        # A cloud-pruned bough: overlapping domes of soft ink, each finished with a
        # fan of tapering needles and a few dry strokes where the light catches.
        ink=ImageColor.getrgb(color)
        lit=tuple(min(255,c+k) for c,k in zip(ink,(34,37,43)))
        count=7
        order=sorted(range(count),key=lambda i:-abs(i-(count-1)/2))
        for i in order:
            s=2*i/(count-1)-1
            r=size*rand(.27,.36)*(1-.38*abs(s))
            cx=x+s*size*.84+rand(-.04,.04)*size
            cy=y-(1-s*s)*size*.2+rand(-.03,.03)*size
            dome=[(cx+r*cos(a),cy-sin(a)*r*(.74 if a<pi else .16)) for a in np.linspace(0,2*pi,44)]
            p.fill(dome,color)
            for _ in range(26):
                a=rand(.05,pi-.05)
                reach=r*rand(1.02,1.3)
                root=(cx+r*.45*cos(a),cy-r*.33*sin(a))
                tip=(cx+reach*cos(a),cy-reach*.8*sin(a))
                p.stroke([root,tip],[r*.042,.04],color)
            for _ in range(13):
                a=rand(.35,2.8)
                k=rand(.28,.5)
                p.stroke([(cx+r*k*cos(a),cy-r*k*.7*sin(a)),(cx+r*.86*cos(a),cy-r*.64*sin(a))],
                         [.05,r*.021],(*lit,110))

    def black_pine(x,y,size,direction,color):
        def xy(u,v): return x+u*direction*size,y-v*size
        spine=[(0,-.05),(.06,.29),(.01,.45),(.14,.61),(.16,.72),(.32,.9),(.31,1.02)]
        trunk=smooth([xy(*a) for a in spine],12)
        girth=np.interp(np.linspace(0,6,len(trunk)),range(7),(.06,.043,.035,.028,.021,.012,.002))
        p.stroke(trunk,[size*g for g in girth],color)
        for i in range(1,len(spine)):
            u,v=spine[i]
            for side in (-1,1):
                reach=side*rand(.27,.6)*(1-.58*v)
                branch=[xy(u,v),xy(u+reach*.22,v+.025),xy(u+reach*.53,v-.04),
                        xy(u+reach*.78,v-.016),xy(u+reach,v+.052)]
                limb=smooth(branch,8)
                p.stroke(limb,[size*k for k in np.interp(np.linspace(0,4,len(limb)),range(5),(.022,.019,.011,.007,.0005))],color)
                for j in range(2,5):
                    bx,by=branch[j]
                    dx,dy=direction*side*rand(.05,.16)*size,rand(.035,.115)*size
                    p.stroke([(bx,by),(bx+dx*.42,by-dy*.88),(bx+dx,by-dy)],
                             [size*.008,size*.004,.5],color)
                    needles(bx+dx,by-dy,size*rand(.105,.17),color)
        needles(*xy(.33,1.024),size*.19,color)
        for i in range(18):
            u=rand(-.032,.032)
            p.line(smooth([xy(t+u,b) for t,b in spine[:3]],10),(191,152,100,28),.8)

    dark='#201e25'
    for sign in (-1,1):
        for i in range(6):
            x=1152+sign*rand(724,1120)
            black_pine(x,903,rand(166,326),-sign,'#646361')
        black_pine(1152+sign*866,905,431,-sign,'#38383d')
        black_pine(1152+sign*976,929,606,-sign,'#24232b')
        # Lacquered pillars and brass collars.
        for i in (800,1022,1258,1470):
            x=1152+sign*i
            for dx in range(-31,32):
                t=(dx+31)/62
                light=max(0,1-abs(t-.28)*1.85)
                p.line([(x+dx,0),(x+dx,911)],(int(33+light*86),int(24+light*24),int(29+light*15)),1.4)
            for _ in range(76):
                u,v=rand(x-27,x+27),rand(40,876)
                p.line([(u,v),(u+.6,v+rand(12,154))],(11,7,12,44),.55)
            for y in (307,751,851):
                p.fill([(x-38,y),(x+38,y),(x+38,y+43),(x-38,y+43)],'#191921')
                for b in [3,37]:
                    p.line([(x-38,y+b),(x+38,y+b)],'#a97944',2)
                for b in (-26,0,26):
                    p.wash(x+b,y+20,3,3,'#c99b5e')
        x=1152+sign*690
        for dx in range(-56,57):
            l=1+.14*sin(.17*dx)+.06*sin(.45*dx)
            p.line([(x+dx,135),(x+dx,541+abs(dx)*.71)],(int(175*l),int(41*l),int(39*l)),1.55)
        for dx in (-49,49):
            p.line([(x+dx,156),(x+dx,563)],'#e9ac69',1.3)
        p.line([(x-51,570),(x,534),(x+51,570)],'#e9ac69',1.4)
        for r in (35,25):
            p.line([(x+r*cos(a),420+r*sin(a)) for a in np.linspace(0,2*pi,114)],'#ffd394',2.5)
        p.fill([(x-21,448),(x+9,408),(x,409),(x+26,389),(x+4,425),(x+9,425)],'#ffdda8')
        for i in range(5):
            edge=[(1152+sign*(316+t*1292),104+322*t**.73-i*17) for t in np.linspace(0,1,80)]
            p.fill(edge+[(1152+sign*1608,0),(1152+sign*302,0)],dark if i%2==0 else '#642d29')
            p.line(edge,'#a15a37' if i==1 else '#18151a',2)
        for _ in range(105):
            x,y=1152+sign*rand(284,1130),rand(210,857)
            r=rand(1,10)
            p.stroke([(x-r,y+2),(x,y),(x+r*.82,y-r*.7)],[.1,r*.27,.1],'#b8342b')

    # Receding planks with tapered end joints, knots and flowing growth rings.
    seams=[896,931,977,1042,1130,1251,1410]
    for row,(top,base) in enumerate(zip(seams,seams[1:])):
        for iy in range(top*S,min(base*S,h*S)):
            y=iy/S
            t=(y-top)/(base-top)
            light=.97-(y-900)*.00163+.07*sin(t*pi)
            p.line([(-384,y),(2688,y)],tuple(round(c*light) for c in (136,78,49)),.5)
        knots=[(rand(-374,2678),rand(top+6,base-6),rand(37,112)) for _ in range(12)]
        for _ in range(540):
            x=rand(-480,2590)
            y=rand(top+2,base-3)
            length=rand(32,605)
            colors=[(255,181,93,41),(46,21,23,72),(54,25,17,48)]
            points=[]
            local=[k for k in knots if x-144<k[0]<x+length+144]
            for t in np.linspace(0,1,31):
                xx=x+t*length
                yy=y+.61*sin(xx/41+y)+.28*sin(xx/9+y*.71)
                for a,b,r in local:
                    yy+=math.copysign(6*math.exp(-((xx-a)/r)**2-abs(y-b)/8),y-b)
                points.append((xx,yy))
            p.line(points,colors[_%3],rand(.35,1.25))
        for x,y,r in knots:
            p.wash(x,y,r*.29,1.37,'#532c23')
            for k in range(1,4):
                p.line([(x+r*cos(t)*(.32+k*.16),y+(k+1.9)*sin(t)) for t in np.linspace(0,6.16,57)],(41,16,17,112),.72)
        for i in range(-8,9):
            a=(i+.48*(row%2))*630
            x=1152+a*(.46+(top-896)*.0012)
            end=1152+a*(.46+(base-896)*.0012)
            p.line([(x,top),(end,base)],'#301c1c',2.4)
            p.line([(x+3,top),(end+3,base)],(240,160,79,125),1)
        p.line([(-384,top),(2688,top)],'#2d181a',4.5)
        p.line([(-384,top+3),(2688,top+3)],'#bd7847',1.25)
    # Reduce to the 300 PPU sprite. The box average is what smooths the ink edges.
    wide = wide.reduce(S//2)
    # Grain at print scale. Keep processing bounded to one band at a time.
    for top in range(0,wide.height,256):
        box=(0,top,wide.width,min(top+256,wide.height))
        rgb=np.asarray(wide.crop(box),dtype=np.float32)
        rgb+=rng.normal(0,2.8,(*rgb.shape[:2],1)).astype(np.float32)
        wide.paste(Image.fromarray(np.uint8(np.clip(rgb,0,255))),box)
    wide.save(art/'Arena.png')

if 'dummy' in wanted:
    # Straw training post in ink and wash. Units are 1/100 of a world unit, painted
    # at 16x and reduced to the 400 PPU sprite.
    rng = np.random.default_rng(77)
    rand = rng.uniform
    Q = 16
    W,H = 144,232
    im = Image.new('RGBA',(W*Q,H*Q))
    p = Brush(im,Q)
    ink = '#17121a'
    crimson,scarlet,wine = '#c6142e','#f0333f','#76101f'

    def outline(points,thick,closed=True,wobble=.28):
        # Contour with brush pressure, swelling on the shaded lower right.
        pts=[a for a,b in zip(points,[None,*points]) if b is None or math.dist(a,b)>.02]
        if closed and math.dist(pts[0],pts[-1])<.02: pts.pop()
        phase=rand(0,6)
        waves=max(1,round(len(pts)*.11/(2*pi)))*2*pi/len(pts)
        width=[thick*(1+wobble*sin(i*waves+phase)+.22*(x-72)/40) for i,(x,y) in enumerate(pts)]
        if closed:
            # Two arcs, because one ring-shaped polygon cancels where it overlaps.
            m=len(pts)//2
            p.stroke(pts[:m+2],width[:m+2],ink)
            pts,width=pts[m:]+pts[:2],width[m:]+width[:2]
        p.stroke(pts,width,ink)

    def painted(points,color,thick=.85):
        p.fill(points,color)
        outline(points,thick)

    def beam(points,color,shade,light,thick=.85):
        p.fill(points,color)
        xs=[a for a,_ in points]; ys=[b for _,b in points]
        # Clip the wood grain to the beam.
        layer=Image.new('RGBA',im.size)
        q=Brush(layer,Q)
        lo,hi,top,base=min(xs),max(xs),min(ys),max(ys)
        if hi-lo>base-top:
            q.fill([(lo,top+(base-top)*.62),(hi,top+(base-top)*.56),(hi,base),(lo,base)],shade)
            for _ in range(16):
                y=rand(top,base); x=rand(lo,hi); n=rand(9,34)
                q.stroke(smooth([(x,y),(x+n*.5,y+rand(-.7,.7)),(x+n,y+rand(-.5,.5))],5),taper(11,.24,.02),shade if _%3 else light)
        else:
            q.fill([(lo+(hi-lo)*.63,top),(hi,top),(hi,base),(lo+(hi-lo)*.56,base)],shade)
            for _ in range(20):
                x=rand(lo,hi); y=rand(top,base); n=rand(9,30)
                q.stroke(smooth([(x,y),(x+rand(-.7,.7),y+n*.5),(x+rand(-.4,.4),y+n)],5),taper(11,.24,.02),shade if _%3 else light)
        mask=Image.new('L',im.size)
        ImageDraw.Draw(mask).polygon([(round(a*Q),round(b*Q)) for a,b in points],255)
        clipped=Image.composite(layer,Image.new('RGBA',im.size),mask)
        im.alpha_composite(clipped)
        outline(points,thick)

    # Splayed foot, upright and a short striking bar behind the straw.
    beam(smooth([(20,229.5),(21,222),(33,217.5),(72,215),(111,217.5),(123,222),(124,229.5),(110,230.6),(72,230.9),(34,230.6),(20,229.5)],8),
         '#5a2a24','#35181b','#a4573a')
    beam([(60,168),(84,168),(85.5,218),(58.5,218)],'#6b3328','#3e1c1d','#b0633f')
    beam(smooth([(19,81),(20,76.5),(34,77),(72,79),(110,77),(124,76.5),(125,81),(125,88),(123.5,92),(110,91.5),(72,93),(34,91.5),(20.5,92),(19,88),(19,81)],6),
         '#7b3d2b','#46211f','#bd7046')
    for side in (-1,1):
        band=[(72+side*a,b) for a,b in smooth([(45,76.6),(50,75.9),(50.6,84),(50,92.8),(45,92.2),(44.4,84),(45,76.6)],7)]
        painted(band,'#231c26',.6)
        p.stroke([(72+side*46.3,78.5),(72+side*46.2,85)],[.1,.38],'#5d5262')

    def straw(top,base,radius,tuft):
        """One bound bundle. radius(t) gives its half-width from top to base."""
        n=140
        left=[(72-radius(i/n),top+(base-top)*i/n) for i in range(n+1)]
        right=[(144-a,b) for a,b in left]
        crown=[(72+radius(0)*cos(a),top-tuft*sin(a)) for a in np.linspace(0,pi,30)]
        skirt=[(72-radius(1)*cos(a),base+2.6*sin(a)) for a in np.linspace(0,pi,30)]
        shape=left+skirt+right[::-1]+crown
        mask=Image.new('L',im.size)
        ImageDraw.Draw(mask).polygon([(round(a*Q),round(b*Q)) for a,b in shape],255)
        # Three soft washes model the cylinder. Reeds follow its nipped waist.
        y0=int((top-tuft-1)*Q); y1=int((base+4)*Q)
        yy,xx=np.mgrid[y0:y1,0:W*Q].astype(np.float32)/Q
        t=np.clip((yy-top)/(base-top),0,1)
        r=np.interp(t,np.linspace(0,1,n+1),[radius(i/n) for i in range(n+1)]).astype(np.float32)
        a=np.clip((xx-72)/r,-1,1)
        grain=np.asarray(Image.fromarray(rng.random((6,300),dtype=np.float32)).resize((W*Q,y1-y0),Image.Resampling.BICUBIC))-.5
        light=.72-.62*np.abs(a+.28)**1.7+.2*grain
        palette=np.array([(92,48,33),(148,88,45),(203,143,74),(236,190,112),(250,221,158)],np.float32)
        # Narrow ramps between flat tones keep the cel look without a hard pixel step.
        level=np.clip(light*4.6,0,3.999); step=np.floor(level); f=np.clip((level-step-.5)*5+.5,0,1)[...,None]
        index=step.astype(int)
        rgb=palette[index]*(1-f)+palette[np.minimum(index+1,4)]*f
        body=Image.fromarray(np.uint8(rgb)).convert('RGBA')
        im.paste(body,(0,y0),mask.crop((0,y0,W*Q,y1)))
        layer=Image.new('RGBA',im.size)
        q=Brush(layer,Q)
        for i in range(int(radius(.5)*5)):
            k=rand(-.96,.96)
            start=rand(-.05,.75); length=rand(.14,.42)
            pts=[(72+k*radius(min(1,max(0,start+length*s)))+.35*sin(5*s+i),top+(base-top)*(start+length*s)) for s in np.linspace(0,1,14)]
            dark=k>.1 or i%3==0
            q.stroke(pts,taper(14,rand(.13,.34),.02),(70,34,26,150) if dark else (255,232,176,150))
        im.alpha_composite(Image.composite(layer,Image.new('RGBA',im.size),mask))
        outline(left,.72,False); outline(right,.8,False)
        # Cut reed ends: overlapping leaf-shaped tufts, ink first and straw on top.
        for edge,sign in ((crown,-1),(skirt,1)):
            tufts=[]
            for i in range(34):
                k=(i+rand(.1,.9))/34
                x,y=edge[int(k*29)]
                n=rand(1.6,3.9)
                lean=(x-72)/26*rand(.5,1.5)+rand(-.5,.5)
                tufts.append(([(x-.2*lean,y-sign*2.6),(x+.25*lean,y+sign*n*.35),(x+lean,y+sign*n)],i))
            for pts,_ in tufts: p.stroke(smooth(pts,5),taper(11,1.75,.1,1.6),ink)
            for pts,i in tufts:
                a,b,c=pts
                tip=(b[0]+(c[0]-b[0])*.62,b[1]+(c[1]-b[1])*.62)
                p.stroke(smooth([a,b,tip],5),taper(11,1.1,.05,1.05),['#ecbe70','#cb8f4a','#dba659'][i%3])

    def rope(y,half,thick,sag):
        """Twisted hemp seen as one smooth cord with inked plies."""
        n=80
        mid=[(72+half*s,y+sag*(1-s*s)) for s in np.linspace(-1,1,n)]
        def cord(r,c,dy=0): p.stroke([(a,b+dy) for a,b in mid],[r*min(1,.62+6*min(i,n-1-i)/n) for i in range(n)],c)
        cord(thick+.75,ink)
        cord(thick,'#b9803f')
        cord(thick*.5,'#dcae68',-thick*.34)
        count=int(half*2/(thick*1.25))
        for i in range(count):
            s=-1+2*(i+.5)/count
            x,b=72+half*s,y+sag*(1-s*s)
            pts=smooth([(x-thick*.72,b+thick*.98),(x-thick*.2,b+thick*.2),(x+thick*.25,b-thick*.25),(x+thick*.75,b-thick*.98)],5)
            p.stroke(pts,taper(16,.36,.08),ink)
            p.stroke([(a+.75,c+.1) for a,c in pts[4:12]],taper(8,.27,.03),'#f6d997')

    bodyR=lambda t: 35.6+1.9*sin(pi*t)-2.7*math.exp(-((t-.075)/.055)**2)-2.7*math.exp(-((t-.80)/.07)**2)+2.2*max(0,t-.88)/.12
    headR=lambda t: 21.5+1.6*sin(pi*t)-3.4*max(0,t-.6)/.4
    straw(54,182,bodyR,3)
    straw(9,50,headR,3.5)
    for y in (60.5,66.7): rope(y,33.6,2.75,3.1)
    for y in (152.5,158.7): rope(y,33.4,2.75,2.7)
    rope(18,20.8,2.2,2)

    def cloth(points,color,shade,light):
        # Folded sash with a cool shadow side and one lit fold, like Kage's scarf.
        p.fill(points,color)
        layer=Image.new('RGBA',im.size)
        q=Brush(layer,Q)
        cx=sum(a for a,_ in points)/len(points)
        q.stroke(shade,taper(len(shade),2.1,.05),wine)
        q.stroke(light,taper(len(light),1.15,.05),scarlet)
        mask=Image.new('L',im.size)
        ImageDraw.Draw(mask).polygon([(round(a*Q),round(b*Q)) for a,b in points],255)
        im.alpha_composite(Image.composite(layer,Image.new('RGBA',im.size),mask))
        outline(points,.8)

    # Crimson sash knotted at the neck, its tails lifting on the same wind as the scarf.
    for tail,shade,light in [
        ([(86,51),(94,55),(100,64),(108,69),(117,68),(111,75),(103,77),(95,72),(88,62),(83,54)],[(86,56),(93,67),(102,74),(110,74)],[(88,52),(96,60),(104,68),(114,69)]),
        ([(84,52),(89,59),(91,70),(96,79),(103,84),(94,86),(86,80),(82,69),(80,55)],[(82,57),(85,71),(90,81),(97,85)],[(85,55),(89,66),(93,77),(100,83)])]:
        cloth(smooth(tail+tail[:1],9),crimson,smooth(shade,7),smooth(light,7))
    cloth(smooth([(51.5,46),(62,49.2),(73,50),(84,48.8),(92.5,45.6),(94,51),(92.5,56),(83,59),(72,60),(61,59),(51.5,55.8),(50,51),(51.5,46)],8),
          crimson,smooth([(52,55),(64,58),(80,58),(92,54)],8),smooth([(54,48.5),(66,51.6),(78,51.8),(90,48.6)],8))
    cloth(smooth([(80,48),(87,47),(90.5,52),(88.5,58.5),(82,60),(78,55),(80,48)],7),crimson,smooth([(80,58),(86,58),(89,54)],6),smooth([(82,50),(86,49.6),(88,52)],6))

    # Washi target with a single brushed enso and a vermilion heart.
    cx,cy=71.5,107
    paper=[(cx+(27.6+.5*sin(3*a+1)+.3*sin(7*a))*cos(a),cy+(27.6+.5*sin(3*a+1)+.3*sin(7*a))*sin(a)) for a in np.linspace(0,2*pi,150)][:-1]
    p.fill([(x+1.6,y+2.2) for x,y in paper],(60,30,24,120))
    p.fill(paper,'#f3e2bd')
    layer=Image.new('RGBA',im.size)
    q=Brush(layer,Q)
    q.fill([(cx+27*cos(a),cy+27*sin(a)) for a in np.linspace(-.5,1.9,50)]+[(cx+22*cos(a)+1,cy+22*sin(a)+1) for a in np.linspace(1.9,-.5,50)],(196,158,112,130))
    for _ in range(90):
        a,b=rand(-26,26),rand(-26,26)
        if math.hypot(a,b)<25: q.stroke([(cx+a,cy+b),(cx+a+rand(-3,3),cy+b+rand(-1,1))],[.07,.03],(170,128,86,90))
    im.alpha_composite(layer)
    outline(paper,.95)
    turn=np.linspace(-1.95,-1.95+2*pi*.965,170)
    for lane in np.linspace(-1,1,33):
        # Separate bristles run dry at different points of the stroke.
        dry=.66+.34*rand(0,1)*(1-.45*abs(lane))+(.12 if abs(lane)<.45 else 0)
        stop=int(170*min(1,dry))
        pts=[]
        for i,a in enumerate(turn[:stop]):
            k=i/169
            press=3.35*(.55+.45*min(1,k*7))*(1-.42*k)
            rr=18.6+.55*sin(a*2+.6)-1.1*k+lane*press
            pts.append((cx+rr*cos(a),cy+rr*sin(a)))
        p.stroke(pts,[.23]*(len(pts)-3)+[.16,.09,.02],'#c02530' if lane<.5 else '#a81c2b')
    heart=[(cx+(6.1+.35*sin(3*a)+.22*sin(5*a+1))*cos(a),cy+(6.1+.35*sin(3*a)+.22*sin(5*a+1))*sin(a)) for a in np.linspace(0,2*pi,70)]
    p.fill(heart,'#c02530')
    p.stroke([(cx-3.2,cy-2.4),(cx-1,cy-3.9),(cx+1.6,cy-3.7)],[.1,.5,.1],'#ea5a52')
    # A few flicked ink drops tie it to the combat strokes.
    for x,y,r in [(92,131,.8),(95.5,134.5,.42),(50.5,136,.55),(47.8,87,.5)]:
        p.wash(x,y,r,r*1.15,ink)
    im.resize((W*4,H*4),Image.Resampling.LANCZOS).save(art/'Dummy.png')

if 'shadow' in wanted:
    shadow = Image.new('RGBA',(832,96))
    d = ImageDraw.Draw(shadow)
    for i in range(46):
        d.ellipse((i*6,i,831-i*6,95-i),(16,8,14,int(182*sin(i/46*pi/2))))
    shadow.save(art/'Shadow.png')
