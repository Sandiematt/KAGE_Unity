"""Takes Kage's old dress off one of his drawings, for an armour that is a whole outfit (CONTRACT.md, "The old dress comes off").

The gi, the hakama with its bands, the obi with its knot and tails and the laces of his shins go. His scarf and his boots may take colours of the armour. What
stays of the sheet as it is are his head, his gloves, his weapon and its scabbard.

The twin of Undress() in KageBody.shader and of KageUndress.cs, sum for sum: change the three together.

Colours alone can't tell his clothes from the rest: gloves, face and the lacquer of the scabbard are as dark as the gi. But he was drawn by rules
(KageCostume in Tools/kage_combat/dynamics.py), and his joints and the depth sheet say where in space every pixel of him is. So a pixel goes when it has a
colour of the old dress and lies where the old dress was drawn, and not where a glove, a boot, his head or the scabbard is.
"""
import numpy as np

HIPS, SPINE2, NECK, HEAD = 0, 3, 4, 5
ARMS, LEGS = ((6,7,8),(9,10,11)), ((12,13,14),(15,16,17))           # right, left: shoulder, elbow, wrist; hip, knee, ankle
CUFF = .52                          # of the way from the ankle to the knee: the band of the hakama
MOUTH, AXIS = (-7.6,-2.6,1.4), (0.,.83,-.55)        # the scabbard: SAYA_AT and SAYA_AXIS of dynamics.py
BROAD = 2.7                         # how many times wider a cleaver is than a katana's blade
GRIP = 24.5                         # mm from the guard to the end of the longest dark grip
INKED, REACH = 17, 3                # what is darker (0 to 255) is a contour; pixels from its middle to what it goes round
AROUND = ((3,0),(-3,0),(0,3),(0,-3),(2,2),(-2,2),(2,-2),(-2,-2))
NONE = (0.,0.,0.,0.,0.,1.,0.,0.)    # a volume that holds nothing


def turned(q, v):
    x, w = np.asarray(q[:3],float), q[3]
    t = 2*np.cross(x,v)
    return np.asarray(v,float)+w*t+np.cross(x,t)


def flat(v, other=(0.,-1.)):
    n = np.hypot(*v)
    return v/n if n>1e-3 else np.array(other)


