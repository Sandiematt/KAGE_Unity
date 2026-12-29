"""The costume of the two brothers as boys, young Kage and young Rem (Interlude spar, 2026-12-29). Needs Blender. Not a fighter.

The design is the game's own: YoungPartSet.cs paints both of them in the side view, and their HUD portraits show the faces. HEAD and HAIR below are its
outlines, turned to face right. It is Kage's own costume (dynamics.py) cut from the school's cloth: a pale keikogi with a silk-lined collar and wide half
sleeves with the family's moon on the near one, wrapped forearms and shins, one hanging obi end, tabi with silk straps and a pale sole, and a headband with
two streamers in place of the scarf. Cloth that is round gets two bands of paint from the light (two_band); what is drawn flat has them painted on.

Clip fields read here, beside those of kage_weapons_parts.py and kage_heavy_parts.py (the bokken is held in both hands, hands='right' frees the left one):
  palm   True opens the hands: a hand set on the deck, or two empty ones he looks at. One value, or one per exposure
"""
import math
from mathutils import Vector as V
import dynamics
from characters.kage_heavy_parts import HeavyCostume
from cloth import lock_weights
from costume import X, Y, Z, grow, lens, rounded, srgb
from head import resample
from parts import Solid

UNITS = 6.5             # design units of YoungPartSet a mm: the smaller, the bigger his head
EYE = (829,169)         # where the eye is in that design
TILT = math.radians(-4)
NAPE = 1.5              # mm the head sits over the skull bone. Kage's sits 2.6 over it, on a longer neck


def head_at(p):
    """A design point in the head's frame: (y, z), mm. The design looks left, he looks right."""
    f, h = (EYE[0]-p[0])/UNITS, (EYE[1]-p[1])/UNITS
    c, s = math.cos(TILT), math.sin(TILT)
    return -4.2-(f*c-h*s), 3.9+f*s+h*c


def path(text):
    """An outline from SVG-like text: M and L points, Q and C curves."""
    out = []
    for run in text.replace('M','|M').replace('L','|L').replace('Q','|Q').replace('C','|C').split('|')[1:]:
        kind, v = run[0], [float(n) for n in run[1:].replace(',',' ').split()]
        points = list(zip(v[::2],v[1::2]))
        if kind in 'ML':
            out += points
            continue
        step = 2 if kind=='Q' else 3
        for i in range(0,len(points),step):
            bow = [out[-1]]+points[i:i+step]
            for k in range(1,9):
                at = bow
                while len(at)>1:
                    at = [(a[0]+(b[0]-a[0])*k/8,a[1]+(b[1]-a[1])*k/8) for a,b in zip(at,at[1:])]
                out.append(at[0])
    return out


def oval(x, y, rx, ry, n=20):
    return [(x+rx*math.cos(math.tau*i/n),y+ry*math.sin(math.tau*i/n)) for i in range(n)]


# ---- the heads, from YoungPartSet.Locks and Profile: (paint, outline), back to front. The first outline of the hair gets the ink.
HAIR = dict(kage=[
    ('hairdark','M810,163L791,156L797,148L768,113L799,120L805,74L817,92L840,54L848,75L880,33L892,63L945,30L925,82L995,62L965,103L1010,113L965,131L1002,152L956,151'
                'L982,177L943,169L957,197L928,186L929,201L887,193L866,212L832,212'),
    ('rim','M768,113L799,120L805,74L817,92L840,54L848,75L880,33L892,63L945,30L925,82L995,62L965,103L1010,113L965,131L994,117L950,106L977,72L913,94L931,45L890,75L876,48L843,90'
           'L836,67L816,105L807,90L802,128L780,121L790,138'),
    ('silklit','M925,82L945,30L899,58L938,40'),
    ('hair','M808,128L839,74L842,97L875,54L880,82L926,52L911,98L974,76L946,108L988,117L949,129L970,145L905,122L886,112L844,111'),
    ('hairlit','M847,104L885,80L879,90L921,59L903,98L972,77L928,108L946,113L897,110L909,106L891,100L900,85'),
    ('hair','M893,159L947,152L932,165L955,173L918,171L928,187L894,177L886,193')],
  rem=[
    ('hairdark','M809,166L795,174Q793,152 803,135L769,145L794,115L779,106Q808,77 850,73L830,54L889,69L880,48L928,74L965,64L953,82Q978,84 1007,108L974,106L1001,131L959,127L986,156'
                'L953,154L975,185L940,175L948,191L898,186L886,204L843,218'),
    ('rim','M769,145L794,115L779,106Q808,77 850,73L830,54L889,69L880,48L928,74L896,66L900,79L850,67L861,81Q820,82 790,106L803,114L783,137'),
    ('silklit','M928,74L965,64L953,82Q978,84 1007,108Q981,96 945,88L953,74'),
    ('hair','M795,107Q820,80 876,82L853,72L905,84L899,70L949,96L932,92L979,120L931,109L957,133L882,116L840,120L818,114L788,134L808,108'),
    ('hairlit','M794,108Q833,80 867,90L849,81L921,99L898,95L942,112L873,100L890,107L857,103L814,111L832,100'),
    ('hair','M893,159L947,152L932,165L955,173L918,171L928,187L894,177L886,193')])
