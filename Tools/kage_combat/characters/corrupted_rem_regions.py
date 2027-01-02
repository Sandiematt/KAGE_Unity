"""Which part of Rem every face of his Phase 1 body is: assets/corrupted_rem/phase1.npz gains region (m), names (k). Plain Python, once, after corrupted_rem_prepare.py.

  py corrupted_rem_regions.py

Tripo made him one closed skin: shawl, sash, hair and body are a single piece. Sure places of every part are picked by where they are and by their colour in the owner's paint. They then grow over
the skin, slowly across a crease and across a change of colour, until they meet: so a border runs where the garment ends. Small islands go to the neighbour that surrounds them.
"""
import os
from pathlib import Path
import numpy as np

here = Path(__file__).resolve().parents[1]/'assets/corrupted_rem'
NAMES = ['hakama','gi','rope_violet','rope_ivory','knot','tassels','sash','shawl','clasp','face','hair','band','streamers','skin_r','wrap_r','glove','skin_l','chitin','ring','claw','shin','sandal']


def colours(d):
    """The middle colour of every face in the owner's paint, as hue (degrees), saturation and value."""
    import cv2
    im = cv2.cvtColor(cv2.imread(str(here/'phase1_paint.png'))[...,:3],cv2.COLOR_BGR2RGB)
    h, w = im.shape[:2]
    at = np.array([(1/3,1/3,1/3),(.6,.2,.2),(.2,.6,.2),(.2,.2,.6),(.45,.45,.1),(.1,.45,.45),(.45,.1,.45)])
    p = np.einsum('kc,mcd->mkd',at,d['uv'])
    c = np.median(im[np.clip(((1-p[...,1])*h).astype(int),0,h-1),np.clip((p[...,0]*w).astype(int),0,w-1)],axis=1)
    return c, cv2.cvtColor((c[None]/255).astype(np.float32),cv2.COLOR_RGB2HSV)[0], cv2.cvtColor((c[None]/255).astype(np.float32),cv2.COLOR_RGB2LAB)[0]


class Skin:
    """The faces of him and which touch which."""
    def __init__(self, d):
        self.v, self.f = d['v'].astype(float), d['f']
        corner = self.v[self.f]
        self.p = corner.mean(1)
        n = np.cross(corner[:,1]-corner[:,0],corner[:,2]-corner[:,0])
        self.area = np.linalg.norm(n,axis=1)/2
        self.n = n/np.maximum(2*self.area[:,None],1e-12)
        e = np.sort(np.concatenate([self.f[:,[0,1]],self.f[:,[1,2]],self.f[:,[2,0]]]),1)
        owner = np.tile(np.arange(len(self.f)),3)
        order = np.lexsort(e.T)
        self.pair = owner[order].reshape(-1,2)          # a closed skin: every edge has two faces
        a, b = self.pair.T
        self.far = np.linalg.norm(self.p[a]-self.p[b],axis=1)
        self.hollow = np.clip(((self.p[b]-self.p[a])*(self.n[a]-self.n[b])).sum(1)/np.maximum(self.far,1e-6),0,1.5)      # 0 flat or a ridge, 1 and more a sharp crease
        self.edge = np.linalg.norm(self.v[e[order][::2,0]]-self.v[e[order][::2,1]],axis=1)

    def graph(self, cost):
        from scipy.sparse import coo_matrix
        a, b = self.pair.T
        return coo_matrix((np.r_[cost,cost],(np.r_[a,b],np.r_[b,a])),shape=(len(self.f),)*2).tocsr()

    def islands(self, label):
        """The connected pieces of a split: which piece each face is in, and how large (mm2) each is."""
        from scipy.sparse.csgraph import connected_components
        same = label[self.pair[:,0]]==label[self.pair[:,1]]
        _, piece = connected_components(self.graph(np.where(same,1.,0)),directed=False)
        return piece, np.bincount(piece,self.area)

    def sure(self, where, least):
        """Of these faces those that lie together in patches of at least so many mm2."""
        piece, size = self.islands(where.astype(int))
        return where&(size[piece]>=least)

    def grow(self, seed, lab):
        from scipy.sparse.csgraph import dijkstra
        a, b = self.pair.T
        change = np.linalg.norm(lab[a]-lab[b],axis=1)
        g = self.graph(self.far*(1+9*self.hollow)+.16*np.maximum(change-5,0)+1e-4)
        starts = np.flatnonzero(seed>=0)
        _, _, source = dijkstra(g,directed=False,indices=starts,min_only=True,return_predecessors=True)
        return seed[source]

    def even(self, label, fixed, rounds=14):
        """A majority of the neighbours, weighed by the edge they share and less across a crease: borders lose their teeth."""
        a, b = self.pair.T
        k = self.edge*(1-.75*np.clip(self.hollow,0,1))
        for _ in range(rounds):
            votes = np.zeros((len(label),len(NAMES)))
            np.add.at(votes,(a,label[b]),k)
            np.add.at(votes,(b,label[a]),k)
            votes[np.arange(len(label)),label] += .34*votes.sum(1)
            label = np.where(fixed,label,votes.argmax(1))
        return label

    def drop(self, label, least):
        """Islands smaller than that (mm2, by name) go to the neighbour with the longest border."""
        for _ in range(8):
            piece, size = self.islands(label)
            want = np.array([least.get(n,6.) for n in NAMES])[label]
            small = size[piece]<want
            if not small.any():
                break
            a, b = self.pair.T
            votes = {}
            for i,j,w in zip(np.r_[a,b],np.r_[b,a],np.r_[self.edge,self.edge]):
                if small[i] and piece[i]!=piece[j]:
                    votes.setdefault(piece[i],np.zeros(len(NAMES)))[label[j]] += w
            for k,vote in votes.items():
                label[piece==k] = vote.argmax()
        return label


