"""Yamigama, the reaper chain: a broad black crescent in his right hand, and the chain that runs from its butt ring through his left fist to
an iron weight. Measures from ChainVisual.cs, 49 mm to the metre. +X from the right hand along the handle, the hook on the -Z side.

Clip fields read here, beside those of kage_weapons_parts.py (numbers ease between exposures):
  roll    1 turns the hook upward, for a cut that rises. Words step: it is turned from the exposure on
  cast    mm the weight is out from his left fist. Left out: it hangs there and swings
  swing   the way it is out, degrees up from forward, past 360 in a whirl
  bow     mm the chain bends off that line, positive to its left. 0 is taut
  taut    0 to 1: how tight the length between the two hands is drawn
  whip    1 while the weight is what strikes. The blade points of the manifest are then the fist and the weight
  air     True: the weapon may point below the deck line of the strip. One value, or one per exposure
and for his own arts (kage_yamigama_arts.py), read only in a clip that has ring:
  ring    the tilt of the circle the weight goes round in, degrees. 90 is the picture plane, about 15 a lasso's flat ring over his head: swing 0 is ahead
          in it, 90 away from the camera, 180 behind, 270 toward the camera
  orbit   0: that circle lies about his left fist. 1: about his trunk, so the chain goes round him, behind him and before him
  wind    how many turns of chain lie round him
  pin     1: the weight stands at wx, wz, metres ahead of his feet and up, whatever his fist does: in the deck, or in the foe
  nod     degrees the drawn head is bowed, on top of its own. Below 0 the chin goes up
  tumble  True for a clip in which he goes over: past about 60 degrees his head goes with his body
"""
from math import atan2, cos, pi, radians, sin
from mathutils import Matrix, Vector as V
from characters.kage_weapons_parts import KageWeaponCostume
from characters.order_chainthrower_parts import bezier, walk
from costume import X, Y, Z
from parts import Solid, radial
import bpy

BUTT = V((-9.2,0,0))        # the ring at the end of the handle, mm from the grip
PITCH, LONG, WIDE, WIRE = 2.75, 4.2, 2.7, .62       # a link: spacing, length, width, wire radius
LINKS = 170      # as many as the chain needs when it lies round him
HANG, NODES = 19, 5                                 # the loose end under his fist, mm, and its joints
LOOP = 40                                           # mm of chain between the fists
METRE = 49.24                                       # mm to the game's metre


