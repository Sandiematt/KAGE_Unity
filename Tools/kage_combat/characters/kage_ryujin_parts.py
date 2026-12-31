"""Ryujin, the dragon trident (SAN-325), in Kage's hands, after docs/reference/final-act-weapons/08-ryujin.png. 49 mm to the metre.

A long shaft in violet braid from a gold butt to a gold collar, and out of the collar a white dragon's head that carries three points: a straight one of
gold and ivory, and two violet horns that bend round it. +X from his right fist, which holds the shaft by its butt, to the middle point. The outlines are written in
the pixels of the owner's picture (at). The lightning between the horns is not part of the model: it belongs to a blow that landed (VFX/Weapons/RyujinFx.cs).

Clip field read here, beside those of kage_heavy_parts.py:
  lead    mm from his right fist to the place on the braid where the left one holds. One value, or one per exposure. Where the arm can't reach it, it takes the
          nearest place that it can. This is the slide of the weapon: the right hand never moves on the butt (kage_mizuchi.py runs the shaft through it)
"""
from math import cos, radians, sin, tau
from mathutils import Vector as V
from characters.kage_heavy_parts import FIST, HeavyCostume
from characters.kage_weapons_parts import KageWeaponCostume
from costume import X, Y, Z
from parts import Solid, radial

BUTT, TIP = -6.4, 68.9          # mm from the right fist to either end: the middle point is 1.40 m out
R = 1.3                         # of the braid
PALM = 3.1                      # mm from his wrist to the middle of the drawn glove
NEAREST, FURTHEST = 8.5, 35     # mm from fist to fist: on the braid, and clear of the collar

# The picture: its butt, and the way from there to the middle point
_BUTT, _LONG = (56,1206), 1650.
_ALONG = (1160/_LONG,-1173/_LONG)
MM = (TIP-BUTT)/_LONG


def at(*pixels):
    """Places in the picture as (mm along the shaft from his fist, mm to the side of the upper horn)."""
    return [(BUTT+((x-_BUTT[0])*_ALONG[0]+(y-_BUTT[1])*_ALONG[1])*MM, ((x-_BUTT[0])*_ALONG[1]-(y-_BUTT[1])*_ALONG[0])*MM) for x,y in pixels]


HORN = at((800,292),(780,264),(791,236),(788,216),(771,211),(832,152),(896,112),(960,90),(1028,76),(975,117),(925,152),(896,182),(886,200),(862,206),(847,232),(843,260),(858,290))
HORN_DARK = at((1010,85),(960,106),(906,146),(872,180),(884,197),(856,207),(840,238),(838,272),(824,254),(832,206),(850,178),(900,135),(960,100))
HORN_LIT = at((1000,86),(930,102),(880,128),(812,186),(838,184),(884,152),(934,116))
POINT = at((1216,32),(1100,106),(1012,181),(1024,194),(1006,224),(984,250),(962,268),(958,254),(951,280),(934,293),(911,299),(922,330),(946,356),(982,354),(984,335),(1000,300),
           (1030,262),(1062,234),(1086,232),(1100,212),(1160,120))
POINT_GOLD = at((1210,40),(1152,118),(1086,228),(1062,228),(1028,257),(996,297),(979,334),(976,348),(950,338),(962,316),(1008,270),(1054,214),(1092,164))
POINT_HOOK = at((957,262),(949,284),(932,297),(914,302),(924,326),(934,310),(950,298))
LOW = at((1000,404),(1040,405),(1076,396),(1100,372),(1105,352),(1152,318),(1185,262),(1209,202),(1207,262),(1190,325),(1160,380),(1126,424),(1107,444),(1098,424),(1070,424),(1050,436),(1034,459),
         (1025,440),(1000,434))
