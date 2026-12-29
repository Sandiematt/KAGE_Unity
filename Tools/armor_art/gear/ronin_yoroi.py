"""Ronin Armor: a boiled-leather belly plate under an open, torn travel vest, a rope slung across it, one iron shoulder.

Lopsided on purpose. His right side is the near one, so it carries the iron; the rope starts on the bare left shoulder.
Everything on the trunk is written in bind space (mm from the hips) and shares one set of weights, so no layer of it
can slide into another when he bends. The skirt and tails hang on a joint of their own that keeps to the picture plane,
because the trousers they lie on are drawn flat in it however far he turns his hips.

A whole outfit (Gear.undress): wide moss-grey trousers, patched on the thigh and torn at the knee, straw bound round the shins, a belt of old leather with an iron
buckle over a rag of a sash, sandals. The scarf has faded to rust on the road.
"""
from gearkit import *
import outfit as wear

PAINT = dict(
    vest='#6e4c3b', vestlit='#94705a', vestdeep='#4a3227', lining='#2c1e18',
    leather='#613b27', leatherlit='#7f5136', leatherdeep='#2f1c13', lip='#a06a48', mend='#b58a62',
    rope='#9a7852', ropelit='#c9a878', ropedeep='#54402b',
    iron='#3b404c', ironlit='#596172', irondeep='#1f222b', stud='#949cab',
    rust='#6f3022', rustlit='#94442d',
    moss='#565a48', mosslit='#747960', mossdeep='#363a2e', patch='#7a5a3c', shirt='#3d342e', shirtlit='#574a40',
    faded='#b85a3a', fadedmid='#91402a', fadedshade='#5c2418', fadeddeep='#35130d', boot='#5e4632')

# ---- the trunk he wears it on --------------------------------------------------------------------------------------
# height, centre (y), half width, front, back: the stack of KageCostume.torso in the bind pose, but narrower at the waist. He is
# drawn thin toward the camera, and his blade lies only 9.5 mm in front of him in guard: nothing here may reach as far.
STACK = [(1.0,0,5.6,5.4,5.6), (4.0,.7,5.7,5.6,5.9), (9.59,1.68,6.0,6.2,6.1), (15.49,2.71,6.7,7.0,7.3),
         (19.1,3.35,7.2,6.1,7.4), (21.2,3.71,5.6,4.0,5.4), (22.4,3.9,3.6,2.8,3.2)]
JOINTS = (('Hips',-9,1.0), ('Spine',1.0,4.0), ('Spine1',4.0,9.59), ('Spine2',9.59,15.49))


def trunk(a, z, r=0., side=0.):
    """A point r mm off his body, side more at his flanks: a degrees round it from the front (his right is -90), z mm over the hips."""
    row = STACK[0]
    for p,q in zip(STACK,STACK[1:]):
        if z>=p[0]:
            t = min(1,(z-p[0])/(q[0]-p[0]))
            row = [u+(w-u)*t for u,w in zip(p,q)]
    _, y, wide, fore, aft = row
    s, c = sin(radians(a)), cos(radians(a))
    return V(((wide+r+side)*s, y-((fore if c>0 else aft)+r)*c, z))


def bend(k):
    """Weight of trunk joint k by height: all of it at its own height, none at its neighbours'."""
    _, low, top = JOINTS[k]
    def weight(p):
        up = max(0,min(1,(p.z-low)/(top-low)))
        if k+1==len(JOINTS):
            return up
        _, l, t = JOINTS[k+1]
        return up*(1-max(0,min(1,(p.z-l)/(t-l))))
    return weight


TRUNK = {name:bend(k) for k,(name,_,_) in enumerate(JOINTS)}


