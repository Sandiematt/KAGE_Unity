"""His real drawings, for the proofs: the pose file of a set (CONTRACT.md, section 3), where each picture lies on its sheet, and the cells of a proof.

Only numpy here.
"""
import json
import re
import struct
import sys
from pathlib import Path
import numpy as np
from gearkit import BONES, CELL_MM, FOLDERS, ROOT

PX = 768/CELL_MM            # pixels of his sheets to the millimetre
SPRITES = ROOT/'Assets/Kage/Art/Sprites'
RENDERS = Path('D:/kage_renders')
SOURCES = (SPRITES,)        # where the sets lie: relayered in the worktree. The pilot's joints were older ones, 30 degrees off at the shins
POSES = 'Idle:0,Run:6,Run:32,Roll,Block,Parry,LightCut1:strike,HighKick:strike,AirDiveSlash:strike,HitRecoil,Jump,Death:last'
SPAN = 116, 104             # mm of a cell of the proof, across and up
# The four samples of a pixel, right and down from its middle: where a graphics card has them.
SAMPLES = (-.125,-.375), (.375,-.125), (-.375,.125), (.125,.375)
WHOLE = -384, -653, 384, 115 # the window of his whole 768 px cell
CLOSE = 46                  # mm of a close cell
# The clips in which he is off the ground: his gear isn't stopped by a deck in them.
AIR = re.compile(r'(^|\.)(Air|air)[A-Z]|^(Jump|Launched|DropKick)$|\.(dive|shadowFall)$')


def read_poses(path):
    """{clip: (places (images, 18, 3) in mm, turns (images, 18, 4) as x y z w)}"""
    data = Path(path).read_bytes()
    assert data[:4]==b'KPOS', f'{path} is no pose file'
    version, bones, clips = struct.unpack_from('<3i',data,4)
    assert version==1 and bones==18, (path,version,bones)
    at, found = 16, {}
    for _ in range(clips):
        n = data[at]
        name = data[at+1:at+1+n].decode('ascii')
        images, = struct.unpack_from('<i',data,at+1+n)
        at += 5+n
        rows = np.frombuffer(data,'<i2',images*18*7,at).reshape(images,18,7).astype(float)
        at += images*18*14
        turns = rows[:,:,3:]/32767
        found[name] = rows[:,:,:3]/100, turns/np.linalg.norm(turns,axis=2,keepdims=True)
    assert at==len(data), f'{path}: {len(data)-at} bytes too many'
    return found


def write_poses(path, poses):
    out = [b'KPOS',struct.pack('<3i',1,18,len(poses))]
    for name,(places,turns) in poses.items():
        rows = np.concatenate([np.round(np.asarray(places)*100),np.round(np.asarray(turns)*32767)],2)
        out += [bytes([len(name)]),name.encode('ascii'),struct.pack('<i',len(rows)),np.clip(rows,-32768,32767).astype('<i2').tobytes()]
    Path(path).write_bytes(b''.join(out))


class Set:
    """One folder of his sheets with their poses, or None in found() when a clip has none there."""
    def __init__(self, folder):
        self.folder = folder
        self.clips, self.poses, self.lender = {}, {}, None
        manifest = next(iter(folder.glob('*_anims.json')),None)
        pose = next(iter(folder.glob('*_pose.bytes')),None)
        if manifest:
            library = json.loads(manifest.read_text(encoding='utf8'))
            self.clips = {c['id']:c for c in library['clips']}
            self.lender = library.get('lender')
        if manifest and pose:
            self.poses = read_poses(pose)

    def has(self, clip):
        return clip in self.clips and clip in self.poses and (self.folder/'Depth'/f'{clip}.png').exists()


SETS = {}


def find(name, clip):
    """The set folder a clip can be proved from: his own set, or the set that lends him the clip. None while it has no joints or depth yet."""
    lenders = []
    for source in SOURCES:
        folder = source/name
        if not folder.is_dir():
            continue
        if folder not in SETS:
            SETS[folder] = Set(folder)
        found = SETS[folder]
        if found.has(clip):
            return found
        if found.clips:
            lenders.append(None if clip in found.clips else found.lender)       # a drawing of its own is never shown as the lender's
    lender = next(iter(lenders),None)
    return find(lender,clip) if lender and lender!=name else None


