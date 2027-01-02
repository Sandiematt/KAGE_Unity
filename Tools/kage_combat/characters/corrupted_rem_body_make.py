"""Rem's own body as clean shells, and its paint. Writes assets/corrupted_rem/body.npz, body_light.png and body_shade.png. Plain Python, a few seconds, after corrupted_rem_regions.py.

  py characters/corrupted_rem_body_make.py

Tripo made him one closed skin with a smeared bake. Here every garment is a shell of its own, closed, measured off that skin (rest pose, mm), so that nothing is open when the shawl blows away or an
arm goes up. Each is unrolled flat and drawn in ink: flat light panels on black, as in the owner's pictures. Two pictures come out, the light band and the shade band; black is black in both.
Shapes of one side are made for his left and mirrored.
"""
import sys
from pathlib import Path
import numpy as np

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from characters.corrupted_rem_body_shell import Shell, atlas, fine, grid_normals, pack, round_table, smooth, table, unit

here = Path(__file__).resolve().parents[1]/'assets/corrupted_rem'
SIZE = 4096
BONES = []              # filled by main()
HEAD = {}


def paints():
    """Number: (light, shade). The colours are those of corrupted_rem_ink.py, read from the file, because that module needs Blender."""
    import re
    text = (here.parents[1]/'characters/corrupted_rem_ink.py').read_text(encoding='utf-8')
    cel = {m[1]:(m[2],m[3]) for m in re.finditer(r"(\w+)=\('(#\w{6})','(#\w{6})'\)",text)}
    flat = {m[1]:(m[2],m[2]) for m in re.finditer(r"(\w+)='(#\w{6})'",text)}
    names = ['black','line','hakama','gi','wrap','shin','glove','sandal','strap','skin','rope','violet']
    table_ = {n:(cel.get(n) or flat[n]) for n in names}
    table_['skin2'] = (cel['skin'][1],)*2
    return table_


PAINT = paints()
K = {n:i for i,n in enumerate(PAINT)}


def weights(**parts):
    """Weights out of shares by bone: numbers or arrays of one shape."""
    shape = np.broadcast(*parts.values()).shape
    w = np.zeros((*shape,len(BONES)))
    for b,s in parts.items():
        w[...,BONES.index(b)] = s
    return w/np.maximum(w.sum(-1,keepdims=True),1e-9)


def trunk(z):
    """Hips to chest by height."""
    a, b, c = smooth(z,50.5,57.5), smooth(z,54.5,61), smooth(z,60,66)
    return weights(Hips=1-a,Spine=a*(1-b),Spine1=a*b*(1-c),Spine2=a*b*c)


# ---- hakama ------------------------------------------------------------------------------------------------------------
PLEATS = 14
PITCH = 360/PLEATS
HEM = .74               # v of the hem line: above it flat pleats, below it what is gathered into the cuff


