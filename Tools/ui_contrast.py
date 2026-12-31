"""py Tools/ui_contrast.py DIR  (ScreenReviewRender -screenOut DIR -contrast).

Estimate WCAG contrast at the glyphs, with the disc and again without. Use the assigned ink at
full coverage (ignore font smoothing), over the actual plate, shadow or outline.
Outputs one row per visible label. Keep decorative type and fades in the report
so the reviewer can distinguish them from text held for reading.
"""
from collections import Counter
import csv
import sys
from pathlib import Path

import numpy as np
from PIL import Image


def linear(c):
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def luminance(rgb):
    return linear(rgb / 255.) @ [.2126, .7152, .0722]


def ratio(ink, alpha, bg):
    # Unity blends this camera canvas in linear light.
    back = luminance(bg)
    front = back + (ink - back) * alpha
    contrasts = (np.maximum(front, back) + .05) / (np.minimum(front, back) + .05)
    return round(float(contrasts.min()), 3)


def brush_ink(region):
    # The callout is painted into a texture. Sample the opaque cream lettering,
    # excluding the dark keyline, orange glow and transparent space.
    art = Path(__file__).resolve().parents[1] / 'Assets/Kage/Content/CoreUI/UI/Img'
    pic = Image.open(art / 'callout_perfect_parry.png').convert('RGBA')
    rows, cols = region.shape
    rgba = np.asarray(pic.resize((cols, rows)))
    ink = luminance(rgba[:, :, :3])
    core = (rgba[:, :, 3] > 230) & (ink > .6)
    return core, ink[core]


def measure(path):
    def pixels(p):
        return np.asarray(Image.open(p).convert('RGB'), dtype=np.int16)

    full = pixels(path.parent.parent / (path.stem + '.png'))
    bg = pixels(path.with_suffix('.bg.png'))
    shade = pixels(path.with_suffix('.shade.png'))
    lines = path.read_text(encoding='utf-8-sig').splitlines()
    # The extra pass has both landscapes but only the outgoing map's text.
    # Old captures have no layer column and can still be used as a baseline.
    layers = any('\tleaving\t' in line for line in lines)
    leaving = pixels(path.with_suffix('.leaving.png')) if layers else bg
    changed = {'current': np.abs(full - leaving).max(axis=2) >= 3}
    if layers:
        changed['leaving'] = np.abs(leaving - bg).max(axis=2) >= 3
    for line in lines:
        *bounds, size, color, parent, label = line.split('\t', 7)
        layer, sep, text = label.partition('\t')
        if not sep:
            layer, text = 'current', label
        x, y, right, bottom = [max(0, int(v)) for v in bounds]
        region = np.s_[y:bottom, x:right]
        mask = changed[layer][region]
        if not mask.any():
            continue
        rgba = np.frombuffer(bytes.fromhex(color), dtype=np.uint8)
        alpha = rgba[3] / 255.
        lum = luminance(rgba[:3])
        if size == '0':
            mask, lum = brush_ink(mask)
        sun, off = (ratio(lum, alpha, image[region][mask]) for image in (bg, shade))
        # Hold display lettering to the title standard too, except large numbers and symbols.
        target = 3 if int(size) >= 24 and len(text.strip()) <= 3 else 4.5
        # Keep the moving edge and intentional entrance fades separate from held text.
        state = 'held'
        if path.stem.startswith('change-'):
            state = 'wipe-' + layer if layers else 'wipe'
        elif path.stem.startswith('unlock-') and alpha < .999:
            state = 'fade'
        elif (parent in ('Portrait', 'Content', 'Armory') and alpha <= .21
              and len(text) <= 2):
            state = 'watermark'
        yield (path.stem, parent, text, x, y, size, color, sun, off, target, state,
               'FAIL' if min(sun, off) < target else 'pass')


def main(folder):
    paths = sorted((folder / 'contrast').glob('*.tsv'))
    if not paths:
        sys.exit('No -contrast shots in ' + str(folder))
    totals = Counter()
    with (folder / 'contrast.csv').open('w', newline='', encoding='utf-8-sig') as f:
        out = csv.writer(f)
        out.writerow('shot parent text x y size rgba sun shade target state status'.split())
        for path in paths:
            rows = list(measure(path))
            out.writerows(rows)
            totals.update((r[-2], r[-1]) for r in rows)
            print(path.stem, sum(r[-1] == 'FAIL' for r in rows), 'failures in', len(rows))
    for state in sorted({state for state, status in totals}):
        passed = totals[state, 'pass']
        print(state, passed, 'of', passed + totals[state, 'FAIL'], 'passed with and without the sun')


if __name__ == '__main__':
    main(Path(sys.argv[1]))
