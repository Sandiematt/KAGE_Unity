"""List the takes behind each playable clip. Return 1 for a missing or ambiguous FBX."""
import os
import sys
from pathlib import Path
from characters.akari import CLIPS, POSES

LIBRARY = Path('D:/GAME DEV/Combat Library')
OLD = Path("D:/SETUP's/kage_2")
SOURCE = Path(os.environ.get('KAGE_TAKES') or (OLD if OLD.exists() else LIBRARY))


def sources(clip):
    source = clip['source']
    return [source] if isinstance(source,str) else list(dict.fromkeys(take for _,take,_ in source))


def main():
    # The two jump takes have the same letters, with different case, in different folders.
    akari = {}
    for path in (LIBRARY/'Akari').rglob('*.fbx'):
        akari.setdefault(path.stem,[]).append(path)
    loose = {}
    missing = []
    used = set()
    for name,clip in CLIPS.items():
        if name in POSES:
            continue
        takes = sources(clip)
        print(name,'<-',', '.join(takes))
        for take in takes:
            used.add(take)
            if take.startswith('akari:'):
                matches = akari.get(take.split(':',1)[1],[])
            else:
                path = SOURCE/(take+'.fbx')
                if path.is_file():
                    continue
                # The Combat Library moved some singles. The renderer accepts identical copies of a take.
                if not loose:
                    for path in SOURCE.rglob('*.fbx'):
                        loose.setdefault(path.stem.lower(),{})[path.stat().st_size] = path
                matches = loose.get(Path(take).name.lower(),{})
            if len(matches)!=1:
                missing.append(f'{name}: {take} has {len(matches)} matching files')
    print(len(used),'takes')
    for message in missing:
        print(message,file=sys.stderr)
    return int(bool(missing))


if __name__=='__main__':
    sys.exit(main())
