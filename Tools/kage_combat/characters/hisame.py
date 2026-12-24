"""Hisame, the Rain Courier, Act I's third sub-boss: light and quick, in rain-blue courier clothes, with an iron-ribbed fan
in each hand. The clips named twin.* show moves of her own now (HisameMoves); each kept the name it was drawn under.

Her models and her costume code are in hisame_parts.py, which also adds the clip fields open, roll, sway and their off_ twins.
"""
from characters import breath

SHIELD = 'Pro Sword and Shield Pack/sword and shield '
MAGIC = 'Pro Magic Pack/Standing '
CROUCH = 'Pro Magic Pack/Crouch To Standing Idle'

# From HisamePartSet and HisamePalette (sRGB), a step lighter where the ink would swallow them.
PAINT = dict(
    seam=(4,3,4), face=(17,18,25), skin=(36,44,58), white=(224,245,255), lash=(4,3,4),
    hair=(21,27,40), hairdark=(12,15,24), hairlit=(66,94,126), mask=(38,60,82), masklit=(96,142,170),
    jacket=(56,96,134), jacketdark=(34,60,88), lining=(30,49,74), trim=(62,106,158), frost=(184,230,240),
    hood=(40,72,100), hooddark=(26,46,68), hoodlit=(88,136,166), scarf=(150,206,236), scarfdark=(92,148,190),
    belt=(20,27,38), cord=(150,186,200), strap=(22,24,32), silver=(150,178,190), lacquer=(17,17,22), lacquerlit=(62,68,84),
    tubeband=(127,184,255), letter=(226,232,226), seal=(62,106,158),
    leg=(34,43,57), legdark=(22,28,39), wrap=(72,90,112), wrapdark=(48,61,78), boot=(28,36,49), bootdark=(17,22,31), sole=(50,56,68),
    steel=(150,168,180), steellit=(220,234,240), steeldark=(84,102,118), grip=(26,32,44),
    leaf=(104,164,214), leafshade=(82,138,190), leafdeep=(34,66,108), leafdeepshade=(26,52,88), leafedge=(206,238,248), leafback=(58,96,136))

