"""Draws what is printed on Takashi's cloth: PNGs beside this file. Run it with Python, not Blender: python takashi_cloth.py [cloak | robe]

Cloth is the same sheet of paper as Soma's (soma_cloth.py): places are 0 to 1 across and down. crest() is the wave crest (seigaiha) that is on his cloak, his hakama and the plates of
his shoulders, traced from the owner's turnaround of the cloak: every wave on him is this one. Each garment's drawing is in the module that wears it, as PRINTS: takashi_cloak_cloth.py
and takashi_robe_cloth.py.
"""
import importlib
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent))
from characters.soma_cloth import Cloth

# In the light: the four tones of the figure bring them down to the paints of takashi.py.
PLUM, PLUMSHADE, PLUMLIT = (58,38,48), (38,24,31), (82,57,68)
CLOAK, CLOAKSHADE, CLOAKLIT = (78,32,55), (50,19,34), (108,46,76)
GOLD, GOLDSHADE, GOLDLIT, INK = (238,184,86), (176,118,42), (255,232,168), (12,7,10)

# The crest of the lower front corner of the cloak, in its own square: x 0 to 1 toward the outside of the cloak, y 0 at the top of the crest to 1 at its foot.
# (centre x, centre y, radius, from, to) of each arc of it, degrees from the right, clockwise as on paper.
CREST = [(.34,.20,.20,180,345), (.27,.47,.24,180,335), (.30,.74,.34,178,322), (.72,.60,.22,200,350), (.80,.86,.28,195,350)]

if __name__=='__main__':
    for name in sys.argv[1:] or ('cloak','robe'):
        module = importlib.import_module(f'characters.takashi_{name}_cloth')
        for make in module.PRINTS:
            make()
