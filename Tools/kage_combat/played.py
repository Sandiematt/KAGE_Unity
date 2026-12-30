"""How long the game shows each exposure of a clip: a sub-boss's, and Kage's.

played.json holds a sub-boss's moves (total frames and hit windows), the slowest he plays them and his steps in metres a frame. Raikon's entry has
speeds besides: the moves that only his later phases play, each with the slowest it is ever played at. It leaves out the six moves no phase plays any more.
The entries of Act II's own six have speeds too where a phase of theirs calls for it, and leave nothing out.
KageEditor.SpriteTimingExport in the game writes it, and SubBossDrawingRateTests holds the finished sheets to the same sums.
played_kage.json holds Kage's sets, from KageDrawingRateTests: clip by clip, the fight frames of every exposure as the game itself plays it, the
longest of all the moves that show it. A set of his lends clips to others, so their moves count too.
<game id>_reach.json, from SpriteTimingExport too, holds how far each blow of a fighter gets and how high (hits below). pack.py holds his strikes to it.
Raikon has one, and Tsugumi, Sayo, Utsushi, Kasane, the Hollow Ward and the Hollow Mimic.
"""
import math

import contract


def exposure(count, strikes, total, hits, frame):
    """The exposure on show at a frame of a move: SpriteClip.Exposure() of the C#, which explains it."""
    last = count-.01
    if not hits or not strikes:
        return min(last,frame*count/max(1,total))
    spans = []
    for a, b in sorted([h[0],max(h)] for h in hits):
        if spans and a<=spans[-1][1]:
            spans[-1][1] = max(spans[-1][1],b)
        else:
            spans.append([a,b])
    while len(spans)>len(strikes):
        near = min(range(len(spans)-1), key=lambda i: spans[i+1][0]-spans[i][1])
        spans[near][1] = spans.pop(near+1)[1]
    live = lambda s: max(0,min(2,(strikes[s+1] if s+1<len(strikes) else count)-strikes[s]))
    start = at = 0
    for i, (a, b) in enumerate(spans):
        end = len(strikes)-1 if i==len(spans)-1 else i
        if frame<a:
            return max(0,min(at+(strikes[i]-at)*(frame-start)/(a-start),strikes[i]-.01))
        if frame<b+1:
            into = (frame-a)/(b+1-a)*sum(live(s) for s in range(i,end+1))
            for s in range(i,end+1):
                if into<live(s):
                    return min(last,strikes[s]+into)
                into -= live(s)
        start, at = b+1, strikes[end]+live(end)
    done = (frame-start)/(total-start) if total>start else 1
    return min(last,at+(count-at)*done)


def stays(him, key, count, strikes, names, stride):
    """Fight frames each exposure is on show at the slowest anything plays it. None for a clip that runs by the clock.

    stride is metres in one cycle of a loop.
    """
    if 'moves' not in him:
        found = him.get(key)
        return found if found and len(found)==count and any(found) else None
    plain = contract.base(key)
    if plain in ('Walk','WalkBack','Run'):
        step = him['run' if plain=='Run' else 'walk']
        return [stride/count/step]*count if step>0 else None
    found = [0.]*count
    for name in {key if contract.is_attack(key) else plain, *names}:
        if name not in him['moves']:
            continue
        total, hits = him['moves'][name]
        speed = him.get('speeds',{}).get(name,him['speed'])
        stay = [0.]*count
        for i in range(total*20):
            t = (i+.5)/20
            stay[int(t/total*(count-.01) if plain=='GetUp' else exposure(count,strikes,total,hits,t))] += .05/speed
        found = [max(a,b) for a,b in zip(found,stay)]
    return found if any(found) else None


MAX_SLIDE = .45     # metres the game may slide a picture towards its hit point: SpriteBridge.MaxSlide


def slot(clip, exposure):
    """The place in drawings an exposure begins at: SpriteClip.Slot() of the C#."""
    count, starts = clip['frameCount'], clip.get('starts') or ()
    if len(starts)>count:
        return starts[exposure]
    return min(len(clip['drawings'])-1,int(exposure*len(clip['drawings'])/count+.001))


def hits(clip, move, metres):
    """Each hit window of a move against the clip that shows it, by the sums of SpriteBridge.Gap(). move is an entry of <game>_reach.json.

    Returns (window, gap, exposure, (x, y)) for each: metres the hit point lies beyond the drawn contact, negative when the drawing reaches
    further, and the exposure where the contact gets furthest, with its place in metres ahead of his feet and up. The gap is None for a window that
    shows no strike. metres is the size of a sheet unit in the game.
    """
    count, strikes, found = clip['frameCount'], clip['strikes'], []
    spans = [(w['from'],w['to']) for w in move['hits']]

    def contact(e):
        x, y = clip['images'][clip['drawings'][slot(clip,e)]]['contact']
        return (x-clip['pivotNormalized'][0])*5.12*metres, (y-clip['pivotNormalized'][1])*5.12*metres
    for window in move['hits']:
        shown = {int(exposure(count,strikes,move['total'],spans,f)) for f in range(window['from'],window['to']+1)}
        worst = None
        for e in sorted(shown):
            live = [k for s in strikes if e in (s,s+1) for k in (s,s+1) if k<count]
            if live:
                best = max(live,key=lambda k:contact(k)[0])
                gap = window['reach']-contact(best)[0]
                if worst is None or gap>worst[0]:
                    worst = gap, best, contact(best)
        found.append((window,*(worst or (None,None,None))))
    return found


LONGEST = 2.1  # fight frames one drawing may stay: SubBossDrawingRateTests holds the sheets to it


def spread(stays, rate):
    """Drawings for each exposure, rate of them a fight frame. Rounded along the clip and not one by one, so they come evenly."""
    found, time, done = [], 0., 0
    for i, f in enumerate(stays):
        time += f*rate
        up = math.ceil(time-.02) if i==len(stays)-1 else round(time)
        found.append(max(1,up-done,math.ceil(f/LONGEST-1e-3)))
        done += found[-1]
    return found


BREATH = 6, 22      # drawings a held pose that breathes takes for one way, at least and at most


def breath(n):
    """Where in a held pose each of its n drawings is, 0 to 1, for a hold that breathes (render.py, breaths): out, and back over the same drawings, as often
    as it takes to end where the next exposure begins (1). About a third of n are drawn, never one twice in a row, and it slows down where it turns."""
    way = max(BREATH[0],min(BREATH[1],round(n/3)))
    way += (n-way)%2
    if way>=n:
        return [k/n for k in range(n)]
    back = (n-way)//2
    turns = math.ceil(back/way)
    path = list(range(way))
    for i in range(turns):
        low = way-(back*(i+1)//turns-back*i//turns)
        path += [*range(way,low,-1),*range(low,way)]
    return [(1-math.cos(math.pi*p/way))/2 for p in path]
