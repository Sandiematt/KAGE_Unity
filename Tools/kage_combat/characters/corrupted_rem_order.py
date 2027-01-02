"""What lies before what on Corrupted Rem, and the order in which a drawing is made. Plain Python: the costume and the quick view both go by it."""
import numpy as np
from characters.corrupted_rem_sword import shaped

class Order(list):
    def index(self, name):
        """The place of a part. One of several drawings of it, 'leg near side|7', stands where the part does."""
        return super().index(name.split('|')[0])


# From the furthest to the nearest. A new part gets its place here. What ends in 'up' is an arm or the sword that would lie over his face: it goes behind his head, for his face is what he is read by.
ORDER = Order(['inner', 'shin far side', 'foot far side', 'coat far', 'collar far', 'seat', 'leg far side', 'flap', 'coat behind', 'coat rear', 'plate far', 'hand back', 'mouth far', 'forearm far', 'sleeve far', 'shin near side', 'foot near side', 'coat back',
               'leg near side', 'robe side', 'coat side', 'long end', 'short end', 'neck', 'trunk side', 'belt', 'knot',
               'mouth up far', 'forearm up far', 'sleeve up far', 'ribbon of zankyo up', 'zankyo up', 'hand up far', 'hand up', 'mouth up', 'forearm up', 'sleeve up', 'plate up',
               'ribbon b', 'ribbon a', 'ponytail', 'head', 'eye', 'mouth far front', 'forearm far front', 'sleeve far front', 'mouth side',
               'ribbon of zankyo', 'zankyo', 'hand far side', 'hand near side', 'forearm side', 'sleeve side', 'plate side'])


def placed(d, gx, gy):
    """The places (ahead, up) of a net over a part: gx, gy 0 to 1 from its upper left corner."""
    return np.stack([d['at'][0]+d['left']+d['wide']*gx,d['at'][1]+d['top']-d['high']*gy],1)


class Blade:
    """Carries the sword to where it is: its two axes as the picture sees them. Turned on its edge it is a thin line."""
    def __init__(self, d, at, on, up):
        self.p0, self.at, self.on, self.up = d['at'], np.asarray(at,float), np.asarray(on,float), np.asarray(up,float)

    def spot(self, p):
        return None

    def __call__(self, p, spot=None):
        q = shaped(p-self.p0)
        return self.at+q[:,:1]*self.on+q[:,1:]*self.up


def drawn(him):
    """One drawing. him: the costume or the quick view, with J, A, fields, wind, now, clip and sword of this moment."""
    him.P, him.T = him.skeleton('side')
    him.hold()
    him.coat_parts()
    him.leg_parts()
    him.head_parts()
    him.trunk_parts()
    if him.sword:
        s = him.sword
        up = ' up' if him.covered else ''
        him.lay('zankyo'+up,'zankyo',Blade(him.parts_of['zankyo'],him.T['grip'],s['on'],s['up']))
        root = him.T['grip']+np.array(s['on'])*(-9.7)+np.array(s['up'])*(-.7)
        near = him.face is not None and him.more('ribbon near',-float(np.hypot(*(root-him.face[0]))),-15.,2.)          # its ribbon is as long as that
        him.loose('ribbon of zankyo',root,0.,9,hang=268.,stream=188.,calm=.3,wave=(2.5,9.),slot='ribbon of zankyo'+(' up' if near else up))
    if isinstance(him.fields,dict):
        him.fields['worn'] = dict(him.wearing)          # for the quick view
