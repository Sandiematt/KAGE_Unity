"""Kage with Tsubame, the twin fangs (SAN-197): low and quick, a short curved blade in each hand, spread like a swallow's wings.

His katana set uses the same pack, so the arms are pointed away from it everywhere: the right fang trails behind his hip and the left one leads.
off_blade and off_roll are the left hand's.
"""
from characters.kage_heavy import BASE, BORROWS, SHIELD, approved, techniques
from moves_body import laid

WINGS = dict(RightArm=(-138,.95), RightForeArm=(-150,.9), LeftArm=(-24,.95), LeftForeArm=(18,.95))
LOW = dict(front=30, back=30, reach=.9)


def wings(weights, **turned):
    """The arms of the stance, a share of the way at each exposure. turned: bone=[degrees or None] aims an arm where it is not None."""
    found = {}
    for bone,(angle,full) in WINGS.items():
        aims = turned.get(bone,[None]*len(weights))
        found[bone] = ([angle if a is None else a for a in aims],[full*w if a is None else 1 for w,a in zip(weights,aims)])
    return found


# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS, OFF_FALLS = laid(203,360,fling=0), laid(39,0,fling=30)

CLIPS = {
    'Idle': dict(source=SHIELD+'idle', frames=[1,4,8,13,101,95,90,84], blade=[202,202,203,204,204,203,203,202], off_blade=[38,38,39,40,40,39,39,38],
                 loop=True, fps=12, cancel=0, blend=[3,7], stand=LOW, bend=dict(Spine=18), point=WINGS),
    'Walk': dict(source=SHIELD+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31], period=33, blade=[202,204,205,204,202,201,202,204,205,204,202],
                 off_blade=[38,37,36,37,38,39,38,37,36,37,38], loop=True, fps=12, cancel=0, bend=dict(Spine=14), point=WINGS),
    # Bent right over, both fangs streaming behind him.
    'Run': dict(source=SHIELD+'run', frames=[2,5,7,10,13,15,18,21], blade=[196,194,193,195,196,194,193,195], off_blade=[184,186,187,185,184,186,187,185],
                loop=True, cancel=0, bend=dict(Spine=16),
                point=dict(RightArm=(-160,.95), RightForeArm=(-172,.9), LeftArm=(-146,.95), LeftForeArm=(-166,.95))),
    'Crouch': dict(source=SHIELD+'crouch idle', frames=[1,10,19,28,37,46,55,64], blade=[196,197,198,199,199,198,197,196], off_blade=[30,31,32,33,33,32,31,30],
                   loop=True, fps=12, cancel=0, point=WINGS),
    'Jump': dict(source=SHIELD+'jump', frames=[3,5,8,12,18,22,25], blade=[204,214,226,222,206,198,202], off_blade=[38,60,96,84,50,34,38], cancel=1,
                 point=wings([1,.8,.7,.7,.8,1,1])),
    # The fangs crossed before his face.
    'Block': dict(source=SHIELD+'block idle', frames=[1,8,15,22], blade=[72,60,56,56], off_blade=[100,116,121,121], cancel=0, stand=dict(front=26, back=26, reach=.9, flat=True),
                  bend=dict(Spine=8), point=dict(RightArm=(-22,.95), RightForeArm=(12,.95), LeftArm=(-52,.95), LeftForeArm=(36,.95))),
    # Both thrown apart as the blow lands on them.
    'Parry': dict(source=SHIELD+'block', frames=[16,15,13,11,8,6], blade=[56,30,12,30,48,56], off_blade=[121,136,152,140,128,121], cancel=3,
                  stand=dict(front=26, back=26, reach=.9, flat=True), bend=dict(Spine=8),
                  point=dict(RightArm=([-22,-28,-34,-30,-24,-22],.95), RightForeArm=([12,2,-6,0,8,12],.95), LeftArm=([-52,-20,14,0,-36,-52],.95), LeftForeArm=([36,60,82,66,46,36],.95))),
    'HitRecoil': dict(source=SHIELD+'impact (3)', frames=[3,7,10,13,16,22], blade=[204,222,234,228,214,204], off_blade=[40,64,80,70,52,40], cancel=4, settle=True,
                      stand=dict(front=26, back=28, reach=.92), point=wings([1,.6,.5,.5,.7,1])),
    'BackStep': approved('BackStep',[202,206,210,212,210,206,203,202],WINGS,off_blade=[38,46,54,56,52,46,40,38],moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],wings([1,.75,.45,.2]+[0]*16),off_blade=OFF_FALLS['Death']),
    'Launched': approved('Launched',FALLS['Launched'],off_blade=OFF_FALLS['Launched']),
    'GetUp': approved('GetUp',FALLS['GetUp'],wings([0]*6+[.25,.55,.85,1]),off_blade=OFF_FALLS['GetUp']),
    # The left hand turns its fang back along the forearm and throws past it.
    'Kunai': approved('Kunai',[202]*5,dict(RightArm=(-138,.95), RightForeArm=(-150,.9)),off_blade=[190,200,204,200,120],moves=['kunai'],
                      stand=dict(front=28, back=28, reach=.92)),

    # The four-cut string: right, left, both up, both down.
    'twin.fang1': dict(source=SHIELD+'slash', kind='slash', frames=[10,16,19,21,25,37,43], strikes=[2], cancel=4, stand=LOW,
                       blade=[190,128,-4,-22,-24,120,198], off_blade=[44,60,72,74,74,50,40], weapon_yaw=[0,0,28,32,32,0,0], point=wings([.7,0,0,0,0,.4,1],RightArm=[None,None,-98,-104,-104,None,None], RightForeArm=[None,None,20,8,6,None,None],
                       LeftArm=[None,-70,-96,-100,-100,None,None], LeftForeArm=[None,20,10,8,8,None,None])),
    'twin.fang2': dict(source=SHIELD+'slash', kind='slash', frames=[25,28,31,34,36,40,46], strikes=[2], cancel=4, blow='off', stand=LOW,
                       blade=[-20,40,120,170,190,200,202], off_blade=[70,128,-8,-24,-26,20,38],
                       point=dict(RightArm=([0,-70,-124,-130,-130,-138,-138],[0,.8,.95,.95,.95,.95,.95]), RightForeArm=([0,-70,-140,-146,-146,-150,-150],[0,.8,.9,.9,.9,.9,.9]),
                                  LeftArm=([-60,70,-6,-22,-24,-24,-24],1), LeftForeArm=([30,120,-6,-20,-20,10,18],1)), bend=dict(Spine=[10,0,20,22,22,20,18])),
    'twin.fang3': dict(source=SHIELD+'slash (3)', kind='slash', frames=[14,20,25,28,30,38,46], strikes=[2], cancel=4,
                       blade=[-120,-60,34,74,82,150,200], off_blade=[-70,-54,44,86,94,60,40],
                       point=dict(RightArm=([-110,-80,26,58,62,0,-138],[.9,.9,1,1,1,.4,.9]), RightForeArm=([-60,-40,36,72,76,0,-150],[.9,.9,1,1,1,.4,.9]),
                                  LeftArm=([-80,-74,14,46,50,0,-24],[.9,.9,1,1,1,.4,.9]), LeftForeArm=([-50,-40,30,66,70,0,18],[.9,.9,1,1,1,.4,.9])),
                       bend=dict(Spine=[24,30,0,-8,-8,4,16])),
    'twin.fang4': dict(source=SHIELD+'slash (2)', kind='slash', frames=[13,16,19,22,25,27,28,29], strikes=[3], cancel=5, blow='both', stand=dict(front=25, back=25, reach=.95),
                       blade=[196,160,128,-18,-48,-52,70,194], off_blade=[60,120,146,-30,-60,-62,0,38],
                       point=dict(RightArm=([-138,60,118,-6,-40,-44,-120,-138],1), RightForeArm=([-150,110,140,-10,-44,-48,-140,-150],1),
                                  LeftArm=([-24,70,108,4,-30,-34,-30,-24],1), LeftForeArm=([18,110,132,-4,-38,-42,0,18],1)),
                       bend=dict(Spine=[10,-4,-12,18,32,34,22,18])),
    # Up on the right and down on the left through the same spot: a cross that throws the foe.
    'twin.crossSlash': dict(source=SHIELD+'attack (4)', kind='slash', frames=[4,7,10,16,17,19,25,31], strikes=[3], cancel=5, blow='both', stand=dict(front=32, back=30, reach=.9),
                            blade=[-158,-140,-116,28,56,60,150,200], off_blade=[60,110,138,-24,-32,-34,10,38],
                            point=dict(RightArm=([-138,-128,-112,18,34,36,0,-138],[1,1,1,1,1,1,.3,.9]), RightForeArm=([-150,-140,-90,22,46,50,0,-150],[1,1,1,1,1,1,.3,.9]),
                                       LeftArm=([-24,40,96,-14,-20,-22,-26,-24],1), LeftForeArm=([18,90,124,-18,-24,-26,0,18],1)),
                            bend=dict(Spine=[16,8,2,12,14,14,16,18])),
    # Swallow Pass: flat out along the deck, both fangs first, clean through him.
    'twin.dashThrough': dict(source='Thrust Slash', kind='thrust', frames=[18,19,20,25,28,31,34,73], blend=[6], strikes=[3], cancel=6, blow='both',
                             blade=[200,190,184,-4,-6,-6,90,196], off_blade=[190,186,180,8,6,4,20,38],
                             point=dict(RightArm=([-150,-158,-160,-4,-6,-8,-120,-138],1), RightForeArm=([-160,-170,-172,-2,-4,-6,-140,-150],1),
                                        LeftArm=([-140,-150,-150,12,10,8,-10,-24],1), LeftForeArm=([-160,-166,-168,8,6,4,10,18],1)),
                             bend=dict(Spine=[20,26,28,26,26,24,20,18]), stand=dict(front=31, back=31, reach=.93)),
    'twin.lowSlice': dict(source=SHIELD+'slash (5)', kind='low', frames=[4,10,13,19,21,24,34,40], strikes=[3], cancel=5, blow='both',
                          blade=[196,186,176,-8,-6,-4,90,194], off_blade=[30,16,4,2,6,8,20,34], off_yaw=[0,100,180,0,0,0,0,0],
                          point=dict(RightArm=([-138,-150,-150,-28,-30,-30,-120,-138],1), RightForeArm=([-150,-170,-170,-20,-20,-20,-140,-150],1),
                                     LeftArm=([-24,-100,-140,-34,-34,-34,-28,-24],1), LeftForeArm=([18,-140,-165,-22,-22,-22,0,18],1))),
    # Swallow Thrust: the leading fang driven in over the knee, the other back.
    'twin.lunge': dict(source='Agile/Stabbing', kind='thrust', frames=[11,18,21,28,31,41,56,66], strikes=[3], cancel=5, stand=dict(front=28, back=27, reach=.94),
                       blade=[200,110,20,0,-2,-2,90,196], off_blade=[38,90,150,186,188,186,90,38],
                       point=dict(RightArm=([-138,-150,-150,0,2,0,-110,-138],1), RightForeArm=([-150,20,8,0,0,0,-120,-150],1),
                                  LeftArm=([-24,-60,-110,-158,-160,-156,-60,-24],1), LeftForeArm=([18,-30,-120,-172,-174,-170,-30,18],1)), bend=dict(Spine=[16,14,14,22,24,24,18,18])),
    # Twin Stab: both points down into a foe on the floor.
    'twin.groundStab': dict(source='Agile/Flying Knee Punch Combo', kind='slash', frames=[37,41,45,49,50,51,75,79], blend=[5], strikes=[3], cancel=6, blow='both', ground=['foot','foot','body','body','body','body','foot','foot'],
                            blade=[190,100,80,-78,-84,-84,40,180], off_blade=[60,110,94,-68,-74,-74,-10,34],
                            point=dict(RightArm=([-120,80,96,-46,-60,-60,-110,-138],1), RightForeArm=([-140,110,120,-4,-14,-14,-140,-150],1),
                                       LeftArm=([-24,74,88,-36,-50,-50,-30,-24],1), LeftForeArm=([18,104,112,4,-6,-6,0,18],1))),
    # Pommel blows: the fist lands, the fangs stand clear of it.
    'twin.jab': approved('PalmStrike1',[160,160,84,80,80,130,198],dict(LeftArm=([-24]*7,.95), LeftForeArm=([18]*7,.95)),off_blade=[40,40,50,50,50,42,38],stand=LOW),
    'twin.hook': dict(source='Unarmed/Hook Punch', kind='palm', frames=[5,11,15,19,21,29,41], strikes=[3], cancel=5, limb=('LeftHand',.27),
                      blade=[202,206,210,214,214,206,202], off_blade=[44,100,96,78,76,50,38], stand=LOW,
                      point=dict(RightArm=(-138,.95), RightForeArm=(-150,.9), LeftArm=([-24,30,44,-4,-8,-20,-24],1), LeftForeArm=([18,96,118,8,2,8,18],1))),
    'twin.crouchJab': approved('PalmStrike2',[150,150,64,60,60,130,198],dict(LeftArm=([-24]*7,.95), LeftForeArm=([18]*7,.95)),off_blade=[40,40,44,44,44,40,38],
                               stand=dict(front=24, back=24, reach=.87)),
    'twin.airJab': approved('AirPunch',[130,110,60,40,40,60,150,200],off_blade=[60,70,84,88,88,80,50,38]),
    'twin.kick1': approved('HighKick',[208,208,224,232,232,214,204],off_blade=[52,52,90,100,100,60,40],moves=['twin.backKick']),
    'twin.kick2': approved('SpinKick',[202,206,214,226,226,214,206,202],off_blade=[40,60,80,96,96,70,48,38]),
    'twin.pushKick': approved('FrontKick',[208,208,226,228,224,212,203],off_blade=[50,50,84,86,80,56,40]),
    'twin.sweep': approved('Sweep',[202,206,212,216,216,210,204,202],off_blade=[40,150,168,172,165,150,80,40]),
    'twin.airKick': approved('DropKick',[202,214,226,236,240,240,220,206,202],off_blade=[60,120,150,170,176,176,176,160,70]),
    # Whirl: once round in the air, one fang and then the other.
    'twin.airSpin': dict(source=SHIELD+'slash (4)', kind='spin', frames=[19,25,31,32,33,37,38,43,52], strikes=[2,5], cancel=7, blow='both', ground='body',
                         yaw=[720,560,372,360,190,0,-8,0,0], blade=[190,160,-4,-14,60,150,160,190,202], off_blade=[60,130,150,130,120,-4,-16,20,38],
                         point=dict(RightArm=([-120,120,2,-10,-60,-140,-146,-138,-138],1), RightForeArm=([-140,150,0,-12,-90,-150,-160,-150,-150],1),
                                    LeftArm=([-24,60,130,110,90,2,-10,-24,-24],1), LeftForeArm=([18,110,150,140,120,0,-10,10,18],1),
                                    RightUpLeg=([-40,-20,-14,-14,-14,-16,-20,-40,-50],[.4,.9,1,1,1,1,.95,.8,.55]), RightLeg=([-100,-120,-128,-128,-128,-124,-118,-108,-100],[.4,.9,1,1,1,1,.95,.8,.55]),
                                    LeftUpLeg=([-60,-54,-50,-50,-50,-52,-56,-60,-62],[.4,.9,1,1,1,1,.95,.8,.55]), LeftLeg=([-100,-128,-134,-134,-134,-130,-124,-112,-104],[.4,.9,1,1,1,1,.95,.8,.55]))),
    # Swallow Dive: straight down, both points under him.
    'twin.dive': dict(source=SHIELD+'attack', kind='slash', frames=[17,20,23,25,28,31,34,58], blend=[6], strikes=[2], cancel=6, blow='both', ground='body',
                      blade=[-170,-104,-94,-96,-96,-94,30,186], off_blade=[40,-60,-86,-88,-88,-86,-40,38],
                      point=dict(RightArm=([-120,-112,-110,-110,-110,-112,-120,-138],1), RightForeArm=([-140,-50,-24,-24,-24,-30,-110,-150],1),
                                 LeftArm=([-24,-80,-94,-94,-94,-90,-50,-24],1), LeftForeArm=([18,-30,-12,-12,-12,-16,0,18],1)), bend=dict(Spine=[10,20,26,26,26,24,20,16])),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([204,208,212,214,212,208,206,206,208,208,206,203,202], [204,206,204,198,194,190,188,188,190,194,200,203,202], [204,212,220,226,228,228,224,216,208,204,202], hands=None,
                        off_blade=[[44,70,110,140,150,150,146,140,120,90,64,46,38],[44,70,100,120,130,136,136,130,116,96,70,48,38],[44,60,84,98,100,100,96,84,64,48,38]]))


CHARACTER = dict(BASE, id='KageTsubame', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.15, out='kage-tsubame-render',
                 dest='KageTsubame', manifest='kage_tsubame_anims.json', dress=('characters.kage_tsubame_parts','Tsubame'),
                 weapon=dict(model='tsubame', hilt=(3.6,0), tip=(24.4,5)), offhand=dict(model='tsubame', hilt=(3.6,0), tip=(24.4,5)))
