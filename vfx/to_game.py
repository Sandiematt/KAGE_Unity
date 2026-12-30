"""Copies Akari's built effects into the game, each with the pictures and models it names.

  py vfx/to_game.py HeelArc PaperSlit        those two (no names: every VFX_Akari_ effect that is built)
  py vfx/to_game.py --unused                 what lies in the game's folder and no effect there names: a list, nothing is deleted

A picture that vfx/drawings made is taken from drawings/pages: the copy in textures/processed is lifted for the lab (see drawings/build.py). Afterwards Unity has to import them and fill the slots:
  py Tools/kage_unity.py akari-fx -executeMethod KageEditor.AkariEffectBuilder.Build -quit
"""
import re, shutil, sys
from pathlib import Path

VFX = Path(__file__).resolve().parent
BUILT, PAGES, GAME = VFX/'godot/effects', VFX/'drawings/pages', VFX.parent/'Assets/Kage/Art/Akari/AttackFx'
KEPT = {'T_NoiseTile02.png'}        # the ink of her modelled pieces (KageEditor.AkariMeshBuilder)


def named(effect):
    """The files in resources/ an effect asks for."""
    b = effect.read_bytes()
    text = b.decode('utf-16-le','ignore')+b[1:].decode('utf-16-le','ignore')+b.decode('latin-1')
    return {m for m in re.findall(r'resources/([\w.\-]+\.(?:png|efkmodel))',text)}


def same(a, b): return b.exists() and a.read_bytes()==b.read_bytes()


def main(args):
    if args==['--unused']:
        used = set().union(*[named(e) for e in GAME.glob('*.efkefc')])|KEPT
        print('\n'.join(sorted(p.name for p in (GAME/'resources').iterdir() if p.suffix in ('.png','.efkmodel') and p.name not in used)) or 'nothing'); return
    names = [n if n.startswith('VFX_') else f'VFX_Akari_{n}' for n in args] or sorted(p.stem for p in BUILT.glob('VFX_Akari_*.efkefc'))
    (GAME/'resources').mkdir(parents=True,exist_ok=True)
    for n in names:
        effect, changed = BUILT/f'{n}.efkefc', []
        for r in sorted(named(effect)):
            source = PAGES/r if (PAGES/r).exists() else BUILT/'resources'/r
            if not same(source,GAME/'resources'/r): shutil.copyfile(source,GAME/'resources'/r); changed.append(r)
        if not same(effect,GAME/effect.name): shutil.copyfile(effect,GAME/effect.name); changed.insert(0,'effect')
        print(n,'copied: '+', '.join(changed) if changed else 'as it was')


if __name__=='__main__': main(sys.argv[1:])
