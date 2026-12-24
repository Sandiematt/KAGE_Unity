"""Mixamo equipment. Rigid models use upright bone mounts. Joint-spanning armour
uses full 3D bone frames and rebuilds its contours as the skeleton bends. Units: mm.
"""
from math import sin, cos, tau, pi, radians, atan2, hypot
import bpy
from mathutils import Vector as V
from cloth import SOFT_PAINT, SoftParts
from costume import X, Y, Z, smooth
import parts
from gown import gown
from parts import Solid, radial

SIDES = ('Right','Left')
# How far the body reaches past each joint, mm, for a clip on the 'body' ground. A character's pads override it.
PADS = dict(Hips=10.5, Spine1=10, Spine2=11, Head=9.5, RightLeg=5, LeftLeg=5, RightForeArm=4.5, LeftForeArm=4.5,
            RightHand=3, LeftHand=3)


def axes(along, reference):
    """Cross-section normal to a limb, with roll from its bone."""
    axis = along.normalized()
    u = reference-axis*reference.dot(axis)
    u = u.normalized() if u.length>.01 else axis.orthogonal().normalized()
    return u, axis.cross(u)


class ArmorCostume(SoftParts):
    def __init__(self, rig, body, emission, who):
        super().__init__(rig,body,emission,{**SOFT_PAINT,**who['paint']},.8*1.07/who['size'])
        self.who = who
        self.soft = who.get('soft',{})
        robe = self.soft.get('robe') or {}
        self.coat_length = robe.get('length',self.coat_length)
        self.whorls = robe.get('whorls',False)
        shoe = parts.find(who,who['limbs']['boot'])()
        for side in SIDES:
            self.mount(side+' boot',side+'Foot',shoe)
        head = who['head']
        self.skull = V(head['offset'])
        face, eyes = parts.find(who,head.get('face','mask'))()
        self.mount('Mask','Head',face.translate(self.skull))
        self.eyes = self.mount('Eyes','Head',eyes.translate(self.skull),0)
        for part in ('helmet','crest'):
            if head.get(part):
                self.mount(part,'Head',parts.find(who,head[part])().translate(self.skull))
        for gear in who.get('gear',()):
            self.mount(gear['name'],gear['bone'],parts.find(who,gear['model'])().translate(V(gear.get('at',(0,0,0)))))
        self.knuckles = parts.find(who,who['limbs'].get('hand','fist'))()
        if isinstance(head.get('hair'),str):
            self.mount('Hair','Head',parts.find(who,head['hair'])().translate(self.skull))
        elif head.get('hair'):
            hair = Solid()
            hair.profile(self.skull,X,Y,[(9,7.6,9.7,1),(13,8,9.8,1),(16,6.1,7.5),(17.3,2,3)],
                         lambda i,j: 'hairlit' if j%5==0 else 'hair')
            self.mount('Hair','Head',hair)

    def measure(self):
        """Measure the actual rotated boot shells, including Sumi. No prop drives the rig."""
        graph = bpy.context.evaluated_depsgraph_get()
        boots = [self.parts[side+' boot'].evaluated_get(graph) for side in SIDES]
        sole = min((boot.matrix_world@v.co).z for boot in boots for v in boot.data.vertices)
        pads = {**PADS,**self.who.get('pads',{})}
        if getattr(self,'falls',False):
            pads.update(self.who.get('lying',{}))      # what he lies on: a mane, a mantle, the back of a helmet
        body = min(sole,*((self.position(name).z-size)*.001 for name,size in pads.items()))
        calves = [self.position(s+'Leg').lerp(self.position(s+'Foot'),.55) for s in SIDES]
        return sole, body, calves

    def cuirass(self, spec):
        # Transport the cross sections along the spine. Broad chest, narrower belt.
        hip, mid, high, neck = (self.position(n) for n in ('Hips','Spine1','Spine2','Neck'))
        base, top = self.frame('Hips'),self.frame('Spine2')
        waist, chest = spec['waist'],spec['chest']
        a = hip-base@Z*1.7
        b = high.lerp(neck,.57)
        def at(u,v,r):
            t = 1-v
            q = base.slerp(top,t)
            center = a.lerp(b,t)+(mid-(a+b)*.5)*(2*t*v)
            w,d = [x+(y-x)*sin(t*pi*.62) for x,y in zip(waist,chest)]
            angle = tau*u
            return center+q@V(((w+r)*sin(angle),-(d+r)*cos(angle),0))
        shell = Solid()
        shell.loft([[at(i/32,v,-.36) for i in range(32)] for v in (0,.5,1)],['dark','dark'])
        shell.plates(at,spec['rows'],spec['lace'],'lit',True)
        self.articulated('Do','Spine1',shell)

    def gorget(self):
        collar = Solid()
        q = self.frame('Spine2')
        base = self.position('Neck')
        collar.profile(base,q@X,q@Y,[(-6,8.6,7.7),(-4,9,8.9),(-3,9.4,9.1),(-2,9,9),
                                      (-1,8.8,8.7),(1,8,8),(3,6,6)],
                       ['dark','wine','dark','crimson','lacquer','lit'])
        collar.ring(base+q@V((0,-9.4,-3.3)),q@X,q@Z,1.62,.46,'crimson')
        self.articulated('Gorget','Spine2',collar)

    def trousers_volume(self, side):
        top,knee = (self.position(side+n) for n in ('UpLeg','Leg'))
        spec = self.who['limbs']
        # Gather the hakama inside the obi before it billows over the knee.
        top = self.position('Hips').lerp(top,.46)
        leg = Solid()
        size, length = spec['thigh'], (knee-top).length
        u,v = axes(knee-top,self.frame(side+'UpLeg')@X)
        leg.profile(top,u,v,[(length*t,size*w,size*w*1.06) for t,w in
                    ((-.08,.38),(.04,.55),(.38,.85),(.72,.94),(.98,.85),(1.13,.62),(1.19,.34))],
                    lambda i,j: 'dark' if j in (0,6,11) or i==4 else 'cloth',n=16)
        return leg

    def leg(self, side, leg):
        knee,ankle = self.position(side+'Leg'),self.position(side+'Foot')
        spec = self.who['limbs']
        self.articulated(side+' hakama',side+'UpLeg',leg)
        shin = Solid()
        u,v = axes(ankle-knee,self.frame(side+'Leg')@X)
        size, length = spec['shin'], (ankle-knee).length
        shin.profile(knee,u,v,[(length*t,size*w,size*w*1.1) for t,w in
                     ((.02,.79),(.13,1),(.15,1.04),(.23,1.02),(.25,.97),(.48,.89),
                      (.5,.89),(.83,.69),(.85,.76),(.93,.8),(.95,.72),(1.08,.64))],
                     lambda i,j: ('dark','rose','crimson','seam','lacquer','dark','lacquer',
                                  'seam','sole','lit','dark')[i] if j!=2 or i not in (4,5,6) else 'lit',bevel=.49)
        self.articulated(side+' suneate',side+'Leg',shin)

    def hinges(self, legs):
        """In each tasset's angular sector find the tangent that clears both thighs.
        Sample the actual hakama, including the inward thigh on a crossed step.
        """
        spec = self.who['tassets']
        count = spec['count']
        hip, inv = self.position('Hips'), self.frame('Hips').inverted()
        angles = [.32]*count
        for leg in legs.values():
            for vertex in leg.vertices:
                p = inv@(vertex-hip)
                radius = hypot(p.x,p.y)
                reach, drop = radius-10.8, -p.z-1.2
                if reach<-.9 or drop>spec['length']+2:
                    continue
                elevation = atan2(reach+1.3,max(4,drop+1.5))
                sector = atan2(p.x,-p.y)*count/tau
                # A vertex near the joint can push both adjacent lames.
                for k in range(round(sector)-1,round(sector)+2):
                    margin = max(0,abs(sector-k)-.5)*tau/count*radius
                    angle = min(1.36,elevation)*max(0,min(1,1.6-margin*.42))
                    angles[k%count] = max(angles[k%count],angle)
        # Compress the soft folds inside the rigid skirt at the waist. The
        # allowance fades beyond the rim so the knee keeps its full silhouette.
        for leg in legs.values():
            for i,vertex in enumerate(leg.vertices):
                p = inv@(vertex-hip)
                radius = hypot(p.x,p.y)
                if radius<9:
                    continue
                angle = angles[round(atan2(p.x,-p.y)*count/tau)%count]
                reach, drop = radius-10.8, -p.z-1.2
                along = reach*sin(angle)+drop*cos(angle)
                inset = reach*cos(angle)-drop*sin(angle)+1.2
                if inset>0 and along<spec['length']+2:
                    normal = V((p.x/radius,p.y/radius,0))*cos(angle)+Z*sin(angle)
                    weight = min(1,(spec['length']+2-along)/2)
                    leg.vertices[i] -= inv.inverted()@normal*(weight*min(inset,2.25))
        return angles

    def skirt(self, spec):
        hip, q = self.position('Hips'), self.frame('Hips')
        skirt = Solid()
        count = spec['count']
        for i in range(count):
            angle = tau*i/count
            swing = self.angles[i]
            def panel(u,v,r):
                a = angle+(u-.5)*tau/count*.96
                length = v*spec['length']
                return hip+q@(radial(a)*(10.8+r+length*sin(swing))-Z*(1.2+length*cos(swing)))
            skirt.plates(panel,spec['rows'],spec['lace'])
        self.articulated('Kusazuri','Hips',skirt)

    def girdle(self, spec, travel, speed, spin, wind, draw):
        hip, q = self.position('Hips'), self.frame('Hips')
        a = spec['knot']
        out, up = q@radial(a), q@Z
        knot = hip+out*13.15-up*1.2
        root = knot+travel
        # Use the hinge under the knot, even when the knot is off centre.
        count = self.who.get('tassets',{}).get('count',1)
        swing = self.angles[round(a*count/tau)%count] if self.angles else .31
        # Let the free end trail laterally when a high knee raises the panel.
        hang = (out*sin(swing)-up*cos(swing)+q@Y*max(0,swing-.55)).normalized()
        guide = [root+hang*(i*spec['drop']/6) for i in range(7)]
        chain = self.solve('Tassel',guide,V((0,.07*wind+.34*speed+.22*spin,-.13+.16*speed+.2*spin)),
                           .32,.69,(),4,6)
        if not draw:
            return
        belt = Solid()
        for h in (-.63,.87):
            path = [hip+q@(radial(tau*i/96)*10.98+Z*(h-.55*cos(tau*i/96-a))) for i in range(96)]
            belt.cord(path,spec['width']/2,lambda i,j: 'wine' if (i*3+j)%10<2 else 'crimson',loop=True)
        belt.ring(knot,out.cross(up),up,1.46,.68,'crimson')
        belt.cord([knot-up*1.6,knot+out*.69,knot+up*1.6],.76,'wine')
        self.articulated('Obi','Hips',belt)
        drop = Solid()
        # Keep the hanging cord on the outside of the plates during acceleration.
        normal = out*cos(swing)+up*sin(swing)
        path = [p-travel+normal*max(0,(g-p).dot(normal)+1.8*i/6) for i,(p,g) in enumerate(zip(chain,guide))]
        # The tassel lies on the deck when he kneels, not in it.
        sunk = 3.4-(path[-1].z+min(0,(path[-1]-path[-3]).normalized().z)*6.4)
        if sunk>0:
            path = [p+Z*(sunk*i/6) for i,p in enumerate(path)]
        drop.cord(smooth(path),.61,'crimson')
        u,v = axes(path[-1]-path[-3],out)
        drop.profile(path[-1],u,v,[(-1.44,1.1,1.1),(-.4,1.54,1.54),(.74,1.4,1.4),(1.1,1,1),(6.4,2.6,2.6)],
                     lambda i,j: ('wine','crimson','dark','wine' if j%4==0 else 'crimson')[i])
        self.articulated('Tassel','Hips',drop)

    def shoulder(self, side, spec):
        # Anchor on UpperArm. Let a raised arm lift the lower rim, without
        # transferring the full humeral roll to a plate tied to the collar.
        shoulder = self.position(side+'Arm')
        along = (self.position(side+'ForeArm')-shoulder).normalized()
        q = self.frame('Spine2')
        sign = -1 if side=='Right' else 1
        out = q@X*sign
        down = (along*.38-q@Z*.62).normalized()
        axis = down.cross(out).normalized()
        normal = axis.cross(down)
        center = shoulder+out*6.2-down*5.8
        # Stagger the sword and leading shoulders along the chest, in local space.
        center -= q@Y*(4.5*sign)
        def at(u,v,r):
            # Return the front edge around the deltoid. Its laces are readable
            # from the opposite side as well as on the sword arm.
            angle = (u-.5)*3.6+sign*.68
            radius = spec['radius']*(.78+.28*v)+r
            return (center+down*(spec['length']*v+1.15*(1-cos(angle)))+
                    (normal*cos(angle)+axis*sin(angle))*radius)
        plate = Solid()
        plate.profile(center+down*2.5,normal,axis,
                      [(-4,2.3,2.3),(-3,4.7,4.7),(-1.35,5.7,5.7),(2,5.6,5.6)],
                      ['lit','lacquer','dark'])
        plate.plates(at,spec['rows'],spec['lace'])
        self.articulated(side+' sode',side+'Arm',plate)

    def grip(self, side):
        bone = side+'Hand'
        turn = (self.rig.matrix_world @ self.bone(bone).matrix).to_quaternion()
        return self.position(bone)+turn@V((0,2.15,.65))

    def clear(self, held):
        """Tip a weapon up until it rests on the deck. Returns the way its haft points.
        A yaw around Z cannot change the deck clearance. Test the actual
        forged vertices, including the outside corners of both striking faces.
        """
        height = self.grip(held.side).z
        direction = 1 if cos(radians(held.aim))>=0 else -1
        for _ in range(91):
            s,c = sin(radians(held.aim)),cos(radians(held.aim))
            if height+min(p.x*s+p.z*c for p in held.solid.vertices)>=.6*self.ink:
                break
            held.aim += direction
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))

    def arms(self):
        # The haft in each hand, by side. The left one may share the right one's.
        hafts = {h.side:self.clear(h) for h in self.held if h.at=='hand' and h.solid}
        blade = hafts.get('Right')
        held = self.grip('Right')
        for side in SIDES:
            if self.who.get('sode'):
                self.shoulder(side,self.who['sode'])
            if self.soft.get('sleeves'):
                self.arm(side)
                continue
            arm = side+'Arm'
            fore = side+'ForeArm'
            top,elbow = self.position(arm),self.position(fore)
            if self.who.get('sode'):
                side_sign = -1 if side=='Right' else 1
                pad = self.frame('Spine2')@V((4.9,-3,0))*side_sign
                top += pad
                elbow += pad*.63
            hand = self.grip(side)
            haft = hafts.get(side)
            if side=='Left' and blade and not haft and (hand-held).length<self.who.get('two_hands',12):
                # He takes the haft where his hand is nearest to it.
                near, far = self.held[0].spec.get('hold',(7.25,7.25))
                hand, haft = held+blade*max(near,min(far,(hand-held).dot(blade))), blade
            sleeve = Solid()
            width = self.who['limbs']['sleeve']
            u,v = axes(elbow-top,self.frame(arm)@Y)
            sleeve.profile(top,u,v,[((elbow-top).length*t,r*width,r*width) for t,r in
                           ((-.42,.54),(-.15,1),(.34,1.1),(.86,1.03),(1,.91),(1.21,.62))],
                           ['lit','cloth','dark','cloth','dark'])
            self.articulated(side+' sleeve',arm,sleeve)
            kote = Solid()
            u,v = axes(hand-elbow,self.frame(fore)@Y)
            width = self.who['limbs']['forearm']
            kote.profile(elbow,u,v,[((hand-elbow).length*t,r*width,r*width) for t,r in
                         ((-.13,.63),(.05,1),(.12,1.08),(.19,1.08),(.21,1),(.67,.74),(.69,.78),(.81,.8),(.87,.61))],
                         ['dark','lit','guard','seam','lacquer','seam','sole','dark'],bevel=.58)
            self.articulated(side+' kote',fore,kote)
            if not haft:
                self.empty_hand(side,hand,(hand-elbow).normalized())
                continue
            glove = Solid()
            u,v = axes(haft,hand-elbow)
            glove.profile(hand,u,v,[(-3,2,2),(-2.3,3.2,3),(-1,3.3,3.3),(1.7,3.1,3.3),(2.9,2,2.4)],
                          ['lit','dark','lacquer','dark'],bevel=.63)
            self.articulated(side+' gauntlet',side+'Hand',glove).hide_render = False
            if side+' fist' in self.parts:
                self.parts[side+' fist'].hide_render = True

    def empty_hand(self, side, hand, along):
        """The closed fist of a hand that holds nothing."""
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = (back-along*back.dot(along)).normalized()
        thumb = along.cross(back)*(1 if side=='Left' else -1)
        size = self.who['limbs'].get('forearm',4.4)/4.4
        fist = Solid()
        fist.vertices = [hand+(along*p.x+back*p.y+thumb*p.z)*size for p in self.knuckles.vertices]
        fist.faces, fist.colors = self.knuckles.faces, self.knuckles.colors
        for name, solid in ((side+' gauntlet',None),(side+' fist',fist)):
            if solid:
                self.articulated(name,side+'Hand',solid)
            if name in self.parts:
                self.parts[name].hide_render = solid is None

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed,spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = sin(frame*.21)+.4*sin(frame*.49)
        legs = {side:self.trousers_volume(side) for side in SIDES}
        self.angles = self.hinges(legs) if self.who.get('tassets') else []
        if self.who.get('belt'):
            self.girdle(self.who['belt'],travel,speed,spin,wind,draw)
        if self.soft or self.who.get('tails') or self.who.get('locks'):
            self.cloth(frame,travel,cuffs,wind,speed,spin,draw)
        if not draw:
            return
        if self.who.get('trunk'):
            self.cuirass(self.who['trunk'])
        if self.who.get('throat'):
            self.gorget()
        if self.who.get('tassets'):
            self.skirt(self.who['tassets'])
        for side in SIDES:
            self.leg(side,legs[side])
        self.arms()
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x > -.28  # Both eyes naturally disappear behind the shikoro.
        eye = -3 if (q@X).x>=0 else 3
        self.eye = (self.position('Head')+q@(self.skull+V((eye,-8.8,6.7))))*.001

    def cloth(self, frame, travel, cuffs, wind, speed, spin, draw):
        hip = self.position('Hips')
        limbs = [tuple(self.position(side+n)+travel for n in ('UpLeg','Leg','Foot')) for side in SIDES]
        bodies = [c for top,knee,foot in limbs for c in ((top,knee,6.0),(knee,foot,5))]
        self.dye = self.soft.get('dye',{})
        if self.soft.get('robe'):
            near = int(cuffs[1].x<cuffs[0].x)
            depth = [(hip.x+(-9 if j==near else 9),)*2 for j in (0,1)]
            self.coat(hip+travel,travel,limbs,depth,near,frame,wind,speed,spin,self.solve,draw)
        if self.soft.get('gown'):
            gown(self,self.soft['gown'],frame,travel,wind,speed,spin,draw)
        if draw and self.soft.get('torso'):
            self.torso()
            self.neck()
        if draw and self.soft.get('sash'):
            self.sash(hip)
        q = self.frame('Head')
        base = self.position('Head')+q@self.skull+travel
        for i,(a,b,w) in enumerate(self.who.get('locks',())):
            guide = [base+q@V(a).lerp(V(b),j/4) for j in range(5)]
            path = self.solve('Lock '+str(i),guide,V((0,.25+speed*.4,wind*.2)),.36,.62)
            if draw:
                lock = Solid()
                lock.cord([p-travel for p in path],[w,w,w*.85,w*.48,.07],'hair')
                self.articulated('Lock '+str(i),'Head',lock)
        for spec in self.who.get('tails',()):
            self.dye = {**self.soft.get('dye',{}),**spec.get('dye',{})}
            spot = base if spec['root']=='Head' else self.position(spec['root'])+travel
            self.tail({**spec,'depth':spot.x-travel.x,'way':1 if (q@Y).y>0 else -1},
                      spot,travel,bodies,frame,wind,speed,spin,draw)
        self.dye = self.soft.get('dye',{})

