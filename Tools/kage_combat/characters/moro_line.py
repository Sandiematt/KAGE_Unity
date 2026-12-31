"""Moro's blows in Live Line: one line at a time, out of the great hand. The two that the design showed are in moro_arts.py."""
from characters.moro_poses import AXE, MAGIC, move, stamp, to

CLIPS = {
    # Tap: the elbow back at his ribs, and the copper straight out.
    'moro.tap': move(MAGIC+'1H Magic Attack 01',[3,9,14,18,27,31,37,52],'ICCCDDDI',
                     [None,(-128,-40),(-146,-28),(-150,-26),(-14,2),(-12,3),(-30,-18),None],[None,(-30,30),(-14,30),(-10,32),(-118,-150),(-122,-152),(-96,-110),None],
                     [None,[(.35,.75),(.55,.95),(.62,.98)],[(.20,.80),(.42,.95),(.58,.95)],[(.18,.82),(.40,.95),(.56,.94)],to((1.75,1.25),(2.70,1.22),.05),to((1.8,1.25),(2.85,1.20),.02),to((1.6,.9),(2.3,.40),.16),None],
                     strikes=[4]),
    # Slack Wire: the arm up beside the lantern with the line down his back, and out level at a head.
    'moro.slackWire': move(MAGIC+'1H Magic Attack 02',[2,6,9,12,19,22,30,46],'ICCCVVVI',
                           [None,(150,96),(152,100),(150,104),(12,2),(8,2),(-22,-30),None],[None,(-20,36),(-10,34),(-8,34),(-110,-146),(-114,-148),(-90,-100),None],
                           [None,[(-.9,2.4),(-1.1,1.8),(-.9,1.2)],[(-1.0,2.5),(-1.4,1.9),(-1.25,1.2)],[(-1.0,2.5),(-1.5,2.0),(-1.4,1.25)],to((1.75,1.75),(2.60,1.62),.10),to((1.8,1.7),(2.70,1.62),.05),to((1.5,1.0),(2.1,.30),.14),None],
                           strikes=[4], way=[None]*4+['over']+[None]*3),
    # Trip Wire: it scrapes back along the stones, and out again.
    'moro.tripWire': move(MAGIC+'2H Magic Area Attack 01',[2,8,13,18,37,41,46,60],'ILLLSSSI',
                          [None,(-140,-150),(-152,-164),(-154,-166),(-42,-24),(-38,-22),(-46,-40),None],[None,(-26,30),(-8,22),(-6,20),(-104,-140),(-108,-142),(-90,-104),None],
                          [None,to((-1.0,.6),(-1.9,.08),-.05),to((-1.2,.5),(-2.25,.08),-.05),to((-1.2,.5),(-2.35,.08),-.05),to((1.3,.4),(2.60,.14),-.12),to((1.4,.4),(2.68,.12),-.12),to((1.2,.3),(2.4,.08),-.1),None],
                          kind='low', strikes=[4], way=[None]*4+['under']+[None]*3),
    # Call It In: he looks up, and the great arm goes after it.
    'moro.callItIn': move(MAGIC+'1H cast spell 01',[2,7,11,14,19,24,32,52],'ILLLTTTI',
                          [None,(-104,-110),(-112,-118),(-114,-120),(10,40),(66,84),(74,92),None],[None,(-60,10),(-70,-10),(-72,-12),(-120,-140),(-126,-146),(-122,-140),None],
                          [None,[(.5,.25),(.8,.08),(.45,.08)],[(.35,.2),(.6,.08),(.25,.08)],[(.35,.2),(.6,.08),(.22,.08)],dict(hand=[(.30,.02),(.62,.10),(.88,.32)]),dict(hand=[(.08,.20),(.12,.42),(.06,.68)]),dict(hand=[(.12,.18),(.30,.36),(.38,.20)]),None],
                          kind='slash', strikes=[4], head='free'),
    # Take Up the Slack: thrown past Kage's feet, and both hands close on it.
    'moro.slack': move(MAGIC+'1H Magic Attack 01',[4,10,15,19,28,32,40,56],'ICCCDDSI',
                       [None,(-140,-100),(-156,-110),(-158,-112),(-30,-14),(-28,-14),(-60,-50),None],[None,(-34,24),(-20,20),(-18,20),(-52,-20),(-46,-16),(-70,-50),None],
                       [None,[(-.4,.7),(-.2,.3),(.15,.15)],[(-.5,.6),(-.3,.25),(.05,.12)],[(-.5,.6),(-.3,.25),(.02,.12)],to((1.6,.8),(2.80,.20),.10),to((1.6,.75),(2.90,.14),.05),to((1.0,.5),(1.7,.08),.05),None],
                       off=[None]*4+[None]*4, kind='low', strikes=[4]),
    'moro.slack.haul': move(MAGIC+'2H Magic Attack 05',[24,30,37,43,50,62],'SDCCPI',
                            [(-34,-18),(-60,-36),(-128,-60),(-140,-66),(-110,-60),None],[(-40,-14),(-48,-20),(-88,-20),(-96,-26),(-70,10),None],
                            [to((1.5,.7),(2.60,.14),.03),to((1.2,.8),(2.1,.14),.03),to((.2,1.1),(1.3,.18),.05),to((.0,1.1),(1.1,.18),.05),to((.3,.8),(1.2,.10),.05),None],
                            kind='none', strikes=[2], settle=True, enter=False, lit=[1,1,.8,.6,.3,.15]),
    # Dead Weight: the great fist over the lantern, and into the stones.
    'moro.deadWeight': move('Pro Sword and Shield Pack/sword and shield casting',[3,14,24,34,48,51,56,64,84],'ITTTDSSSI',
                            [None,(120,100),(116,104),(118,108),(-4,-20),(-34,-46),(-38,-50),(-40,-52),None],[None,(-10,40),(4,44),(6,44),(-108,-140),(-114,-144),(-110,-140),(-104,-130),None],
                            [None,dict(hand=[(-.35,-.1),(-.6,-.7),(-.5,-1.3)]),dict(hand=[(-.4,-.1),(-.7,-.7),(-.7,-1.4)]),dict(hand=[(-.4,-.1),(-.75,-.7),(-.8,-1.4)]),dict(hand=[(-.4,.2),(-.9,.1),(-1.4,-.3)]),
                             dict(hand=[(.3,.2),(.7,.1),(.9,-.2)]),dict(hand=[(.35,.05),(.8,-.1),(1.1,-.2)]),dict(hand=[(.35,.05),(.8,-.1),(1.1,-.2)]),None],
                            strikes=[4], way=[None]*4+['over']+[None]*4, limb=('RightHand',.5)),
    # Pipe Elbow: the bronze joint at a jaw, and the forearm opened out of it.
    'moro.pipeElbow': move('Unarmed/Hook Punch',[2,9,14,18,24,28,31,35,40,58],'ICCVVCCDDI',
                           [None,(-150,20),(-160,30),(-14,150),(-10,146),(-120,-60),(-140,-70),(-8,-6),(-10,-10),None],[None,(-50,60),(-40,64),(-100,-20),(-104,-24),(-60,40),(-50,44),(-110,-140),(-112,-142),None],
                           [None]+[dict(hand=[(-.15,-.35),(-.1,-.8),(.25,-1.1)])]*2+[dict(hand=[(-.35,-.2),(-.6,-.7),(-.4,-1.2)])]*2+[dict(hand=[(-.15,-.35),(-.1,-.8),(.25,-1.1)])]*2+[dict(hand=[(.05,-.35),(.35,-.7),(.75,-.8)])]*2+[None],
                           kind='palm', strikes=[3,7], limbs=[('RightHand',.5)]*2+[('RightForeArm',.0)]*3+[('RightHand',.5)]*5),
    # Porcelain: a clog on a foot, and the small fist with the copper in it.
    'moro.porcelain': move('Bosses/Mutant Swiping',[1,3,5,7,8,9,11,12,13,14],'IPPDDCCDDI',
                           [None,(-90,-50),(-92,-48),(-80,-56),(-80,-56),(-88,-50),(-90,-50),(-100,-60),(-100,-60),None],[None,(-30,50),(-26,52),(-40,30),(-44,26),(-150,-30),(-158,-34),(-14,2),(-10,2),None],
                           None, kind='kick', strikes=[3,7], limbs=['foot']*5+[('LeftHand',.5)]*5, stand=None,
                           legs=stamp([-52,0,4,-40,-42,-48,-50,-44,-44,-52],[-88,-104,-106,-74,-76,-84,-88,-84,-84,-88])),
    # Open Valve: the small hand throws the lever, and the pipe blows.
    'moro.openValve': move(MAGIC+'2H Magic Attack 04',[2,8,13,18,27,31,37,60],'IPPPDDPI',
                           [None,(-60,-6),(-62,-4),(-64,-2),(-30,0),(-28,2),(-70,-40),None],[None,(-70,0),(-74,-8),(-78,-20),(-110,-120),(-112,-124),(-80,-30),None],
                           [None]+[dict(hand=[(-.1,-.3),(.1,-.75),(.6,-.95)])]*6+[None], kind='burst', strikes=[4], limb=('RightHand',.9)),
    # Stand Clear: the great palm off the back leg.
    'moro.standClear': move(MAGIC+'2H Magic Attack 03',[6,14,20,25,34,38,46,70],'ICCCDDPI',
                            [None,(-120,40),(-130,46),(-132,48),(-6,4),(-4,4),(-50,-10),None],[None,(-40,40),(-30,40),(-28,40),(-112,-140),(-114,-142),(-80,-60),None],
                            [None]+[dict(hand=[(-.2,-.3),(-.3,-.8),(.1,-1.2)])]*3+[dict(hand=[(-.35,-.3),(-.6,-.8),(-.3,-1.2)])]*2+[dict(hand=[(-.1,-.3),(.0,-.7),(.5,-.9)])]+[None],
                            kind='palm', strikes=[4], limb=('RightHand',.7)),
}
