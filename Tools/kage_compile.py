"""Compiles the project's C# with Unity's own compiler, without opening Unity. Safe to run while others work, and while a Unity is open.

  py Tools/kage_compile.py            rules, game, editor code and tests: half a minute, a second or two for what has not changed
  py Tools/kage_compile.py runtime    only the game and what it needs

It takes the options Unity used last (Library/Bee) and the sources that are on the disk now, and keeps what it built in the system's temporary folder, by what went
into it. It prints errors, and warnings in the files git shows as changed. A new asmdef or package needs one start of Unity first.
"""
import hashlib, re, shutil, subprocess, sys, tempfile, time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DATA = Path('C:/Program Files/Unity/Hub/Editor')/re.search(r'm_EditorVersion: (\S+)',(ROOT/'ProjectSettings/ProjectVersion.txt').read_text())[1]/'Editor/Data'
KEPT = Path(tempfile.gettempdir())/'kage_compile'
ORDER = [['Kage.Rules'],['Kage.Runtime'],['Assembly-CSharp','Kage.Editor'],['Assembly-CSharp-Editor','Kage.Tests.EditMode','Kage.Tests.PlayMode']]


def responses():
    """The newest response file of each assembly, as the Editor compiles it."""
    found = {}
    for file in sorted(ROOT.glob('Library/Bee/artifacts/*E.dag/*.rsp'),key=lambda p: p.stat().st_mtime):
        if '.dll.' not in file.name:
            found[file.name[:-4]] = file
    return found


def sources(name, listed):
    """What is on the disk now: the asmdef's folder without the folders of other asmdefs. The two predefined assemblies keep their list."""
    home = next((p.parent for p in ROOT.glob('Assets/**/*.asmdef') if p.stem==name),None)
    if home is None:
        folders = {(ROOT/s).parent for s in listed}
        return sorted({f for d in folders if d.exists() for f in d.glob('*.cs')})
    others = [p.parent for p in home.rglob('*.asmdef') if p.parent!=home]
    return sorted(f for f in home.rglob('*.cs') if not any(o in f.parents for o in others))


def build(name, rsp, out):
    lines, listed, kept = rsp.read_text(encoding='utf-8-sig').splitlines(), [], []
    for line in lines:
        if re.fullmatch(r'"[^"]+\.cs"',line):
            listed.append(line.strip('"'))
        elif not re.match(r'[-/](out|refout|doc):',line):
            own = re.match(r'[-/](?:r|reference):"?.*?/([^/"]+?)(?:\.ref)?\.dll"?$',line)
            mine = own and out/f'{own[1]}.dll'
            kept.append(f'-r:"{mine.as_posix()}"' if mine and mine.exists() else line)
    kept.append(f'-out:"{(out/name).as_posix()}.dll"')
    kept += [f'"{f.relative_to(ROOT).as_posix()}"' for f in sources(name,listed)]
    # The same options, sources and assemblies of ours make the same assembly.
    mark = hashlib.sha256('\n'.join(l.replace(out.as_posix(),'') for l in kept).encode())
    for file in sources(name,listed)+[out/f'{m}.dll' for group in ORDER for m in group if m!=name and (out/f'{m}.dll').exists() and f'/{m}.dll"' in '\n'.join(kept)]:
        mark.update(file.read_bytes())
    built, said = KEPT/f'{mark.hexdigest()}.dll', KEPT/f'{mark.hexdigest()}.txt'
    if built.exists() and said.exists():
        shutil.copyfile(built,out/f'{name}.dll')
        return name, 0, said.read_text(encoding='utf-8')
    file = out/f'{name}.rsp'
    file.write_text('\n'.join(kept),encoding='utf-8')
    compiler = next((DATA/'DotNetSdk').glob('sdk/*/Roslyn/bincore/csc.dll'))
    run = subprocess.run([DATA/'DotNetSdk/dotnet.exe',compiler,'/noconfig',f'@{file}'],cwd=ROOT,capture_output=True,text=True,encoding='utf-8',errors='replace')
    if not run.returncode:
        part = built.with_suffix(f'.{time.time_ns()}')      # others may be building the same
        shutil.copyfile(out/f'{name}.dll',part)
        part.replace(built)
        said.write_text(run.stdout+run.stderr,encoding='utf-8')
    return name, run.returncode, run.stdout+run.stderr


def main():
    rsps, wanted, failed = responses(), ORDER[:2] if 'runtime' in sys.argv[1:] else ORDER, False
    status = subprocess.run(['git','status','--porcelain'],cwd=ROOT,capture_output=True,text=True).stdout
    changed = {line[3:].strip('"') for line in status.splitlines()}
    KEPT.mkdir(exist_ok=True)
    for old in KEPT.iterdir():
        if time.time()-old.stat().st_mtime>86400:
            old.unlink(missing_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        for group in wanted:
            with ThreadPoolExecutor(3) as pool:
                for name,code,text in pool.map(lambda n: build(n,rsps[n],Path(tmp)),[n for n in group if n in rsps]):
                    lines = list(dict.fromkeys(text.splitlines()))
                    errors = [l for l in lines if ': error ' in l or l.startswith('error ')]
                    ours = [l for l in lines if ': warning CS' in l and any(l.replace('\\','/').startswith(c) for c in changed)]
                    print(f'{name}: '+(f'{len(errors)} errors' if code else 'ok'))
                    print('\n'.join((errors or ([text[-1500:]] if code else []))[:40]+ours[:20]).strip() or '',end='\n' if errors or ours or code else '')
                    failed |= bool(code)
            if failed:
                break
    return failed


if __name__=='__main__':
    sys.exit(main())
