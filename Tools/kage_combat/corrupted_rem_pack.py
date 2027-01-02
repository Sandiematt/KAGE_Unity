"""Corrupted Rem's sheets, from the render folders of everybody who draws him to the set in the project. Python with Pillow and NumPy; needs no Blender.

  py Tools/kage_combat/corrupted_rem_pack.py [--into FOLDER] RENDERS [RENDERS ...] [-- Clip ...]

RENDERS are folders that render.py wrote at full size (KAGE_OUT): rem_work/states, rem_work/arts/full and the one of his idles. Each clip named (all that are found, without names) is taken
from the last folder that has it, checked and packed by pack.py, brought to half scale and thinned, and put beside the clips that are in the set already: those keep their sheets and
entries. It may be run by two people at once.
--stand-ins gives the clips the game cannot do without (contract.REQUIRED) his Idle as long as nobody has drawn them.
--into packs into another folder than the project's Assets/Kage/Art/Sprites/Roster/CorruptedRem. Drafts are smaller than full size and are only packed into another folder.
Then build the set in Unity:

  py Tools/kage_unity.py rem-set -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets CorruptedRem

The drawings are chosen as optimize_sheets.py does it: 30 a second between the blows and 34 in them, every drawing of a strike kept, and laid into each other's gaps (shizune_sheets.py).
No sheet has a side over 4096.
"""
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent
sys.path.insert(0,str(here))
import characters
import contract
import layers
import optimize_sheets as sheets
import shizune_sheets
from characters import corrupted_rem

ROSTER = here.parents[1]/'Assets/Kage/Art/Sprites/Roster/CorruptedRem'
NAME = 'corrupted_rem_anims.json'
SIDE = 384                      # a cell of the finished sheets, px
CLAW = .95                      # metres: the claw of light is the game's and in no drawing. His hand points the way, and the live claw covers up to this much from it to the hit point


def claws(line):
    """A warning that the hand ends short of a blow of the claw, by no more than the claw is long."""
    found = re.match(r'CHECK .*, Claw: the hit point lies ([\d.]+) m beyond the drawing',line)
    return found and float(found[1])<=CLAW


def one(job):
    """pack.py on one clip, in a folder of its own: its report, and its entry and sheet at half scale."""
    key, folder, work = job
    stage, out = work/key/'full', work/key/'half'
    env = {**os.environ,'KAGE_OUT':str(folder),'KAGE_DEST':str(stage),'PYTHONIOENCODING':'utf-8'}
    stage.mkdir(parents=True)
    (stage/NAME).write_text(json.dumps(dict(clips=[dict(id=k,loop=True,drawings=[0],travel=[0],strikes=[0]) for k in ('Idle','Walk','Run')]+
                                                  [dict(id=k,loop=False,drawings=[0],travel=[0]) for k in ('Block','HitRecoil','Death')])))
    code = f"import runpy,sys;sys.path.insert(0,{str(here)!r});import contract;own=contract.problems;contract.problems=lambda who: [p for p in own(who) if not p.endswith(' is missing')];contract.manifest_problems=lambda library: [];sys.argv=['pack.py','--character','CorruptedRem','--export','--merge','--exposures','--name',{'proof-'+key!r},{key!r}];runpy.run_path({str(here/'pack.py')!r},run_name='__main__')"
    done = subprocess.run([sys.executable,'-c',code],env=env,capture_output=True,text=True,encoding='utf-8')
    if done.returncode:
        return key, done.stdout+done.stderr[-1500:], None
    library = json.loads((stage/NAME).read_text())
    library['clips'] = [c for c in library['clips'] if c['id']==key]
    (stage/NAME).write_text(json.dumps(library))
    jobs = sheets.prepare(stage/NAME,out,True)
    for j in jobs:
        sheets.convert(j)
    return key, done.stdout, (json.loads((out/NAME).read_text())['clips'][0],out/(key+'.png'),jobs[0][4],library)