def leg():
    """One leg of the hakama: 14 flat pleats that widen from the waist to the hem, and below the hem facets that gather into the cuff."""
    #            z    cx   a    cy   b
    upper = table([(50.5,2.9,2.9,-1.9,3.6),(47,3.3,3.7,-1.5,4.9),(44.5,3.6,4.3,-1.15,5.7),(42.0,3.95,4.75,-1.0,6.1),(25,5.95,7.5,-.8,7.6),(20,5.95,7.5,-.8,7.6)])
    hem = round_table([(-180,22.2),(-150,21.6),(-90,22.0),(-52,22.9),(-26,22.3),(0,23.4),(26,24.3),(52,25.5),(77,25.6),(103,24.6),(129,25.2),(155,24.2),(180,22.2)])
    cuff = np.array([7.35,2.5,0.,3.0])
    folds = np.arange(-PLEATS//2,PLEATS//2)*PITCH
    a, lift, panel = [], [], []
    for k,f in enumerate(folds):
        for share,up in ((.0,.03),(.02,.03),(.5,0.),(.96,0.),(.985,0.)):
            a.append(f+PITCH*share)
            lift.append(up)
            panel.append(k)
    a, lift, panel = np.array(a), np.array(lift), np.array(panel)
    share = (a-folds[panel])/PITCH
    low = hem(folds[panel])*(1-share)+hem(np.where(folds[panel]+PITCH>180,-180,folds[panel]+PITCH))*share
    slant = np.where((folds[panel]>-27)&(folds[panel]<76)|(folds[panel]<-130),1.,-1.)          # the cut edge of each pleat rises toward the side of the leg and away from the middle of its back
    low = low+slant*(share-.5)*1.0
    def ring(z, grow):
        """The points of one height (z by column): corners at the folds and flat between them."""
        def at(deg, zz):
            cx, ra, cy, rb = np.moveaxis(upper(zz),-1,0)
            r = np.radians(deg)
            return np.stack([cx+(ra+grow)*np.sin(r),cy-(rb+grow)*np.cos(r),zz],-1)
        p, q = at(folds[panel],z), at(folds[panel]+PITCH,z)
        return p*(1-share[:,None])+q*share[:,None]
    rows, v = [], []
    top = 50.5
    for t in np.linspace(0,1,22):
        z = top+(low-top)*t
        rows.append(ring(z,(lift*smooth(t,.1,.35))))
        v.append(HEM*t)
    base = rows[-1]
    mid = ((a-folds[0]+PITCH*.5)%PITCH)/PITCH        # .5 on a fold
    for t in np.linspace(0,1,10)[1:]:
        z = low+(18.0-low)*t
        r = np.radians(a)
        puff = .5+.5*np.sin(r)                       # the outer side keeps its width longer, the inner side runs straight to the cuff
        keep = np.interp(t,[0,.25,.5,.72,1],[1,.77,.67,.60,.05])*puff+np.interp(t,[0,.5,.85,1],[1,.56,.3,.05])*(1-puff)
        end = np.stack([cuff[0]+cuff[1]*np.sin(r),cuff[2]-cuff[3]*np.cos(r),z],-1)
        p = base.copy()
        p[:,2] = z
        p = p*keep[:,None]+end*(1-keep)[:,None]
        p[:,2] = z
        out = unit(np.stack([np.sin(r),-np.cos(r),0*r],-1))
        p += out*(.55*(abs(mid-.5)*2-.5)*-1*np.sin(np.pi*min(t*1.1,1))**.8*puff)[:,None]
        rows.append(p)
        v.append(HEM+(1-HEM)*t)
    p = np.array(rows)
    # every pleat takes the light as one plane
    n = np.zeros_like(p)
    for k in range(PLEATS):
        c = np.flatnonzero(panel==k)
        across = p[:,c[-1]]-p[:,c[0]]
        down = np.gradient(p[:,c].mean(1),axis=0)
        m = unit(np.cross(down,across))
        n[:,c] = m[:,None]
    z = p[...,2]
    thigh = smooth(z,47.5,38)
    shin = smooth(z,27,18.3)
    w = weights(Hips=1-thigh,LeftUpLeg=thigh*(1-shin),LeftLeg=thigh*shin)
    s = Shell('leg',p,a,v,soft=n,weights=w,mirror='both')
    draw_leg(s,folds)
    return s


def draw_leg(s, folds):
    light, black = K['hakama'], K['black']
    s.fill(black)
    for k,f in enumerate(folds):
        g = f+PITCH
        if -129<f<-52:              # his inner thigh lies in the dark of the gap between the legs: a strip of light to each pleat, pointed above
            a, b, v = {0:(7,21,.16),1:(9,19,.34),2:(6,18,.24)}[round((f+128.57)/PITCH)]
            s.fill(light,[(f+(a+b)/2,v),(f+b-2,(v+HEM)/2),(f+b,HEM-.02),(f+a,HEM-.01),(f+a+2,(v+HEM)/2)])
            continue
        # the flat panel, clear of the ink of its folds. The two that border on the gap leave it a wedge that widens downward
        x0, x1, y0, y1 = f+.9, f+1.2, g-.3, g-.7
        if abs(f+PITCH*2)<1:
            x0, x1 = f+2.5, f+14
        elif abs(f+PITCH*6)<1:
            y0, y1 = g-2.5, g-13
        s.fill(light,[(x0,.0),(y0,.0),(y1,HEM-.012),(x1,HEM-.004)])
    for k,f in enumerate(folds):
        if not -129<f<-50:          # the ink of each fold swells toward the hem
            s.stroke(black,[(f+.1,.02),(f+.1,.4),(f,HEM+.01)],.40 if k%2 else .52,ends=(.4,.8),swell=.5)
    # what is gathered below: lights with their points up at the folds and their feet on the cuff, leaning inward, and black wedges between
    low = lambda q: HEM+(1-HEM)*q
    for k,f in enumerate(folds):
        if -155<f<-50:
            continue
        if k%2==0:                  # a broad one
            x0, x1 = (-27,-5) if abs(f)>150 else (-38,-3) if k%4 else (-34,2)
            s.fill(light,[(f-.5,low(.06)),(f+x0*.52,low(.52)),(f+x0,low(.985)),(f+x1,low(.985)),(f+x1*.5+.5,low(.5))])
        else:                       # and a splinter that does not reach the cuff
            s.fill(light,[(f-.6,low(.10)),(f-9,low(.36)),(f-10,low(.62)),(f-3.5,low(.38))])


def cuff():
    """The band the hakama is gathered into, below the knee."""
    rows = [(18.95,3.2,3.7),(18.6,3.42,4.0),(17.6,3.54,4.1),(16.8,3.62,4.1),(16.45,3.45,3.9),(16.3,3.0,3.4)]
    a = np.arange(-180,180,12.)
    r = np.radians(a)
    p = np.array([np.stack([7.5+(18-z)*.10+ra*np.sin(r),0*r+.05-rb*np.cos(r),0*r+z],-1) for z,ra,rb in rows])
    z = p[...,2]
    s = Shell('cuff',p,a,soft=grid_normals(p),weights=weights(LeftLeg=1+0*z),mirror='both')
    s.fill(K['black'])
    light = K['hakama']
    s.fill(light,[(60,.12),(96,.14),(118,.46),(136,.80),(96,.88),(40,.88),(0,.86),(-24,.78),(20,.38)])
    s.fill(light,[(158,.14),(166,.20),(200,.52),(240,.82),(196,.88),(146,.86),(150,.50)])
    return s


def koshi():
    """The cloth of the hakama folded crosswise over the hips, under the ropes."""
    #               z    a    front back
    shape = table([(50.8,5.0,6.0,2.4),(50.3,6.35,6.8,3.2),(49.5,7.05,7.25,3.9),(47.6,8.05,7.65,4.7),(46.3,7.8,7.5,4.8),(44.2,8.7,7.6,5.5),(42.5,9.1,7.8,6.1),(41.3,9.2,7.85,6.2)])
    a = np.arange(-180,180,7.5)
    r = np.radians(a)
    edge = round_table([(-180,42.3),(-150,41.7),(-120,41.5),(-90,42.4),(-60,44.0),(-34,45.5),(-12,45.0),(2,45.9),(34,45.6),(60,44.0),(90,42.4),(120,41.5),(150,41.7),(180,42.3)])(a)
    rows = []
    for t in np.r_[0,.05,.1,np.linspace(.17,1,11)]:
        z = 50.8+(edge-50.8)*t
        ra, front, back = np.moveaxis(shape(z),-1,0)
        mid, half = (back-front)/2, (back+front)/2
        c, s_ = np.cos(r), np.sin(r)
        n = 2.3
        k = (abs(c)**n+abs(s_)**n)**(-1/n)
        rows.append(np.stack([ra*s_*k,mid-half*c*k,z],-1))
    rows.append(rows[-1]*[.9,.9,1]+[0,0,.15])
    p = np.array(rows)
    z = p[...,2]
    low = smooth(z,46.5,41)*.45*smooth(abs(p[...,0]),1,4)
    w = weights(Hips=1-low,LeftUpLeg=low*(p[...,0]>0),RightUpLeg=low*(p[...,0]<0))
    s = Shell('koshi',p,a,soft=grid_normals(p),weights=w,caps=(True,False))
    light, black = K['hakama'], K['black']
    s.fill(black)
    # v of a height, which depends on the way round because the lower edge is not level
    lo = lambda q: np.interp(q,a,edge,period=360)
    L = lambda *q, paint=light: s.fill(paint,[(x,(50.8-z_)/(50.8-lo(x))*s.v[-2]) for x,z_ in fine(q)])
    for m in (1,-1):
        M = lambda *q: L(*[(m*x,z_) for x,z_ in q])
        M((31,49.5),(38,50.6),(52,50.4),(66,49.1),(84,47.7),(101,46.5),(92,46.2),(70,47.0),(46,48.2))
        M((31,48.9),(46,47.6),(66,46.5),(88,45.1),(108,43.7),(112,42.9),(96,43.2),(74,44.5),(50,45.5),(34,46.3))
        M((126,50.2),(156,50.3),(147,48.5),(122,47.3),(104,46.9),(111,48.6))
        M((139,47.8),(146,47.9),(132,44.5),(114,42.5),(118,43.9),(124,46.0))
        M((152,46.9),(166,47.7),(166,44.0),(150,43.1),(139,43.3))
        M((70,50.3),(100,50.3),(106,48.4),(96,47.9),(82,48.9))
    # ahead the cloth of his left side lies over that of the right
    L((-26,47.7),(-10,48.7),(7,50.0),(15,49.6),(20,48.2),(15,46.1),(-10,47.6),(-28,46.7))
    L((-13,50.4),(1,50.4),(-11,49.4),(-24,48.7),(-26,49.4))
    L((-31,46.2),(-13,47.1),(-1,46.35),(-12,45.4),(-27,45.7))
    L((171,48.3),(189,48.3),(189,43.7),(171,42.9))
    L((172,50.4),(188,50.4),(186,49.1),(174,49.1))
    s.stroke(black,[(170,(50.8-46.3)/8.6),(190,(50.8-45.4)/8.6)],.28,ends=(.5,.5))
    return s


# ---- gi -----------------------------------------------------------------------------------------------------------------
def torso():
    """The gi from under the ropes to the collar, with the shoulders it covers. Closed on top: the neck comes out of it."""
    #              z    a    ahead behind
    shape = round_table([(49.5,5.2,6.0,2.5),(53.9,5.3,6.2,2.5),(54.7,5.6,6.5,2.9),(55.6,6.15,7.2,3.5),(56.9,5.3,7.1,3.2),(59,5.65,7.3,3.8),(61.5,6.3,7.2,4.6),(64,6.8,6.75,5.1),(66,6.85,6.2,5.05),(67.6,6.6,5.2,4.6),
                         (68.7,5.7,4.2,4.0),(69.6,4.3,3.3,3.5),(70.3,3.0,2.5,2.9)])
    a = np.arange(-180,180,7.5)
    r = np.radians(a)
    rows = []
    for z in [49.5,51.5,53,54,54.6,55.1,55.6,56.2,56.8,58,59.5,61,62.5,64,65.2,66.2,67,67.7,68.3,68.9,69.5,70.0,70.3][::-1]:
        ra, front, back = shape(z)
        mid, half = (back-front)/2, (back+front)/2
        c, s_ = np.cos(r), np.sin(r)
        n = np.interp(z,[55,60,66,70],[2.15,2.3,2.5,2.0])
        k = (abs(c)**n+abs(s_)**n)**(-1/n)
        rows.append(np.stack([ra*s_*k,mid-half*c*k,0*r+z],-1))
    p = np.array(rows)
    z = p[...,2]
    w = trunk(z)
    arm = .4*smooth(abs(p[...,0]),3.5,7)*smooth(z,62,67)
    for side,m in (('Left',1),('Right',-1)):
        k = arm*(p[...,0]*m>0)
        w = w*(1-k[...,None])
        w[...,BONES.index(side+'Shoulder')] += k
    s = Shell('torso',p,a,soft=grid_normals(p),weights=w)
    draw_torso(s,shape)
    return s


def draw_torso(s, shape):
    light, black = K['gi'], K['black']
    zs = s.p[:,0,2]
    down = lambda z: np.interp(-np.asarray(z,float),-zs,s.v)
    def front(*q, back=False):
        """Places of the crops ref/f_gi.png and ref/t_bgi.png as (a, v)."""
        q = np.array(q,float)
        if back:
            x, z = (1060+q[:,0]/4-1202)/11.37, (825-q[:,1]/4)/11.37
        else:
            x, z = (430+q[:,0]/3.5-541)/16.97, (1187-q[:,1]/3.5)/16.97
        deg = np.degrees(np.arcsin(np.clip(x/(shape(z)[:,0]+.1),-.999,.999)))
        return np.c_[180-deg if back else deg,down(z)]
    s.fill(black)
    F = lambda *q: s.fill(light,front(*q))
    B = lambda *q: s.fill(light,[(a-360 if a>180 else a,v) for a,v in front(*q,back=True)])
    Z = lambda *q, paint=light: s.fill(paint,np.c_[[a for a,_ in q],down([z for _,z in q])])
    # the lapel that lies on top, from his left shoulder to his right hip
    F((756,62),(694,78),(640,182),(560,330),(486,452),(404,585),(330,690),(244,800),(396,768),(486,655),(575,540),(655,400),(715,250),(742,122))
    F((747,200),(747,488),(640,590),(498,688),(600,545),(672,415),(722,300))
    # under it the lapel of the other side: long folds from his right shoulder, which the shawl covers
    F((472,224),(548,312),(590,258),(622,190),(690,80),(650,16),(574,34),(520,130))
    F((462,246),(540,328),(478,436),(386,332),(190,110),(150,40),(262,8),(352,70))
    F((366,368),(460,470),(388,578),(268,478),(78,338),(64,190),(84,70),(130,56),(176,130))
    F((258,514),(372,596),(200,684),(96,640),(62,520),(70,382))
    F((296,694),(236,792),(124,822),(70,790),(90,700),(170,724))
    # the sash of the gi and the folds over the ropes
    F((640,655),(668,782),(602,736),(436,750),(560,690))
    F((700,784),(745,850),(604,836),(400,850),(196,892),(62,902),(110,868),(300,820),(430,786),(560,766))
    F((430,896),(552,853),(652,904))
    # his sides
    for m in (1,-1):
        Z((m*102,66.2),(m*114,66.0),(m*113,61.8),(m*105,59.2),(m*101,61.8))
        Z((m*72,58.6),(m*96,57.9),(m*118,58.9),(m*110,57.3),(m*82,56.9))
        Z((m*80,55.95),(m*112,56.0),(m*104,55.1),(m*86,55.05))
    # his back
    B((278,196),(334,242),(376,462),(370,568),(296,482))
    B((412,505),(480,612),(522,540),(566,655),(480,708),(376,752),(318,782),(372,640))
    B((600,705),(672,712),(560,736),(384,757),(330,790),(310,806),(440,796),(560,782),(700,782),(850,832),(790,760),(700,690))
    B((620,780),(470,812),(394,828),(560,832),(760,836))
    B((720,590),(775,712),(706,640))
    Z((150,68.2),(178,68.6),(174,64.5),(158,62.2),(146,64.6))
    Z((-176,68.6),(-148,68.2),(-140,63.6),(-154,60.6),(-172,64.0))
    Z((-132,66.4),(-118,65.8),(-116,61.4),(-128,58.8),(-136,61.5))
    # the seams in ink
    for q,w_ in (([(628,186),(548,328),(476,450),(394,590),(310,712),(228,812)],.42),([(752,118),(700,330),(655,402),(560,566),(470,670),(392,774)],.34),
                 ([(196,138),(372,338),(470,450)],.36),([(66,360),(256,496),(390,588)],.36),([(330,80),(464,232),(552,326)],.32)):
        s.stroke(black,front(*q),w_,ends=(.5,.5))
    # the neck inside the collar
    Z((-180,70.5),(180,70.5),(180,69.35),(90,69.3),(0,68.9),(-90,69.3),(-180,69.35),paint=black)


# ---- ropes --------------------------------------------------------------------------------------------------------------
def rope(name, z, thick, wide, paint, turns):
    """A braided cord round the waist. Its shell runs along the cord: a is the way round him, v the way round the cord (.25 on top, .5 outside, .75 below)."""
    n = turns*6
    a = np.arange(n)*360/n-180
    r = np.radians(a)
    mid = np.stack([(wide-thick)*np.sin(r),-2.15-(wide-.62-thick)*np.cos(r),z-.35*np.sin(r)**2],-1)
    side = unit(np.stack([np.sin(r)/6.0,-np.cos(r)/5.15,0*r],-1))
    lump = (thick*(1+.06*np.cos(np.radians(a*turns))))[:,None]
    around = np.linspace(0,2*np.pi,15)
    up = np.array([0,0,1.])
    p = np.array([mid+lump*(-side*np.cos(t)+up*np.sin(t)) for t in around])
    soft = np.array([unit(-side*np.cos(t)+up*(np.sin(t)+.25)) for t in around])
    s = Shell(name,p,a,v=around/(2*np.pi),soft=soft,weights=np.broadcast_to(trunk(np.array(53.4)),(*p.shape[:2],len(BONES))).copy(),caps=(False,False))
    s.fill(K[paint])
    step = 360/turns
    for k in range(-1,turns+1):         # two sets of strands that cross: long flat diamonds
        x = -180+k*step
        s.stroke(K['line'],[(x,.84),(x+step*.2,.70),(x+step*.5,.5),(x+step*.8,.30),(x+step,.16)],.15,ends=(.4,.4))
        s.stroke(K['line'],[(x,.16),(x+step*.2,.30),(x+step*.5,.5),(x+step*.8,.70),(x+step,.84)],.10,ends=(.4,.4))
    return s


# ---- arms and shins: shells along a bone --------------------------------------------------------------------------------
class Bone:
    """A frame along a bone: l mm down it, and across it out (to the outer side) and ahead. His right side is built as a left one and mirrored."""
    def __init__(self, a, b, right=False):
        flip = np.array([-1,1,1.]) if right else 1.
        self.a, self.b = HEAD[a]*flip, HEAD[b]*flip
        self.d = unit(self.b-self.a)
        ahead = np.array([0,-1.,0])
        self.ahead = unit(ahead-self.d*(ahead@self.d))
        self.out = np.cross(self.ahead,self.d)
        self.long = np.linalg.norm(self.b-self.a)

    def rings(self, rows, a):
        """rows: (l, middle out, middle ahead, half width out, half width ahead)"""
        r = np.radians(a)
        return np.array([self.a+self.d*l+(o+ro*np.sin(r))[:,None]*self.out+(f+rf*np.cos(r))[:,None]*self.ahead for l,o,f,ro,rf in rows])


def skin_near(p, regions, mirror):
    """Weights of the nearest places of the Tripo skin. mirror: p is his right side, built as a left one."""
    from scipy.spatial import cKDTree
    names = list(DATA['names'])
    use = np.unique(DATA['f'][np.isin(DATA['region'],[names.index(r) for r in regions])])
    q = p.reshape(-1,3)*([-1,1,1] if mirror else 1)
    far, at = cKDTree(DATA['v'][use]).query(q,k=6)
    k = 1/(far+.2)
    w = (DATA['w'][use][at]*(k/k.sum(1,keepdims=True))[...,None]).sum(1)
    if mirror:
        w = w[:,[BONES.index(b.replace('Right','Left') if 'Right' in b else b.replace('Left','Right')) for b in BONES]]
    return (w/w.sum(1,keepdims=True)).reshape(*p.shape[:2],-1)


UPPER = [(-3.5,.1,0,1.1,1.0),(-3.1,.1,0,1.9,1.8),(-2.3,.05,0,2.65,2.5),(-1.2,0,0,3.05,2.85),(0,0,-.05,3.1,2.9),(1.3,-.2,-.1,2.9,2.7),(2.6,-.6,-.2,2.55,2.45),(3.6,-.75,-.25,2.42,2.35),(4.8,-.85,-.25,2.45,2.35),(6,-.9,-.3,2.3,2.2),
         (7.3,-.9,-.35,2.05,1.95),(8.6,-.85,-.4,1.85,1.8),(9.8,-.75,-.4,1.85,1.85),(11,-.5,-.35,1.85,1.88),(12.2,-.1,-.3,1.6,1.7),(13,0,-.3,1.1,1.2)]


def upper_arm(right):
    """Shoulder and upper arm, bare. It is a limb of its own that sits in the armhole, so an arm may go anywhere."""
    bone = Bone('RightArm' if right else 'LeftArm','RightForeArm' if right else 'LeftForeArm',right)
    a = np.arange(-180,180,12.)
    rows = np.array(UPPER)
    f = round_table(rows)
    ls = np.r_[-3.5,-3.1,np.arange(-2.6,12.9,.7),13]
    p = bone.rings(np.c_[ls,f(ls)],a)
    l = np.repeat(ls[:,None],len(a),1)
    fore, arm = smooth(l,8.8,12.6), 1-.35*smooth(-l,0,3)
    w = weights(LeftForeArm=fore,LeftArm=arm*(1-fore),LeftShoulder=(1-arm)*(1-fore))
    s = Shell('arm_r' if right else 'arm_l',p,a,soft=grid_normals(p),weights=w,mirror='right' if right else 'left')
    turn = 0 if right else 24           # the arm hangs turned inward: what is seen from ahead lies that much farther round
    at = lambda *q: [(x+turn,np.interp(y,ls,s.v)) for x,y in q]
    skin, dark, black, line = K['skin'], K['skin2'], K['black'], K['line']
    if right:
        s.fill(skin)
        # a sliver of shadow behind the shoulder muscle and one in the crook of the elbow
        s.fill(dark,at((22,2.0),(60,3.2),(96,3.3),(122,2.2),(136,2.7),(112,4.3),(92,5.0),(58,4.1)))
        s.fill(dark,at((-70,4.0),(-38,7.6),(-22,10.6),(-46,9.6),(-70,8.9),(-96,7.4)))
        s.fill(dark,at((-178,2.4),(-158,5.6),(-166,9.8),(-186,11.6),(-198,7.4)))
        s.stroke(line,at((-20,10.8),(-36,8.0),(-64,4.6)),.22,ends=(.1,.1))
        s.stroke(line,at((20,2.0),(58,3.1),(96,3.2),(124,2.1)),.22,ends=(.1,.1))
    else:
        s.fill(black)
        # two fields of bare skin, shoulder and biceps, that meet in a point ahead and behind; below them the black bites in with three teeth
        s.fill(skin,at((-36,-3.5),(-37,-1.4),(-24,0),(-6,1.5),(6,2.1),(40,3.0),(90,3.7),(140,3.0),(172,2.1),(184,1.5),(200,0),(214,-1.4),(213,-3.5)))
        s.fill(skin,at((6,2.05),(-16,3.4),(-28,4.9),(-27,6.0),(-10,7.2),(6,8.6),(20,7.0),(38,5.3),(56,6.5),(76,7.6),(92,5.9),(108,5.2),(126,6.9),(146,5.4),(162,7.0),(176,8.3),(192,7.0),(208,5.8),(209,4.7),(196,3.3),(173,2.05),(140,3.0),(90,3.7),(40,3.0)))
        s.fill(dark,at((6,1.95),(36,2.2),(62,2.4),(90,1.9),(118,2.4),(146,2.2),(173,1.95),(140,3.1),(90,3.8),(40,3.1)))
        s.stroke(line,at((4,2.0),(40,3.05),(90,3.75),(140,3.05),(175,2.0)),.22,ends=(.3,.3))
    return s


def wraps():
    """The cloth wound round his right forearm."""
    bone = Bone('RightForeArm','RightHand',True)
    rows = [(1.3,.15,-.35,2.2,2.3),(1.5,.15,-.35,2.45,2.5),(2.0,.2,-.35,2.52,2.6),(4,.35,-.3,2.5,2.6),(6,.45,-.25,2.28,2.35),(8,.5,-.1,1.95,2.05),(10,.5,0,1.7,1.85),(11.7,.4,0,1.5,1.65),(12.2,.4,0,1.3,1.4)]
    f = round_table(rows)
    a = np.arange(-180,180,12.)
    ls = np.r_[1.3,1.5,np.arange(2.0,12,.6),12.2]
    p = bone.rings(np.c_[ls,f(ls)],a)
    # the upper edge runs aslant: higher outside
    lean = np.interp(ls,[1.3,5],[1,0])[:,None]*(-.75*np.sin(np.radians(a)))[None]
    p = p+lean[...,None]*bone.d
    s = Shell('wraps',p,a,soft=grid_normals(p),weights=skin_near(p,['wrap_r','glove'],True),mirror='right')
    s.fill(K['wrap'])
    wind(s,[np.interp(l,ls,s.v) for l in (3.3,4.9,6.5,8.0,9.3)],.55/s.tall,.34,K['black'])
    s.fill(K['black'],[(-180,0),(180,0),(180,.02),(-180,.02)])
    s.fill(K['black'],[(-180,np.interp(10.1,ls,s.v)),(180,np.interp(10.1,ls,s.v)),(180,1),(-180,1)])
    return s


def wind(s, levels, lean, wide, paint, cross=()):
    """Lines of a winding, each round him in one turn, higher on the outer side, thin where it starts and ends behind."""
    for k,v in enumerate(levels):
        skew = (.8,1.15,.95,1.3,.7)[k%5]
        a = np.linspace(-186,186,19)+(11 if k%2 else -9)           # its ends overlap behind
        s.stroke(paint,np.c_[a,v-lean*skew*np.sin(np.radians(a))-lean*.35*np.cos(np.radians(a))],wide,ends=(.55,.55))
    for q in cross:
        s.stroke(paint,q,wide*.7,ends=(.6,.6))


def band(name, bone, rows, near, paint, mirror, shadow=.72):
    """A turned cuff: light, with its underside in black."""
    a = np.arange(-180,180,12.)
    p = bone.rings(rows,a)
    s = Shell(name,p,a,soft=grid_normals(p),weights=skin_near(p,near,True) if mirror=='right' else ankle_weights(p),mirror=mirror)
    s.fill(K[paint])
    lo = shadow+.05*np.sin(np.radians(np.arange(-180,181,20)*2))
    s.fill(K['black'],[*zip(np.arange(-180,181,20),lo),(180,1.1),(-180,1.1)])
    s.fill(K['black'],[(-180,-.1),(180,-.1),(180,.1),(-180,.1)])
    return s


def ankle_weights(p):
    foot_ = .75*smooth(p[...,2],9.2,6.2)
    return weights(LeftLeg=1-foot_,LeftFoot=foot_)


def shin():
    a = np.arange(-180,180,12.)
    r = np.radians(a)
    f = round_table([(6.8,8.72,1.6,.05,1.9),(8.2,8.62,1.68,.12,1.95),(10,8.45,1.78,.25,1.95),(12,8.22,2.06,.45,2.1),(14,8.02,2.5,.55,2.45),(16,7.85,2.8,.6,2.8),(18.5,7.75,2.9,.6,3.0)])
    zs = np.r_[18.5,np.arange(18,7,-.6),6.8]
    p = np.array([np.stack([cx+ra*np.sin(r),cy-rb*np.cos(r),0*r+z],-1) for z in zs for cx,ra,cy,rb in [f(z)]])
    s = Shell('shin',p,a,soft=grid_normals(p),weights=ankle_weights(p),mirror='both')
    at = lambda z: np.interp(-z,-zs,s.v)
    s.fill(K['shin'])
    wind(s,[at(z) for z in (14.55,12.75,10.95)],.75/s.tall,.36,K['black'],
         cross=[[(a_,at(9.7+.45*np.sin(np.radians(a_)))) for a_ in np.linspace(-190,190,15)]])
    s.fill(K['black'],[(-180,0),(180,0),(180,at(15.7)),(90,at(15.9)),(0,at(15.6)),(-90,at(15.9)),(-180,at(15.7))])
    return s


# ---- feet ---------------------------------------------------------------------------------------------------------------
def outline(rows, a, middle):
    """An outline seen from above, given as (y, inner x, outer x), as a distance from a middle point for every angle a."""
    t = np.array(rows,float)
    ring = np.concatenate([np.c_[t[:,2],t[:,0]],np.c_[t[:,1],t[:,0]][::-1]])
    from scipy.interpolate import interp1d
    q = ring-middle
    ang = np.unwrap(np.arctan2(q[:,0],-q[:,1]))
    o = np.argsort(ang)
    ang, far = ang[o], np.linalg.norm(q,axis=1)[o]
    ang, far = np.r_[ang-2*np.pi,ang,ang+2*np.pi], np.tile(far,3)
    return interp1d(ang,far)(np.radians(a))


SOLE = [(-9.95,9.5,10.7),(-9.6,8.4,12.1),(-8.8,7.5,13.0),(-7.5,7.0,13.55),(-6,6.85,13.75),(-4.5,6.8,13.65),(-3,6.7,13.3),(-1,6.25,12.7),(1,5.9,12.1),(2.6,5.9,11.6),(3.7,6.35,10.95),(4.25,7.3,10.0)]


def tube(path, half, up, sides=12, rings=14):
    """A rounded limb along a path: half widths (across, along up) at each of its points. Points, faces and smooth normals."""
    from scipy.interpolate import PchipInterpolator
    path, half = np.array(path,float), np.array(half,float)
    t = np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))]
    long = t[-1]
    t /= long
    u = np.sin(np.linspace(0,np.pi/2,rings))                       # denser at the tip, which is round
    mid, h = PchipInterpolator(t,path)(u), PchipInterpolator(t,half)(u)
    h = h*np.sqrt(np.clip(1-np.clip(1-(1-u)*long/h[:,0],0,1)**2,.12,1))[:,None]
    along = unit(np.gradient(mid,axis=0))
    side = unit(np.cross(along,np.array(up,float)))
    top = np.cross(side,along)
    a = np.arange(sides)*2*np.pi/sides
    c_, s_ = np.cos(a)[None,:,None], np.sin(a)[None,:,None]
    p = mid[:,None]+c_*side[:,None]*h[:,None,:1]+s_*top[:,None]*h[:,None,1:]
    n = unit(c_*side[:,None]*(h[:,None,1:]+1e-4)+s_*top[:,None]*(h[:,None,:1]+1e-4))
    n[-1] = along[-1]
    faces = [(k*sides+c,(k+1)*sides+c,(k+1)*sides+(c+1)%sides,k*sides+(c+1)%sides) for k in range(rings-1) for c in range(sides)]
    last = (rings-1)*sides
    faces += [(0,c,c+1,-1) for c in range(1,sides-1)]+[(last,last+c+1,last+c,-1) for c in range(1,sides-1)]
    return p.reshape(-1,3), np.array(faces), n.reshape(-1,3)


