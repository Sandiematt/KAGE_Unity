"""Hisame's models and costume: a wind-swept rain hood over a half mask, a short split jacket with a pointed capelet, wrapped
shins, a message tube, a long pale scarf, and an iron-ribbed fan in each hand. Needs Blender. Millimetres, upright: +X her
left, -Y ahead, +Z up. The face, the hands and the trunk's sections are Kuroe's (kuroe_parts.py).

More clip fields than moves.py has, read here. One value, or one per exposure:
  open  off_open   how far the right and the left fan are open, 0 folded to 1 spread. Exposures that hold one source
                   frame share one value, so nudge the frame (33, 33.2) where a fan opens during a hold
  sway             how fast the wind's waves run in a loop whose source is long. Without it they follow the source's frames
  roll  off_roll   degrees a fan is turned about its own handle: 0 shows its whole face, 90 its edge
"""
from math import cos, degrees, hypot, pi, radians, sin, sqrt, tau
from mathutils import Vector as V
from costume import X, Y, Z, smooth
from gown import evenly
from parts import Solid, radial
from wardrobe import SIDES, ArmorCostume
from characters import kuroe_parts
from characters.kuroe_parts import ANGLES, HEAD, KuroeCostume, keyed, leaf, scalp, skin

# ---- the fans ----------------------------------------------------------------------------------------------------
PIVOT, LEAF, RIM, POINT = 1.2, 10.5, 24.2, 25.8     # mm from the hand: the rivet, then from the rivet the leaf and the ribs' points
SPREAD = radians(146)
PLEATS = 20
PLEAT = RIM*SPREAD/PLEATS*1.07      # the width of one pleat of the leaf, at the rim
CUP = 2.6                           # how far the open leaf bows, so its edge is a crescent and never a line


def fan(spread=1., roll=0.):
    """An iron war fan. +X from the hand along its middle, its leaf in the XZ plane. The topology never changes."""
    model = Solid()
    wide = radians(3.2)+(SPREAD-radians(3.2))*spread
    turn, tilt = cos(radians(roll)), sin(radians(roll))
    deep = .5*sqrt(max(.05,PLEAT**2-(RIM*wide/PLEATS)**2))

    def at(r, a, y):
        """r from the rivet, a round from the middle, y off the leaf."""
        t = r/RIM
        y += spread*CUP*(t*t-.9*(a/SPREAD*2)**2*t)
        x, z = PIVOT+r*cos(a), r*sin(a)
        return V((x,y*turn-z*tilt,y*tilt+z*turn))

    # The leaf: pleats of dyed paper, thick enough to have an edge.
    bands = [(LEAF,'leafdeep'),(LEAF+1.6,'leaf'),(LEAF+6.4,'leafedge'),(LEAF+7.5,'leafdeep'),(RIM-1.3,'leafedge'),(RIM,None)]
    rings = []
    for i in range(PLEATS+1):
        a = wide*(i/PLEATS-.5)
        fold = deep if i%2 else -deep
        front = [at(r,a,fold*r/RIM-.16) for r,_ in bands]
        back = [at(r,a,fold*r/RIM+.16) for r,_ in bands[::-1]]
        rings.append(front+back)
    tones = [p for _,p in bands[:-1]]
    n = len(bands)

    def paint(i, j):
        if j>=n-1:
            return 'leafedge' if j==n-1 else 'leafback'
        tone = tones[j]
        if i%2 and tone in ('leaf','leafdeep'):
            tone += 'shade'
        # Rain, slanting over the pleats.
        if j==3 and (i*2)%5==1:
            tone = 'leaf'
        return tone
    model.loft(rings,paint)

    def rib(a, start, end, half, thick, off, tones, taper=1.):
        """A bar from the rivet to its point."""
        rings = []
        for r,w in ((start,.8),(LEAF,1),(RIM-1.2,1),(RIM+.2,.95),(end,.12)):
            side = half*w*(taper+(1-taper)*r/RIM)/max(r,1.5)
            rings.append([at(r,a+side,off*r/RIM-thick),at(r,a+side,off*r/RIM+thick),at(r,a-side,off*r/RIM+thick),at(r,a-side,off*r/RIM-thick)])
        model.loft(rings,lambda i,j: tones[1] if i>=2 else tones[0])
    for i in range(2,PLEATS,2):
        rib(wide*(i/PLEATS-.5),1.6,POINT-.5,.36,.24,-deep-.1,('steel','steellit'))
    # The two guards are broader. On the folded fan they meet over the leaf, so it is one iron bar.
    shut = 1-spread
    for side in (-1,1):
        half = .9+.32*shut**3
        rib(side*(wide/2+(half-.35)/RIM),0,POINT+.8,half,1.1+(deep+.45-1.1)*shut**3,0,('steeldark','steellit'),1-.45*shut)
    grip = lambda x,y,z: V((x,y*turn-z*tilt,y*tilt+z*turn))
    model.cord([grip(x,0,0) for x in (-4.2,-3.4,-.6,PIVOT+.6)],[1.0,1.35,1.3,1.5],lambda i,j: ('steel','grip','steel')[i],n=10)
    model.cord([grip(PIVOT,-1.9,0),grip(PIVOT,1.9,0)],[1.1,1.1],'steellit',n=10)
    return model


