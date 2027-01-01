"""Takashi's cloak: the long sleeveless cloak with its standing collar, its armholes and its gold waves, the capelet over it, the clasp at his throat with its tassel, and what
phase III lays over them: two plates of light on his shoulders and a clasp that burns. Needs Blender. Millimetres, upright: +X his left, -Y ahead, +Z up.

The cloak is one sheet of cords that hang from under his arms. They are led by one of two shapes: in his stances by
STREAMS, as in the owner's picture of phase I, where the wind carries it out behind him; where he stands upright it hangs, as on the owner's turnaround. The print on it is drawn by takashi_cloak_cloth.py.
The capelet is a shell of layers in the axes of his chest: EDGES are the lower edges of them, and all of them run to the clasp.
"""
import json
import os
from math import acos, atan2, cos, degrees, pi, radians, sin, tau
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Vector as V
from costume import X, Y, Z, smooth, srgb
from wardrobe import SIDES, axes
from characters.raikon_parts import Shape, catmull
from characters.shizune_parts import Screen
from characters.takashi_cloak_shape import BEHIND_HIM, CAPELET, CLOTH, DECK, HIPS, PX, STREAMS, WAIST

LIES = Path(__file__).with_name('takashi_cloak_lies.json')
ROUND = np.array([s[0] for s in STREAMS])
WAYS = np.array([[s[1],*(v for p in s[2:] for v in p)] for s in STREAMS],float)     # of each cord: how near, and the places on its way, x and y in turn
STANDS = 44.2                           # mm from the deck to his hips in his stances, in which STREAMS was drawn
LINKS, FINE, UPPER, LOWER = 8, 10, 20, 40
HUNG = 2.7                              # the section of his trunk the cords hang from
FOOT = 34                                # degrees from ahead its front corners hang at
RISES = np.linspace(5.75,HUNG,UPPER)
FOLDS = [(.182,.25,.020,1.),(.240,.30,.020,1.),(.412,.16,.022,1.),(.500,.12,.026,1.)]        # round the cloth, where it begins, how fast it opens, where it ends
HOLE = (91,3.92,17,1.0)                 # an armhole: degrees from ahead, section, half its breadth and height in them

# The capelet: degrees round from ahead: mm from the middle of his neck, mm over the clasp. The rim of the collar first, the gold hem last.
EDGES = [[(8,5.3,.4),(30,5.3,1.2),(60,5.1,2.6),(90,5.2,4.2),(135,5.5,5.3),(180,5.6,5.5)],
         [(10,5.7,.0),(30,6.7,-.1),(60,8.0,.6),(90,8.8,1.7),(135,8.9,2.2),(180,8.4,2.3)],
         [(13,5.8,-.3),(30,7.7,-1.2),(60,10.6,-1.3),(90,12.4,-.9),(135,12.0,-1.1),(180,10.9,-1.1)],
         [(16,5.9,-.7),(30,8.5,-2.7),(60,13.0,-4.2),(90,15.5,-4.7),(135,14.6,-4.9),(180,12.4,-4.7)],
         [(20,5.8,-.7),(30,8.6,-3.2),(60,14.9,-8.8),(90,18.8,-10.9),(135,17.0,-11.5),(180,13.9,-10.7)]]
def even(edge):
    """An edge at every degree from ahead to the nape, without a corner in it."""
    a = np.arange(-40,221)
    b = np.where(a>180,360-a,a)
    table = np.array([np.interp(b,[p[0] for p in edge],[p[k] for p in edge]) for k in (1,2)])
    w = np.exp(-(np.arange(-30,31)/10.)**2)
    return np.array([np.convolve(np.pad(row,30,'edge'),w/w.sum(),'valid') for row in table])[:,40:221].T


EDGES = [even(e) for e in EDGES]
BANDS = [.75,.70,.74,0,1.10]            # mm of gold along each
TURNS = 61                              # its rings from the clasp to the nape, each side


# The plates of phase III in the owner's picture, px: (left, middle, right) of the upper and of the lower edge of each lame; short bright dashes on the first, waves on the last.
THROAT = (628,283)
PLATES = {-1: dict(lames=[(((405,245.5),(472,231.7),(533,242.5)),((377,278.7),(480,256),(542,263))), (((385,281),(480,263.5),(539,269.5)),((361.7,312.5),(480,283.7),(536.7,290))),
                          (((371,315),(480,289.8),(537.5,296.7)),((331,378),(475,325.3),(527,328.7)))],
                   dashes=[((427.5,254.2),(446.7,248.8)),((461.7,247),(480,245)),((494.7,246.2),(512.5,247))],
                   waves=[((406.7,325),(424,308.3),(440,314.5)),((427.5,321.7),(441.7,310.8),(454.2,315)),((440.8,313.3),(451.7,299.2),(468.3,307.5)),((454.2,315),(466.7,307.5),(478.3,313.3)),
                          ((468.3,307.5),(481.7,300.8),(499.2,309.7))]),
          1: dict(lames=[(((683.4,256.2),(716,250),(755,256.2)),((681.9,265.6),(725,265),(769.4,273.4))), (((682.5,266.9),(725,267),(764.7,274.5)),((685,276.5),(729,277),(778.8,289))),
                         (((685,278.3),(729,278.3),(774,290)),((688,296.2),(738,300),(794.4,321)))],
                  dashes=[((693,258),(702,257)),((709,257),(719,257)),((731,258.5),(742,261))],
                  waves=[((703,288),(711,283.5),(718,288)),((714,289),(722,283),(730,289)),((726,288),(736,284),(744,291)),((738,290),(746,286),(753,294))])}


def ease(t):
    t = max(0.,min(1.,t))
    return t*t*(3-2*t)


def clasp(lit=False):
    """A round medallion, facing +Z: a raised rim, a groove and a dome."""
    gold, groove, dome = ('molten','blaze','molten') if lit else ('gold','seam','gold')
    disc = Shape()
    form = [(-.5,1.5),(-.3,1.68),(.25,1.74),(.5,1.64),(.56,1.32),(.40,1.20),(.38,1.10),(.52,1.04),(.66,.78),(.74,.40),(.76,.02)]
    paints = [gold]*4+[groove]*2+[dome]*2+['whitehot' if lit else dome]*2
    def light(q):
        a = np.arctan2(q[:,1],q[:,0])
        r = np.hypot(q[:,0],q[:,1])
        return np.clip(np.where(r>1.15,.62*np.sin(a+.7)-.05,np.where(r>.6,.42*np.sin(a+.7),.10)),-1,1)
    disc.toned(lambda: disc.loft([[V((r*cos(tau*j/40),r*sin(tau*j/40),h)) for j in range(40)] for h,r in form],lambda i,j: paints[i]),light)
    return disc


