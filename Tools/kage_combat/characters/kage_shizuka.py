"""Kage with Shizuka, "Silence": his katana clips, every one, with the needle blade and winged guard in his hand and in its violet-corded scabbard.

The poses, the timing and the moves are his plain katana's (moves.py), so nothing about the fight differs. No clip is borrowed from it: the sword
shows at his hip in the kicks, the palms and the throw too, and there it is this one. The blade is drawn in kage_blades_parts.py.
"""
from characters.kage import CHARACTER as KAGE
from moves import CLIPS as KATANA

# The sandbox's power-up is no move of the game's, and the leg combo took the place of the spin kick.
CLIPS = {k:v for k,v in KATANA.items() if k not in ('PowerUp','FinisherSpinKick')}

CHARACTER = dict(KAGE, id='KageShizuka', clips=CLIPS, dress=('characters.kage_blades_parts','Shizuka'), weapon=dict(model=None,hilt=(4.2,0),tip=(43.1,0)),
                 out='kage-shizuka-render', plays='Kage', dest='KageShizuka', manifest='kage_shizuka_anims.json')