def volumes(places, turns, hidden=(False,False), blade=None):
    """Where things are in a drawing, from its joints: what KageUndress.cs hands to the shader. mm of the cell.

    hidden: whether his right and his left hand lie behind something, as the manifest says of the drawing.
    blade: its hilt and its tip, (y, z) and (y, z): the grip in his right hand runs on from there.
    cloth, 14 rows, and keep, 8 rows, are volumes: from (y, z) to (y, z), radius, nearest x, farthest x. The first four of cloth are the shins, the first two
    of keep the boots, the last his blade.
    """
    p = np.asarray(places,float)
    hip, neck, head, chest = p[HIPS], p[NECK], p[HEAD], p[SPINE2]
    up, ahead = flat(turned(turns[HIPS],(0,0,1))[1:],(0.,1.)), flat(turned(turns[HIPS],(0,-1,0))[1:])
    sheets = p[LEGS[0][0]][0]-4, p[LEGS[1][0]][0]-4         # how near each trouser leg was drawn
    near, far = min(sheets), max(sheets)
    row = lambda a,b,r,lo,hi: (a[-2],a[-1],b[-2],b[-1],r,lo,hi,0.)
    shins, bands, rest = [], [], []
    for thigh,leg,foot in LEGS:
        cuff, shin = p[foot]+(p[leg]-p[foot])*CUFF, p[leg][0]-2.3
        shins.append(row(cuff,p[foot],4.6,shin-1.7,shin+1.5))
        bands.append(row(cuff,cuff,6.2,min(near,shin)-4.4,max(far,shin)+1.5))
        rest += [row(p[thigh],p[leg],14,near-1.1,far+1.2), row(p[leg],cuff,10.5,min(near,shin)-1.3,max(far,shin)+1.2)]
    for arm,fore,hand in ARMS:
        a, e, w = p[arm], p[fore], p[hand]
        rest += [row(a,e+(w-e)*.1,5.9,min(a[0],e[0])-5.2,max(a[0],e[0])+5), row(e,w,3.6,min(e[0],w[0])-3.4,max(e[0],w[0])+3)]
    rest.append(row(hip[1:]-up*2.5,neck[1:]+(chest-neck)[1:]*.1,9.4,min(hip[0],chest[0],neck[0])-6.6,max(hip[0],chest[0],neck[0])+7))
    knees = (p[LEGS[0][1]]+p[LEGS[1][1]])[1:]*.5
    rest.append(row(hip[1:],hip[1:]+(knees-hip[1:])*.7,12,near-1.1,far+1.2))         # the seat, and the cloth between the thighs
    keep = []
    for _,_,foot in LEGS:           # the boot, from the heel to the toes
        heel, toe = p[foot]+turned(turns[foot],(0,1.2,-1.6)), p[foot]+turned(turns[foot],(0,-7.6,-3.2))
        keep.append(row(heel,toe,4.1,min(heel[0],toe[0])-5.5,max(heel[0],toe[0])+5.5))
    for (_,fore,hand),behind in zip(ARMS,hidden):
        w = p[hand]
        d = flat((w-p[fore])[1:])
        middle = w[1:]+d*1.6
        # a glove that lies at the depth of a trouser leg it crosses is behind that leg: nothing of it is seen there
        for leg,sheet in zip(LEGS,sheets):
            behind = behind or w[0]-3.9<sheet<w[0]-1.35 and min(apart(middle,p[a][1:],p[b][1:]) for a,b in zip(leg,leg[1:]))<8.5
        keep.append(NONE if behind else row(w[1:]+d*.6,w[1:]+d*2.6,5.6,w[0]-3.5,w[0]-1.75))
    keep.append(row(head+turned(turns[HEAD],(0,-1.2,1.5)),head+turned(turns[HEAD],(0,1.2,-.5)),10.5,head[0]-8.2,head[0]-5.2))
    keep.append(row(neck*.5+head*.5,head,3.6,min(neck[0],head[0])-6.2,max(neck[0],head[0])+4.4))
    grip = steel = NONE
    if blade is not None:
        hilt, tip = (np.array(q,float) for q in blade)
        if np.hypot(*(tip-hilt))>1:
            hand = p[ARMS[0][2]][0]
            grip = row(hilt,hilt-flat(tip-hilt)*GRIP,2.5,hand-1.6,hand+.75)
            steel = row(hilt,tip,2.6,hand-2.4,hand+.75)
    keep += [grip,steel]
    axis = turned(turns[HIPS],AXIS)
    axis[0] = 0
    n = np.linalg.norm(axis)
    if n<.6:
        axis = axis+(np.array(AXIS)-axis)*(1-n/.6)
    axis = axis/max(1e-3,np.linalg.norm(axis))
    mouth = turned(turns[HIPS],(0,MOUTH[1],MOUTH[2]))
    return dict(cloth=np.array(shins+bands+rest),keep=np.array(keep),hip=(hip[1],hip[2],*ahead),
                depth=(min(hip[0]-5.8,near-.5),min(hip[0]-6.1,near-.8)),            # of the obi and of its tails
                neck=(neck[1],neck[2],neck[0]),scabbard=(hip[1]+mouth[1],hip[2]+mouth[2],axis[1],axis[2]),lacquer=hip[0]+MOUTH[0])


def apart(p, a, b):
    d = b-a
    t = np.clip((p-a)@d/max(1e-6,d@d),0,1)
    return np.hypot(*(p-a-d*t))


