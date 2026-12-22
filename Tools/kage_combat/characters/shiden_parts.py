"""Shiden's models and costume: a ridged kabuto with a lightning crest, an iron half mask, a laced black do, square sode,
a sleeveless campaign haori that trails behind him in two tails, and a cross-bladed spear longer than he is tall.
Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

The clip fields slide and hands are Kuroe's (kuroe_parts.py): the spear runs through his hands as her staff does.
"""
from math import atan2, cos, hypot, pi, radians, sin, tau
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes
from characters.kuroe_parts import ANGLES, HEAD, KuroeCostume, keyed, leaf, skin

BUTT, NECK, TIP = -40., 49., 70.        # the spear from his right hand: spike, collar, point
COLUMNS, CORDS = 27, 7                  # of the haori: columns of cloth, and those that are simulated
YOKE, FALLS, LINKS = 8, 15, 9           # its rows on the body, its rows below the belt, and links of a simulated column
# How long the haori hangs below the belt, from the vent behind (0) to its front edges (1).
HEM = [(0,26), (.07,33), (.3,48), (.5,46), (.8,35), (1,24)]
BOLT = [(-.6,0), (-1.5,3.4), (.2,3.1), (-.9,6.6), (.8,6.0), (.5,10.6), (2.4,4.4), (1.0,4.8), (2.2,1.5), (.9,1.7), (1.1,0)]


def lames(solid, at, rows, ties, hem='lit', wrap=False):
    """Broad lacquered lames, each with one bright lip, tied by a few narrow cords. at(u, v, relief) as in parts.py."""
    n = max(8,ties*3)
    for i in range(rows):
        def point(u, v, r):
            return at(u,(i+v)/rows,r)
        section = [(0,-.1),(.05,.12),(.8,.3),(.84,.62),(1,.62),(1.02,-.5),(0,-.6)]
        lip = hem if i==rows-1 else 'lit'
        solid.loft([[point(k/n,v,r) for v,r in section] for k in range(n+int(not wrap))],lambda k,j: ('lacquer','lacquer',lip,lip,'dark','dark','dark')[j],wrap)
        for k in range(ties):
            u = (k+.5)/ties
            solid.loft([[point(u+s*.1/ties,v,r) for s,r in ((-1,.05),(-1,.62),(1,.62),(1,.05))] for v in (.1,.78)],lambda i,j: 'wine')


def slab(solid, outline, origin, u, v, thick, paint, edge=None):
    """A flat shape with thickness, from points (along u, along v)."""
    n = u.cross(v).normalized()
    front = [origin+u*a+v*b+n*thick for a,b in outline]
    back = [origin+u*a+v*b-n*thick for a,b in outline]
    solid.loft([front,back],lambda i,j: edge or paint)
    solid.colors[-2:] = [paint,paint]


# ---- head --------------------------------------------------------------------------------------------------------
def face():
    """His own dark face over an iron half mask, with the eyes narrowed under the visor."""
    model = Solid()
    levels = [-.5,-.1,.7,1.7,2.2,2.75,3.35,3.9,4.4,5.6,6.6,7.8,9.2,11.2,13.4]
    model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face')
    # The hoate: cheek to cheek, over the nose, down to a jutting chin.
    rows = [(4.5,.12),(4.45,.62),(3.9,.66),(3.0,.62),(1.9,.72),(1.0,.95),(.1,1.35),(-.9,1.2),(-1.0,.3)]
    ring = [-1.62+3.24*i/18 for i in range(19)]
    def spot(a, z, lift):
        # It dips under the eyes and rises to the ears.
        return skin(a,max(-.5,z+(.95*min(1,abs(a)/1.62)**1.5 if z>2 else 0)),lift)+Z*(min(0,z+.5)*HEAD)
    model.loft([[spot(a,z,lift) for a in ring]+[spot(a,z,-.3) for a in ring[::-1]] for z,lift in rows],
               lambda i,j: 'dark' if j>=18 else 'ironlit' if i in (0,1) else 'irondark' if i==4 else 'iron')
    for side in (-1,1):
        for z in (1.25,2.55):
            model.cord([spot(side*a,z+dz,.95) for a,dz in ((.42,0),(.75,.25),(1.1,.75),(1.35,1.2))],[.1,.3,.28,.08],'crimson',n=6)
    eyes = Solid()
    for side in (-1,1):
        for paint, lift, outline in (
                ('crimson',.34,[(.1,5.45),(.36,6.75),(.76,7.5),(1.42,8.05),(1.26,6.1),(.9,4.95),(.52,4.6),(.26,4.8)]),
                ('white',.62,[(.2,5.45),(.42,6.3),(.78,6.95),(1.24,7.4),(1.1,6.2),(.84,5.4),(.5,5.05)])):
            start = len(eyes.vertices)
            middle = [sum(v)/len(outline) for v in zip(*outline)]
            eyes.vertices += [skin(a*side,z,lift) for a,z in outline+[middle]]
            for i in range(len(outline)):
                eyes.faces.append((start+i,start+(i+1)%len(outline),start+len(outline)))
                eyes.colors.append(paint)
    return model, eyes