FACE = 'M808,149Q836,132 882,157L875,197Q852,219 831,225Q817,226 812,211L808,198L799,193L808,181Q803,164 808,149'
HEAD = lambda rem: [
    ('socket','M809,167L848,154Q835,186 815,184'),
    ('white','M811,170L846,157Q838,182 816,182Q813,178 811,170' if rem else 'M811,168L847,155Q836,180 817,180L814,178'),
    ('skinlit','M821,190L839,181L830,189'),
    ('lip','M813,202Q821,203 832,197Q823,207 814,206' if rem else 'M813,203Q821,201 829,206L814,207'),
    ('jaw','M811,204Q816,222 832,219L856,208Q832,227 822,225Q811,219 811,204'),
    ('hair','M845,145L889,151L876,198L866,193L853,209L856,179L846,191L849,164L839,172'),
    ('skinlit',oval(864,185,8,11)), ('skin',oval(866,185,4,6.5))]
BAND = 'M799,134Q861,122 928,134L930,156Q874,144 801,159'
BANDED = lambda rem: [
    ('silklit','M803,137Q858,126 920,137Q860,131 803,143'),
    ('silkdark','M856,146L886,137L880,142L920,145L890,147L878,145')]+(
    [('wraplit',oval(839,141,12,12)), ('silkdark',oval(839,141,7.5,7.5)), ('wraplit',oval(836.5,139,2.6,2.6))] if rem else [])+[
    ('hair','M802,119L817,124Q817,149 799,172Q807,142 802,119'), ('hair','M866,119L887,120Q883,151 856,174Q873,139 866,119')]
KNOT = oval(931,149,12,10)
# Rem's high tied tail: its outline, the light on it and its split, on a spine of its own that swings.
TUFT = [('hairdark','M924,85C962,10 1037,28 1057,105L1032,86Q1044,128 1080,136Q1049,147 1019,129L1034,159Q988,146 982,104Q967,81 934,104'),
        ('rim','M948,70Q996,13 1037,83Q991,37 948,70'), ('hairlit','M951,80Q995,44 1022,92Q990,58 951,80'),
        ('hair','M973,71Q1006,67 1014,113L1007,105L1015,131Q1002,125 998,97')]
TUFT_SPINE = [(932,92),(979,62),(1012,84),(1026,116),(1062,136)]
TIE = [(956+11*math.cos(a)*math.cos(-.63)-17*math.sin(a)*math.sin(-.63), 81+11*math.cos(a)*math.sin(-.63)+17*math.sin(a)*math.cos(-.63)) for a in (math.tau*i/16 for i in range(16))]
# Root, tip and half width of each lock that swings (cloth.lock_weights), forehead first. The first ones hardly move.
LOCKS = dict(kage=[((815,125),(768,113),8),((822,110),(805,74),8),((850,104),(840,54),10),((884,104),(880,33),13),((912,104),(945,30),15),((925,112),(995,62),14),
                   ((930,122),(1010,113),12),((925,138),(1002,152),11),((915,155),(982,177),11),((900,170),(957,197),12)],
             rem=[((812,122),(769,145),9),((815,108),(779,106),9),((860,96),(830,54),11),((900,96),(880,48),11),((925,96),(965,64),11),((930,104),(1007,108),12),
                  ((930,118),(1001,131),11),((925,138),(986,156),11),((915,158),(975,185),11),((896,170),(948,191),12)])

