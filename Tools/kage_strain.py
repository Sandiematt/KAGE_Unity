"""How much a road asks of a player (SAN-358): the table of Logs/roads-LABEL.csv, which Kage.Tests.ActThreeLooks.RoadsCommandLine writes.

  py Tools/kage_strain.py LABEL [LABEL ...]        each road: its strain, waves and seconds; several labels of one state are put together
  py Tools/kage_strain.py LABEL --waves act3.stretch3        its waves one by one, and what each kind of foe did with his time

Strain is the bars of health a road costs the mixing bot, over the bars a player has for it: one, and in Act III a share of one back at every gate but the last (gateHealShare).
"""
import csv, json, statistics as st, sys
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def rows(kind, labels):
    return [r for l in labels for r in csv.DictReader(open(ROOT/f'Logs/{kind}-{l}.csv'))]


def table(labels):
    heal = json.loads((ROOT/'Assets/Kage/Resources/Tuning/health.json').read_text(encoding='utf-8-sig'))['gateHealShare']
    roads = defaultdict(lambda: defaultdict(list))
    for r in rows('roads', labels):
        roads[r['stage']][r['seed']].append(r)
    out = {}
    for stage, seeds in roads.items():
        waves = [r for s in seeds.values() for r in s]
        has = 1+(heal*(int(waves[0]['gates'])-1) if stage.startswith('act3') else 0)
        cost = [sum(float(r['bars']) for r in s) for s in seeds.values()]
        kinds = defaultdict(list)
        for r in waves:
            kinds[r['foes']].append(int(r['ended']))
        never = [(k, len(v)-sum(v), len(v)) for k, v in kinds.items() if (len(v)-sum(v))*6 > len(v)]
        out[stage] = dict(strain=st.mean(cost)/has, error=(st.stdev(cost)/len(cost)**.5/has if len(cost) > 1 else 0), bars=st.mean(cost), has=has, waves=len(waves)/len(seeds), n=len(seeds),
                          median=st.median(float(r['seconds']) for r in waves), total=sum(float(r['seconds']) for r in waves)/len(seeds),
                          stuck=sum(1-int(r['ended']) for r in waves), of=len(waves), never=never, health=waves[0]['health'])
    return out


if __name__ == '__main__':
    args = sys.argv[1:]
    look = args[args.index('--waves')+1].split(',') if '--waves' in args else []
    labels = [a for i, a in enumerate(args) if a not in ('--waves', '--scale') and (i == 0 or args[i-1] not in ('--waves', '--scale'))]
    t = table(labels)
    scale = max([v['strain'] for k, v in t.items() if k.startswith('act2')] or [float(args[args.index('--scale')+1]) if '--scale' in args else 0])
    for stage, v in t.items():
        print(f"{stage:14} strain {v['strain']:5.2f} +-{v['error']:.2f}"+(f" = {v['strain']/scale:4.2f} of Act II" if scale else '')+f"  bars {v['bars']:5.1f} of {v['has']:.2f}  waves {v['waves']:4.1f}  median {v['median']:4.0f} s  road {v['total']/60:4.1f} min"
              f"  not ended {v['stuck']}/{v['of']}  n {v['n']}  health {v['health']}  "+', '.join(f'{k} {a}/{b}' for k, a, b in v['never']))
    for stage in look:
        g = defaultdict(list)
        for r in rows('roads', labels):
            if r['stage'] == stage: g[int(r['wave']), r['foes']].append(r)
        print('--', stage)
        for (n, foes), R in sorted(g.items()):
            m = lambda c: st.mean(float(r[c]) for r in R)
            print(f"  {n:2} {foes:46} {m('seconds'):4.0f} s  {m('bars'):5.2f} bars ({60*m('bars')/max(1,m('seconds')):.2f} a min)  ended {sum(int(r['ended']) for r in R)}/{len(R)}  together {m('together'):.1f} s  Kage reels {m('reels')/m('seconds'):.0%} swings {m('swings')/m('seconds'):.0%} near {m('near')/m('seconds'):.0%} apart {m('apart'):.1f} m, struck {60*m('taken')/m('seconds'):.0f}/min thrown {m('away'):.1f}")
    if look:
        g = defaultdict(list)
        for r in rows('roadfoes', labels):
            if r['stage'] in look: g[r['foe']].append(r)
        print('  what each kind did, as a share of the time it lived; damage a minute is what Kage did to it')
        for foe, R in g.items():
            m = lambda c: sum(float(r[c]) for r in R)
            t0 = max(.1, m('lived'))
            print(f"  {foe:18} n {len(R):3} fell {m('fell')/len(R):4.0%} lived {t0/len(R):4.0f} s health {m('full')/len(R):4.0f} damage {60*m('damage')/t0:4.0f}/min landed {60*m('landed')/t0:4.0f} stopped {60*m('stopped')/t0:4.0f}  "+
                  ' '.join(f"{c} {m(c)/t0:4.0%}" for c in ('guard', 'reeling', 'strikes', 'free', 'far', 'above', 'behind')))
