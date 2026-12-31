"""Belfry. Bare feet, trousers like two bells, sleeves like two more, and one braid that is always a beat behind.

Its clips may carry a `plan`, the tracks of kage_climb_parts.py, over the takes: hips, ankles and hands in rig mm, forward of the pivot and up from the deck. A
hand that goes to the deck opens and lies flat on it. sink: mm the hips go down over feet that stay, for a walk or a run in a crouch.

  plants     [(from, to, side, forward)]: the times of the clip in which the ball of that foot stands on one spot, mm ahead of the pivot, whatever the take's hips do
             over it. side None: the hips themselves are over that spot, for the time the hands carry the body. Between two of them the picture goes over from the one to
             the other. With a fifth value the spot goes to there meanwhile: the game carries the fighter past it (OrderDancerMoves)
  stands_on  the side whose foot is on the deck all through, where the plan takes the take's own lowest foot off it
  touches    [(side, from, to)]: the hand is flat on the boards, though the take's arm is too short for it. The sleeve hides how long the arm gets
  lifts_foot [(side, from, to, mm)]: a step the take does not have
"""
from math import cos, pi, sin, tau

import bpy
from mathutils import Vector as V

from characters.kage_climb_parts import Climber
from characters.order_guard_parts import veil
from characters.order_stalker_parts import StalkerCostume
from costume import X, Y, Z, smooth
from parts import Solid
from wardrobe import SIDES, ArmorCostume

NEAR, FAR = -12., 9.        # how near the camera each hand is, mm
DECK = 7.5                  # a hand lower than this lies on the boards


def scalp():
    """Black hair drawn back hard to the crown, a band of bone linen over the brow, a knob where the braid is bound."""
    hair = Solid()
    hair.profile(V(),X,Y,[(8.2,7.9,8.9,.7),(9.2,8.3,9.3,.6),(12.2,8,9.2,.2),(14.6,6.5,7.9,-.4),(16.4,4.2,5.4,-1.2),(17.2,1.2,1.8,-1.8)],
                 lambda i,j: 'lit' if j%7==3 and 0<i<4 else 'lacquer',n=28)
    hair.profile(V(),X,Y,[(8.3,8.5,9.6,.7),(8.6,8.9,10,.7),(10.5,8.8,9.9,.6),(10.8,8.3,9.4,.6)],['bone','bone','boneshade'],n=28)
    return hair


def bare_foot():
    """A bare foot: heel, arch, ball and five toes. Its sole is where the boot's was."""
    foot = Solid()
    rings = []
    for y,w,top,low in ((4.6,1.2,-2.2,-4.3),(3.9,2.2,-.6,-5.2),(2,2.6,1.6,-5.4),(-.5,2.7,1.9,-5.3),(-3,2.8,.2,-5),(-5.6,3.2,-1.6,-5),(-7.6,3.5,-2.6,-5.4),(-9,3.2,-3.2,-5.3)):
        mid, half = (top+low)/2, (top-low)/2
        rings.append([V((w*cos(a),y,mid+half*sin(a)*(1 if sin(a)>0 else .98))) for a in (tau*k/16 for k in range(16))])
    foot.loft(rings,lambda i,j: 'crease' if 9<j<15 else 'skinlit' if 2<j<6 and i in (2,3,4,5) else 'skin')
    for k,(x,r,out) in enumerate(((-2.4,1.25,2.6),(-1,.98,2.7),(.25,.92,2.4),(1.45,.86,2),(2.55,.8,1.5))):
        foot.cord([V((x,-8.2,-4.1)),V((x*1.06,-8.6-out*.5,-3.95)),V((x*1.08,-8.6-out,-4.45))],[r,r,r*.72],'skin',n=8)
    foot.cord([V((0,.3,-.5)),V((0,.2,1.8)),V((0,.1,3.6))],[2.7,2.45,2.4],'skin',n=14)
    return foot


def open_hand():
    """An open hand. +X out of the wrist, +Z the thumb side, +Y its back."""
    hand = Solid()
    hand.profile(V(),Y,Z,[(-2.2,1.5,1.7),(-.6,1.5,2.4),(2.2,1.35,2.9),(3.6,1,2.7)],['skin','skin','skin'],n=14)
    for i,long in enumerate((3.4,4.3,4.4,3.7)):
        z = -2.1+i*1.4
        hand.cord([V((2.8,.1,z)),V((3.4+long*.5,-.1,z*1.14)),V((3.2+long,-.9,z*1.2))],[.95,.86,.6],'skin',n=8)
    hand.cord([V((-.4,-.2,2)),V((1.4,-.6,3.8)),V((3.2,-1,4.5))],[1.05,.95,.68],'skin',n=8)
    return hand


