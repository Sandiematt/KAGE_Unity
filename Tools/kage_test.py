"""EditMode or PlayMode tests for one worktree, safe to use from several agents at once on this 16 GB PC.

  python Tools/kage_test.py <worktree> <filter-regex or ALL> [label] [EditMode or PlayMode]

Waits for a free Unity slot: one test run at a time, or two when 4 GB of memory is free. Puts back the ProjectSettings
files Unity rewrites. Prints compile errors and failed tests, and writes Logs/<label>.xml and .log in the worktree.
The filter ignores case and also matches the namespace, so give fixture names, such as "Kuroe|Garan".
"""
import os, re, shutil, subprocess, sys, tempfile, time, xml.etree.ElementTree as T
from pathlib import Path
tree, pattern = Path(sys.argv[1]).resolve(), sys.argv[2]
label = sys.argv[3] if len(sys.argv) > 3 else 'run'
mode = sys.argv[4] if len(sys.argv) > 4 else 'EditMode'
logs = tree/'Logs'; logs.mkdir(exist_ok=True)
xml, log = logs/f'{label}.xml', logs/f'{label}.log'
xml.unlink(missing_ok=True)

def running():
    out = subprocess.run(['powershell','-NoProfile','-Command',
        "(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | ?{$_.CommandLine -match 'runTests'  -and $_.CommandLine -notmatch 'AssetImportWorker'}).CommandLine"],
        capture_output=True, text=True).stdout
    return [l for l in out.splitlines() if l.strip()]
def free_mb():
    return int(subprocess.run(['powershell','-NoProfile','-Command','[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1024)'],capture_output=True,text=True).stdout.strip() or 0)
start = time.time()
while True:
    live = running()
    # The path must end there: an agent's worktree lies inside the main tree.
    mine = [l for l in live if re.search(re.escape(str(tree).lower())+r'(?![\\\w])', l.lower().replace('/','\\'))]
    # A second Unity only starts when 4 GB is free: this PC has 16 GB.
    if not mine and (not live or (len(live) < 2 and free_mb() > 4000)): break
    if time.time()-start > 540: sys.exit('No free Unity slot after 9 minutes. Try again.')
    time.sleep(5)
keep = Path(tempfile.mkdtemp())/'ps'; shutil.copytree(tree/'ProjectSettings', keep)
args = [os.path.expanduser('~/AppData/Local/Unity/bin/unity.exe'),'test',str(tree),'--mode',mode,'-o',str(xml)]
if pattern != 'ALL': args += ['--filter', pattern]
t = time.time()
with open(log,'w',encoding='utf8',errors='replace') as f: code = subprocess.run(args, stdout=f, stderr=subprocess.STDOUT).returncode
for p in keep.rglob('*'):
    if p.is_file():
        q = tree/'ProjectSettings'/p.relative_to(keep)
        if not q.exists() or q.read_bytes()!=p.read_bytes(): shutil.copy2(p,q)
print(f'exit {code}, {time.time()-t:.0f}s')
if not xml.exists():
    text = log.read_text(encoding='utf8',errors='replace')
    errs = sorted(set(re.findall(r'^.*error CS\d+.*$', text, re.M)))
    print('\n'.join(errs[:40]) or text[-3000:]); sys.exit(1)
r = T.parse(xml).getroot(); print({k:r.get(k) for k in ('total','passed','failed','skipped')})
for c in r.iter('test-case'):
    if c.get('result')=='Failed':
        print('FAIL', c.get('fullname')[:200]); print('    ', (c.findtext('failure/message') or '').strip().replace('\n',' ')[:400])
