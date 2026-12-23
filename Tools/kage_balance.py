"""Puts the figures of ActOneBalanceReport (EditMode, explicit) side by side.

  python Tools/kage_balance.py <folder> [<folder after>] [--fight kuroe,garan] [--ladder] [--attacks] [--waves] [--out report.md]

A folder is a Logs/balance-<label> the fixture wrote. One folder gives its own figures, two give before -> after.
cost     bars of health Kage loses for each foe he beats; below 1 he usually wins. The number to compare difficulty by.
won      the foe fell before Kage had lost one bar
seconds  time to beat, over the fights that ended before the cap (240 s, a road 420 s)
+-       standard error of the mean (cost: jackknife over the fights)
"""
import argparse, csv, math
from collections import defaultdict
from pathlib import Path

PLAYERS = ['slash', 'jab', 'masher', 'average', 'careful', 'expert']     # the ladder's; jumper and turtle only provoke answers


def rows(folder, name):
    path = Path(folder) / name
    if not path.exists(): return []
    with open(path, encoding='utf8') as f: return list(csv.DictReader(f))


def mean(v): return sum(v) / len(v) if v else float('nan')


def err(v):
    if len(v) < 2: return float('nan')
    m = mean(v)
    return math.sqrt(sum((x - m) ** 2 for x in v) / (len(v) - 1) / len(v))


def ratio(a, b):
    """Sum of a over sum of b, with its jackknife error."""
    A, B, n = sum(a), sum(b), len(a)
    if B <= 0: return float('inf'), float('nan')
    whole = A / B
    if n < 2: return whole, float('nan')
    parts = [(A - x) / (B - y) if B - y > 0 else whole for x, y in zip(a, b)]
    m = mean(parts)
    return whole, math.sqrt((n - 1) / n * sum((p - m) ** 2 for p in parts))


def order(cell):
    fight, phase, gear, rage, player = cell
    return fight, phase, gear, rage, PLAYERS.index(player) if player in PLAYERS else 9


def cells(folder):
    out = defaultdict(list)
    for r in rows(folder, 'fights.csv'): out[r['fight'], int(r['phase']), r['gear'], r['rage'], r['player']].append(r)
    return out


def summary(group):
    f = lambda k: [float(r[k]) for r in group]
    over = [float(r['seconds']) for r in group if r['over'] == '1']
    cost, e = ratio(f('lost'), f('foeLost'))
    road = group[0]['fight'].count('.') > 0
    if road: cost, e = mean(f('lost')), err(f('lost'))
    return dict(n=len(group), won=mean(f('won')), over=len(over) / len(group), sec=mean(over), sece=err(over), cost=cost, coste=e,
                hits=60 * sum(f('hits')) / sum(f('seconds')), blocked=60 * sum(f('blocked')) / sum(f('seconds')), caught=60 * sum(f('caught')) / sum(f('seconds')),
                guard=60 * sum(f('guarded')) / sum(f('seconds')), evade=60 * sum(f('evasions')) / sum(f('seconds')),
                parry=60 * sum(f('parried')) / sum(f('seconds')), burst=mean(f('burst')), most=max(f('most')), unnamed=mean(f('unnamed')),
                attacks=60 * sum(f('attacks')) / sum(f('seconds')))


def ladder(sets):
    """One line a fight: every player counts the same, so the order of the fights doesn't hang on who was played most."""
    out = ['| fight | gear | rage | players | fights | won | seconds | cost |', '| --- ' * 8 + '|']
    groups = defaultdict(lambda: [{} for _ in sets])
    for i, s in enumerate(sets):
        for (fight, phase, gear, rage, player), rows_ in s.items(): groups[fight, phase, gear, rage][i][player] = summary(rows_)
    lines = []
    for (fight, phase, gear, rage), got in groups.items():
        both = [p for p in PLAYERS if all(p in g for g in got)]
        if not both: continue
        m = [dict(n=sum(g[p]['n'] for p in both), won=mean([g[p]['won'] for p in both]), sec=mean([g[p]['sec'] for p in both if g[p]['over']]),
                  cost=mean([g[p]['cost'] for p in both]), e=math.sqrt(sum((g[p]['coste'] or 0) ** 2 for p in both)) / len(both)) for g in got]
        b = m[1] if len(m) > 1 else False
        lines.append((phase >= 0, gear, rage, m[-1]['cost'], '| ' + ' | '.join([fight + (f' phase {phase + 1}' if phase >= 0 else ''), gear, rage, ', '.join(both)] + [pair(m[0], b, f) for f in (
            lambda x: str(x['n']), lambda x: f"{100 * x['won']:.0f} %", lambda x: num(x['sec']), lambda x: f"{num(x['cost'], 2)} ±{num(x['e'], 2)}")]) + ' |'))
    return out + [l[-1] for l in sorted(lines)]


def pair(a, b, show): return ' -> '.join(show(x) if x else '-' for x in ((a, b) if b is not False else (a,)))