# ---- head --------------------------------------------------------------------------------------------------------
def face():
    """Kuroe's face behind a half mask that covers her nose and jaw."""
    model, eyes = kuroe_parts.face()
    n = len(ANGLES)
    for i in range(8):
        model.colors[i*n:i*n+n] = ['masklit' if i==7 else 'mask']*n
    return model, eyes


def hair():
    """What the hood lets out: a parted fringe, close to the brow."""
    model = Solid()
    for flip,runs in ((-1,(((.05,14.0,1.02),(.14,13.0,1.16),(.3,11.0,1.24),(.46,8.6,1.2)),((.4,13.6,1.02),(.6,12.2,1.12),(.86,10.2,1.17),(1.02,7.9,1.14)))),
                      (1,(((.05,14.0,1.02),(.2,13.0,1.16),(.42,11.2,1.21),(.6,9.2,1.17)),((.45,13.4,1.02),(.7,12.0,1.12),(.98,9.8,1.16),(1.1,7.4,1.12))))):
        for run,wide in zip(runs,(1.6,1.5)):
            path = smooth([scalp(a*flip,z,out)*HEAD for a,z,out in run])
            leaf(model,path,[wide*w for w in (.5,.85,1,.95,.75,.42,.04)],V((flip*.8,-.5,.15)),
                 lambda i,j: 'hairlit' if j in (1,3) and 1<i<4 else 'hair',.34)
    return model


# The hood's rings, front to back: middle (back, up), lean of the ring forward in degrees, half width, reach up and down.
HOOD = [((1.5,8.4),4,5.0,5.6,5.6), ((-2.4,8.2),18,6.1,7.2,7.6), ((-3.7,8.2),24,6.8,8.1,8.9), ((-2.5,8.5),17,7.55,8.35,9.4), ((.9,8.8),6,7.95,8.6,9.2),
        ((4.4,9.3),-8,7.3,7.9,8.2), ((7.6,9.9),-20,5.7,6.2,6.6), ((10.2,10.5),-30,4.0,4.3,4.7)]


def tabi():
    """A split-toed boot, tied at the ankle."""
    shoe = Solid()
    # The sole reaches as low as the catalogue's boot, so she stands on the same deck.
    shoe.profile(V(),X,Y,[(-5.4,2.6,6.4,2.9),(-5.15,2.8,6.6,2.9),(-4.5,2.8,6.6,2.9),(-4.35,2.6,6.3,2.9)],['sole','lacquer','sole'],n=20)
    shoe.profile(V(),X,Y,[(-4.4,2.55,6.2,2.8),(-3.5,2.7,6.2,2.75),(-2.4,2.6,5.3,2.2),(-1.2,2.4,3.9,1.1),(.2,2.3,3.0,.3),(1.6,2.25,2.8,.05),(2.0,2.45,3.0,0),(2.9,2.45,3.0,0),(3.2,2.1,2.6,0)],
                 ['boot','boot','boot','boot','boot','bootdark','cord','bootdark'],n=20)
    shoe.cord([V((.3,-6.6,-2.2)),V((.3,-8.3,-3.4)),V((.3,-8.9,-4.4))],[.26,.26,.26],'seam',n=6)
    return shoe


# ---- the costume ---------------------------------------------------------------------------------------------------
ACROSS = 20         # columns of one half of the jacket's skirt
FALLS = [0,.1,.22,.35,.48,.61,.74,.86,.925,1]       # its rows, down the cloth
SWINGS = 4          # columns of it that are simulated
# How long the cloth is, by degrees round from ahead: a point beside the front split and a longer one behind.
HEM = [(6,14),(24,20.5),(58,15),(92,13.5),(122,17.5),(156,26.5),(186,17)]


