"""How long the game shows each exposure of a clip: a sub-boss's, and Kage's.

played.json holds a sub-boss's moves (total frames and hit windows), the slowest he plays them and his steps in metres a frame.
SubBossDrawingRateTests in the game writes it, and holds the finished sheets to the same sums.
played_kage.json holds Kage's sets, from KageDrawingRateTests: clip by clip, the fight frames of every exposure as the game itself plays it, the
longest of all the moves that show it. A set of his lends clips to others, so their moves count too.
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
    if plain in ('Walk','Run'):
        step = him[plain.lower()]
        return [stride/count/step]*count if step>0 else None
    found = [0.]*count
    for name in {key if contract.is_attack(key) else plain, *names}:
        if name not in him['moves']:
            continue
        total, hits = him['moves'][name]
        stay = [0.]*count
        for i in range(total*20):
            t = (i+.5)/20
            stay[int(t/total*(count-.01) if plain=='GetUp' else exposure(count,strikes,total,hits,t))] += .05/him['speed']
        found = [max(a,b) for a,b in zip(found,stay)]
    return found if any(found) else None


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
