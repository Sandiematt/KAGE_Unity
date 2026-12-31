"""One Unity at a time for everybody who works in this checkout: waits its turn, checks that the code compiles, then runs a batch job.

  py Tools/kage_unity.py LABEL -executeMethod Some.Class.Method [-more arguments]

The project path, -batchmode and the log (Logs/LABEL.log) are added. The method ends Unity itself, or give -quit. It waits up to 15 minutes for its turn. Exit codes: Unity's own;
90 the code does not compile (nothing was started: the errors say whose file it is); 91 no turn; 92 the job ran longer than KAGE_UNITY_MINUTES (8).
"""
import msvcrt, os, re, shutil, subprocess, sys, tempfile, time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LOCK = ROOT/'Logs/unity.lock'


def busy():
    """A Unity that has this project open and was not started here."""
    ask = "(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | ?{$_.CommandLine -notmatch 'AssetImportWorker'}).CommandLine"
    lines = subprocess.run(['powershell','-NoProfile','-Command',ask],capture_output=True,text=True).stdout.lower().replace('\\','/').splitlines()
    here = re.escape(ROOT.as_posix().lower())       # this folder only: a worktree of its own lies below the project's and does not stand in the way
    return any(re.search(rf'-projectpath\s+(?:"?{here}/?"?(?:\s|$)|\.(?:\s|$))',line) for line in lines)


def main():
    label, job = sys.argv[1], sys.argv[2:]
    LOCK.parent.mkdir(exist_ok=True)
    version = (ROOT/'ProjectSettings/ProjectVersion.txt').read_text().split('m_EditorVersion: ')[1].split()[0]
    unity = f'C:/Program Files/Unity/Hub/Editor/{version}/Editor/Unity.exe'
    deadline = time.time()+15*60
    with open(LOCK,'a+') as lock:
        while True:
            try:
                lock.seek(0); msvcrt.locking(lock.fileno(),msvcrt.LK_NBLCK,1)
                if not busy():
                    break
                lock.seek(0); msvcrt.locking(lock.fileno(),msvcrt.LK_UNLCK,1)
            except OSError:
                pass
            if time.time()>deadline:
                print('No turn within 15 minutes.'); return 91
            time.sleep(3)
        check = subprocess.run([sys.executable,str(ROOT/'Tools/kage_compile.py')],capture_output=True,text=True)
        if check.returncode:
            print(check.stdout); return 90
        with tempfile.TemporaryDirectory() as keep:      # Unity rewrites these in batch mode
            shutil.copytree(ROOT/'ProjectSettings',Path(keep)/'s')
            began = time.time()
            try:
                run = subprocess.run([unity,'-batchmode','-projectPath',str(ROOT),'-logFile',str(ROOT/f'Logs/{label}.log'),*job],timeout=60*float(os.environ.get('KAGE_UNITY_MINUTES',8)))
                code = run.returncode
            except subprocess.TimeoutExpired:
                code = 92
            for file in (Path(keep)/'s').iterdir():
                if file.is_file() and file.read_bytes()!=(ROOT/'ProjectSettings'/file.name).read_bytes():
                    shutil.copy2(file,ROOT/'ProjectSettings'/file.name)
        print(f'exit {code} after {time.time()-began:.0f} s, Logs/{label}.log')
        if code:
            text = (ROOT/f'Logs/{label}.log').read_text(encoding='utf-8',errors='replace').splitlines()
            print('\n'.join([l for l in text if 'error CS' in l or 'Exception' in l or 'FAILED' in l][:20] or text[-15:]))
        return code


if __name__=='__main__':
    sys.exit(main())