class Cloak:
    def begin(self):
        """Once, when the costume is built."""
        self.paper('cloak','takashi_cloak.png','takashi_cloak_wind.png')
        self.glass, self.traced = {}, False
        for name,paint,part in (('pane',(255,138,24),.46),('haze',(255,140,24),.30),('faint',(255,150,40),.085)):
            m = self.glass[name] = bpy.data.materials.new('Light '+name)
            m.use_nodes = True
            nodes, link = m.node_tree.nodes, m.node_tree.links.new
            nodes.clear()
            end, mix, clear, glow = (nodes.new('ShaderNode'+n) for n in ('OutputMaterial','MixShader','BsdfTransparent','Emission'))
            glow.inputs[0].default_value, mix.inputs[0].default_value = (*srgb(paint),1), part
            if name=='pane':
                own = nodes.new('ShaderNodeAttribute')
                own.attribute_name = 'part'
                link(own.outputs['Fac'],mix.inputs[0])
            link(clear.outputs[0],mix.inputs[1]); link(glow.outputs[0],mix.inputs[2]); link(mix.outputs[0],end.inputs[0])
            m.surface_render_method = 'BLENDED'
            m.use_transparency_overlap = name=='faint'
            m.use_backface_culling = name!='pane'

    # ---- the cloak ----
    def streaming(self):
        """1 in his stances, where the cloak streams out behind him, 0 where he stands upright for the turnaround sheet (feet together) and it hangs."""
        front = (self.clip.get('stand') or {}).get('front',24)
        return float(self.read(self.clip,'stream',float(isinstance(front,list) or front>=10),self.now))

    def heading(self):
        """How far his hips are turned to us, degrees: 50 in his stance, 180 and more with his back to us."""
        q = self.frame('Hips')
        side, ahead = q@X, q@-Y
        # Leaning far over, one of the two stands on end and says nothing: both count by how level they lie.
        y, x = -side.y-ahead.x, side.x-ahead.y
        return degrees(atan2(y,x)) if abs(x)+abs(y)>1e-6 else 50.

    def lying(self):
        """0 as long as he stands on a leg, 1 when his trunk and both his legs are far from upright: on his back, or in the air."""
        up = (self.position('Neck')-self.position('Hips')).normalized()
        legs = max((self.legs_now[side][0]-self.legs_now[side][2]).normalized().z for side in SIDES)
        return ease((degrees(acos(max(-1,min(1,max(up.z,legs)))))-42)/30), up

    def led(self, deg, edge):
        """The way a cord streams that hangs so many degrees round from ahead: of the one that hangs there when he stands as in the picture, however he is turned now. Before him, where the
        cloak is open, it goes from the one edge to the other on our side of him."""
        turn = (self.heading()-50+180)%360-180
        # As long as he does not show us his back or his breast, it streams as it does in the picture.
        turn = 0. if abs(turn)<60 else (abs(turn)-60)*1.5*(1 if turn>0 else -1)
        u = ((-deg+turn-edge)%360)/(360-2*edge)
        if u<=1:
            return [np.interp(u,ROUND,WAYS[:,k]) for k in range(WAYS.shape[1])], float(np.interp(u,ROUND,np.arange(len(STREAMS))))
        t = (u-1)/(360/(360-2*edge)-1)
        way = WAYS[-1]*(1-t)+WAYS[0]*t
        way[0] = np.interp(t,[0,.25,1],[WAYS[-1][0],-12,WAYS[0][0]])
        return way, 0. if t>.12 else float(len(STREAMS)-1)

    def brink(self, k, s):
        """How many degrees from ahead its front edges are at a section of his trunk."""
        return np.interp(k,[HUNG,4.6,5.75],[44+46*s,40+22*s,34])

    def cloak_cloth(self, frame, travel, speed, spin, draw):
        """Cloak, capelet and tassel: chains, solved on every step."""
        self.sway(frame,travel,speed,spin,draw)
        s, hip = self.streaming(), self.position('Hips')
        blow = self.strength*(.25+.75*s)
        q = self.frame('Hips')
        down, up = self.lying()
        rise = hip.z-STANDS
        level = lambda z: z+rise if rise>0 else z*max(.2,hip.z/STANDS)      # the cloak goes up with him, and lies down on the deck when he sinks
        self.led_by = []
        stride = abs(self.legs_now['Right'][2].y-self.legs_now['Left'][2].y)
        edge = float(self.brink(HUNG,s))
        chains = []
        for c,(u,*_) in enumerate(STREAMS):
            deg = -(edge+(360-2*edge)*u)
            root = np.array(tuple(self.at(HUNG,deg,1.6)))
            t = np.linspace(0,1,LINKS+1)
            out = q@V((sin(radians(deg)),-cos(radians(deg)),0))
            # Hanging: out to a broad hem, the fronts shorter than the back.
            turn = radians(-(FOOT+(360-2*FOOT)*u))
            low = q@V((sin(turn),-cos(turn),0))
            foot = np.array((hip.x+low.x*24,hip.y+low.y*max(24,stride*.5+9)+2.5*blow,float(np.interp(abs(deg) if abs(deg)<180 else 360-abs(deg),[44,90,140,180],[15.2,10.2,6.6,5.4]))))
            foot[2] = level(foot[2])
            way, led = self.led(deg,edge)
            self.led_by.append(led)
            hangs = root+(foot-root)*np.stack([t**1.05,t**1.05,t],1)
            # Streaming: the way it goes in the picture.
            path = np.array([root]+[(hip.x+way[0]*min(1,.35+.22*i),hip.y+(HIPS-way[1+2*i])*PX,level((DECK-way[2+2*i])*PX)) for i in range(4)])
            line = catmull(len(path),60)@path
            far = np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(line,axis=0),axis=1))])
            streams = np.stack([np.interp(t*far[-1],far,line[:,k]) for k in range(3)],1)
            g = hangs*(1-s)+streams*s
            if down>0:
                # Off his feet it goes along his body, and sinks on the deck where there is one.
                along = root+np.array(tuple(-up*36+out*14))*t[:,None]
                along[:,2] -= t**1.3*(along[:,2]-1.5)*.85*max(0,1-max(0,hip.z-14)/20)
                g = g*(1-down)+along*down
            # The near front moves as one, so that its hem stays one curve.
            beat = c if s<.5 else .5*max(0,c-3)+.06*c
            gust = (.5+1.9*blow)*(1-.5*s)*(self.wave(frame,.21,beat*.55)+.4*self.wave(frame,.37,beat*1.1-1))
            free = t**1.6
            # In a run and in a blow (wind over .65, more than any stance has) it is torn up behind him.
            # Thrown back (wind below -.15) he leaves it behind: it swings in under him and past his legs.
            torn, swung = s*max(0.,min(1.1,self.strength-.65)), s*max(0.,min(1.,-.15-self.strength))
            g[:,1] += free*(gust*(.35+.65*s)+4*speed+9*torn-20*swung)
            g[:,2] += free*(.45*gust*s+1.4*spin+22*torn*(1-.45*led/len(STREAMS))+3*swung)
            g[:,2] = np.maximum(g[:,2],.9)
            chains.append(self.solve(f'Cloak {c}',[V(p)+travel for p in g],V((0,.01+.1*speed,-.02)),.34,.72,(),.8,leash=3.5))
        if draw:
            self.cloth_of(chains,travel,s)

    def cloth_of(self, chains, travel, s):
        """The sheet over its cords, its folds, and what of it is before him and what behind."""
        p = np.array([[tuple(v) for v in chain] for chain in chains])-np.array(tuple(travel))
        n = (len(STREAMS)-1)*FINE+1
        a, b = catmull(len(STREAMS),n), catmull(LINKS+1,LOWER)
        u, index = np.clip(a@ROUND,0,1), np.linspace(0,len(STREAMS)-1,n)
        u[0], u[-1] = 0, 1
        lower = np.tensordot(b,np.tensordot(a,p,axes=(1,0)),axes=(1,1)).transpose(1,0,2)
        upper = []
        for k in RISES:
            e = float(self.brink(k,s))
            upper.append(self.wall([k],-(e+(360-2*e)*u),float(np.interp(k,[HUNG,4.5,5.75],[1.6,1.3,.8])))[0])
        grid = np.concatenate([np.array(upper).transpose(1,0,2),lower[:,1:]],1)
        rows = grid.shape[1]
        v = np.concatenate([np.linspace(0,WAIST,UPPER),WAIST+(1-WAIST)*np.linspace(0,1,LOWER)[1:]])
        way = np.cross(np.gradient(grid,axis=0),np.gradient(grid,axis=1))
        way /= np.maximum(1e-6,np.linalg.norm(way,axis=2,keepdims=True))
        outward = grid[:,:UPPER]-grid[:,:UPPER].mean(0,keepdims=True)
        way = way if (outward*way[:,:UPPER]).sum()>0 else -way
        fall = np.clip((v-.24)/.5,0,1)[None,:]
        phase = u[:,None]*tau
        relief = (.55*np.sin(phase*8+.6)+.35*np.sin(phase*13+2.1+v[None,:]*1.4))*fall*np.clip((index[:,None]-3)/2,0,1) if s>.5 else 1.05*np.cos(phase*9)*fall
        outer = grid+way*relief[...,None]
        # A length of cloth is before him or behind him as a whole.
        q, e = self.frame('Hips'), float(self.brink(HUNG,s))
        low = np.clip((v-WAIST)/(1-WAIST),0,1)[None,:]
        round_ = np.radians((e+(360-2*e)*u[:,None])*(1-low)+(FOOT+(360-2*FOOT)*u[:,None])*low)
        side, ahead = (np.array(tuple(q@w)) for w in (X,-Y))
        hangs = -np.sin(round_)*side[0]+np.cos(round_)*ahead[0]
        # Which cord of the picture leads each of them now: in his stance its own.
        drawn = a@np.array(self.led_by) if np.abs(np.diff(self.led_by)).max()<8 else np.interp(index,np.arange(len(STREAMS)),self.led_by)
        before = np.repeat((drawn<BEHIND_HIM)[:,None],rows,1) if s>.5 else hangs<-.09
        cloud = self.cover()
        body = self.body_now = Screen(cloud)
        lit_way = np.cross(np.gradient(outer,axis=0),np.gradient(outer,axis=1))
        lit_way *= np.sign((lit_way*way).sum(2,keepdims=True))
        for _ in range(3):
            m = np.pad(lit_way,((1,1),(1,1),(0,0)),'edge')
            lit_way = m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2]
        lit_way /= np.maximum(1e-6,np.linalg.norm(lit_way,axis=2,keepdims=True))
        laid = np.where(before,body.laid(outer,-1),body.laid(outer,1))
        for way_,side in ((-1,before),(1,~before)):
            # In one even slope, with no dent where something under it ends.
            need = np.where(side,np.maximum(0,(laid-outer[...,0])*way_),0)
            lift = need.copy()
            for _ in range(40):
                m = np.pad(lift,1,'edge')
                lift = np.where(side,np.maximum(need,(m[1:-1,1:-1]*2+m[2:,1:-1]+m[:-2,1:-1]+m[1:-1,2:]+m[1:-1,:-2])/6),0)
            laid = np.where(side,outer[...,0]+way_*lift,laid)
        outer[...,0] = laid
        if s>.5:
            # Streaming, its far side hangs well behind all of him, fold beside fold.
            far = np.interp(drawn,range(len(STREAMS)),[c[1] for c in STREAMS])[:,None]+float(cloud[:,0].max())-2+1.2*relief
            part = np.clip((v-WAIST)/.2,0,1)[None,:]*np.clip((drawn[:,None]-BEHIND_HIM)/1.2,0,1)
            outer[...,0] = np.where(before,outer[...,0],outer[...,0]*(1-part)+np.maximum(far,outer[...,0])*part)
        if s>.5 and os.environ.get('KAGE_TRACE'):
            self.lies(outer,u,v,index)
        inner = outer-way*.3
        inner[...,0] = outer[...,0]+np.where(before,1.5,-1.5)
        # Long folds that open toward the hem, dark within and lit along one side, and the lining in broad flat planes.
        tone = np.full((n,rows),.06)
        for middle,top,broad,end in FOLDS+([(.030,.30,.045,.66),(.105,.36,.030,.60)] if s>.5 else []):
            for m in (middle,1-middle):
                off, half = u[:,None]-m, np.minimum(np.maximum(0,v[None,:]-top),np.maximum(0,end+.05-v[None,:]) if end<1 else 9)*broad
                tone += np.where(half>.002,-.95*np.clip((half-np.abs(off))/.005+.5,0,1)+.62*np.clip(1-np.abs(np.abs(off)-half-.007)/.006,0,1)*(off*(m-.5)<=0),0)
        tone = np.clip(tone,-1,1)
        if s>.5:
            # In the shade of his arm, and where the near fold lies over the one behind it.
            shade = np.clip(1-(v-.22)/.20,0,1)[None,:]*.85+1.1*np.clip(1-np.abs(index-4.0)/.75,0,1)[:,None]*np.clip((v-.35)*3,0,1)[None,:]
            tone = np.clip(tone-shade,-1,1)
            # The crest lies on a smooth panel.
            tone = np.where(index[:,None]<3.1,np.clip(tone,-.95,.25),tone)
        # The gold of the hem keeps its light.
        tone = np.where(v[None,:]>.945,np.maximum(tone,-.30),tone)
        lit = np.interp(index,[0,11.0,11.15,12.1,12.5,15,15.2,16.2,16.5,18,20],[-.8,-.85,.05,.30,-.55,-.65,-.05,.15,-.7,-.6,-.7]) if s>.5 else -.25+.55*np.sin(index*pi)
        lining = np.clip(lit[:,None]-.9*np.clip(1-(v-.3)/.35,0,1)[None,:],-1,1)
        rings = np.concatenate([outer,inner[:,::-1]],1)
        places = np.zeros((n,2*rows,3))
        places[:,:rows,0] = places[:,rows:,0] = u[:,None]
        if s<.5:
            flat = self.as_drawn(outer,u)
            places[:,:rows,0], places[:,rows:,0] = flat, flat[:,::-1]
        places[:,:rows,1], places[:,rows:,1] = 1-v[None,:]*CLOTH, (1-v[None,:]*CLOTH)[:,::-1]
        places[...,2] = float(s>.5)
        self.sheet('Cloak','Spine1',rings,rows,np.concatenate([tone,lining[:,::-1]],1),places,u,v,np.concatenate([lit_way,-lit_way[:,::-1]],1))
        self.armholes(outer,inner,u,v,s)
        self.turned_front(outer,v,s)
        # The sleeves come out through it: they lie before its near side.
        self.near_cloth = outer[before].reshape(-1,3)
        self.front = Screen(np.concatenate([self.front_cloud(),self.near_cloth]))

    def as_drawn(self, outer, u):
        """How far round the print each point is. Seen straight from ahead or from behind the cloth turns away at his sides and its crests would be narrow: there they lie flat to us,
        as the owner's turnaround draws them."""
        ahead = (self.frame('Hips')@-Y).x
        if abs(ahead)<.8:
            return np.repeat(u[:,None],outer.shape[1],1)
        out = np.empty(outer.shape[:2])
        x = outer[...,1]
        half = int(np.abs(u-.5).argmin())
        for columns,way in ((np.arange(half+1),1),(np.arange(len(u)-1,half-1,-1),-1)):
            own = u[columns] if way>0 else 1-u[columns]
            for j in range(outer.shape[1]):
                run = x[columns,j]
                side = int(np.abs(run-run[-1]).argmax())         # where the cloth goes round out of sight
                if ahead<0:
                    far = np.abs(run[:side+1]-run[0])
                    far = np.maximum.accumulate(far)/max(1e-6,far.max())
                    got = np.concatenate([np.interp(far,[0,.14,1],[0,.0152,.181]),np.interp(own[side+1:],[own[side],own[side]+.01,.48,.5],[.181,.25,.25,.5])])
                else:
                    far = np.maximum.accumulate(np.abs(run[side:]-run[side]))/max(1e-6,abs(run[-1]-run[side]))
                    got = np.concatenate([np.interp(own[:side],[0,own[side]],[0,.305]),np.interp(far,[0,.05,.56,1],[.305,.316,.432,.5])])
                out[columns,j] = got if way>0 else 1-got
        return out

    def lies(self, outer, u, v, index):
        """Write down where the near front lies in the first picture, for what is printed on it. Render 'drawn' with KAGE_TRACE set when STREAMS has changed, then run takashi_cloth.py."""
        hip, near, low = self.position('Hips'), index<3.08, v>.40
        part = outer[near][:,low]
        self.lie = dict(u=u[near].round(4).tolist(),v=v[low].round(4).tolist(),x=(HIPS-(part[...,1]-hip.y)/PX).round(1).tolist(),y=(DECK-part[...,2]/PX).round(1).tolist(),hips=round(hip.y,3))
        def write(*_):
            if not self.traced:
                self.traced = True
                LIES.write_text(json.dumps(self.lie))
        if not self.traced and not any(h.__name__=='write' for h in bpy.app.handlers.render_pre):
            bpy.app.handlers.render_pre.append(write)

    def front_cloud(self):
        """His trunk and his legs, as the depth map had them, in points."""
        f = self.front
        at = np.argwhere(f.near<1e5)
        places = f.base+at*f.CELL
        return np.concatenate([np.column_stack([f.near[tuple(at.T)],places]),np.column_stack([f.far[tuple(at.T)],places])])

    def cover(self):
        """What the cloak goes round: trunk, hakama, feet and the scabbard."""
        at, turn = self.saya_now
        run = np.array([tuple(at+turn@V((x,y,z))) for x in np.linspace(24,86,40) for y in (-2.6,2.6) for z in (-2.6,2.6)])
        feet = [np.array(tuple(self.legs_now[side][2]))+np.array([(x,y,z) for x in (-3,3) for y in np.linspace(-9,3.5,9) for z in np.linspace(-5,2,5)]) for side in SIDES]
        return np.concatenate([self.front_cloud(),run,*feet])

    def sheet(self, name, parent, rings, rows, wash, places, u, v, ways):
        """The cloak's own mesh, with its armholes cut out of it. What is printed on it may change from picture to picture."""
        n, across = rings.shape[:2]
        if name not in self.models:
            model = self.models[name] = Shape()
            model.vertices = [V(p) for p in rings.reshape(-1,3)]
            for i in range(n-1):
                for j in range(across):
                    k = (j+1)%across
                    row = min(j,2*rows-1-j) if j!=rows-1 and j!=2*rows-1 else None
                    if row is not None and j<2*rows-1:
                        row = min(j,2*rows-2-j)
                        if self.in_hole((u[i]+u[i+1])/2,(v[row]+v[row+1])/2,.9):
                            continue
                    model.faces.append((i*across+j,i*across+k,(i+1)*across+k,(i+1)*across+j))
                    model.colors.append('cloak' if j<rows-1 else 'lining')
            for i in (0,(n-1)*across):
                model.faces += [(i+j,i+j+1,i+across-2-j,i+across-1-j) for j in range(rows-1)]
                model.colors += ['lining']*(rows-1)
        ob = self.lay(name,parent,self.on_deck(rings.reshape(-1,3).copy(),.6),self.models[name])
        self.wash(ob,np.asarray(wash).ravel())
        (ob.data.attributes.get('place') or ob.data.attributes.new('place','FLOAT_VECTOR','POINT')).data.foreach_set('vector',np.asarray(places,np.float32).ravel())
        # The light falls on it by the way the cloth hangs, not by where it was moved to lie before him or behind him.
        turn = np.array((self.rig.matrix_world@self.bone(parent).matrix).to_quaternion().to_matrix())
        ob.data.normals_split_custom_set_from_vertices((ways.reshape(-1,3)@turn).tolist())
        ob.hide_render = False

    @staticmethod
    def in_hole(u, v, size=1.):
        k = 5.75+(HUNG-5.75)*v/WAIST
        deg, high, a, b = HOLE
        e = float(np.interp(k,[HUNG,4.6,5.75],[44,40,34]))
        d = e+(360-2*e)*u
        return any(((d-c)/a)**2+((k-high)/b)**2<size*size for c in (deg,360-deg))

    def armholes(self, outer, inner, u, v, s):
        """The gold edge of each armhole."""
        rim = Shape()
        deg, high, a, b = HOLE
        for way in (0,1):
            path = []
            for i in range(40):
                w = tau*i/40
                k, d = high+b*sin(w), deg+a*cos(w)
                e = float(np.interp(k,[HUNG,4.6,5.75],[44,40,34]))
                x, y = (d-e)/(360-2*e), (k-5.75)/(HUNG-5.75)*WAIST
                x = 1-x if way else x
                i0 = np.interp(x,u,np.arange(len(u)))
                j0 = np.interp(y,v,np.arange(len(v)))
                lo, hi = int(i0), min(len(u)-1,int(i0)+1)
                l2, h2 = int(j0), min(len(v)-1,int(j0)+1)
                f, g = i0-lo, j0-l2
                path.append(V(((outer[lo,l2]*(1-f)+outer[hi,l2]*f)*(1-g)+(outer[lo,h2]*(1-f)+outer[hi,h2]*f)*g)))
            for _ in range(4):
                path = [(path[i-1]+path[i]*2+path[(i+1)%40])/4 for i in range(40)]
            rim.toned(lambda: rim.cord(path,.5,'gold',n=8,loop=True),.1)
        self.articulated('Armholes','Spine2',rim)

    def turned_front(self, outer, v, s):
        """In the wind his near front turns over: its lining shows beside the crest, and its gold edge runs down to a point."""
        name = 'Cloak turned front'
        if s>.5:
            pick = np.linspace(UPPER-3,len(v)-1,40).astype(int)
            t = (v[pick]-v[pick[0]])/(1-v[pick[0]])
            fold = outer[1,pick]+np.array((1.1,0,0))
            curl = t**3.2
            # Its two edges, mm from the fold: the one under the crest, and the gold one. At the foot it is cut square.
            left = np.stack([0*t,2.8*curl,-6.0*curl],1)
            right = np.stack([0*t,-np.interp(t,[0,.2,.5,.75,.92,1],[1,4.6,8.2,5.6,1.6,-1.0]),-8.3*curl],1)
            wide = np.linalg.norm(right-left,axis=1)[:,None]
            gold = np.interp(t,[0,1],[.85,1.65])[:,None]
            m = [0*gold-.12*(1-curl[:,None]),.15+0*gold,.5+0*gold,.8+0*gold,1-(gold+.28)/wide,1-gold/wide,1-.12/wide,1+0*gold]
            for k in range(3,7):
                m[k] = np.maximum(m[k],m[k-1]+.01)
            face = np.array([fold+left*(1-w)+right*w+np.array((1,0,0))*(.9*np.sin(pi*np.clip(w,0,1))-.9*w) for w in m])
            # Before the hakama and what is folded over it, as far as it reaches past the fold.
            need = np.maximum(0,self.body_now.need(face,True,1.4)).max(0)
            for _ in range(6):
                need[1:-1] = np.maximum(need[1:-1],(need[:-2]+need[2:])/2)
            face[...,0] -= np.clip((np.asarray(m).reshape(len(m),-1)-.3)*3,0,1)*np.minimum(need,25)[None,:]
            rings = np.concatenate([face,face[::-1]+np.array((.7,0,0))]).transpose(1,0,2)
            shade = -.66-.9*np.clip(1-t/.45,0,1)+.70*np.clip((t-.66)/.1,0,1)
            wash = np.stack([shade-.6,shade-.45,shade,shade+.02,shade,np.full(len(t),-.05),np.full(len(t),.05),np.full(len(t),.1)]+[np.full(len(t),-.5)]*8,1)
            paints = ['lining']*4+['seam','gold','gold']+['lining']*9
            self.painted(name,'Spine1',rings,lambda i,j: paints[j],wash)
        elif name not in self.parts:
            return
        self.parts[name].hide_render = s<=.5

    def strip(self, name, parent, rings, paint, wash, places=None):
        """painted(), for a shell whose ends lie under something: without the two faces that would close them, which span a bent end with a flat web."""
        rings = np.asarray(rings,float)
        if name not in self.models:
            model = self.models[name] = Shape()
            model.toned(lambda: model.loft([[V(p) for p in ring] for ring in rings],paint),wash)
            del model.faces[-2:], model.colors[-2:]
        ob = self.painted(name,parent,rings,paint,wash)
        if places is not None:
            (ob.data.attributes.get('place') or ob.data.attributes.new('place','FLOAT_VECTOR','POINT')).data.foreach_set('vector',np.array(places,np.float32).ravel())
        return ob

    # ---- the capelet ----
    def throat(self):
        """The clasp: where it is, and which way it looks. It is turned a little more to us than his breast is."""
        q = self.frame('Spine2')
        out = q@V((0,-.97,.24))
        if out.x<.3:
            out = (out+V((-.75*max(0,min(1,(-out.y)*3)),0,0))).normalized()
        return self.collar(-46*self.streaming()), out

    def collar(self, deg=0):
        """The front of his collar, where the clasp is, so many degrees round from ahead."""
        return self.at(5.58,deg,2.6)+Z*(1.3*self.streaming())

    def sway(self, frame, travel, speed, spin, draw):
        """The hem of the capelet and the tassel."""
        at, out = self.throat()
        q, blow = self.frame('Spine2'), self.strength
        self.flap = {}
        for i,deg in enumerate((-90,180,90)):
            root = self.position('Neck')+travel
            way = (q@V((sin(radians(deg)),-cos(radians(deg)),-.5))).normalized()
            gust = (.05+.10*blow)*self.wave(frame,.24,i*1.3)
            guide = [root+(way+Y*((.10*blow+gust+.3*speed)*j/2)+Z*((.3*gust+.2*spin)*j/2)).normalized()*(9*j) for j in range(3)]
            chain = self.solve(f'Capelet {i}',guide,V((0,.01,-.02)),.34,.72,(),None,leash=2.5)
            self.flap[deg] = chain[-1]-root-way*18
        gust = (.05+.16*blow)*self.wave(frame,.3,.7)
        root = at+out*.3-Z*1.3+travel
        guide = [root+(-Z+Y*((.03*blow+.4*gust+.5*speed)*j/4)).normalized()*(7.9*j/4) for j in range(5)]
        chain = self.solve('Clasp tassel',guide,V((0,.01+.1*speed,-.10)),.26,.76,(),None,leash=4)
        if draw:
            self.tassel_now = [p-travel for p in chain]

    @staticmethod
    def edge_at(edge, a):
        i = min(179,int(a))
        return edge[i]+(edge[i+1]-edge[i])*(a-i)

    def shell(self, deg, r, lift=0.):
        """A point of the capelet: degrees round from ahead (his right is below 0), 0 the rim of its collar to 4 its hem (a little more goes on past it), lift mm off it."""
        q, at = self.frame('Spine2'), self.collar()
        a, sign = min(180,abs(deg)), -1 if deg<0 else 1
        ring = [self.edge_at(e,a) for e in EDGES]
        i = max(0,min(3,int(r)))
        f = r-i
        (x0,z0), (x1,z1) = ring[i], ring[i+1]
        x, z = x0+(x1-x0)*f, z0+(z1-z0)*f
        # In his stances the arm is drawn back under it and carries it out behind his shoulder.
        drawn = self.streaming()*np.exp(-((a-130)/42)**2)
        x, z = x+float(np.interp(r,range(5),[4.0,3.8,4.4,5.2,6.9]))*drawn, z-1.6*drawn*min(1,r/4)**1.3+self.streaming()*(3.3*np.exp(-((a-62)/30)**2)*min(1,r/4)**2 if deg<0 else 0)
        # Behind his arm it hangs lower than before it, so that from ahead one sees the inside of it under its corner.
        z -= 4.6*ease((a-70-70*self.streaming())/(56-28*self.streaming()))*min(1.1,r/4)**3
        # Cloth is never straight: a soft wave, the stronger the lower.
        sway = -sin(radians(a*8.5+45)+.35*sign)*min(1,r/4)**2*min(1,a/45)*(.62-.34*self.streaming())
        x, z = x+.5*sway, z+sway
        long = max(1e-6,((x1-x0)**2+(z1-z0)**2)**.5)
        # The lowest layer bends over his shoulder and falls.
        lift += 1.0*sin(pi*max(0,min(1,r-3)))*min(1,a/60)
        x, z = x+(z0-z1)/long*lift, z+(x1-x0)/long*lift
        w = radians(a)
        p = q@V((sign*x*sin(w),5.3-x*cos(w)*(1 if a<90 else .92),z))
        # Where he leans far over it does not stand off his breast like a board: its hem falls on him.
        leans = (q@Z).angle(Z)
        if leans>.45:
            p = Matrix.Rotation(min(.9,.65*(leans-.45))*min(1,max(0,r/4)),3,(q@Z).cross(Z).normalized())@p
        p = at+p
        # The hem moves with its chains.
        side = self.flap[-90 if deg<0 else 90]
        move = side.lerp(self.flap[180],max(0,(a-90)/90)) if a>90 else side*(a/90)
        # Where the clasp has slipped to one side, all its folds run to it there.
        return p+move*min(1.2,max(0,r/4))**2+(self.throat()[0]-at)*ease((72-a)/48)

    def capelet(self):
        degs = np.concatenate([-(8+172*np.linspace(0,1,TURNS)**1.25),(8+172*np.linspace(0,1,TURNS)**1.25)[-2::-1]])
        # Across it: the lining of the collar, its rim, and then layer after layer, each laid over the next one.
        plan = [(-.02,-1.7,'lining',-.9,-3.2),(0,-1.2,'lining',-.6,0),(0,-.2,'gold',.2,0)]
        for i in range(5):
            if i==0:
                plan += [(0,.55,'gold',.05,0),(.0,.6,'gold',-.1,BANDS[0]),(.0,.3,'seam',-.4,BANDS[0]+.22)]
                continue
            plan += [(i-1+f,l,'cloak',t,0) for f,l,t in ((.34 if i==1 else .10,.05,-.85),(.42,.25,-.30),(.58,.45,.05),(.74,.60,.15))]
            band = BANDS[i]
            if band:
                plan += [(i,.70,'seam',.1,-band-.24),(i,.85,'gold',-.15,-band),(i,.90,'gold',-.05,-.1),(i,.60,'seam',-.5,0)]
            else:
                plan += [(i,.75,'cloak',.3,-.5),(i,.68,'cloak',.1,-.1),(i,.35,'seam',-.8,0)]
        plan += [(4,-.4,'lining',-.9,.05),*((f,-1.1,'lining',-.9,0) for f in (3.6,3.2,2.8,2.4,2.,1.6,1.2,.8,.4))]
        rings, wash, places = [], [], []
        for d in degs:
            a = abs(d)
            ring, tone, place = [], [], []
            e = [self.edge_at(edge,a) for edge in EDGES]
            for r,lift,paint,light,mm in plan:
                i = max(1,min(4,int(np.ceil(r)))) if mm<=0 else 1
                long = ((e[i][0]-e[i-1][0])**2+(e[i][1]-e[i-1][1])**2)**.5
                thin = min(1,long/4.)
                if r==-.02:
                    p = self.shell(d,0,-1.7)-self.frame('Spine2')@Z*(3.0*min(1,a/60))
                    at_ = 0
                else:
                    at_ = r+mm*min(1,long/2.5)/max(.6,long)
                    p = self.shell(d,at_,lift*(.35+.65*thin))
                ring.append(tuple(p))
                # Folds that run to the clasp, and shade where his arm and his neck are close.
                fold = .45*sin(r*pi*4+.6+a*.02)*max(0,1-a/110) if paint=='cloak' else 0
                tone.append(light+fold+(.12*sin(radians(a*2.2)) if paint=='gold' else 0))
                place.append((min(1,max(0,at_/4)),(1-CAPELET)*(1-a/180),self.streaming()))
            rings.append(ring); wash.append(tone); places.append(place)
        rings = np.array(rings)
        rings = self.over_sleeves(rings,degs)
        # What is inside lies well behind what is outside, where its near half is seen, and before it in the far half: nowhere does it come through.
        within = np.array([p[2]=='lining' for p in plan])
        rings[...,0] += self.inward(degs)[:,None]*4.*within[None,:]
        paints = [p[2] for p in plan]
        self.strip('Capelet','Spine2',rings,lambda i,j: paints[(j+1)%len(paints)] if paints[j]!='gold' or paints[(j+1)%len(paints)]!='gold' else 'gold',np.clip(np.array(wash),-1,1),np.array(places))
        self.hood = rings
        self.inside_of(rings,degs,next(k for k,p in enumerate(plan) if p[0]==4 and p[2]=='seam' and p[4]==0))

    def inward(self, degs):
        """Which way along X the inside of what stands round his neck lies, so many degrees round: 1 away from us, -1 toward us."""
        q = self.frame('Spine2')
        return np.array([max(-1,min(1,-(q@V((sin(radians(d)),-cos(radians(d)),0))).x/.25)) for d in degs])

    def inside_of(self, rings, degs, hem):
        """In his stances the far side of it, that hangs lower, shows its dark inside under the corner behind his shoulder."""
        name = 'Capelet inside'
        if self.streaming()>.5:
            near = np.where((degs<-58)&(degs>-170))[0]
            edge = rings[near,hem]
            edge = edge[edge[:,1].argmax():] if edge[0,1]<edge[-1,1] else edge[:edge[:,1].argmax()+1][::-1]
            run = np.concatenate([[0],np.cumsum(np.hypot(*np.diff(edge[:,1:],axis=0).T))])
            far = np.linspace(0,1,24)**1.6
            edge = np.stack([np.interp(far*run[-1],run,edge[:,k]) for k in range(3)],1)
            deep = np.interp(far,[0,.07,.30,.60,1],[.6,4.2,4.3,3.0,.7])
            back = np.interp(far,[0,.06,.5,1],[1.3,1.5,.5,0])
            rows = [edge+np.array((.5+.25*t,0,.12))-np.stack([0*far,back*t,(deep+.7)*t],1) for t in (0,.5,1)]
            sheet_ = Screen(self.near_cloth)
            aside = float(max(sheet_.need(row,True,1.).max() for row in rows[1:]))
            rows = [rows[0]]+[row-np.array((aside,0,0)) for row in rows[1:]]
            sheet = np.array(rows+[p+np.array((.35,0,0)) for p in rows[::-1]]).transpose(1,0,2)
            self.strip(name,'Spine2',sheet,lambda i,j: 'plumline',np.tile(np.array([-.9,-.75,-.35,-.9,-.9,-.9]),(24,1)))
        if name in self.parts:
            self.parts[name].hide_render = self.streaming()<=.5

    def standing(self):
        """The cloak's own collar, inside that of the capelet: it stands round his neck, open at the throat, lined with crimson, with a gold rim."""
        up = self.frame('Spine2')@Z
        rings, round_ = [], [-d if d<=180 else 360-d for d in np.linspace(36,324,73)]
        for deg in round_:
            low, top = self.at(5.66,deg,1.1), self.shell(deg,0,-.8)-up*1.7
            out = (self.at(5.66,deg,2)-self.at(5.66,deg,1)).normalized()*.25
            rim = top.lerp(low,min(.5,.85/max(.1,(top-low).length)))
            rings.append([tuple(p) for p in (low+out,rim+out,rim+out*1.9,top+out*1.9,top-out*1.9,rim-out*1.9,rim-out,low-out)])
        rings = np.array(rings)
        rings[...,0] += self.inward(round_)[:,None]*np.array([2.,2.,2.,2.,3.,4.,4.,4.])[None,:]
        self.strip('Cloak collar','Spine2',rings,lambda i,j: ('cloak','seam','gold','gold','gold','lining','lining','lining')[j] if 0<i<71 else 'gold',np.tile(np.array([-.3,-.1,-.1,.1,-.1,-.5,-1.,-1.]),(73,1)),np.tile(np.array([.45,.5,0]),(73,8,1)))

    def over_sleeves(self, rings, degs):
        """It lies over both sleeves and over his breast: the near half comes before them, the far half goes behind what is seen of them."""
        bpy.context.view_layer.update()
        cloud = []
        for name,ob in self.parts.items():
            if ob.type=='MESH' and not ob.hide_render and ('sleeve' in name.lower() or 'kosode' in name.lower() or name in ('Cloak','Armholes')):
                p = np.empty(len(ob.data.vertices)*3,np.float32)
                ob.data.vertices.foreach_get('co',p)
                m = np.array(ob.matrix_world)
                cloud.append((p.reshape(-1,3)@m[:3,:3].T+m[:3,3])*1000)
        if not cloud:
            return rings
        body = Screen(np.concatenate(cloud))
        q = self.frame('Spine2')
        side = np.array([(q@V((sin(radians(d)),-cos(radians(d)),0))).x for d in degs])
        near = np.clip((.35-side)/.3,0,1)[:,None]
        lift = rings[...,0]-body.laid(rings,-1,.9)
        # The whole of a ring goes by what its outer face needs, so that no layer is pressed into another.
        need = np.maximum(0,lift).max(1,keepdims=True)
        if self.streaming()<.5:
            # Upright, the near half comes forward in one piece: where one strip of it went further than the next, its folds would cut through each other.
            need = np.array([[ease((.38-v)/.33)] for v in side])*float((need*(side<.1)[:,None]).max())
        else:
            need = need*near
            for _ in range(6):
                need[1:-1] = np.maximum(need[1:-1],(need[:-2]+need[2:])/2)
        rings[...,0] -= need
        return rings

    def cloak(self):
        """What is drawn of them without a chain: collar, clasp."""
        self.capelet()
        self.standing()
        at, out = self.throat()
        spots = self.hood.reshape(-1,3)
        close = np.hypot(spots[:,1]-at.y,spots[:,2]-at.z)<2.2
        depth = at.x
        if out.x<.2 and close.any():
            depth = min(at.x,float(spots[close,0].min())-.6)
        self.clasp_at = V((depth,at.y,at.z))
        side = (Z.cross(out)).normalized()
        turn = Matrix((side,out.cross(side),out)).transposed()
        self.clasp_turn = turn
        self.rigid('Clasp','Spine2',clasp,self.clasp_at,turn)
        self.rigid('Clasp alight','Spine2',lambda: clasp(True),self.clasp_at,turn)
        self.parts['Clasp'].hide_render, self.parts['Clasp alight'].hide_render = self.phase==3, self.phase!=3
        self.clasp_tassel(V((depth-at.x,0,0)))

    def clasp_tassel(self, aside):
        """A short chain, a bound head and a skirt of threads."""
        path = [p+aside+V((-.2,0,0)) for p in self.tassel_now]
        line = smooth(smooth(path))
        far = lambda t: line[min(len(line)-1,int(t*(len(line)-1)))].lerp(line[min(len(line)-1,int(t*(len(line)-1))+1)],t*(len(line)-1)%1)
        hang = Shape()
        for i in range(4):
            a, b = far(i*.075), far(i*.075+.10)
            c, on = a.lerp(b,.5), (b-a).normalized()
            u, w = axes(on,X)
            flat = u if i%2 else w
            hang.toned(lambda: hang.cord([c+on*(.50*cos(tau*j/12))+flat*(.34*sin(tau*j/12)) for j in range(12)],.17,'gold',n=6,loop=True),.15)
        n = 24
        rows = [(.30,.35),(.33,.72),(.37,.80),(.42,.78),(.45,.55),(.48,.62),(.60,.86),(.78,1.06),(.97,1.22),(1.,1.16),(1.,.3)]
        rings, tones = [], []
        for t,r in rows:
            c = far(t)
            on = (far(min(1,t+.06))-far(max(0,t-.06))).normalized()
            u, w = axes(on,X)
            thread = .07 if t>.47 else 0
            rings.append([c+(u*cos(tau*j/n)+w*sin(tau*j/n))*(r*(1+thread*(-1)**j)) for j in range(n)])
            tones.append([.55*sin(tau*j/n+.5)+(.5*(-1)**(j//2) if t>.47 else .2)-.15 for j in range(n)])
        hang.toned(lambda: hang.loft(rings,lambda i,j: 'seam' if i==4 else 'gold'),np.clip(np.array(tones),-1,1))
        self.articulated('Clasp tassel','Spine2',hang)

    # ---- phase III ----
    def glow(self, name, solid, paint):
        """A part made of light: see through, without a line, of one of the glasses of begin()."""
        ob = self.lay(name,'Spine2',np.array([tuple(p) for p in solid.vertices]),solid,0,False)
        ob.data.materials.clear()
        ob.data.materials.append(self.glass[paint])
        ob.data.polygons.foreach_set('material_index',[0]*len(ob.data.polygons))
        ob.visible_shadow = False
        return ob

    def plate(self, sign):
        """A shoulder plate as it is drawn in the owner's picture, as a function of (px, px) there: held in the axes of his breast, so that it turns with him."""
        at, ahead = self.throat()[0], self.frame('Spine2')@-Y
        turn = Matrix.Identity(3) if self.streaming()>.5 else Matrix.Rotation(atan2(-ahead.x,-ahead.y)*-1+radians(43),3,'Z')
        def place(p, lift=0.):
            x, z = p
            part = (x-331)/210 if sign<0 else (x-680)/115
            deep = -13-4*sin(pi*max(0,min(1,part))) if sign<0 else 12-3*sin(pi*max(0,min(1,part)))
            return at+turn@V((deep-lift,(THROAT[0]-x)*PX,(THROAT[1]-z)*PX))
        return place

    def domain(self):
        """Phase III: the plates of light and the burning clasp. Hidden in every other phase (self.phase)."""
        mine = ('Sode panes','Sode mist','Sode lines','Sode haze','Clasp halo','Clasp core','Lit folds','Lit haze')
        if self.phase==3:
            self.alight()
        for name in mine:
            if name in self.parts:
                self.parts[name].hide_render = self.phase!=3

    def alight(self):
        hood = Screen(self.hood.reshape(-1,3))
        panes, lines, haze, mists, parts = Shape(), Shape(), Shape(), Shape(), []
        def through(a, b, c, n):
            """A smooth line through three places, px."""
            a, b, c = (np.array(p,float) for p in (a,b,c))
            t = np.linspace(0,1,n)[:,None]
            return a*(1-t)*(1-2*t)+b*4*t*(1-t)+c*t*(2*t-1)
        for sign,drawn in PLATES.items():
            at = self.plate(sign)
            # It lies before all of the capelet that it covers: as a whole, so that it keeps its shape.
            grid = np.array([tuple(at(p)) for up,low in drawn['lames'] for e in (up,low) for p in through(*e,9)])
            shift = X*-float(hood.need(grid,True,1.8).max())
            thin = 1. if sign<0 else .7
            def line(path, r):
                path = [at(p,.1)+shift for p in path]
                for paint,size,back in (('blaze',1.9,.2),('molten',.95,0),('whitehot',.34,-.2)):
                    lines.cord([p+X*back for p in path],r*size*thin,paint,n=6)
                haze.cord([p+X*.3 for p in path],r*2.3*thin,'blaze',n=8)
                mists.cord([p+X*.6 for p in path],r*5.0*thin,'blaze',n=8)
            for i,(up,low) in enumerate(drawn['lames']):
                top, foot = through(*up,17), through(*low,17)
                rows = [top+(foot-top)*t for t in np.linspace(0,1,6)]
                start = len(panes.vertices)
                panes.vertices += [at(p)+shift for row in rows for p in row]
                panes.faces += [(start+j*17+k,start+j*17+k+1,start+(j+1)*17+k+1,start+(j+1)*17+k) for j in range(5) for k in range(16)]
                panes.colors += ['blaze']*80
                # Full of light at its border, clear within; the uppermost the fullest.
                parts += [(.62 if i==0 else .34)+.34*max(0,1-min(j,5-j)/1.6,1-min(k,16-k)/3) for j in range(6) for k in range(17)]
                line(list(top)+[row[-1] for row in rows[1:]]+list(foot[-2::-1])+[row[0] for row in rows[-2::-1]],.17)
            for a,b in drawn['dashes']:
                line([np.array(a),(np.array(a)+np.array(b))/2,np.array(b)],.12)
            for a,b,c in drawn['waves']:
                t = np.linspace(0,pi,15)
                a, b, c = (np.array(p,float) for p in (a,b,c))
                side = np.where(t<pi/2,a[0],c[0]), np.where(t<pi/2,a[1],c[1])
                line(np.stack([b[0]+(side[0]-b[0])*np.abs(np.cos(t)),side[1]+(b[1]-side[1])*np.sin(t)],1),.11)
        self.glow('Sode mist',mists,'faint')
        self.glow_lines('Sode lines',lines)
        ob = self.glow('Sode panes',panes,'pane')
        (ob.data.attributes.get('part') or ob.data.attributes.new('part','FLOAT','POINT')).data.foreach_set('value',np.minimum(1,parts).astype(np.float32))
        self.glow('Sode haze',haze,'haze')
        # The clasp, a small sun.
        c, turn = self.clasp_at, self.clasp_turn
        out = turn@Z
        halo, core = Shape(), Shape()
        def disc(solid, r, h, n=40):
            start = len(solid.vertices)
            solid.vertices += [c+turn@V((r*cos(tau*j/n),r*sin(tau*j/n),h)) for j in range(n)]
            solid.faces.append(tuple(range(start,start+n)))
            solid.colors.append('blaze')
        for r in (2.0,2.2,2.4,2.6,2.8,3.0,3.3,3.6):
            disc(halo,r,-.12*r)
        ring = [c+turn@V((2.55*cos(tau*j/48),2.55*sin(tau*j/48),-.2)) for j in range(48)]
        for a,b in ((3,11),(16,21),(27,36),(41,46)):
            core.cord(ring[a:b],.09,'molten',n=6)
        # Short rays, longer and shorter by turns.
        for j in range(24):
            a, far = tau*j/24, 2.2+(.3,1.2,.5,.8)[j%4]
            core.cord([c+turn@V((r*cos(a),r*sin(a),-.3)) for r in (1.8,far)],[.05,.01],'molten',n=5)
        self.glow('Clasp halo',halo,'faint')
        self.glow_lines('Clasp core',core)
        # Lines of light along the folds.
        lit, mist = Shape(), Shape()
        for sign in (-1,1):
            for r,end in ((0,64),(1,78),(2,80),(4,84)):
                run = [self.shell(sign*(12+(end-12)*k/18),r,1.5) for k in range(19)]
                size = [.15*(1-k/18)+.02 for k in range(19)]
                lit.cord(run,size,'molten',n=6)
                mist.cord(run,[2.2*v for v in size],'blaze',n=8)
        for solid in (lit,mist):
            p = np.array([tuple(p) for p in solid.vertices])
            move = X*-float(hood.need(p,True,.5).max())
            solid.vertices = [V(p)+move for p in solid.vertices]
        self.glow_lines('Lit folds',lit)
        self.glow('Lit haze',mist,'haze')

    def glow_lines(self, name, solid):
        self.lay(name,'Spine2',np.array([tuple(p) for p in solid.vertices]),solid,0,False)