def helm():
    """A low bowl of riveted ridges, a short visor, three flared lames round the neck and a bolt turned back at each temple."""
    model, count = Solid(), 48
    def bowl(a, t, out=0.):
        # t runs from the rim to the crown. The bowl sits a little back on his head.
        w, front, back, z = keyed([(0,7.7,9.0,8.6,8.7),(.12,7.95,9.2,8.9,9.6),(.4,7.6,8.6,8.7,12.6),(.7,5.8,6.4,6.9,15.4),(.9,3.2,3.5,4.0,16.9),(1,1.3,1.4,1.7,17.3)],t)
        return V(((w+out)*sin(a),-((front if cos(a)>0 else back)+out)*cos(a)-.5,z))*HEAD
    steps = [0,.05,.12,.25,.4,.55,.7,.82,.92,1]
    model.loft([[bowl(tau*j/count,t,.34 if j%6==0 and .1<t<.95 else 0) for j in range(count)] for t in steps],
               lambda i,j: 'ironlit' if i==0 else 'dark' if i==1 else 'lit' if j%6==0 and i<8 else 'dark' if j%6==5 and i<8 else 'lacquer')
    # Star rivets between the ridges, and the ring at the crown.
    for j in range(8):
        for t in (.3,.52):
            p = bowl(tau*(j+.5)/8,t)
            out = (p-V((0,-.5,9.5))*HEAD).normalized()
            u = out.orthogonal().normalized()
            model.profile(p,u,out.cross(u),[(-.2,.42,.42),(.35,.36,.36),(.6,.1,.1)],['silver','silver'],n=8)
    model.profile(V((0,.2,17.1))*HEAD,X,Y,[(0,1.7,1.7),(.5,1.7,1.7),(.7,1.1,1.1),(1.3,1.0,1.0),(1.5,.4,.4)],['silver','silverdark','silver','silver'],n=14)
    # The visor comes down over his brow.
    brim = []
    for j in range(21):
        a = (j/10-1)*1.2
        brim.append([V((r*sin(a)*.94,-r*cos(a)-.6,z+.8*(1-cos(a))))*HEAD for r,z in ((8.6,10.6),(10.6,10.5),(12.2,9.9),(12.2,9.5),(8.6,9.8))])
    model.loft(brim,lambda i,j: ('lit','lacquer','crimson','dark','dark')[j])
    def guard(u, v, r):
        a = 1.5+(tau-3.0)*u
        return (radial(a)*(8.3+4.7*v**1.25+r)+Y*(.2+1.6*v)+Z*(9.6-8.4*v-.9*cos(a)))*HEAD
    lames(model,guard,3,9)
    for side in (-1,1):
        root = V((side*9.4,-.2,9.2))*HEAD
        along, up = V((side*.42,.55,-.2)).normalized(), V((side*.3,-.1,1)).normalized()
        up = (up-along*up.dot(along)).normalized()
        slab(model,[(-1.3,-2.0),(-1.8,.5),(-1.2,2.1),(1.5,1.9),(1.9,.2),(1.3,-1.9)],root,along,up,.42,'lacquer','lit')
        slab(model,[(a*.5-.3,b*.34-1.8) for a,b in BOLT],root+along.cross(up)*(.55 if along.cross(up).x*side>0 else -.55),along,up,.12,'silver')
    return model