def reaper_sickle():
    w = Solid()
    w.profile(V(),Y,Z,[(-7.6,1.25,1.25),(-6.8,1.55,1.55),(-5.8,1.15,1.15),(13,1.15,1.15),(13.6,1.75,1.75),(15.4,1.95,1.95),(17.4,1.3,1.3)],
              ['reapiron','reapbone','reapwood','reapbone','reapiron','reapbone'],n=12)
    # Ivory lacing.
    for x in (-4,-1,2,5,8,11):
        w.profile(V(),Y,Z,[(x-.7,1.18,1.18),(x-.1,1.45,1.45),(x+.5,1.18,1.18)],['reapbone','reapboneshade'],n=10)
    w.ring(BUTT,X,Z,1.75,.5,'reapiron')
    # The great crescent: a black flat, a bone bevel along its back, a violet edge inside.
    spine = [(14,2.0),(18.5,3.9),(23.5,4.1),(28.5,2.0),(32,-2.4),(33.3,-8),(32.4,-14),(29.5,-19.5)]
    edge = [(14,-2.0),(17.8,-1.9),(21.6,-2.6),(24.8,-4.6),(26.8,-7.6),(28,-11.2),(28.9,-15.4),(29.5,-19.5)]
    def crescent(a, b, thick, tones):
        """Between two curves of one length. a and b give the shares of the way from the back to the edge."""
        rings = []
        for i,(p,q) in enumerate(zip(spine,edge)):
            depth = thick*(1-.8*(i/(len(spine)-1))**2)
            u, v = [(p[0]+(q[0]-p[0])*s,p[1]+(q[1]-p[1])*s) for s in (a,b)]
            m = ((u[0]+v[0])/2,(u[1]+v[1])/2)
            rings.append([V((u[0],0,u[1])),V((m[0],-depth,m[1])),V((v[0],0,v[1])),V((m[0],depth,m[1]))])
        w.loft(rings,lambda i,j: tones[j])
    crescent(0,1,.8,('reapblack','reapblack','reapblack','reapblack'))
    crescent(-.02,.34,.95,('reapbone','reapboneshade','reapboneshade','reapbone'))
    crescent(.74,1.02,.85,('reapviolet','reapglow','reapglow','reapviolet'))
    # A second, broken moon on its back.
    moon = [((16.5,3.4),(18.3,3.6)),((18.2,7.4),(20.4,6.5)),((22.4,9.8),(23.6,7.9)),((27.4,9.2),(27.2,7.4)),((33.4,4.6),(33.2,4.4))]
    w.loft([[V((a[0],0,a[1])),V(((a[0]+b[0])/2,-.6,(a[1]+b[1])/2)),V((b[0],0,b[1])),V(((a[0]+b[0])/2,.6,(a[1]+b[1])/2))] for a,b in moon],
           lambda i,j: 'reapbone' if j in (0,3) else 'reapmoon')
    # The eye in the socket.
    for side in (-1,1):
        w.loft([[V((16.4+a*k,side*y,b*k)) for a,b in ((-2.9,0),(0,-1.9),(3.2,-.2),(0,1.9))] for k,y in ((1,1.5),(.96,1.95))],['reapblack'])
        w.loft([[V((16.4+a,side*y,b)) for a,b in ((-1.9,0),(0,-1.05),(2.1,-.1),(0,1.05))] for y in (1.8,2.15)],['reapglow'])
        w.loft([[V((16.5+a,side*y,b)) for a,b in ((-.4,0),(0,-.95),(.4,0),(0,.95))] for y in (2.0,2.35)],['reapblack'])
    return w


def weight():
    """The iron block, +X away from the chain, a violet rune let into it."""
    w = Solid()
    w.profile(V(),Y,Z,[(.4,1.3,1.3),(1.4,2.9,2.9),(5.6,3.3,3.3),(8,2.4,2.4),(9.4,.5,.5)],['reapironlit','reapiron','reapironlit','reapiron'],bevel=.55)
    w.profile(V(),Y,Z,[(2.8,3.15,3.15),(3.5,3.5,3.5),(4.2,3.25,3.25)],['reapglow','reapviolet'],bevel=.55)
    w.ring(V(),X,Z,1.3,.45,'reapironlit')
    return w


def link(c, along, face, tone):
    """An oval link: even ones show their face, odd ones their edge, so it reads as a chain."""
    s = Solid()
    along = along.normalized()
    side = X if face else along.cross(X).normalized()
    s.cord([c+along*cos(pi*i/6)*LONG/2+side*sin(pi*i/6)*WIDE/2 for i in range(12)],WIRE,tone,n=6,loop=True)
    return s


