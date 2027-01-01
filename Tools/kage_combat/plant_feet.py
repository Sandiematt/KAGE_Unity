"""plant_feet.py : where the feet of a clip stand on the deck, drawing by drawing, and the step of the game that belongs to it. One plan writes both, so neither can slide against the other.

  import plant_feet
  rows, way = plant_feet.plant(clip, total, hits, plan)

clip   a pose of the clip as its take has it (render.py --pose-only --tween, without a plant), with starts and anchors
plan   frames of the move and metres of the fight:
         x      [(frame, metres), ...] how far he is carried, eased between the entries
         R, L   [(from, to, place), ...] the stands of each foot: its place on the deck, from where his hips were at frame 0. None: where the take puts it down.
                Between two stands the foot is in the air and goes as the take has it, brought over to both ends
         lift   the least height of a step at its middle, metres (.09)
rows   one row a drawing for the clip's field plant (render.py, planted)
way    how far he has been carried at each frame. He moves when the drawing does: a foot is as still as its picture. Give it the clip as it was drawn with its plant
       (planted) and as it lies in the project (shipped), and it follows the drawings that are left after optimize_sheets.py
"""
import bisect
import played

M = 1.9/2.98*5.12


def smooth(t):
    t = max(0.,min(1.,t))
    return t*t*(3-2*t)


def slot(clip, exposure):
    n, starts, drawings = clip['frameCount'], clip.get('starts'), clip['drawings']
    if not starts:
        return min(len(drawings)-1,int(exposure*len(drawings)/n+.001))
    k = min(int(exposure),n-1)
    return min(starts[k+1]-1,starts[k]+int((exposure-k)*(starts[k+1]-starts[k])+1e-6))


def source(clip, shipped):
    """optimize_sheets.py leaves drawings out and holds their neighbours: for each slot of the clip, the slot whose drawing the game shows there."""
    images = [clip['images'][i] for i in clip['drawings']]
    said = [shipped['images'][i] for i in shipped['drawings']]
    assert len(images)==len(said) and clip['starts']==shipped['starts'], 'the shipped clip has other exposures: draw and ship it again'
    apart = lambda a,b: sum(abs(x-y) for k in ('feet','pivot') for x,y in zip(a[k],b[k]))
    return [min(range(len(images)),key=lambda j: (round(apart(images[j],im),3),abs(j-i))) for i,im in enumerate(said)]


def plant(clip, total, hits, plan, planted=None, shipped=None):
    n, starts, count = clip['frameCount'], clip['starts'], len(clip['drawings'])
    shown = lambda t: played.exposure(n,clip['strikes'],total,hits,t)
    # the frame of the move at which each drawing comes on
    grid = [i/50 for i in range(total*50)]
    exposures = [shown(t) for t in grid]
    times = [k+j/(b-a) for k,(a,b) in enumerate(zip(starts,starts[1:])) for j in range(b-a)]
    at = [grid[min(len(grid)-1,bisect.bisect_left(exposures,u-1e-4))] for u in times]
    images = [clip['images'][i] for i in clip['drawings']]
    ground = min(i['feet'][3*s+1] for i in images for s in (0,1))
    take = [[((i['feet'][3*s]-.5)*M,(i['feet'][3*s+1]-ground)*M) for s in (0,1)] for i in images]
    high = [(i['pivot'][1]-ground)*M for i in images]
    keys = plan['x']

    def carried(t):
        if t<=keys[0][0]:
            return keys[0][1]
        for (a,u),(b,v) in zip(keys,keys[1:]):
            if t<=b:
                # Hermite, with the slopes of its neighbours: he does not stop at an entry he only passes
                i = keys.index((a,u))
                slope = lambda j: 0 if j in (0,len(keys)-1) or (keys[j][1]-keys[j-1][1])*(keys[j+1][1]-keys[j][1])<=0 else (keys[j+1][1]-keys[j-1][1])/(keys[j+1][0]-keys[j-1][0])
                h, q = b-a, (t-a)/(b-a)
                return u*(1+2*q)*(1-q)**2+slope(i)*h*q*(1-q)**2+v*q*q*(3-2*q)+slope(i+1)*h*q*q*(q-1)
        return keys[-1][1]

    def of_take(t, s):
        """The take's own foot at a frame, between the drawings."""
        i = max(0,min(count-1,bisect.bisect_right(at,t+1e-6)-1))
        j = min(count-1,i+1)
        q = 0 if at[j]<=at[i] else min(1,(t-at[i])/(at[j]-at[i]))
        return tuple(a+(b-a)*q for a,b in zip(take[i][s],take[j][s]))

    def foot(t, s):
        stands = [(a,b,carried(a)+of_take(a,s)[0] if x is None else x) for a,b,x in plan['RL'[s]]]
        ahead, over = of_take(t,s)
        for a,b,x in stands:
            if a-1e-6<=t<=b+1e-6:
                # a heel the take has lifted a little stays so; a foot it holds in the air comes down flat
                return x-carried(t), over if over<.03 else 0., smooth((over-.02)/.05)
        before, after = [s_ for s_ in stands if s_[1]<t], [s_ for s_ in stands if s_[0]>t]
        def off(stand, end):
            f, h = of_take(end,s)
            return stand[2]-carried(end)-f, (h if h<.03 else 0.)-h, smooth((h-.02)/.05)
        if before and after:
            a, b = before[-1], after[0]
            u, (d0,h0,f0), (d1,h1,f1) = (t-a[1])/(b[0]-a[1]), off(a,a[1]), off(b,b[0])
            q = smooth(u)
            far = abs(b[2]-a[2])
            arc = min(plan.get('lift',.09),.4*far)*4*u*(1-u)
            return ahead+d0+(d1-d0)*q, max(over+h0+(h1-h0)*q,arc,0.), f0*(1-q)**2+f1*q*q
        a = (before or after)[-1 if before else 0]
        d, h, f = off(a,a[1] if before else a[0])
        q = 1-smooth(abs(t-(a[1] if before else a[0]))/5)
        return ahead+d*q, max(0.,over+h*q), f*q

    rows = [[[round(v,4) for v in foot(t,s)] for s in (0,1)]+[round(h,4)] for t,h in zip(at,high)]
    held = source(planted,shipped) if shipped else range(count)
    way = [carried(at[held[slot(clip,shown(f+.02))]]) for f in range(total)]
    return rows, way
