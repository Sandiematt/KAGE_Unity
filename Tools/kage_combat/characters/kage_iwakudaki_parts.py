"""Iwakudaki, the war hammer, in Kage's hands. The shape is the game's own (CleaverVisual.Hammer), 50 mm to its metre."""
from math import atan2, cos, degrees, hypot, radians, sin
from mathutils import Vector as V
from characters.kage_heavy_parts import HeavyCostume
from costume import X, Y, Z
from parts import Solid, radial

HEAD, FACE, WIDE, WAIST = 42, 8.7, 7.4, 4.2       # mm: the head's middle along the haft, its half height, and its half widths
CROWN, DEEP = 49.5, 3      # mm: the point of its crown along the haft, and how far the head goes into the deck where it is nailed to it
MASS = 1.28      # how much bigger than the game's part the head is drawn, about the crown: it has to look like the heaviest thing he owns


def iwakudaki():
    """+X from the grip: a gold-banded haft with a spiked butt, a copper ferrule and an hourglass head of basalt with veins of molten gold."""
    w = Solid()
    w.profile(V(),Y,Z,[(-29.5,.08,.08),(-26,1.45,1.45),(-25.6,1.05,1.05),(28.4,1.05,1.05),(30.6,2.1,2.1),(32.4,1.75,1.75),(35.2,2.9,3.7),(38,2.6,2.6)],
              ['gilt','gilt','haft','copper','brass','copper','copper'],n=12)
    for x in (-23,-6.6,8,22):
        w.profile(V(),Y,Z,[(x,1.36,1.36),(x+1.1,1.36,1.36)],['gilt'],n=12)
    for i in range(8):
        w.profile(V(),Y,Z,[(-20.6+1.7*i,1.22,1.22),(-19.8+1.7*i,1.22,1.22)],['wrap'],n=12)

    def half(z):
        """The hourglass: half width and half depth at a height."""
        t = min(1,abs(z)/FACE)**1.7
        return WAIST+(WIDE-WAIST)*t, 3.5+2.1*t
    def ring(z, grow=0):
        a, d = half(z)
        a, d = a+grow, d+grow
        front = [(-a,-d*.55),(-a*.68,-d),(0,-d*1.06),(a*.68,-d),(a,-d*.55)]
        return [V((HEAD+x,y,z)) for x,y in front+[(-x,-y) for x,y in front]]
    start = len(w.vertices)
    levels = [-8.7,-7.5,-7.4,-5.6,-3.8,-1.9,0,1.9,3.8,5.6,7.4,7.5,8.7]
    basalt = ('ridge','basalt','obsidian','shade','shade','shade','obsidian','basalt','ridge','basalt')
    w.loft([ring(z,.38 if abs(z)>7.45 else 0) for z in levels],lambda i,j: 'gilt' if i in (0,11) else basalt[j])
    for side in (-1,1):
        # Three chisel teeth on each striking face.
        for i in range(3):
            w.profile(V((HEAD-4.7+4.7*i,0,side*8.5)),X,Y*side,[(0,1.6,4.2),(1.35,1.05,3.4)],['copper'],bevel=.8)
        # The veins, on both sides of the head: a crack from the sunstone to each face.
        for face in (-1,1):
            path = []
            for x,z in ((.2,2.2),(-1.7,3.6),(1.1,4.9),(-.7,6.3),(1.2,7.7)):
                path.append(V((HEAD+x,face*(half(z)[1]*1.05+.05),side*z)))
            w.cord(path,[.55,.62,.66,.62,.55],'molten',n=6)
            w.cord([p+Y*face*.42 for p in path],[.2,.26,.28,.26,.2],'hot',n=6)
            branch = [V((HEAD+x,face*(half(z)[1]+.02),side*z)) for x,z in ((1.0,4.9),(3.0,4.5),(4.2,6.0))]
            w.cord(branch,[.42,.36,.22],'copper',n=6)
    # The sunstone in its seat, and the crown spike on the line of the blow.
    for face in (-1,1):
        for (long,high),deep,paint in (((5.3,3.1),4.15,'copper'),((3.9,2.2),4.5,'shade'),((3.0,1.6),4.8,'molten'),((1.1,.65),5.0,'hot')):
            w.loft([[V((HEAD-.6+a*long,face*d,b*high)) for a,b in ((-1,0),(0,-1),(1,0),(0,1))] for d in (3.2,deep)],[paint])
    w.profile(V(),Y,Z,[(45.6,1.7,1.7),(50,.08,.08)],['gilt'],n=8)
    crown = V((49.5,0,0))
    w.vertices[start:] = [crown+(p-crown)*MASS for p in w.vertices[start:]]
    # A vein runs up the haft too.
    for face in (-1,1):
        w.cord([V((x,face*.95,z)) for x,z in ((10,.4),(13,-.45),(16.5,.45),(20,-.4),(24.5,.45),(28,-.2))],.24,'molten',n=6)
    return w


class Iwakudaki(HeavyCostume):
    METAL = dict(haft=(86,66,46), wrap=(48,34,24), gilt=(201,164,92), copper=(171,103,58), brass=(235,200,131),
                 ridge=(142,126,122), basalt=(94,89,99), obsidian=(56,51,61), shade=(40,36,44), molten=(255,181,31), hot=(255,241,191))
    UNLIT = ('molten','hot')

    def take(self, frame):
        """fast 1 nails the head to the deck, an exposure at a time: its crown stays crown mm ahead of his hips and its lowest edge DEEP mm in the deck, and the haft
        turns and runs through his hands as they move. Between 0 and 1 the hammer comes from where the clip has it."""
        self.run, held = None, self.held[0]
        nailed = super().at_exposure('fast',0,frame) if held.at=='hand' and held.solid else 0
        if nailed>0:
            hand, turned = self.grip('Right'), cos(radians(held.yaw))<0
            ahead, up = hand.y-self.position('Hips').y+super().at_exposure('crown',0,frame), -DEEP-hand.z
            for _ in range(6):          # upright its point is the lowest of it, aslant the rim of the lower face
                aim = degrees(atan2(up,ahead))
                up = FACE*MASS*abs(cos(radians(aim)))-DEEP-hand.z
            aim = 180-aim if turned else aim
            aim += 360*round((held.aim-aim)/360)
            slide = super().at_exposure('slide',0,frame)
            if nailed<1:
                self.way(held,slide)        # tipped up to lie on the deck first, or on its way there it would dip through it
            held.aim += (aim-held.aim)*nailed
            self.run = slide+(max(-22,min(14,hypot(ahead,up)-CROWN))-slide)*nailed
        super().take(frame)

    def at_exposure(self, name, default, frame):
        return self.run if name=='slide' and getattr(self,'run',None) is not None else super().at_exposure(name,default,frame)

    def way(self, held, slide=0):
        """In the air (air=1) the hammer may point below the deck line of its strip: the plunge head down, and the head he vaults over. So may a nailed one."""
        if self.aloft() or getattr(self,'run',None) is not None:
            return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))
        return super().way(held,slide)
