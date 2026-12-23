"""Compares two dumps of Assets/Kage/Tests/EditMode/UnchangedReport.cs (SAN-196): what Act I's redesign had to leave alone.

  python Tools/kage_unchanged.py <before>/Logs/unchanged-before <after>/Logs/unchanged-after

Prints each file that differs with its first differing lines, and for pictures how many pixels differ and by how much. Left out: Kage's
ink cues in the fights, and pictures that differ no more than two pictures of one commit do. Kasane's hanging chain weight may still
be listed (184 pixels in kasane-down): it swings by the Editor's clock, which is another in every run.
"""
import difflib, sys
from pathlib import Path


def pictures(a, b):
    """What differs, unless two pictures of one commit differ as much: hanging parts never fall quite the same way twice."""
    n, most = differ(a, b)
    again = [differ(p, p.parent.with_name('pictures-again')/p.name) for p in (a, b)]
    if n <= 100 and most <= 100 and n <= 3 * max(30, *(m for m, _ in again)): return ''
    return f'{n} pixels, by {most} of 255 at most; between two pictures of one commit {again[0][0]} and {again[1][0]}'


def differ(a, b):
    from PIL import Image, ImageChops
    x, y = Image.open(a).convert('RGB'), Image.open(b).convert('RGB')
    h = ImageChops.difference(x, y).convert('L').histogram()
    return sum(h[1:]), max(i for i, c in enumerate(h) if c)


def text(a, b):
    # Kage's katana cuts have shown ink since SAN-180: cues of his own, and nothing else in a fight
    x, y = ([l for l in p.read_text(encoding='utf8').splitlines() if ' CUE VFX_Kage_Ink' not in l] for p in (a, b))
    if x == y: return ''
    if a.parent.name == 'fights':       # one early difference changes all that follows: only the first counts
        i = next((i for i, (p, q) in enumerate(zip(x, y)) if p != q), min(len(x), len(y)))
        return f'line {i + 1} of {len(x)}\n    - {x[i][:230] if i < len(x) else "(end)"}\n    + {y[i][:230] if i < len(y) else "(end)"}'
    lines = [l for l in difflib.unified_diff(x, y, lineterm='', n=0) if l[0] in '+-' and l[:3] not in ('+++', '---')]
    return f'{len(lines)} lines\n' + '\n'.join('    ' + l[:200] for l in lines[:40])


def main():
    before, after = Path(sys.argv[1]), Path(sys.argv[2])
    a, b = ({p.relative_to(r) for r in [root] for p in r.rglob('*') if p.is_file() and p.parent.name != 'pictures-again'} for root in (before, after))
    for p in sorted(a - b): print('only before:', p)
    for p in sorted(b - a): print('only after: ', p)
    same = {}
    for p in sorted(a & b):
        why = '' if (before/p).read_bytes() == (after/p).read_bytes() else (pictures if p.suffix == '.png' else text)(before/p, after/p)
        if why: print(f'DIFFERS {p}: {why}')
        else: same[p.parts[0]] = same.get(p.parts[0], 0) + 1
    print('the same:', ', '.join(f'{n} {k}' for k, n in same.items()) or 'nothing')


if __name__ == '__main__': main()