def bolts():
    """The maedate: two bolts of lightning from one silver socket, the near one tall and the far one leaning ahead of it."""
    model = Solid()
    root = V((0,-9.9,10.9))*HEAD
    model.profile(root,X,Z,[(-.9,1.9,1.9),(.3,1.9,1.9),(.75,1.35,1.35)],['silverdark','silver'],n=16)
    for side,size,lean,wide in ((-1,1.46,.34,1.25),(1,1.12,-.36,1.15)):
        # Each stands nearly in his own plane, so it reads from the side. It opens outward a little.
        up = V((side*.30,lean,1)).normalized()
        across = V((side*.22,1,0))
        across = (across-up*across.dot(up)).normalized()
        base = root+V((side*.9,-.1,.4))
        slab(model,[(a*size*wide,b*size) for a,b in BOLT],base,across,up,.42,'silver','silverdark')
        near = across.cross(up)
        near = near if near.x*side>0 else -near
        slab(model,[(a*size*wide*.52+.18,b*size*.8+.7) for a,b in BOLT],base+near*.5,across,up,.14,'crimson')
    return model


# ---- the spear ---------------------------------------------------------------------------------------------------
def spear():
    """A jumonji yari: a long three-edged point and two short horns. +X from his right hand to the point."""
    w = Solid()
    r = .98
    stations, tones = [(BUTT+6,r,r)], []
    for x in (-25.5,-17.5,18.5,32.5):
        # Violet silk bound between two silver rings.
        stations += [(x-1.5,r,r),(x-1.45,1.24,1.24),(x-1,1.24,1.24),(x-.95,1.12,1.12),(x+.95,1.12,1.12),(x+1,1.24,1.24),(x+1.45,1.24,1.24),(x+1.5,r,r)]
        tones += ['shaft','silver','silver','crimson','crimson','crimson','silver','silver']
    stations.append((NECK-4,r,r))
    tones.append('shaft')
    w.profile(V(),Y,Z,stations,lambda i,j: 'shaftlit' if tones[i]=='shaft' and j in (2,3) else tones[i],n=12)
    # The butt spike.
    w.profile(V(),Y,Z,[(BUTT,.12,.12),(BUTT+3.4,.95,.95),(BUTT+3.8,1.5,1.5),(BUTT+4.8,1.5,1.5),(BUTT+5,1.2,1.2),(BUTT+6.4,1.2,1.2)],
              ['silver','silver','silverdark','silver','silverdark'],n=10)
    # A bound collar under the head.
    w.profile(V(),Y,Z,[(NECK-6,1.05,1.05),(NECK-5.8,1.5,1.5),(NECK-4.6,1.5,1.5),(NECK-4.4,1.3,1.3),(NECK-1.4,1.3,1.3),(NECK-1.2,1.7,1.7),(NECK+.2,1.7,1.7),(NECK+.4,1.1,1.1)],
              ['silverdark','silver','silverdark','shaft','silver','silver','silverdark'],n=12)
    def blade(path, widths, thick):
        """Diamond section with a lit ridge."""
        rings = []
        for i,(x,z) in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            n = hypot(b[0]-a[0],b[1]-a[1])
            px, pz = -(b[1]-a[1])/n, (b[0]-a[0])/n
            t = thick*min(1,widths[i]/1.2)
            rings.append([V((x+px*s*widths[i],h*t,z+pz*s*widths[i])) for s,h in ((-1,0),(-.42,-.8),(0,-1),(.42,-.8),(1,0),(.42,.8),(0,1),(-.42,.8))])
        w.loft(rings,lambda i,j: ('edge','steel','steellit','edge','edge','steellit','steel','edge')[j])
    blade([(NECK-.4,0),(NECK+2,0),(NECK+5,0),(NECK+13,0),(NECK+18,0),(TIP,0)],[1.0,1.15,1.75,1.55,1.15,.03],.85)
    for side in (-1,1):
        blade([(NECK+2.6,side*.6),(NECK+2.9,side*2.6),(NECK+3.9,side*4.6),(NECK+6.2,side*6.3),(NECK+9.0,side*6.9)],[1.25,1.25,1.1,.75,.03],.7)
    return w