LOW_DARK = at((1004,424),(1028,438),(1038,450),(1050,430),(1070,418),(1100,418),(1109,436),(1140,400),(1122,384),(1106,404),(1064,412),(1030,416))
LOW_LIT = at((1204,222),(1186,276),(1156,326),(1120,362),(1128,376),(1164,338),(1192,290))
CUFF = at((1002,402),(1048,403),(1055,414),(1042,426),(1002,424))
MANE = at((880,400),(838,436),(806,486),(790,478),(772,452),(766,428),(742,430),(754,396),(780,372),(740,368),(778,354),(808,354),(790,330),(792,306),(830,316),(856,344),(884,372))
MANE_LIT = at((800,470),(780,446),(770,414),(784,388),(806,374),(796,404),(798,440),(812,462))
SCALES = at((866,390),(842,412),(828,446),(808,472),(792,452),(790,420),(802,394),(830,384))
SKULL = at((1006,397),(1013,410),(1008,430),(994,436),(972,433),(950,428),(930,420),(908,424),(880,433),(888,418),(860,414),(878,401),(862,388),(882,381),(850,374),(832,358),(818,328),(838,334),(872,350),
           (900,352),(901,322),(924,342),(928,330),(946,352),(962,364),(974,382),(970,393),(986,403))
SKULL_LOW = at((1004,424),(994,433),(972,430),(950,425),(930,417),(908,420),(890,418),(912,404),(944,410),(974,420),(990,418))
SKULL_TOP = at((900,330),(920,350),(938,362),(954,384),(944,390),(930,376),(906,364),(886,362),(900,352))
MAW = at((906,416),(1000,430),(990,444),(964,454),(944,452),(922,436))
JAW = at((872,434),(906,424),(924,426),(942,452),(958,460),(972,446),(968,468),(956,482),(946,496),(942,476),(926,469),(914,470),(928,458),(912,446),(894,440))
FANGS = [at((960,430),(974,432),(966,452)), at((984,432),(996,433),(986,450))]
EYE = at((916,371),(930,377),(941,392),(925,391))
NOSE = at((984,404),(998,408),(1000,420),(990,416))
FIN = at((776,500),(800,488),(832,470),(850,440),(880,431),(866,454),(862,478),(854,494),(840,480),(822,486),(820,512),(790,514),(768,528))
PETAL = at((735,446),(752,458),(770,456),(778,444),(792,470),(788,498),(764,508),(742,496),(746,472))
# Along a path, with its half thickness in pixels
ANTLERS = [[(904,348,12),(870,326,17),(846,304,17),(812,290,16),(782,288,14),(764,274,12),(758,254,8),(776,230,1)], [(856,300,13),(834,280,13),(816,262,11),(810,242,7),(823,220,1)],
           [(892,320,10),(872,298,11),(866,278,8),(880,256,1)]]
WHISKER = [(940,408,6),(912,408,7),(890,393,7),(860,381,7),(822,380,7),(800,366,7),(786,342,7),(764,322,7),(732,315,6),(696,326,5),(670,316,1)]