def glove():
    """His gloved right hand, its fingers where the Tripo hand has them, so that corrupted_rem_arms_glove.curl closes it. His right one as it is, not mirrored."""
    out = (-.86,.1,.5)                       # where the back of the hand looks
    parts = [tube([(-21.2,-2.2,51.6),(-22.6,-2.9,49.6),(-24.2,-3.6,48.0),(-25.5,-4.0,46.7),(-26.05,-4.1,45.5)],[(1.5,1.3),(1.65,1.3),(1.98,1.2),(2.1,.98),(2.0,.8)],out,16),
             tube([(-25.0,-5.4,47.2),(-25.7,-5.8,45.4),(-25.6,-5.65,43.8),(-25.0,-5.35,42.3)],[(.64,.62),(.6,.58),(.54,.52),(.46,.44)],out),
             tube([(-25.8,-4.5,47.1),(-26.75,-4.72,45.1),(-26.75,-4.62,43.3),(-26.2,-4.4,41.6)],[(.64,.62),(.6,.58),(.54,.52),(.46,.44)],out),
             tube([(-25.9,-3.5,47.1),(-26.85,-3.6,45.2),(-26.8,-3.52,43.5),(-26.2,-3.4,42.0)],[(.62,.6),(.58,.56),(.52,.5),(.44,.42)],out),
             tube([(-25.6,-2.6,47.2),(-26.5,-2.48,45.7),(-26.5,-2.4,44.5),(-26.05,-2.35,43.2)],[(.58,.56),(.53,.51),(.47,.46),(.4,.38)],out),
             tube([(-22.9,-3.9,49.3),(-23.1,-5.35,47.6),(-23.2,-5.75,45.9),(-23.5,-5.75,43.9)],[(.85,.8),(.78,.72),(.64,.6),(.52,.48)],(-.5,-.8,.2))]
    points, faces, soft, at = [], [], [], 0
    for p,f,n in parts:
        points.append(p)
        faces.append(np.where(f>=0,f+at,-1))
        soft.append(n)
        at += len(p)
    p = np.concatenate(points)
    return dict(v=p,f=np.concatenate(faces),soft=np.concatenate(soft),w=weights(RightHand=np.ones(len(p))),side=np.array('own'))


