"""Kage with Kagetsu, "Shadow Moon": his katana clips, every one, with the toothed dark blade in his hand and its bone-white grip at his hip.

The poses, the timing and the moves are his plain katana's (moves.py), so nothing about the fight differs. No clip is borrowed from it: the sword
shows at his hip in the kicks, the palms and the throw too, and there it is this one. The blade is drawn in kage_blades_parts.py.
"""
from characters.kage import CHARACTER as KAGE
from moves import CLIPS as KATANA

# The clips no Kagetsu shows: Shizuka's draws, the sandbox's power-up, and the spin kick the leg combo took the place of.
CLIPS = {k:v for k,v in KATANA.items() if k not in ('Nukitsuke','Kiriage','Tsuki','PowerUp','FinisherSpinKick')}

CHARACTER = dict(KAGE, id='KageKagetsu', clips=CLIPS, dress=('characters.kage_blades_parts','Kagetsu'), weapon=dict(model=None,hilt=(4.2,0),tip=(40.4,1.8)),
                 out='kage-kagetsu-render', plays='Kage', dest='KageKagetsu', manifest='kage_kagetsu_anims.json')
