"""Zankyo, the sword of Corrupted Rem, traced from hollow-rem-parts.png. +X from the middle of his right hand to the point, +Z to its back, the edge below.

Only the slot between the long blade and the black spine is wider than there, as on zankyo.png: it has to be seen in the game. SLOT is how far the spine is lifted for it.
"""
import numpy as np

SLOT = .55
FIST = (370,914.6)          # the middle of his right hand in the picture, px; corrupted_rem.py has the scale (SHEET, mm to a px) and the lengths
BUTT, COLLAR, TIP = -10.4, 4.6, (51.7,2.0)

PATTERNS = [
    dict(name='zankyo', picture='parts', stands='side', scale=1/(51.7/1040), pivot=FIST, tones=('ink','iron','ironlit','steel','steellit','steeldeep','gold','goldlit','golddeep','violet','violetdeep','glow'), speck=5.,
         outline=[(150,885),(186,884),(430,884),(440,852),(530,848),(540,872),(620,884),(780,878),(1180,872),(1190,892),(1300,884),(1420,868),(1420,880),(1330,925),(1180,952),(900,956),(560,948),(540,974),(440,974),(430,945),(200,945),(186,938),(160,936),(150,910)]),
    dict(name='ribbon of zankyo', picture='parts', stands='side', scale=1/(51.7/1040), pivot=(176,930), tones=('violet','violetdeep'), torn=True,
         outline=[(158,922),(190,922),(200,944),(260,950),(290,980),(290,1020),(160,1022),(150,960)], line=[(174,928),(178,950),(196,975),(222,995),(250,1010)]),
]
# the sword as a line of places, for what has to keep clear of the deck
LINE = [(x,z) for x in np.linspace(BUTT,COLLAR,8) for z in (-1.1,1.1)]+[(x,z) for x in np.linspace(COLLAR,48,24) for z in (-1.5,1.6)]+[TIP,(4.9,3.6),(4.9,-3.4)]


def shaped(p):
    """Places on the sword with the slot opened: the spine over it goes up, from where it leaves the blade on."""
    x, z = p[:,0], p[:,1]
    t = np.clip((x-9.5)/5.,0,1)*np.clip((z-.55)/.5,0,1)*np.clip((42.2-x)/.6,0,1)
    return np.stack([x,z+SLOT*t*t*(3-2*t)],1)
