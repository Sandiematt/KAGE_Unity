"""Draws the cloth of Takashi's cloak: takashi_cloak.png and takashi_cloak_wind.png beside this file. Run it with Python, not Blender: python takashi_cloth.py cloak

One picture is the cloak laid flat, and the capelet below it. Across: 0 is the front edge at his right (the one we see), .5 the middle of his back, 1 the other front edge.
Down: 0 the neck, CLOTH the hem. Below CLOTH the capelet: across from its collar (0) to its hem (1), down from the clasp (CAPELET) round his shoulder to the nape (1).
takashi_cloak.png is the cloak that hangs: gold down both front edges. takashi_cloak_wind.png is the one that streams behind him: its near front is turned over, so that it has no gold of
its own, and what stands up against the light has a copper edge.
Each has the crest as the owner's picture of it has it: the turnaround for the one, phase I for the other, led back to where it lies on the cloth (takashi_cloak_lies.json, which
the model writes: lies() in takashi_cloak.py).
"""
import json
from pathlib import Path
import numpy as np
from characters.takashi_cloth import CLOAK, CLOAKLIT, CLOAKSHADE, GOLD, GOLDLIT, GOLDSHADE, INK, Cloth
from characters.takashi_cloak_shape import CAPELET, CLOTH, WAIST

TALL = 74.              # mm from the neck to the hem
HEM = 2.7               # mm of gold along it
COPPER = (206,122,100)
# The crest: (one end, the top, the other end) of each arc, px. In the picture of phase I.
WIND = [((189,642),(240,606.5),(287,641)), ((131,690),(184,642),(238,665)), ((100,721),(146,689),(188,715)), ((188,715),(259,662),(319,677))]
# The turnaround, enlarged: the front corner in its side view, where it lies flattest, and the corner of the back. The first arc of each thins out to a point where it begins.
FRONT = [((846,128),(918,95),(1040,224)), ((880,296),(1000,232),(1142,368)), ((735,312),(805,292),(985,492)), ((972,396),(1065,360),(1230,578)), ((982,480),(1010,477),(1232,700))]
BACK = [((1732,168),(1645,108),(1505,226)), ((1385,352),(1512,245),(1645,336)), ((1530,472),(1690,350),(1830,532)), ((1343,458),(1435,398),(1530,472))]
FRONT_HEM, BACK_HEM = ([720,850,1000,1130,1250],[545,575,625,690,765]), ([1335,1500,1700,1920],[510,640,735,795])
FRONT_MM, BACK_MM = .0259, .0214        # mm to a pixel of them


def wide(v):
    """mm round the cloak at a height."""
    return np.interp(v/CLOTH,[0,.25,.6,1],[22,42,78,112])


def bow(a, top, b):
    """An arc through three places."""
    t = np.linspace(0,1,40)
    x = np.where(t<.5,top[0]-(top[0]-a[0])*np.cos(np.pi*t),top[0]-(b[0]-top[0])*np.cos(np.pi*t))
    low = np.where(t<.5,a[1],b[1])
    return np.stack([x,low+(top[1]-low)*np.sin(np.pi*t)],1)


def band(path, half, thin=False):
    """A line as a strip, half so broad on either side, px: one edge there, the other back. thin: it begins as a point."""
    way = np.gradient(path,axis=0)
    way /= np.maximum(1e-6,np.hypot(*way.T))[:,None]
    off = np.stack([-way[:,1],way[:,0]],1)*half*(np.clip(np.linspace(.12,3.,len(path)),0,1)[:,None] if thin else 1)
    return np.concatenate([path+off,(path-off)[::-1]])


def lies():
    """The near front as it lies in the picture of phase I: x and y, px, on a fine grid of the cloth, and where on the cloth each row and column of it is."""
    found = {k:np.array(v) for k,v in json.loads(Path(__file__).with_name('takashi_cloak_lies.json').read_text()).items() if k!='hips'}
    a, b = len(found['u']), len(found['v'])
    i, j = np.linspace(0,a-1,a*12), np.linspace(0,b-1,b*16)
    def fine(g):
        g = np.stack([np.interp(j,range(b),row) for row in g])
        return np.stack([np.interp(i,range(a),col) for col in g.T],1)
    return fine(found['x']), fine(found['y']), np.interp(i,range(a),found['u']), np.interp(j,range(b),found['v'])


def crest_in_wind(half):
    """Where the crest of phase I lies on the cloth."""
    x, y, u, v = lies()
    out = []
    for arc in WIND:
        path = []
        for p in band(bow(*arc),half):
            i, j = np.unravel_index(((x-p[0])**2+(y-p[1])**2).argmin(),x.shape)
            path.append((u[i],v[j]*CLOTH))
        out.append(path)
    return out


def hem_in_wind(mm):
    """How far down the cloth the gold of the hem begins, where the near front lies, so that it is so broad in the picture: (round, down)."""
    x, y, u, v = lies()
    foot = np.stack([x[:,-1],y[:,-1]],1)
    out = []
    for i in range(0,len(u),2):
        far = np.hypot(x[i,:,None]-foot[None,:,0],y[i,:,None]-foot[None,:,1]).min(1)*.0964
        out.append((u[i],np.interp(-mm,-far,v)*CLOTH))
    a, b = np.array(out).T
    return a, np.polyval(np.polyfit(a,b,4),a)