# ---- shapes --------------------------------------------------------------------------------------------------------
def shell(solid, grid, thick, tone, edge):
    """A slab from a grid of outer points (rows of columns) with a back and a rim. tone(row, column) paints its facets.

    Returns at(u, v, r): the place over column u and row v, r mm off the facet that lies there, for what is laid on it.
    """
    rows, n = len(grid), len(grid[0])
    centre = sum((p for row in grid for p in row),V((0,0,0)))/(rows*n)
    out = []
    for i,row in enumerate(grid):
        line = []
        for j,p in enumerate(row):
            d = (row[min(n-1,j+1)]-row[max(0,j-1)]).cross(grid[min(rows-1,i+1)][j]-grid[max(0,i-1)][j]).normalized()
            line.append(d if d.dot(p-centre)>0 else -d)
        out.append(line)
    solid.loft([list(row)+[p-d*thick for p,d in zip(row[::-1],dirs[::-1])] for row,dirs in zip(grid,out)],
               lambda i,j: tone(i,j) if j<n-1 else edge)
    def at(u, v, r):
        j, i = min(n-2,max(0,int(u))), min(rows-2,max(0,int(v)))
        a, b, c, d = grid[i][j], grid[i][j+1], grid[i+1][j+1], grid[i+1][j]
        up = (c-a).cross(d-b).normalized()
        if up.dot(out[i][j]+out[i+1][j+1])<0:
            up = -up
        return a.lerp(b,u-j).lerp(d.lerp(c,u-j),v-i)+up*r
    return at


def lay(solid, at, outline, thick, paint, bevel=0., edge=None):
    """A flat shape on a shell, cut where the facets under it meet."""
    solid.slab(outline,lambda u,v,r: at(u,v,r-.15),thick+.15,paint,bevel=bevel,edge=edge,grid=(1,1))


def strands(solid, path, radius, pitch, loop=False):
    """A laid rope: three strands, lit on their crowns and dark between them, wound round a line of vectors."""
    around = ('ropedeep','rope','ropelit')*3
    n, rings, u, gone, first = len(around), [], None, 0., None
    if loop:        # a closed rope has to come back to the same strand
        whole = sum((path[(i+1)%len(path)]-p).length for i,p in enumerate(path))
        pitch = whole/max(1,round(whole/pitch*3))*3
    for i,p in enumerate(path):
        a = path[i-1] if i or loop else p
        b = path[(i+1)%len(path)] if loop else path[min(i+1,len(path)-1)]
        axis = (b-a).normalized()
        u = axis.orthogonal() if u is None else u
        u = (u-axis*u.dot(axis)).normalized()
        first = first or (axis,u)
        rings.append((p,u,axis.cross(u),gone/pitch))
        gone += (path[(i+1)%len(path)]-p).length
    off = 0.
    if loop:        # what the frame has turned on its way round is taken back along the way
        axis, start = first
        u = (u-axis*u.dot(axis)).normalized()
        off = u.angle(start,0)*(1 if u.cross(start).dot(axis)>0 else -1)
    contours = []
    for i,(p,u,v,turns) in enumerate(rings):
        ring = []
        for j in range(n):
            w = tau*(j/n+turns)+off*i/len(rings)
            ring.append(p+(u*cos(w)+v*sin(w))*(radius*(.84 if j%3==0 else 1.0)))
        contours.append(ring)
    solid.loft(contours,lambda i,j: around[j],loop)


ARM = V((-.598,.012,-.801)).normalized()           # the right upper arm in the bind pose, and what lies outward of it
ARM_OUT = V((-.801,0,.598)).normalized()
SHOULDER, ARM_LONG = V((-6.814,3.869,16.23)), 10.6
ELBOW = V((-13.15,3.95,7.74))                      # the right forearm: where it starts, its way and its length
FORE = V((-.643,-.034,-.766)).normalized()
FORE_OUT = V((-.766,0,.643)).normalized()
FORE_LONG = 11.15


# ---- the pieces ----------------------------------------------------------------------------------------------------
def plate(g):
    """The hara-ate: a ridge down the middle, two big planes a side, a rolled lip on top. One patch sewn over an old hole."""
    s = g.solid()
    way, up = [-84,-56,-28,0,28,56,84], [0,.1,.5,.88,1]
    def place(a, h):
        e = (a/84)**2
        low, high = 6.0+.2*e, 14.4-3.4*e
        belly = 1.6-1.5*abs(a/84)+.4*sin(pi*h)+(.4 if h>.88 else 0)
        return trunk(a,low+(high-low)*h,belly)
    at = shell(s,[[place(a,h) for a in way] for h in up],.9,
               lambda i,j: 'lip^' if i==3 else 'leatherdeep' if i==0 else 'leatherlit' if j in (2,3) else 'leather','leatherdeep')
    # The patch sits above the rope, where the lapels leave the plate open. One clean shape: stitches would be noise at this size.
    def patch(wide, tall):
        return [(2.72+a*wide+b*.18,2.26+b*tall-a*.2) for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))]
    lay(s,at,patch(.74,.66),.12,'seam!')
    lay(s,at,patch(.58,.48),.3,'mend')
    g.skin('Hara-ate',s,TRUNK)


