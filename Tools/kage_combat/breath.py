"""The breath of a standing fighter as the game draws it: the sums of Resources/Kage/Breath.hlsl and IdleBreath.cs, on his own sheets.

  python breath.py OUT                 for every set of Kage's and young Kage's: how far feet, hips, chest, head and scarf go in one 60th of a
                                       second and over ten seconds, and OUT/<set>.png: empty, half full, full, and what moved
  python breath.py OUT KageTsubame     that one alone

It knows the bare drawing. In his gear the finished picture is bent the same way. Needs Pillow, numpy and opencv-python. Change both when you
change the breath.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from idle_flow import CELL, drawings

ART = Path(__file__).resolve().parents[2] / "Assets/Kage/Art/Sprites"
KAGE = ("KageCombat", "KageKagetsu", "KageShizuka", "KageBare", "KageIwakudaki", "KageMizuchi", "KageNichirin", "KageOnikiri", "KageTachi",
        "KageTsubame", "KageYamigama", "KageYari")
UNIT = 75       # pixels of a unit of a sheet
CALM, SPENT, SETTLES = 3.6, 2.3, .7
IN, OUT = .42, .5
LIFT, HEAD, SWELL, SWAY, SCARF, RIPPLE = .025, .028, .012, .011, .046, .019


def noise(seed, u):
    """Wind.Noise"""
    def mix(i):
        h = ((seed*0x9E3779B1) ^ ((i & 0xffffffff)*0x85EBCA77)) & 0xffffffff
        h ^= h >> 15
        h = h*0x2C1B3C6D & 0xffffffff
        h ^= h >> 12
        h = h*0x297A2D39 & 0xffffffff
        return ((h ^ h >> 15) & 0xffffff) / 0x1000000
    i = math.floor(u)
    f = u-i
    f = f*f*f*(f*(f*6-15)+10)
    return mix(i)+(mix(i+1)-mix(i))*f


def rise(a, b, v):
    t = np.clip((v-a)/(b-a), 0, 1)
    return t*t*(3-2*t)


def full(phase):
    phase %= 1
    if phase < IN:
        return .5-.5*math.cos(math.pi*phase/IN)
    return .5+.5*math.cos(math.pi*(phase-IN)/OUT) if phase < IN+OUT else 0.


class Breath:
    """IdleBreath.cs"""
    def __init__(self, clip, much=1., scarf=True, image=0):
        self.much, self.scarf = much, scarf
        self.phase = self.on = self.spent = self.clock = self.a = self.b = 0.
        im = clip["images"][image]
        def units(uv):
            return (np.array(uv[:2])-clip["pivotNormalized"])*CELL/UNIT
        hips = units(im["pivot"])
        self.chest = units(im["chest"]) if im.get("chest") else hips+(.02, .6)
        self.hips, self.feet = hips[1]-self.chest[1], -self.chest[1]
        self.blades = [np.concatenate([units(im[k+"_Hilt"])-self.chest, units(im[k+"_Tip"])-self.chest]) for k in ("Blade", "Off") if im.get(k+"_Hilt")]
        self.origin = np.array(clip["pivotNormalized"])*CELL+self.chest*UNIT      # of the chest, in pixels from the bottom left

    def step(self, dt, stands=True):
        if self.on <= 0 and not stands:
            return
        if self.on <= 0:
            self.phase = 0.
        self.on = min(1, self.on+dt/SETTLES) if stands else max(0, self.on-dt/.1)
        self.clock += dt
        self.phase = (self.phase+dt/((CALM+(SPENT-CALM)*self.spent)*(.92+.16*noise(431, self.clock*.19)))) % 1
        self.a += dt*(2.1+1.5*noise(433, self.clock*.31))
        self.b += dt*(3.2+2.3*noise(439, self.clock*.37))
        deep = self.much*(1+.2*self.spent)*(.94+.12*noise(443, self.clock*.23))
        chest = full(self.phase)*deep
        self.by = LIFT*chest, HEAD*full(self.phase-.05)*deep, SWELL*chest, SWAY*self.much*(2*noise(449, self.clock*.27)-1)
        self.gust = .75+.5*noise(457, self.clock*.29) if self.scarf else 0

    def __call__(self, x, y):
        """Pixels (x, y up) that what is seen at x, y (pixels from the bottom left) was carried by."""
        px, py = (x-self.origin[0])/UNIT, (y-self.origin[1])/UNIT
        dy = rise(self.hips, .1, py)*(self.by[0]+(self.by[1]-self.by[0])*rise(.12, .42, py))
        dx = self.by[2]*rise(self.hips, -.05, py)*(1-rise(.02, .4, py))*px/(abs(px)+.3)+self.by[3]*rise(self.feet+.3, .4, py)
        back, far = -px, 99.
        for b in self.blades:
            ab = b[2:]-b[:2]
            t = np.clip(((px-b[0])*ab[0]+(py-b[1])*ab[1])/max(ab@ab, 1e-6), 0, 1)
            far = np.minimum(far, np.hypot(px-b[0]-ab[0]*t, py-b[1]-ab[1]*t))
        loose = rise(.3, 1.7, back)*rise(-1, -.55, py)*(1-rise(.4, .75, py))*rise(.2, .55, far)
        wave, ripple = SCARF*self.gust, RIPPLE*self.gust
        dx = dx+loose*.25*ripple*np.sin(back*3.1-self.b)
        dy = dy+loose*(wave*np.sin(back*3.7-self.a+py*1.6)+ripple*np.sin(back*6.1-self.b-py*2.3))
        on = rise(0, 1, self.on)*UNIT
        return dx*on, dy*on


def bend(page, breath, size=CELL):
    import cv2
    k = size/CELL
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    x, y = (x+.5)/k, (y+.5)/k
    dx, dy = breath(x, CELL-y)
    return cv2.remap(page, (x-dx-.5).astype(np.float32), (y+dy-.5).astype(np.float32), cv2.INTER_LINEAR)


def over(page):
    return (np.clip(page[..., :3]+(1-page[..., 3:])*(.82, .8, .76), 0, 1)*255).astype("uint8")


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    print("pixels of the sheet: over ten seconds (up/down), and the most in one 60th of a second")
    for name in sys.argv[2:] or (*KAGE, "YoungKage"):
        folder = ART/name if name in KAGE else ART/"Roster"/name
        clip = next(c for c in json.loads(next(folder.glob("*_anims.json")).read_bytes())["clips"] if c["id"] == "Idle")
        page = next(drawings(folder, clip))
        breath = Breath(clip, *((1., True) if name in KAGE else (.8, False)))
        ox, oy = breath.origin
        spots = {"feet": (ox, CELL*.15), "hips": (ox, oy+breath.hips*UNIT), "chest": (ox, oy), "head": (ox, oy+40)}
        if breath.scarf:
            spots["scarf"] = ox-125, oy-15
        track = {k: [] for k in spots}
        shots = {}
        for i in range(600):
            breath.step(1/60)
            for k, (x, y) in spots.items():
                track[k].append(np.array(breath(x, y), float))
            if i in (90, 135, 180):
                shots[i] = bend(page, breath)
        line = []
        for k, t in track.items():
            t = np.array(t)
            line.append(f"{k} {np.ptp(t[:, 1]):.2f}, {np.hypot(*np.diff(t, axis=0).T).max():.3f}")
        print(f"{name:14}", " | ".join(line))
        moved = np.repeat((np.abs(shots[180]-page).max(2, keepdims=True)*255).astype("uint8"), 3, 2)
        Image.fromarray(np.concatenate([over(page), *(over(s) for s in shots.values()), moved], 1)).save(out/f"{name}.png")


if __name__ == "__main__":
    main()