# The headband's streamers, fields as in cloth.KAGE_SCARF.
STREAMERS = [
    dict(name='Streamer 0', frame='Head', at=(0,0), links=9, step=2.55, phase=0, droop=.18, sag=.75, curl=-.5, wave=.42, lift=.3, force=(.3,.08), stiff=.2, drag=.78,
         depth=-5.7, widths=[.8,1.05,1.3,1.5,1.62,1.68,1.7,1.7,1.6,1.35], paint=('silk','silkdark'), line=.5),
    dict(name='Streamer 1', frame='Head', at=(0,0), links=8, step=2.2, phase=1.1, droop=.75, sag=1.15, curl=-.35, wave=.36, lift=.55, force=(.24,.14), stiff=.2, drag=.78,
         depth=-5.3, widths=[.75,.95,1.15,1.3,1.4,1.45,1.45,1.4,1.2], paint=('silkdark','silkdeep'), line=.5)]


def two_band(m, dark, light):
    """Two flat bands of paint, lit and in shade, each in the colour the design gives it. The threshold is look.shade's."""
    tree, link = m.node_tree, m.node_tree.links.new
    diffuse = tree.nodes.new('ShaderNodeBsdfDiffuse')
    diffuse.inputs[0].default_value = (1,1,1,1)
    seen = tree.nodes.new('ShaderNodeShaderToRGB')
    link(diffuse.outputs[0],seen.inputs[0])
    ramp = tree.nodes.new('ShaderNodeValToRGB')
    link(seen.outputs[0],ramp.inputs[0])
    ramp.color_ramp.interpolation = 'CONSTANT'
    ramp.color_ramp.elements[0].color = (*srgb(dark),1)
    ramp.color_ramp.elements[1].position = .37
    ramp.color_ramp.elements[1].color = (*srgb(light),1)
    link(ramp.outputs[0],tree.nodes['Emission'].inputs[0])


def bokken():
    """One piece of pale oak (KatanaVisual.Bokken): +X from the grip, a gentle curve up to a rounded point, a grain line, a dark ring and a cord-wrapped grip."""
    w = Solid()
    rise = lambda x: 1.6*(max(0,x-4)/36)**2+.5*(min(0,x)/12)**2
    def run(stations, tones):
        w.loft([[V((x,d*a,rise(x)+h*b)) for a,b in ((-.55,-1),(.55,-1),(1,-.35),(1,.25),(.6,1),(-.6,1),(-1,.25),(-1,-.35))] for x,h,d in stations],tones)
    run([(-13.6,.5,.4),(-13.2,1.05,.8),(-12,1.15,.9),(-11.4,1.1,.85)],lambda i,j:'wood')
    run([(-11.4,1.0,.8),(-6,.95,.75),(2.6,1.0,.8)],lambda i,j:'cord')
    for i in range(6):
        run([(-10.6+2.2*i,1.12,.9),(-9.7+2.2*i,1.12,.9)],lambda i,j:'cordlit')
    run([(2.7,2.35,1.7),(3.8,2.35,1.7)],lambda i,j:'cord')
    # the lower third of the near face lies in shade, and the grain runs along it
    run([(3.8,1.35,.95)]+[(3.8+3.5*i,1.35-.03*i,.92-.02*i) for i in range(1,10)]+[(38.6,.95,.7),(39.6,.45,.35)],
        lambda i,j:'wooddark' if j in (0,1,7) else 'woodlit' if j in (4,) else 'wood')
    w.loft([[V((x,-1.02+.0035*x,rise(x)+z)) for z in (-.1,.08)]+[V((x,-.6,rise(x)))] for x in (7,14,21,28,35)],lambda i,j:'grain')
    return w