def dragon_trident():
    w = Solid()
    # the shaft: a gold butt with its knob, the braid in slanting turns, a gold collar of two rings
    w.profile(V(),Y,Z,[(BUTT,.35,.35),(BUTT+.3,1.05,1.05),(BUTT+1.2,1.2,1.2),(BUTT+1.5,1.75,1.75),(BUTT+2.2,2.0,2.0),(BUTT+3.6,1.45,1.45),(BUTT+3.8,1.8,1.8),(BUTT+4.5,1.8,1.8),(BUTT+4.7,1.3,1.3)],
              ['ryugoldlit','ryugold','ryugolddark','ryugold','ryugoldlit','ryugolddark','ryugoldlit','ryugold'],n=14)
    collar = at((716,556))[0][0]
    w.profile(V(),Y,Z,[(BUTT+4.4,R-.12,R-.12),(collar,R-.12,R-.12)],['ryubraiddark'],n=14)
    turns, start = 26, BUTT+4.8
    step = (collar-start)/turns
    for i in range(turns):
        x = start+step*i
        slant = lambda k,r: [V((x+k+.62*sin(tau*j/14),r*cos(tau*j/14),r*sin(tau*j/14))) for j in range(14)]
        w.loft([slant(.1,R-.14),slant(.32,R+.1),slant(step-.32,R+.1),slant(step-.1,R-.14)],lambda a,j: 'ryubraidlit' if j in (2,3,4) else 'ryubraid')
    w.profile(V(),Y,Z,[(collar-.4,1.5,1.5),(collar-.2,2.1,2.1),(collar+1.0,2.1,2.1),(collar+1.3,1.55,1.55),(collar+3.2,1.75,1.75),(collar+3.5,2.6,2.6),(collar+4.9,2.6,2.6),(collar+5.3,1.9,1.9),(collar+8.6,2.5,2.5)],
              ['ryugoldlit','ryugold','ryugolddark','ryugold','ryugoldlit','ryugold','ryugolddark','ryugold'],n=16)

    def flat(points, half, paint, shift=0.):
        """A piece in the plane of the fork, as thick on the one side as on the other."""
        w.loft([[V((x,y,z)) for x,z in points] for y in (shift-half,shift+half)],lambda i,j: paint)

    def laid(points, low, high, paint):
        """A lighter or darker field on both faces of a piece: it begins inside it, so it has no line round it."""
        for d in (-1,1):
            w.loft([[V((x,d*y,z)) for x,z in points] for y in (low,high)],lambda i,j: paint)

    def strand(path, y, paint, high=None):
        """A horn or a whisker on either side of the head."""
        places = at(*[(x,z) for x,z,_ in path])
        for d in (-1,1):
            n = len(path)
            w.cord([V((p,d*(y+(0 if high is None else (high-y)*i/(n-1))),z)) for i,(p,z) in enumerate(places)],[max(.05,r*MM) for _,_,r in path],paint,n=8)

    # the three points
    flat(HORN,.55,'ryuviolet')
    laid(HORN_DARK,.45,.6,'ryudark')
    laid(HORN_LIT,.45,.62,'ryusheen')
    flat(POINT,.8,'ryuivory')
    laid(POINT_GOLD,.7,.86,'ryugold')
    laid(POINT_HOOK,.7,.88,'ryugoldlit')
    flat(LOW,.55,'ryuviolet')
    laid(LOW_DARK,.45,.6,'ryudark')
    laid(LOW_LIT,.45,.62,'ryusheen')
    flat(CUFF,.85,'ryugoldlit')
    # the neck: a violet mane, white scales in three rows down its side, two leaves of the collar
    flat(MANE,1.5,'ryudark')
    laid(MANE_LIT,1.4,1.58,'ryuviolet')
    flat(SCALES,1.95,'ryuivory')
    for row in (((800,402),(818,410),(838,404)), ((796,424),(812,432),(830,424)), ((800,448),(812,454),(822,444))):
        for d in (-1,1):
            w.cord([V((x,d*2.0,z)) for x,z in at(*row)],[.05,.16,.05],'ryushade',n=5)
    flat(PETAL,2.35,'ryugold')
    flat(FIN,1.35,'ryugold')
    laid(at((800,494),(836,474),(856,446),(850,474),(818,488)),1.25,1.45,'ryugoldlit')
    # the head: the maw behind, the jaw, the skull with its brow, nose and eye, the antlers and whiskers
    flat(MAW,1.35,'ryumaw')
    flat(JAW,1.75,'ryuivory')
    for fang in FANGS:
        flat(fang,1.9,'ryusheen')
    flat(SKULL,2.25,'ryuivory')
    laid(SKULL_LOW,2.15,2.34,'ryushade')
    laid(SKULL_TOP,2.15,2.4,'ryusheen')
    laid(NOSE,2.15,2.42,'ryumaw')
    laid(at((908,364),(934,372),(948,396),(924,396)),2.15,2.42,'ryumaw')
    laid(EYE,2.3,2.6,'ryueye')
    for i,path in enumerate(ANTLERS):
        strand(path,1.7-.4*i,'ryugoldlit' if i!=1 else 'ryugold',3.2-.5*i)
    strand(WHISKER,2.5,'ryugold',3.4)
    return w