def inside(rows, x, y, z):
    """Which of the places lie in one of the volumes."""
    found = np.zeros(x.shape,bool)
    for ay,az,by,bz,r,lo,hi,_ in rows:
        dy, dz = by-ay, bz-az
        t = np.clip(((y-ay)*dy+(z-az)*dz)/max(1e-6,dy*dy+dz*dz),0,1)
        found |= ((y-ay-dy*t)**2+(z-az-dz*t)**2<r*r) & (x>lo) & (x<hi)
    return found


def bare_shin(row, x, y, z):
    """The leg above the ankle, which goes into the boot: it lies on a plane of its own, and it is no boot."""
    ay, az, by, bz, _, lo, hi, _ = row
    dy, dz = by-ay, bz-az
    n = max(1e-3,np.hypot(dy,dz))
    along, aside = ((y-ay)*dy+(z-az)*dz)/n, ((y-ay)*dz-(z-az)*dy)/n
    return (along<n-1.2) & (np.abs(aside)<3.2) & (np.abs(x-(lo+hi)*.5-.1)<.75)


def is_red(r, cool):
    return (r>1.6*cool+9) & (cool<62)


def is_steel(r, g, b):
    """A colour that nothing of his clothes has: a blade, brass, a wooden haft."""
    cool, top, low = np.maximum(g,b), np.maximum(np.maximum(r,g),b), np.minimum(np.minimum(r,g),b)
    return ~is_red(r,cool) & ~is_dark(r,g,b) & ((cool>70) | (top-low>14) & (top>36))


def is_dark(r, g, b):
    """Black cloth, or black cloth on its way to red at the edge of a lace."""
    cool, top, low = np.maximum(g,b), np.maximum(np.maximum(r,g),b), np.minimum(np.minimum(r,g),b)
    return ~is_red(r,cool) & ((top<62) & (top-low<12) | (cool<62) & (r>=cool) & (np.abs(g-b)<6))


def beside(picture):
    """For every pixel of a picture (h, w, 4): is there red, or steel, REACH pixels away?"""
    r, g, b, a = (picture[:,:,k].astype(int) for k in range(4))
    red, steel = (a>127) & is_red(r,np.maximum(g,b)) & (r>90), (a>127) & is_steel(r,g,b)
    h, w = red.shape
    found = []
    for mask in (red,steel):
        wide = np.pad(mask,REACH)
        found.append(np.any([wide[REACH+v:REACH+v+h,REACH+u:REACH+u+w] for u,v in AROUND],0))
    return found


def on_scarf(picture, x, left, top, px, v):
    """Which pixels of a picture are his scarf's, where they are red. Its tails were drawn on one plane of the cell, the wrap at one distance before the neck. Any
    other red is his weapon's, but for the edge of a blade that crosses the scarf: two pixels from the scarf it is still the scarf's."""
    h, w = x.shape
    ny, nz, nx = v['neck']
    y, z = -(np.arange(w)+.5+left)[None,:]/px, -(np.arange(h)+.5+top)[:,None]/px
    r, g, b, a = (picture[:,:,k].astype(int) for k in range(4))
    here = (np.abs(x+5.65)<.8) | (np.hypot(y-ny,z-nz)<9.5) & (x>nx-10.8) & (x<nx-7.4)
    wide = np.pad(here & (a>127) & is_red(r,np.maximum(g,b)),2)
    return here | np.any([wide[2+q:2+q+h,2+p:2+p+w] for p,q in ((2,0),(-2,0),(0,2),(0,-2))],0)


def ramp(r, colours):
    """The scarf's own reds, by how red they are, as the colours of the armour: light, middle, shade, deep."""
    out, last = np.zeros((len(r),3)), None
    light, middle, shade, deep = (np.array(c,float) for c in colours)
    steps = ((4,np.array((4.,3.,3.))),(82,deep),(122,shade),(176,middle),(204,light))
    for (a,p),(b,q) in zip(steps,steps[1:]):
        t = np.clip((r-a)/(b-a),0,1)[:,None]
        out = np.where((r>=a)[:,None],p+(q-p)*t,out) if last is not None else p+(q-p)*t
        last = b
    return out