# The vest's front edge: height, degrees from the middle of his chest, mm off his body, more at his flanks. Down in the obi it is
# as broad as he is, or black would show beside it, and flat at the flank, or it would come through the obi.
OPEN = [(1.8,70,-.9,-.6),(4.7,70,-.2,-.4),(6.0,69,.7,0),(9.8,62,1.0,0),(14.2,50,1.1,0),(18.6,37,1.1,0),(20.8,30,.8,0),(22.0,26,.5,0)]


def vest(g):
    """The travel vest: open in front, tucked into the obi, with a broad lapel turned back on each side."""
    s, n = g.solid(), 14
    shell(s,[[trunk(a+(360-2*a)*j/n,z,off,flank) for j in range(n+1)] for z,a,off,flank in OPEN],.6,
          lambda i,j: 'vest^' if i==6 else 'vest','lining')
    g.skin('Vest',s,TRUNK)
    for side in (1,-1):
        s = g.solid()
        shell(s,[[trunk(side*(a-3+wide*k/2),z,off+.6,flank) for k in range(3)]
                 for (z,a,off,flank),wide in zip(OPEN[2:],(12,17,20,19,15,10))],.6,lambda i,j: 'vestlit','vestdeep')
        g.skin('Lapel '+('L' if side>0 else 'R'),s,TRUNK,line=.45)


KNOT = (-64,6.7,2.2)


def rope(g):
    """A thick rope from the left shoulder to the right hip and round his back, with one knot over the hip."""
    way = [(64,20.3,1.8),(48,17.9,2.1),(26,14.0,2.5),(3,10.9,2.9),(-21,8.8,2.7),(-43,7.5,2.3),(-64,6.7,2.0),(-86,5.5,2.0),(-112,5.3,1.9),
           (-140,7.0,2.0),(-166,10.2,2.0),(-192,13.6,2.0),(-218,16.8,2.0),(-244,19.4,1.8),(-272,21.0,1.4)]
    path = [trunk(*p) for p in way]
    n, fine = len(path), []
    for i in range(n):
        a, b, c, d = (path[(i+k)%n] for k in (-1,0,1,2))
        for f in (0,.2,.4,.6,.8):
            fine.append((b*2+(c-a)*f+(a*2-b*5+c*4-d)*(f*f)+(b*3-a-c*3+d)*(f*f*f))*.5)
    s = g.solid()
    strands(s,fine,1.2,8.5,loop=True)
    g.skin('Rope',s,TRUNK,line=.55)
    knot = g.solid()
    c, out = trunk(*KNOT), radial(radians(KNOT[0]))
    along = (trunk(-46,7.4,2.6)-trunk(-82,5.9,2.6)).normalized()
    up = out.cross(along).normalized()
    strands(knot,[c+along*(1.9*cos(t))+up*(2.0*sin(t))+out*(.3*sin(2*t)) for t in (tau*i/18 for i in range(18))],1.2,8.5,loop=True)
    strands(knot,smooth([c-along*1.7-up*1.9+out*.4,c-along*.5-up*.5+out*1.1,c+along*.7+up*.8+out*1.1,c+along*1.7+up*2.1+out*.3]),1.15,8.5)
    g.skin('Knot',knot,TRUNK,line=.55)
    # Its loose end, whipped and frayed. One line only: its breadth is laid out in the picture, so it never turns into a thread.
    root = c-V((0,.774,4.425))-up*1.2+out*.9
    spread = lambda points: [(1.2*a,s) for a,s in points]
    g.cloth('Rope end',root='Spine',chains=[[tuple(root+out*(.12*i)+V((0,.12*i,-2.7*i))) for i in range(7)]],
            shapes=[('rope',spread([(-1,0),(1,0),(1.02,.78),(1.9,1.02),(1.0,.93),(.6,1.07),(.1,.94),(-.6,1.05),(-1,.92),(-1.8,.98),(-1.02,.78)]),0),
                    *[('ropedeep',spread([(-1,k),(1,k+.075),(1,k+.115),(-1,k+.04)]),.15) for k in (.04,.18,.32,.46,.60)],
                    ('ropedeep',spread([(-1.02,.75),(1.02,.75),(1.02,.82),(-1.02,.82)]),.15)],
            line=.55,stiffness=.10,drag=.78,gravity=.09,wind=.05,lift=.28,wave=.05,waveHz=.7,leash=8,floor=True,legs=False)


