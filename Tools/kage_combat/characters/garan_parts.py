"""Garan's models and costume: a horned iron brow, a wild mane, a fur mantle, half a cuirass broken off a scarred chest,
a rope for a belt, a torn apron, and a cleaver as long as his legs. Needs Blender. Millimetres, upright: +X his left,
-Y ahead, +Z up.

More clip fields than moves.py has, read here:
  palm     which hands are open: 'none' (the default), 'right', 'left' or 'both'. One value, or one per exposure
  hands    'both' (the left hand takes the haft wherever it can reach it) or 'right'. One value, or one per exposure
  roll     degrees the cleaver is turned about its haft: 180 cuts upward. One value, or one per exposure
  blows    {source time: limb} for a clip whose blows land with different limbs. It sets limb from that time on
"""
from math import cos, exp, pi, radians, sin, sqrt, tau
from mathutils import Quaternion, Vector as V
from costume import X, Y, Z, interp, smooth
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume, axes

SKULL = V((0,-.7,8.6))
ROUND = V((6.9,8.2,7.9))
CREASED = ('Cuirass','Vambrace','Tekko')        # hammered iron has hard edges
BACK_ROLL = 42          # how far the slung cleaver's edge stands off his back


def keyed(table, t):
    return interp(table,min(table[-1][0],max(table[0][0],t)))


def noise(k):
    """A fixed scatter, 0 to 1."""
    return (sin(k*12.9898+4.1)*43758.5453)%1


def leaf(solid, path, widths, across, paint, thick=.42):
    """A tuft of fur or hair: flat, pointed, with a ridge down the middle. across is the way its width runs."""
    rings, n = [], len(path)
    for i,p in enumerate(path):
        along = (path[min(n-1,i+1)]-path[max(0,i-1)]).normalized()
        u = across-along*across.dot(along)
        u = u.normalized() if u.length>.05 else along.orthogonal().normalized()
        v = along.cross(u)
        w = widths[i]
        rings.append([p+u*(a*w)+v*(b*w*thick) for a,b in ((1,0),(.55,.8),(-.55,.8),(-1,0),(-.55,-.8),(.55,-.8))])
    solid.loft(rings,paint if callable(paint) else (lambda i,j: paint))


# ---- head --------------------------------------------------------------------------------------------------------
# height, half width, front, back: a low brow over a jaw as wide as the skull
FACE = [(-2.2,2.4,6.4,-3.4), (-1.6,3.7,7.5,-2.2), (-.6,4.8,8.1,-.2), (.8,5.7,8.1,2.6), (2.4,6.1,7.9,4.8), (3.6,6.2,7.7,5.8),
        (5.0,6.2,7.5,6.4), (6.0,6.2,7.4,6.7), (7.0,6.3,7.7,6.9), (8.2,6.4,8.5,7.0), (9.6,6.4,8.3,7.0), (11.6,6.1,7.6,6.8),
        (13.6,5,6.0,5.8), (15.2,3,3.6,3.8)]
NOSE = [(3.2,0), (3.7,.9), (4.4,1.7), (5.2,1.3), (6.6,.6), (7.6,0)]
ANGLES = [0,.09,.19,.32,.5,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]


def skin(a, z, lift=0):
    """A point of his face, a radians round from the nose."""
    w, front, back = keyed(FACE,z)
    middle, deep = (front-back)/2, (front+back)/2
    nose = keyed(NOSE,z)[0]*exp(-(a/.24)**2)
    return V(((w+lift)*sin(a), -(middle+(deep+lift)*cos(a)+nose), z))


def scalp(a, z, out=1.):
    up = max(-.98,min(.98,(z-SKULL.z)/ROUND.z))
    flat = sqrt(1-up*up)*out
    return SKULL+V((ROUND.x*flat*sin(a), -ROUND.y*flat*cos(a), ROUND.z*up))


def face():
    model = Solid()
    levels = [-2.2,-1.6,-.6,.8,2.4,3.6,4.4,5.2,6,7,8.2,9.6,11.6,13.6,15.2]
    model.loft([[skin(a,z) for a in ANGLES] for z in levels],lambda i,j: 'face')
    # An iron jaw from ear to ear, bolted, with a snarl cut into it and two tusks.
    jaw, rows = [], ((-2.9,.5),(-2.5,1.0),(-.9,1.35),(.9,1.3),(2.5,1.25),(3.5,1.0),(3.5,.2),(-2.3,.0))
    for i in range(25):
        a = (i/12-1)*1.95
        drop = .9*max(0,abs(a)-.9)
        jaw.append([skin(a,min(5.6,z+drop+(.6*exp(-(a/.3)**2) if k in (5,6) else 0)),lift) for k,(z,lift) in enumerate(rows)])
    model.loft(jaw,lambda i,j: ('irondark','iron','iron','ironlit','ironedge','irondark','irondark','irondark')[j])
    for side in (-1,1):
        for a,z,long in ((.42,1.5,4.6),(.86,1.2,3.1)):
            root, out = skin(a*side,z,1.1), V((sin(a*side),-cos(a),0))
            model.cord([root-out*.4,root+out*1.1+Z*long*.25,root+out*1.35+Z*long*.62,root+out*.9+Z*long],[.75,.72,.46,.04],'hornlit',n=8)
        model.profile(skin(1.35*side,2.6,1.2),V((0,1,0)),Z,[(-.3,.8,.8),(.5,.55,.55)],['ironedge'],n=8)
    eyes = Solid()
    for side in (-1,1):
        # Narrow and slanted under the iron brow.
        for paint, lift, outline in (
                ('lash',.05,[(.2,5.5),(.34,6.5),(.72,7.5),(1.3,8.3),(1.2,6.9),(.9,5.6),(.55,5.0),(.34,4.9)]),
                ('white',.26,[(.3,5.45),(.46,6.1),(.76,6.85),(1.13,7.35),(1.02,6.4),(.8,5.7),(.54,5.3)])):
            start = len(eyes.vertices)
            middle = [sum(v)/len(outline) for v in zip(*outline)]
            eyes.vertices += [skin(a*side,z,lift) for a,z in outline+[middle]]
            for i in range(len(outline)):
                eyes.faces.append((start+i,start+(i+1)%len(outline),start+len(outline)))
                eyes.colors.append(paint)
    return model, eyes


