"""What swings on Corrupted Rem: the two torn tails of his coat, the two ends of his headband, the ends of his belt, the ribbon of his sword, and how his ponytail moves. Needs Blender.

Each is a few chains (costume.py) with a sheet laid over them, painted with the owner's own drawing of that piece (corrupted_rem_cloth.png, out of hollow-rem-parts.png): so the torn hems are his.
Wind is the clip's field: 0 hangs, .3 is his stance, 1.3 streams straight back, below 0 it blows from behind.
"""
from math import cos, radians, sin
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z
from characters.raikon_parts import BEHIND, Shape, catmull

# The coat falls apart into torn strips on each side of him: a broad one from his hip, whose hem runs down to the rear, and one from his back that flies higher. Of each chain: where it hangs,
# degrees round from ahead (corrupted_rem_body.npz has the cloth of the owner's model there: rim), how long it is, mm, and how much of the wind it takes: a strip opens like a fan. Then its cell of the picture.
STRIPS = (((46,92,138),(29.,38.,47.),(.18,.62,1.12),1), ((104,142,177),(31.,34.,36.),(1.5,2.2,3.1),0))
LINKS = 8
RIBBONS = ((18.5,2.6,.0),(20.5,3.0,1.))     # length, half breadth at its tips, how much lower the second flies
BELT = ((22.5,1.25),(16.5,1.05))


def even(path, count):
    """count points at even distances along a line."""
    p = np.array([tuple(q) for q in path])
    s = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))])
    return [V([np.interp(t,s,p[:,k]) for k in range(3)]) for t in np.linspace(0,s[-1],count)]