class Young(HeavyCostume):
    """What both boys wear. A brother gives his own TONES and the cut of his hair and trousers."""
    who = 'kage'
    KATANA = False          # no scabbard: a wooden sword has none
    SLEEVE = 1.             # how wide the half sleeves are cut
    HEM = (8.8,9.0)
    TONES = {}
    BANDS = {}              # paints with a shaded band of their own: name to the paint in shade
    METAL = dict(wood=(214,180,130), woodlit=(240,214,168), wooddark=(156,118,76), grain=(158,120,78), cord=(54,40,34), cordlit=(110,84,60))
    UNLIT = tuple(METAL)

    def __init__(self, rig, body, emission):
        dynamics.PAINT.update(self.TONES)
        dynamics.KAGE_TAILS = []        # no scarf: the headband has the streamers
        dynamics.OBI_TAILS = [('Obi end',.7,.06,3.1,[.95,1.25,1.5,1.7,1.85,1.95,2.0],('scarlet','crimson'),0)]
        dynamics.HEM_OUT = self.HEM
        dynamics.INK = .8*1.07/self.SIZE
        # his head is bigger than Kage's and his hair stands out from it: that much more room over the deck when it is the lowest part of him
        dynamics.BULK = tuple(b for b in dynamics.BULK if b[0]!='Head')+(('Head',5.5),('HeadTop_End',4.5))
        super().__init__(rig,body,emission)
        self.ink = dynamics.INK
        for name, dark in self.BANDS.items():
            two_band(self.materials[self.paint[name]],self.TONES[dark],self.TONES[name])
        rem = self.who=='rem'
        shaped = lambda layers: [(paint,resample(path(p) if isinstance(p,str) else p,9)) for paint,p in layers]
        self.locks = LOCKS[self.who]
        self.hair = [(paint,[(head_at(p),lock_weights(p,self.locks,6)) for p in shape]) for paint,shape in shaped(HAIR[self.who])]
        self.face = [('skin',path(FACE))]+shaped(HEAD(rem))
        self.banded = [('silk',path(BAND))]+shaped(BANDED(rem))
        self.tuft = shaped(TUFT) if rem else []

    # ---- trunk
    def torso(self):
        super().torso()
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # what is painted on the jacket lies clear of it however he leans: on pale cloth a line that sinks in shows as a torn edge
        near, ahead, chain = min(p.x for p in (a,b,c,d))-6.0, self.plane('Spine1')[1], [a,b,c,d,neck]
        self.breast = near
        for name in self.parts:
            if name.startswith(('Lapel','Under lapel','Gi fold')) and name not in ('Lapel silk','Lapel silk shade'):
                self.nearer(name,min(a.x,d.x)-5.2-near)
        def yz(u, f):
            k = min(3,int(u*4))
            p = chain[k].lerp(chain[k+1],u*4-k)+ahead*f
            return (p.y,p.z)
        outer = [(1.0,-3.4),(.84,-1.2),(.62,1.6),(.42,3.8),(.22,4.8),(.06,5.2)]
        inner = [(1.0,-1.2),(.88,.8),(.68,3.6),(.48,5.8),(.27,6.6),(.1,6.8)]
        mix = lambda t: [yz(*(p+(q-p)*t for p,q in zip(o,i))) for o,i in zip(outer,inner)]
        # the silk that lines the collar, along its outer half, and the pale under collar in the throat
        self.band('Lapel silk',mix(.12),mix(.52),near-.08,'silk')
        self.band('Lapel silk shade',mix(.12),mix(.24),near-.12,'silkdark')
        self.flat('Under collar','Hips',[yz(*p) for p in ((.99,-.6),(.99,2.2),(.9,4.4),(.79,5.8),(.76,4.6),(.87,1.4))],near+.05,'wraplit')
        # the light on the breast and the fold that runs down to the belt
        self.flat('Gi light','Hips',lens(yz(.8,-3.6),yz(.64,-5.6),yz(.42,-5.2),.55),near,'gilight')
        self.flat('Gi shade','Hips',[yz(*p) for p in ((.1,-5.4),(.34,-5.5),(.26,-2.6),(.36,-.4),(.2,.6),(.08,3.2))],near+.1,'gidark')

    def nearer(self, name, mm):
        """Bring a part that is already in place toward the camera."""
        ob = self.parts[name]
        step = (self.rig.matrix_world @ self.bone('Hips').matrix).to_quaternion().inverted()@(-X*mm)
        for v in ob.data.vertices:
            v.co += step
        ob.data.update()

    def solve(self, name, *args, **more):
        run = super().solve(name,*args,**more)
        if name=='Obi end':
            # a shock folds this short chain like a ruler: it is drawn as cloth, in one bow
            for _ in range(3):
                run = [run[0]]+[(a+b*2+c)*.25 for a,b,c in zip(run,run[1:],run[2:])]+[run[-1]]
        return run

    def sash(self, hip):
        # over the jacket at the waist, which bulges toward the camera as he bends
        self.over = min(self.over,min(self.position(n).x for n in ('Hips','Spine','Spine1'))-6.6,self.breast-.7)
        super().sash(hip)

    def collar(self, neck, jaw):
        """In place of Kage's scarf the collar of the keikogi, standing up round the back of the neck."""
        up, ahead = self.plane('Spine2')
        at = lambda f, h: ((neck+ahead*f+up*h).y,(neck+ahead*f+up*h).z)
        x = neck.x-4.2
        self.cut_cloth('Collar',rounded([at(*p) for p in ((-4.6,-1.8),(-3.9,1.0),(-3.0,2.5),(-1.8,2.3),(-1.0,.6),(.4,-1.6),(-1.4,-2.6))]),x,'gilight',.5)
        self.flat('Collar silk','Hips',[at(*p) for p in ((-3.3,2.3),(-2.0,2.2),(-1.2,.5),(.2,-1.5),(-.8,-1.7),(-2.1,.1))],x-.15,'silk')

    def saya(self, hip):
        self.mouth = None

    def anchors(self):
        found = {k:v for k,v in self.placed().items()}
        found['scabbard'] = None
        return found

    def placed(self):
        self.mouth = V()
        found = super().anchors()
        self.mouth = None
        return found

    # ---- arms
    def arm(self, side):
        """A wide half sleeve with a silk band at its mouth, the forearm wrapped in pale cloth, and the hand."""
        s, e, w = (self.position(side+n) for n in ('Arm','ForeArm','Hand'))
        shift = self.shift.get(side,0)
        e, w = e+X*shift*.6, w+X*shift
        ring = [math.tau*j/16 for j in range(16)]
        self.loft(side+' forearm','Hips',self.tube([s.lerp(e,.5),e,w],[(0,2.0),(.45,2.2),(.62,2.35),(.8,2.05),(1,1.65)],ring),lambda i,j:'wrap',.55)
        self.loft(side+' wrist','Hips',self.tube([e,w],[(.8,1.98),(.93,1.86)],ring,steps=2),lambda i,j:'silk',.4)
        axis = w-e
        axis.x = 0
        for k in range(3):
            name = f'{side} wrap line {k}'
            if axis.length>4:
                d = axis.normalized()
                n = V((0,-d.z,d.y))
                r = 2.15-.12*k
                ends = [e.lerp(w,.2+.19*k)+n*r, e.lerp(w,.32+.19*k)-n*r]
                self.stroke(name,[(p.y,p.z) for p in ends],.42,min(e.x,w.x)-2.6,'wrapdark')
            if name in self.parts:
                self.parts[name].hide_render = axis.length<=4
        self.fist(side,w)
        raised = min(1,max(0,(max(e.z,w.z)-s.z)/8))
        hem = e.lerp(w,.1).lerp(s.lerp(e,.7),raised)-Z*1.1*(1-raised)
        # an arm folded right back on itself, for an elbow: the sleeve ends short of the joint and leaves it bare
        folded = min(1,max(0,-(e-s).normalized().dot((w-e).normalized())*2-.5))
        hem = hem.lerp(s.lerp(e,.74),folded)
        path_ = [s,e.lerp(s,.5*max(raised,folded))-Z*.6*(1-max(raised,folded)),hem]
        k = self.SLEEVE*(1-.2*raised)
        radii = [(-.1,1.4),(.02,2.9),(.2,3.4),(.5,4.0),(.75,4.75),(.93,5.35),(1,5.45)]
        self.loft(side+' sleeve','Hips',self.tube(path_,[(t,r*(k if t>.1 else 1)) for t,r in radii],ring,depth=.8,steps=14),
                  lambda i,j:'silk' if i==13 else 'gi',.6,caps=False)
        self.loft(side+' sleeve mouth','Hips',self.tube(path_,[(.93,4.9*k),(.985,5.0*k)],ring,depth=.8,steps=2),lambda i,j:'gideep',.2)
        d = e-s
        d.x = 0
        d = d.normalized() if d.length>.8 else -Z
        across = V((0,-d.z,d.y))
        x = min(s.x,e.x,hem.x)-5.0*self.SLEEVE
        def yz(t, h):
            p = s.lerp(hem,t)+across*h*k
            return (p.y,p.z)
        flat = math.hypot(hem.y-s.y,hem.z-s.z)>5
        folds = [side+' sleeve fold',side+' sleeve light']
        # both are painted on the near face, so they go when the arm points at the camera
        self.flat(folds[0],'Hips',lens(yz(.2,.4),yz(.55,-1.4),yz(.92,-3.6),.42),x,'gidark')
        self.flat(folds[1],'Hips',lens(yz(.3,2.6),yz(.6,3.0),yz(.9,3.9),.36),x,'gilight')
        # the family's moon, on the sleeve that is nearer the camera
        other = self.position(('Left' if side=='Right' else 'Right')+'Arm')
        crest = s.lerp(hem,.4)
        disc = lambda r, y=0, z=0: [(crest.y+y+r*math.cos(t),crest.z+z+r*math.sin(t)) for t in (math.tau*i/20 for i in range(20))]
        for i,(r,y,z,paint) in enumerate(((1.95,0,0,'silkdark'),(1.42,0,0,'wraplit'),(1.12,-.42,.3,'silkdark'),(.4,-.5,.36,'wraplit'))):
            self.flat(f'{side} crest {i}','Hips',disc(r,y,z),x-.2-.12*i,paint)
            self.parts[f'{side} crest {i}'].hide_render = not flat or s.x>other.x
        for name in folds:
            self.parts[name].hide_render = not flat

    def fist(self, side, wrist):
        opened = self.at_exposure('palm',0,getattr(self,'shown',0))
        super().fist(side,wrist)
        hand = [n for n in self.parts if n.startswith((side+' fist',side+' finger',side+' knuckle',side+' thumb'))]
        for n in hand:
            self.parts[n].hide_render = opened>.5
        self.palm_of(side,wrist,opened>.5)

    def palm_of(self, side, wrist, show):
        """An open hand in profile: the fingers together and a little bent, the thumb away from them."""
        if not show:
            for n in (side+' palm',side+' palm ink',side+' palm line 0',side+' palm line 1'):
                if n in self.parts:
                    self.parts[n].hide_render = True
            return
        middle = self.palms[side]
        along = V((0,middle.y-wrist.y,middle.z-wrist.z))
        along = along.normalized() if along.length>.2 else -Z
        across = V((0,-along.z,along.y))
        if across.z<0:
            across = -across
        def yz(t, h):
            p = wrist+along*t+across*h
            return (p.y,p.z)
        shape = [yz(*p) for p in ((-.4,-1.5),(1.2,-1.8),(3.2,-1.7),(5.4,-1.2),(7.4,-.5),(7.7,.1),(6.8,.5),(5.0,.9),(3.6,1.4),(3.7,2.5),(3.4,3.4),(2.7,3.3),(2.0,2.1),(.8,1.7),(-.4,1.5))]
        self.cut_cloth(side+' palm',rounded(shape),wrist.x-2.3,'glove',.6)
        for k,h in enumerate((-.45,.3)):
            self.stroke(f'{side} palm line {k}',[yz(3.6,h),yz(6.4,h*.5)],.3,wrist.x-2.45,'knuckle')
        for n in (side+' palm',side+' palm ink',side+' palm line 0',side+' palm line 1'):
            self.parts[n].hide_render = False

    # ---- legs and belt
    def shin(self, side, cuff, foot, x):
        self.dye = dict(skinny='wrap',crimson='wrapdark')
        super().shin(side,cuff,foot,x)
        self.dye = {}

    # ---- head
    def bent_by(self, points, drifts):
        return [(y+sum(w*d[0] for w,d in zip(ws,drifts)), z+sum(w*d[1] for w,d in zip(ws,drifts))) for (y,z),ws in points]

    def crown(self, skull, travel, solve, frame, wind, speed, draw):
        """The head in profile: the hair on its locks, the face and the band rigid on the skull, the streamers and Rem's tail on chains of their own."""
        self.skull = skull-travel+Z*NAPE
        top = skull+Z*NAPE
        drifts = []
        for j,(root,tip,_) in enumerate(self.locks):
            root, tip = (V((0,*head_at(p))) for p in (root,tip))
            arm = tip-root
            guide = [top+self.head@(root+arm*(i/4)) for i in range(5)]
            flex = min(1,arm.length/9)
            gust = .34*wind+.3*math.sin(frame*.29+j*.7)
            chain = solve('Lock '+str(j),guide,V((0,speed*.55,gust*.8+speed*.45))*flex,.36,.62)
            drift = self.head.inverted()@(chain[-1]-guide[-1])
            arm.x = drift.x = 0
            side = V((0,-arm.z,arm.y)).normalized()
            fast = min(1,speed*1.4)
            most = .04 if j<2 else .09+.16*fast
            turn = drift.dot(side)/arm.length+math.atan2(-arm.z,arm.y)*(0 if j<2 else .12)*fast
            drift = side*(max(-most,min(most,turn))*arm.length)
            drifts.append((drift.y,drift.z))
        swing = None
        if self.tuft:
            spine = [V((0,*head_at(p))) for p in TUFT_SPINE]
            guide = [top+self.head@p for p in spine]
            swing = solve('Tuft',guide,V((0,.1*wind+speed*.8,.16*wind+speed*.5)),.2,.72)
        knot = top+self.head@V((0,*head_at((934,150))))
        for tail in STREAMERS:
            self.tail(tail,knot,travel,(),frame,wind,speed,min(1,self.turn*2.9),draw)
        if not draw:
            return
        def world(p, depth):
            return self.skull+self.head@V((depth,p[0],p[1]))
        def flat(name, points, depth, paint):
            self.surface(name,'Head',[world(p,depth) for p in points],[tuple(range(len(points)))],[paint])
        def rim(name, points, depth, width=.24):
            n, edge = len(points), grow(points,-.1)+grow(points,width*self.ink)
            self.surface(name,'Head',[world(p,depth) for p in edge],[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],['seam']*n)
        if self.tuft:
            rest, now = [(p.y,p.z) for p in spine], [self.head.inverted()@(p-top) for p in swing]
            now = [(p.y,p.z) for p in now]
            for i,(paint,shape) in enumerate(self.tuft):
                moved = [carried(head_at(p),rest,now) for p in shape]
                if not i:
                    rim('Tuft ink',moved,-5.75,.45)
                flat(f'Tuft {i}',moved,-5.8-.1*i,paint)
            tie = [carried(head_at(p),rest,now) for p in TIE]
            rim('Tie ink',tie,-6.2,.3), flat('Tie',tie,-6.25,'silk')
        depth = -6.35
        for i,(paint,points) in enumerate(self.hair):
            bent = self.bent_by(points,drifts)
            if not i:
                rim('Hair ink',bent,depth+.05,.45)
            flat(f'Hair {i}',bent,depth-.12*i,paint)
        depth -= .12*len(self.hair)
        for i,(paint,shape) in enumerate(self.face):
            flat(f'Face {i}',[head_at(p) for p in shape],depth-.1*i,paint)
        depth -= .1*len(self.face)
        band = [head_at(p) for p in self.banded[0][1]]
        rim('Band ink',band,depth+.03,.3)
        for i,(paint,shape) in enumerate(self.banded):
            flat(f'Band {i}',[head_at(p) for p in shape],depth-.1*i,paint)
        depth -= .1*len(self.banded)
        knot = [head_at(p) for p in KNOT]
        rim('Knot ink',knot,depth,.3), flat('Knot',knot,depth-.05,'silk')
        self.eye = world(head_at(EYE),depth)*.001


