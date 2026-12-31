"""Nagi's sheets for the game, from a pack.py --export at full size. Python with Pillow and NumPy; needs no Blender.

python Tools/kage_combat/nagi_sheets.py STAGE OUT

STAGE is the KAGE_DEST of the export, OUT a folder for the result, both outside Assets. The sheets come out at half scale, cut tightly. Every clip with a strike keeps all its drawings,
the others are thinned as optimize_sheets.py does it: the Fortress Guard's way (docs/act3-sprite-moves/order_guard.md).
"""
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
import optimize_sheets as sheets


def main():
    stage, out = map(Path,sys.argv[1:3])
    usual = sheets.select
    sheets.select = lambda c: list(range(len(c['images']))) if c['strikes'] else usual(c)
    jobs = sheets.prepare(stage/'nagi_anims.json',out,True)
    with ProcessPoolExecutor(4) as pool:
        list(pool.map(sheets.convert,jobs))
    clips = json.loads((out/'nagi_anims.json').read_text())['clips']
    blocks = lambda n: sum(-(-w//n)*-(-h//n)*16 for w,h in (job[4] for job in jobs))/2**20
    print(len(clips),'clips',sum(len(c['images']) for c in clips),f'images, BC7 {blocks(4):.1f} MiB, ASTC 6x6 {blocks(6):.1f} MiB')


if __name__=='__main__':
    main()
