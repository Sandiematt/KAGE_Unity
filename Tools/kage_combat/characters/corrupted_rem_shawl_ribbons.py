"""What is left of Rem's shawl in phase 3: broad torn ribbons that burst out from both shoulders and curl like smoke, the pieces that stand round his neck like a ruff, and the remnant behind it. Needs Blender.

They are drawn in corrupted_rem_shawl_torn.py, over his picture. At rest the ribbons are the picture itself. Each rides on one simulated cord along its middle line, and every point of it turns with the cord where it is."""
import numpy as np
from characters.corrupted_rem_cut import catmull, join
from characters.corrupted_rem_shawl_cloth import Cloth, curve, cut, tips
from characters.corrupted_rem_shawl_torn import bend, drawings, smooth

CHEST, KNOTS, FINE = 'Spine2', 17, 160
TILT = .3                       # mm of depth for each mm across a ribbon, so that none is a flat card from the side
# ---- the remnant behind his neck: share from his right shoulder to his left; its upper edge; its lower edge -----------------------------------------------------------------------------------
MANTLE = [(0,(-12.4,-.4,68.6),(-13.6,2.8,65.2)), (.14,(-8.6,2.2,70.6),(-9.8,5.8,64.6)), (.3,(-4.6,4.,71.6),(-5.2,7.2,63.6)), (.5,(0,4.8,71.8),(0,7.7,63.)),
          (.7,(4.6,4.,71.6),(5.2,7.2,63.6)), (.86,(8.6,2.2,70.6),(9.8,5.8,64.6)), (1,(12.4,-.4,68.6),(13.6,2.8,65.2))]
MANTLE_SIZE = (30.,9.)
# its outline and what is drawn on it, as in corrupted_rem_shawl_torn.py: a smooth curve through the points, sharp where there is a third number
MANTLE_EDGE = smooth([(0,2.8,1), (2.2,1.3), (6,.4), (11,.5), (15,.2), (19,.5), (24,.4), (27.8,1.3), (30,2.8,1), (28.9,4.4), (27.6,5.), (26.9,7.4), (27.2,11.6,1), (25.5,8.6), (24.5,6.3), (23.3,5.8), (22.2,7.2), (21.6,10.8), (21.,17.4,1), (19.7,11.), (18.7,8.), (17.5,6.8), (16.3,7.6), (15.5,11.,1),
                      (14.6,7.8), (13.5,6.6), (12.5,7.8), (12.,11.), (11.4,15.4,1), (10.3,10.), (9.3,7.), (8,6.), (6.8,7.4), (5.6,12.8,1), (4.8,8.), (3.6,5.8), (1.7,4.7)])
MANTLE_DRAWN = [(p,smooth(ring)) for p,ring in (
    ('linen',[(-2,2.8,1), (-1,-2,1), (31,-2,1), (32,2.8,1), (28.6,3.4), (27.2,3.9), (26.5,5.4), (26.6,8.4,1), (25.2,6.2), (24.3,4.5), (23.2,4.2), (21.9,5.4), (21.3,8.2), (20.8,12.6,1), (19.7,8.2), (18.6,5.8), (17.4,4.9), (16.2,5.6), (15.5,7.8,1), (14.6,5.6), (13.4,4.8), (12.4,5.8),
              (11.9,8.), (11.4,11.,1), (10.3,7.4), (9.3,5.2), (8,4.4), (6.7,5.2), (5.8,8.8,1), (4.9,5.8), (3.6,4.2), (1.6,3.5)]),
    ('linen_mauve',[(24.6,1.6,1), (22.,3.), (20.7,5.6), (20.8,12.4,1), (19.6,8.), (19.4,4.6), (21.4,2.4)]), ('linen_mauve',[(15,1.4,1), (12.6,3.), (11.3,5.4), (11.4,10.8,1), (10.2,7.2), (10.2,4.2), (12.,2.2)]), ('linen_mauve',[(7.8,1.5,1), (6.,3.2), (5.4,5.2), (5.8,8.6,1), (4.6,5.4), (4.8,3.)]),
)]


def unit(v):
    return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)


def corners(edge, least=35):
    """The sharp points of a smooth outline, with the run of the edge to both sides of them: what tips() looks at."""
    a, b = edge-np.roll(edge,1,0), np.roll(edge,-1,0)-edge
    turn = np.degrees(abs(np.arctan2(a[:,0]*b[:,1]-a[:,1]*b[:,0],(a*b).sum(1))))
    return edge[(turn>least)|(np.arange(len(edge))%4==0)]


def between(a, b):
    """Turns (n,3,3) that bring the directions a to b the shortest way."""
    k, c = np.cross(a,b), (a*b).sum(-1)
    s = np.zeros((len(a),3,3))
    s[:,0,1], s[:,0,2], s[:,1,0], s[:,1,2], s[:,2,0], s[:,2,1] = -k[:,2], k[:,1], k[:,2], -k[:,0], -k[:,1], k[:,0]
    return np.eye(3)+s+s@s/np.maximum(1+c,.05)[:,None,None]