def carried(p, rest, now):
    """A point of a shape that hangs on a spine, where the moved spine takes it."""
    total, out = 0, [0,0]
    for (a,b),(c,d) in zip(zip(rest,rest[1:]),zip(now,now[1:])):
        ry, rz = b[0]-a[0], b[1]-a[1]
        size = math.hypot(ry,rz)
        t = ((p[0]-a[0])*ry+(p[1]-a[1])*rz)/size**2
        t_ = max(0,min(1,t))
        gap = math.hypot(p[0]-a[0]-ry*t_,p[1]-a[1]-rz*t_)
        off = ((p[1]-a[1])*ry-(p[0]-a[0])*rz)/size
        ny, nz = d[0]-c[0], d[1]-c[1]
        long = math.hypot(ny,nz) or 1
        w = 1/(gap+.25)**4
        out[0] += w*(c[0]+ny*t-nz/long*off)
        out[1] += w*(c[1]+nz*t+ny/long*off)
        total += w
    return out[0]/total, out[1]/total


# The paints, from YoungPartSet.KageTones and RemTones. The shade of the pale cloth is a step lighter than the part set's, since it covers more here.
SKIN = dict(face=(4,4,7), skin=(4,4,7), skinlit=(38,36,50), white=(255,255,255), glove=(12,12,18), knuckle=(74,66,88), skinny=(12,12,18), seam=(8,5,10),
            wrap=(222,200,164), wrapdark=(150,128,106), wraplit=(255,237,201), wrapshade=(164,140,116))