def up(u, mm):
    """How far down the cloth that hangs a place is, so many mm over its hem: the cords of the front are shorter than those of the back."""
    return CLOTH*(1-(1-WAIST)*mm/np.interp(min(u,1-u),[0,.19,.35,.5],[50,55,59,60]))


def crest_hanging(half):
    """The crests of the turnaround, laid on the cloth that hangs: at the front corner, and at the corner of the back. half is in mm."""
    out = []
    for arcs,mm,hem,start in ((FRONT,FRONT_MM,FRONT_HEM,None),(BACK,BACK_MM,BACK_HEM,.318)):
        for k,arc in enumerate(arcs):
            path = []
            for x,y in band(bow(*arc),half/mm,k==0):
                high = HEM+(np.interp(x,*hem)-y)*mm
                # The cloth narrows upward.
                round_ = 122*(1-.011*high)
                u = (1.7+(x-(780-.106*y))*mm*1.24)/round_ if start is None else start+(x-1335)*mm*1.12/round_
                path.append((u,up(u,high)))
            out.append(path)
    return out


def cloak(name, wind):
    cloth = Cloth(2560,1600,CLOAK)
    down = lambda mm: mm/TALL*CLOTH
    gold = CLOTH-down(HEM)
    across = np.linspace(0,1,41)
    # The seams down his back, hardly seen.
    for u in (.335,.5,.665):
        cloth.line([(u,.06),(u,gold)],2.2,CLOAKSHADE)
    if wind:
        for u,v0,w in ((.200,.30,.030),(.299,.22,.014)):
            rows = np.linspace(v0,gold,30)
            edge = [(u-w*min(1,(v-v0)*2.6+.15),v) for v in rows]+[(u+w*.55,v) for v in rows[::-1]]
            cloth.pen.polygon([cloth.at(*p) for p in edge],fill=COPPER)
    # The crest at both lower front corners and both lower corners of the back.
    for half,paint in ((8.2,INK),(6.2,GOLD)):
        for path in (crest_in_wind(half*.95) if wind else crest_hanging(half*.083)):
            for side in (lambda u: u, lambda u: 1-u):
                cloth.pen.polygon([cloth.at(side(u),v) for u,v in path],fill=paint)
    # The hem.
    top = lambda u: up(u,HEM)
    if wind:
        # The gold keeps its breadth where the near front is seen, however the cloth is drawn together there.
        near, high = hem_in_wind(HEM*1.05)
        top = lambda u: float(np.interp(u,[*near,near[-1]+.05],[*high,gold]))
    for off,paint in ((-.0045,INK),(0,GOLD)):
        cloth.pen.polygon([cloth.at(u,top(u)+off) for u in across]+[cloth.at(1,CLOTH+.02),cloth.at(0,CLOTH+.02)],fill=paint)
    cloth.line([(u,top(u)+.0055) for u in across],5,GOLDLIT)
    cloth.line([(u,CLOTH-.004) for u in across],13,GOLDSHADE)
    if wind:
        # Of the rest of the cloth one sees the lining: where a fold of it turns its outside to us it is in the dark.
        cloth.pen.rectangle([cloth.at(.345,.45),cloth.at(1,CLOTH+.01)],fill=(64,18,32))
    if wind:
        # The fold that flies highest shows no gold: its hem is turned in.
        cloth.pen.rectangle([cloth.at(.222,top(.28)-.012),cloth.at(.345,CLOTH+.01)],fill=CLOAK)
        cloth.pen.rectangle([cloth.at(.286,top(.28)-.02),cloth.at(.303,CLOTH+.01)],fill=COPPER)
    if not wind:
        for side in (lambda u: u, lambda u: 1-u):
            rows = np.linspace(0,CLOTH+.02,60)
            for a,b,paint,low in ((0,2.15,INK,gold),(0,1.85,GOLD,1),(0,.3,GOLDSHADE,1),(1.35,1.55,GOLDLIT,1)):
                shape = [(side(a/wide(min(v,CLOTH))),v) for v in rows if v<=low]+[(side(b/wide(min(v,CLOTH))),v) for v in rows[::-1] if v<=low]
                cloth.pen.polygon([cloth.at(*p) for p in shape],fill=paint)
    # The capelet: plain, with a copper light where it turns over his shoulder.
    cloth.pen.rectangle([cloth.at(0,CAPELET-.01),cloth.at(1,1)],fill=CLOAK)
    at = lambda s: CAPELET+(1-CAPELET)*s
    if wind:
        cloth.pen.polygon([cloth.at(u,at(d/180)) for u,d in ((0,133),(1,127),(1,148),(0,146))],fill=COPPER)
    else:
        cloth.pen.polygon([cloth.at(u,at(d/180)) for u,d in ((0,88),(1,90),(1,101),(0,98))],fill=CLOAKLIT)
    cloth.save(name)


PRINTS = [lambda: cloak('takashi_cloak.png',False), lambda: cloak('takashi_cloak_wind.png',True)]
