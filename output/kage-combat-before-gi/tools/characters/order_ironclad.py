"""Order Ironclad, Act I mini-boss: a black-lacquered samurai under ox horns with a two-handed war hammer.

Everything he wears comes from the catalogue in parts.py, which was traced from the owner's picture.
The picture cuts his weapon off, so the hammer is our own design (the owner left it to us).
"""
import parts as p

GREAT = 'Great Sword Pack/great sword '
AXE = 'Pro Melee Axe Pack/standing melee '

# Sampled from the picture (sRGB).
PAINT = dict(
    seam=(4,3,4), black=(6,5,7), dark=(15,14,19), lacquer=(28,26,35), lit=(62,59,75), cloth=(33,30,42),
    edge=(121,118,144), edgelit=(172,174,203), crimson=(190,36,50), rose=(232,86,92), wine=(104,18,30),
    sole=(74,64,80), guard=(84,77,92), grip=(24,22,29),
    steel=(122,111,127), steellit=(163,156,172), steeldark=(83,75,89), redline=(240,52,60), white=(255,255,255))

# Heavy timing: a long held windup, two fast exposures through the blow, then a held follow-through.
FALL = [1,4,7,10,13,19,25,31,37,43,46,49,52,55,58,61]
CLIPS = {
    'Idle': dict(source=GREAT+'idle', frames=[1,9,17,25,33,41,49,57], blade=[34,34,35,36,36,36,35,34],
                 loop=True, fps=12, cancel=0, stand=dict(front=19, back=18, reach=.93)),
    # Source 1..41 is one cycle of two steps.
    'Walk': dict(source=GREAT+'walk', frames=[1,4,7,10,13,16,19,22,25,28,31,34,38,41],
                 blade=[32,32,33,34,36,37,38,39,40,42,43,42,40,36], loop=True, fps=12, cancel=0),
    # Leaning into it with the hammer on his shoulder. 'run' itself backs away; its sibling runs forward.
    'Run': dict(source=GREAT+'run (2)', frames=[1,3,5,7,9,11,13,16,18], blade=[158,160,162,160,158,156,158,160,159],
                loop=True, cancel=0, hands='near'),
    # Heavy overhead. Raised behind the horns, held, then buried in the deck.
    'ironclad.sunder': dict(moves=['cleaver.overhead','cleaver.hew','cleaver.hack','cleaver.stepHack','cleaver.airChop','cleaver.airPlunge'],
                          source=AXE+'attack downward', kind='slash',
                          frames=[4,8,12,15,17,17,17,18,18,22,26,27,28,28,28,34,43,52],
                          blade=[84,108,130,146,154,154,154,158,158,126,-38,-46,-52,-52,-52,-36,0,28], strikes=[10], cancel=15),
    # Wide swing. Low and trailing behind him, held, then over the shoulder and through.
    'cleaver.slam': dict(moves=['cleaver.sweep','cleaver.lowHack','cleaver.pommel'], source=GREAT+'slash', kind='slash',
                       frames=[3,6,8,10,10,10,11,11,14,17,19,20,22,24,25,25,29,34],
                       blade=[30,75,140,208,208,208,212,212,204,168,70,10,-30,-45,-45,-45,-26,20], strikes=[11], cancel=16),
    # Spinning sweep. Coiled away from Kage, then one full turn with the hammer level.
    'cleaver.charge': dict(moves=['cleaver.hack2','cleaver.counterHack'], source=AXE+'attack 360 high', kind='spin',
                         frames=[3,6,9,11,13,13,13,15,18,21,24,26,30,32,35,38,41,41,47,55,65],
                         blade=[104,128,156,172,178,178,178,180,178,180,180,180,2,0,-6,180,186,186,160,110,60], strikes=[12], cancel=18),
    # A boot to the chest, with the hammer hauled back for balance.
    'cleaver.kick': dict(moves=['cleaver.pushKick','cleaver.lowKick','cleaver.airKick'], source=GREAT+'kick', kind='kick',
                         frames=[1,4,7,10,13,15,15,17,19,20,20,23,27,31,36,41],
                         blade=[36,60,98,112,122,128,128,128,126,124,124,112,86,62,50,40], strikes=[8], cancel=14,
                         limb=('RightFoot',.8)),
    # Drops behind the hammer head. The game holds the last exposure.
    'Block': dict(moves=['cleaver.counterGuard'], source=GREAT+'blocking', frames=[1,5,8,11,14,16,16,16], blade=[36,48,60,68,70,69,69,69], cancel=0, hands='near',
                       stand=dict(front=15, back=15, reach=.86), bend=dict(Spine=[0,4,8,10,10,10,10,10])),
    'HitRecoil': dict(source=GREAT+'impact', frames=[1,4,7,10,12,12,15,19,23], blade=[34,42,50,54,54,54,48,42,38], cancel=6, settle=True, hands='near',
                      stand=dict(front=12, back=19, reach=.92), bend=dict(Spine=[-6,-20,-26,-22,-16,-16,-10,-4,0])),
    # Folds over the wound, then goes down on his back with the hammer beside him.
    'Death': dict(source='Great Sword Pack/two handed sword death', frames=FALL, head='free', dies=49,
                  blade=[34,22,-2,-14,-20,-18,-16,-6,20,80,130,158,170,172,172,172],
                  ground=['foot' if f<37 else 'body' for f in FALL]),
}