# ---- the costume ---------------------------------------------------------------------------------------------------
class ShidenCostume(KuroeCostume):
    legs = 1.24         # long thighs, as Kage's are drawn (render.py)
    creased = ('Do','Kusazuri','Obi','Nodowa','Right sode','Left sode','Right suneate','Left suneate','Right kote','Left kote')

    def __init__(self, rig, body, emission, who):
        ArmorCostume.__init__(self,rig,body,emission,who)
        # The broad sides of cloth lie on the edge between light and shade. Let the light have them, or they blotch.
        for name in ('haori','haoridark','lining','lapel','cloth','kosode','crimson'):
            tree = self.materials[self.paint[name]].node_tree
            next(n for n in tree.nodes if n.type=='VALTORGB').color_ramp.elements[1].position = .27
        mesh = self.parts['Mask'].data
        mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))

    def articulated(self, name, parent, solid, line=.6):
        new = name not in self.parts
        ob = ArmorCostume.articulated(self,name,parent,solid,line)
        if new and not name.startswith(self.creased):
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
        return ob

    def measure(self):
        """Lying down, the helmet and its crest rest on the deck too."""
        sole, body, calves = super().measure()
        if (self.frame('Spine2')@Z).z<.6:
            parts = [self.parts[n] for n in ('helmet','crest','Mask')]
            body = min(body,min((ob.matrix_world@v.co).z for ob in parts for v in ob.data.vertices)-.6*self.ink/1000)
        return sole, body, calves

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = sin(frame*.21)+.4*sin(frame*.49)
        self.stack = self.sections()
        self.haori(frame,travel,wind,speed,spin,draw)
        if not draw:
            return
        legs = {side:self.trousers_volume(side) for side in SIDES}
        for leg in legs.values():
            leg.colors = ['clothdark' if c=='dark' else c for c in leg.colors]
        self.trunk_and_belt()
        self.kusazuri(legs)
        for side in SIDES:
            self.leg(side,legs[side])
        self.staff_and_arms(frame)
        self.tassel(frame,wind)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.8*near,6.1)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back: a deep chest over a narrow belt.
        return [(a+hips@V((0,0,-1.5)),hips,7.6,6.4,6.4), (a.lerp(b,.75),low,6.9,5.8,5.8), (c,mid,7.8,6.9,6.3),
                (d,high,8.8,7.9,6.9), (d.lerp(neck,.5),high,8.6,7.2,6.7), (d.lerp(neck,.84),high,6.2,4.9,5.6),
                (neck+high@V((0,0,.6)),high,3.4,3.1,3.4)]

    def at(self, k, deg, lift=0):
        return self.round_trunk(self.stack,k,radians(deg),lift)

    def trunk_and_belt(self):
        body, n = Solid(), 28
        body.loft([[self.at(k/2,360*j/n) for j in range(n)] for k in range(13)],lambda i,j: 'kosode')
        self.articulated('Kosode','Spine1',body)
        shell = Solid()
        lames(shell,lambda u,v,r: self.at(4.35-3.05*v,360*u,r*.8+.5),4,10,'lit',True)
        # A silver bolt on the breast.
        up = (self.at(3.9,-24,1.2)-self.at(2.6,-24,1.2)).normalized()
        out = (self.at(3.1,-24,2)-self.at(3.1,-24)).normalized()
        slab(shell,[(a*.62,b*.6) for a,b in BOLT],self.at(2.45,-24,1.9),up.cross(out).normalized(),up,.22,'silver')
        self.articulated('Do','Spine1',shell)
        # The throat plate hangs from the mask.
        q, neck, head = self.frame('Spine2'), self.position('Neck'), self.position('Head')
        throat = Solid()
        throat.cord([neck-q@Z*2,neck.lerp(head,.5),head+self.frame('Head')@Z*2.2],[3.2,2.9,2.9],'kosode',n=14)
        throat.profile(neck,q@X,q@Y,[(-3.4,6.9,7.6,.3),(-3.1,7.2,7.9,.3),(-1.4,6.2,6.9,.2),(-1.2,6.0,6.6,.2),(-1.1,6.0,6.5,.2),(.6,4.7,5.1,.2),(.8,4.3,4.7,.2)],
                       ['lit','lacquer','crimson','lit','lacquer','lit'],n=22)
        self.articulated('Nodowa','Neck',throat)
        obi = Solid()
        rows = [(.42,.5),(.46,1.25),(.74,1.4),(.77,1.95),(1.0,1.95),(1.03,1.4),(1.3,1.25),(1.34,.5)]
        obi.loft([[self.at(k,360*j/28,lift) for j in range(28)] for k,lift in rows],lambda i,j: ('lapeldark','lapel','lapeldark','crimson','lapeldark','lapel','lapeldark')[i])
        # The cord is tied through a round silver boss.
        spot, out = self.at(.88,-10,2.1), (self.at(.88,-10,2)-self.at(.88,-10)).normalized()
        up = (self.at(1.3,-10)-self.at(.42,-10)).normalized()
        side = up.cross(out).normalized()
        obi.profile(spot,side,side.cross(out)*-1,[(-.6,1.75,1.75),(.35,1.75,1.75),(.7,1.2,1.2)],['silverdark','silver'],n=14)
        for way in (-1,1):
            obi.cord([spot-out*.1,spot+side*way*1.4-up*2.4,spot+side*way*1.9-up*5.2+out*.3],[.5,.62,.75],'crimson',n=8)
        self.articulated('Obi','Hips',obi)

    def kusazuri(self, legs):
        """Five hanging panels of plate. Each swings out over the thigh under it."""
        hip, q = self.position('Hips'), self.frame('Hips')
        inv = q.inverted()
        high, size, half = 8.3, 13.2, .56
        most = .95 if (q@Z).z>.35 else .4         # on a man who lies down the plates lie down too
        spots = [inv@(p-hip) for leg in legs.values() for p in leg.vertices]
        skirt = Solid()
        for number in range(5):
            middle = -.12+(number-2)*1.16
            swing = .2
            for p in spots:
                radius = hypot(p.x,p.y)
                reach, drop = radius-high, -p.z-1.0
                if reach<-.4 or drop>size+1 or drop<4:
                    continue
                turn = (V((p.x,p.y,0)).normalized()).dot(radial(middle)) if radius>.1 else 0
                if turn<cos(half*.8):
                    continue
                swing = max(swing,min(most,atan2(reach+.7,drop+1)))
            def panel(u, v, r):
                a = middle+(u-.5)*2*half*(1+.1*v)
                return hip+q@(radial(a)*(high+r+size*v*sin(swing))-Z*(1.0+size*v*cos(swing)))
            lames(skirt,panel,3,3,'crimson')
        # Plates that reach the deck rest on it.
        skirt.vertices = [p if p.z>.7 else V((p.x,p.y,.7+.02*p.z)) for p in skirt.vertices]
        self.articulated('Kusazuri','Hips',skirt)

    # ---- haori ----
    def haori(self, frame, travel, wind, speed, spin, draw):
        """Black-violet silk without sleeves. It is cut away from the breast and parts behind in two long tails."""
        q, hip = self.frame('Hips'), self.position('Hips')
        up = q@Z
        down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
        down = down.normalized() if down.length>.2 else -up
        back = q@Y
        # The wind keeps the tails behind him, even while he turns.
        level = V((back.x*.3,max(.35,back.y),0)).normalized() if up.z>.35 else V()
        edge = lambda k: keyed([(.9,112),(2.4,121),(4,131),(5.4,142)],k)[0]
        turn = lambda s,k: 180+s*edge(k)
        thighs = [(self.position(s+a)+travel,self.position(s+b)+travel,r) for s in SIDES for a,b,r in (('UpLeg','Leg',7.6),('Leg','Foot',6.0))]
        # On a body that lies down the cloth falls to the deck under him.
        lying = 1-min(1,max(0,(up.z-.05)/.4))
        chains = []
        for c in range(CORDS):
            s = 2*c/(CORDS-1)-1
            root = self.at(.95,turn(s,.95),2.7)
            out = root-hip-down*(root-hip).dot(down)
            out = out.normalized() if out.length>.1 else back
            long = keyed(HEM,abs(s))[0]
            guide, way = [root+travel], down
            for i in range(LINKS):
                t = (i+1)/LINKS
                wave = sin(frame*.25-4.6*t+c*.7)
                aim = down+out*((.42*(1-t)+.1)*(1-lying))+(back*.5-Z*1.3)*lying+level*(.34+.85*t+.6*speed*t+.16*wave*t)+Z*(.34*speed*t+.2*spin*t)
                way = way.lerp(aim.normalized(),.7).normalized()
                guide.append(guide[-1]+way*(long/LINKS))
            force = V((0,.05+.07*wind+.2*speed,-.05+.03*sin(frame*.3+c)))
            chains.append(self.solve(f'Haori {c}',guide,force,.26,.72,thighs,.8))
        if not draw:
            return
        sheet = []
        for i in range(COLUMNS):
            s = 2*i/(COLUMNS-1)-1
            run = []
            for j in range(YOKE):
                k = 5.55-(5.55-.95)*j/YOKE
                run.append(self.at(k,turn(s,k),keyed([(.95,2.7),(2.5,2.3),(4.2,2.0),(5.55,1.3)],k)[0]))
            at = i*(CORDS-1)/(COLUMNS-1)
            c = min(CORDS-2,int(at))
            t = at-c
            around = [chains[max(0,min(CORDS-1,c+d))] for d in (-1,0,1,2)]
            weights = (-.5*t+t*t-.5*t**3, 1-2.5*t*t+1.5*t**3, .5*t+2*t*t-1.5*t**3, -.5*t*t+.5*t**3)
            path = [sum((chain[m]*w for chain,w in zip(around,weights)),V())-travel for m in range(LINKS+1)]
            # Its own length, so the hem keeps its cut between two simulated columns.
            run_long = keyed(HEM,abs(s))[0]
            whole = sum((b-a).length for a,b in zip(path,path[1:]))
            path = smooth(path)
            part = min(1.15,run_long/max(1,whole))
            for j in range(FALLS+1):
                u = j/FALLS*part*(len(path)-1)
                k = min(len(path)-2,int(u))
                run.append(path[k].lerp(path[k+1],u-k))
            sheet.append(run)
        rows = YOKE+FALLS+1
        for _ in range(2):
            sheet = [sheet[0]]+[[(a+b*2+c)*.25 if j<rows-3 else b for j,(a,b,c) in enumerate(zip(*three))] for three in zip(sheet,sheet[1:],sheet[2:])]+[sheet[-1]]
        # The trim along both front edges stays narrow where the cloth is pulled wide.
        for a,b in ((0,1),(-1,-2)):
            sheet[b] = [p.lerp(q,.42) for p,q in zip(sheet[a],sheet[b])]
        normals, sign = [], 0
        for i in range(COLUMNS):
            a, b = sheet[max(0,i-1)], sheet[min(COLUMNS-1,i+1)]
            line = []
            for j in range(rows):
                m = min(j,rows-4)
                normal = (b[m]-a[m]).cross(sheet[i][m+1]-sheet[i][max(0,m-1)])
                line.append(normal.normalized() if normal.length>.01 else back)
            normals.append(line)
            sign += line[YOKE].dot(sheet[i][YOKE]-hip)
        if sign<0:
            normals = [[-n for n in line] for line in normals]
        for _ in range(2):
            normals = [[(normals[max(0,i-1)][j]+n*2+normals[min(COLUMNS-1,i+1)][j]).normalized() for j,n in enumerate(line)] for i,line in enumerate(normals)]
        fold = [.62*sin(i*1.55+.6) for i in range(COLUMNS)]
        face = [[p+n*(fold[i]*min(1,max(0,j-YOKE+3)/9)) for j,(p,n) in enumerate(zip(sheet[i],normals[i]))] for i in range(COLUMNS)]
        inner = [[p-n*.5 for p,n in zip(face[i],normals[i])] for i in range(COLUMNS)]
        lie = lambda p,low: p if p.z>low else V((p.x,p.y,low+.02*p.z))
        rings = [[lie(p,1.3) for p in face[i]]+[lie(p,.8) for p in inner[i][::-1]] for i in range(COLUMNS)]

        def tone(i, j):
            border = i in (0,COLUMNS-2)
            if j>=rows-1:
                return 'crimson' if j in (rows-1,rows) else 'lining'
            if border or j==rows-2:
                return 'crimson'
            if i in (1,COLUMNS-3) or j==rows-3:
                return 'lapel'
            return 'haoridark' if fold[i]+fold[i+1]<-.7 and j>YOKE-2 else 'haori'
        cloth = Solid()
        cloth.loft(rings,tone)
        # The ends close with a strip and not with one big face, which would show as specks at the hem.
        del cloth.faces[-2:], cloth.colors[-2:]
        for start in (0,(COLUMNS-1)*2*rows):
            for j in range(rows-1):
                quad = (start+j,start+j+1,start+2*rows-2-j,start+2*rows-1-j)
                cloth.faces.append(quad if start else quad[::-1])
                cloth.colors.append('crimson')
        self.articulated('Haori','Spine1',cloth)

    # ---- arms ----
    def sleeve(self, side, shoulder, elbow, hand):
        """A square laced sode, a full silk sleeve and an iron kote."""
        q = self.frame('Spine2')
        sign = -1 if side=='Right' else 1
        out = q@X*sign
        top = shoulder+out*1.5
        cloth, along = Solid(), elbow-top
        bend, fore = along.normalized(), (hand-elbow).normalized()
        path = [top-out*2.4,top,top.lerp(elbow,.4),top.lerp(elbow,.78),elbow-bend*.3+fore*.5,elbow+fore*3.0,elbow+fore*3.9]
        cloth.cord(path,[2.7,3.75,3.95,3.85,3.6,3.2,2.2],lambda i,j: 'clothdark' if i>=5 or j in (9,10) else 'cloth',n=16)
        self.articulated(side+' silk',side+'Arm',cloth)
        kote, long = Solid(), (hand-elbow).length
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        kote.profile(elbow,u,v,[(long*t,w,w) for t,w in ((.16,2.0),(.18,3.0),(.26,3.05),(.28,2.75),(.42,2.6),(.44,2.8),(.52,2.75),(.54,2.45),(.76,2.15),(.78,2.5),(.86,2.45),(.9,1.7))],
                     ['iron','ironlit','crimson','iron','ironlit','iron','ironlit','iron','ironlit','silverdark','iron'],bevel=.6)
        self.articulated(side+' kote',side+'ForeArm',kote)
        # The sode hangs from the shoulder, and a raised arm lifts it.
        down = (bend*.62-q@Z*.5).normalized()
        normal = out*.92+q@-Y*(.34 if side=='Right' else .1)
        normal = (normal-down*normal.dot(down)).normalized()
        axis = down.cross(normal)
        base = top+normal*4.3-down*4.4
        def at(uu, vv, r):
            x = (uu-.5)*2
            return base+down*(12.8*vv)+axis*(x*(5.6+.5*vv))+normal*(r-1.5*x*x+1.2*vv)
        plate = Solid()
        lames(plate,at,3,3,'crimson')
        plate.profile(base-down*.3+normal*-.6,axis,normal,[(-.9,5.6,1.0),(.5,5.8,1.2)],['lit'],bevel=.7)
        if side=='Right':
            way = -axis if axis.y>0 else axis
            slab(plate,[(a*.95,b*.82) for a,b in BOLT],base+down*10.4+normal*1.35,way,-down,.2,'silver')
        self.articulated(side+' sode',side+'Arm',plate)

    # ---- spear ----
    def level(self, held, slide):
        way, slide = super().level(held,slide)
        self.shaft = way, slide
        return way, slide

    def tassel(self, frame, wind):
        """Violet horsehair under the head of the spear. It hangs, and trails behind a moving point."""
        held = self.held[0]
        if held.at!='hand':
            return
        way, slide = self.shaft
        root = self.grip('Right')+way*(slide+NECK-6.6)
        hair = Solid()
        lag = -self.velocity*.5
        across = way.cross(X)
        across = across.normalized() if across.length>.3 else Z
        for i in range(5):
            a = tau*i/5
            out = across*cos(a)+way.cross(across)*sin(a)
            sway = .3*sin(frame*.3+i)+.2*wind
            aim = (-Z*.95-way*.55+Y*(.25+.2*sway)+out*.35).normalized()
            path = [root+way*.6+out*.8,root+out*1.6-way*.8,root+out*1.3+aim*3.4+lag*.4,root+out*.7+aim*(7.2+.8*sin(i*2.1))+lag]
            path = [p if p.z>.7 else V((p.x,p.y,.7)) for p in path]
            leaf(hair,smooth(path),[.6,.95,1.2,1.25,1.1,.7,.05],across,'rose' if i==1 else 'crimson' if i%2==0 else 'wine',.6)
        self.articulated('Tassel','RightHand',hair)

