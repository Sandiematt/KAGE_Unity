"""Kagetsu and Shizuka in Kage's hand and at his hip (kage_kagetsu.py, kage_shizuka.py). Needs Blender.

Both are drawn after the game's own drawing of them (KatanaVisual.cs, the Armory's pictures), the way look.py draws his plain katana: flat
layers in the weapon's own plane, +x from the grip to the point, z up, each a little nearer the camera than the one under it. The fist is drawn
over the grip and the guard over the fist. Lengths are the design's: UNIT is one unit of its canvas, 82 to the end of Kagetsu's blade.
Widths and ornaments are a little larger than there, or they would be lost at the size he is drawn.
"""
import math
import bpy
from mathutils import Vector as V
from costume import X, Y, Z, grow, smooth, srgb
from dynamics import KageCostume
from parts import radial

UNIT = .0449        # socket units (10 mm) in one unit of the design
GUARD = .36         # where the guard stands on the socket's axis
INK = .034          # contour round every part, as wide as the plain katana's


class Pen:
    """Flat layers on the weapon's bone."""
    def __init__(self, socket, emission):
        self.socket, self.emission, self.paints, self.count = socket, emission, {}, 0

    def paint(self, color):
        if color not in self.paints:
            self.paints[color] = self.emission('Blade '+str(len(self.paints)),srgb(color))
        return self.paints[color]

    def fill(self, color, points, depth):
        self.count += 1
        mesh = bpy.data.meshes.new(f'Blade {self.count}')
        mesh.from_pydata([(x,-depth,z) for x,z in points],[],[tuple(range(len(points)))])
        ob = bpy.data.objects.new(mesh.name,mesh)
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = self.socket
        mesh.materials.append(self.paint(color))

    def inked(self, color, points, depth, line=INK):
        """A shape with its contour behind it."""
        n, rim = len(points), grow(points,line)
        # quads and not one outline, which a jagged spine would turn inside out
        self.count += 1
        mesh = bpy.data.meshes.new(f'Blade ink {self.count}')
        mesh.from_pydata([(x,-(depth-.006),z) for x,z in list(points)+list(rim)],[],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)])
        ob = bpy.data.objects.new(mesh.name,mesh)
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = self.socket
        mesh.materials.append(self.paint((5,4,4)))
        self.fill(color,points,depth)

    def stroke(self, color, line, width, depth):
        """A band along (x, z) points, width all through or at each of them."""
        widths = width if isinstance(width,(list,tuple)) else [width]*len(line)
        up, down = [], []
        for i,(p,w) in enumerate(zip(line,widths)):
            a, b = line[max(0,i-1)], line[min(len(line)-1,i+1)]
            dx, dz = b[0]-a[0], b[1]-a[1]
            d = math.hypot(dx,dz) or 1
            up.append((p[0]-dz/d*w/2,p[1]+dx/d*w/2))
            down.append((p[0]+dz/d*w/2,p[1]-dx/d*w/2))
        self.fill(color,up+down[::-1],depth)

    def oval(self, color, x, z, rx, rz, depth, line=0, n=24):
        points = [(x+rx*math.cos(math.tau*i/n),z+rz*math.sin(math.tau*i/n)) for i in range(n)]
        self.inked(color,points,depth,line) if line else self.fill(color,points,depth)

    def grip(self, cloth, light, stone, x0=-1.46, x1=.34):
        """The wrapped grip, with the plain katana's length and curve, and the diamonds the wrapping leaves open."""
        z = lambda x: .032*(min(0,x-.36))**2
        run = lambda r,a,b: [(x,z(x)-r) for x in [a+(b-a)*i/10 for i in range(11)]]+[(x,z(x)+r) for x in [b-(b-a)*i/10 for i in range(11)]]
        self.inked(cloth,run(.108,x0,x1),.026,.04)
        self.fill(light,[(x,z(x)+h) for x,h in ((x0+.1,.046),(x1-.1,.046),(x1-.1,.078),(x0+.1,.078))],.030)
        for i in range(6):
            x = x0+.2+(x1-x0-.34)*i/5
            self.fill(stone,[(x-.085,z(x)),(x,z(x)+.066),(x+.085,z(x)),(x,z(x)-.066)],.036)
        return z


def units(points):
    """Design units from the guard, y down, to the socket's plane."""
    return [(GUARD+x*UNIT,-y*UNIT) for x,y in points]