class Cell:
    """One drawing in the proof. window is (left, top, right, bottom) in pixels from the foot pivot, to the right and down."""
    def __init__(self, home, clip, n, label, behind=0):
        self.home, self.clip, self.n, self.label = home, clip, n, label
        self.image = home.clips[clip]['images'][n]
        self.deck = None if AIR.search(clip) else 0.
        self.places, self.turns = (a[n] for a in home.poses[clip])
        w, h = (round(v*PX) for v in SPAN)
        # His trunk near the middle, and every joint inside.
        across, up = -self.places[:,1], self.places[:,2]
        middle = min(max(across[[0,3,5]].mean()*.8,across.max()+9-SPAN[0]/2),across.min()-9+SPAN[0]/2)
        middle = round((middle if across.max()-across.min()<SPAN[0]-18 else (across.max()+across.min())/2)*PX)
        middle -= round(behind*PX)
        lowest = max(-6,up[5]+29-SPAN[1],up.max()+8-SPAN[1])
        self.window = middle-w//2, round(-lowest*PX)-h, middle-w//2+w, round(-lowest*PX)

    def blade(self):
        """The hilt and the tip of his blade, (y, z) in mm, or None."""
        spots = [self.image.get(k) for k in ('Blade_Hilt','Blade_Tip')]
        return [((.5-u)*CELL_MM,(v-.15)*CELL_MM) for u,v in spots] if all(spots) else None

    def close(self):
        """The window on his chest and head."""
        at = self.places[3]*.55+self.places[5]*.45
        s = round(CLOSE*PX)
        x, y = round(-at[1]*PX)-s//2, round(-at[2]*PX)-s//2
        return x, y, x+s, y+s


class Options:
    """The arguments of a gear job."""
    def __init__(self, argv):
        self.id, self.poses, self.head, self.set = None, POSES, 'spike', 'KageCombat'
        self.flags = set()
        rest = list(argv)
        while rest:
            a = rest.pop(0)
            if a in ('--poses','--head','--set'):
                assert rest, f'{a} needs a value'
                setattr(self,a[2:],rest.pop(0))
            elif a.startswith('--'):
                name, _, value = a[2:].partition('=')
                if name in ('poses','head','set') and value:
                    setattr(self,name,value)
                    continue
                known = ('close','silhouette','bare','blow','cells','save','file')
                assert name in known, f'{a} is no argument. There are --poses --head --set '+' '.join('--'+k for k in known)
                self.flags.add(name)
            else:
                assert self.id is None, f'One gear at a time: {self.id} or {a}?'
                self.id = a
        assert self.id, 'Which gear? gear <gear id> [args]'

    def __contains__(self, flag):
        return flag in self.flags

    def cells(self):
        """The cells of the proof, in reading order. A clip without a pose yet is left out, and named."""
        found, lacks = [], []
        for spec in self.poses.split(','):
            clip, _, which = spec.strip().partition(':')
            home = find(self.set,clip)
            if not home:
                lacks.append(clip)
                continue
            entry = home.clips[clip]
            count = len(entry['images'])
            n = count//2
            if which=='last':
                n = entry['drawings'][-1]
            elif which=='strike':
                k = (entry.get('strikes') or [entry['frameCount']//2])[0]
                n = entry['drawings'][entry['starts'][k] if 'starts' in entry else -(-k*len(entry['drawings'])//entry['frameCount'])]
            elif which:
                n = int(which)
                assert 0<=n<count, f'{clip} has pictures 0 to {count-1}, not {n}'
            found.append(Cell(home,clip,n,f'{clip}:{n}'+(' strike' if which=='strike' else ''),12 if 'blow' in self else 0))     # room for cloth
        if lacks:
            print('NO POSES of',self.set,'yet for',*dict.fromkeys(lacks))
        assert found, f'No drawing of {self.set} has its joints yet'
        return found

    def head_file(self):
        path = FOLDERS['head']/f'{self.head}.bytes'
        return path if self.head not in ('none','bald') and path.exists() else None


def options():
    """From the command line, of Python or of Blender."""
    argv = sys.argv
    return Options(argv[argv.index('--')+1:] if '--' in argv else argv[1:])