def sole_weights(p):
    toe = smooth(-p[...,1],4.2,6.6)
    return weights(LeftFoot=1-toe,LeftToeBase=toe)


def sole():
    a = np.arange(-180,180,7.5)
    r = np.radians(a)
    mid = np.array([9.7,-3.])
    far = outline(SOLE,a,mid)
    rows = [(1.85,.92),(1.8,.985),(1.65,1.),(.15,1.),(.0,.985),(.0,.9)]
    p = np.array([np.stack([mid[0]+k*far*np.sin(r),mid[1]-k*far*np.cos(r),0*r+z],-1) for z,k in rows])
    s = Shell('sole',p,a,soft=grid_normals(p),weights=sole_weights(p),mirror='both')
    s.fill(K['sandal'])
    top, low = s.v[2], s.v[3]
    at = lambda z: top+(low-top)*(1.65-z)/1.5
    for x,w in ((-24,9),(100,12),(-146,10)):           # worn notches in its lower edge
        s.fill(K['black'],[(x-w,s.v[4]),(x-w,at(.15)),(x-w*.45,at(.5)),(x-w*.1,at(.62)),(x+w*.5,at(.4)),(x+w,at(.15)),(x+w,s.v[4])])
    return s


def foot():
    """Foot and tabi sock, from the sole up into the ankle cuff. The lines and the strap of the sandal are paint."""
    a = np.arange(-180,180,9.)
    r = np.radians(a)
    #        z   ahead behind  inner outer
    f = round_table([(1.5,-9.35,4.05,6.35,13.2),(2.2,-9.45,4.05,6.2,13.3),(3.0,-9.1,3.85,6.3,13.0),(3.6,-8.3,3.65,6.45,12.7),(4.1,-7.1,3.5,6.55,12.35),(4.6,-5.75,3.35,6.65,11.95),(5.1,-4.75,3.2,6.75,11.5),(5.7,-3.5,2.85,6.95,10.95),(6.3,-2.5,2.3,7.15,10.45),(7.4,-1.6,1.8,7.3,10.2)])
    rows, zs = [], [7.4,6.8,6.4,6,5.7,5.4,5.1,4.85,4.6,4.35,4.1,3.85,3.6,3.3,3,2.6,2.2,1.5]
    for z in zs:
        y0, y1, x0, x1 = f(z)
        my = -.4*(y1-y0)/13+y1-(y1-y0)*.42                       # the widest place lies ahead of the heel
        c, s_ = np.cos(r), np.sin(r)
        n = 2.25
        k = (abs(c)**n+abs(s_)**n)**(-1/n)
        ahead = np.where(c>0,my-y0,y1-my)
        x = (x0+x1)/2+(x1-x0)/2*s_*k
        y = my-ahead*c*k
        # toes: a dent between the great toe and the others
        dent = np.exp(-((a+4)/6)**2)*smooth(-y,5.5,8.3)*smooth(-z,-3.9,-3.0)
        y = y+dent*.9
        # never past the sole he stands on
        u, w = x-9.7, y+3.
        k = np.minimum(1,.955*outline(SOLE,np.degrees(np.arctan2(u,-w)),np.array([9.7,-3.]))/np.hypot(u,w))
        x, y = 9.7+u*k, -3.+w*k
        rows.append(np.stack([x,y,0*r+z],-1))
    p = np.array(rows)
    s = Shell('foot',p,a,soft=grid_normals(p),weights=sole_weights(p),mirror='both')
    at = lambda *q: [(x,np.interp(-z,-np.array(zs),s.v)) for x,z in q]
    black, light = K['black'], K['shin']
    s.fill(light)
    s.fill(black,at((-180,7.5),(180,7.5),(180,5.55),(130,5.7),(90,5.5),(40,5.75),(0,5.95),(-40,5.75),(-90,5.5),(-130,5.7),(-180,5.55)))
    # the strap lies straight across the instep as seen from above, its outer end farther back
    strap = [(-77,1.3),(-69,1.95),(-58,2.75),(-42,3.55),(-24,4.05),(-4,4.3),(16,4.4),(34,4.3),(52,3.95),(68,3.35),(82,2.55),(91,1.9),(95,1.4)]
    # the toes, the great one inside and the others beside it, lie in the ink below the strap
    s.fill(black,at(*strap,(60,1.2),(0,1.2),(-50,1.2)))
    s.fill(light,at((-55,1.95),(-50,2.45),(-36,2.95),(-20,3.2),(-9,3.05),(-4,2.55),(-6,1.95)))
    s.fill(light,at((7,1.95),(5,2.8),(10,3.3),(26,3.35),(44,3.1),(60,2.65),(74,2.05),(76,1.9)))
    for x in (30,47):
        s.stroke(black,at((x+1,2.75-(x-30)*.02),(x-1,2.2),(x,1.6)),.2,ends=(.1,.7))
    s.stroke(black,at(*strap),1.75,ends=(1,1))
    s.stroke(K['strap'],at(*strap),1.05,ends=(1,1))
    # the strap round the heel
    for m in (1,-1):
        s.stroke(black,at((m*154,5.7),(m*142,4.4),(m*124,3.0),(m*107,1.5)),.7,ends=(.9,.9))
    s.fill(black,at((-180,1.95),(-120,2.0),(-60,1.9),(0,1.85),(60,1.95),(120,2.05),(180,1.95),(180,1.3),(-180,1.3)))
    return s