class BladeCostume(KageCostume):
    """Kage with a katana of its own drawing: blade(pen) draws it, PAINTS adds to his colours, HILT and SHEATH are its scabbard."""
    PAINTS = {}
    TASSEL = None       # its paint names (cord, shade), hanging from the pommel
    POMMEL = -17.6      # mm from the hand to it
    guard = 5.0         # mm from its axis to the edge of the guard, with the ink (place in render.py)

    def __init__(self, rig, body, emission):
        super().__init__(rig,body,emission)
        for name, color in self.PAINTS.items():
            assert name not in self.paint, (name,'is one of his own paints')
            m = emission('Cloth '+name,srgb(color))
            self.paint[name] = len(self.materials)-1        # the contour stays the last slot
            self.materials.insert(-1,m)

    def draw_weapon(self, socket, emission):
        self.blade(Pen(socket,emission))
        return socket.children

    def step(self, frame, travel, cuffs, draw):
        super().step(frame,travel,cuffs,draw)
        self.hang(frame,travel,draw)

    def hang(self, frame, travel, draw):
        """The two cords on the pommel, each a chain of its own: they swing after the grip and hang when it is still."""
        held = self.held[0]
        out = held.at=='hand'
        names = [f'Blade tassel {k}' for k in (0,1)]
        for name in names:
            for part in (name,name+' ink'):
                if part in self.parts:
                    self.parts[part].hide_render = not out
        aim = held.aim if draw else self.blade_angle(frame)
        way = radial(-math.radians(held.yaw))*math.cos(math.radians(aim))+Z*math.sin(math.radians(aim))
        hand = self.position('RightHand')
        turn = (self.rig.matrix_world@self.bone('RightHand').matrix).to_quaternion()
        shift = X*(getattr(self,'weapon_shift',0) if draw else 0)
        root = hand+turn@V((0,2.15,.65))+way*self.POMMEL+shift
        for k,name in enumerate(names):
            guide = [root+travel-shift]
            for i in range(4):
                guide.append(guide[-1]+(way*-.5*(1-i/3)-Z+Y*(.12-.24*k)).normalized()*1.9)
            wind = math.sin(frame*.27+k)
            path = self.solve(name,guide,V((0,.16+.05*wind,-.4)),.2,.74,floor=1.)
            if not draw or not out:
                continue
            path = smooth([V((0,(p-path[0]+root).y,(p-path[0]+root).z)) for p in path])
            sides, last = [[],[]], len(path)-1
            for i,p in enumerate(path):
                d = path[min(last,i+1)]-path[max(0,i-1)]
                d = d.normalized() if d.length>.05 else -Z
                w = .34+.42*i/last if i<last else .1
                for side,s in zip(sides,(1,-1)):
                    side.append((p.y-d.z*w*s,max(.7,p.z+d.y*w*s)))
            self.band(name,*sides,root.x-1.2-.2*k,self.TASSEL[k],.42)

    def blade_angle(self, frame):
        keys = sorted(dict(zip(self.clip['frames'],self.clip.get('blade') or [0]*len(self.clip['frames']))).items())
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if frame<=b:
                return u+(v-u)*max(0,frame-a)/(b-a)
        return keys[-1][1]