CHARACTER = dict(
    id='OrderIronclad',
    size=1.07*1.18,     # against Kage, who is 1.07
    rate=24,            # half of Kage's sheets, and close enough to him in motion
    smooth=('Idle','Walk','Run','Death'),       # everything else is stepped, so a blow lands as a pose
    snap=True,
    game='order_ironclad',
    out='ironclad-render',
    dest='Roster/OrderIronclad',
    manifest='order_ironclad_anims.json',
    clips=CLIPS,
    dress=('wardrobe','ArmorCostume'),
    weapon=dict(parts=p.WAR_HAMMER, hilt=(98,0), tip=(352,0)),
    portrait=(.06,-.002,.004),
    front=.56,
    paint=PAINT,
    px=.1055,
    head=[p.OX_HORN_BACK, p.OX_HORN_FRONT, p.CHEEK_GUARD, p.SHADOW_FACE, p.KABUTO_BOWL, p.SHIKORO, p.BROW_CORD, p.VISOR,
          p.LEAF_CREST, p.RING_CREST, p.GLOWING_EYE],
    throat=p.GORGET+p.RING_CLASP,
    trunk=dict(rows=5, lace=13, waist=(8.6,9.8,9.6), chest=(10.4,11.6,10.8), shoulders=(10,9.4,10)),
    shoulder=(-7.5,3),      # mm the shoulder joint moves forward and up, for the breadth of the armour
    skull=(-1,-4.5),        # the same for the helmet: he has no neck to speak of
    limbs=dict(thigh=p.HAKAMA_LEG, shin=p.SUNEATE, boot=p.ARMOURED_BOOT, sleeve=p.CLOTH_SLEEVE,
               forearm=p.KOTE+p.KOTE_CUFF, hand=p.GAUNTLET_FIST),
    sode=p.GREAT_SODE,
    sode_scale=1.12,
    # Back to front.
    hung=[
        dict(name='Point front', part=p.SKIRT_POINT, layer='cloth', angle=-60, root=(848,640), axis=(0,1), length=196, reach=8, drop=-7,
             push=.3, stiff=.3, links=5, leash=6),
        dict(name='Point back', part=p.SKIRT_POINT, layer='cloth', angle=-150, root=(848,640), axis=(0,1), length=196, reach=6, drop=-10,
             push=.6, stiff=.3, links=5, leash=6),
        dict(name='Skirt back', part=p.SKIRT_BACK, layer='cloth', angle=-125, root=(950,560), axis=(35,230), length=235, reach=8.5, drop=0,
             push=.8, flare=.3, thin=.85, stiff=.34, links=6, leash=6),
        dict(name='Tasset far', part=p.TASSET_BACK, layer='plate', angle=35, root=(950,556), axis=(62,117), length=134, thin=.6),
        dict(name='Tasset front', part=p.TASSET_BACK, layer='plate', angle=-10, root=(950,556), axis=(62,117), length=134, thin=.35),
        dict(name='Tasset side', part=p.TASSET_SIDE, layer='plate', angle=-72, root=(857,560), axis=(0,1), length=156, reach=8),
        dict(name='Tasset back', part=p.TASSET_BACK, layer='plate', angle=-128, root=(950,556), axis=(62,117), length=134, flare=.5, thin=.9),
    ],
    belt=dict(cords=p.ROPE_BELT, width=13, knot=p.ROPE_KNOT, drop=120, tassel=(p.TASSEL_SKIRT,p.TASSEL_HEAD)),
)