class HisameCostume(KuroeCostume):
    legs = 1.24         # long thighs, as Kage's are drawn (render.py)
    creased = ('Belt','Tube','Strap')

    def __init__(self, rig, body, emission, who):
        ArmorCostume.__init__(self,rig,body,emission,who)
        # The broad sides of cloth lie on the edge between light and shade. Let the light have them, or they blotch.
        for name in ('jacket','jacketdark','hood','hooddark','scarf','scarfdark','trim','leaf','leafshade','leafdeep','leafdeepshade','leafedge','leg'):
            tree = self.materials[self.paint[name]].node_tree
            next(n for n in tree.nodes if n.type=='VALTORGB').color_ramp.elements[1].position = .27
        for name in ('Mask','Hair'):
            mesh = self.parts[name].data
            mesh.polygons.foreach_set('use_smooth',[True]*len(mesh.polygons))

    def articulated(self, name, parent, solid, line=.6):
        new = name not in self.parts
        ob = ArmorCostume.articulated(self,name,parent,solid,line)
        if new and not name.startswith(self.creased):
            ob.data.polygons.foreach_set('use_smooth',[True]*len(ob.data.polygons))
        return ob

    def step(self, frame, travel, cuffs, draw):
        hip = self.position('Hips')
        speed, spin = self.advance(hip+travel,self.frame('Hips')@X)
        wind = sin(frame*self.beat(.21))+.4*sin(frame*self.beat(.49))
        self.skirt(frame,travel,wind,speed,spin,draw)
        self.hood(frame,travel,wind,speed,draw)
        self.scarf(frame,travel,wind,speed,spin,draw)
        self.sidelocks(travel,wind,speed,draw)
        if not draw:
            return
        self.jacket()
        self.tube()
        for side in SIDES:
            self.leg(side)
        for held in self.held:
            self.arm(held,frame)
        q = self.frame('Head')
        self.eyes.hide_render = frame>=self.clip.get('dies',1e9)
        self.eye_facing = (q@Y).x>-.3
        near = -1 if (q@X).x>=0 else 1
        self.eye = (self.position('Head')+q@(self.skull+skin(.74*near,6.7)))*.001

    def beat(self, rate):
        """Radians a wave runs in a source frame. In a loop it runs whole turns, so the cloth meets itself at the seam."""
        if not self.clip.get('loop'):
            return rate
        frames = self.clip['frames']
        period = self.clip.get('period',max(frames)-min(frames)+1)
        return tau*max(1,round(rate*self.clip.get('sway',period/tau)))/period

    # ---- trunk ----
    def band(self, stack, name, path, wide, low, high, paints, solid=None):
        """A strip laid on the cloth. path is (section, degrees); its upper edge gets the last paint."""
        at = lambda k,deg,lift=0: self.round_trunk(stack,k,radians(deg),lift)
        model, rings = solid or Solid(), []
        path = smooth([V((k,deg,0)) for k,deg in path])
        for i,p in enumerate(path):
            a, b = path[max(0,i-1)], path[min(len(path)-1,i+1)]
            here, on = at(p.x,p.y), at(b.x,b.y)-at(a.x,a.y)
            out = (at(p.x,p.y,1)-here).normalized()
            across = out.cross(on.normalized()).normalized()
            rings.append([here+across*(s*wide)+out*h for s,h in ((-1,low),(-1,high),(.55,high+.05),(1,high+.05),(1,low))])
        model.loft(rings,lambda i,j: (paints[0],paints[0],paints[1],paints[1],paints[0])[j])
        self.articulated(name,'Spine2',model)

    def jacket(self):
        stack = self.sections()
        at = lambda k,deg,lift=0: self.round_trunk(stack,k,radians(deg),lift)
        body, n = Solid(), 28
        body.loft([[at(k/2,360*j/n) for j in range(n)] for k in range(13)],lambda i,j: 'jacket')
        self.articulated('Jacket','Spine1',body)
        q = self.frame('Spine2')
        neck = Solid()
        base, top = self.position('Neck'), self.position('Head')
        neck.cord([base-q@Z*2,base.lerp(top,.5),top+self.frame('Head')@Z*2.5],[2.5,2.15,2.3],'face',n=14)
        self.articulated('Throat','Neck',neck)
        self.band(stack,'Right lapel',[(5.2,-70),(4.5,-38),(3.8,-14),(3.1,8),(2.4,26)],1.15,.1,.9,('jacketdark','jacketdark'))
        self.band(stack,'Left lapel',[(5.2,70),(4.5,38),(3.8,14),(3.0,-12),(2.2,-36),(1.5,-56)],1.25,.15,1.15,('jacketdark','frost'))
        # The strap of her message tube, from the left shoulder to the right hip, in front and behind.
        self.band(stack,'Strap',[(5.3,62),(4.6,44),(3.8,22),(3.0,0),(2.3,-24),(1.7,-50),(1.2,-84),(.9,-112)],.75,.2,1.55,('strap','strap'))
        self.band(stack,'Strap behind',[(5.4,96),(4.9,128),(4.0,152),(3.0,176),(2.0,200),(1.2,222)],.75,.2,1.2,('strap','strap'))

        # The capelet: a yoke over both shoulders, its hem cut into points.
        cape, columns, rows = Solid(), 48, 7
        outer, inner = [], []
        for j in range(rows+1):
            t = j/rows
            ring, under = [], []
            for i in range(columns):
                a = 360*i/columns
                saw = abs((i/6)%1*2-1)          # eight points
                k = 6.05-(1.35+.85*saw+.35*abs(cos(radians(a))))*t
                broad = abs(sin(radians(a)))
                lift = .9+.9*t+3.3*broad**3*sin(pi*min(1,t*.62))
                ring.append(at(k,a,lift))
                under.append(at(k,a,lift-.35))
            outer.append(ring)
            inner.append(under)
        cape.loft(outer+inner[::-1],lambda i,j: 'hood' if i<rows-1 else 'frost' if i==rows-1 else 'hooddark')
        self.articulated('Capelet','Spine2',cape)

        # The belt, with the cords of the tube tied behind.
        belt, rings = Solid(), [(.5,.4),(.55,1.05),(.95,1.2),(1.0,1.6),(1.22,1.6),(1.27,1.2),(1.65,1.05),(1.7,.35)]
        belt.loft([[at(k,360*j/n,lift) for j in range(n)] for k,lift in rings],
                  lambda i,j: ('belt','belt','belt','cord','belt','belt','belt')[i])
        self.articulated('Belt','Hips',belt)

    def tube(self):
        """Her message tube, slung across the small of her back. On the ground it slides round to her side."""
        hip, q = self.position('Hips'), self.frame('Hips')
        lying = min(1,max(0,(.65-(q@Z).z)/.6))
        angle = radians(156-58*lying)
        out = q@(-X*sin(angle)-Y*cos(angle))
        up = q@Z
        back = out.cross(up)
        back = back if back.dot(q@Y)>0 else -back
        axis = (up*.42+back*.9-out*.02).normalized()
        middle = hip+up*2.6+out*8.4+back*3.2
        u = out-axis*out.dot(axis)
        u.normalize()
        v = axis.cross(u)
        case = Solid()
        r = 2.25
        case.profile(middle,u,v,[(-11,1.7,1.7),(-10.6,2.5,2.5),(-8.6,2.5,2.5),(-8.4,r,r),(-5.6,r,r),(-5.4,r+.25,r+.25),(-4.2,r+.25,r+.25),(-4,r,r),
                                 (4,r,r),(4.2,r+.25,r+.25),(5.4,r+.25,r+.25),(5.6,r,r),(8.4,r,r),(8.6,2.6,2.6),(10.8,2.6,2.6),(11.3,1.6,1.6)],
                     lambda i,j: ('silver','silver','silver','lacquer','cord','tubeband','cord','lacquerlit' if j%16 in (2,3) else 'lacquer','cord','tubeband','cord','lacquer','silver','silver','silver')[i],n=16)
        # A sealed letter tucked under the band.
        case.profile(middle-axis*.2+u*2.2,axis,v,[(-.1,2.9,1.25),(.35,2.9,1.25)],['letter'],bevel=.9)
        case.profile(middle-axis*.2+u*2.6,axis,v,[(-.1,.75,.75),(.3,.7,.7)],['seal'],n=10)
        low = min(p.z for p in case.vertices)
        if low<.5:
            case.translate(Z*(.5-low))
        self.articulated('Tube','Hips',case)

    # ---- the jacket's skirt ----
    def skirt(self, frame, travel, wind, speed, spin, draw):
        """Two short halves, split ahead and behind and cut to points. The cloth lies over a raised thigh and ends there."""
        hip, q = self.position('Hips'), self.frame('Hips')
        up = q@Z
        down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
        down = down.normalized() if down.length>.2 else -up
        fore = q@-Y
        fore = fore-down*fore.dot(down)
        fore = fore.normalized() if fore.length>.2 else down.orthogonal().normalized()
        left = -down.cross(fore)
        limbs = self.who['limbs']
        legs, over, flesh = [], [], []
        for side in SIDES:
            top, knee, foot = (self.position(side+n)-hip for n in ('UpLeg','Leg','Foot'))
            points = [(top.lerp(knee,i/8),limbs['thigh']*(1.12-.16*i/8)+.9) for i in range(9)]
            flesh += [(top.lerp(knee,i/12),limbs['thigh']*(1.08-.12*i/12)+.55) for i in range(1,13)]
            points += [(knee.lerp(foot,i/8),limbs['shin']*1.1+.9) for i in range(1,6)]
            legs += [(p.dot(fore),p.dot(left),p.dot(down),r) for p,r in points]
            # The part of a raised thigh that the cloth has to climb over.
            over += [(p.dot(fore),p.dot(left),p.dot(down),r) for p,r in points if hypot((p-top).dot(fore),(p-top).dot(left))>4.5]
        halves, drifts = [], []
        for number,(side,sign) in enumerate((('Right',-1),('Left',1))):
            # The right half laps over the left one behind.
            angles = [radians(HEM[0][0]+((186 if sign<0 else 178)-HEM[0][0])*i/(ACROSS-1)) for i in range(ACROSS)]
            # Lying down it rides up, and does not stand off her legs like a box.
            lengths = [keyed(HEM,degrees(a))[0]*(1-.45*min(1,max(0,(.6-up.z)/.6))) for a in angles]
            rows = []
            for j in range(12):
                h = -1.2+27*j/11
                rest = 6.6+3.4*(j/11)**.8
                reach = []
                for a in angles:
                    u, v = cos(a), sin(a)*sign
                    push = max(x*u+y*v+r-((h-d)*.14 if h>d else (d-h)*.95) for x,y,d,r in legs)
                    reach.append(max(rest,push)+(.5 if sign<0 and a>2.9 else 0))
                if j<2:
                    reach = [6.6+(r-6.6)*.55*j for r in reach]
                for _ in range(2):
                    reach = [max(reach[i],(reach[max(0,i-1)]+reach[min(ACROSS-1,i+1)])/2) for i in range(ACROSS)]
                rows.append([V((cos(a)*r,sin(a)*sign*r,h)) for a,r in zip(angles,reach)])
            columns = []
            for i,length in enumerate(lengths):
                line = [row[i] for row in rows]
                line = [a.lerp(b,k/5) for a,b in zip(line,line[1:]) for k in range(5)]+[line[-1]]
                for p in line[4:]:
                    p.z = min([p.z]+[d-sqrt(r*r-(x-p.x)**2-(y-p.y)**2) for x,y,d,r in over if (x-p.x)**2+(y-p.y)**2<r*r])
                line = [hip+fore*p.x+left*p.y+down*p.z for p in line]
                run = [line[0]]
                for p in line[1:]:
                    step = p-run[-1]
                    run.append(run[-1]+step*min(1,length/max(.001,step.length)))
                    length = max(0,length-step.length)
                fine = evenly(run,41,False)
                columns.append([fine[round(t*40)] if t<1 else fine[-1] for t in FALLS])
            if self.tween:
                before, after, part = self.tween
                drift = [[a.lerp(b,part) for a,b in zip(*pair)] for pair in zip(before['drift'][number],after['drift'][number])]
            else:
                drift = []
                for c in range(SWINGS):
                    path = columns[round(c*(ACROSS-1)/(SWINGS-1))]
                    flap = sin(frame*self.beat(.29)+c*1.4+number*2.1)
                    force = V((0,.05+.12*wind+.5*speed+.25*spin,-.08+.07*flap+.16*speed+.2*spin))
                    chain = self.solve(f'Skirt {number}{c}',[p+travel for p in path],force,.24,.72,(),1.1,8)
                    out = path[-1]-hip-down*(path[-1]-hip).dot(down)
                    out = out.normalized() if out.length>.1 else fore
                    drift.append([(p-travel-g)-out*min(0,(p-travel-g).dot(out)) for p,g in zip(chain,path)])
            drifts.append(drift)
            halves.append((side,sign,columns,drift))
        self.drift = drifts
        if not draw:
            return
        last = len(FALLS)-1
        for side,sign,columns,drift in halves:
            sheet = []
            for i,path in enumerate(columns):
                at = i*(SWINGS-1)/(ACROSS-1)
                c = min(SWINGS-2,int(at))
                t = at-c
                t = t*t*(3-2*t)
                run = []
                for j,p in enumerate(path):
                    p = p+drift[c][j].lerp(drift[c+1][j],t)
                    out = p-hip-down*(p-hip).dot(down)
                    # A soft fold that deepens to the hem.
                    p = p+out.normalized()*(.45*FALLS[j]*sin(i*1.35+(0 if sign<0 else 1)))
                    # The wind can't blow it into her thighs.
                    for middle,wide in flesh if j>1 else ():
                        gap = p-hip-middle
                        if gap.length<wide:
                            p = hip+middle+(gap+out.normalized()*.8).normalized()*wide
                    low = .9+.18*(last-j)
                    run.append(V((p.x,p.y,low)) if p.z<low else p)
                sheet.append(run)
            for _ in range(2):
                sheet = [sheet[0]]+[[(a+b*2+c)*.25 for a,b,c in zip(*three)] for three in zip(sheet,sheet[1:],sheet[2:])]+[sheet[-1]]
            normals = []
            for i,run in enumerate(sheet):
                a, b = sheet[max(0,i-1)], sheet[min(ACROSS-1,i+1)]
                line = []
                for j,p in enumerate(run):
                    normal = (b[j]-a[j]).cross(run[min(last,j+1)]-run[max(0,j-1)])
                    line.append(normal.normalized() if normal.length>.01 else V())
                normals.append(line)
            # The columns run round from ahead, so the normals point out of the right half and into the left one.
            thick = -.32 if sign<0 else .32
            inside = [[p+n*thick for p,n in zip(*pair)] for pair in zip(sheet,normals)]
            # Quads all over and round the rim. A loft would close the hem with one face, which spans the whole fold.
            solid, n = Solid(), last+1
            solid.vertices = [p for run in sheet for p in run]+[p for run in inside for p in run]
            under = ACROSS*n
            for i in range(ACROSS-1):
                for j in range(last):
                    k = i*n+j
                    solid.faces += [(k,k+1,k+n+1,k+n),(under+k,under+k+n,under+k+n+1,under+k+1)]
                    solid.colors += ['frost' if j==last-1 else 'jacketdark' if j==last-2 or i in (0,ACROSS-2) else 'jacket','lining']
                for k,flip in ((i*n,0),(i*n+last,1)):
                    face = (k,k+n,under+k+n,under+k)
                    solid.faces.append(face[::-1] if flip else face)
                    solid.colors.append('jacketdark')
            for i in (0,ACROSS-1):
                for j in range(last):
                    k = i*n+j
                    face = (k,under+k,under+k+1,k+1)
                    solid.faces.append(face[::-1] if i else face)
                    solid.colors.append('jacketdark')
            self.articulated(side+' skirt','Hips',solid)
            for i in (4,8,12,16):
                self.crease(f'{side} fold {i}',[(sheet[i-1][j],sheet[i][j],sheet[i+1][j]) for j in range(2,last-1)],hip,down,'jacketdark')

    # ---- head ----
    def hood(self, frame, travel, wind, speed, draw):
        base, q = self.headroot()
        root = base+q@(V((0,11.6,10.9))*HEAD)
        back = q@Y
        level = V((back.x,back.y,0))
        level = level.normalized() if level.length>.25 else V((0,1,0))
        way, guide = (q@V((0,.92,.3))).normalized(), [root+travel]
        for k in range(5):
            t = k/4
            aim = level+Z*(.1-1.3*t+.18*wind*t+.6*speed*t)
            way = way.lerp(aim.normalized(),.68).normalized()
            guide.append(guide[-1]+way*2.7)
        chain = self.solve('Hood tip',guide,V((0,.06+.05*wind+.2*speed,-.03)),.4,.66,(),1.4)
        if not draw:
            return
        model, count = Solid(), 28
        spin = [(sin(tau*i/count),cos(tau*i/count)) for i in range(count)]
        rings = []
        for k,((y,z),lean,w,high,low) in enumerate(HOOD):
            s, c = sin(radians(lean)), cos(radians(lean))
            ring = []
            for a,b in spin:
                h = b*(high if b>0 else low)
                # The peak over her brow, and cheeks that close in towards the chin.
                peak = (1.5 if k in (2,3) else .7 if k==1 else 0)*max(0,b)**6
                narrow = 1-.24*max(0,-b)**2
                ring.append(base+q@(V((w*a*narrow,y-h*s-peak,z+h*c))*HEAD))
            rings.append(ring)
        tip = [p-travel for p in chain]
        u = q@X
        for i,(p,r) in enumerate(zip(tip,(3.05,2.6,2.05,1.45,.8,.08))):
            along = (tip[min(5,i+1)]-tip[max(0,i-1)]).normalized()
            side = (u-along*u.dot(along)).normalized()
            over = along.cross(side)
            over = over if over.dot(q@Z)>0 or i else -over
            if (side.cross(along)).dot(over)<0:
                over = side.cross(along)
            rings.append([p+side*(a*r)+over*(b*r) for a,b in spin])

        # Lying down, the cloth flattens on the deck.
        rings = [[V((p.x,p.y,max(p.z,.6))) for p in ring] for ring in rings]

        def tone(i, j):
            if i<2:
                return 'lining'
            if i==2:
                return 'frost'
            crown = min(j,count-1-j)
            if crown in (4,8) and 3<=i<=8:
                return 'hooddark'
            return 'hoodlit' if crown==2 and 4<=i<=6 else 'hood'
        model.loft(rings,tone)
        self.articulated('Hood','Head',model)

    # ---- scarf ----
    def scarf(self, frame, travel, wind, speed, spin, draw):
        stack = self.sections()
        at = lambda k,deg,lift=0: self.round_trunk(stack,k,radians(deg),lift)
        q = self.frame('Spine2')
        back = q@Y
        # The wind keeps it behind her, even while she turns.
        level = V((back.x*.3,max(.55,back.y),0)).normalized()
        body = [(self.position('Hips')+travel,self.position('Spine2')+travel,6.8)]
        for name,links,step,droop,lift,phase,wide,spot in (('Scarf long',13,3.45,.62,.75,0,2.7,(5.75,168,2.9)),
                                                           ('Scarf short',10,3.3,1.15,.65,1.7,2.25,(5.45,196,2.7))):
            root = at(*spot)
            guide = [root+travel]
            for k in range(links):
                t = (k+1)/links
                wave = sin(frame*self.beat(.27)-5.4*t+phase)
                # It lifts off her shoulder, sags, and curls up again at the end.
                fall = keyed([(0,-.05),(.2,.55),(.55,1.35),(.85,.9),(1,.35)],t)[0]
                dz = -droop*fall+.42*wave*(.25+.75*t)+lift*speed*(.4+.8*t)+.25*spin
                guide.append(guide[-1]+(level+Z*dz).normalized()*step)
            chain = self.solve(name,guide,V((0,.14+.1*wind+.24*speed,.07*wind-.05)),.22,.78,body,1.2)
            if not draw:
                continue
            path = [p-travel for p in chain]
            for _ in range(4):
                path = [path[0]]+[(a+b*2+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
            path = smooth(smooth(path))
            n, rings, before = len(path)-1, [], None
            for i,p in enumerate(path):
                t = i/n
                along = (path[min(n,i+1)]-path[max(0,i-1)]).normalized()
                across = X.cross(along)
                across = across.normalized() if across.length>.3 else Z
                if before is not None and across.dot(before)<0:
                    across = -across
                before = across
                thick = along.cross(across)
                # Gathered at the knot, broad in the middle, cut slantwise at the end.
                w = wide*keyed([(0,.55),(.12,.7),(.4,1),(.8,1.08),(1,.95)],t)[0]
                tilt = (.85*sin(frame*self.beat(.17)-6.2*t+phase*1.6)+.25)*min(1,t*4)
                face = across*cos(tilt)+thick*sin(tilt)
                edge = thick*cos(tilt)-across*sin(tilt)
                slant = max(0,(t-.84)/.16)
                ring = []
                for s,h in ((-1,-.2),(-.72,-.24),(.1,-.3),(.72,-.24),(1,-.2),(1,.2),(.72,.24),(.1,.3),(-.72,.24),(-1,.2)):
                    pull = along*(-(s+1)*2.6*slant)
                    ring.append(p+face*(s*w)+edge*h+pull)
                rings.append([V((r.x,r.y,max(.7,r.z))) for r in ring])
            bars = {round(n*b)+d for b in (.8,.88) for d in (0,)}
            ribbon = Solid()

            def tone(i, j):
                if i in bars:
                    return 'trim'
                if j in (0,3,5,8,4,9):
                    return 'scarfdark' if j in (3,5,4) else 'scarf'
                return 'scarf' if j in (1,2) else 'scarfdark'
            ribbon.loft(rings,tone)
            self.articulated(name,'Spine2',ribbon)
        if not draw:
            return
        # Two loose turns round her neck, lower in front.
        cowl = Solid()
        for turn,(high,low,out,thick) in enumerate(((6.15,5.15,1.5,1.55),(5.95,4.55,2.15,1.65))):
            path = []
            for i in range(28):
                a = 360*i/28
                ahead = (1+cos(radians(a)))/2
                path.append(at(high-(high-low)*ahead**1.5,a,out+.35*sin(radians(a*3+turn*70))))
            radii = [thick*(1+.12*sin(radians(360*i/28*4+turn*50))) for i in range(28)]
            cowl.cord(path,radii,lambda i,j,turn=turn: 'scarfdark' if j in (6,7,8) or (i+turn*3)%9==0 else 'scarf',n=12,loop=True)
        self.articulated('Cowl','Neck',cowl)

    # ---- limbs ----
    def leg(self, side):
        """Slim trousers, tucked at the knee into wrapped shins."""
        hip, knee, ankle = (self.position(side+n) for n in ('UpLeg','Leg','Foot'))
        limbs = self.who['limbs']
        size, small = limbs['thigh'], limbs['shin']
        turn, bend = (ankle-knee).normalized(), (knee-hip).normalized()
        cloth = Solid()
        path = [hip.lerp(knee,t) for t in (.08,.3,.6,.86)]+[knee-bend*.6+turn*.8,knee+turn*3.6,knee+turn*4.6]
        cloth.cord(path,[size*.8,size,size*1.02,size*.95,size*.93,size*.8,size*.55],lambda i,j: 'legdark' if i>=4 else 'leg',n=16)
        self.articulated(side+' trousers',side+'UpLeg',cloth)
        shin = Solid()
        length = (ankle-knee).length
        stations = [(3.9,.86),(4.1,1.08),(5.0,1.08),(5.2,1.0)]
        wraps = 5
        for k in range(wraps):
            t = k/wraps
            h, w = 5.2+(length*.93-5.2)*t, 1.06-.3*t
            stations += [(h+.15,w),(h+(length*.93-5.2)/wraps-.1,w-.1)]
        stations += [(length*.99,.66)]
        shin.cord([knee+turn*h for h,_ in stations],[small*w for _,w in stations],
                  lambda i,j: 'cord' if i==1 else 'wrap' if i>=3 and i%2==0 or i<3 else 'wrapdark',n=16)
        self.articulated(side+' wraps',side+'Leg',shin)

    def arm(self, held, frame):
        side = held.side
        right = held is self.held[0]
        spread, roll = (self.at_frame(name,default,frame) for name,default in ((('open',0.),('roll',18.)) if right else (('off_open',1.),('off_roll',-18.))))
        haft = None
        if held.at=='hand':
            haft = self.unfold(held,min(1,max(0,spread)),roll)
        shoulder, elbow, hand = self.position(side+'Arm'), self.position(side+'ForeArm'), self.grip(side)
        self.sleeve(side,shoulder,elbow,hand)
        self.glove(side,elbow,hand,haft)

    def unfold(self, held, spread, roll):
        """Shape the fan of this drawing. One that would cut into the deck tips up, then closes a little."""
        height = self.grip(held.side).z
        for k in range(46):
            model = fan(spread,roll)
            s, c = sin(radians(held.aim)), cos(radians(held.aim))
            if height+min(p.x*s+p.z*c for p in model.vertices)>=.6*self.ink:
                break
            if k<14:
                held.aim += 2 if c>=0 else -2
            else:
                spread = max(0,spread-.04)
                held.aim += .8 if c>=0 else -.8
        held.solid = model
        mesh = self.parts['Held weapon' if held is self.held[0] else 'Held off weapon'].data
        for v,p in zip(mesh.vertices,model.vertices):
            v.co = p
        mesh.update()
        return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))

    def sleeve(self, side, shoulder, elbow, hand):
        """A sleeve that ends below the elbow in a flared cuff, over a wrapped forearm."""
        fore = (hand-elbow).normalized()
        spot = lambda t: shoulder.lerp(elbow,t) if t<1 else elbow.lerp(hand,t-1)
        chest = self.frame('Spine2')
        inward = chest@X*(1 if side=='Right' else -1)
        rings, inner, count, n, end = [], [], 13, 18, 1.34
        u = None
        for i in range(count):
            t = -.16+(end+.16)*i/(count-1)
            # Round the bend of the elbow, or the rings on its inside cross and leave specks of ink.
            p = (spot(max(-.16,t-.2))+spot(max(-.16,t))*2+spot(t+.2))*.25 if .5<t<1.5 else spot(max(-.16,t))
            on = (spot(t+.24)-spot(t-.24)).normalized()
            u = on.orthogonal() if u is None else u
            u = (u-on*u.dot(on)).normalized()
            v = on.cross(u)
            r = keyed([(-.16,1.4),(0,3.0),(.35,3.1),(.8,2.75),(1.05,2.95),(end,3.7)],t)[0]
            bag = keyed([(-.16,0),(.6,.2),(1.05,1.0),(end,2.6)],t)[0]
            fall = -Z-on*(-Z).dot(on)         # as long as the arm is level
            if t<.12:
                p = p+inward*(.12-t)*3
            ring, mouth = [], []
            for j in range(n):
                d = u*cos(tau*j/n)+v*sin(tau*j/n)
                hang = fall*(bag*max(0,d.dot(fall))**.8) if fall.length>.05 else V()
                ring.append(p+d*r+hang)
                mouth.append(p+(d*r+hang)*.87)
            rings.append(ring)
            inner.append(mouth)
        hole = [[p-fore*.2 for p in inner[-1]],[p.lerp(sum(inner[-4],V())/n,.3) for p in inner[-4]]]
        solid = Solid()
        solid.loft(rings+hole,lambda i,j: 'jacket' if i<count-3 else 'jacketdark' if i==count-3 else 'frost' if i==count-2 else 'lining')
        self.articulated(side+' sleeve',side+'Arm',solid)
        arm = Solid()
        stations = [(.12,2.1),(.3,2.15),(.32,2.0),(.5,2.0),(.52,1.85),(.7,1.8),(.72,1.95),(.8,1.95),(.82,1.6),(.94,1.5)]
        arm.cord([elbow.lerp(hand,t) for t,_ in stations],[r for _,r in stations],
                 lambda i,j: ('wrap','wrapdark','wrap','wrapdark','wrap','cord','cord','wrapdark','wrapdark')[i],n=12)
        self.articulated(side+' forearm',side+'ForeArm',arm)
