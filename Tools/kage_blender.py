"""Blender for everybody who draws in this checkout at once: at most two at a time (KAGE_BLENDERS), and none while memory is short. The rest wait their turn.

  py Tools/kage_blender.py --character KageYamaneko --draft yamaneko.rake yamaneko.cross

What follows goes to Tools/kage_combat/render.py as it stands; KAGE_OUT and the other variables too. Render few clips at a time (6 at most without --draft), so that others get a turn.
It prints the errors, the CHECK lines and how long it took. Exit code: Blender's, or 91 when there was no turn within 20 minutes.
"""
import ctypes, msvcrt, os, subprocess, sys, time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BLENDER = 'C:/Program Files/Blender Foundation/Blender 5.2/blender.exe'
SLOTS, NEED = int(os.environ.get('KAGE_BLENDERS',2)), 1800      # MB that must be free


def free():
    class Status(ctypes.Structure):
        _fields_ = [('size',ctypes.c_ulong),('load',ctypes.c_ulong)]+[(n,ctypes.c_ulonglong) for n in ('total','free','a','b','c','d','e')]
    s = Status(); s.size = ctypes.sizeof(s)
    ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(s))
    return s.free>>20


def slot():
    for i in range(SLOTS):
        f = open(ROOT/f'Logs/blender{i}.lock','a+')
        try:
            f.seek(0); msvcrt.locking(f.fileno(),msvcrt.LK_NBLCK,1)
            return f
        except OSError:
            f.close()


def main():
    (ROOT/'Logs').mkdir(exist_ok=True)
    began = time.time()
    while True:
        lock = slot() if free()>NEED else None
        if lock: break
        if time.time()-began>20*60:
            print('No turn within 20 minutes.'); return 91
        time.sleep(2)
    waited, began = time.time()-began, time.time()
    with lock:
        run = subprocess.run([BLENDER,'-b','--factory-startup','--python-exit-code','1','-P',str(ROOT/'Tools/kage_combat/render.py'),'--',*sys.argv[1:]],
                             cwd=ROOT,capture_output=True,text=True,encoding='utf-8',errors='replace')
    said = [l for l in (run.stdout+run.stderr).splitlines() if not any(w in l for w in ('Saved:','SHOT ','Fra:','| Time'))]
    print('\n'.join(said[-60:] if run.returncode else [l for l in said if 'CHECK' in l or 'rror' in l or 'arning' in l][-40:]))
    print(f'Blender {"FAILED" if run.returncode else "done"} in {time.time()-began:.0f} s, after waiting {waited:.0f} s')
    return run.returncode


if __name__=='__main__':
    sys.exit(main())