HORN = [(5.4,1.6,11.6),(8.2,3.2,12.6),(10.4,6.6,14.0),(11.2,10.2,17.0),(10.4,12.2,21.4),(8.6,11.8,26)]


def brow():
    """The iron band low on his brow, and two horns off it. The far one is broken: lightning took it."""
    band = Solid()
    rings = []
    for j in range(40):
        a = tau*j/40
        front = max(0,cos(a))
        z = 9.3-.9*front+1.2*(1-front)
        rings.append([skin(a,z+h,l) if front>.2 else scalp(a,z+h,1.03+l*.1) for h,l in ((-1.7,.3),(-1.45,1.15),(-.2,1.5),(1.2,1.4),(1.7,1.05),(1.8,.2))])
    band.loft(rings,lambda i,j: ('irondark','ironlit','iron','iron','ironedge','irondark')[j],loop=True)
    # A plate over the bridge of the nose.
    band.loft([[skin(a,z,l) for a,l in ((-w,1.35),(0,2.2),(w,1.35),(0,.3))] for z,w in ((6.4,.04),(7.4,.16),(9.4,.32),(11.4,.14))],
              lambda i,j: 'ironlit' if j<2 else 'iron')
    for side in (-1,1):
        path = smooth([V((side*x,-f,z)) for x,f,z in HORN])
        radii = [2.4,2.5,2.45,2.35,2.15,1.95,1.7,1.4,1.05,.6,.05]
        tones = lambda i,j: 'hornlit' if j in (1,2,3) else 'hornshade' if i%2==0 and i<7 else 'horn'
        if side>0:
            path, radii = path[:5], radii[:5]
            tip, on = path[-1], (path[-1]-path[-2]).normalized()
            band.cord(path,radii,tones,n=12)
            # Splinters where it snapped.
            u = on.orthogonal().normalized()
            for k in range(5):
                out = u*cos(tau*k/5)+on.cross(u)*sin(tau*k/5)
                band.cord([tip+out*1.2-on*.4,tip+out*1.25+on*(.8+1.5*noise(k))],[.8,.04],'hornshade',n=6)
        else:
            band.cord(path,radii,tones,n=12)
        root = V((side*HORN[0][0],-HORN[0][1],HORN[0][2]))
        on = (path[1]-path[0]).normalized()
        u = on.orthogonal().normalized()
        band.profile(root+on*.3,u,on.cross(u),[(-1,2.8,2.8),(.9,2.9,2.9),(1.4,2.6,2.6)],['iron','ironedge'],n=12)
    return band


HAIRLINE = [(0,11.6), (.95,11.0), (1.3,9.6), (1.55,7.2), (1.8,5.2), (2.3,3.0), (pi,1.6)]


def mane():
    """Hair like a storm: a cap of it and blades swept up and back off the brow."""
    hair = Solid()
    rings = []
    for t in (0,.12,.3,.5,.7,.87,1):
        rings.append([])
        for j in range(32):
            a = (tau*j/32+pi)%tau-pi
            z = keyed(HAIRLINE,abs(a))[0]
            rings[-1].append(scalp(a,z+(16.2-z)*t,1.02+.12*sin(pi*min(1,t*1.4+.05))))
    hair.loft(rings,lambda i,j: 'manedark' if j%4==0 else 'mane')
    k = 0
    for ring,(z,out,long,wide,rise) in enumerate(((14.6,1.0,8.5,2.5,.95),(12,1.02,10,2.8,.6),(9,1.02,10.5,2.8,.2),(6,1.0,9.5,2.6,-.2))):
        count = (7,10,10,9)[ring]
        for i in range(count):
            k += 1
            a = pi+(i/(count-1)-.5)*(4.2,3.2,2.5,2.2)[ring]
            root = scalp(a,z,out)
            way = (V((sin(a)*.5,-cos(a)*.7+.45,rise))).normalized()
            size = long*(.8+.4*noise(k))
            bend = Z*(.10 if ring<2 else -.12)*size
            path = [root-way*.8,root+way*size*.3,root+way*size*.65+bend*.5,root+way*size+bend*1.5]
            leaf(hair,path,[wide*.75,wide,wide*.62,.05],way.cross(Z)+Z*.35,'manelit' if noise(k+9)>.72 else 'mane',.45)
    return hair


def boot():
    """A heavy boot under iron, wound with rope."""
    shoe = Solid()
    shoe.profile(V(),X,Y,[(-5.4,4.3,8.4,3.3),(-5.1,4.6,8.6,3.3),(-4.2,4.55,8.5,3.3),(-3.9,4.3,8.1,3.3),(-2.2,4.4,7.4,2.8),
                          (-.4,4.2,5.4,1.2),(1.6,4.0,4.5,.3),(3.0,3.9,4.2,.1)],
                 ['sole','sole','seam','leatherdark','leather','leather','leatherdark'],bevel=.68)
    # An iron toe.
    shoe.profile(V((0,-6.9,-2.5)),X,Y,[(-1.7,4.7,4.9,0),(.6,4.5,4.6,-.2),(1.8,3.6,3.4,-.6)],['iron','ironlit'],bevel=.6)
    for z,w,d,off in ((.1,4.4,5.3,1.0),(1.5,4.25,4.8,.4)):
        shoe.cord([V((w*sin(tau*i/24),-off-d*cos(tau*i/24),z+.5*cos(tau*i/24))) for i in range(24)],.62,lambda i,j: 'ropelit' if (i+j)%4==0 else 'rope',n=8,loop=True)
    return shoe


# ---- the cleaver -------------------------------------------------------------------------------------------------
BUTT, GUARD, TIP = -16., 6.5, 62.
CHIPS = ((19.5,1.9),(33,2.8),(35.2,1.3),(47,1.7))