class YoungKage(Young):
    who, SIZE, legs = 'kage', 1.07*.86, 1.27*.9
    TONES = dict(SKIN, gi=(238,213,178), gidark=(186,148,122), gilight=(255,246,224), gideep=(92,58,56),
                 silk=(218,52,67), silkdark=(138,24,42), silkdeep=(84,14,30), silklit=(255,131,112), rim=(230,64,64),
                 hak=(52,48,62), hakdark=(34,31,43), hakline=(15,13,20),
                 crimson=(128,28,46), scarlet=(218,52,67), wine=(96,18,34), deep=(62,12,26),
                 hair=(44,29,44), hairdark=(14,9,18), hairlit=(78,57,70), socket=(76,16,28), lip=(150,62,66), jaw=(112,50,42))
    BANDS = dict(gi='gidark', silk='silkdark', wrap='wrapshade')
    BOOTS = dict(shoe=(46,43,56), collar=(214,190,156), sole=(222,200,164), strap=(218,52,67))


class YoungRem(Young):
    who, SIZE, legs = 'rem', 1.07*.84, 1.27*.92
    SLEEVE, HEM = .9, (7.4,7.6)
    TONES = dict(SKIN, gi=(134,150,204), gidark=(84,92,146), gilight=(200,219,248), gideep=(38,38,72),
                 silk=(154,96,226), silkdark=(86,48,142), silkdeep=(52,27,92), silklit=(224,186,255), rim=(158,120,226),
                 hak=(46,51,86), hakdark=(29,33,58), hakline=(13,15,32),
                 crimson=(98,56,150), scarlet=(154,96,226), wine=(73,38,124), deep=(42,22,78),
                 hair=(37,31,63), hairdark=(13,11,30), hairlit=(72,60,108), socket=(52,30,84), lip=(134,100,188), jaw=(86,70,130),
                 wrap=(214,206,206), wrapdark=(138,128,146), wrapshade=(150,142,164))
    BANDS = dict(gi='gidark', silk='silkdark', wrap='wrapshade')
    BOOTS = dict(shoe=(40,45,76), collar=(208,200,202), sole=(214,206,206), strap=(154,96,226))
