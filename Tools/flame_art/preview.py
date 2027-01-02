"""How the fire will look: the heat of burn.py cut into flat tones as KageFlame.shader does it.  py Tools/flame_art/preview.py HEAT OUT.png KIND[,KIND] [--frames 0,4,8] [--paint sun] [--gif OUT.gif]"""
import sys
from pathlib import Path
import cv2
import numpy as np
from PIL import Image
from sheet import cell, CELLS

# rim, body, bright, core: the same numbers as FlamePaint in Flames.cs
PAINTS = dict(sun=('7a1408','ff6a14','ffb52a','fff4c2'), gold=('5a1e06','e8860f','ffc93c','fff7e0'), ember=('5e0f10','e8431a','ff9a2a','ffe7a0'), void=('1a0620','7b1fa8','d45cff','ffe9ff'))
CUTS = (.13,.30,.50,.74)


def tones(heat, paint, zoom):
    """RGBA of one frame of heat, zoomed as the graphics card would."""
    big = cv2.resize(heat,None,fx=zoom,fy=zoom,interpolation=cv2.INTER_LINEAR)
    gy, gx = np.gradient(big)
    soft = np.maximum(np.abs(gx)+np.abs(gy),1/255)*.75
    colour = np.zeros(big.shape+(3,)); alpha = np.zeros_like(big)
    for cut,tone in zip(CUTS,PAINTS[paint]):
        k = np.clip((big-cut)/(2*soft)+.5,0,1)
        c = np.array([int(tone[i:i+2],16) for i in (0,2,4)])/255
        colour = colour*(1-k[...,None])+c*k[...,None]
        alpha = np.maximum(alpha,k)
    return np.dstack([colour,alpha])


def on(ground, rgba):
    a = rgba[...,3:]
    return ground*(1-a)+rgba[...,:3]*a


def main():
    args = sys.argv[1:]
    def take(name, default):
        if name in args:
            i = args.index(name); v = args[i+1]; del args[i:i+2]; return v
        return default
    frames, paint, gif = take('--frames','0,3,6,9,12,15,18,21'), take('--paint','sun'), take('--gif','')
    heat, out, kinds = Path(args[0]), args[1], args[2].split(',')
    zoom = 2
    rows = []
    for kind in kinds:
        tiles = [on(np.full((CELLS[kind][3]*zoom,CELLS[kind][2]*zoom,3),.13),tones(cell(heat,kind,int(f)),paint,zoom)) for f in frames.split(',')]
        rows.append(np.hstack([np.pad(t,((3,3),(3,3),(0,0)),constant_values=.05) for t in tiles]))
    wide = max(r.shape[1] for r in rows)
    Image.fromarray((np.vstack([np.pad(r,((0,0),(0,wide-r.shape[1]),(0,0))) for r in rows])*255).astype('uint8')).save(out)
    if gif:
        shots = [Image.fromarray((on(np.full((CELLS[kinds[0]][3]*zoom,CELLS[kinds[0]][2]*zoom,3),.13),tones(cell(heat,kinds[0],f),paint,zoom))*255).astype('uint8')) for f in range(32)]
        shots[0].save(gif,save_all=True,append_images=shots[1:],duration=38,loop=0)


if __name__=='__main__':
    main()