def shoulder(g):
    """One domed iron plate, dented and riveted, on a virtual joint that goes most of the way with the arm."""
    way = [-102,-68,-36,-14,8,42,74,104]
    # mm along the arm, breadth ahead of it and behind it, height off it. The mass is behind: ahead lies the sword.
    rows = [(-3.4,3.2,3.9,2.8),(-2.4,4.4,5.5,4.2),(.3,4.9,6.8,5.0),(3.6,5.1,7.6,5.4),(6.9,5.3,8.2,5.5),(7.9,5.7,9.2,6.0),(9.9,5.6,9.2,5.9)]
    def place(i, a):
        t, fore, aft, high = rows[i]
        c = cos(radians(a))
        return ARM*(t+1.6*c*min(1,i/4))+Y*((fore if a<0 else aft)*sin(radians(a)))+ARM_OUT*(high*c+(.5 if a==8 else 0))
    grid = [[place(i,a) for a in way] for i in range(len(rows))]
    # The dent: one corner between four facets is knocked in.
    grid[3][3] = grid[3][3]-ARM_OUT*1.2
    grid[3][2] = grid[3][2]-ARM_OUT*.5
    def tone(i, j):
        if i==0:
            return 'ironlit^'
        if i==5:
            return 'stud^'
        if i==4:
            return 'irondeep'
        if j in (2,3) and i in (2,3):
            return 'iron' if i==2 else 'stud'
        return 'ironlit' if j in (3,4) else 'iron'
    s = g.solid()
    at = shell(s,grid,.9,tone,'irondeep')
    # A drawing can move the elbow nearer the camera than the shoulder. The lower rim goes along with it, or the sleeve would
    # come through the plate.
    turn = ('Spine2','RightArm',.85)
    g.bone('SodeR',at='RightArm',turn=turn)
    g.bone('SodeLow',at='RightForeArm',turn=turn)
    low = lambda p: max(0,min(1,(p-SHOULDER).dot(ARM)/ARM_LONG))
    hold = {'SodeR':lambda p: 1-low(p),'SodeLow':low}
    g.skin('Iron shoulder',s.translate(SHOULDER),hold)
    studs = g.solid()
    for u in (1.35,3.6,5.7):
        p = at(u,1.42,0)
        n = (at(u,1.42,1)-p).normalized()
        a = n.cross(ARM).normalized()
        studs.profile(p,a,n.cross(a),[(-.3,1.0,1.0),(.45,.95,.95),(.9,.5,.5)],['stud','stud^'],n=8)
    g.skin('Rivets',studs.translate(SHOULDER),hold,line=.4)
    # What is left of the sleeve under it hangs out in rags.
    rags, way = g.solid(), [-100+20*k for k in range(11)]
    shell(rags,[[ARM*t+Y*((4.5 if a<0 else 7.4)*sin(radians(a)))+ARM_OUT*(4.5*cos(radians(a))) for a in way] for t in (8.2,10.4)]
          +[[ARM*(11.0+t)+Y*((4.6 if a<0 else 7.6)*sin(radians(a)))+ARM_OUT*(4.6*cos(radians(a))) for a,t in zip(way,(.4,1.9,.2,2.6,.9,2.9,.3,1.7,.2,2.3,.6))]],.5,
          lambda i,j: 'vest','lining')
    g.skin('Rags',rags.translate(SHOULDER),hold)


def torn(g):
    """What is left of the left sleeve: a ragged cap over the bare arm."""
    teeth = [0,1,.25,.9,.1,.75,.35,1,.2,.8]
    n = len(teeth)
    def cap(top, reach, tear, wide, flare):
        def ring(k, r):
            out = []
            for j in range(n):
                t = (top,reach,reach+tear*teeth[j])[k]
                w = wide+(flare-wide)*(t-top)/(reach+tear-top)+r
                b = tau*j/n
                out.append(ARM*t+Y*(w*sin(b))+ARM_OUT*(w*cos(b)))
            return out
        s = g.solid()
        s.loft([ring(0,0),ring(1,0),ring(2,0),ring(2,-.6),ring(1,-.6),ring(0,-.6)],lambda i,j: 'vest' if i<2 else 'lining',loop=True)
        return s
    left = cap(-1.4,3.8,3.8,4.0,6.6)               # written on the right arm, worn on the left
    left.vertices = [V((-p.x,p.y,p.z)) for p in left.vertices]
    g.rigid('Torn cap L','LeftArm',left)