def segment(a, b, p):
    """How far points are from a bone, and where along it (0 to 1)."""
    t = np.clip((p-a)@(b-a)/((b-a)@(b-a)),0,1)
    return np.linalg.norm(p-a-t[:,None]*(b-a),axis=1), t


def main():
    d = dict(np.load(here/'phase1.npz',allow_pickle=False))
    s = Skin(d)
    c, hsv, lab = colours(d)
    hue, sat, val = hsv.T
    x, y, z = s.p.T
    bones = list(d['bones'])
    weight = d['w'][s.f].mean(1)
    of = lambda *names: weight[:,[bones.index(n) for n in names]].sum(1)
    joint = {b:d['head'][i].astype(float) for i,b in enumerate(bones)}
    violet = (hue>235)&(hue<325)&(sat>.34)&(val>.16)
    indigo = violet&(hue<281)
    ivory = (val>.42)&(sat<.17)
    tan = (val>.42)&(hue>8)&(hue<42)&(sat>.17)&(sat<.45)
    gold = (hue>25)&(hue<52)&(sat>.45)&(val>.33)
    dark = (val<.34)&~violet
    ink = val<.34
    upper_r, _ = segment(joint['RightArm'],joint['RightForeArm'],s.p)
    lower_r, tr = segment(joint['RightForeArm'],joint['RightHand'],s.p)
    arm_r = np.minimum(upper_r,lower_r)
    lower_l, tl = segment(joint['LeftForeArm'],joint['LeftHand'],s.p)
    seed = np.full(len(s.f),-1)
    fixed = np.zeros(len(s.f),bool)
    def put(name, where, least=1.5, sure=False):
        where = s.sure(where,least) if least else where
        seed[where] = NAMES.index(name)
        if sure:
            fixed[where] = True
    # from the feet up
    put('sandal',z<6.0,0)
    put('shin',(z>7.0)&(z<17.6)&(np.hypot(abs(x)-8.2,y)<3.6),0)
    legs = (z>19.0)&(z<50)&(abs(x)<13)
    put('hakama',legs&dark&(y>-6.5))
    put('hakama',legs&ink&(sat<.3)&(x>1)&(y>-4.5))
    put('hakama',legs&(x>1)&(z<34.8),0)
    put('sash',(z>19)&(z<50.3)&violet&(x<4)&(hue<296),3.)
    put('sash',(z>21)&(z<40)&(x<-3)&ivory)
    put('rope_ivory',(z>50.85)&(z<51.85)&ivory&(abs(x)<7),0)
    put('rope_violet',(z>52.15)&(z<54.0)&violet&(abs(x)<7)&(np.hypot(x,y)>2.5),0)
    put('gi',(z>54.6)&(z<66)&dark&(x>-5.2)&(x<5.2)&(y<2)&(y>-5.6),6.)
    put('gi',(z>54.6)&(z<69)&dark&(x>-6)&(x<5.6)&(y>0)&(y<5)&(s.n[:,1]>-.2)&(z<55.2+.97*(x+6.8)),6.)
    hang = (z>33)&(z<51.5)&(x>.4)&(x<6.6)&(y<-4.4)&ivory
    put('tassels',hang&(z<47.5))
    put('knot',(z>47.8)&(z<54.3)&(y<-4.9)&(x>.9)&(x<5.4)&ivory)
    # his right arm, and the shawl round it
    far_r = (x<-7.5)&(z>46)&(z<70)
    put('skin_r',far_r&tan&(arm_r<3.4),.8)
    put('wrap_r',(tr>.2)&(tr<.8)&(lower_r<2.9)&ink&(z<57)&(x<-15),2.)
    put('glove',(of('RightHand')>.55)&(x<-20.8)&(z<50),0)
    put('shawl',(z>54)&(z<73.4)&ivory&(x>-28)&((x<5.6)|(z>67.5)),1.)
    put('shawl',far_r&dark&(arm_r>3.7)&(z>51.5)&(x>-27.5)&(z>-.75*(x+27)+48),.8)
    # the left arm
    put('skin_l',(x>7)&(x<12.5)&(z>56)&tan,1.)
    put('skin_l',(x>8.2)&(x<12.2)&(z>56)&(of('LeftArm')>.6),0)
    put('chitin',(of('LeftForeArm')>.5)&(tl>.28)&(tl<.78)&(lower_l<4),2.)
    put('ring',(x>17.5)&violet&(hue>270)&(sat>.45)&(z<54)&(z>46),2.)
    put('claw',(of('LeftHand')>.5)&(z<48.)&(x>20)&~((hue>270)&(sat>.45)&(z>46)&violet),0)
    # head
    neck = np.hypot(x,y+.3)
    put('hair',(z>74.6)&ivory&(y>-5.5)&(abs(x)>2.6))
    put('face',(z>74.2)&(z<77.9)&(y<-4.2)&(abs(x)<2.9),0)
    put('face',(z>71.4)&(z<74.2)&(neck<3.1)&dark)
    put('face',(z>71.8)&(z<75)&(y<-3.6)&(abs(x)<3)&dark)
    put('shawl',(z>69)&(z<73.6)&(neck>3.9)&(neck<5.9)&(y>-3),0)
    put('hair',(z>83.3),0)
    put('hair',(z>75.2)&dark&(y>.5)&(x>-5.5))
    put('hair',(z>74.2)&dark&(x>4.4))
    put('band',(z>77.6)&(z<83)&violet&(x>-4.3)&(x<5),1.)
    put('streamers',(z>72)&(z<81.5)&violet&(x<-5.3),1.)
    put('clasp',gold&(z>57)&(z<69.5)&(y<-3)&(x<1),.6)
    label = s.grow(seed,lab)
    label = s.even(label,fixed)
    label = s.drop(label,dict(hair=3.,clasp=2.,shawl=5.,sash=8.,gi=12.,hakama=20.,skin_r=4.,face=6.,chitin=12.,skin_l=8.,knot=3.,wrap_r=12.,glove=12.,rope_violet=2.5,rope_ivory=2.5,tassels=3.))
    label = s.even(label,fixed,4)
    d.update(region=label.astype(np.int32),names=np.array(NAMES),colour=c.astype(np.uint8))
    return d, dict(seed=seed,skin=s,hsv=hsv)


def save(d):
    """Never missing and never half written: beside it first, then in its place."""
    new = here/f'phase1.{os.getpid()}.npz'
    np.savez_compressed(new,**d)
    import time
    for _ in range(50):
        try:
            os.replace(new,here/'phase1.npz')
            return
        except PermissionError:         # somebody reads it just now
            time.sleep(.2)
    raise SystemExit('phase1.npz is in use')


if __name__=='__main__':
    d, _ = main()
    save(d)
    for k,n in enumerate(NAMES):
        print(n,int((d['region']==k).sum()))
