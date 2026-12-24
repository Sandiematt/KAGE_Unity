"""Kage with Raiko no Tachi, the blade he took from Raikon (SAN-197): twice the length of his katana, held in both hands, upright and unhurried.

He waits with the point high (56). A cut goes back over his shoulder and down, and comes to rest at 56 again. A level cut turns through weapon_yaw
instead: 124 at 180 degrees is the same line as 56 at none, and roll turns the edge with it.
"""
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, approved, arms, one_hand, techniques
from moves_body import laid

CARRY = dict(RightArm=(-74,.9), RightForeArm=(-2,.9))
TALL = dict(front=20, back=22, reach=.975)
BACK = dict(RightArm=(-112,.9), RightForeArm=(-40,.9))      # the long blade carried behind him while a leg does the work

SPIN, FIVE, CUT = GREAT+'high spin attack', GREAT+'slash (5)', GREAT+'slash'

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(57,3)

CLIPS = {
    'Idle': dict(source=GREAT+'idle', frames=[1,11,21,31,41,51], blade=[56,57,58,58,58,57], loop=True, fps=10, cancel=0, period=60,
                 point=CARRY, stand=TALL, bend=dict(Spine=-8)),
    'Walk': dict(source=GREAT+'walk', frames=[1,6,11,16,21,26,31,36], blade=[52,53,54,53,52,53,54,53], loop=True, fps=12, cancel=0, period=41,
                 point=CARRY, bend=dict(Spine=-6)),
    # 'run' backs away; its sibling runs forward. The blade streams back over his shoulder.
    'Run': dict(source=GREAT+'run (2)', frames=[1,4,7,10,13,16], blade=[166,168,167,166,168,167], loop=True, cancel=0, period=18),
    'Crouch': dict(source=GREAT+'crouching (3)', frames=[1,12,23,34,45], blade=[24,25,26,25,24], loop=True, fps=12, cancel=0, period=54),
    'Jump': dict(source=GREAT+'jump (2)', frames=[1,5,8,11,14,20,26], blade=[60,76,96,110,104,76,62], cancel=1, point=arms(CARRY,[1,.8,.7,.7,.7,.9,1])),
    # Redline Guard: the blade levelled at the foe from beside his chin.
    'Block': dict(moves=['tachi.guard'], source=GREAT+'blocking (3)', frames=[16,13,10,7], blade=[34,16,7,6], cancel=0,
                  stand=dict(front=24, back=24, reach=.93, flat=True), point=dict(RightArm=([-60,-46,-40,-40],.95), RightForeArm=([40,86,100,102],.95))),
    'Parry': dict(source=GREAT+'impact (2)', frames=[1,7,10,13,19,34], blade=[6,38,58,46,18,6], cancel=3, stance_yaw=66, chest_yaw=57,
                  stand=dict(front=24, back=24, reach=.93, flat=True), point=dict(RightArm=([-40,-20,-12,-20,-36,-40],.95), RightForeArm=([102,84,74,84,100,102],.95))),
    'HitRecoil': dict(source=GREAT+'impact (3)', frames=[1,5,9,13,16,25,34], blade=[60,78,96,104,98,72,58], cancel=4, settle=True, stance_yaw=50, chest_yaw=43,
                      point=arms(CARRY,[1,.8,.7,.7,.7,.9,1]), stand=TALL),
    'BackStep': approved('BackStep',[56,50,44,40,42,48,54,56],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[150,158,160,158,120],BACK,moves=['kunai'],hands=one_hand(5)),

    # Broad Cut: from behind the hip, one wide level arc.
    'tachi.cut1': dict(source='Standing Melee Attack Horizontal', kind='spin', frames=[4,9,14,18,20,29,31,33,46,60], strikes=[5], cancel=8,
                       blade=[118,50,14,6,4,2,-2,-4,14,48], weapon_yaw=[180,184,190,194,132,6,-8,-12,0,0], roll=[180,180,180,180,160,10,0,0,0,0],
                       point=arms(CARRY,[1,.4,0,0,0,0,0,0,.3,.9])),
    # Kesa Cut: from the shoulder down across him.
    'tachi.cut2': dict(source=CUT, kind='slash', frames=[1,7,12,15,16,20,23,25,32,37], strikes=[5], cancel=8,
                       blade=[72,120,146,150,148,-2,-26,-32,14,50], point=arms(CARRY,[1,.2,0,0,0,0,0,0,.4,1]), bend=dict(Spine=[-6,-8,-10,-10,-10,8,14,16,8,-4])),
    # Thunder Fall: lifted high over his head, then the whole of him behind it.
    'tachi.overhead': dict(source=GREAT+'slash (4)', kind='slash', frames=[27,29,33,35,37,37,41,44,46,46,49,53], strikes=[6], cancel=9,
                           blade=[78,108,122,126,128,128,-4,-42,-46,-46,8,50], point=arms(CARRY,[1,.4,0,0,0,0,0,0,0,0,.3,1]),
                           bend=dict(Spine=[-6,-10,-16,-18,-18,-18,14,30,34,34,14,-4]), stand=dict(front=25, back=25, reach=.93)),
    # Lightning Thrust.
    'tachi.thrust': dict(source='Thrust Slash', kind='thrust', frames=[13,17,19,19,27,31,33,70,73], blend=[6], strikes=[4], cancel=7,
                         blade=[44,18,10,10,4,3,3,20,50], point=arms(CARRY,[1,.8,.75,.75,.1,0,0,.8,1]), bend=dict(Spine=[0,2,2,2,10,12,12,6,-2])),
    # Low Sweep: down on his knee, the blade round at shin height.
    'tachi.sweep': dict(source=GREAT+'slide attack', kind='low', frames=[1,9,17,25,33,39,41,42,60,63], blend=[2,3,7], strikes=[5], cancel=8, ground=['foot','body','body','body','body','foot','foot','foot','foot','foot'],
                        blade=[122,60,14,-4,-8,-10,-12,-12,20,50], weapon_yaw=[180,184,190,196,132,4,-10,-14,0,0], roll=[180,180,180,180,160,10,0,0,0,0],
                        point=arms(CARRY,[1,.4,0,0,0,0,0,0,.4,1])),
    # Tempest Coil: round the shins, up over the crown and flat across.
    'tachi.crownWheel': dict(source=[(0,FIVE,5),(6,FIVE,17),(9,FIVE,21),(15,CUT,11),(20,CUT,16),(23,CUT,20),(26,CUT,24),(38,CUT,37)],
                             kind='spin', frames=[0,3,6,8,12,16,19,23,25,27,33,38], strikes=[2,7], cancel=9,
                             blade=[150,176,-8,-10,70,136,146,4,-6,-8,20,50], point=arms(CARRY,[0,0,0,0,0,0,0,0,0,0,.4,1])),
    # Thunder Poise: drawn to the centre, lifted to the brow, held long, and stopped dead at chest height.
    'tachi.tameCut': dict(source=[(0,GREAT+'idle',1),(4,'Great Sword Pack/draw a great sword 2',1),(14,'Great Sword Pack/draw a great sword 2',5),(18,'Great Sword Pack/draw a great sword 2',14),
                                  (22,'Great Sword Pack/draw a great sword 2',18),(34,GREAT+'idle',1)], kind='slash', frames=[0,2,4,7,10,14,18,20,22,28,34], strikes=[6], cancel=8,
                          blade=[40,60,110,138,146,150,16,8,6,30,52], point=dict(RightArm=([-74,-20,70,78,80,80,-6,-14,-16,-60,-74],[.9,.6,.8,.9,.9,.9,.9,.9,.9,.9,.9]),
                          RightForeArm=([-2,60,122,130,134,134,-2,-6,-8,-4,-2],[.9,.6,.8,.9,.9,.9,.9,.9,.9,.9,.9])), stand=dict(front=26, back=24, reach=.93),
                          bend=dict(Spine=[-8,-8,-12,-14,-16,-16,6,10,10,0,-8])),
    # Earthsplit: the point driven down into a foe on the floor.
    'tachi.groundStab': dict(source=CUT, kind='slash', frames=[9,13,16,19,22,25,32,37], strikes=[3], cancel=6, blade=[84,92,88,-40,-56,-58,10,50],
                             point=arms(CARRY,[.8,0,0,0,0,0,.4,1]), bend=dict(Spine=[-6,-10,-10,14,24,26,8,-6])),
    # The hilt's own blows, the long blade out behind him.
    'tachi.pommel': dict(moves=['tachi.stepPommel'], source=GREAT+'attack', kind='palm', frames=[1,5,9,17,18,21,27,35], strikes=[3], cancel=5, limb=('LeftHand',.6),
                         blade=[80,150,184,184,184,176,110,62], point=arms(CARRY,[1,.4,0,0,0,0,.5,1])),
    'tachi.hiltRise': dict(source=[(0,GREAT+'idle',1),(4,GREAT+'crouching (3)',1),(9,GREAT+'crouching (2)',14),(20,GREAT+'crouching (2)',19)], kind='palm', frames=[0,2,4,7,9,12,16,20],
                           strikes=[3], cancel=5, limb=('LeftHand',.6), blade=[90,150,172,176,166,160,110,62],
                           point=dict(RightArm=([-74,-80,-84,-10,24,28,-30,-74],.95), RightForeArm=([-2,-10,-10,40,66,70,20,-2],.95)), bend=dict(Spine=[-4,8,12,-4,-12,-12,-8,-8])),
    'tachi.lowPommel': dict(source=[(0,GREAT+'crouching (3)',1),(12,GREAT+'crouching (3)',13),(18,GREAT+'crouching (2)',12),(25,GREAT+'crouching (2)',19)], kind='palm',
                            frames=[0,2,4,8,9,16,24], strikes=[2], cancel=4, limb=('LeftHand',.6), blade=[110,172,180,180,178,120,40],
                            point=dict(RightArm=([-80,-120,-14,-10,-12,-54,-74],.95), RightForeArm=([-2,-20,2,4,2,0,-2],.95)), bend=dict(Spine=[0,4,14,16,14,6,0])),
    'tachi.kick': approved('FrontKick',[136,136,158,160,158,120,70],arms(BACK,[.6,1,1,1,1,1,.8]),moves=['tachi.pushKick'],hands=one_hand(7)),
    'tachi.heelDrop': approved('HighKick',[136,136,162,166,164,130,70],arms(BACK,[.6,1,1,1,1,1,.8]),hands=one_hand(7, back=2)),
    'tachi.lowKick': approved('Sweep',[90,140,158,162,162,150,110,70],arms(BACK,[.6,1,1,1,1,1,1,.8]),hands=one_hand(8)),
    'tachi.airKick': approved('DropKick',[120,160,176,186,190,190,182,150,80],hands=one_hand(9)),
    'tachi.airHilt': dict(source=GREAT+'jump attack', kind='palm', frames=[17,22,27,31,33,39,49,59], strikes=[3], cancel=5, limb=('LeftHand',.6),
                          blade=[110,150,166,176,176,168,120,70], point=dict(RightArm=([-60,-20,0,-62,-66,-68,-70,-74],.95), RightForeArm=([10,70,90,14,8,6,0,-2],.95))),
    'tachi.airCleave': dict(source=GREAT+'jump attack', kind='slash', frames=[17,23,29,33,35,37,45,59], strikes=[3], cancel=5,
                            blade=[84,116,132,-42,-57,-58,-10,40], bend=dict(Spine=[0,-6,-10,10,18,20,10,0])),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([90,126,146,162,170,174,172,168,150,120,92,70,57], [80,110,144,164,172,174,174,172,168,158,120,80,58], [84,116,140,154,158,158,156,148,120,84,60]))


CHARACTER = dict(BASE, id='KageTachi', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.75, out='kage-tachi-render',
                 dest='KageTachi', manifest='kage_tachi_anims.json', dress=('characters.kage_tachi_parts','Tachi'),
                 weapon=dict(model='tachi', hilt=(4,0), tip=(79,6.5), hold=(-20,-8)))
