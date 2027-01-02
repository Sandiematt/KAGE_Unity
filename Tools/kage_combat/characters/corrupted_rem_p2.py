"""Corrupted Rem, phase II, Arise: what he does with his own body, and what he has from phase I, drawn again on this one. His four calls are in corrupted_rem_states.py. Lines as in corrupted_rem_lines.py."""
from characters import corrupted_rem_p1
from characters.corrupted_rem_lines import AK, B, MAGIC, S, again, drawn, home, k

SWIPE, STAB, FLEX, ROAR = B+'Mutant Swiping', AK+'Double Dagger Stab', S+'Mutant Flexing Muscles', S+'Mutant Roaring'
LEFT, RIGHT = ('LeftHand',.5), ('RightHand',.5)
LINES = {
    # The claw from over his shoulder, the other hand under it, both up through a chin. Then both are out behind him like wings, and he does not breathe.
    'rem.twinImpale': ([k(0,src=(STAB,13)), k(5,src=(STAB,20),la=130,lf=176,C=24,H=34,L=6,R=.93,F=15,B=18,nod=6,l='hook',ra=-50,rf=10,w=.1), k(10,src=(STAB,26),la=152,lf=206,C=12,H=24,L=12,R=.89,nod=-2,ra=-20,rf=24,w=0),
        k(13,src=(STAB,38),e='in',claw=(1.35,1.25),C=88,H=64,L=18,R=.97,F=22,B=26,nod=4,w=1.1,ra=-160,rf=-30,l='open'), k(16,src=(STAB,41),e='lin',L=21,C=92), k(20,src=(STAB,44),la=-118,lf=-10,C=46,H=44,L=24,R=.88,F=19,B=22,ra=-164,rf=-40,w=.3,r='open'),
        k(23,src=(STAB,48),e='in',rend=(1.40,1.05),C=-18,H=14,L=32,R=.91,F=23,B=27,w=1.,la=-172,lf=-150,nod=0), k(25.5,e='lin',L=35,C=-22), k(29,src=(STAB,53),ra=-96,rf=-70,la=-84,lf=-60,C=34,H=38,L=46,R=.82,F=19,B=21,nod=-4,w=.2),
        k(33,src=(STAB,40),e='in',claw=(1.40,1.45),rend=(1.30,1.62),C=62,H=54,L=2,R=.985,F=17,B=21,nod=-16,w=.9), k(35.5,e='lin',L=-4,la=38,lf=50,ra=52,rf=66), k(42,src=(STAB,24),la=176,lf=188,ra=196,rf=212,C=38,H=36,L=42,R=.82,F=21,B=24,nod=-16,w=.1,l='open'), k(51,hold=True),
        k(56,src=(STAB,41),e='in',claw=(1.85,1.20),rend=(1.85,1.05),C=46,H=40,L=40,R=.96,F=27,B=32,fw=6,nod=-8,w=1.3), k(60,src=(STAB,44),e='lin',L=43,fw=7), k(67,src=(STAB,48),e='out',la=-26,lf=-44,ra=-40,rf=-58,L=46,R=.9,w=.5,nod=-2,fw=4), home(90)],
        dict(limbs={0:LEFT,1:RIGHT,2:LEFT,3:LEFT})),
    # He folds over himself until there is no face left, trembles, and is thrown open.
    'rem.voidRoar': ([k(0,src=(FLEX,50)), k(5,src=(FLEX,56),la=40,lf=100,ra=30,rf=96,C=50,L=10,R=.93,nod=18,w=.1), k(13,src=(FLEX,70),la=-58,lf=112,ra=-66,rf=118,C=36,H=40,L=58,N=14,R=.82,F=16,B=18,nod=46,l='hook',w=-.1), k(16,C=40,L=61,R=.80), k(18,C=33,L=59), k(20,C=40,L=63,R=.79,nod=50),
        k(22,src=(ROAR,36),e='in',palm=(1.10,1.15),ra=154,rf=166,C=90,H=70,L=20,R=.97,F=25,B=28,fw=8,nod=-14,w=-1.1,l='open',r='open'), k(25.5,src=(ROAR,40),e='lin',L=14,nod=-24), k(31,src=(ROAR,43),e='out',la=16,lf=32,ra=166,rf=142,L=-10,N=-8,R=.98,nod=-36,w=-.6,fw=2), k(36,src=(ROAR,45),L=-7,nod=-32,la=12,lf=26),
        k(42,src=(ROAR,57),la=-50,lf=-20,ra=-128,rf=-100,L=18,N=4,C=66,R=.92,F=18,B=20,fw=0,nod=12,w=.4), home(60)], dict(limbs={0:LEFT})),
}
CLIPS = {name:drawn(name,keys,'arise',**more) for name,(keys,more) in LINES.items()}
CLIPS.update(again('arise',corrupted_rem_p1.LINES,{}))