def bracer(g):
    """Leather from under the elbow to the glove: a flared cuff, one turn of rope, a dark band at the wrist."""
    s = g.solid()
    corners = [(1,.42),(.42,1),(-.42,1),(-1,.42),(-1,-.42),(-.42,-1),(.42,-1),(1,-.42)]
    runs = [(2.4,3.3,'lip^'),(2.9,3.55,'lip'),(3.6,3.45,'vest'),(3.8,3.15,'vest'),(5.1,3.0,'rope'),(5.12,3.3,'ropelit'),(6.4,3.15,'rope'),
            (6.42,2.85,'vest'),(7.7,2.7,'leather'),(7.72,2.9,'leather'),(8.8,2.7,'leather')]
    # Open at both ends: down the outside, up the inside.
    rings = [(t,r) for t,r,_ in runs]+[(8.8,2.2),(2.4,2.8)]
    s.loft([[ELBOW+FORE*t+Y*(a*r)+FORE_OUT*(b*r) for a,b in corners] for t,r in rings],
           lambda i,j: runs[i][2] if i<len(runs)-1 else ('leather','leatherdeep','lip')[i-len(runs)+1],loop=True)
    # The drawing moves a forearm nearer the camera, the hand more than the elbow. The far end hangs on the hand's place
    # with the forearm's own turn, so the leather follows that and never twists with the wrist.
    g.bone('WristR',at='RightHand',turn=('RightForeArm','RightHand',0))
    share = lambda p: max(0,min(1,(p-ELBOW).dot(FORE)/FORE_LONG))
    g.skin('Bracer R',s,{'RightForeArm':lambda p: 1-share(p),'WristR':share},line=.5)
    g.mirror('Bracer R','Bracer L')


def tails(g):
    """Below the obi: the near skirt of the vest over the trousers, the back tail behind them, a frayed sash end."""
    def line(x, a, b, bow, n=7):
        """From a to b, (y,z) each, bowed that many mm to the back. x runs from the obi's shadow to the trousers' face."""
        return [(x[0]+(x[1]-x[0])*t,a[0]+(b[0]-a[0])*t+bow*sin(pi*t),a[1]+(b[1]-a[1])*t) for t in (i/(n-1) for i in range(n))]
    # Between the near trouser leg (3.7 mm in front of the hips) and the obi's tails (5.4), and the contour lies .8 behind the cloth.
    # The drawn hips don't turn, whatever the pose does: the head keeps to the picture plane, so this joint does too.
    g.bone('Drape',at='Hips',turn=('Hips','Head',1))
    hem = [(2,.80),(1.88,1.0),(1.7,.84),(1.52,1.02),(1.32,.86),(1.14,.97),(1.04,.88),(.80,1.20),(.60,.88),(.4,.98),(.2,.84),(0,.93)]
    g.cloth('Skirt',root='Drape',chains=[line((-4.95,-4.95),(-1.4,1),(-1.0,-20),-.3),line((-4.95,-5.25),(1.2,1),(6.0,-23.5),.6),line((-5.0,-6.9),(3.8,1),(14.5,-19.5),1.6)],
            shapes=[('vest',[(0,0),(1,0),(2,0),*hem],0),
                    ('vestdeep',[(1.0,.2),(1.22,.2),(1.46,.94),(1.32,.86),(1.14,.97),(1.08,.92)],.15),
                    ('vestdeep',[(.30,.2),(.44,.2),(.52,.9),(.4,.98),(.32,.92)],.15),
                    ('vestlit',[(0,0),(.17,0),(.17,.85),(0,.93)],.15)],
            line=.6,stiffness=.16,drag=.72,gravity=.05,wind=.05,lift=.30,wave=.06,waveHz=.75,leash=8,floor=True,legs=False)
    back = [(2,.78),(1.84,.99),(1.62,.82),(1.42,1.02),(1.2,.86),(1.0,1.05),(.74,.88),(.55,.98),(.3,.84),(0,.95)]
    g.cloth('Back tail',root='Drape',chains=[line((3,3),(2.0,1),(10,-26),.8),line((3,3),(3.4,1),(15,-26),1.6),line((3,3),(4.4,2),(21,-20),3.0)],
            shapes=[('vestdeep',[(0,0),(1,0),(2,0),*back],0),
                    ('vest',[(1.3,0),(2,0),(2,.78),(1.84,.99),(1.62,.82),(1.52,.92)],.15)],
            line=.6,stiffness=.13,drag=.74,gravity=.05,wind=.06,lift=.36,wave=.08,waveHz=.7,leash=11,floor=True,legs=False)
    g.cloth('Sash end',root='Drape',chains=[line((1,1),(2.6,1.6),(11.5,-14),1.8,6),line((1,1),(4.0,3.4),(15.5,-12),2.6,6)],
            shapes=[('rust',[(0,0),(1,0),(1,.86),(.86,1.03),(.66,.88),(.45,1.02),(.25,.86),(0,.99)],0),
                    ('rustlit',[(.55,0),(1,0),(1,.86),(.86,1.03),(.66,.88),(.6,.92)],.15)],
            line=.55,stiffness=.10,drag=.78,gravity=.04,wind=.08,lift=.42,wave=.10,waveHz=.95,leash=10,floor=True,legs=False)


