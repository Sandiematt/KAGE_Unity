"""Draws the flipbooks of Akari's effects and tells the library where they come from.

py vfx/drawings/build.py fangs lily      (no names: all of them)

Each drawing is a file here with build(), which returns {texture: picture}. A picture is written twice:

  pages/                      in its real colours, for the game (Assets/Kage/Art/Akari/AttackFx/resources). Unity's Effekseer shows a texture as it is.
  ../textures/processed/      for the lab. Godot's Effekseer turns a texture from sRGB to linear and never back (measured: (232,199,126) came out as (206,146,53)), so this copy
                              is lifted by as much, and the lab shows the colours the game does.
"""
import importlib
import json
import sys
from multiprocessing import Pool
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
VFX = HERE.parent


def lifted(picture):
    a = np.asarray(picture, np.float32)/255; c = a[..., :3]
    a = np.concatenate([np.where(c <= .0031308, c*12.92, 1.055*np.maximum(c, 1e-6)**(1/2.4)-.055), a[..., 3:]], -1)
    return Image.fromarray(np.rint(a*255).astype(np.uint8), 'RGBA')


def draw(name):
    module, made = importlib.import_module(name), []
    for texture, picture in module.build().items():
        picture.save(HERE/'pages'/f'{texture}.png', optimize=True)
        lifted(picture).save(VFX/'textures/processed'/f'{texture}.png')
        made.append((texture, picture.size, ' '.join(module.__doc__.split())))
    return name, made


if __name__ == '__main__':
    names = sys.argv[1:] or sorted(p.stem for p in HERE.glob('*.py') if p.stem != 'build' and 'def build' in p.read_text(encoding='utf-8'))
    with Pool(min(4, len(names)), maxtasksperchild=1) as pool: done = pool.map(draw, names, chunksize=1)       # a process each: a drawing may set the inks of its phase
    # The library wants to know what every texture is. These have no prompt: they are drawn by the file named here.
    book = VFX/'texture_prompts.json'; data = json.loads(book.read_text(encoding='utf-8')); had = json.dumps(data)
    for name, made in done:
        for texture, size, what in made:
            entry = dict(id=texture, size='x'.join(map(str, size)), prompt=what, source=f'drawn by vfx/drawings/{name}.py, no image model', post='lifted for the lab: see vfx/drawings/build.py')
            data['prompts'] = [p for p in data['prompts'] if p['id'] != texture]+[entry]
            print(texture, size)
    if json.dumps(data) != had: book.write_text(json.dumps(data, indent=2, ensure_ascii=False)+'\n', encoding='utf-8')
