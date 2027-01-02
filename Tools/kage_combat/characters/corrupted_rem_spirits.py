"""The optional, camera-facing ink spirits of Corrupted Rem.

The cut lines in spirits_ink are in pixels of the phase drawings. They stay
in that space until the sheets are cut, so the thinnest brush ends survive.
"""
import json
from pathlib import Path
import numpy as np
from characters.corrupted_rem_cut import join, sheet


def disc(cx, cy, radius, samples=56):
    angle = np.arange(samples)*(2*np.pi/samples)
    return np.c_[cx+radius*np.cos(angle), cy+radius*np.sin(angle)]


def cut(ring, paint, depth):
    uv, faces = sheet(ring, step=1024.)
    return np.c_[np.full(len(uv), depth), uv], faces, paint


def stare(lid, cx, cy, angle):
    """Deep, pointed lids and an iris ringed in tapered rays."""
    centre = np.array([cx, cy])
    c, s = np.cos(angle), np.sin(angle)
    axes = np.array([[c, s], [-s, c]])
    # Stretch the corners beyond the traced sclera into the surrounding ink.
    trace = (lid-centre) @ axes.T
    left, right = trace[:,0].min(),trace[:,0].max()
    top, bottom = trace[:,1].min(),trace[:,1].max()
    # Curved lids, sweeping into the spurs at the corners of the cut line.
    t = np.linspace(-1,1,55)
    x = t*np.where(t<0,-left,right)
    y = (1-t*t)**1.52
    local = np.r_[np.c_[x,y*top],np.c_[x,y*bottom][-2:0:-1]]
    for scale, colour, layer in [((1.43,1.26),'dusk',2), ((1.2,1.14),'line',3),
                                  ((1.,1.),'socket',4), ((.92,.88),'iris',5)]:
        yield cut(centre+(local*scale)@axes, colour, layer)
    for sign in (-1, 1):
        glint = np.array([(20,-7),(37,-4),(51,0),(37,6),(21,10)]) * [sign,1]
        yield cut(centre+glint@axes, 'flare', 6)
    for radius, colour, layer in [(29,'abyss',7),(26.7,'iris',8),(22.7,'flare',9),(16.8,'spirit',10)]:
        yield cut(disc(cx,cy,radius), colour, layer)
    for k in range(30):
        a = angle+k*np.pi/15
        d = np.array([np.cos(a), np.sin(a)])
        v = np.array([-d[1],d[0]])
        outer = 20.8 if k%2 else 25
        yield cut([centre+d*13-v*1.4, centre+d*outer+v, centre+d*13+v], 'core', 11)
    for radius, colour, layer in [(13.7,'core',12),(11.6,'penumbra',13),(9.4,'abyss',14),(7.5,'crack',15)]:
        yield cut(disc(cx,cy,radius), colour, layer)


class Kit:
    def __init__(self, rem):
        self.rem = rem
        self.figures = []
        if rem.phase == 1:
            return
        art = json.loads(Path(__file__).with_name('corrupted_rem_spirits_ink.json').read_text())
        if rem.phase == 2:
            colours = ('black','dusk','haze','spirit','black','white')
            for i, (rings, centre) in enumerate(zip(art['wisps'], [(761,158),(142,583),(902,997)])):
                strokes = [cut(ring, colour, k) for k,(layer,colour) in enumerate(zip(rings,colours)) for ring in layer]
                self.place(f'lost wisp {i}', strokes, centre, 16.9, 'wisps')
        else:
            strokes = [cut(ring,'line',0) for ring in art['halo']]
            # Five large silhouettes, then the drifting chips. The two torn
            # boughs continue the arch under the high locks of hair.
            self.flecks = np.repeat(np.arange(len(strokes)),[len(p) for p,_,_ in strokes])
            for key, paint, z in [('arch','line',0), ('fold','half',.25),
                                  ('reflection','penumbra',.5), ('glint','dusk',.75)]:
                strokes += [cut(ring,paint,z) for ring in art[key]]
            strokes += [cut(ring,'abyss',1) for ring in art['accent']]
            for lid, (x, y, tilt) in zip(art['eyes'], [(514,51,0),(225,198,-48),(801,200,48)]):
                strokes.extend(stare(np.asarray(lid), x,y,np.radians(tilt)))
            self.place('three watchers', strokes, (512,378), 14.4, 'halo')

    def place(self, name, strokes, centre, scale, layer):
        p, faces, paints = join(*strokes)
        if layer=='halo':
            # Open the sides a little to frame the swept locks. All cuts at
            # a given place move together, including the crown of the arch.
            dx = p[:,1]-centre[0]
            self.brow = np.clip((244-np.abs(dx))/153,0,1)
            p[:,1] += np.sign(dx)*(1-self.brow)*np.clip((298-p[:,2])/172,0,1)*16
            p[:,2] -= 12*np.clip((339-p[:,2])/78,0,1)
        # Screen right is -Y. Stagger the sheets toward the camera in world X.
        p[:,0] *= -.18
        p[:,1:] = (centre-p[:,1:])/scale
        piece = self.rem.part(name,p,faces,paints,None,line=0,outer=0,thick=.3,layer=layer)
        self.figures.append((piece,p))

    def move(self, draw):
        r = self.rem
        if not draw or not self.figures or self.figures[0][0].layer not in r.layers:
            return
        t = r.now*.102
        head = r.joint('Head')
        side = abs(r.turned('Head')[0,0])
        if r.phase == 3:
            piece, local = self.figures[0]
            p = local+head+[32,0,1.61+.16*np.sin(t)]
            p[:,1] += self.brow*(.36+4.42*side**4)
            p[:,2] += self.brow*1.65*side**5
            ids = self.flecks
            p[:len(ids),1] += (ids>=5)*.23*np.sin(t+ids*2.7)
            p[:len(ids),2] += (ids>=5)*.46*np.cos(t*.85+ids*2.7)
            piece.lay(p)
            return
        elbow, hand, hip = (r.joint(n) for n in ('RightForeArm','LeftHand','Hips'))
        centres = (head+[0,-14.1-6.4*side,6.5],
                   elbow+[0,17.35,-2.59],
                   hip+[0, min(-22, hand[1]-hip[1]-9),-16])
        for k, ((piece,local),centre) in enumerate(zip(self.figures,centres)):
            a = t*(1+.13*k)+k*2.2
            piece.lay(local+centre+[0,.46*np.cos(a*.66),.84*np.sin(a)])
