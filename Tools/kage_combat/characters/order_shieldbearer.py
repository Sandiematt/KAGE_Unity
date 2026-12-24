"""Order sentinel. The left fist carries the tate even when the guard breaks."""
from characters import breath, level
from characters.order_uniform import uniform
from moves_body import BACKWARD, CROUCH, SHIELD, CLIPS as BODY
from moves_sword import CLIPS as SWORD


def brace(arm=-66, fore=-8, rear=-114, wrist=-6):
    return dict(LeftArm=(arm,.96),LeftForeArm=(fore,.97),
                RightArm=(rear,.94),RightForeArm=(wrist,.95))


CLIPS = {
    'Idle': dict(BODY['Idle'],frames=breath(1,13,24),pendulum=True,blend=[],
                 stand=dict(front=22,back=23,reach=.95,flat=True),bend=dict(Spine=-1),
                 point=brace(),blade=[11]*24,off_blade=[3]*24),
    'Walk': dict(BODY['Walk'],frames=[1,5,9,13,17,21,25,29],fps=15,
                 point=brace(-54,-6,-132,-9),blade=[16,18,19,18,16,14,13,14],
                 off_blade=[5,4,2,4,5,6,7,6]),
    'Run': dict(BODY['Run'],frames=[2,5,9,12,15,19],period=20,
                bend=dict(Spine=-9),point=brace(-49,-24,-146,-37),blade=[14,17,13,14,17,13],off_blade=[-12,-9,-6,-12,-9,-6]),
    'Block': dict(BODY['Block'],moves=['shieldbearer.guard'],frames=[1,7,13,18,22],
                  point=brace([-75,-67,-60,-57,-55],[-10,-5,1,5,8],-123,-14),
                  blade=[12,24,35,42,47],off_blade=[4,2,0,-3,-5],loop=False,fps=15),
    'HitRecoil': dict(BODY['HitRecoil'],point=brace(-117,-68,-140,-101),
                      blade=[22,41,55,52,35,11],off_blade=[34,56,64,64,48,23],settle=False),
    'Crouch': dict(BODY['Crouch'],frames=[1,12,23,34,45,56],period=64,fps=15,
                   stand=dict(front=23,back=25,reach=.86,flat=True),
                   point=brace(-43,-5,-133,0),blade=[7,8,9,9,8,7],off_blade=[9,10,11,11,10,9]),
    'Jump': dict(BODY['Jump'],chest_yaw=46,bend=dict(Spine=-6),point=brace(-39,-20,-134,-21),
                 blade=[11,22,29,24,12,5,11],off_blade=[-6,-8,-7,-5,-4,-4,-2]),
    'Parry': dict(BODY['Parry'],point=brace(-41,3,-121,-25),settle=True,
                  blade=[13,24,31,27,19,11],off_blade=[5,-13,-17,-8,1,4]),
    'BackStep': dict(BODY['BackStep'],point=brace(-53,2,-131,-20),
                     blade=[11,7,4,3,5,7,10,11],off_blade=[3,9,14,17,15,11,5,3]),
    # The launch and the rise join the fall at 77 and 98, including both weapons.
    'Death': dict(source=BACKWARD,frames=[1,6,13,52,59,65,70,74,77,85,98],blend=[2],
                  ground=['foot']*4+['body']*7,head='free',dies=77,
                  bend=dict(Head=[0]*6+[10,25,26,23,20],Spine=[0]*9+[5,8]),
                  heel_drop=[0]*9+[5,7],blade=[11,22,34,37,24,13,5,2,0,-7,-9],
                  off_blade=[15,24,36,44,52,56,64,69,74,77,74]),
    'Launched': dict(source=[(0,BACKWARD,9),(5,BACKWARD,16),(12,BACKWARD,26),(22,BACKWARD,77)],
                     frames=[0,4,8,12,17,22],ground='body',head='free',dies=22,
                     bend=dict(Hips=[-6,-26,-51,-58,-28,0],Head=[0,0,0,0,12,26]),
                     blade=[17,35,43,21,9,0],off_blade=[21,40,55,64,70,74]),
    'GetUp': dict(source=[(0,BACKWARD,98),(12,BACKWARD,74),(18,CROUCH,1),(35,CROUCH,18)],
                  moves=['getUp','getUpFront'],frames=[0,5,10,14,18,24,30,35],wake=5,
                  ground=['body']*5+['foot']*3,head='free',settle=True,heel_drop=[7,5,0,0,0,0,0,0],
                  bend=dict(Head=[20,23,26,10,0,0,0,0],Spine=[8,5,0,0,0,0,0,0]),
                  blade=[-9,-7,0,5,14,22,17,11],off_blade=[74,77,74,67,58,46,27,3]),

    # Level chamber, then the point comes straight past the shield.
    'shieldbearer.thrust': dict(SWORD['Thrust'],moves=[],frames=[13,16,19,19,27,31,31,42,67,73],blend=[7],
        chest_yaw=28,point=brace(-62,-2,[-112,-135,-151,-151,-43,-38,-38,-64,-102,-114],
                                  [-6,3,9,9,22,20,20,9,-2,-6]),
        blade=[11,4,0,0,6,5,5,7,12,11],off_blade=[3,4,6,6,1,1,1,3,4,3],strikes=[4],cancel=10),
    # Sink behind the rim and drive at the shin.
    'shieldbearer.low': dict(source='Polearm/Bayonet Stab',kind='thrust',frames=[1,14,25,25,33,36,36,42,51,61],
        chest_yaw=33,bend=dict(Spine=[0,9,17,17,19,19,19,15,8,0]),
        point=brace(-55,1,[-115,-128,-137,-137,-63,-59,-59,-82,-108,-114],
                     [-5,-22,-39,-39,-27,-26,-26,-29,-14,-6]),
        blade=[10,-3,-15,-15,-13,-14,-14,-9,3,11],off_blade=[2,5,10,10,6,6,6,5,4,3],strikes=[4],cancel=10),
    'shieldbearer.cut': level(11,dict(SWORD['LightCut1'],moves=[],frames=[14,18,20,20,20,29,30,30,39,49,68],
        chest_yaw=26,point=brace(-61,-4,[-107,-145,-158,-158,-158,-45,-53,-53,-81,-98,-114],
                                  [-12,33,58,58,58,-7,-18,-18,-34,-16,-6]),
        blade=[23,120,155,155,155,3,-13,-13,-5,6,11],off_blade=[3,6,10,10,10,2,1,1,2,3,3],strikes=[5],cancel=11)),
    'shieldbearer.rise': level(11,dict(SWORD['LightCut3'],moves=[],frames=[12,17,19,19,33,35,35,39,67,81],
        chest_yaw=32,point=brace(-60,-3,[-115,-145,-157,-157,-42,-33,-33,-39,-86,-114],
                                  [-6,-51,-80,-80,12,27,27,36,9,-6]),
        blade=[11,162,199,199,26,55,55,63,31,11],off_blade=[4,6,9,9,4,3,3,4,4,3],strikes=[4],cancel=10)),
    # A short check and the ability both strike with the boss of the shield.
    'shieldbearer.bash': dict(source=SHIELD+'attack (4)',kind='palm',blow='off',moves=[],
        frames=[1,8,13,13,13,19,21,21,28,36,44,55],chest_yaw=47,
        point=brace([-70,-92,-102,-102,-102,-26,-25,-25,-48,-62,-70,-66],
                    [-8,3,12,12,12,-7,-7,-7,-13,-6,-6,-8],-139,-58),
        blade=[14,82,121,121,121,112,108,108,74,45,23,11],off_blade=[4,-7,-14,-14,-14,0,0,0,3,5,4,3],strikes=[5],cancel=12),
    'shieldbearer.shove': dict(source=SHIELD+'attack (4)',kind='palm',blow='off',
        frames=[1,7,12,12,18,20,20,26,36,48],chest_yaw=48,
        point=brace([-72,-98,-111,-111,-38,-37,-37,-51,-70,-66],
                [-9,2,10,10,-6,-6,-6,-6,-8,-8],-153,[-47,-89,-111,-111,-111,-111,-111,-87,-62,-47]),
        blade=[12,28,37,37,35,34,34,24,16,11],off_blade=[5,13,17,17,1,0,0,3,5,3],strikes=[4],cancel=10),
}
# One of Kage's knockout finishers lands (Finishers.cs): the head snaps back, the knees go and he drops onto his back, as the sub-bosses do. The roll over
# the shoulders (280 to 284) is left out.
CLIPS['KnockOutLoser'] = dict(source='Finishers/KnockOut_Loser_mixamo', frames=[226,228,230,234,240,246,252,258,264,270,276,288,292,296], head='free',
                              ground=['foot']*7+['body']*7, blend=[10],
                              blade=[11,24,34,28,18,10,4,0,0,-2,-5,-7,-9,-9], off_blade=[10,30,42,48,52,56,60,64,68,72,75,76,75,74])

for clip in CLIPS.values():
    clip['off_yaw'] = 34

KIT = uniform(coat=0,rows=4,lace=14)
KIT['paint']['black'] = (6,7,10)
KIT['sode'] = dict(radius=6.6,length=12)
CHARACTER = dict(
    id='OrderShieldbearer',game='order_shieldbearer',size=1.07*1.06,canvas=1.55,clips=CLIPS,
    out='shieldbearer-render',dest='Roster/OrderShieldbearer',manifest='order_shieldbearer_anims.json',
    dress=('characters.order_shieldbearer_parts','SentinelCostume'),
    head=dict(helmet='moon_helm',offset=(0,-1,-.7)),portrait=(.06,-.002,.005),
    weapon=dict(model='yari',hilt=(0,0),tip=(64,0)),
    offhand=dict(model='tate',hilt=(0,0),tip=(11.2,0)),
    tassets=dict(count=7,length=14,rows=3,lace=4),**KIT)