def across(axis):
    """The side of a hanging tube that is its underside, and the one across from it: a sleeve bellies down, whichever way the limb points."""
    steep = abs(axis.z)
    low = -Z*(1-steep)+Y*(.15+steep)
    low = low-axis*low.dot(axis)
    low = low.normalized() if low.length>.05 else axis.orthogonal().normalized()
    return low, axis.cross(low).normalized()


class DancerCostume(ArmorCostume):
    fresh, swing, limb, flat_foot, reach, lead = (Climber.fresh,Climber.swing,Climber.limb,Climber.flat_foot,Climber.reach,Climber.hold)
    crouch = StalkerCostume.crouch
    load, time = None, 0

    def palm(self, side):
        return super().grip(side)

    def hold(self, plan, t, cuffs):
        if self.clip.get('sink'):
            self.crouch(self.clip['sink'])
        return self.lead(plan,t,cuffs)

    def stand(self, plants, t):
        """The rig goes to where the foot that carries him stays on its spot."""
        def shift(plant, now):
            begins, ends, side, ahead = plant[:4]
            if len(plant)>4:
                ahead += (plant[4]-ahead)*max(0,min(1,(now-begins)/(ends-begins)))
            at = self.position('Hips') if side is None else self.position(side+'ToeBase')
            return -ahead-at.y
        k = max((i for i,p in enumerate(plants) if p[0]<=t),default=0)
        by = shift(plants[k],t)
        if t>plants[k][1] and k+1<len(plants):
            u = (t-plants[k][1])/(plants[k+1][0]-plants[k][1])
            by += (shift(plants[k+1],t)-by)*u*u*(3-2*u)
        self.rig.location.y += by/1000
        self.fresh()
        if self.clip.get('stands_on'):
            boot = self.parts[self.clip['stands_on']+' boot'].evaluated_get(bpy.context.evaluated_depsgraph_get())
            self.rig.location.z -= min((boot.matrix_world@v.co).z for v in boot.data.vertices)
            self.fresh()
        for side,a,b,mm in self.clip.get('lifts_foot',()):
            if a<t<b:
                at = self.position(side+'Foot')
                self.limb([side+n for n in ('UpLeg','Leg','Foot')],at+Z*(mm*sin(pi*(t-a)/(b-a))),V((-.1 if side=='Right' else .1,-1,.35)))

    def step(self, frame, travel, cuffs, draw):
        self.time = frame
        if self.clip.get('plants'):
            self.stand(self.clip['plants'],frame)
            _, _, cuffs = self.measure()
            travel = V()        # the picture is the ground now
        if self.clip.get('plan'):
            cuffs = self.hold(self.clip['plan'],frame,cuffs)
        super().step(frame,travel,cuffs,draw)
        if draw and frame<self.clip.get('wake',0):
            self.eyes.hide_render = True
            self.eye_facing = False

    def articulated(self, name, parent, solid, line=.6):
        """Nothing goes through the deck."""
        solid.vertices = [V((p.x,p.y,max(.35,p.z))) for p in solid.vertices]
        return super().articulated(name,parent,solid,line)

    # ---- a tube of cloth --------------------------------------------------
    def bag(self, path, stations, tone, n=24, folds=0.):
        """A loose tube over a path of points. stations: (place along the path 0 to its last index, radius, how far it hangs, mm)."""
        solid, rings = Solid(), []
        count = len(path)-1

        def at(t):
            t = max(0,min(count,t))
            i = min(count-1,int(t))
            return path[i].lerp(path[i+1],t-i)
        for k,(t,r,hang) in enumerate(stations):
            axis = (at(t+.12)-at(t-.12)).normalized()
            low, side = across(axis)
            c = at(t)+low*hang*(1-axis.z*axis.z)**.5
            rings.append([c+(low*cos(a)*(1.06 if cos(a)>0 else .96)+side*sin(a))*r*(1+folds*sin(5*a+k*.55)*min(1,r/6)) for a in (tau*j/n for j in range(n))])
        solid.loft(rings,tone)
        return solid

    # ---- legs -------------------------------------------------------------
    def trousers_volume(self, side):
        return None

    def leg(self, side, leg):
        hip, top, knee, ankle = self.position('Hips'), self.position(side+'UpLeg'), self.position(side+'Leg'), self.position(side+'Foot')
        start = hip.lerp(top,.5)+(hip-knee).normalized()*1.5
        bend = knee+(knee-(top+ankle)/2)*.06
        path = [start,top.lerp(knee,.5),bend,knee.lerp(ankle,.5),ankle]
        # Narrow in the sash, then a bell: it is widest under the knee and is caught up over the ankle.
        rows = [(0,4.4,0),(.35,5.8,.3),(.8,7.1,.8),(1.3,8.1,1.4),(1.8,9,2),(2.3,10,2.7),(2.75,10.6,3.1),(3.05,9.8,3),(3.24,7,2),(3.34,3.6,.5),(3.36,2.5,0)]
        self.articulated(side+' trouser',side+'UpLeg',self.bag(path,rows,
                         lambda i,j: 'seam' if i==9 else 'fold' if j in (0,1,23) else 'lit' if j%8==5 and i in (2,3,4,5,6) else 'fold' if j%8==1 else 'cloth',folds=.055))
        wrap = Solid()
        u, v = across((ankle-knee).normalized())
        long = (ankle-knee).length
        spans = []
        for i in range(4):
            t = .62+i*.085
            spans += [(long*t,2.62-.05*i,2.62-.05*i),(long*(t+.02),2.95-.05*i,2.95-.05*i),(long*(t+.075),2.95-.05*i,2.95-.05*i)]
        wrap.profile(knee,u,v,spans,lambda i,j: 'boneshade' if i%3!=1 else 'bone',n=16)
        self.articulated(side+' ankle linen',side+'Leg',wrap)
        # Three bells on a cord round the ankle, open mouths, nothing in them.
        bells = Solid()
        q = self.frame(side+'Leg')
        axis = (ankle-knee).normalized()
        out = [q@d for d in (V((-1,-.25,0)),V((-.45,-1,0)),V((.8,-.7,0)),V((-.7,.85,0)))]
        for d in out:
            d = (d-axis*d.dot(axis)).normalized()
            c = ankle-axis*1.6+d*3.5
            s = axis.cross(d)
            bells.profile(c,d,s,[(-1.7,.5,.5),(-1.3,1.15,1.15),(.3,1.45,1.45),(1.5,1.9,1.9),(1.6,1.3,1.3),(.4,.9,.9)] if d.cross(s).dot(axis)>0 else
                          [(1.7,.5,.5),(1.3,1.15,1.15),(-.3,1.45,1.45),(-1.5,1.9,1.9),(-1.6,1.3,1.3),(-.4,.9,.9)],['silver','silvermid','guard','seam','seam'],n=10)
        self.articulated(side+' bells',side+'Leg',bells)

    # ---- arms -------------------------------------------------------------
    def grip(self, side):
        p = super().grip(side)
        if not getattr(self,'falls',False):
            p.x = min(p.x,NEAR) if side=='Right' else max(p.x,FAR)
            for who,a,b in self.clip.get('touches',()):
                if who==side:
                    p.z += (3.2-p.z)*max(0,min(1,(self.time-a)/1.5+1,(b-self.time)/1.5+1))
            p.z = max(p.z,3)
        return p

    def anchors(self):
        return dict(handR=self.grip('Right')*.001,handL=self.grip('Left')*.001)

    def arms(self):
        for side in SIDES:
            shoulder, elbow, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
            shoulder = shoulder.lerp(self.position('Neck'),.12)
            along = (hand-elbow).normalized()
            wrist = hand-along*3.4
            path = [shoulder,shoulder.lerp(elbow,.55),elbow,elbow.lerp(wrist,.55),wrist]
            rows = [(-.0,3.2,0),(.25,4,0),(.9,4.3,.4),(1.6,4.9,1.2),(2.2,5.8,2.4),(2.8,6.9,4),(3.3,7.4,5),(3.65,6.6,4.6),(3.88,4,2),(3.96,2.1,.1),(4,1.9,0)]
            self.articulated(side+' sleeve',side+'Arm',self.bag(path,rows,
                             lambda i,j: 'boneshade' if j in (0,1,2,21,22,23) or i>=8 else 'fold2' if j%6==4 and i in (3,4,5,6) else 'bone',folds=.05))
            tie = Solid()
            u, v = across(along)
            tie.profile(wrist-along*.3,u,v,[(-1.3,2.1,2.1),(-1,2.6,2.6),(.6,2.6,2.6),(.9,2.1,2.1)],['lacquer','guard','lacquer'],n=14)
            self.articulated(side+' cuff',side+'ForeArm',tie)
            # On the boards the hand lies flat, its fingers away from the body.
            down = max(0,min(1,(DECK+2-hand.z)/3)) if not getattr(self,'falls',False) else 0
            back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
            if down:
                flat = V((along.x,along.y,0))
                flat = flat.normalized() if flat.length>.15 else -Y
                along, back = along.lerp(flat,down).normalized(), back.lerp(Z,down)
            back = back-along*back.dot(along)
            back = back.normalized() if back.length>.05 else along.orthogonal().normalized()
            thumb = along.cross(back)*(1 if side=='Left' else -1)
            fingers = Solid()
            fingers.vertices = [hand-along*1.2+(along*p.x+back*p.y+thumb*p.z)*1.12 for p in self.knuckles.vertices]
            fingers.faces, fingers.colors = self.knuckles.faces, self.knuckles.colors
            self.articulated(side+' hand',side+'Hand',fingers)

    # ---- trunk ------------------------------------------------------------
    def cuirass(self, spec):
        hip, low, mid, high, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        qh, qc = self.frame('Hips'), self.frame('Spine2')
        rows = [(hip+qh@V((0,0,-1)),qh,6.2,5.6),(hip.lerp(low,.7),qh,6.1,5.2),(low.lerp(mid,.7),qh.slerp(qc,.45),6.2,5.1),(mid.lerp(high,.7),qc,7.4,5.9),
                (high.lerp(neck,.35),qc,8.1,6.2),(high.lerp(neck,.72),qc,6.9,5.4),(neck+qc@V((0,0,.6)),qc,3.9,3.7)]
        vest, n = Solid(), 32
        vest.loft([[c+q@V((w*sin(tau*j/n),-d*cos(tau*j/n),0)) for j in range(n)] for c,q,w,d in rows],
                  # one lapel over the other, edged in bone
                  lambda i,j: 'bone' if j==(30+i*1)%n and i>1 else 'lit' if j in (9,10,22) and i<5 else 'fold' if j in (6,16,17,26) else 'cloth')
        self.articulated('Vest','Spine1',vest)
        sash = Solid()
        up = (mid-hip).normalized()
        q = qh.slerp(qc,.15)
        base = hip+up*1.2
        sash.profile(base,q@X,q@Y,[(-3.6,6.6,6.1),(-3,7.6,7),(-.6,7.7,7.1),(-.3,7.2,6.6),(0,7.8,7.2),(2.6,7.6,7),(3.2,6.6,6)],['dark','guard','seam','seam','silvermid','dark'],n=28)
        self.articulated('Sash','Hips',sash)

    def gorget(self):
        q, head = self.frame('Spine2'), self.frame('Head')
        base, top = self.position('Neck'), self.position('Head')+head@V((0,.8,5))
        neck = Solid()
        neck.cord([base-q@Z*2,base.lerp(top,.5)+q@Y*.4,top],[3.9,3.5,3.7],'skin',n=16)
        self.articulated('Throat','Neck',neck)

    # ---- the braid --------------------------------------------------------
    def cloth(self, frame, travel, cuffs, wind, speed, spin, draw):
        q = self.frame('Head')
        root = self.position('Head')+q@(self.skull+V((0,6.4,14.4)))
        out = q@V((0,.86,.5))
        n, long = 9, 37.
        # Out from the crown, and then it hangs.
        guide, p, way = [root], root, out
        for i in range(n):
            way = way.lerp(-Z+Y*.16,.42).normalized()
            p = p+way*(long/n)
            guide.append(V((p.x,p.y,max(3,p.z))))
        path = self.solve('Braid',[p+travel for p in guide],V((0,.05*wind+.5*speed+.3*spin,.04*speed)),.2,.7,(),3,leash=26)
        if not draw:
            return
        path = smooth([p-travel for p in path])
        m = len(path)-1
        braid = Solid()
        for s in range(3):
            line = []
            for i,p in enumerate(path):
                a, b = path[max(0,i-1)], path[min(m,i+1)]
                axis = (b-a).normalized()
                u = X-axis*X.dot(axis)
                u = u.normalized() if u.length>.1 else axis.orthogonal().normalized()
                v = axis.cross(u)
                t, turn = i/m, i*1.02+s*tau/3
                r = 1.55*(1-.45*t)
                line.append(p+u*r*cos(turn)*.8+v*r*sin(turn))
            braid.cord(line,[2.15*(1-.42*i/m) for i in range(m+1)],lambda i,j,s=s: 'lit' if s==0 and j in (2,3) else 'lacquer',n=8)
        self.articulated('Braid','Head',braid)
        ties = Solid()
        for t,colour,r in ((.03,'mark',3.5),(.36,'bone',3.3),(.68,'bone',2.7)):
            i = t*m
            k = min(m-1,int(i))
            c, axis = path[k].lerp(path[k+1],i-k), (path[k+1]-path[k]).normalized()
            u = axis.orthogonal().normalized()
            ties.profile(c,u,axis.cross(u),[(-1.2,r*.8,r*.8),(-.8,r,r),(.8,r,r),(1.2,r*.8,r*.8)],[colour]*3,n=14)
        axis = (path[-1]-path[-3]).normalized()
        u = axis.orthogonal().normalized()
        ties.profile(path[-1],u,axis.cross(u),[(-.8,1.1,1.1),(0,2,2),(2.2,2.4,2.4),(4,3.1,3.1),(4.1,2.2,2.2),(2.4,1.5,1.5)],['silver','silvermid','guard','seam','seam'],n=16)
        self.articulated('Braid ties','Head',ties)