def dress(g):
    wear.trunk(g,'Shirt',[(-5,0),(-1,0),(3,0),(7,-.4),(11,-.6),(15,-.4),(18,0),(20.4,0),(22.4,0)],lambda i,j: 'moss' if i<3 else 'shirtlit' if j==3 else 'shirt')
    wear.arm(g,'Sleeve',[(-.12,2.3,2.3),(.05,3.2,3.2),(.55,3.6,3.5),(.9,3.9,3.7,.5),(1.02,3.8,3.6,.7)],lambda i,j: 'shirtlit' if j in (4,5) else 'shirt')
    wear.wraps(g,'Fore wrap',1.02,1.84,2.6,1.9,4,('ropelit','rope','ropedeep'),limb='arm')
    wear.loose(g,'Trousers','moss','mosslit','mossdeep',full=6.9,end=1.18,cuff='ropedeep')
    wide = lambda t: (mix(5.9,6.9,wear.clamp(t/.6)),)*2+(4.7,)
    wear.leg_plate(g,'Patch',[(-2.6,.44),(2.2,.40),(2.8,.62),(-2.0,.66)],wide,a=radians(48),thick=.35,lift=.2,line=.3,paint='patch',only='Right')
    wear.leg_plate(g,'Rag',[(-3.4,.80),(3.4,.80),(3.0,1.10),(2.0,.98),(.9,1.16),(-.3,1.0),(-1.6,1.18),(-2.6,1.0)],lambda t: (6.7,6.7,4.6),a=radians(30),thick=.5,lift=.25,line=.45,paint='mossdeep')
    wear.wraps(g,'Straw',1.25,1.93,3.5,2.7,5,('ropelit','rope','ropedeep'))
    wear.belt(g,'Rag sash',[(5.6,.1),(5.2,.7),(3.6,.9),(3.0,.5),(2.6,.75),(-.9,.8),(-1.3,.1)],['rustlit^','rust','rust','rustlit','rust','rust'])
    wear.belt(g,'Belt',[(3.4,.6),(3.2,1.35),(1.2,1.4),(1.0,.6)],['leatherlit^','leather','leatherdeep'])
    s = g.solid()
    a = radians(-38)
    out, along = V((sin(a),-cos(a),0)), V((cos(a),sin(a),0))
    middle = V((sin(a)*7.0,-cos(a)*7.3,2.2))
    s.slab([(-1.9,-1.8),(1.9,-1.8),(1.9,1.8),(-1.9,1.8)],lambda u,v,r: middle+along*u+Z*v+out*r,.9,'iron',bevel=.5,edge=lambda du,dv: 'stud^' if dv>.2 else 'irondeep',side='irondeep')
    s.slab([(-.8,-.8),(.8,-.8),(.8,.8),(-.8,.8)],lambda u,v,r: middle+along*u+Z*v+out*(r+.92),.15,'leatherdeep!')
    g.skin('Buckle',s,{'Hips':1.},line=.4)


def build():
    g = Gear('ronin_yoroi',rim='#d2683f',paint=PAINT)
    g.undress(scarf=('faded','fadedmid','fadedshade','fadeddeep'),boots='boot')
    vest(g)
    plate(g)
    rope(g)
    shoulder(g)
    torn(g)
    bracer(g)
    tails(g)
    dress(g)
    return g