def num(v, digits=0): return '-' if v != v else ('inf' if v == float('inf') else f'{v:.{digits}f}')


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('before'); p.add_argument('after', nargs='?')
    p.add_argument('--fight'); p.add_argument('--ladder', action='store_true', help='only the table of every fight, averaged over the players'); p.add_argument('--attacks', action='store_true'); p.add_argument('--waves', action='store_true'); p.add_argument('--out')
    a = p.parse_args()
    only = set(a.fight.split(',')) if a.fight else None
    folders = [a.before] + ([a.after] if a.after else [])
    sets = [cells(f) for f in folders]
    keys = sorted({k for s in sets for k in s if not only or k[0] in only}, key=order)
    text = ['| fight | gear | rage | player | n | won | seconds | cost | hits/min | guarded by Kage/min | parried or dodged/min | foe guards/min | foe evasions/min | worst 2 s |', '| --- ' * 14 + '|']
    for k in keys:
        s = [summary(x[k]) if k in x else None for x in sets]
        b = s[1] if len(s) > 1 else False
        name = k[0] + (f' phase {k[1] + 1}' if k[1] >= 0 else '')
        text.append('| ' + ' | '.join([name, k[2], k[3], k[4]] + [pair(s[0], b, f) for f in (
            lambda x: str(x['n']), lambda x: f"{100 * x['won']:.0f} %", lambda x: f"{num(x['sec'])} ±{num(x['sece'], 1)}" + ('' if x['over'] == 1 else f" ({100 * x['over']:.0f} % ended)"),
            lambda x: f"{num(x['cost'], 2)} ±{num(x['coste'], 2)}", lambda x: num(x['hits'], 1), lambda x: num(x['blocked'], 1), lambda x: num(x['caught'], 1), lambda x: num(x['guard'], 1),
            lambda x: num(x['evade'], 1), lambda x: num(x['burst'], 2))]) + ' |')
    if a.ladder: text = ladder([{k: v for k, v in s.items() if not only or k[0] in only} for s in sets])
    if a.attacks:
        for fight in sorted({k[0] for k in keys}):
            for i, folder in enumerate(folders):
                got = defaultdict(lambda: defaultdict(lambda: [0, 0, 0, 0, 0.0]))
                for r in rows(folder, 'attacks.csv'):
                    if r['fight'] != fight or r['who'] == 'kage' or r['kind'] != 'attack': continue
                    m = got[r['who']][r['move']]
                    for j, c in enumerate(('uses', 'hits', 'blocked', 'stopped', 'damage')): m[j] += float(r[c])
                kit = defaultdict(set)
                for r in rows(folder, 'kit.csv'): kit[r['who']].add(r['move'])
                for who, moves in sorted(got.items()):
                    uses, damage = sum(m[0] for m in moves.values()) or 1, sum(m[4] for m in moves.values()) or 1
                    text += ['', f'**{who}** in {fight}, {Path(folder).name}: {uses:.0f} attacks', '', '| attack | use | lands per use | guarded per use | damage |', '| --- ' * 5 + '|']
                    for name, m in sorted(moves.items(), key=lambda x: -x[1][4]):
                        text.append(f'| {name} | {100 * m[0] / uses:.1f} % | {m[1] / max(1, m[0]):.2f} | {m[2] / max(1, m[0]):.2f} | {100 * m[4] / damage:.0f} % |')
                    never = sorted(kit[who] - set(moves))
                    if never: text.append(f'\nNever used: {", ".join(never)}')
    if a.waves:
        got = [defaultdict(list) for _ in folders]
        for i, folder in enumerate(folders):
            for r in rows(folder, 'waves.csv'):
                if not only or r['fight'] in only: got[i][r['fight'], r['gear'], r['player'], int(r['wave']), r['ids']].append(r)
        text += ['', '| road | gear | player | wave | foes | bars lost | seconds | worst 2 s | at once |', '| --- ' * 9 + '|']
        for k in sorted({k for g in got for k in g}, key=lambda k: (k[0], k[1], (PLAYERS + [k[2]]).index(k[2]), k[3])):
            s = []
            for g in got:
                w = g.get(k)
                f = lambda c: [float(r[c]) for r in w]
                s.append(w and dict(lost=mean(f('lost')), e=err(f('lost')), sec=mean(f('seconds')), burst=mean(f('burst')), most=max(f('most'))))
            b = s[1] if len(s) > 1 else False
            text.append('| ' + ' | '.join([k[0], k[1], k[2], str(k[3]), k[4].replace('+', ', ')] + [pair(s[0], b, f) for f in (
                lambda x: f"{num(x['lost'], 2)} ±{num(x['e'], 2)}", lambda x: num(x['sec']), lambda x: num(x['burst'], 2), lambda x: num(x['most']))]) + ' |')
    out = '\n'.join(text) + '\n'
    if a.out: Path(a.out).write_text(out, encoding='utf8')
    else:
        import sys
        sys.stdout.reconfigure(encoding='utf8')
        print(out)


if __name__ == '__main__': main()
