"""Kuroe, the Ink Censor, Act I's first sub-boss: tall and slight, in plum and charcoal robes, with a brush-staff.

Her models and her costume code are in kuroe_parts.py, which also adds the clip fields slide, hands and palm.
"""

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/standing '
MAGIC = 'Pro Magic Pack/Standing '
STAB = 'Polearm/Bayonet Stab'
LOW = AXE+'melee attack 360 low'
BACKWARD = MAGIC+'React Death Backward'
CROUCH = 'Pro Melee Axe Pack/crouch to standing idle'

# From KuroePartSet and KuroePalette (sRGB), a step lighter where the ink would swallow them.
PAINT = dict(
    seam=(4,3,4), face=(17,14,18), skin=(40,34,43), white=(238,228,255), lash=(4,3,4),
    hair=(26,24,36), hairdark=(12,11,18), hairlit=(74,68,96),
    robe=(56,49,68), robedark=(30,25,38), plum=(98,46,72), plumdark=(66,30,51), plumdeep=(34,15,27), plumlit=(142,72,100),
    gold=(201,164,92), goldlit=(238,208,140), golddark=(126,100,56), paper=(236,229,211), papershade=(180,171,149),
    ink=(13,11,18), inklit=(62,54,84), ebony=(40,30,29), leg=(33,29,40), legdark=(18,15,22), lacquer=(24,19,24), sole=(52,42,46))

CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[24,25,26,26,26,25], loop=True, fps=12, cancel=0, period=55,
                 weapon_yaw=-22, stand=dict(front=15, back=14, reach=.985), bend=dict(Spine=-10)),
    # Source 1..41 is one cycle of two steps. She comes on with the brush raised.
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[52,54,56,55,52,53,56,54], loop=True, cancel=0, period=40,
                 weapon_yaw=-34, slide=22, bend=dict(Spine=-8)),
    # Bent forward, the staff slung back over her shoulder.
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[150,152,154,152,150,152,154], loop=True, cancel=0, period=22, weapon_yaw=-8, bend=dict(Spine=6)),
    # The staff comes upright in front of her, a hand high and a hand low on it.
    'Block': dict(source=[(0,AXE+'idle',1),(7,AXE+'block idle',1),(20,AXE+'block idle',14)], frames=[0,2,4,7,10], blade=[34,56,78,98,98], cancel=0,
                  weapon_yaw=-10, stand=dict(front=17, back=15, reach=.95)),
    'HitRecoil': dict(source=MAGIC+'React Large From Front', frames=[1,3,5,7,7,7,12,16,20], blade=[10,0,-10,-14,-14,-14,-4,10,22], cancel=6, settle=True, stance_yaw=50, weapon_yaw=-24),
    # Thrown back on her heels, then her knees go and she lies with the brush flung out beyond her head.
    'Death': dict(source=BACKWARD, frames=[1,5,9,14,52,57,62,66,70,75,80,87,98], blend=[3], head='free', dies=62, hands='right',
                  ground=['foot']*5+['body']*8, blade=[24,38,54,62,36,26,16,12,40,140,168,174,177], slide=[0]*8+[-6,-18,-24,-24,-22],
                  bend=dict(Neck=[0]*7+[4,8,12,14,14,14])),
    # It ends on the pose Death holds as she tips over (77).
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,BACKWARD,77)], frames=[0,3,7,12,16,19,22], rate=30,
                     head='free', ground='body', hands='right', stance_yaw=[48,44,36,26,16,8,4], bend=dict(Hips=[-6,-18,-42,-58,-40,-16,0]),
                     blade=[34,28,20,34,100,142,152], slide=[0,0,0,0,-10,-20,-22]),
    'GetUp': dict(source=[(0,BACKWARD,98),(16,BACKWARD,66),(22,CROUCH,1),(38,CROUCH,17)], frames=[0,6,11,16,20,24,29,34,38], rate=30,
                  head='free', ground=['body']*6+['foot']*3, settle=True, blade=[177,170,142,16,56,80,74,48,30], slide=[-22,-24,-18,0,0,0,0,0,0], hands=['right']*6+['both']*3),
    # Down on one knee, holding herself up on the staff, her head low.
    'Kneel': dict(source=MAGIC+'Idle To Crouch', frames=[1,6,10,14,17], head='free', settle=False, rate=30,
                  stance_yaw=38, ground=['foot']*2+['body']*3, blade=[60,80,88,91,92], point=dict(RightArm=(-38,.9),RightForeArm=(-14,.9)),
                  bend=dict(Neck=[0,8,16,22,24],Spine=[0,3,7,10,10])),

    # A level thrust from the hip. The staff runs through her leading hand.
    'kuroe.marginStroke': dict(moves=['spear.thrust','spear.lunge','spear.dashSkewer','spear.counterThrust'], source=STAB, frames=[13,19,19,19,19,19,35,37,37,41,49,57,61],
                               blade=[8,3,3,3,3,3,1,0,0,1,8,16,22], kind='thrust', strikes=[6], cancel=10,
                               weapon_yaw=-10, slide=[-8,-22,-22,-22,-22,-22,26,28,28,20,8,0,0]),
    'spear.jab': dict(moves=['spear.stepPoke'], source='Agile/Stabbing', frames=[9,17,29,33,33,45,53,61], blade=[14,10,4,4,4,6,16,24], slide=[0,-6,12,14,14,8,2,0], kind='thrust', strikes=[2], cancel=5),
    # Two thrusts, at the shins and then at the throat.
    'spear.twinFang': dict(source=[(0,STAB,13),(4,STAB,20),(6,STAB,33),(8,STAB,36),(11,STAB,26),(13,STAB,36),(19,STAB,41),(30,STAB,57)], frames=[4,4,6,8,11,13,15,19,24,30],
                           blade=[-10,-10,-22,-22,6,16,16,14,18,24], weapon_yaw=-12, slide=[-18,-18,20,20,-12,22,24,16,4,0], bend=dict(Spine=[10,10,14,12,0,-8,-8,-6,-4,-2]), kind='thrust', strikes=[2,5], cancel=8),
    # A short thrust, then a turn into a low cut as she steps away.
    'kuroe.quillReversal': dict(source=[(0,STAB,13),(4,STAB,20),(6,STAB,31),(9,STAB,34),(14,LOW,22),(18,LOW,31),(22,LOW,35),(40,LOW,58)], frames=[0,4,4,4,6,8,11,14,18,20,20,31,40],
                                blade=[10,4,4,4,2,2,104,170,-20,-24,-24,2,22], slide=[-8,-18,-18,-18,18,18,22,0,16,16,16,4,0], kind='thrust', strikes=[4,8], cancel=11),
    # A turn on the leading foot, and the brush goes round at the ankles.
    'kuroe.sumiBarai': dict(moves=['spear.sweep','spear.lowPoke'], source=LOW, frames=[8,13,13,13,13,16,32,34,34,40,46,55,61],
                            blade=[30,196,196,196,196,186,-19,-21,-21,-8,4,14,24], slide=[0,0,0,0,0,0,20,20,20,8,2,0,0], kind='low', strikes=[6], cancel=10),
    # The staff goes round overhead before the level cut that throws the wave.
    'kuroe.bokuseki': dict(source=GREAT+'high spin attack', frames=[3,8,13,19,25,30,30,34,36,38,38,49,55], blade=[90,150,180,180,120,60,60,4,-4,-10,-10,8,24], slide=[0,0,0,0,0,0,0,8,8,6,6,0,0], kind='spin', strikes=[7], cancel=11),
    # The brush raised to the sky, held, and slammed on the deck.
    'kuroe.thunderRedaction': dict(source=MAGIC+'2H Magic Area Attack 01', frames=[19,25,29,33,33,33,33,37,41,43,43,53,61,69], blade=[50,84,94,95,95,95,95,60,-24,-28,-28,-14,10,24],
                                   ground=['foot']*7+['body']*5+['foot']*2, kind='slash', strikes=[8], cancel=12),
    # She inks the seal on the ground, then sends the wave after it.
    'kuroe.crossedSeal': dict(source=MAGIC+'2H Magic Attack 05', frames=[6,14,14,26,26,38,54,54,64,68,68,80,92,98], blade=[40,62,62,-26,-26,10,140,140,10,4,4,10,18,24],
                              ground=['foot']*3+['body']*3+['foot']*8, kind='slash', strikes=[3,8], cancel=11),
    # A line drawn far out, then the brush raked back to her feet.
    'kuroe.inkUndertow': dict(source=GREAT+'casting', frames=[36,64,74,74,74,74,121,123,123,130,138,138,142,145], blade=[100,70,-26,-26,-26,-26,-37,-34,-34,10,25,25,25,24],
                              slide=[0,0,8,8,8,8,-18,-20,-20,-8,0,0,0,0], ground=['foot']*2+['body']*5+['foot']*7, bend=dict(Spine=-14), kind='slash', strikes=[2,6], cancel=11),
    # Over her head in both hands and down in front of her.
    'kuroe.shomenDrop': dict(moves=['spear.crescentCleave','spear.skewer'], source=AXE+'melee combo attack ver. 2', frames=[61,67,73,75,75,81,85,85,85,94,103,112],
                             blade=[80,110,150,120,120,-2,-26,-26,-26,-12,10,24], ground='body', kind='slash', strikes=[5], cancel=9),
    # Down across him, the brush trailed low behind her, and up again.
    'kuroe.sumiNidan': dict(moves=['kuroe.sumiNidan.storm'], source=[(0,GREAT+'slash (2)',8),(20,GREAT+'slash (2)',28),(24,GREAT+'slash (4)',17),(40,GREAT+'slash (4)',33),(62,GREAT+'slash (4)',55)],
                            frames=[0,8,8,8,13,18,20,26,26,30,33,33,42,50,58], blade=[40,130,130,130,136,0,-26,200,200,10,60,60,70,40,24], kind='slash', strikes=[5,9], cancel=12),
    'kuroe.censurePunish': dict(source=AXE+'melee attack horizontal', frames=[10,16,16,28,30,30,52,58,64], blade=[120,170,170,6,-10,-10,-6,12,22], kind='slash', strikes=[3], cancel=6),
    # Her counter stance: the staff planted upright and a palm held out.
    'kuroe.censure': dict(moves=['spear.counterGuard','spear.guardRaise'], source=GREAT+'idle (4)', frames=[1,28,42,42,50,50,58,58,96,111], blade=[24,70,90,90,90,90,90,90,56,24], kind='none', strikes=[2], hands='right', settle=True,
                          stance_yaw=46, point=dict(RightArm=(-128,.85),RightForeArm=(-96,.85),LeftArm=(-14,.9),LeftForeArm=(34,.9)), palm=True, weapon_yaw=0, cancel=8),
    # Up from the deck into the sky.
    'spear.vault': dict(moves=['spear.poke2','throw','throwWhiff'], source=AXE+'melee attack backhand', frames=[27,31,31,31,33,35,37,37,49,61,69], blade=[-20,-46,-46,-46,24,62,82,82,66,44,26], kind='slash', strikes=[4], cancel=8),
    'spear.kick': dict(moves=['spear.pushKick'], source=AXE+'melee attack kick ver. 2', frames=[13,19,19,23,25,27,31,35,39], blade=[40,80,80,96,96,92,60,40,24], kind='kick', strikes=[3], cancel=6, limb=('RightFoot',.8)),
    # The same leg, sent at the shins.
    'spear.lowKick': dict(source=AXE+'melee attack kick ver. 2', frames=[13,19,25,25,27,35,39], bend=dict(RightUpLeg=[0,10,42,42,34,0,0]), blade=[40,78,92,92,88,40,24], kind='kick', strikes=[2], cancel=5, limb=('RightFoot',.8)),
    'spear.airDive': dict(moves=['spear.airPoke','spear.airSweep'], source='Standing Melee Run Jump Attack', frames=[41,47,47,51,53,56,56], blade=[96,124,124,-26,-34,-36,-36], slide=[0,0,0,10,8,8,8], kind='slash', strikes=[3], cancel=5, settle=False),
}

CHARACTER = dict(
    id='Kuroe',
    size=1.07*1.21,     # against Kage, who is 1.07
    canvas=1.75,        # the staff
    game='kuroe',
    sub_boss=True,
    out='kuroe-render',
    dest='Roster/Kuroe',
    manifest='kuroe_anims.json',
    clips=CLIPS,
    dress=('characters.kuroe_parts','KuroeCostume'),
    weapon=dict(model='brush_staff', hilt=(8,0), tip=(65.5,1.8), hold=(7,30)),
    portrait=(.05,-.004,.0),
    paint=PAINT,
    head=dict(face='face', hair='hair', offset=(0,-.6,-1.6)),
    limbs=dict(boot='tabi', thigh=4.3, shin=3.1),
    pads=dict(Hips=8, Spine1=6.5, Spine2=7, Head=9, HeadTop_End=6, RightLeg=4, LeftLeg=4),
)
