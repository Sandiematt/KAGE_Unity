"""What Moro's costume is made with: skin and cloth painted from their own relief, trunk, legs and the small arm, and a stud. Taken from gonryu_parts.py on the day he
was designed, and his own since: a change to Gonryu's sleeve doesn't change his. What he wears is in moro_parts.py. Needs Blender."""
from math import cos, exp, pi, radians, sin, tau
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from wardrobe import axes
from characters.kasane_parts import KasaneCostume
from characters.kuroe_parts import keyed
from characters.raikon_parts import ARM, FOLDED, RaikonCostume, Shape, catmull, domes, eased_over, modelled

INNER, OUTER = .34, .74         # his ink: thin lines inside him, one strong contour round the whole of him
NOSE = [(2.6,0),(3.1,1.2),(3.8,2.1),(4.5,1.95),(5.6,1.1),(6.6,.45),(7.4,0)]
ANGLES = [0,.09,.19,.32,.5,.72,.98,1.25,1.55,1.9,2.3,2.72,pi]
ANGLES = ANGLES+[-a for a in ANGLES[-2:0:-1]]
WHITE = [(.27,5.05),(.44,5.75),(.74,6.35),(1.14,6.95),(1.08,5.95),(.84,5.15),(.52,4.75)]
RISES = [0,7.0,14.5,23,27.5,31,33]         # how high the sections of his trunk are over the first, mm
TORSO = [(37,25.6,7.6,5.4,-10,2.7),(28,29.4,6.4,2.4,-14,1.6),                                                             # the breast
         (11.5,19.2,2.3,1.9,0,1.25),(12,15.6,2.45,1.9,0,1.35),(12,11.8,2.5,2.0,0,1.35),(11,7.6,2.3,2.8,0,1.15),            # the belly
         (66,20.8,3.5,1.6,-34,1.5),(60,18.0,3.4,1.5,-34,1.5),(54,15.4,3.0,1.4,-34,1.3),                                   # the ribs under his arm
         (42,10.6,3.9,6.6,14,1.5),(26,14.4,2.0,6.6,6,1.0),(92,21.5,4.9,9.8,10,2.2),(108,10.6,5.2,7.4,0,1.3),               # his side and the broad back
         (150,26.4,5.8,5.8,0,1.6),(166,13.4,2.2,11.6,0,1.6),(128,19.0,5.2,8.2,-14,1.4)]
SKIRT = 14          # cords of the skirts of his coat


def stud(solid, p, out, r, paint='gold', flat=.62):
    """A gate stud: a round gold boss, lit from above."""
    u, v = axes(out,Z)
    stations = [(-.3,r*1.02),(.0,r*1.02),(flat*r*.45,r*.93),(flat*r*.8,r*.68),(flat*r,r*.34),(flat*r*1.04,.05)]
    if u.cross(v).dot(out)<0:
        v = -v
    middle = np.array(tuple(p))
    solid.toned(lambda: solid.profile(p,u,v,[(h,w,w) for h,w in stations],[paint]*5,n=14),
                lambda q: np.clip(((q-middle)[:,2]-.25*(q-middle)[:,1])/r*.75+.05,-1,1))