def cleaver():
    """A slab of storm-split steel. +X from his right hand to the end of the blade, the edge below."""
    w = Solid()
    w.profile(V(),Y,Z,[(BUTT+2,1.15,1.35),(GUARD,1.15,1.35)],['grip'],n=12)
    n = 8
    for i in range(n):
        x = BUTT+3.4+i*(GUARD-BUTT-5)/n
        w.profile(V(),Y,Z,[(x,1.3,1.5),(x+1.25,1.3,1.5)],['griplit' if i%2 else 'leather'],n=12)
    w.profile(V(),Y,Z,[(BUTT-1.6,1.5,2.2),(BUTT-.8,1.9,2.6),(BUTT+1.6,1.9,2.4),(BUTT+2.4,1.4,1.7)],['brassdark','brass','brassdark'],bevel=.6)
    w.profile(V(),Y,Z,[(GUARD-.4,2.2,5.6),(GUARD+.2,2.5,6.2),(GUARD+2.1,2.5,6.2),(GUARD+2.6,2.0,5.2)],['brass','brassdark','brass'],bevel=.62)

    def low(x):
        # The belly swells toward the end, and the edge is chipped.
        t = (x-GUARD-2)/(TIP-GUARD-2)
        return -(5.2+4.6*t**.8)+sum(max(0,deep-abs(x-at)*1.5) for at,deep in CHIPS)

    def high(x):
        # A stepped spine: a lump of it is gone near the end.
        t = (x-GUARD-2)/(TIP-GUARD-2)
        return 3.6+1.1*t-(1.7 if 43<x<48.5 else 0)
    xs = sorted({GUARD+2+i*(TIP-GUARD-2)/22 for i in range(23)}|{x+d for x,_ in CHIPS for d in (-1.8,-.9,0,.9,1.8)}|{42.9,43.1,48.4,48.6})
    rings = []
    for x in xs:
        a, b = low(x), high(x)
        edge = -(5.2+4.6*((x-GUARD-2)/(TIP-GUARD-2))**.8)+3.3
        # The end is cut on a slant, the spine short of the edge.
        lean = lambda z: x-max(0,x-TIP+9)/9*5.5*max(0,(z-a)/(b-a))**1.3
        rings.append([V((lean(z),y,z)) for y,z in ((0,a),(-.75,max(edge,a+.7)),(-.95,max(edge,a+.7)+.35),(-1.05,b-.9),(-.7,b),(.7,b),(1.05,b-.9),(.95,max(edge,a+.7)+.35),(.75,max(edge,a+.7)))])
    w.loft(rings,lambda i,j: ('bevel','steeldark','steel','steellit','steeldark','steellit','steel','steeldark','bevel')[j])
    # The storm is still in it: a jagged vein down both faces.
    vein = [(10,-.6),(17,1.4),(16,-1.6),(26,.6),(24.6,-2.4),(37,-.2),(35.8,-3.0),(49,-1.2)]
    for side in (-1,1):
        y = side*1.12
        for (x0,z0),(x1,z1) in zip(vein,vein[1:]):
            on = (V((x1-x0,0,z1-z0))).normalized()
            up = V((-on.z,0,on.x))
            wide = .5 if x1>x0 else .34
            w.loft([[V((p[0],0,p[1]))+up*(s*width)+Y*(y+d*side) for s,d in ((-1,0),(1,0),(0,.16))] for p,width in (((x0,z0),wide),((x1,z1),wide*.75))],['ember'])
    return w


