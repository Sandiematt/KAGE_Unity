"""Kage with the Vanguard Yari, Shiden's: Mizuchi's fighting (both are the game's spear family, with the same moves), its own weapon, and a
knockout finisher of its own, the Pillar Stance (FinisherYariPillar). The yari is modelled in kage_yari_parts.py.
"""
from characters.kage_finishers import join, pose, span
from characters.kage_mizuchi import AHEAD, AXE, BASE, BORROWS, CLIPS as SPEAR, CROUCH, JUMP, SIDE
from moves_body import FRONT

CLIPS = {k:v for k,v in SPEAR.items() if k!='FinisherSpearImpale'}

LAND = 'Pro Sword and Shield Pack/sword and shield jump'
STOOD = -36     # slide of the shaft while its point stands in the deck: his fists are this far up it


def pillar(clips, tip=81):
    """Kage's Pillar Stance (FinisherYariPillar, Finishers.cs): 78 exposures, 5.2 seconds.

    The yari turned over and driven upright into the deck before the foe (5). He springs, and from there to 35 his hands are drawn empty: the game
    stands the yari in the deck (FinisherProp) and keeps his fist on it. Round it twice, laid out level behind his heels: they take the
    foe's head as he comes past it (17) and again (22). Up onto the butt of the shaft, one breath crouched on top of it, and down behind it. The
    yari torn up out of the deck (40), the shaft round flat across the foe (44), the Crescent Whip-Cleave back (48), the point through it (54).
    Then over it, the yari cocked overhead, and down with all of him behind the point (69). His hands are empty from there: he leaves it standing in
    the foe and gets up without it. yaw counts two turns round the shaft. tip is the weapon's point, mm from the rear hand: the golden Yari
    (kage_nichirin.py) plays it too.
    """
    # where the yari stands in the deck, slide puts its point 3.5 mm in it, however high his fists are: a shorter one is held that much further up
    in_deck = lambda *slides: [s+81-tip for s in slides]
    whirl = [720-72*i for i in range(11)]
    grip = dict(RightArm=(-8,.95), RightForeArm=(18,.95), LeftArm=(-34,.95), LeftForeArm=(-4,.95))
    return join(
        # the yari turned over, up on his toes with it high, and all of him down behind it
        pose(CROUCH,[17,17,17,15,8],air=[0,0,1,1,1],weapon_yaw=[SIDE,AHEAD,0,0,0],blade=[40,-8,-58,-86,-90],slide=[0,-10,-24,-34,-38],
             point=dict(RightArm=([-30,30,66,72,20],[.6,.9,.95,.95,.95]),RightForeArm=([0,60,96,96,30],[.6,.9,.95,.95,.95])),bend=dict(Spine=[0,-6,-10,-4,10])),
        # planted. The shock runs through him
        pose(CROUCH,[2,1,1,2],air=1,weapon_yaw=0,blade=-90,slide=in_deck(-41.6, -45.0, -44.3, -41.1),point=dict(RightArm=([-14,-18,-17,-14],.95),RightForeArm=([10,6,7,10],.95)),
             bend=dict(Spine=[26,30,28,22])),
        # up the shaft: his hands stay on it, his legs swing out ahead of him
        pose(FRONT,[1,1,1],carry='none',hands='right',ground='body',air=1,stance_yaw=40,chest_yaw=36,yaw=[720,720,720],
             point=dict(RightArm=([10,8,-8],.95),RightForeArm=([40,34,18],.95),LeftArm=([-10,-20,-34],.95),LeftForeArm=([24,14,-4],.95),
                        RightUpLeg=([-66,-30,0],.95),RightLeg=([-118,-70,-10],.95),LeftUpLeg=([-80,-20,30],.95),LeftLeg=([-126,-96,-50],.95)),
             bend=dict(Hips=[-6,-30,-54])),
        # and round it, twice
        pose(FRONT,[1]*11,carry='none',hands='right',ground='body',air=1,stance_yaw=30,chest_yaw=30,yaw=whirl,
             point=dict(grip,RightUpLeg=(4,1),RightLeg=([0,-4,-10,-10,-4,2,-4,-10,-10,-4,2],1),RightFoot=(40,.6),
                        LeftUpLeg=(34,1),LeftLeg=([-44,-50,-56,-56,-50,-44,-50,-56,-56,-50,-44],1)),
             bend=dict(Hips=[-62,-64,-66,-66,-66,-66,-66,-66,-66,-66,-64])),
        # heels over the top of it, and crouched on the butt: one breath
        pose(CROUCH,[4,3,1,1,1,1,1],carry='none',hands='right',ground='body',air=1,yaw=0,stance_yaw=[20,30,40,44,44,44,44],chest_yaw=[24,32,40,42,42,42,42],
             point=dict(RightArm=([-60,-90,-150,-160,-160,-158,-150],.9),RightForeArm=([-30,-60,-130,-150,-150,-146,-120],.9),
                        LeftArm=([-60,-40,6,14,14,12,0],.9),LeftForeArm=([-30,0,40,60,60,56,40],.9),
                        # both heels under him on the butt, no wider than the shaft
                        RightUpLeg=([-10,-20,-28,-30,-30,-30,-26],[.9,.95,1,1,1,1,1]),RightLeg=([-120,-150,-153,-151,-151,-151,-154],[.9,.95,1,1,1,1,1]),
                        LeftUpLeg=([0,-10,-14,-16,-16,-16,-14],[.9,.95,1,1,1,1,1]),LeftLeg=([-130,-160,-164,-163,-163,-163,-165],[.9,.95,1,1,1,1,1])),
             bend=dict(Hips=[-34,-14,0,0,0,0,4],Spine=[4,8,14,16,16,16,12])),
        # off it and down behind it
        pose(LAND,[12,16,20,23,26],carry='none',hands='right',ground=['body','body','body','body','foot'],air=[1,1,1,1,0],stance_yaw=40,chest_yaw=38,
             point=dict(RightArm=([-120,-100,-60,-30,-20],.8),RightForeArm=([-60,-40,-10,0,6],.8),LeftArm=([20,0,-20,-30,-40],.8),LeftForeArm=([50,30,0,-10,-20],.8))),
        # both fists on it again, his back into it, and it comes up out of the deck with half of it
        pose(CROUCH,[3,1,1,2],air=1,weapon_yaw=0,blade=[-90,-90,-90,-88],slide=in_deck(-40.6, -44.7, -45.0, -34),
             point=dict(RightArm=([-16,-18,-18,-10],.95),RightForeArm=([8,6,6,16],.95)),bend=dict(Spine=[22,28,30,18])),
        span(clips,'spear.vault',2.6,4.6,2,blade=[-34,66],slide=[-12,8]),
        # the Riverbed Sweep round across it
        span(clips,'spear.sweep',.8,4,4),
        # the Crescent Whip-Cleave back
        span(clips,'spear.crescentCleave',2,6,5),
        # the Dragon Piercer, low and level
        span(clips,'spear.lunge',0,5,5),
        span(clips,'spear.lunge',6,7,2),
        # down on his heels, and up over it with the yari cocked behind his head
        pose(CROUCH,[4,1],weapon_yaw=AHEAD,blade=[20,34],slide=[0,-6],bend=dict(Spine=[12,18])),
        pose(JUMP,[12,15,17,19,21,23,25,26],ground='body',air=1,weapon_yaw=[AHEAD]*4+[0]*4,blade=[60,96,122,130,128,112,40,-40],slide=[-8,-14,-18,-20,-20,-20,-18,-12],
             point=dict(RightArm=([20,70,104,116,118,114,90,50],.95),RightForeArm=([60,110,140,150,152,146,112,60],.95),
                        RightUpLeg=(-34,.9),RightLeg=(-124,.9),LeftUpLeg=(-52,.9),LeftLeg=(-118,.9)),
             bend=dict(Hips=[0,-4,-8,-10,-10,-8,4,12],Spine=[0,-6,-12,-14,-14,-10,6,16])),
        # the point first and all of him after it
        pose(JUMP,[27,28],ground='body',air=1,weapon_yaw=0,blade=[-78,-88],slide=[-14,-24],
             point=dict(RightArm=([16,0],.95),RightForeArm=([30,16],.95),RightUpLeg=([-44,-50],.9),RightLeg=([-120,-116],.9),LeftUpLeg=([-50,-46],.9),LeftLeg=([-112,-104],.9)),
             bend=dict(Hips=[14,10],Spine=[20,24])),
        # through the foe and into the deck: the yari is the foe's now, and the game draws it (FinisherProp), his fists still on the shaft
        pose(CROUCH,[1,1,1,1,1],carry='none',hands='right',air=1,
             point=dict(RightArm=([-20,-22,-21,-20,-18],.95),RightForeArm=([4,2,3,4,6],.95),LeftArm=([-38,-40,-39,-38,-36],.95),LeftForeArm=([-12,-14,-13,-12,-10],.95)),
             bend=dict(Spine=[32,34,33,31,28])),
        # his hands come off it, and up without it
        pose(CROUCH,[3,7,12,16],carry='none',hands='right',air=[1,0,0,0],bend=dict(Spine=[20,12,4,0]),
             point=dict(RightArm=([-24,-46,-70,-90],[.95,.7,.35,0]),RightForeArm=([2,-20,-40,0],[.95,.7,.35,0]),
                        LeftArm=([-44,-62,-80,-90],[.95,.7,.35,0]),LeftForeArm=([-20,-40,-50,0],[.95,.7,.35,0]))),
        kind='thrust', strikes=[5,17,22,40,44,48,54,69], cancel=77, head='free',
        limbs=[None]*12+['foot']*11+[None]*55)


CLIPS['FinisherYariPillar'] = pillar(SPEAR)

CHARACTER = dict(BASE, id='KageYari', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.8, out='kage-yari-render', dest='KageYari',
                 manifest='kage_yari_anims.json', dress=('characters.kage_yari_parts','Yari'), plays='KageMizuchi',
                 weapon=dict(model='vanguard_yari', hilt=(8,0), tip=(81,0), hold=(8,34)))