DATA = {}


def replace(new, old):
    """In one step, and again if somebody just reads the old one."""
    import os
    import time
    for _ in range(50):
        try:
            return os.replace(new,old)
        except PermissionError:
            time.sleep(.2)
    raise SystemExit(f'{old} is in use')


def main():
    import cv2
    DATA.update(np.load(here/'phase1.npz',allow_pickle=False))
    BONES[:] = [str(b) for b in DATA['bones']]
    HEAD.update({b:DATA['head'][i].astype(float) for i,b in enumerate(BONES)})
    fore, ankle = Bone('RightForeArm','RightHand',True), Bone('LeftLeg','LeftFoot')
    shells = [leg(),cuff(),koshi(),torso(),rope('rope1',53.9,.58,6.15,'violet',17),rope('rope2',52.82,.58,6.2,'violet',16),rope('rope3',51.55,.68,6.4,'rope',16),
              upper_arm(False),upper_arm(True),wraps(),
              band('wrist',fore,[(9.9,.45,0,1.5,1.7),(10.0,.45,0,1.95,2.1),(10.4,.45,0,2.15,2.3),(11.6,.45,0,2.2,2.35),(12.3,.45,0,2.1,2.25),(12.5,.45,0,1.5,1.6)],['glove'],'wrap','right'),
              shin(),
              band('ankle',ankle,[(13.9,0,-.3,1.5,1.8),(14.0,0,-.3,1.85,2.15),(14.4,0,-.3,2.05,2.4),(15.7,0,-.35,2.3,2.65),(16.2,0,-.35,2.2,2.5),(16.35,0,-.35,1.6,1.9)],['shin','sandal'],'shin','both',.7),
              foot(),sole()]
    print('picture filled to',pack(shells,SIZE),'of',SIZE)
    ids = atlas(shells,SIZE)
    for file,k in (('body_light.png',0),('body_shade.png',1)):
        from PIL import Image
        im = Image.fromarray(ids,'P')
        im.putpalette(sum([[int(c[k][i:i+2],16) for i in (1,3,5)] for c in PAINT.values()],[]))
        im.save(here/('new '+file),optimize=True)
        replace(here/('new '+file),here/file)
    out = {}
    for s in shells:
        points, faces, uv = s.mesh(SIZE)
        out.update({f'{s.name}/v':points.astype(np.float32),f'{s.name}/f':faces.astype(np.int32),f'{s.name}/uv':uv.astype(np.float32),f'{s.name}/soft':unit(s.by_point(s.soft)).astype(np.float32),
                    f'{s.name}/w':s.by_point(s.weights).astype(np.float32),f'{s.name}/side':np.array({True:'both',False:'one'}.get(s.mirror,s.mirror))})
    out.update({f'glove/{k}':v.astype(np.float32) if k in ('v','soft','w') else v for k,v in glove().items()})
    np.savez_compressed(here/'new body.npz',**out)
    replace(here/'new body.npz',here/'body.npz')
    print({s.name:len(s.p.reshape(-1,3)) for s in shells})
    return shells


if __name__=='__main__':
    main()
