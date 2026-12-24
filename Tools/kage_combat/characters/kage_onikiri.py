"""Kage with Onikiri, the oni cleaver (SAN-197): a slab of steel he carries on his shoulder and throws his whole weight behind.

Blade angles run as one swing. A cut from above goes from his shoulder (158) down to about -40 and is hauled back up. One from below starts at
-202, the same place on the shoulder, and comes round underneath, so that it ends at 158 again.
"""
from characters.kage_heavy import AXE, AXES, BASE, BORROWS, GREAT, approved, arms, one_hand, techniques
from moves_body import laid

CARRY = dict(RightArm=(-72,.9), RightForeArm=(24,.9))       # the blade on his near shoulder, both fists on the handle before his chest

# How the weapon goes over with him and comes to rest (moves_body.py)
FALLS = laid(158,3,fling=6)

CLIPS = {
    'Idle': dict(source=AXE+'idle', frames=[1,10,19,28,37,47], blade=[157,158,159,159,159,158], loop=True, fps=12, cancel=0, period=55, point=CARRY),
    # Source 1..41 is one cycle of two steps.
    'Walk': dict(source=AXE+'walk forward', frames=[1,6,11,16,21,26,31,36], blade=[159,161,160,158,159,161,160,158], loop=True, fps=12, cancel=0, period=40,
                 point=CARRY),
    # He hauls it behind him in one hand, the point just off the deck.
    'Run': dict(source=AXE+'run forward', frames=[1,4,7,10,13,16,19], blade=[206,204,202,204,206,204,202], loop=True, cancel=0, period=22, hands='right',
                bend=dict(Spine=8)),
    'Crouch': dict(source=AXES+'crouch idle', frames=[1,13,25,37,49], blade=[160,161,162,161,160], loop=True, fps=12, cancel=0, period=59, point=CARRY),
    'Jump': dict(source=AXE+'jump', frames=[10,16,20,24,28,37,43], blade=[162,170,166,158,154,162,164], cancel=1, point=arms(CARRY,[1,.7,.7,.7,.7,1,1])),
    # Oni Wall: the broad blade stood upright before him.
    'Block': dict(moves=['cleaver.counterGuard'], source=AXE+'block idle', frames=[1,5,9,13], blade=[66,80,86,87], cancel=0),
    'Parry': dict(source=AXE+'block react large', frames=[1,7,10,13,22,37], blade=[86,64,58,72,84,87], cancel=3),
    'HitRecoil': dict(source=AXE+'react large gut', frames=[4,7,10,13,16,25,37], blade=[160,170,178,180,177,168,160], cancel=4, settle=True,
                      point=arms(CARRY,[1,.6,.4,.4,.4,.8,1])),
    'BackStep': approved('BackStep',[160,163,166,168,166,163,160,158],CARRY,moves=['backflip']),
    'Death': approved('Death',FALLS['Death'],arms(CARRY,[1,.75,.45,.2]+[0]*16),hands=one_hand(20, back=0)),
    'Launched': approved('Launched',FALLS['Launched'],hands=one_hand(10, back=0)),
    'GetUp': approved('GetUp',FALLS['GetUp'],arms(CARRY,[0]*6+[.25,.55,.85,1]),hands=['right']*7+['both']*3),
    'Kunai': approved('Kunai',[158]*5,CARRY,moves=['kunai'],hands=one_hand(5)),

    # Savage Diagonal Hack: from the shoulder, one long step into it.
    'cleaver.hack': dict(moves=['cleaver.stepHack'], source=AXE+'melee attack downward', kind='slash', frames=[9,17,25,28,33,43,53], strikes=[2], cancel=4,
                         blade=[160,166,12,-34,-38,30,130], point=arms(CARRY,[1,0,0,0,0,0,.8])),
    # Butcher's Backhand Rip: dropped behind him and ripped through level, edge up.
    'cleaver.hack2': dict(source=AXE+'melee attack backhand', kind='slash', frames=[11,21,30,32,34,56,71,76], strikes=[2], cancel=4,
                          blade=[-198,-168,-6,14,26,50,115,150], roll=[60,180,180,180,180,220,320,360], hands=one_hand(8),
                          # The source steps round after the blow with the arm behind its head: he brings it back in front instead.
                          point=dict(RightArm=([-72,0,0,30,34,2,-44,-72],[.7,0,0,.3,.9,.95,.95,.9]), RightForeArm=([24,0,0,34,38,34,28,24],[.7,0,0,.3,.9,.95,.95,.9]))),
    'cleaver.lowHack': dict(source=GREAT+'slash (5)', kind='low', frames=[1,7,18,21,24,33,41], strikes=[2], cancel=4,
                            blade=[160,178,-6,-12,-14,40,140]),
    # Executioner's Guillotine: hoisted in both hands, hung there, then buried in the deck.
    'cleaver.overhead': dict(moves=['cleaver.hew'], source=AXE+'melee combo attack ver. 2', kind='slash',
                             frames=[56,61,66,71,71,71,73,81,86,86,91,101,111], strikes=[7], cancel=10,
                             blade=[160,156,148,138,138,138,134,-28,-46,-46,-44,10,130], point=arms(CARRY,[1,.7,.35,0,0,0,0,0,0,0,.2,.6,.9])),
    # Reaving Sky-Hack: from behind the hip up through a foe in the air.
    'cleaver.sweep': dict(source=GREAT+'slash (3)', kind='slash', frames=[1,3,5,5,11,17,19,21,33,45], strikes=[4], cancel=7,
                          blade=[-196,-165,-152,-152,-4,64,74,78,115,150], roll=[60,150,180,180,180,180,180,180,280,360],
                          point=dict(RightArm=([20,0,0,0,10,38,48,50,-20,-72],[0,0,0,0,.7,.9,.9,.9,.95,.9]), RightForeArm=([40,0,0,0,10,48,62,64,40,24],[0,0,0,0,.6,.9,.9,.9,.95,.9]))),
    # Lunging Meat-Hook Cleave.
    'cleaver.charge': dict(source=AXE+'melee attack horizontal', kind='spin', frames=[7,13,17,21,29,30,33,49,61], strikes=[4], cancel=7,
                           blade=[164,176,182,184,-2,-8,-10,30,140], hands=one_hand(9), point=arms(CARRY,[1,0,0,0,0,0,0,0,.8])),
    # Spark-Drag Uppercut: the point gouges the deck behind him, then the whole blade comes up.
    'cleaver.slam': dict(source=AXE+'melee attack backhand', kind='slash', frames=[6,16,19,21,23,26,31,36,37,41,56,71,81], strikes=[6], cancel=10,
                         blade=[16,-15,-22,-24,-26,-28,-10,74,80,84,105,138,155], weapon_yaw=[180,180,180,180,180,140,0,0,0,0,0,0,0],
                         roll=[240,330,360,360,360,340,180,180,180,180,240,330,360],
                         point=dict(RightArm=([-72,0,0,0,0,0,0,80,80,70,6,-50,-72],[.9,0,0,0,0,0,0,0,.2,.7,.95,.95,.9]),
                                    RightForeArm=([24,0,0,0,0,0,0,84,84,80,64,40,24],[.9,0,0,0,0,0,0,0,.2,.7,.95,.95,.9]))),
    # Oni Rebuke, straight off the wall.
    'cleaver.counterHack': dict(source=GREAT+'slash', kind='slash', frames=[16,20,23,25,28,33,37], strikes=[1], cancel=4,
                                blade=[104,-8,-42,-46,-36,50,140]),
    # The butt of the handle driven up under the chin, the blade behind him.
    'cleaver.pommel': dict(source=GREAT+'attack', kind='palm', frames=[1,5,9,9,17,18,21,27,35], strikes=[4], cancel=6, limb=('LeftHand',.6),
                           blade=[160,186,206,206,204,206,200,180,162]),
    'cleaver.kick': approved('FrontKick',[160,163,165,165,163,160,158],CARRY,moves=['cleaver.pushKick'],hands=one_hand(7)),
    'cleaver.lowKick': approved('Sweep',[160,163,166,166,166,163,160,158],CARRY,hands=one_hand(8)),
    'cleaver.airKick': approved('DropKick',[158,170,176,186,190,190,180,164,158],hands=one_hand(9)),
    'cleaver.airChop': dict(source=GREAT+'jump attack', kind='slash', frames=[17,23,29,33,35,37,45,57], strikes=[3], cancel=5,
                            blade=[156,156,158,-8,-34,-38,0,60]),
    'cleaver.airPlunge': dict(source=AXE+'melee run jump attack', kind='slash', frames=[40,46,49,52,55,56,61,70,85,97], strikes=[3], cancel=6,
                              blade=[165,150,140,-30,-52,-52,-50,-30,30,130]),
}
# His own three kicks (KageArts.cs), the weapon riding along in his right hand
CLIPS.update(techniques([160,166,172,178,182,184,184,182,176,168,162,158,157], [162,168,174,178,180,180,178,176,172,168,164,160,157], [160,166,172,178,180,180,178,174,168,162,158]))


CHARACTER = dict(BASE, id='KageOnikiri', clips=CLIPS, borrow=BORROWS, lender='KageCombat', canvas=1.5, out='kage-onikiri-render', dest='KageOnikiri',
                 manifest='kage_onikiri_anims.json', dress=('characters.kage_onikiri_parts','Onikiri'),
                 weapon=dict(model='onikiri', hilt=(5,0), tip=(49,1), hold=(-19,-7)))