class Workshop(KasaneCostume):
    """gaiter() and wrapped() are what he wears on his shins and his small arm: moro_parts.py hands them over."""
    gaiter = wrapped = None

    def mesh(self, name, parent, vertices, faces, colors, line):
        """With the paints it uses and the ink alone, as Kasane's."""
        new = name not in self.parts
        ob = RaikonCostume.mesh(self,name,parent,vertices,faces,colors,line)
        if new:
            data = ob.data
            slots = np.empty(len(data.polygons),int)
            data.polygons.foreach_get('material_index',slots)
            used = sorted(set(slots.tolist()))
            data.materials.clear()
            for i in used:
                data.materials.append(self.materials[i])
            data.materials.append(self.materials[-1])
            data.polygons.foreach_set('material_index',np.array([used.index(i) for i in slots.tolist()]))
            data.update()
            if line and 'boot' not in name:
                ob.modifiers['Ink contour'].show_viewport = False
        return ob

    def rigid(self, name, parent, make, origin, turn, line=INNER):
        new = name not in self.parts
        made = []
        def once():
            made.append(make())
            return made[0]
        ob = super().rigid(name,parent,once,origin,turn,line)
        if new:
            self.wash(ob,getattr(made[0],'tones',None))
        ob.hide_render = False
        return ob

    def painted(self, name, parent, rings, paint, wash):
        """A skin over rings of points, painted by its relief."""
        if name not in self.models:
            model = self.models[name] = Shape()
            model.toned(lambda: model.loft([[V(p) for p in ring] for ring in rings],paint if callable(paint) else lambda i,j: paint),wash)
        ob = self.lay(name,parent,self.on_deck(np.asarray(rings,float).reshape(-1,3).copy(),.6),self.models[name])
        ob.hide_render = False
        return ob

    def capsules_of(self, travel, more=0.):
        size = self.who['limbs']['thigh']
        out = []
        for top,knee,ankle in self.legs_now.values():
            out += [(top.lerp(knee,.12)+travel,knee+travel,size+more),(knee+travel,ankle+travel,size*.72+more)]
        return out

    def trunk(self):
        columns, rows = 120, 84
        k = np.linspace(0,6,rows)
        if 'trunk' not in self.weights:
            up, deg = np.interp(k,range(7),RISES)[:,None], np.arange(columns)[None,:]*360/columns
            round_ = np.interp(k,range(7),(9.4,9.0,9.4,11.2,11.4,8.6,6.0))[:,None]*tau/360
            high = np.zeros((rows,columns))
            for sign in (1,-1):
                x = ((sign*deg+180)%360-180)
                for form in TORSO:
                    high = np.maximum(high,domes((x-form[0])*round_,form[1]-up,[(0,0,*form[2:])]))
            high = eased_over(high,3)
            self.weights['trunk'] = high, modelled(high,1.2,.42,1.5)-.10
            # The kosode: two edges crossed over his breast, and folds that pull to the belt.
            cloth = domes(deg*.2,(33-up),[(d*.2,at,1.5,b,turn,h) for d,at,b,turn,h in ((20,20,8,22,.8),(48,18,9,10,.9),(80,16,9,4,.8),(112,18,9,-6,.8),(150,16,10,-4,.8),(188,16,10,4,.8),(226,18,9,8,.8),(262,16,9,-4,.8),(300,18,9,-10,.9),(336,20,8,-22,.8))],72.)
            cloth = eased_over(cloth,4)
            self.weights['robe'] = cloth, modelled(cloth,.6,.42,1.5)-.12
        if self.bare:
            high, wash = self.weights['trunk']
            self.painted('Trunk','Spine1',[self.wall([k[i]],np.arange(columns)*360/columns,high[i][None]-.4)[0] for i in range(rows)],'skin',wash)
        else:
            high, wash = self.weights['robe']
            self.painted('Robe','Spine1',[self.wall([k[i]],np.arange(columns)*360/columns,high[i][None]-.2)[0] for i in range(rows)],'cloth',wash)
        for name,shown in (('Trunk',self.bare),('Robe',not self.bare)):
            if name in self.parts:
                self.parts[name].hide_render = not shown
        # A neck like a post, that runs down into the shoulders.
        neck, head, q, chest = self.position('Neck'), self.position('Head'), self.frame('Head'), self.frame('Spine2')
        top = head+q@(self.skull+V((0,1.2,2.6)))
        count = 28
        stations = [(neck-chest@Z*3.4+chest@Y*.6,8.8,6.0),(neck-chest@Z*1.2+chest@Y*.6,7.6,6.2),(neck+chest@Z*.8+chest@Y*.5,6.3,6.0),(neck.lerp(top,.5),5.5,5.6),(neck.lerp(top,.8),5.3,5.4),(top,5.2,5.2),(top+q@Z*3,4.9,5.0)]
        rings = [[c+chest@V((w*sin(a),-d*cos(a),0)) for a in (tau*j/count for j in range(count))] for c,w,d in stations]
        cords = np.array([[.55*exp(-((abs((360*j/count+180)%360-180)-(38+9*i))/15)**2)-.35 for j in range(count)] for i in range(7)])
        self.painted('Throat','Neck',[[tuple(p) for p in ring] for ring in rings],'skin',cords)

    def leg(self, side):
        """Wide ochre hakama down to the knee, gathered under it into the greave."""
        top, knee, ankle = self.legs_now[side]
        limbs, hip = self.who['limbs'], self.position('Hips')
        thigh, shin = knee-top, ankle-knee
        size, on, down = limbs['thigh'], shin.normalized(), thigh.normalized()
        columns, rows = 108, 60
        line = np.array([tuple(p) for p in (hip.lerp(top,.7)-thigh*.02,top.lerp(knee,.25),top.lerp(knee,.55),top.lerp(knee,.84),knee.lerp(knee+(on-down)*2.6,.35),knee+on*3.6)])
        line = catmull(len(line),160)@line
        far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))])
        path = [V(tuple(np.interp(d,far,line[:,k]) for k in range(3))) for d in np.linspace(0,far[-1],rows)]
        across = self.frame('Hips')@X
        across = (across-down*across.dot(down)).normalized()
        if 'folds' not in self.weights:
            deg, t = np.arange(columns)[None,:]*360/columns, np.linspace(0,1,rows)[:,None]
            high = eased_over(domes(deg*.10,t*36,[(d*.10,at*36,a_*1.35,b_*1.15,turn,h*.85) for d,at,a_,b_,turn,h in FOLDED],36.),7)*np.clip((1.02-t)*9,0,1)
            self.weights['folds'] = high, modelled(high,.5,.6,1.5)-.10
        high, wash = self.weights['folds']
        wide = [(0,.86),(.16,.94),(.33,1.0),(.5,1.04),(.68,1.10),(.82,1.16),(.92,1.08),(1,.76)]
        rings = []
        for i,p in enumerate(path):
            axis = (path[min(rows-1,i+1)]-path[max(0,i-1)]).normalized()
            u = (across-axis*across.dot(axis)).normalized()
            v, r = axis.cross(u), size*keyed(wide,i/(rows-1))[0]
            rings.append([p+(u*cos(a)+v*sin(a))*(r-.8+high[i,j]) for j,a in enumerate(tau*j/columns for j in range(columns))])
        self.painted(side+' hakama',side+'UpLeg',[[tuple(p) for p in r] for r in rings],'cloth',wash)
        fore = self.frame(side+'Leg')@-Y
        fore = down-on*down.dot(on) if (down-on*down.dot(on)).length>.25 else fore
        fore = (fore-on*fore.dot(on)).normalized()
        self.rigid(side+' greave',side+'Leg',lambda: self.gaiter(limbs['shin'],shin.length*.90),knee+on*1.6,((-fore).cross(-on),-fore,-on))

    def arm(self, side):
        shoulder, elbow, hand, haft = self.arms_now[side]
        upper, fore = elbow-shoulder, hand-elbow
        up, low = upper.normalized(), fore.normalized()
        q = self.frame('Spine2')
        inner = low-up*low.dot(up)
        inner = inner.normalized() if inner.length>.12 else ((q@-Y)-up*(q@-Y).dot(up)).normalized()
        out = up.cross(inner).normalized()
        bend = up.lerp(low,.5).normalized()
        columns, stations = 64, [-.22+1.17*i/38 for i in range(39)]
        if 'arm' not in self.weights:
            deg, t = np.arange(columns)[None,:]*360/columns, np.array(stations)[:,None]
            high = domes(deg*.092,t*20,[(d*.092,at*20,a_*1.6,b_*1.5,turn,h*1.65) for d,at,a_,b_,turn,h in ARM],360*.092)
            self.weights['arm'] = high, modelled(high,.46,.6,1.35)-.10
            fold = domes(deg*.10,t*20,[((d%360)*.10,at*20,1.6,5.5,turn,.95) for d,at,turn in ((0,.3,30),(50,.55,24),(100,.35,-20),(150,.6,-26),(205,.3,20),(255,.55,-18),(310,.42,22))],36.)
            fold = eased_over(fold,3)
            self.weights['cuffs'] = fold, modelled(fold,.6,.6,1.6)-.10
        high, wash = self.weights['arm'] if self.bare else self.weights['cuffs']
        table = [(-.22,4.2),(0,5.5),(.3,5.3),(.6,4.8),(.95,4.2)] if self.bare else [(-.22,3.8),(0,5.0),(.3,5.0),(.6,4.9),(.86,4.7),(.95,4.2)]
        rings = []
        level = lambda axis: (inner-axis*inner.dot(axis)).normalized() if (inner-axis*inner.dot(axis)).length>.1 else inner
        for i,t in enumerate(stations):
            r = keyed(table,t)[0]
            rings.append([shoulder+upper*t+(inner*cos(a)+out*sin(a))*(r+high[i,j]) for j,a in enumerate(tau*j/columns for j in range(columns))])
        for centre,axis,r,keep in ((elbow,bend,4.0,.7),(elbow+low*2.2,low,4.2,.4),(elbow+low*4,low,3.7,.1)):
            v = level(axis)
            rings.append([centre+(v*cos(a)+out*sin(a))*(r+high[-1][j]*keep) for j,a in enumerate(tau*j/columns for j in range(columns))])
        wash = np.concatenate([wash,wash[-1:]*.7,wash[-1:]*.3-.2,wash[-1:]*0-.6])
        shown, other = (' arm',' sleeve') if self.bare else (' sleeve',' arm')
        self.painted(side+shown,side+'Arm',[[tuple(p) for p in r] for r in rings],'skin' if self.bare else 'cloth',wash)
        if side+other in self.parts:
            self.parts[side+other].hide_render = True
        u, v = axes(fore,out)
        long = fore.length-4.7
        self.rigid(side+' vambrace',side+'ForeArm',lambda: self.wrapped(self.who['limbs']['forearm'],14.),elbow+low*1.6,(u,v,low*(max(4,long-1.6)/14.)))
        RaikonCostume.hand(self,side,elbow,hand,haft,low)