# ---- the costume --------------------------------------------------------------------------------------------------
class GaranCostume(ArmorCostume):
    def __init__(self, rig, body, emission, who):
        super().__init__(rig,body,emission,who)
        # Muscle and fur turn slowly: let the light have more of them, so the shade is a shape and not a blotch.
        for name in ('skin','furlit','fur','iron','cloth'):
            tree = self.materials[self.paint[name]].node_tree
            next(n for n in tree.nodes if n.type=='VALTORGB').color_ramp.elements[1].position = .3
        for name in ('Mask','Hair'):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[name=='Mask']*len(mesh.polygons))
        self.slung, self.roll = False, 0
        held = self.who['weapon']
        self.sling = held['sling']
        blade = cleaver().vertices
        self.corners = [blade[i] for i in sorted({max(range(len(blade)),key=lambda i:blade[i].dot(V((cos(a),0,sin(a))))) for a in (tau*k/24 for k in range(24))})]

    def articulated(self, name, parent, solid, line=.6):
        new = name not in self.parts
        ob = super().articulated(name,parent,solid,line)
        if new and not name.endswith(CREASED):
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
        return ob

    def measure(self):
        """Lying down, the horns rest on the deck too, and on his back so does the cleaver under him."""
        sole, body, calves = super().measure()
        if (self.frame('Spine2')@Z).z<.45:
            ink = .6*self.ink
            parts = [self.parts[n] for n in ('crest','Mask')]
            body = min(body,min((ob.matrix_world@v.co).z for ob in parts for v in ob.data.vertices)-ink/1000)
            if self.slung:
                at, turn = self.hang(0)
                body = min(body,min((at+turn(V((x,0,0)))).z for x in (-8,0,8))/1000-ink/1000)
        return sole, body, calves

    def hang(self, tilt):
        """The slung cleaver with its end swung tilt degrees further off his back: its origin, and its own axes to the world."""
        sling = self.sling
        q = self.frame('Spine2')
        # The weight of a man lying on it presses it flat.
        roll = radians(BACK_ROLL*(1 if (q@Y).z>-.1 else max(0,min(1,(q@Z).z*1.4))))
        along = V(sling['along']).normalized()
        along = Quaternion(X,radians(tilt))@along
        held = self.held[0]
        held.spec = {**held.spec,'sling':{**sling,'along':tuple(along)}}
        edge = along.cross(Y).normalized()
        flat = edge.cross(along)
        self.roll = roll
        return self.position('Spine2')+q@V(sling['at']), lambda p: q@(along*p.x+flat*(p.y*cos(roll)-p.z*sin(roll))+edge*(p.y*sin(roll)+p.z*cos(roll)))

    def sling_clear(self):
        """Swing the end of the slung cleaver up until it is off the deck. On a man lying face down it lies along his back."""
        q = self.frame('Spine2')
        if self.falls:
            # In a fall the deck pushes it up along his back, and it never swings out from him: from one drawing to the next that was a leap of three metres. On
            # his back it lies under him, level with the deck. It comes level with him: only as he does.
            give = int(75*max(0,min(1,(-(q@Y).z-.35)/.55)))
            level = lambda way: abs(self.hang(way)[1](V((1,0,0))).z)+abs(way)*.002
            at, turn = self.hang(min(range(-give,give+1),key=level) if give else -8*max(0,(q@Y).z))
            lift = .6*self.ink-min((at+turn(p)).z for p in self.corners)
            held = self.held[0]
            if lift>0:
                sling = held.spec['sling']
                held.spec = {**held.spec,'sling':{**sling,'at':tuple(V(sling['at'])+q.inverted()@V((0,0,lift)))}}
            return
        base = -8*max(0,(q@Y).z)
        for tilt in range(0,110,3):
            for way in ((base+tilt,) if (q@Z).z>.45 else (base+tilt,base-tilt)):
                at, turn = self.hang(way)
                if min((at+turn(p)).z for p in self.corners)>=.6*self.ink-.05:
                    return
        self.hang(base)

    def clear(self, held):
        """As the wardrobe's, for a cleaver that is also turned about its haft."""
        roll = radians(self.at_frame('roll',0,self.now))
        height, way = self.grip(held.side).z, 1 if cos(radians(held.aim))>=0 else -1
        rows = [(p.x,p.y*sin(roll)+p.z*cos(roll)) for p in held.solid.vertices]
        for _ in range(91):
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            if height+min(x*s+z*c for x,z in rows)>=.6*self.ink:
                break
            held.aim += way
        return radial(-radians(held.yaw))*c+Z*s

    def on_deck(self, solid):
        """Loose cloth and rope lie on the deck and not in it."""
        solid.vertices = [p if p.z>.7 else V((p.x,p.y,.7+.02*p.z)) for p in solid.vertices]
        return solid

    # ---- fields of the clip ----
    def at_frame(self, name, default, frame):
        """A clip field of this file at a source frame, eased between exposures as render.py does its own."""
        values = self.clip.get(name,default)
        if not isinstance(values,list):
            return values
        keys = sorted(dict(zip(self.clip['frames'],values)).items())
        if isinstance(values[0],str):
            return ([v for f,v in keys if f<=frame] or [keys[0][1]])[-1]
        return keyed([(f,v) for f,v in keys],frame)[0] if len(keys)>1 else keys[0][1]

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = sin(frame*.21)+.4*sin(frame*.49)
        self.now = frame
        blows = self.clip.get('blows')
        if blows:
            self.clip['limb'] = blows[max(k for k in blows if k<=max(frame,min(blows)))]
        self.stack = self.sections()
        self.apron(frame,travel,wind,speed,spin,draw)
        self.rope_ends(frame,travel,wind,speed,spin,draw)
        held = self.held[0]
        self.slung = held.at=='back'
        if not draw:
            return
        self.torso_and_iron()
        self.rope()
        self.mantle(speed)
        for side in SIDES:
            self.leg(side,self.trousers_volume(side))
        self.limbs_and_cleaver(frame)
        if self.slung:
            self.sling_clear()
        weapon = self.parts['Held weapon']
        weapon.rotation_mode = 'XYZ'
        weapon.rotation_euler = (self.roll if self.slung else radians(self.at_frame('roll',0,frame)),0,0)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.76*near,6.4)))*.001

    # ---- trunk ----
    def sections(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back.
        return [(a+hips@V((0,0,-3)),hips,9.2,8.2,8.8), (a.lerp(b,.75),low,9.4,9.0,8.4), (c,mid,10.6,9.6,8.6),
                (d,high,12.6,10.8,9.8), (d.lerp(neck,.5),high,12.6,9.6,10.6), (d.lerp(neck,.86),high,9.0,6.4,9.0),
                (neck+high@V((0,0,1.2)),high,5.6,5.2,5.6)]

    def at(self, k, deg, lift=0):
        """A point of his trunk: section k, deg round from ahead (his right is below 0), lift mm off the skin."""
        i = max(0,min(len(self.stack)-2,int(k)))
        f = k-i
        (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = self.stack[i], self.stack[i+1]
        w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
        ease = f*f*(3-2*f)
        a = radians(deg)
        c, s = cos(a), sin(a)
        # Broad and square: two slabs of chest with a furrow between them.
        square = 1/(abs(s)**2.6+abs(c)**2.6)**(1/2.6)
        chest = max(0,1-abs(k-3.35)/1.1)*max(0,c)
        bulge = chest*(1.5*exp(-((abs(deg)-34)/22)**2)-.9*exp(-(deg/7)**2))
        return p.lerp(p2,f)+q.slerp(q2,ease)@V(((w+lift)*s*square,-((fr if c>0 else bk)+lift+bulge)*c*square,0))

    def patch(self, solid, path, widths, lift, paint, high=.34):
        """A strip laid on his trunk along (section, degrees), as wide as widths say."""
        path = [V((k,deg/40,0)) for k,deg in path]
        rings = []
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            here = self.at(p.x,p.y*40,lift)
            on = self.at(b.x,b.y*40,lift)-self.at(a.x,a.y*40,lift)
            out = (self.at(p.x,p.y*40,lift+1)-here).normalized()
            across = out.cross(on.normalized()).normalized()*widths[i]
            rings.append([here-across-out*.3,here-across*.8+out*high,here+across*.8+out*high,here+across-out*.3])
        solid.loft(rings,[paint]*len(path))

    # Where the cuirass still stands: (degrees, section of its upper edge). The break runs over the side he shows.
    BREAK = [(-180,4.5),(-160,4.4),(-146,3.7),(-136,3.95),(-122,2.9),(-112,3.2),(-98,2.15),(-86,2.45),(-74,1.75),(-62,2.15),
             (-50,1.8),(-41,2.5),(-33,2.25),(-22,3.2),(-15,2.9),(-6,3.9),(1,3.65),(8,4.5),(30,4.7),(60,4.6),(90,4.4),(140,4.5),(180,4.5)]

    def torso_and_iron(self):
        body, n = Solid(), 40
        levels = [0,.4,.8,1.2,1.6,2,2.4,2.8,3.1,3.4,3.7,4,4.4,4.8,5.2,5.6,6]
        body.loft([[self.at(k,360*j/n) for j in range(n)] for k in levels],lambda i,j: 'clothdark' if i<2 else 'skin')
        self.articulated('Trunk','Spine1',body)
        q, head = self.frame('Spine2'), self.frame('Head')
        base, top = self.position('Neck'), self.position('Head')+self.frame('Head')@V((0,self.skull.y*.5,self.skull.z))
        neck = Solid()
        neck.cord([base-q@Z*3,base.lerp(top,.5)+q@Y*.8,top+head@Z*3],[6.2,5.4,5.0],'skin',n=16)
        self.articulated('Throat','Neck',neck)

        # Half a cuirass. What is left of it wraps his back, his left side and his belly.
        iron, around, foot = Solid(), 120, .95
        # Lames one over another: (section, how far it stands off, paint of the band above it).
        lames = [(.95,.8,'irondark'),(1.0,1.5,'iron'),(1.62,1.7,'ironedge'),(1.7,2.05,'irondark'),(1.76,1.4,'iron'),(2.5,1.65,'ironedge'),(2.58,2.05,'irondark'),
                 (2.64,1.4,'iron'),(3.4,1.7,'ironedge'),(3.48,2.1,'irondark'),(3.54,1.45,'iron'),(4.75,1.7,'ironedge')]
        n = len(lames)
        outer = []
        for j in range(around):
            deg = -180+360*j/around
            top = keyed(self.BREAK,deg)[0]
            # Where the plate is broken off, the rows above the break close up on its edge.
            ring = [self.at(min(k,top-.012*(n-i)),deg,h) for i,(k,h,_) in enumerate(lames)]
            outer.append(ring+[self.at(top,deg,1.5),self.at(top-.02,deg,.35),self.at(foot,deg,.1)])

        def tone(j, i):
            if i>=n:
                return 'ironedge' if i==n else 'irondark'
            top = min(keyed(self.BREAK,-180+360*(j+d)/around)[0] for d in (0,1))
            return lames[i][2] if lames[i][0]<top-.1 else 'ironedge'
        iron.loft(outer,tone,loop=True)
        # Rivets along what is left, and the cracks the bolt ran down.
        for deg in (18,46,74,-160,160,130,-140):
            k = keyed(self.BREAK,deg)[0]-.32
            out = (self.at(k,deg,3)-self.at(k,deg)).normalized()
            u = out.orthogonal().normalized()
            iron.profile(self.at(k,deg,1.5),u,out.cross(u),[(0,.75,.75),(.7,.5,.5)],['ironedge'],n=8)
        self.articulated('Cuirass','Spine1',iron)
        marks = Solid()
        self.patch(marks,[(2.95,-20),(2.5,-14),(2.55,-6),(1.95,-10),(2.0,-1),(1.45,-6)],[.42,.5,.4,.42,.3,.05],1.75,'ember')
        self.patch(marks,[(1.9,-63),(1.62,-56),(1.6,-64),(1.2,-57)],[.4,.4,.32,.05],1.75,'ember')
        # The scar: a bolt from his right shoulder down over the bare chest to the break.
        self.patch(marks,[(4.75,-52),(4.25,-60),(4.3,-46),(3.6,-58),(3.7,-41),(3.05,-54),(3.1,-38),(2.5,-46)],[.2,.75,.62,.85,.62,.72,.5,.08],.25,'ember')
        self.patch(marks,[(3.65,-57),(3.35,-72),(3.4,-80),(2.95,-92)],[.5,.42,.36,.05],.25,'ember')
        self.patch(marks,[(3.7,-42),(3.75,-28),(3.45,-20)],[.45,.35,.05],.25,'ember')
        # Old cuts.
        self.patch(marks,[(2.75,-78),(2.55,-96),(2.6,-112)],[.05,.34,.05],.2,'scar')
        self.patch(marks,[(3.05,-88),(2.85,-103)],[.3,.05],.2,'scar')
        self.patch(marks,[(4.4,-26),(4.0,-14)],[.05,.32],.2,'scar')
        self.articulated('Scars','Spine1',marks)
        # The strap that holds the cleaver on his back, over the right shoulder and under the left arm.
        strap = Solid()
        path = [(4.7,-150),(5.1,-118),(5.15,-84),(4.7,-52),(4.1,-30),(3.4,-8),(2.75,18),(2.25,50),(2.05,90),(2.3,130),(3.1,165)]
        self.patch(strap,path,[1.25]*len(path),1.95,'leather',.6)
        self.articulated('Strap','Spine1',strap)

    # ---- rope ----
    def rope(self):
        belt = Solid()
        count, turns, strands = 108, 11, 3
        for s in range(strands):
            path = []
            for i in range(count):
                deg = 360*i/count
                here = self.at(.72,deg,1.9)
                out = (self.at(.72,deg,3)-here).normalized()
                up = (self.at(1.1,deg,1.9)-self.at(.35,deg,1.9)).normalized()
                a = tau*(turns*i/count+s/strands)
                path.append(here+out*(1.3*cos(a))+up*(1.55*sin(a)))
            belt.cord(path,1.5,lambda i,j: 'ropelit' if j in (1,2) else 'ropedark' if j==5 else 'rope',n=8,loop=True)
        # The knot, on the hip he shows.
        k = self.knot()
        out, up, on = k[1:]
        for lean in (-.75,.75):
            axis = (up+on*lean).normalized()
            across = out.cross(axis)
            belt.cord([k[0]+out*(1.7*cos(t)+.7)+across*(2.9*sin(t))*1.0+axis*(.9*sin(2*t)) for t in (tau*i/20 for i in range(20))],1.35,
                      lambda i,j: 'ropelit' if j in (1,2) else 'rope',n=8,loop=True)
        self.articulated('Rope','Hips',belt)

    def knot(self):
        """The knot of the rope: its middle, then outward, up and along the belt."""
        here = self.at(.72,-44,3.4)
        out = (self.at(.72,-44,5)-self.at(.72,-44,1)).normalized()
        up = self.frame('Hips')@Z
        up = (up-out*up.dot(out)).normalized()
        return here, out, up, up.cross(out)

    def capsules(self, travel, more=0.):
        limbs = self.who['limbs']
        return [(self.position(s+a)+travel,self.position(s+b)+travel,r+more) for s in SIDES
                for a,b,r in (('UpLeg','Leg',limbs['thigh']*.98),('Leg','Foot',limbs['shin']*1.05))]

    def rope_ends(self, frame, travel, wind, speed, spin, draw):
        here, out, up, on = self.knot()
        legs = self.capsules(travel,1.9)
        for name,shift,long,phase in (('Rope end',-1.3,15,0),('Rope end 2',1.5,11,1.7)):
            root = here+on*shift+out*1.0-up*1.2+travel
            guide = [root+(out*(.18*i)-Z*i)*(long/6) for i in range(7)]
            if up.z<.3:
                guide = [root+(out*(.18*i)-up*i)*(long/6) for i in range(7)]
            chain = self.solve(name,guide,V((0,.05*wind+.3*speed+.15*spin,-.14)),.2,.74,legs,1.6)
            if not draw:
                continue
            path = smooth([p-travel for p in chain])
            end = Solid()
            for s in (0,1):
                strand = []
                for i,p in enumerate(path):
                    axis = (path[min(len(path)-1,i+1)]-path[max(0,i-1)]).normalized()
                    u, v = axes(axis,X)
                    a = i*1.15+pi*s
                    strand.append(p+(u*cos(a)+v*sin(a))*.62)
                end.cord(strand,.92,lambda i,j: 'ropelit' if j in (1,2) else 'rope',n=8)
            axis = (path[-1]-path[-3]).normalized()
            u, v = axes(axis,X)
            end.profile(path[-1],u,v,[(-1.3,1.7,1.7),(-.5,1.95,1.95),(.5,1.8,1.8),(1.0,1.4,1.4)],['ropedark','brass','ropedark'],n=10)
            for i in range(7):
                a = tau*i/7
                way = axis+(u*cos(a)+v*sin(a))*.42
                leaf(end,[path[-1]+axis*.6+(u*cos(a)+v*sin(a))*.7,path[-1]+way*2.4,path[-1]+way*(3.9+noise(i))],[.8,.85,.05],axis.cross(way),'ropelit' if i%3==0 else 'rope',.6)
            self.articulated(name,'Hips',self.on_deck(end))

    # ---- apron ----
    TEARS = [.86,.98,.82,1,.88,.97,.74,.92,.7,.95,.84,1,.78,.9,.96,.72,.88]

    def apron(self, frame, travel, wind, speed, spin, draw):
        """A torn panel of heavy cloth from the rope to his shins, laid over whichever thigh is under it."""
        cords, links, long = 5, 9, 27
        q = self.frame('Hips')
        up = q@Z
        legs = self.capsules(travel,1.1)
        chains = []
        for c in range(cords):
            deg = -46+92*c/(cords-1)
            root = self.at(.55,deg,1.9)+travel
            out = (self.at(.55,deg,4)-self.at(.55,deg,1)).normalized()
            fall = (-Z if up.z>.35 else -up)
            guide = [root+(fall+out*.13).normalized()*(long*i/links) for i in range(links+1)]
            sway = .5*sin(frame*.27+c*.9)
            force = V((0,.05*wind+.3*speed+.12*sway*(.3+speed),-.13+.1*spin))
            chains.append(self.solve(f'Apron {c}',guide,force,.24,.7,legs,.9))
        if not draw:
            return
        fine, rows = 17, 15
        sheet = []
        for i in range(fine):
            at = i*(cords-1)/(fine-1)
            c = min(cords-2,int(at))
            t = at-c
            path = [a.lerp(b,t)-travel for a,b in zip(chains[c],chains[c+1])]
            cut = self.TEARS[i]*links
            run = []
            for j in range(rows+1):
                u = cut*j/rows
                k = min(links-1,int(u))
                run.append(path[k].lerp(path[k+1],u-k))
            sheet.append(run)
        for _ in range(2):
            sheet = [sheet[0]]+[[(a+b*2+c)*.25 if j<rows-3 else b for j,(a,b,c) in enumerate(zip(*three))] for three in zip(sheet,sheet[1:],sheet[2:])]+[sheet[-1]]
        hip = self.position('Hips')
        normals = []
        for i in range(fine):
            a, b = sheet[max(0,i-1)], sheet[min(fine-1,i+1)]
            normals.append([])
            for j in range(rows+1):
                m = min(j,rows-4)
                normal = (b[m]-a[m]).cross(sheet[i][m+1]-sheet[i][max(0,m-1)])
                normals[-1].append(normal.normalized() if normal.length>.01 else -Y)
        if sum(n[4].dot(s[4]-hip) for n,s in zip(normals,sheet))<0:
            normals = [[-n for n in run] for run in normals]
        fold = [.55*sin(i*1.9)+.25*sin(i*.8) for i in range(fine)]
        face = [[p+n*(fold[i]*min(1,j/6)) for j,(p,n) in enumerate(zip(sheet[i],normals[i]))] for i in range(fine)]
        back = [[p-n*.55 for p,n in zip(face[i],normals[i])] for i in range(fine)]
        rings = [face[i]+back[i][::-1] for i in range(fine)]
        size = rows+1

        def tone(i, j):
            if j>=size-1:
                return 'clothdark'
            if i in (0,fine-2):
                return 'ropedark'
            return 'clothlit' if fold[i]+fold[i+1]>.75 and j>2 else 'cloth'
        cloth = Solid()
        cloth.loft(rings,tone)
        self.articulated('Apron','Hips',self.on_deck(cloth))

    # ---- fur ----
    def mantle(self, speed):
        """A wolf's worth of fur over his shoulders. A raised arm lifts its side."""
        q = self.frame('Spine2')
        neck = self.position('Neck')+q@V((0,1.2,-1.5))
        reach = {}
        for side,sign in (('Right',-1),('Left',1)):
            top, elbow = self.top(side), self.position(side+'ForeArm')
            arm = (elbow-top).normalized()
            reach[sign] = top+q@V((sign*4.6,.4,2.6))+arm*1.6-neck
        ahead, behind = q@V((0,-11.6,-4.6)), q@V((0,12.6,-9))
        lag = -self.velocity*.35

        def spot(a, t):
            s, c = sin(a), cos(a)
            inner = q@V((6.3*s,-5.8*c+.6,3.6-.6*c))
            sides = reach[1] if s>0 else reach[-1]
            flat = ahead if c>0 else behind
            outer = (sides*s*s+flat*c*c)
            outer += q@V((s,-c,0))*(5.2*abs(2*s*c))
            middle = (inner+outer)*.5+q@V((s*2.6,-c*2.2,4.6))
            return neck+inner*(1-t)**2+middle*(2*t*(1-t))+outer*t*t
        fur, n = Solid(), 32
        hide = [[spot(tau*j/n,t) for j in range(n)] for t in (0,.2,.45,.7,.92)]
        hide += [[p+(neck-p)*.16 for p in ring] for ring in (hide[-1],hide[2],hide[0])]
        fur.loft(hide,lambda i,j: 'furdark' if i>3 else 'fur')
        k = 0
        for row,(t,long,wide,count) in enumerate(((.92,6.0,2.5,30),(.64,6.4,2.6,27),(.36,6.2,2.5,22),(.08,5.6,2.3,18))):
            for i in range(count):
                k += 1
                a = tau*(i+.5*(row%2))/count+.1*(noise(k)-.5)
                root = spot(a,t)
                way = (spot(a,min(1,t+.12))-spot(a,t-.05)).normalized()
                out = q@V((sin(a),-cos(a),.35))
                size = long*(.75+.55*noise(k+3))
                turn = (spot(a+.1,t)-spot(a-.1,t)).normalized()
                way = (way+out*.42+turn*(.5*(noise(k+7)-.5))).normalized()
                path = [root-way*1.2,root+way*size*.4+out*.5,root+way*size*.75+out*.35-Z*.3+lag*.4,root+way*size-Z*.9+lag]
                paint = 'furlit' if row and noise(k+5)>.62 or row==3 else 'furdark' if noise(k+5)<.2 else 'fur'
                leaf(fur,path,[wide*.8,wide,wide*.7,.05],turn,paint,.5)
        self.articulated('Mantle','Spine2',fur)

    # ---- limbs ----
    def top(self, side):
        """His shoulders are set wider than the skeleton's."""
        return self.position(side+'Arm')+self.frame('Spine2')@V((3.4*(-1 if side=='Right' else 1),0,.2))

    def leg(self, side, leg):
        knee, ankle = self.position(side+'Leg'), self.position(side+'Foot')
        self.articulated(side+' hakama',side+'UpLeg',leg)
        size, length = self.who['limbs']['shin'], (ankle-knee).length
        u, v = axes(ankle-knee,self.frame(side+'Leg')@X)
        shin = Solid()
        # Trousers gathered under the knee, then an iron greave.
        shin.profile(knee,u,v,[(length*t,size*w,size*w*1.08) for t,w in
                     ((-.06,.9),(.1,1.12),(.26,1.1),(.36,.84),(.6,.78),(1.0,.68))],['cloth','cloth','clothdark','leatherdark','leather'],n=16)
        ahead = v if v.dot(self.frame(side+'Leg')@Y)<0 else -v
        plate = []
        for t,w in ((.3,.95),(.36,1.1),(.62,1.0),(.84,.92),(.9,.86)):
            ring = []
            for i in range(13):
                a = (i/12-.5)*3.5
                ring.append(knee+(ankle-knee)*t+(ahead*cos(a)*1.12+u*sin(a))*(size*w+(.9 if i in (6,) else .35)))
            plate.append(ring+[knee+(ankle-knee)*t+(p-knee-(ankle-knee)*t)*.84 for p in ring[::-1]])
        shin.loft(plate,lambda i,j: 'irondark' if j>12 else 'ironedge' if i in (0,3) else 'ironlit' if j in (5,6) else 'iron')
        for t in (.28,.95):
            centre = knee+(ankle-knee)*t
            r = size*(1.0 if t<.5 else .86)
            shin.cord([centre+u*(r*cos(tau*i/24))+v*(r*1.1*sin(tau*i/24)) for i in range(24)],.72,lambda i,j: 'ropelit' if (i+j)%4==0 else 'rope',n=8,loop=True)
        # A ruff of fur under the knee.
        axis = (ankle-knee).normalized()
        for i in range(13):
            a = tau*i/13
            out = u*cos(a)+v*sin(a)
            root = knee+axis*(length*.17)+out*size*.95
            long = 5.4+2.2*noise(i+3)
            leaf(shin,[root-axis*1.2,root+axis*long*.45+out*1.3,root+axis*long+out*.9],[1.7,1.9,.05],axis.cross(out),'furlit' if noise(i)>.7 else 'fur',.5)
        self.articulated(side+' greave',side+'Leg',shin)

    def limbs_and_cleaver(self, frame):
        held = self.held[0]
        blade = self.clear(held) if held.at=='hand' else None
        right = self.grip('Right')
        both = blade is not None and self.at_frame('hands','both',frame)=='both'
        palms = self.at_frame('palm','none',frame)
        for side in SIDES:
            joint, elbow = self.position(side+'Arm'), self.position(side+'ForeArm')
            shoulder, hand, haft = self.top(side), self.grip(side), None
            upper, lower = (elbow-joint).length, (hand-elbow).length
            if side=='Right':
                haft = blade
            elif both:
                # He takes the haft where his hand is nearest to it and his arm still reaches.
                near, far = held.spec['hold']
                want = max(near,min(far,(hand-right).dot(blade)))
                spots = [d for d in (near+(far-near)*i/40 for i in range(41)) if abs(d)>=5.6]
                within = [d for d in spots if (right+blade*d-shoulder).length<=(upper+lower)*1.04]
                spot = min(within,key=lambda d:abs(d-want),default=None)
                if spot is not None:
                    hand, haft = right+blade*spot, blade
            if haft is None:
                hand = self.beside(side,hand,14.5,13)
            elbow = self.bent(shoulder,elbow,hand,upper*1.02,lower*1.02)
            if haft is None:
                elbow = self.beside(side,elbow,15.5,10)
            self.arm(side,shoulder,elbow,hand)
            self.fist(side,elbow,hand,haft,palms in ('both',side.lower()))

    def beside(self, side, p, wide, deep):
        """A hand or an elbow that would be inside his bulk or the rope, moved out to its side."""
        q, hip, sign = self.frame('Hips'), self.position('Hips'), -1 if side=='Right' else 1
        at = q.inverted()@(p-hip)
        ahead = at.y/deep
        if abs(ahead)<1 and -14<at.z<24:
            # Fades in at the ends of its reach, so an arm that swings past does not jump.
            edge = min(1,(1-abs(ahead))*3,(at.z+14)/5,(24-at.z)/6)
            want = wide*sqrt(1-ahead*ahead)
            at.x += sign*max(0,want-at.x*sign)*edge
        return hip+q@at

    @staticmethod
    def bent(shoulder, elbow, hand, upper, lower):
        """The elbow of an arm that must end at hand, bent the way the source bends it."""
        line = hand-shoulder
        d = max(abs(upper-lower)+.2,min(upper+lower-.05,line.length))
        axis = line.normalized()
        pole = (elbow-shoulder)-axis*(elbow-shoulder).dot(axis)
        pole = pole.normalized() if pole.length>.2 else (-Z-axis*-axis.z).normalized()
        along = (upper**2+d**2-lower**2)/(2*d)
        return shoulder+axis*along+pole*sqrt(max(0,upper**2-along**2))

    def arm(self, side, shoulder, elbow, hand):
        """A bare arm as thick as another man's leg, with an iron guard on the forearm."""
        limbs = self.who['limbs']
        arm, fore = elbow-shoulder, hand-elbow
        up, low = arm.normalized(), fore.normalized()
        # The biceps lies on the inside of the bend, the triceps on the outside.
        inside = (low-up*low.dot(up))
        inside = inside.normalized() if inside.length>.08 else axes(arm,self.frame(side+'Arm')@Y)[0]
        flank = up.cross(inside)
        flesh, big = Solid(), limbs['sleeve']
        rings = []
        for t,r,front,rear in ((-.28,.62,0,0),(-.12,.95,.05,.05),(.08,1.12,.1,.1),(.26,1.05,.12,.12),(.44,.98,.26,.16),(.62,.94,.3,.12),(.8,.84,.14,.06),(1.0,.78,0,.06),(1.14,.62,0,0)):
            rings.append([shoulder+arm*t+(inside*(cos(a)*(1+(front if cos(a)>0 else rear)))+flank*sin(a))*(r*big) for a in (tau*j/18 for j in range(18))])
        flesh.loft(rings,lambda i,j: 'skin')
        size = limbs['forearm']
        lift = (-up-low*-up.dot(low))
        lift = lift.normalized() if lift.length>.08 else inside
        side_way = low.cross(lift)
        rings = [[elbow+fore*t+(lift*cos(a)+side_way*sin(a))*(r*size) for a in (tau*j/16 for j in range(16))]
                 for t,r in ((-.14,.7),(.0,.98),(.18,1.12),(.36,1.08),(.6,.86),(.86,.7),(.97,.62))]
        flesh.loft(rings,lambda i,j: 'skin')
        self.articulated(side+' arm',side+'Arm',flesh)
        guard = Solid()
        u, v = axes(fore,self.frame(side+'ForeArm')@Y)
        guard.profile(elbow,u,v,[(fore.length*t,r*size,r*size) for t,r in ((.4,1.12),(.44,1.24),(.5,1.2),(.52,1.1),(.7,1.02),(.72,1.12),(.78,1.1),(.8,.98),(.92,.9),(.95,.78))],
                      lambda i,j: ('irondark','ironedge','irondark','iron','irondark','ironedge','irondark','iron','irondark')[i] if j%4 or i not in (3,7) else 'ironlit',n=12)
        self.articulated(side+' Vambrace',side+'ForeArm',guard)
        # Scars across the muscle, on the side that faces out.
        cuts = Solid()
        q = self.frame('Spine2')
        face = -X
        for t,tilt,long in ((.36,.5,3.6),(.5,.35,2.8)):
            axis = arm.normalized()
            out = face-axis*face.dot(axis)
            if out.length<.2:
                continue
            out.normalize()
            across = axis.cross(out)
            path = []
            for s in (-1,-.4,.3,1):
                a = s*long/(big*1.05)
                path.append(shoulder+arm*t+axis*(s*long*tilt)+(out*cos(a)+across*sin(a))*(big*1.12))
            leaf(cuts,path,[.05,.42,.42,.05],axis,'scar',.6)
        if cuts.vertices and side=='Right':
            self.articulated('Arm scars','RightArm',cuts,.3)

    def fist(self, side, elbow, hand, haft, open_hand):
        fore = (hand-elbow).normalized()
        solid = Solid()
        size = 1.28
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-fore*back.dot(fore)
        back = back.normalized() if back.length>.1 else fore.orthogonal().normalized()
        thumb = fore.cross(back)*(1 if side=='Left' else -1)
        if haft is not None:
            u, v = axes(haft,fore)
            solid.cord([hand-fore*4.2,hand-fore*1.2],[2.6,3.1],'skin',n=12)
            for i in range(4):
                h = -3.0+i*1.95
                solid.cord([hand+haft*h+u*(cos(tau*k/14)*2.5)+v*(sin(tau*k/14)*2.35) for k in range(14)],1.12,'skin',n=8,loop=True)
            solid.cord([hand+haft*3.4-fore*2.2,hand+haft*4.0+u*.4,hand+haft*3.7+u*2.4+v*1.2],[1.1,1.2,.8],'skin',n=8)
            name = ' grip'
        elif open_hand:
            # The heel of the hand leads and the fingers stand up, hooked.
            up = (thumb*.2+Z).normalized()
            up = (up-fore*up.dot(fore)*.85).normalized()
            wide = fore.cross(up).normalized()
            solid.cord([hand-fore*3.4,hand-fore*.4,hand+fore*1.0],[2.3,2.7,2.6],'skin',n=12)
            solid.profile(hand+fore*1.3+up*1.0,wide,up,[(-1.3,3.1,3.0),(.6,3.4,3.3),(1.7,2.9,2.8)],['skin','skin'],n=14)
            for k in range(4):
                root = hand+fore*1.4+up*3.3+wide*((k-1.5)*1.75)
                tall = 4.6 if k in (1,2) else 3.9
                solid.cord([root,root+up*tall*.5-fore*.35,root+up*tall+fore*1.3],[1.1,1.05,.6],'skin',n=8)
            solid.cord([hand+fore*1.0+wide*2.4+up*.4,hand+fore*2.0+wide*3.8+up*1.8,hand+fore*3.0+wide*4.0+up*3.0],[1.15,1.05,.6],'skin',n=8)
            name = ' palm'
        else:
            solid.vertices = [hand+(fore*(p.x+.5)+back*p.y+thumb*p.z)*size for p in self.knuckles.vertices]
            solid.faces, solid.colors = self.knuckles.faces, ['skin']*len(self.knuckles.faces)
            name = ' fist'
        self.articulated(side+name,side+'Hand',solid)
        for each in (' grip',' fist',' palm'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name
        # An iron plate on the back of the hand, with one hot stud.
        if haft is None and not open_hand:
            plate = Solid()
            centre = hand+back*(2.75*size)+fore*.6
            plate.profile(centre,fore,thumb,[(-.4,3.4,3.3),(.5,3.3,3.2),(1.1,2.4,2.3)] if fore.cross(thumb).dot(back)>0 else [(.4,3.4,3.3),(-.5,3.3,3.2),(-1.1,2.4,2.3)],['iron','ironlit'],bevel=.6)
            self.articulated(side+' Tekko',side+'Hand',plate)
        if side+' Tekko' in self.parts:
            self.parts[side+' Tekko'].hide_render = haft is not None or open_hand