class Kagetsu(BladeCostume):
    """Shadow Moon: a dark back with three teeth swept toward the hilt, a bite out of the edge and a hooked point, crimson along the temper
    line and the edge, a bone-white grip and a gold guard with a crimson crescent."""
    PAINTS = dict(bone=(217,207,184), bonedark=(150,138,112), diamond=(42,38,32), moon=(255,34,56), cord=(216,70,47), cordark=(150,36,28), lacquer=(38,18,22),
                  lacquerlight=(120,34,44))
    TASSEL = ('cord','cordark')
    HILT = [(-13.2,.85,.7,'gold'),(-12.7,1.1,.85,'gold'),(-11.7,1.05,.8,'gold'),(-11.6,.9,.7,'bone'),(-9.9,.9,.7,'diamond'),(-9.2,.9,.7,'bone'),
            (-7.4,.9,.7,'diamond'),(-6.7,.9,.7,'bone'),(-4.9,.9,.7,'diamond'),(-4.2,.9,.7,'bone'),(-2.4,.9,.7,'diamond'),(-1.7,.9,.7,'bone'),
            (-.95,1.0,.75,'gold'),(-.9,2.7,1.6,'goldlight'),(-.5,2.7,1.6,'moon'),(0,2.7,1.6,'gold'),(.3,2.6,1.5,'gold'),(.35,1.25,.95,'gold')]
    SHEATH = [(1.2,1.25,.95,'lacquer'),(3.6,1.24,.94,'cord'),(5.6,1.24,.94,'lacquer'),(16,1.15,.88,'lacquer'),(24,1.1,.84,'lacquer'),
              (29.2,1.06,.8,'gold'),(29.3,1.24,.94,'gold'),(31.6,1.14,.86,'goldlight'),(32.4,.7,.55,'gold')]
    SHEEN = 'lacquerlight'

    def blade(self, pen):
        L, wide = 82, 1.16
        cy = lambda u: -.05*u*u*L
        w = lambda u: (2.5-.6*u)*wide
        at = lambda u, y: (u*L,y)
        spine = [at(.02,cy(0)-w(0))]
        for u, h, b in ((.17,3.2,.075),(.35,2.7,.07),(.52,2.1,.06)):
            h *= 1.35
            spine += [at(u-b,cy(u-b)-w(u-b)),at(u-b*.85,cy(u)-w(u)-h),at(u,cy(u)-w(u))]
        spine += [at(.68,cy(.68)-w(.68)),at(.82,cy(.82)-w(.82)),at(.95,cy(.95)-w(.95)*.7)]
        tip = at(1,cy(1)+.2)
        edge = [at(u,cy(u)+w(u)) for u in (.02,.3,.6,.78)]
        edge += [at(.82,cy(.82)+w(.82)*.2),at(.86,cy(.86)-w(.86)*.15),at(.9,cy(.9)+w(.9)*.2),at(.93,cy(.93)+w(.93)*1.9),at(.955,cy(.955)+w(.955)*.9)]
        # The bright half with the edge, then the dark back over it: from the spine to just under the middle of the blade.
        pen.inked((206,211,219),units(spine+[tip]+edge[::-1]),0)
        middle = [at(u,cy(u)+.1) for u in (.02,.2,.4,.6,.78)]+[at(.86,cy(.86)-w(.86)*.15),at(.9,cy(.9)+w(.9)*.2),at(.93,cy(.93)+w(.93)*1.2)]
        pen.fill((43,45,51),units(spine+[tip]+middle[::-1]),.012)
        pen.stroke((92,96,106),units([at(u,cy(u)-w(u)*.62) for u in (.2,.36,.54,.7,.82,.93)]),.022,.016)
        wave = [at(u,cy(u)+w(u)*(.16+.26*math.sin(i*1.7))) for i,u in ((i,.05+.73*i/24) for i in range(25))]
        pen.stroke((226,34,54),units(wave),.05,.020)
        pen.stroke((255,34,56),units([at(.05+.73*i/12,cy(.05+.73*i/12)+w(.05+.73*i/12)*.86) for i in range(13)]),.052,.024)
        pen.stroke((255,206,210),units([at(.07+.7*i/12,cy(.07+.7*i/12)+w(.07+.7*i/12)*.98) for i in range(13)]),.022,.028)
        pen.stroke((255,34,56),units([at(.9,cy(.9)+w(.9)*.3),at(.93,cy(.93)+w(.93)*1.6),at(1,cy(1)+.2)]),[.05,.05,.02],.024)
        z = pen.grip((217,207,184),(240,233,216),(42,38,32))
        end = -1.6
        pen.oval((201,164,92),end,z(end),.17,.17,.042,.036)
        pen.oval((255,34,56),end,z(end),.075,.075,.048)
        # The guard at a slant, over the fist: gold, its near half a crimson crescent moon.
        pen.oval((242,220,164),GUARD,0,.17,.40,.21,.036,28)
        pen.oval((201,164,92),GUARD+.012,0,.125,.345,.216,0,28)
        half = [(-90+180*i/12) for i in range(13)]
        crescent = [(GUARD+.02+.105*math.cos(math.radians(a)),.285*math.sin(math.radians(a))) for a in half]
        crescent += [(GUARD+.02+.028*math.cos(math.radians(a)),.285*math.sin(math.radians(a))) for a in half[::-1]]
        pen.fill((255,34,56),crescent,.222)
        pen.inked((201,164,92),[(.43,-.125),(.62,-.125),(.62,.125),(.43,.125)],.245,.03)
        pen.fill((245,205,112),[(.43,.02),(.62,.02),(.62,.07),(.43,.07)],.25)
        x, y = units([(.105*L,cy(.105))])[0]
        pen.oval((255,34,56),x,y,.07,.07,.030)


