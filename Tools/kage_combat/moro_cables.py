"""Where Moro's cables run in his drawings, for the light on them (VFX/SubBoss/MoroCables.cs). No Blender: py Tools/kage_combat/moro_cables.py [--check]

The lines are those of characters/moro_line.py, moro_circuit.py and moro_arts.py (lash, off_lash), worked out as MoroCostume.line_from (moro_parts.py) does it, from the fist that each drawing of
moro_anims.json has. What it gives is held to the copper of that same drawing (Blade_Tip, Off_Tip): --check prints how far they are apart. Run it again whenever his sheets are packed again.

MoroCables.json: for each clip the pictures it knows, and for each of them POINTS places of the great hand's line and then of the small one's, thousandths of a cell, from the fist to the end of the
cable. The copper goes on from there to the tip in the manifest. A clip whose second line does no work has only the first.
"""
import json, sys
from math import tau, floor, ceil, pi
from pathlib import Path
import numpy as np

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
from characters import moro
from characters.moro import CLIPS, CHARACTER, STREET

ROOT = HERE.parents[1]
MANIFEST = ROOT/'Assets/Kage/Art/Sprites/Roster/Moro/moro_anims.json'
OUT = ROOT/'Assets/Kage/Resources/Kage/MoroCables.json'
NODES, SIDE, TOP, HEAD = 56, 99., 176., 13.         # as in moro_parts.py
CELL = 172/CHARACTER['size']                        # mm across a cell (render.py, scale)
POINTS = 8
BOTH = 'moro.shortCircuit moro.crossover moro.highLow moro.twoCircuits moro.overTheHump moro.bothWays moro.overheadLine moro.everythingOn moro.unwinds'.split()
ONE = 'moro.layTheLine moro.longSpan moro.tap moro.slackWire moro.tripWire moro.callItIn moro.slack moro.slack.haul moro.reelIn'.split()


def catmull(count, fine):
    w = np.zeros((fine,count))
    for i in range(fine):
        u = i*(count-1)/(fine-1)
        k = min(count-2,int(u))
        t = u-k
        for d,v in zip((-1,0,1,2),(-.5*t+t*t-.5*t**3,1-2.5*t*t+1.5*t**3,.5*t+2*t*t-1.5*t**3,-.5*t*t+.5*t**3)):
            w[i,min(count-1,max(0,k+d))] += v
    return w


def ways(fist, points):
    if isinstance(points,dict):
        p = np.array([fist,*((fist[0]+a*STREET,fist[1]+b*STREET) for a,b in points['hand'])])
    else:
        p = np.array([fist,*((a*STREET,b*STREET) for a,b in points)])
    k = len(p)
    fine = catmull(k,(k-1)*24+1)@p
    run = np.r_[0,np.cumsum(np.hypot(*np.diff(fine,axis=0).T))]
    even = np.stack([np.interp(np.linspace(0,run[-1],NODES+1),run,fine[:,i]) for i in (0,1)],1)
    d = np.diff(even,axis=0)
    return np.unwrap(np.arctan2(d[:,1],d[:,0])), run[-1]


def asked(clip, field, frame):
    line = clip.get(field)
    if line is None:
        return []
    frames = clip['frames']
    each = [line]*len(frames) if isinstance(line,dict) or isinstance(line[0],tuple) else line
    turns = clip.get(field.replace('lash','way')) or [None]*len(frames)
    keys = sorted({f:(e,o) for f,e,o in zip(frames,each,turns)}.items())
    i = max((i for i,(f,_) in enumerate(keys) if f<=frame),default=0)
    j = min(i+1,len(keys)-1)
    a, b = keys[i][0], keys[j][0]
    t = min(1,max(0,(frame-a)/(b-a))) if b>a else 0.
    return [((keys[i][1][0],None),1-t),(keys[j][1],t)]