CLIPS = {
    # One fan spread before her, the other folded low.
    'Idle': dict(source=SHIELD+'idle (4)', frames=breath(1,38), loop=True, pendulum=True, calm=.5, fps=12, cancel=0,
                 blade=[-34]*32, open=0., roll=20, weapon_yaw=-14,
                 off_blade=[58]*32, off_open=1., off_roll=-24, off_yaw=12,
                 stand=dict(front=18, back=17, reach=.96, flat=True)),
    'Walk': dict(source=SHIELD+'walk', frames=[1,5,9,13,17,21,25,29], period=33, loop=True, cancel=0,
                 blade=[-40,-38,-36,-38,-40,-42,-42,-41], open=0., roll=20, off_blade=[44,46,48,46,44,42,42,43], off_open=.8, off_roll=-26, off_yaw=10),
    # Low and fast, both fans folded and trailing behind her.
    'Run': dict(source=MAGIC+'Sprint Forward', frames=[1,4,6,9,12,15], period=17, loop=True, cancel=0,
                blade=[198,196,194,196,198,200], open=0., roll=20, off_blade=[206,208,210,208,206,204], off_open=0., off_roll=20,
                point=dict(RightArm=(-140,.75),RightForeArm=(-165,.75),LeftArm=(-128,.8),LeftForeArm=(-160,.8)), bend=dict(Spine=8)),
    # Up on one push with the open fan overhead like a kite, and down into a crouch.
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,22,25], blade=[-34,-60,-90,-100,-80,-50,-34], open=0., roll=20,
                 off_blade=[58,80,104,110,100,76,58], off_open=1., off_roll=-24, cancel=1,
                 point=dict(LeftArm=([0,40,70,76,66,20,0],[0,.5,.8,.8,.7,.3,0]),LeftForeArm=([0,70,96,100,90,50,0],[0,.5,.8,.8,.7,.3,0]))),
    # Straight back in one hop, both fans thrown open across her like a wet umbrella, and a long settle on her heels.
    'BackStep': dict(moves=['backflip'], source='Agile/Standing Dodge Backward', frames=[3,7,10,13,17,22,28,35,42,50],
                     blade=[-34,-10,14,24,26,20,4,-14,-28,-34], open=[0.,.5,1.,1.,1.,.9,.6,.3,.1,0.], roll=22,
                     off_blade=[58,50,54,60,62,60,56,56,58,58], off_open=1., off_roll=-22, cancel=8, settle=True,
                     point=dict(RightArm=([0,-30,-24,-20,-20,-26,-40,0,0,0],[0,.6,.9,.9,.9,.8,.4,0,0,0]),RightForeArm=([0,10,14,16,16,10,0,0,0,0],[0,.6,.9,.9,.9,.8,.4,0,0,0]),
                                LeftArm=([0,-40,-34,-30,-30,-34,-40,0,0,0],[0,.5,.8,.8,.8,.7,.3,0,0,0]),LeftForeArm=([0,20,30,34,34,28,10,0,0,0],[0,.5,.8,.8,.8,.7,.3,0,0,0]))),
    # Cornered, she goes out under his arm: down on one shin, both fans folded and trailing.
    'Roll': dict(enter=True, source='Great Sword Pack/great sword slide attack', frames=[3,7,11,15,19,24,30,40,54,65],
                 blade=[-34,120,170,184,186,186,180,150,-20,-34], open=0., roll=22, off_blade=[58,130,176,192,194,194,186,140,70,58], off_open=[1.,.5,0.,0.,0.,0.,0.,.4,.8,1.], off_roll=-22,
                 cancel=8, settle=True, ground=['foot']*2+['body']*6+['foot']*2,
                 point=dict(RightArm=([0,-130,-150,-154,-154,-154,-146,-120,0,0],[0,.5,.8,.85,.85,.85,.7,.4,0,0]),RightForeArm=([0,-150,-165,-170,-170,-170,-160,-120,0,0],[0,.5,.8,.85,.85,.85,.7,.4,0,0]),
                            LeftArm=([0,-120,-136,-140,-140,-140,-134,-110,0,0],[0,.5,.8,.85,.85,.85,.7,.4,0,0]),LeftForeArm=([0,-140,-156,-160,-160,-160,-150,-110,0,0],[0,.5,.8,.85,.85,.85,.7,.4,0,0]))),
    # The leading fan goes out as a shield, the other opens under it.
    'Block': dict(source=SHIELD+'block', frames=[1,5,9,13,18], blade=[-34,-16,-2,4,4], open=[0.,.3,.65,.9,.9], roll=[20,20,18,16,16], weapon_yaw=-10,
                  off_blade=[58,52,46,42,42], off_open=1., off_roll=-16, off_yaw=8, cancel=0, stand=dict(front=17, back=17, reach=.93, flat=True),
                  point=dict(LeftArm=([-60,-46,-34,-26,-26],[0,.5,.8,.9,.9]),LeftForeArm=([0,8,14,16,16],[0,.5,.8,.9,.9]),
                             RightArm=([-80,-76,-70,-68,-68],[0,.4,.6,.7,.7]),RightForeArm=([0,-8,-12,-14,-14],[0,.4,.7,.8,.8]))),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[1,5,8,10,10,10,14,18,22], cancel=6, settle=True, stance_yaw=50, stand=dict(front=13, back=19, reach=.95),
                      blade=[-34,-50,-70,-78,-78,-78,-60,-44,-34], open=0., roll=20,
                      off_blade=[58,50,34,24,24,24,36,50,58], off_open=[1.,.8,.55,.45,.45,.45,.6,.8,1.], off_roll=-24),
    # Thrown back on her heels, then she goes down on her back, a folded fan in each hand.
    'Death': dict(source=SHIELD+'death', frames=[1,6,12,22,37,42,46,49,53,58,64], head='free', dies=49, ground=['foot']*5+['body']*6,
                  blade=[-30,20,70,110,120,120,130,150,168,176,178], open=[0.,.4,.6,.5,.4,.2,0.,0.,0.,0.,0.], roll=20,
                  off_blade=[58,60,40,20,10,10,14,10,4,0,-2], off_open=[1.,.7,.4,.2,0.,0.,0.,0.,0.,0.,0.], off_roll=-20),
    # It ends on the pose Death holds as she tips over (50).
    'Launched': dict(source=[(0,SHIELD+'death',6),(6,SHIELD+'death',16),(12,SHIELD+'death',26),(22,SHIELD+'death',50)], frames=[0,4,8,12,16,19,22], 
                     head='free', ground='body', stance_yaw=[46,40,34,26,16,8,4], bend=dict(Hips=[-6,-18,-40,-54,-38,-16,0]),
                     blade=[0,40,80,110,130,142,150], open=[.4,.7,.7,.5,.2,0.,0.], roll=22, off_blade=[60,50,40,30,20,14,10], off_open=[.8,.6,.4,.2,0.,0.,0.], off_roll=-22),
    'GetUp': dict(source=[(0,SHIELD+'death',64),(14,SHIELD+'death',44),(21,CROUCH,1),(36,CROUCH,17)], frames=[0,5,10,14,18,22,27,32,36], 
                  head='free', ground=['body']*6+['foot']*3, settle=True, blade=[178,172,150,120,60,0,-20,-30,-34], open=0., roll=20,
                  off_blade=[-2,0,10,20,34,50,56,58,58], off_open=[0.,0.,0.,0.,0.,.2,.5,.8,1.], off_roll=-22),
    # Down on one knee, her fans folded and lowered.
    'Kneel': dict(source=MAGIC+'Idle To Crouch', frames=[1,8,14,20,27], head='free', settle=False, stance_yaw=40, ground=['foot']*2+['body']*3,
                  blade=[-34,-44,-56,-66,-70], open=0., roll=20, off_blade=[50,-10,-70,-112,-122], off_open=[1.,.6,.25,0.,0.], off_roll=-20,
                  point=dict(LeftArm=(-58,.8),LeftForeArm=(-14,.8),RightArm=(-78,.85),RightForeArm=(-24,.85)), bend=dict(Neck=[0,8,16,22,24],Spine=[0,4,8,12,12])),

    # ---- her abilities ----
    # Swept off one foot into a turn: the far fan jabs folded, then cuts open, both at his head, and the near one falls through his
    # middle. She comes straight up out of the last cut, the far fan held high.
    'hisame.kasumiMai': dict(source=[(f-1,SHIELD+'slash (4)',f) for f in (1,9,13,17,18,20,23,24,28,32,36,40,42)]+[(56,SHIELD+'idle (4)',1)], frames=[0,8,12,16,17,19,22,23,31,35,39,41,45,49,53,56],
                             blade=[-34,150,170,176,176,170,150,150,130,150,-4,-24,-40,-30,-30,-34], open=[0.,0.,0.,.3,.4,.8,1.,1.,1.,1.,1.,1.,1.,.7,.3,0.], roll=24,
                             off_blade=[58,110,40,4,0,70,8,-14,110,140,130,124,110,92,74,58], off_open=[1.,.5,.1,0.,0.,.45,.8,1.,1.,1.,1.,1.,1.,1.,1.,1.], off_roll=-24,
                             point=dict(LeftArm=([0]*6+[-14,-20]+[0]*8,[0]*6+[.85,.85]+[0]*8),LeftForeArm=([0]*6+[-4,-14]+[0]*8,[0]*6+[.9,.9]+[0]*8),
                                        RightArm=([0]*10+[-6,-24,-30]+[0]*3,[0]*10+[.85,.85,.3]+[0]*3),RightForeArm=([0]*10+[2,-16,-30]+[0]*3,[0]*10+[.9,.9,.3]+[0]*3)),
                             kind='spin', strikes=[3,6,10], cancel=13, blow='both', ground=['foot']*11+['body']+['foot']*4),
    # Crouched with both fans folded behind her, then through him.
    'hisame.lightningCut': dict(source=SHIELD+'slash (5)', frames=[1,4,7,10,10,10,10,13,16,19,20,22,25,28,31,37,41],
                                blade=[200,202,204,206,206,206,206,190,120,8,0,-20,-34,-38,-36,-34,-34], open=[0.,0.,0.,0.,0.,0.,0.,.35,.8,1.,1.,1.,1.,.8,.5,.2,0.], roll=22,
                                off_blade=[196,198,200,202,202,202,202,180,110,6,-2,-4,10,30,44,54,58], off_open=[.2,.1,0.,0.,0.,0.,0.,.35,.8,1.,1.,1.,1.,1.,1.,1.,1.], off_roll=-22,
                                point=dict(LeftArm=([0]*8+[60,-26,-32,-34,-34]+[0]*4,[0]*8+[.5,.95,.95,.8,.4]+[0]*4),LeftForeArm=([0]*8+[90,-4,-10,-8,0]+[0]*4,[0]*8+[.5,.95,.95,.8,.4]+[0]*4)),
                                kind='slash', strikes=[9], cancel=13, blow='both', ground=['body']*13+['foot']*4),
    # She drops under his guard and slides, and the fans open past him.
    'hisame.inazumaStep': dict(source='Great Sword Pack/great sword slide attack', frames=[1,3,5,6,7,9,11,13,21,33,50,65],
                               blade=[-34,120,160,170,176,150,-6,-20,-40,-44,-34,-34], open=[0.,0.,0.,0.,.2,.6,1.,1.,.8,.5,.2,0.], roll=22,
                               off_blade=[58,140,170,176,180,140,40,28,40,50,58,58], off_open=[1.,.5,.1,0.,.2,.6,1.,1.,1.,1.,1.,1.], off_roll=-22,
                               point=dict(RightArm=([0,-130,-150,-154,-150,20,-14,-20,-30,0,0,0],[0,.6,.85,.85,.8,.3,.9,.9,.5,0,0,0]),RightForeArm=([0,-150,-165,-170,-165,30,-4,-12,-30,0,0,0],[0,.6,.85,.85,.8,.3,.95,.95,.5,0,0,0]),
                                          LeftArm=([0,-120,-136,-140,-136,40,10,2,-10,0,0,0],[0,.6,.85,.85,.8,.3,.9,.9,.5,0,0,0]),LeftForeArm=([0,-140,-156,-160,-156,50,22,14,0,0,0,0],[0,.6,.85,.85,.8,.3,.95,.95,.5,0,0,0])),
                               kind='slash', strikes=[6], cancel=9, blow='both', ground=['foot']+['body']*9+['foot']*2),
    # A cut at the shin, then away, and the other fan throws the gust from the hop.
    'hisame.partingFan': dict(source='Agile/Standing Dodge Backward', frames=[1,3,5,7,8,10,13,16,19,22,25,40,50],
                              blade=[-34,60,118,-28,-34,-30,-20,-10,-10,-20,-30,-34,-34], open=[0.,.4,.8,1.,1.,1.,.7,.4,.2,0.,0.,0.,0.], roll=22,
                              off_blade=[58,60,64,70,72,90,120,130,60,0,-6,40,58], off_open=[1.,.7,.4,.2,.1,0.,0.,.2,.65,1.,1.,1.,1.], off_roll=-22,
                              point=dict(RightArm=([0,-10,30,-36,-40,-60,0,0,0,0,0,0,0],[0,.4,.8,1,1,.6,0,0,0,0,0,0,0]),
                                         RightForeArm=([0,30,80,-24,-28,-20,0,0,0,0,0,0,0],[0,.4,.8,1,1,.6,0,0,0,0,0,0,0]),
                                         LeftArm=([0,0,0,0,0,0,40,60,20,-2,-6,0,0],[0,0,0,0,0,.3,.8,.9,1,1,1,0,0]),
                                         LeftForeArm=([0,0,0,0,0,60,110,120,40,0,-4,0,0],[0,0,0,0,0,.3,.8,.9,1,1,1,0,0])),
                              bend=dict(Spine=[0,8,14,30,32,22,8,0,0,4,6,0,0]), kind='slash', strikes=[3,9], cancel=11, blow='both'),
    # A dip, and the fan flung up and open from below.
    'hisame.rainGust': dict(moves=['hisame.updraft'], source=MAGIC+'1H Magic Attack 03', frames=[1,9,15,23,29,33,33,37,45,57,69],
                            blade=[-34,-120,-150,-80,10,34,34,40,20,-20,-34], open=[0.,0.,.1,.5,1.,1.,1.,1.,.8,.4,0.], roll=20,
                            off_blade=[58,70,90,130,150,156,156,150,110,70,58], off_open=[1.,.7,.4,.6,1.,1.,1.,1.,1.,1.,1.], off_roll=-22, kind='slash', strikes=[4], cancel=8, ground=['foot']*2+['body']*2+['foot']*7),
    # Both fans scooped from the deck and up.
    'hisame.rainLift': dict(source=MAGIC+'2H Magic Attack 02', frames=[1,21,29,34,41,43,47,47,57,65,73,80],
                            blade=[-34,-80,-110,-90,-4,12,22,22,0,-16,-28,-34], open=[0.,.2,.4,.7,1.,1.,1.,1.,.8,.5,.2,0.], roll=22,
                            off_blade=[58,20,-60,-80,44,64,76,76,70,62,58,58], off_open=[1.,.8,.6,.7,1.,1.,1.,1.,1.,1.,1.,1.], off_roll=-22, kind='slash', strikes=[4], cancel=8, blow='both'),
    # One blade of the scissors from above, the other at the shins.
    'hisame.rainScissors': dict(source=MAGIC+'2H Magic Attack 03', frames=[1,14,22,22,34,37,80,92,96,99,104,112,130],
                                blade=[-34,100,140,140,150,156,164,150,-26,-32,-34,-34,-34], open=[0.,0.,0.,0.,0.,0.,.3,.6,1.,1.,.8,.5,0.], roll=22,
                                off_blade=[58,100,124,124,-18,-30,0,30,60,64,60,58,58], off_open=[1.,.5,.6,.6,1.,1.,.8,.6,.5,.5,.7,1.,1.], off_roll=-20,
                                point=dict(RightArm=([0,-60,-80,-80,-110,-116,-100,-40,-38,-40,-40,0,0],[0,.5,.8,.8,1,1,1,1,1,1,.7,.3,0]),
                                           RightForeArm=([0,60,120,120,160,166,150,40,-26,-30,-30,0,0],[0,.5,.8,.8,1,1,1,1,1,1,.7,.3,0]),
                                           LeftArm=([0,50,80,80,0,-12,0,20,30,30,10,0,0],[0,.5,.9,.9,1,1,.9,.8,.8,.8,.5,0,0]),
                                           LeftForeArm=([0,90,120,120,-6,-20,40,90,110,110,60,0,0],[0,.5,.9,.9,1,1,.9,.8,.8,.8,.5,0,0])),
                                bend=dict(Spine=[0,-6,-10,-10,12,16,8,20,34,36,26,10,0]), kind='slash', strikes=[4,8], cancel=11, blow='both'),
    # A folded check, then the other fan opens overhead and falls.
    'hisame.thunderFold': dict(source=MAGIC+'2H Magic Attack 04', frames=[1,7,13,19,31,34,46,66,72,76,80,84,94,101],
                               blade=[-34,60,110,116,0,-2,30,80,110,120,100,40,-30,-34], open=0., roll=20,
                               off_blade=[58,80,110,130,140,140,120,108,-16,-28,-30,-10,50,58], off_open=[1.,.6,.2,0.,0.,0.,.5,1.,1.,1.,1.,1.,1.,1.], off_roll=-20,
                               point=dict(RightArm=([0,-30,-60,-70,-4,-6,-60,-100,-120,-124,-110,-60,0,0],[0,.5,.8,.9,1,1,1,1,1,1,.8,.4,0,0]),
                                          RightForeArm=([0,60,110,120,0,0,40,70,60,50,30,0,0,0],[0,.5,.8,.9,1,1,1,1,1,1,.8,.4,0,0]),
                                          LeftArm=([0,0,0,-40,-90,-90,20,80,-6,-14,-16,-10,0,0],[0,0,.3,.6,.9,.9,1,1,1,1,1,.6,0,0]),
                                          LeftForeArm=([0,40,60,60,30,30,80,104,-8,-20,-20,-10,0,0],[0,.3,.4,.6,.9,.9,1,1,1,1,1,.6,0,0])),
                               bend=dict(Spine=[0,-4,-8,-10,8,10,0,-12,18,24,24,12,0,0]), kind='slash', strikes=[4,8], cancel=12, blow='both'),
    # Over his head, tucked, and a cut as she lands behind him.
    'hisame.kocho': dict(source=[(0,SHIELD+'jump',1),(25,SHIELD+'jump',26),(32,SHIELD+'slash (3)',13),(44,SHIELD+'slash (3)',25),(66,SHIELD+'slash (3)',47)],
                         frames=[0,3,6,10,14,18,23,28,34,39,44,45,50,58,66], ground='foot',
                         blade=[-34,150,160,160,160,150,120,100,130,150,-4,-12,-30,-34,-34], open=[0.,.3,.7,1.,1.,1.,.7,.4,.5,.8,1.,1.,.8,.4,0.], roll=22,
                         off_blade=[58,40,36,34,30,30,40,50,60,70,80,84,70,60,58], off_open=[1.,1.,1.,1.,1.,1.,.8,.6,.5,.5,.6,.6,.8,1.,1.], off_roll=-22,
                         point=dict(RightArm=([0,150,160,162,162,160,150]+[0]*8,[0,.4,.8,.9,.9,.8,.4]+[0]*8),RightForeArm=([0,140,142,140,140,140,140]+[0]*8,[0,.4,.8,.9,.9,.8,.4]+[0]*8),
                                    LeftArm=([0,20,26,30,30,20,0]+[0]*8,[0,.4,.8,.9,.9,.8,.4]+[0]*8),LeftForeArm=([0,30,40,44,44,30,10]+[0]*8,[0,.4,.8,.9,.9,.8,.4]+[0]*8)),
                         kind='slash', strikes=[10], cancel=13),
    # An overarm lob. The bomb is the game's; the fan stays in her fingers.
    'hisame.smokeBomb': dict(source=MAGIC+'1H Magic Attack 01', frames=[1,13,18,28,33,37,51,69], blade=[-34,120,140,30,-10,-14,-30,-34], open=0., roll=20,
                             off_blade=[58,40,30,110,130,130,90,58], off_open=[1.,.8,.6,.4,.3,.3,.7,1.], off_roll=-22, kind='slash', strikes=[3], cancel=6),

    # ---- her normal moves ----
    'twin.fang1': dict(moves=['hisame.cut'], source=SHIELD+'slash', frames=[1,8,13,19,21,28,38,46], blade=[-34,100,150,-2,-14,-30,-34,-34], open=[0.,.4,.8,1.,1.,.8,.4,0.], roll=22,
                       off_blade=[58,60,50,130,140,110,70,58], off_open=[1.,.8,.6,.5,.5,.7,1.,1.], off_roll=-22, kind='slash', strikes=[3], cancel=6),
    'twin.fang2': dict(moves=['hisame.backhand'], source=MAGIC+'1H Magic Attack 02', frames=[3,12,17,21,23,37,49,65], blade=[-34,120,190,2,-6,-20,-30,-34], open=[0.,.4,.8,1.,1.,.7,.3,0.], roll=-20,
                       off_blade=[58,40,60,150,160,130,80,58], off_open=[1.,.7,.5,.5,.5,.8,1.,1.], off_roll=-22, kind='slash', strikes=[3], cancel=6),
    # Both fans from overhead, crossing on the way down.
    'twin.fang4': dict(moves=['hisame.shutter'], source=MAGIC+'2H Magic Attack 01', frames=[11,21,31,31,39,42,51,61,76], blade=[-20,90,130,130,-24,-40,-44,-36,-34], open=[.2,.6,1.,1.,1.,1.,.8,.4,0.], roll=22,
                       off_blade=[58,90,112,112,-6,-22,-20,20,58], off_open=1., off_roll=-22, bend=dict(Spine=[0,0,-6,-6,16,22,18,8,0]), kind='slash', strikes=[4], cancel=7, blow='both'),
    # Kage is on top of her: both fans gathered shut at her breast, held, then pushed into him and snapped open.
    'hisame.squall': dict(source=MAGIC+'2H Magic Attack 01', frames=[11,21,27,27,27,39,42,42,51,61,76], blade=[-34,40,88,88,88,82,80,80,30,-20,-34], open=[0.,0.,0.,0.,0.,1.,1.,1.,.6,.2,0.], roll=20,
                          off_blade=[58,70,96,96,96,-76,-80,-80,10,50,58], off_open=[1.,.4,0.,0.,0.,1.,1.,1.,1.,1.,1.], off_roll=-20, kind='palm', limb=[('RightHand',.8),('LeftHand',.8)], strikes=[5], cancel=9,
                          point=dict(RightArm=([-80,-104,-122,-122,-122,8,10,10,-30,-60,-80],[0,.7,.95,.95,.95,.95,.95,.95,.6,.3,0]),RightForeArm=([0,60,84,84,84,2,2,2,10,0,0],[0,.7,.95,.95,.95,.95,.95,.95,.6,.3,0]),
                                     LeftArm=([-60,-92,-108,-108,-108,-22,-20,-20,-30,-50,-60],[0,.7,.95,.95,.95,.95,.95,.95,.6,.3,0]),LeftForeArm=([0,50,72,72,72,-8,-8,-8,10,0,0],[0,.7,.95,.95,.95,.95,.95,.95,.6,.3,0])),
                          bend=dict(Spine=[0,-6,-12,-12,-12,14,18,18,10,4,0])),
    # Down from the air, both fans folded to a point.
    'twin.groundStab': dict(moves=['hisame.dive'], source=SHIELD+'attack', frames=[21,29,33,38,41,45,57,69], blade=[80,110,100,-46,-54,-60,-50,-34], open=[.4,.2,0.,0.,0.,0.,0.,0.], roll=20,
                            off_blade=[90,110,100,-34,-44,-52,0,58], off_open=[.8,.4,0.,0.,0.,0.,.5,1.], off_roll=-20, ground=['body']*6+['foot']*2, kind='slash', strikes=[3], cancel=6, blow='both'),
    'twin.lunge': dict(moves=['hisame.tap'], source='Agile/Stabbing', frames=[9,17,21,31,34,49,65], blade=[-20,0,6,2,2,-10,-30], open=0., roll=20,
                       off_blade=[58,80,110,166,170,120,64], off_open=[1.,.8,.6,.4,.4,.7,1.], off_roll=-24, kind='thrust', strikes=[3], cancel=5),
    # She runs at him and drives her knee in, one fan high behind her.
    'twin.kick1': dict(moves=['hisame.knee'], source='Agile/Flying Knee Punch Combo', frames=[1,4,6,10,12,14,16], blade=[-34,-60,-120,-160,-158,-90,-34], open=0., roll=20,
                       off_blade=[58,80,100,112,112,84,58], off_open=1., off_roll=-24, limb=('RightLeg',0), kind='kick', strikes=[3], cancel=5,
                       point=dict(RightUpLeg=([0,-50,-30,12,12,-20,0],[0,.3,.6,1,1,.4,0]),RightLeg=([0,-120,-120,-104,-104,-100,0],[0,.3,.6,1,1,.4,0]),
                                  RightArm=([-90,-110,-125,-135,-135,-110,-90],[0,.5,.8,.9,.9,.5,0]),RightForeArm=([-90,-120,-140,-150,-150,-110,-90],[0,.5,.8,.9,.9,.5,0]),
                                  LeftArm=([0,20,60,84,84,30,0],[0,.4,.7,.9,.9,.4,0]),LeftForeArm=([0,50,90,104,104,60,0],[0,.4,.7,.9,.9,.4,0]))),
    # She drops low and her heel shoots along the deck.
    'twin.sweep': dict(moves=['hisame.slide','hisame.slide.wet'], source=SHIELD+'attack (3)', frames=[7,11,14,19,21,25,40,49], blade=[-34,60,130,160,160,150,20,-34], open=[0.,0.,0.,0.,0.,0.,0.,0.], roll=22,
                       off_blade=[58,80,110,130,130,110,70,58], off_open=1., off_roll=-24, limb=('RightFoot',.7), kind='kick', strikes=[3], cancel=6,
                       ground=['foot']*2+['body']*4+['foot']*2, bend=dict(Spine=[0,-6,-14,-24,-24,-14,0,0]),
                       point=dict(RightUpLeg=([0,0,0,0,-4,-30,0,0],[0,0,0,.95,.95,.5,0,0]),RightLeg=([0,0,0,-62,-58,-50,0,0],[0,0,0,.95,.95,.5,0,0]),
                                  RightArm=([0,0,-140,-150,-150,-120,0,0],[0,0,.6,.8,.8,.4,0,0]),RightForeArm=([0,0,-170,-190,-190,-150,0,0],[0,0,.6,.8,.8,.4,0,0]),
                                  LeftArm=([0,0,60,100,100,60,0,0],[0,0,.6,.8,.8,.4,0,0]),LeftForeArm=([0,0,90,120,120,80,0,0],[0,0,.6,.8,.8,.4,0,0]))),
    'twin.airSpin': dict(moves=['hisame.turn'], source=SHIELD+'slash (4)', frames=[17,20,23,24,27,31,33,37,41], blade=[160,150,150,150,120,4,-10,-10,-30], open=1., roll=24,
                         off_blade=[60,60,8,-10,40,130,150,60,50], off_open=1., off_roll=-24, kind='spin', strikes=[2,5], cancel=7, blow='both',
                         point=dict(RightArm=([0,0,150,150,60,6,-4,-10,0],[0,0,.6,.6,.7,.95,.95,.5,0]),RightForeArm=([0,0,150,150,60,4,-8,-10,0],[0,0,.6,.6,.7,.95,.95,.5,0]),
                                    LeftArm=([0,0,4,-6,40,140,150,0,0],[0,0,.8,.8,.5,.7,.7,0,0]),LeftForeArm=([0,0,4,-8,40,140,150,0,0],[0,0,.8,.8,.5,.7,.7,0,0]))),
}
# Kage's knockout finisher lands (FinisherDirector): the head snaps back, the knees go and she drops onto her back. The boxers'
# take of FinisherKnockoutBlow; the roll over the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                          ground=['foot']*7+['body']*7, blend=[10],
                          blade=[-30,10,40,60,80,90,100,110,120,140,160,170,176,178], open=[0.,.3,.4,.4,.3,.2,0.,0.,0.,0.,0.,0.,0.,0.], roll=20,
                          off_blade=[58,60,50,40,30,20,14,10,8,6,4,2,0,-2], off_open=[1.,.8,.6,.4,.2,0.,0.,0.,0.,0.,0.,0.,0.,0.], off_roll=-20)

FAN = dict(model='fan', hilt=(2,0), tip=(27,0))
CHARACTER = dict(
    id='Hisame',
    size=1.07*1.24,     # against Kage, who is 1.07
    canvas=1.3,         # the fans and the scarf
    game='hisame',
    sub_boss=True,
    leaps=('twin.airSpin','twin.groundStab'),     # thrown in the air: they come out of her jump and not her stance
    out='hisame-render',
    dest='Roster/Hisame',
    manifest='hisame_anims.json',
    clips=CLIPS,
    dress=('characters.hisame_parts','HisameCostume'),
    weapon=FAN,
    offhand=FAN,
    portrait=(.05,-.004,.0),
    paint=PAINT,
    head=dict(face='face', hair='hair', offset=(0,-.6,-1.6)),
    limbs=dict(boot='tabi', thigh=4.5, shin=2.9),
    pads=dict(Hips=8, Spine1=6.5, Spine2=7, Head=9, HeadTop_End=6, RightLeg=4, LeftLeg=4),
)
