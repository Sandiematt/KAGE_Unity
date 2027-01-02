"""Corrupted Rem, phase I, the Hollow Predator. Written by one line for each moment that counts (corrupted_rem_lines.py), from the takes that corrupted_rem_contract.py names."""
from characters.corrupted_rem_lines import B, again, drawn, home, k

SWIPE = B+'Mutant Swiping'
LEFT, RIGHT = ('LeftHand',.5), ('RightHand',.5)
LINES = {
    'rem.clawRend': ([k(0,src=(SWIPE,8)), k(8,src=(SWIPE,24),la=-168,lf=-176,C=20,H=30,L=4,l='hook',w=.5), k(11,hold=True), k(13,src=(SWIPE,36),e='in',claw=(1.55,1.25),C=78,H=60,L=18,w=1.2), k(16,src=(SWIPE,41),e='lin',claw=(1.55,1.0),C=86,L=22),
        k(24,src=(SWIPE,60),la=60,lf=84,C=30,L=0,w=.3), k(28,src=(SWIPE,70),e='in',claw=(1.75,1.05),C=80,L=24,w=1.3), k(32,src=(SWIPE,76),e='lin',claw=(1.75,.8),L=28), home(56)], dict(limbs={0:LEFT,1:LEFT})),
}
CLIPS = {name:drawn(name,keys,**more) for name,(keys,more) in LINES.items()}