class Yamigama(KageWeaponCostume):
    METAL = dict(reapwood=(62,40,62), reapbone=(214,200,170), reapboneshade=(156,142,134), reapblack=(92,78,126), reapmoon=(176,164,202),
                 reapviolet=(168,96,246), reapglow=(214,160,255), reapiron=(98,102,116), reapironlit=(172,178,192))
    UNLIT = ('reapglow',)

    def __init__(self, rig, body, emission):
        super().__init__(rig,body,emission)
        self.ends = [bpy.data.objects.new(n,None) for n in ('Chain_Hilt','Chain_Tip')]
        for ob in self.ends:
            bpy.context.scene.collection.objects.link(ob)

    # ---- the sickle
    def rolled(self, frame):
        return self.at_exposure('roll',0,frame)>.5

    def way(self, held, slide=0):
        up = -1 if self.flip else 1
        if not self.aloft():
            height = self.grip('Right').z
            for _ in range(120):
                s, c = sin(radians(held.aim)), cos(radians(held.aim))
                low, end = min((p.x*s+up*p.z*c,p.x) for p in held.solid.vertices)
                if height+low>=.6*self.ink-.01:
                    break
                held.aim += (1 if c>=0 else -1)*(1 if end>0 else -1)
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))

    def lie(self, held):
        q = Matrix.Rotation(-pi/2-radians(held.yaw),3,'Z')@Matrix.Rotation(-radians(held.aim),3,'Y')
        return q@Matrix.Rotation(pi,3,'X') if self.flip else q

    # ---- his head
    def bow_head(self, frame):
        """The drawn head's own bow, and its turn with a body that goes over."""
        more = radians(self.at_exposure('nod',0,frame))
        if self.clip.get('tumble'):
            up = self.position('Neck')-self.position('Hips')
            lean = atan2(-up.y,up.z)
            w = max(0,min(1,(abs(lean)-radians(50))/radians(35)))
            own = self.head@Z
            more += (((lean-atan2(-own.y,own.z))+pi)%(2*pi)-pi)*w*w*(3-2*w)
        if more:
            self.head = Matrix.Rotation(more,3,'X')@self.head

    # ---- the chain
    def whirled(self, left, cast, a, bow, frame):
        """The chain from his left fist to the weight in a clip with ring: about the fist or about his trunk, or pinned to a place."""
        read = lambda name, default: self.at_exposure(name,default,frame)
        tilt, orbit, wind, pin = radians(read('ring',90)), read('orbit',0), read('wind',0), read('pin',0)
        hip, trunk = self.position('Hips'), self.position('Spine1')
        n = 24+round(24*wind)
        about = left.lerp(trunk,orbit)
        inner = min(cast,20)
        found = []
        for i in range(n+1):
            t = i/n
            turn = a+2*pi*wind*(1-t)
            r = cast*t*(1-orbit)+(inner+(cast-inner)*t*t)*orbit
            out, up = V((0,-cos(turn),0)), V((cos(tilt),0,sin(tilt)))
            p = about+(out+up*sin(turn))*r
            p += (V((0,sin(a),0))+up*cos(a))*bow*4*t*(1-t)*(1-orbit)
            p.z += (.5-t)*13*min(1,wind)*orbit
            # Out of the fist, and below his belt before his legs, or the weight would come and go behind the near one.
            low = max(0,min(1,(hip.z+4-p.z)/6,t*4))*(1-orbit)*sin(tilt)
            p.x += (-.8+low*(min(0,hip.x-12.5-left.x+.8)))*(1-orbit)
            u = min(1,t/.16)
            found.append(left.lerp(p,1-orbit*(1-u*u*(3-2*u))))
        if pin:
            place = V((min(left.x,hip.x-6),-read('wx',2)*METRE,read('wz',.07)*METRE))
            for i,p in enumerate(found):
                t = i/n
                line = left.lerp(place,t)+Z*(-abs(bow)*4*t*(1-t))
                found[i] = p.lerp(line,pin)
        if not self.aloft():
            for p in found:
                p.z = max(2.2,p.z)
            found[-1].z = max(3.4,found[-1].z)
        return found

    def step(self, frame, travel, cuffs, draw):
        self.shown = frame        # the source frame on show, for aloft
        self.bow_head(frame)
        held = self.held[0]
        held.world = None
        self.flip = self.rolled(frame)
        # The loose end is simulated in every clip, so a cast that ends finds it hanging.
        left = self.grip('Left')
        guide = [left+travel-Z*(HANG*i/NODES) for i in range(NODES+1)]
        drop = self.solve('Weight',guide,V((0,0,-.6)),.09,.85,floor=3.4)
        drop = [p-drop[0] for p in drop]
        super().step(frame,travel,cuffs,draw)
        if not hasattr(held,'own'):
            held.own = held.hilt, held.tip
        held.hilt, held.tip = held.own
        if not draw or held.at!='hand':
            return
        turn = self.lie(held)
        right = self.grip('Right')+X*self.weapon_shift
        if self.falls:
            # Flung down with his fist, it lies on its hook and does not go through the deck (place in render.py lifts the others so).
            low = min((turn@V((p.x,p.y,p.z))).z for p in held.solid.vertices)
            right = right+Z*max(0,.6*self.ink-low-right.z)
        held.world = Matrix.LocRotScale(right*.001,turn.to_quaternion(),self.rig.matrix_world.to_scale())
        # It runs through the left fist, whose glove is drawn over it.
        left = self.grip('Left')+X*(self.shift.get('Left',0)-.6)
        near = min(self.position('Hips').x-12.5,right.x-1,left.x)
        if left.z>self.position('Neck').z+2:
            near = self.position('Hips').x+11       # both fists up: it hangs behind his back, not across his face
        ring, over = right+turn@BUTT, []
        taut = self.at_exposure('taut',0,frame)
        gap = (left-ring).length
        sag = min(15,max(4.5,(max(0,LOOP**2-gap**2))**.5*.45))*(1-taut)
        for i in range(25):
            t = i/24
            p = ring.lerp(left,t)
            p.z = max(1.8,p.z-sag*4*t*(1-t))
            p.x = near+max(0,(.12-t)/.12)*(ring.x-near)+max(0,(t-.86)/.14)*(left.x-near)
            over.append(p)
        cast = self.at_exposure('cast',0,frame)
        own = 'ring' in self.clip
        if own:
            out = self.whirled(left,cast,radians(self.at_exposure('swing',0,frame)),self.at_exposure('bow',0,frame),frame)
        elif 'cast' in self.clip:
            a, bow = radians(self.at_exposure('swing',0,frame)), self.at_exposure('bow',0,frame)
            line = V((0,-cos(a),sin(a)))
            off = V((0,sin(a),cos(a)))
            end = left+line*cast
            out = bezier(left,left+line*cast*.52+off*bow*2,end,24)
            if not self.aloft():
                for p in out:
                    p.z = max(2.2,p.z)
                out[-1].z = max(3.4,out[-1].z)
        else:
            out = [left+p for p in drop]
        # Below his belt it hangs before his legs, or the weight would come and go behind the near one.
        hip = self.position('Hips')
        for i,p in enumerate(out if not own else ()):
            low = max(0,min(1,(hip.z+4-p.z)/6,i*2/len(out)*2))
            p.x = left.x-.8+low*(min(left.x-.8,hip.x-12.5)-left.x+.8)
        along = out[-1]-out[max(0,len(out)-4)]
        along = along.normalized() if along.length>.01 else -Z
        end = out[-1]
        low = 3.6-end.z
        if not self.aloft() and along.z*9.4<low:
            # Near the deck it lies down instead of sinking in.
            z = max(-1,min(1,low/9.4))
            flat = V((0,along.y,0))
            along = (flat.normalized() if abs(along.y)>.01 else -Y)*(1-z*z)**.5+Z*z
        block = weight()
        q = X.rotation_difference(along)
        block.vertices = [end+q@p for p in block.vertices]
        self.articulated('Chain weight','Hips',block,.55)
        links = walk(over+out[1:],PITCH)
        assert len(links)<=LINKS, ('the chain needs',len(links),'links')
        for i in range(LINKS):
            name = 'Link %02d'%i
            if i<len(links):
                tone = 'reapviolet' if i%9==4 else 'reapiron' if i%2 else 'reapironlit'
                self.articulated(name,'Hips',link(links[i][0],links[i][1],i%2==0,tone),.42).hide_render = False
            elif name in self.parts:
                self.parts[name].hide_render = True
        if self.at_exposure('whip',0,frame)>.5:
            for ob,p in zip(self.ends,(left,end+along*7)):
                ob.location = p*.001
            held.hilt, held.tip = self.ends