def main():
    args, names = sys.argv[1:], []
    if '--' in args:
        args, names = args[:args.index('--')], args[args.index('--')+1:]
    into = Path(args.pop(args.index('--into')+1)) if '--into' in args else ROSTER
    folders = [Path(a) for a in args if not a.startswith('--')]
    found = {}
    for folder in folders:
        for key in corrupted_rem.CLIPS:
            if (folder/f'{key}.json').exists() and (folder/f'{key}_00.png').exists():
                found[key] = folder
    lost = [n for n in names if n not in found]
    assert not lost, f'not rendered: {lost}'
    found = {k:v for k,v in found.items() if k in names} if names else found
    sheets.pack = shizune_sheets.tight
    into.mkdir(parents=True,exist_ok=True)
    bad = 0
    with tempfile.TemporaryDirectory(dir=folders[0]) as work, ThreadPoolExecutor(4) as pool:
        done = list(pool.map(one,[(k,f,Path(work)) for k,f in found.items()]))
        if not any(d[2] for d in done):
            raise SystemExit('\n'.join(d[1] for d in done) or 'nothing to pack')
        with layers.locked(into):       # somebody else may be packing his half
            path = into/NAME
            library = json.loads(path.read_text()) if path.exists() else {k:v for k,v in next(d[2][3] for d in done if d[2]).items() if k!='clips'}|{'clips':[]}
            kept = {c['id']:c for c in library['clips']}
            strange = [k for k in kept if k not in corrupted_rem.CLIPS and k not in contract.REQUIRED]
            if strange:
                # Somebody else's, or of a table that was left out (KAGE_TABLES): never thrown away here.
                print('In the set and in no table, kept as they are:',*strange)
            for key,report,result in done:
                # pack.py looks for the white of an eye. Rem has two slits and no white round them, so that check says nothing about him.
                lines = [l for l in report.splitlines() if l.startswith(('CHECK','reach ')) and 'eye is covered' not in l and not claws(l) or not result]
                if lines:
                    print('\n'.join(lines))
                bad += not result
                if result:
                    clip, sheet, size, _ = result
                    if into==ROSTER and clip['cellWidth']<SIDE:
                        print(f"{key}: a cell of {clip['cellWidth']} px is a draft's, left out")
                        bad += 1
                        continue
                    sheet.replace(into/clip['fileName'])
                    kept[key] = clip
                    print(f"{key}: {len(clip['images'])} drawings, {size[0]} x {size[1]}, {-(-size[0]//6)*-(-size[1]//6)*16/2**20:.2f} MiB in ASTC 6x6")
            for key,clip in kept.items():
                if key in corrupted_rem.CLIPS:
                    clip['moves'] = list(corrupted_rem.CLIPS[key].get('moves',()))
            if '--stand-ins' in sys.argv:
                for key in contract.REQUIRED:
                    if key not in kept:
                        kept[key] = {**kept['Idle'],'id':key,'fileName':key+'.png','loop':key in contract.LOOPS}
                        shutil.copyfile(into/'Idle.png',into/(key+'.png'))
                        print(f'{key}: shows Idle until it is drawn')
            order = {k:i for i,k in enumerate([*corrupted_rem.CLIPS,*(k for k in contract.REQUIRED if k not in corrupted_rem.CLIPS)])}
            library['clips'] = sorted(kept.values(),key=lambda c: order.get(c['id'],len(order)))
            layers.replace(path,json.dumps(library,separators=(',',':')).encode())
    broken = contract.problems({**characters.load('CorruptedRem'),'clips':{**{c['id']:dict(loop=c['loop'],frames=[0]) for c in library['clips']},**corrupted_rem.CLIPS}})+contract.manifest_problems(library)
    if broken:
        print('BROKEN, Unity will not build it:',*broken,sep='\n  ')
    lacks = contract.incomplete(ids:=[c['id'] for c in library['clips']],True)+[k for k in corrupted_rem.CLIPS if k not in ids]
    if lacks:
        print('Not in the set yet:',*lacks)
    from PIL import Image
    Image.MAX_IMAGE_PIXELS = None
    sizes = [Image.open(into/c['fileName']).size for c in library['clips']]
    print(f"{len(sizes)} clips in the set, {sum(-(-w//6)*-(-h//6)*16 for w,h in sizes)/2**20:.1f} MiB in ASTC 6x6, longest side {max(max(s) for s in sizes)}")
    long = [c['id'] for c,s in zip(library['clips'],sizes) if max(s)>4096]
    if long:
        print('Longer than 4096:',*long)
    sys.exit(1 if bad or broken or long else 0)


if __name__=='__main__':
    main()