class Ryujin(HeavyCostume):
    METAL = dict(ryugold=(224,164,44), ryugoldlit=(255,220,118), ryugolddark=(142,92,20), ryubraid=(104,36,158), ryubraidlit=(152,76,208), ryubraiddark=(44,14,74),
                 ryuviolet=(150,54,226), ryudark=(76,22,128), ryusheen=(248,236,255), ryuivory=(246,234,208), ryushade=(196,172,134), ryumaw=(58,16,78), ryueye=(222,120,255))
    UNLIT = ('ryueye',)

    def way(self, held, slide=0):
        """In the air (air=True) the fork may point below the deck line of its strip: physics gives the height."""
        if self.aloft():
            return radial(-radians(held.yaw))*cos(radians(held.aim))+Z*sin(radians(held.aim))
        return super().way(held,slide)

    def take(self, frame):
        """The left hand goes where the clip's lead has it on the braid, or as near to that as his arm gets."""
        super().take(frame)
        held = self.held[0]
        if held.at!='hand' or not held.solid or self.clip.get('lead') is None:
            return
        lead = self.at_exposure('lead',20,frame)
        blade, right = self.way(held), self.grip('Right')
        shoulder, elbow, wrist = (super(KageWeaponCostume,self).position('Left'+n) for n in ('Arm','ForeArm','Hand'))
        reach = ((elbow-shoulder).length+(wrist-elbow).length+FIST)*.985
        gap = lambda d: (right+blade*d-shoulder).length
        spots = sorted((NEAREST+.25*i for i in range(int((FURTHEST-NEAREST)*4)+1)),key=lambda d:abs(d-lead))
        spot = next((d for d in spots if gap(d)<=reach),min(spots,key=gap))
        spec = held.spec
        held.spec = dict(spec,hold=(spot,spot+.01))
        super().take(frame)
        held.spec = spec
        if not self.moved:
            return
        # The braid goes through the middle of his glove as it is drawn, not through a place in line with his forearm.
        shoulder, joint, hand = (self.moved['Left'+n] for n in ('Arm','ForeArm','Hand'))
        target, elbow, wrist = right+blade*spot, joint, hand
        lengths = (shoulder-joint).length, (hand-joint).length
        if not isinstance(self.clip.get('hands'),list):
            # Both hands from first to last: a shaft his arm can't quite reach draws the shoulder on, and does not slip out of the hand (LET_GO in kage_heavy_parts.py).
            self.on = 1
            lean = (target-shoulder).normalized()*max(0,(target-shoulder).length-reach+.3)
            shoulder, joint, elbow = shoulder+lean, joint+lean, elbow+lean
        for _ in range(24):         # by halves: on a folded arm the glove swings with the wrist, and full steps go to and fro
            wrist = wrist.lerp(target-self.glove(elbow,wrist),.5)
            elbow = self.bent(shoulder,joint,wrist,*lengths)
        self.moved = {'LeftArm':shoulder,'LeftForeArm':joint.lerp(elbow,self.on),'LeftHand':hand.lerp(wrist,self.on)}

    def glove(self, elbow, wrist):
        """From his left wrist to the middle of the glove as dynamics.py draws it: flat in the picture, along hand and forearm (Polearm.palm in kage_mizuchi_parts.py)."""
        along, fore = self.rig.matrix_world.to_3x3()@self.bone('LeftHand').vector, wrist-elbow
        along.x = fore.x = 0
        along = along.normalized()*min(1,along.length*200) if along.length>1e-5 else -Z
        return (along+(fore.normalized() if fore.length>1 else -Z)*.6).normalized()*PALM