def undress(picture, x, left, top, px, v, dress):
    """The picture (h, w, 4), straight alpha, without the old dress. x: mm at the middle of every pixel. left, top: its corner in pixels from the foot pivot."""
    red_near, steel_near = beside(picture)
    rows, columns = np.nonzero(picture[:,:,3]>0)
    scarf = on_scarf(picture,x,left,top,px,v)
    c = picture[rows,columns].astype(float)
    red_near, steel_near = red_near[rows,columns], steel_near[rows,columns]
    x, y, z = x[rows,columns], -(columns+.5+left)/px, -(rows+.5+top)/px
    r, g, b = c[:,0], c[:,1], c[:,2]
    most, red, dark = c[:,:3].max(1), is_red(r,np.maximum(g,b)), is_dark(r,g,b)

    hy, hz, ay, az = v['hip']
    # ahead of his hips and up from them: up is ahead, turned a quarter
    f, h = (y-hy)*ay+(z-hz)*az, (y-hy)*az-(z-hz)*ay
    belt, front = v['depth']
    at_belt = (np.abs(f)<9.6) & (h>-3.4) & (h<6.4)
    obi = at_belt & ((x>belt-2.2) & (x<belt+1) | red & steel_near)
    ky, kz = f-3.4, h-.3
    far = np.hypot(ky,kz)
    down = z-hz-(3.4*az-.3*ay)
    tail = (far<23) & ((down<2.5) | (far<13)) & (x>front-1) & (x<front+1.6) & (far<np.hypot(y-v['neck'][0],z-v['neck'][1])+4)
    old = obi | tail | inside(v['cloth'][:4],x,y,z)
    blade = inside(v['keep'][7:],x,y,z)
    wide = v['keep'][7:].copy()
    wide[:,4] *= BROAD
    broad = inside(wide,x,y,z) | inside(v['keep'][6:7],x,y,z)       # a cleaver, and a wrapped grip
    gone = red & old & ~(broad & ((g>29) | (g>b)))         # his own red is never so warm: this is wrapping or enamel

    boot = np.zeros(len(x),bool)
    for k in range(2):
        boot |= inside(v['keep'][k:k+1],x,y,z) & ~bare_shin(v['cloth'][k],x,y,z)
    my, mz, sy, sz = v['scabbard']
    d = (y-my)*sy+(z-mz)*sz
    off = ((z-mz)*sy-(y-my)*sz)*(1 if sy>0 else -1)-.0022*np.maximum(d,0)**2
    lacquer = v['lacquer']-.3*np.maximum(d,0)
    saya = (np.abs(off)<2.1) & (d>-14) & (d<33.5) & (x>lacquer-1.1) & (x<lacquer+.4)
    keep = boot | inside(v['keep'][2:7],x,y,z) | blade | saya
    keep |= broad & (x<v['cloth'][12][5]+1.2)
    keep |= (most<INKED) & (steel_near | red_near & ~old)
    gone |= dark & ~keep & (obi | tail | inside(v['cloth'],x,y,z))

    out = c.copy()
    # the scabbard has no red: that is the edge of what lay behind it
    out[red & ~gone & ~scarf[rows,columns] & saya,:3] = 4,3,3
    if dress.get('scarf'):
        cloth = red & ~gone & scarf[rows,columns]
        out[cloth,:3] = ramp(r[cloth],dress['scarf'])
    if dress.get('boots'):
        worn = dark & boot & ~gone
        t = np.clip((most[worn]-6)/20,0,1.3)[:,None]
        out[worn,:3] = np.clip(np.array((4.,3.,3.))*(1-np.minimum(t,1))+np.array(dress['boots'],float)*t,0,255)
    out[gone] = 0
    done = picture.copy()
    done[rows,columns] = np.round(out).astype(np.uint8)
    return done