class Shizuka(BladeCostume):
    """Silence: a needle of pale steel with a line of violet light down its ridge, a winged guard with a violet stone, a dark wrapped grip set
    with gold and a crescent ring for a pommel."""
    PAINTS = dict(plum=(47,39,56), plumlight=(74,60,92), violet=(164,107,255), violetlight=(234,220,255), cord=(156,120,216), cordark=(104,74,164),
                  lacquer=(28,22,38), lacquerlight=(92,74,124))
    TASSEL = ('cord','cordark')
    POMMEL = -19
    HILT = [(-11.8,.8,.65,'plum'),(-10.2,.86,.68,'gold'),(-9.6,.86,.68,'plum'),(-7.8,.86,.68,'gold'),(-7.2,.86,.68,'plum'),(-5.4,.86,.68,'gold'),
            (-4.8,.86,.68,'plum'),(-3,.86,.68,'gold'),(-2.4,.86,.68,'plum'),(-.6,.95,.7,'gold'),(.35,1.25,.95,'gold')]
    SHEATH = [(1.2,1.2,.9,'gold'),(2.6,1.2,.9,'lacquer'),(4.8,1.2,.9,'cord'),(6.8,1.18,.88,'lacquer'),(16,1.08,.82,'lacquer'),(25,1.0,.76,'lacquer'),
              (30,.96,.72,'gold'),(30.1,1.08,.82,'gold'),(32,.95,.7,'goldlight'),(33.4,.4,.3,'gold')]
    SHEEN = 'lacquerlight'
    WINGS = [(2.4,0),(.6,-2.2),(2.6,-5.4),(.8,-4.6),(-.6,-8.2),(-1.6,-4.2),(-2.6,-2.4),(-2.6,2.4),(-1.6,4.2),(-.6,8.2),(.8,4.6),(2.6,5.4),(.6,2.2)]

    def blade(self, pen):
        L, wide = 88, 1.4
        w = lambda u: (1.75+(.35-1.75)*u**1.4)*wide
        us = [.03,.1,.13]+[.13+.82*i/8 for i in range(1,9)]
        side = [(u*L,w(u)+(.5 if u==.1 else 0)) for u in us]
        whole = [(x,-y) for x,y in side]+[(L,0)]+side[::-1]
        pen.inked((228,230,236),units(whole),0)
        pen.fill((146,150,166),units([(x,-y) for x,y in side]+[(L,0),(us[0]*L,0)]),.012)
        ridge = [(L*(.15+.82*i/10),0) for i in range(11)]
        pen.stroke((164,107,255),units(ridge),[.075]*8+[.06,.045,.02],.020)
        pen.stroke((234,220,255),units(ridge),[.028]*8+[.022,.016,.008],.024)
        x, y = units([(.1*L,0)])[0]
        pen.oval((47,39,56),x,y,.03,.03,.026)
        z = pen.grip((47,39,56),(74,60,92),(201,164,92))
        # The pommel: a gold ring open to one side, thin there and thick across from it.
        end, turn = -1.72, [math.tau*i/24 for i in range(25)]
        ring = [(end+.19*math.cos(a),z(end)+.19*math.sin(a)) for a in turn]
        hole = [(end-.045+.115*math.cos(a),z(end)-.02+.115*math.sin(a)) for a in turn]
        for i in range(24):
            pen.fill((201,164,92),[ring[i],ring[i+1],hole[i+1],hole[i]],.042)
        rim, inner = grow(ring[:24],.036), grow(hole[:24],-.026)
        for i in range(24):
            j = (i+1)%24
            pen.fill((5,4,4),[ring[i],ring[j],rim[j],rim[i]],.038)
            pen.fill((5,4,4),[hole[i],hole[j],inner[j],inner[i]],.038)
        wings = [(GUARD+x*.0545,-y*.0545) for x,y in self.WINGS]
        pen.inked((242,220,164),wings,.21,.036)
        pen.fill((201,164,92),[(GUARD+x*.040,-y*.043) for x,y in self.WINGS],.216)
        pen.oval((90,52,160),GUARD,0,.082,.092,.220)
        pen.oval((164,107,255),GUARD,0,.062,.072,.224)
        pen.oval((234,220,255),GUARD+.012,.02,.022,.026,.228)

    def hilt_extras(self, place, x):
        """On the sheathed sword: the wings across the mouth of the scabbard, their stone, and the ring at the end of the grip."""
        def shape(name, points, depth, paint, line=0):
            flat = [(p.y,p.z) for p in points]
            self.cut_cloth(name,flat,x-depth,paint,line) if line else self.flat(name,'Hips',flat,x-depth,paint)
        shape('Hip wings',[place(-.3+a*.5,b*.5) for a,b in self.WINGS],1.2,'goldlight',.36)
        shape('Hip wings inner',[place(-.3+a*.36,b*.38) for a,b in self.WINGS],1.35,'gold')
        shape('Hip stone',[place(-.3+.8*math.cos(math.tau*i/12),.85*math.sin(math.tau*i/12)) for i in range(12)],1.5,'violet')
        shape('Hip ring',[place(-13.2+1.75*math.cos(math.tau*i/16),1.75*math.sin(math.tau*i/16)) for i in range(16)],1.0,'gold',.36)
        shape('Hip ring hole',[place(-13.6+1.0*math.cos(math.tau*i/14),-.1+1.0*math.sin(math.tau*i/14)) for i in range(14)],1.15,'seam')