class Ribbon:
    """One ribbon with its loose scraps, on a cord of KNOTS points."""
    def __init__(self, kit, name, made):
        self.kit, self.name, self.wind, self.rise, self.lies = kit, name, made['wind'], made['rise'], made['lies']
        fine = bend(made['line'],.1)
        along = np.r_[0,np.cumsum(np.linalg.norm(np.diff(fine,axis=0),axis=1))]
        at = lambda n: np.stack([np.interp(np.linspace(0,along[-1],n),along,fine[:,k]) for k in range(3)],1)
        self.knots, self.line = at(KNOTS), at(FINE)
        self.way = unit(np.gradient(self.line,axis=0))
        self.side = -1. if name[0]=='r' else 1.
        self.cloths = []
        for k,(edge,drawn) in enumerate(made['pieces']):
            black = made['black'] or k
            flat, faces, paints = cut(edge,(),drawn,.7,'chitin_dark' if black else 'linen')
            far = ((flat[:,None]-self.line[None][:,:,[0,2]])**2).sum(-1)
            share = np.exp(-(far-far.min(1,keepdims=True))/1.2)                   # the place on the cord a point belongs to, without a jump where the cord bends
            t = (share*np.linspace(0,1,FINE)).sum(1)/share.sum(1)
            if k:
                t[:] = t.mean()
            on = self.at(self.line,t)
            way = unit(self.at(self.way,t))
            off = flat-on[:,[0,2]]
            across = off[:,1]*way[:,0]-off[:,0]*way[:,2]
            rest = np.c_[flat[:,0],on[:,1]-across*TILT*self.side+.25*k,flat[:,1]]
            cloth = Cloth(kit.rem,f'{name} {k}',flat,faces,paints,lambda p: p,.2,line=.1,outer=.3,thin=tips(corners(edge),flat,75,2.,.05))
            self.cloths.append((cloth,rest-on,t))

    @staticmethod
    def at(rows, t):
        """Rows evenly along the cord, read at t."""
        x = t*(len(rows)-1)
        i = np.minimum(x.astype(int),len(rows)-2)
        return rows[i]+(rows[i+1]-rows[i])*(x-i)[:,None]

    def move(self, draw):
        kit, r = self.kit, self.kit.rem
        turn = kit.yaw()
        arm = 'RightArm' if self.side<0 else 'LeftArm'
        t = np.linspace(0,1,KNOTS)[:,None]
        # it hangs from his shoulder and stays upright however far he leans; only what is drawn on a collar bone lies on his chest
        free = r.joint(arm)+(self.knots-r.rest[arm])@turn.T
        lying = np.clip((self.lies*1.3-t)/max(self.lies*.6,.01),0,1) if self.lies<1 else np.ones_like(t)
        lying = lying*lying*(3-2*lying)
        guide = free*(1-lying)+r.put(CHEST,self.knots)*lying
        steps = np.diff(guide,axis=0)
        size, t = np.linalg.norm(steps,axis=1,keepdims=True), t[1:]
        way = steps/size
        gust = self.wind*(max(0,r.wind-.3)*1.6+min(r.speed,1.5)*.9)*np.clip(t*1.5-.1,0,1)*(1-lying[1:])
        beat = r.now*.17-t*5.5+kit.names.index(self.name)*1.9
        lift = np.cross(way,[0,1.,0])
        way = unit(way+np.array([0,1.,.12+self.rise])*gust+(lift*np.sin(beat)*.14+np.array([0,1.,0])*np.cos(beat*.8)*.12)*t*(1-lying[1:]))
        guide = np.concatenate([guide[:1],guide[:1]+np.cumsum(way*size,0)])
        cord = r.hang('ribbon '+self.name,guide,r.breeze(.3)+np.array([0,0,.045]),.42,.55,())
        if not draw:
            return
        line = catmull(np.linspace(0,1,FINE),KNOTS)@cord
        now, was = unit(np.gradient(line,axis=0)), unit(self.way@turn.T)
        turns = between(was,now)@turn
        for cloth,off,t in self.cloths:
            x = t*(FINE-1)
            i = np.minimum(x.astype(int),FINE-2)
            part = (x-i)[:,None]
            a, b = (np.einsum('nij,nj->ni',turns[i+k],off) for k in (0,1))
            cloth.lay(self.at(line,t)+a*(1-part)+b*part)


class Mantle:
    """The remnant that still lies round the back of his neck, from shoulder to shoulder."""
    def __init__(self, kit):
        self.kit = kit
        flat, faces, paints = cut(MANTLE_EDGE,(),MANTLE_DRAWN,.8,'chitin_dark')
        at = curve([(k[0],*k[1],*k[2]) for k in MANTLE],flat[:,0]/MANTLE_SIZE[0])
        v = flat[:,1:]/MANTLE_SIZE[1]
        belly = np.sin(np.pi*np.clip(v,0,1))*.5
        self.rest = at[:,:3]*(1-v)+at[:,3:]*v+unit(at[:,:3]*[1,1,0]+[0,1.5,0])*belly
        self.cloth = Cloth(kit.rem,'mantle',flat,faces,paints,'linen_mauve',.25,line=.1,outer=.3,thin=tips(corners(MANTLE_EDGE),flat,75,2.,.05))
        w = np.zeros((len(flat),len(kit.rem.bones)))
        for side,s in (('Right',-1),('Left',1)):
            w[:,kit.rem.index[side+'Arm']] = .4*np.clip((self.rest[:,0]*s-6)/6,0,1)
        w[:,kit.rem.index[CHEST]] = 1-w.sum(1)
        self.weights = w

    def move(self, draw):
        if draw:
            self.cloth.lay(self.kit.rem.skin(self.rest,self.weights))


def ribbons(kit):
    made = drawings()
    kit.names = list(made)
    return [Mantle(kit),*(Ribbon(kit,name,m) for name,m in made.items())]