class Cloth:
    def sheet(self, name, grid, cell, turn=False):
        """A cloth with one of the eight drawings of the atlas on it. grid: (across, down, 3), in the world."""
        m, n, _ = grid.shape
        new = name not in self.parts
        if new:
            s = self.models[name] = Shape()
            s.vertices = [V(p) for p in grid.reshape(-1,3)]
            s.faces = [(i*n+k,(i+1)*n+k,(i+1)*n+k+1,i*n+k+1) for i in range(m-1) for k in range(n-1)]
            s.colors = ['cloth']*len(s.faces)
        ob = self.lay(name,'Hips',grid.reshape(-1,3),self.models[name],0,contour=False)
        if new:
            u, v = np.meshgrid(np.linspace(0,1,m),np.linspace(0,1,n),indexing='ij')
            u = 1-u if turn else u
            # Not quite to the rim of a cell: the next one begins there.
            u, v = .004+.992*u, .004+.990*v
            at = np.stack([(cell%4+u)/4,1-(cell//4+v)/2],-1).reshape(-1,2)
            corner = np.empty(len(ob.data.loops),int)
            ob.data.loops.foreach_get('vertex_index',corner)
            ob.data.uv_layers.new(name='paint').data.foreach_set('uv',at[corner].astype(np.float32).ravel())
            self.cloth_contour(name,ob)
        rest = (self.rig.matrix_world@self.bone('Hips').matrix).to_quaternion().inverted()@X
        self.sheets_ink[name].location = rest*BEHIND
        return ob

    def strip(self, path, half, across, fine=(5,17), bow=0.):
        """A band along a chain. half: breadth at each of its points. across: which way it is broad there."""
        p = catmull(len(path),fine[1])@np.array([tuple(q) for q in path])
        w = np.interp(np.linspace(0,1,fine[1]),np.linspace(0,1,len(half)),half)
        t = np.gradient(p,axis=0)
        a = np.array([tuple(across(k/(fine[1]-1))) for k in range(fine[1])])
        a = a-t*((a*t).sum(1)/np.maximum(1e-6,(t*t).sum(1)))[:,None]
        a /= np.linalg.norm(a,axis=1)[:,None]+1e-9
        side = np.cross(t,a)
        side /= np.linalg.norm(side,axis=1)[:,None]+1e-9
        u = np.linspace(-1,1,fine[0])
        return p[None]+a[None]*(u[:,None]*w[None])[...,None]+side[None]*((u**2)[:,None]*w[None]*bow)[...,None]

    def limbs(self, travel, thigh, shin):
        """His legs, for cloth to hang over."""
        return [(a+travel,b+travel,r) for s in self.legs_now.values() for a,b,r in ((s[0],s[1],thigh),(s[1],s[2],shin))]

    # ---- the tails of his coat ----
    def tails(self, frame, travel, speed, spin, draw):
        hip, q = self.position('Hips'), self.frame('Hips')
        down, flat = self.fall()
        legs = self.limbs(travel,6.3,4.2)
        s = self.strength
        for side,sg in (('Right',-1),('Left',1)):
            rim = self.rim_now[side]
            for n,(columns,longs,takes,cell) in enumerate(STRIPS):
                chains = []
                wave = self.wave(frame,.19,1.1*(side=='Left')+1.3*n)
                # His far side is the one that shows behind him, so it flies a little higher.
                far = 1.3 if side=='Left' else 1.
                for i,(c,long,take) in enumerate(zip(columns,longs,takes)):
                    lean = self.lean*take*far
                    start = [V(p) for p in rim[3*n+i][:3]]            # from the belt over his hip they lie as the owner's model has them
                    fan = (.42 if n else .20)*(i-1)*min(1.,abs(lean)/1.6)        # blown level, a strip still opens: its rear edge up, its front edge down
                    out = q@V((sg*sin(radians(c)),-cos(radians(c)),0))
                    out.z = 0
                    ripple = self.wave(frame,.19,1.1*(side=='Left')+1.3*n+.5*i)
                    way = lambda t: (down+Y*lean*(1-.8*flat)*(.55+.75*t)+out*(.13-.05*n)*(1-.5*flat)+V((sg*.05*ripple,.10*ripple*(.4+abs(s)),.05*ripple+.05*wave*abs(s)+fan*(1-.8*flat)))).normalized()
                    last, path = start[-1], list(start)
                    step = (long-(start[0]-start[-1]).length)/9
                    first = (start[-1]-start[1]).normalized()
                    for k in range(9):
                        t = min(1,(k+.6)/2.)
                        last = last+(first*(1-t)+way(k/8)*t).normalized()*step
                        path.append(last)
                    path = even(path,LINKS)
                    force = V((.05*spin*sg,.05*s+.03*wave*(.5+abs(s)),-.05))+Y*(.10*speed)
                    chain = self.solve(f'{side} tail {n} {i}',[p+travel for p in path],force,.30,.72,legs,.8)
                    # Round his hips it stays on him, whatever the rest does.
                    chains.append([(p-travel).lerp(g,1-min(1,max(0,(k-.4)/1.6))) for k,(p,g) in enumerate(zip(chain,path))])
                if draw:
                    p = np.array([[tuple(v) for v in c] for c in chains])
                    p = np.tensordot(catmull(3,9),p,axes=(1,0))
                    p = np.moveaxis(np.tensordot(catmull(LINKS,27),p,axes=(1,1)),0,1)
                    p = self.before_him(p,1.5-.6*n)
                    # The outer side of the cloth is the one its faces look to.
                    p = self.heaped(p,down,n+2*(side=='Left'))
                    self.sheet(f'{side} coat tail {n}',p if side=='Right' else p[::-1],cell,turn=side=='Right')
                    self.tail_grids[side,n] = p

    @staticmethod
    def heaped(p, down, seed):
        """Cloth that comes to the deck lies on it in a low heap, one edge of it over the other, and not cut off along a line: its torn end is seen. What would be under the deck is pushed along it."""
        m, n, _ = p.shape
        i, t = np.meshgrid(np.linspace(0,1,m),np.linspace(0,1,n),indexing='ij')
        edge = i if seed%2 else 1-i
        floor = .5+np.clip(t*1.6,0,1)*(3.3*edge+.7*np.sin(9*t+4*i+1.9*seed))+.25*np.sin(13*t+seed)
        floor = np.maximum(.4,floor)
        under = np.maximum(0,floor-p[...,2])
        p[...,2] += under
        way = down.y if abs(down.y)>.3 else 1.
        p[...,1] += under*(.30 if way>0 else -.30)*t
        return p

    def before_him(self, p, gap=.7):
        """Cloth on our side of him lies before his legs and his trunk, cloth on his far side behind them, however full his trousers are: it is moved along the camera's axis alone."""
        near = np.clip((self.position('Hips').x+1.5-p[...,0])/3,0,1)
        p[...,0] = near*self.flesh.laid(p,-1,gap)+(1-near)*self.flesh.laid(p,1,gap)
        return p

    # ---- the ends of his headband ----
    def ribbons(self, frame, travel, speed, spin, draw):
        at, q = self.knot_now
        s = self.strength
        down, flat = self.fall()
        back = q@Y
        for k,(long,wide,low) in enumerate(RIBBONS):
            wave = lambda n: self.wave(frame,.23,n*.9+1.7*k)
            path, last = [at], at
            for n in range(1,8):
                t = n/7
                # a wind from ahead carries them out behind him; their own weight bends them down toward the tips
                carry = min(1.,.22+1.9*abs(s))*(1 if s>=-.05 else -1)
                lie = Y*carry+V((0,0,-.26-.34*low-(1-abs(carry))*1.1))+V((0,0,.42*sin(2.6*t+.4+1.1*low)*min(1,abs(carry)*1.3)))-Z*(.30+.25*low)*t*t
                lie = lie.lerp(down+Y*.2,flat*.6)+V((.10*wave(n),.0,.16*wave(n)*(.35+abs(s))*t))
                last = last+lie.normalized()*(long/7)
                path.append(last)
            force = Y*(.06*s+.16*speed)+V((.05*spin,0,-.03+.03*wave(4)))
            chain = [p-travel for p in self.solve(f'Ribbon {k}',[p+travel for p in path],force,.28,.74,(),.8)]
            if draw:
                chain = [p+X*(.5*k-.2) for p in chain]
                def across(t, k=k):
                    return Z*1.+X*(.5*sin(2.2*t+.6+1.4*k)*(1-t))
                half = [.95,1.0,1.25,1.7,2.1,wide*.95,wide,wide*1.02]
                # the drawing flies to the left: its upper edge is the upper edge here
                self.sheet(f'Ribbon {k}',self.on_deck(self.strip(chain,half,across)),(3,4)[k],turn=True)

    # ---- the ends of his belt ----
    def belt(self, frame, travel, speed, spin, draw):
        """Two flat ends of cloth that hang straight from the knot."""
        at, q = self.belt_now
        legs = self.limbs(travel,5.2,4.)
        down, flat = self.fall()
        for k,(long,wide) in enumerate(BELT):
            wave = self.wave(frame,.21,1.3*k)
            way = (down+Y*min(.34,self.lean*.10)+q@V((.05-.20*k,-.04,0))+Y*.04*wave).normalized()
            path = [at+way*(long*n/5) for n in range(6)]
            chain = [p-travel for p in self.solve(f'Belt {k}',[p+travel for p in path],Y*(.03*self.strength+.08*speed)+V((.04*spin,0,-.05)),.46,.62,legs,.8)]
            if draw:
                # Broadside to us as far as his hips allow: a band seen on its edge would be a cord.
                side = (q@X)*.55+Y*.8*(1 if (q@X).y>0 else -1)
                grid = self.strip([p+q@V((.3-1.3*k,-.3*k,0)) for p in chain],[wide*.75,wide*.95,wide,wide,wide*1.04,wide*1.06],lambda t: side,(4,13))
                if (np.cross(grid[1,0]-grid[0,0],grid[0,1]-grid[0,0]))[0]>0:
                    grid = grid[::-1]
                self.sheet(f'Belt end {k}',self.on_deck(self.before_him(grid,2.1+.5*k)),5)

    # ---- the ribbon of Zankyo ----
    def tassel(self, frame, travel, speed, spin, draw):
        if self.held[0].at=='none':
            at = self.position('Hips')
        else:
            at = self.pommel_now
        down, flat = self.fall()
        for k in (0,1):
            wave = self.wave(frame,.27,2.1*k)
            way = (-Z+Y*min(1.6,self.lean*(.25+.35*k))+V((.1*(k-.5),.12*wave,0))).normalized()
            path = [at+way*(7.6-1.4*k)*n/4 for n in range(5)]
            chain = [p-travel for p in self.solve(f'Tassel {k}',[p+travel for p in path],Y*(.05*self.strength+.12*speed)+V((0,0,-.06)),.28,.70,(),.8)]
            if draw:
                self.sheet(f'Sword ribbon {k}',self.on_deck(self.strip([p-X*(.15+.1*k) for p in chain],[.3,.45,.75,.95,1.0],lambda t: Y*.9+X*.3,(4,9))),(3,4)[k]).hide_render = self.held[0].at=='none'
                self.sheets_ink[f'Sword ribbon {k}'].hide_render = self.held[0].at=='none'

    # ---- his ponytail ----
    def swing_tail(self, frame, travel, speed, spin, draw):
        """How far each part of the tail is carried from where it was drawn, by how far down the tail it is."""
        at, q = self.tie_now
        s = self.strength
        way = (q@V((0,.97,.10))).lerp(Y,.0)
        wave = lambda n: self.wave(frame,.2,n*.7)
        guide = [at+way*(11.*n/5)+V((0,(s-.3)*.35*n*n/5*1.2,(-(.3-s)*.55 if s<.3 else (s-.3)*.35)*n*n/5+.07*n*wave(n)*(.4+abs(s)))) for n in range(6)]
        chain = [p-travel for p in self.solve('Ponytail',[p+travel for p in guide],Y*(.04*s+.10*speed)+V((.05*spin,0,-.015)),.42,.66)]
        rest = [at+way*(11.*n/5) for n in range(6)]
        return at, way, np.array([tuple(a-b) for a,b in zip(chain,rest)])