def line_from(entries, hand):
    """MoroCostume.line_from for a line that does not sway: the points from the fist to the end of the cable, mm ahead of his hips and up, and the copper's."""
    entries = [(e,w) for e,w in entries if w>1e-6 and e[0] is not None]
    total, way, long, first = 0., 0., 0., None
    for (points,turns),w in entries:
        a, l = ways(hand,points)
        if first is None:
            first = a
        else:
            by = float((first-a).mean()/tau)
            a = a+tau*(round(by) if turns is None else floor(by) if turns=='over' else ceil(by))
        total, way, long = total+w, way+a*w, long+l*w
    way, long = way/total, long/total-HEAD
    ends = np.array(hand)+np.cumsum(np.stack([np.cos(way),np.sin(way)],1)*(long/NODES),0)
    far, aside = np.abs(ends[:,0]).max(), abs(hand[0])
    if far>SIDE:
        long *= max(.3,(SIDE-aside)/max(1.,far-aside))
    up = hand[1]+(ends[:,1].max()-hand[1])*(min(1.,(SIDE-aside)/max(1.,far-aside)) if far>SIDE else 1.)
    if up>TOP:
        long *= max(.3,(TOP-hand[1])/max(1.,up-hand[1]))
    p = np.array(hand)+np.r_[np.zeros((1,2)),np.cumsum(np.stack([np.cos(way),np.sin(way)],1)*(long/NODES),0)]
    p[1:,1] = np.maximum(p[1:,1],2.3)
    away = long*(1-np.arange(NODES+1)/NODES)
    drawn = p.copy()
    drawn[1:,1] = np.maximum(p[1:,1],1.6+.0085*away[1:])
    on = drawn[-1]-drawn[-5]
    on /= max(1e-6,np.hypot(*on))
    if drawn[-1][1]+on[1]*HEAD<1.2 and on[1]<0:
        z = max(-1,min(0,(1.2-drawn[-1][1])/HEAD))
        on = np.array((np.sign(on[0])*(1-z*z)**.5,z))
    return drawn, np.array((drawn[-1][0],max(4.4,drawn[-1][1])))+on*HEAD


def solve(name, clip, image, exposure, field, hilt, tip):
    """The line of one picture. In the first exposure he comes out of his stance and in the last he goes back to it, so there the lines are mixed with those at rest: by as much as brings the copper to its place."""
    hand, copper = ((image[k][0]-.5)*CELL for k in (hilt,tip)), None
    hand = ((image[hilt][0]-.5)*CELL,(image[hilt][1]-.15)*CELL)
    copper = np.array(((image[tip][0]-.5)*CELL,(image[tip][1]-.15)*CELL))
    own = asked(clip,field,image['sourceFrame'])
    rest = asked(CLIPS['Idle@circuit' if clip.get('stance')=='circuit' else 'Idle'],field,0)
    best = None
    last = len(clip['frames'])-1
    mixes = [None]+([i/40 for i in range(41)] if exposure in (0,last) else [])
    for t in mixes:
        entries = own if t is None else ([(e,w*(1-t)) for e,w in rest]+[(e,w*t) for e,w in own] if exposure==0 else [(e,w*(1-t)) for e,w in own]+[(e,w*t) for e,w in rest])
        drawn, end = line_from(entries,hand)
        off = float(np.hypot(*(end-copper)))
        if best is None or off<best[0]-1e-3:
            best = off, drawn
    return best


def main():
    known = {c['id']:c for c in json.loads(MANIFEST.read_text(encoding='utf8'))['clips']}
    out, worst, left = [], [], 0
    for name in ONE+BOTH:
        clip, packed = CLIPS[name], known[name]
        begins, n = packed.get('starts'), packed['frameCount']
        shown = {}
        for slot,i in enumerate(packed['drawings']):
            e = max(k for k in range(n) if (begins[k] if begins else k*len(packed['drawings'])/n)<=slot+1e-6)
            shown.setdefault(i,e)
        first, end = max(0,min(clip['strikes'])-3), min(n-1,max(clip['strikes'])+3)
        if name in ('moro.slack.haul','moro.reelIn','moro.unwinds'):
            first, end = 0, n-1                     # the light runs home along these, or on through the haul
        pictures, rows = [], []
        for i,image in enumerate(packed['images']):
            if not first<=shown.get(i,-1)<=end:
                continue
            row, far = [], 0.
            for field,hilt,tip in (('lash','Blade_Hilt','Blade_Tip'),('off_lash','Off_Hilt','Off_Tip'))[:2 if name in BOTH else 1]:
                off, drawn = solve(name,clip,image,shown[i],field,hilt,tip)
                far = max(far,off/CELL*3264)
                worst.append((off/CELL*3264,name,i,shown[i],field))
                p = np.stack([np.interp(np.linspace(0,NODES,POINTS),np.arange(NODES+1),drawn[:,k]) for k in (0,1)],1)
                row += [round(v*1000) for x,y in p for v in (.5+x/CELL,.15+y/CELL)]
            if far>45:                          # coming out of his stance or back into it: not a line to run a light on
                left += 1
                continue
            pictures.append(i)
            rows += row
        out.append(dict(id=name,both=name in BOTH,pictures=pictures,places=rows))
    worst.sort(reverse=True)
    print(left,'pictures left out')
    print(len(worst),'lines; the copper is off by, mm of the street: worst',[(round(w[0]),*w[1:]) for w in worst[:14]],'middle',round(worst[len(worst)//2][0],1))
    for name in ONE+BOTH:
        print(f"  {name:22} worst {max(w[0] for w in worst if w[1]==name):6.1f}")
    if '--check' not in sys.argv:
        OUT.write_text(json.dumps(dict(points=POINTS,clips=out),separators=(',',':')),encoding='utf-8')
        print(OUT,OUT.stat().st_size)


if __name__=='__main__':
    main()
