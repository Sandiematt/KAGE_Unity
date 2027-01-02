"""The hands of Corrupted Rem. Needs Blender. Millimetres.

The way each pose is built is Raikon's (raikon_parts.py, hand), without his plate and with two poses more: 'claw', the fingers spread and hooked, for the hand the game's live claw sits on,
and 'point', a fist with its first finger out. The open hand of the owner's model is not used: its fingers have no bones, and it would be another hand than the closed one.
"""
from math import cos, radians, sin, tau
from mathutils import Vector as V
from costume import X, Z, smooth
from characters.raikon_parts import Shape, digit, jointed, shine

SIZE = dict(grip=1.16,fist=1.22,loose=1.12,palm=1.22)          # against the hand as it is written here


def wound(solid, start, first, last, n=12):
    """The bands of a finger, from its faces at start on, that are wound with pale cloth."""
    for i in range(start,len(solid.faces)):
        band = (i-start)//n
        if first<=band<last and solid.colors[i]=='glove':
            solid.colors[i] = 'bandage'


def knuckle(solid, frames, at):
    a, b, c = (f(0,1.03) for f in (frames[at-1],frames[at],frames[at+1]))
    shine(solid,[a,b,c],.16,'glovelit')


class Hands:
    hand_axes = None

    def finger(self, solid, k, root, along, inward, across, bends, apart):
        """As Raikon's. Those of a spread hand are long and slim."""
        size, long, slim = self.FINGERS[k][0], 1.32 if apart else 1., .80 if apart else 1.
        points, joints, folds = jointed(root,along,inward,[b*size*long for b in self.BONES],bends)
        run = [.52,.55,.52,.50,.49,.51,.48,.46,.45,.46,.43,.41,.38,.32,.15]
        frames = digit(solid,points,[(b*slim,b*slim*.98) for b in run],across,-inward,() if apart else [s for s,there in ((1,k>0),(-1,k<3)) if there],folds)
        knuckle(solid,frames,joints[0])
        return frames

    @staticmethod
    def knuckle(solid, frames, first, second, third):
        knuckle(solid,frames,first)

    def hand(self, side, elbow, hand, haft, low):
        """His hand: closed on the grip, a fist, at rest, open, a hooked claw, or pointing. Closed, its fingers are wound with pale cloth past the knuckles, as in the owner's pictures."""
        solid = Shape()
        back = self.frame(side+'Hand')@X*(1 if side=='Left' else -1)
        back = back-low*back.dot(low)
        back = back.normalized() if back.length>.1 else low.orthogonal().normalized()
        thumb = low.cross(back)*(1 if side=='Left' else -1)
        pose = self.fields[side.lower()]
        spread = pose if pose in ('open','claw') else None
        first = pose=='point'
        pose = 'fist' if first else 'open' if spread else pose
        name = ' grip' if haft is not None else ' palm' if pose=='open' else ' '+pose
        pale = haft is not None or pose=='fist'
        def block(stations, ways):
            """The palm: at each station a place, half the breadth, and how far it reaches to its back and to its inner side."""
            rings = []
            for i,(c,wide,over,under) in enumerate(stations):
                u, v = ways(i)
                ring = []
                for j in range(16):
                    a = tau*(j+.5)/16
                    s, c_ = sin(a), cos(a)
                    square = (abs(s)**2.7+abs(c_)**2.7)**(-1/2.7)
                    ring.append(c+(u*(s*wide)+v*(c_*(over if c_>0 else under)))*square)
                rings.append(ring)
            solid.loft(rings,lambda i,j: 'glove')
        if haft is not None:
            # The haft lies across the palm. on: from the wrist to the knuckles, over: from the haft to the back of the hand, up: toward the guard.
            up = haft
            on = low-up*low.dot(up)
            on = on.normalized() if on.length>.35 else (back.cross(up)*(1 if back.cross(up).dot(low)>=0 else -1)).normalized()
            over = up.cross(on)
            if over.dot(back)<0:
                over = -over
            wrist = hand-low*2.7
            r = 1.08
            palm = hand+over*(r+.55)
            flip = 1 if thumb.dot(up)>=0 else -1
            leans = (0.,.45,.9,1.,1.,1.)
            block([(wrist,1.12,.92,.92),(wrist.lerp(palm-on*2.0,.55),1.34,.90,.90),(palm-on*1.5,1.86,.86,.70),(palm-on*.4,2.06,.84,.55),(palm+on*.55,2.06,.72,.55),(palm+on*1.0-over*.1,1.92,.5,.5)],
                  lambda i: (thumb.lerp(up*flip,leans[i]).normalized(),back.lerp(over,leans[i]).normalized()))
            # Four fingers side by side: from the row of knuckles over the haft, round its far side, and back under it to the heel of the palm.
            place = lambda at,d,reach: at+on*(cos(radians(d))*reach)+over*(sin(radians(d))*reach)
            for k in range(4):
                at = hand+up*((1.56,.52,-.52,-1.54)[k]*flip)
                more = (.0,.08,.03,-.06)[k]
                turns = [(98,.42),(61+k*1.5,.80),(44,.64),(16,.58),(-10,.70),(-22,.72),(-38,.58),(-62,.56),(-80,.64),(-92,.62),(-112,.50),(-130,.46),(-143,.42)]
                run = [.52,.55,.52,.50,.51,.51,.48,.47,.47,.46,.43,.36,.16]
                points = [place(at,d,r+far+(more if 0<i<7 else 0)) for i,(d,far) in enumerate(turns)]
                start = len(solid.faces)
                frames = digit(solid,points,[(b,b*.96) for b in run],up*flip,over,[s for s,there in ((1,k>0),(-1,k<3)) if there])
                wound(solid,start,2,10)
                knuckle(solid,frames,1)
            # The thumb goes round the other way and lies over the first two.
            path = smooth([palm-on*1.5+up*(1.2*flip)-over*.3,hand-on*(r+.62)+over*.35+up*(1.85*flip),hand-on*(r*.80)-over*(r+.50)+up*(1.90*flip),hand+on*.05-over*(r+1.18)+up*(1.35*flip),hand+on*.95-over*(r+.98)+up*(.72*flip)])
            frames = digit(solid,path,[(b,b*.94) for b in (.74,.76,.72,.64,.62,.62,.56,.46,.20)],up*flip,-on,edge=0)
            self.hand_axes[side] = on, over, up*flip, hand
        else:
            along, inward, across = low, -back, thumb
            if pose=='open':
                # The heel of the hand leads and the fingers stand up, of an arm that is held out. Of one that hangs they go on the way the arm does.
                # We see the back of his left hand, its thumb ahead, and the palm of his right one: always that way round, or the hand would turn over between two drawings.
                held = min(1.,max(0.,1+1.5*low.z))
                sign = 1 if side=='Left' else -1
                along = (Z*(.15+.85*held)+low*(.15+1.3*(1-held))).normalized()
                inward = low*.62*held-Z*.35*(1-held)+X*(.95*sign)
                inward = (inward-along*inward.dot(along)).normalized()
                across = inward.cross(along)*sign
            else:
                # A hand whose palm would face the camera turns in, as a fighter's does, until the back of it and its knuckles are seen.
                away = max(0,back.x)
                turn = radians(self.TURN_IN)*away*away*(3-2*away)
                across = thumb*cos(turn)-back*sin(turn)
                inward = -(back*cos(turn)+thumb*sin(turn))
            base = hand-low*2.7 if pose!='open' else hand-low*.4-along*.8
            shapes = dict(fist=((-.25,1.08,.90,.92),(.6,1.22,.90,1.0),(1.6,1.70,.86,1.12),(2.7,2.04,.82,1.02),(3.45,2.08,.70,.72),(3.8,1.94,.46,.46)),
                          loose=((-.25,1.08,.90,.90),(.6,1.20,.88,.95),(1.6,1.62,.84,1.0),(2.7,1.98,.78,.86),(3.45,2.04,.66,.66),(3.8,1.90,.44,.44)),
                          open=((-.25,1.16,.90,.90),(.6,1.28,.86,.92),(1.6,1.70,.82,.92),(2.7,2.02,.76,.80),(3.45,2.06,.64,.62),(3.8,1.90,.42,.42)))[pose]
            stations = [(base+along*d,wide,over,under) for d,wide,over,under in shapes]
            turned = [-inward]*len(stations)
            if pose=='open':
                # The wrist bends back: the hand comes out of the band in line with the arm and rises over it.
                top = along-low*along.dot(low)
                top = top.normalized() if top.length>.15 else -inward
                stations[:2] = [(hand-low*2.75,1.12,.95,.95),(hand-low*1.45-along*.02,1.24,.95,1.0),(hand-low*.55+along*.12,1.50,.90,1.0)]
                turned[:2] = [top,top.lerp(-inward,.42).normalized(),top.lerp(-inward,.82).normalized()]
            block(stations,lambda i: ((across-turned[i]*across.dot(turned[i])).normalized(),turned[i]))
            if spread=='claw':
                pose = 'claw'
            bends = dict(claw=((8,44,42),(4,42,44),(6,44,42),(12,48,44)),loose=((20,34,24),(29,42,28),(37,48,32),(45,52,34)),fist=((84,96,74),(84,97,74),(84,97,74),(84,96,72)),open=((4,9,7),(1,7,6),(3,9,7),(8,13,9)))[pose]
            fan = dict(claw=13.,loose=1.5,fist=0.,open=17.)[pose]
            for k,(size,aside,ahead) in enumerate(self.FINGERS):
                t = radians(fan*(1.5-k))
                way = (along*cos(t)+across*sin(t)).normalized()
                start = len(solid.faces)
                pointing = first and k==0
                self.finger(solid,k,base+along*ahead+across*aside-inward*.26,way,inward,across,(3,5,4) if pointing else bends[k],pose in ('open','claw') or pointing)
                if pale and not pointing:
                    wound(solid,start,3,13)
            # The thumb, from its ball. In a fist it is folded across the front of the first two fingers.
            ball = base+along*.9+across*1.1+inward*.45
            if pose=='fist':
                path = [ball,base+along*1.9+across*2.1+inward*1.2,base+along*3.35+across*2.12+inward*2.0,base+along*4.32+across*.95+inward*2.42,base+along*4.42-across*.50+inward*2.40]
                # What the curled fingers close round is dark.
                solid.drawn(0,lambda: solid.cord([base+along*3.2+inward*1.0+across*1.62,base+along*3.2+inward*1.0,base+along*2.9+inward*1.0-across*1.5],.80,'seam',n=10))
            elif pose in ('open','claw'):
                path = [ball,base+along*1.8+across*2.15+inward*.45,base+along*2.7+across*2.95+inward*.55,base+along*3.8+across*3.45+inward*.7,base+along*4.6+across*3.65+inward*.8]
            else:
                path = [ball,base+along*2.0+across*2.0+inward*.75,base+along*3.0+across*2.35+inward*1.15,base+along*4.1+across*2.15+inward*1.55,base+along*4.9+across*1.85+inward*1.8]
            path = smooth(path)
            girth = [(b,b*.94) for b in (.74,.78,.74,.64,.60,.62,.56,.46,.18)]
            if pose=='fist':
                frames = digit(solid,path,girth,along,across,edge=0)
            else:
                frames = digit(solid,path,girth,inward,across,edge=0)
            self.hand_axes[side] = along, -inward, across, base+along*2.6
        size = SIZE[name[1:]] if name!=' loose' else SIZE['loose']
        solid.vertices = [hand+(p-hand)*size for p in solid.vertices]
        self.articulated(side+name,side+'Hand',solid)
        for each in (' grip',' fist',' palm',' loose'):
            if side+each in self.parts:
                self.parts[side+each].hide_render = each!=name
