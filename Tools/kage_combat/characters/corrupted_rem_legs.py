"""The legs of Corrupted Rem: full trousers gathered over the shin, the wrapped shins, the sandals.

The trousers are one print from the belt round the knee to the calf, on a net that hangs on the leg (corrupted_rem_net.py). There are three painted ones: the leg he stands on (side view), the one he
bends under him and the one he stretches out behind him (wide stance). A leg stretched ahead of him is the stretched one seen the other way round: the cloth sags under it. Which one is drawn says the
leg itself: how far its thigh is from upright and how far its knee is bent, with prints between them, so nothing jumps. corrupted_rem_prints.py makes the sheet out of this file.
"""
from math import atan2, cos, degrees, radians
import numpy as np
from characters.corrupted_rem_flat import JOINTS, Along, Fixed, lerp, rot
from characters.corrupted_rem_net import Net, ribs, unit

# A key of a leg: leg is the one it was painted on. taut: between these mm of its net nothing of it goes beyond the edge behind the thigh, where a loose corner would stand off it in another pose.
STRAIGHT_NEAR = dict(picture='side', tones=('ink', 'cloth'), leg='Right',
    outline=[(136,731),(150,712),(183,702),(211,684),(222,655),(240,628),(256,606),(270,613),(271,742),(262,755),(246,775),(240,786),(231,790),(222,796),(219,809),(197,813),(146,813),(136,800),(141,789),(126,763),(136,748)],
    under=[([(136,740),(146,700),(160,640),(180,560),(186,500),(196,440),(262,440),(272,500),(273,560),(271,640),(230,700)],'ink')],
    over=[([(196,702),(212,684),(222,655),(240,628),(259,611),(262,540),(256,470),(234,462),(226,540),(208,610),(186,668),(181,711)],'cloth'), ([(152,722),(170,686),(190,620),(206,540),(213,470),(203,466),(192,520),(174,580),(158,650),(146,706),(143,726)],'cloth')])
STRAIGHT_FAR = dict(picture='side', tones=('ink', 'coat'), leg='Left',
    outline=[(271,613),(278,672),(300,672),(300,645),(314,638),(318,700),(322,735),(327,761),(305,790),(304,807),(293,812),(248,813),(229,806),(232,792),(240,786),(250,770),(262,755),(271,742)],
    under=[([(238,440),(300,440),(312,552),(316,640),(318,700),(290,742),(271,742),(252,760),(244,700),(238,560)],'ink')],
    over=[([(291,684),(299,682),(300,655),(306,600),(304,540),(296,470),(286,462),(284,540),(284,610),(280,660),(274,726),(278,720)],'coat'), ([(246,720),(258,680),(270,610),(274,540),(272,466),(262,470),(258,540),(250,620),(244,670)],'coat')])
STRETCHED = dict(picture='wide', tones=('ink', 'cloth'), leg='Right',
    outline=[(1031,641),(1062,641),(1085,649),(1105,661),(1122,681),(1146,659),(1172,656),(1184,664),(1194,694),(1204,724),(1206,740),(1185,747),(1140,772),(1126,779),(1120,789),(1098,826),(1070,837),(1045,852),(1017,832),(1010,832),(998,844),(985,838),(970,834),(958,842),(956,828),(946,812),(932,803),(921,806),(919,802),(924,795),(913,770),(916,765),(946,753),(946,735),(950,718),(968,692),(984,673),(1004,656)],
    under=[([(968,694),(984,673),(1003,655),(1031,640),(1062,622),(1100,590),(1120,548),(1126,530),(1172,530),(1170,600),(1182,660),(1206,738),(1120,780),(1060,720)],'ink'), ([(919,800),(932,800),(950,812),(972,834),(960,838),(925,812)],'ink')],
    over=[([(1048,646),(1066,646),(1090,656),(1116,682),(1124,660),(1150,600),(1140,560),(1100,600),(1060,626)],'ink'),([(1082,636),(1104,646),(1120,662),(1134,630),(1152,590),(1152,548),(1138,545),(1116,585),(1096,612)],'cloth'), ([(1176,650),(1196,690),(1206,738),(1182,744)],'ink')])
BENT = dict(picture='wide', tones=('ink', 'cloth'), leg='Left', taut=(6,34),
    outline=[(1215,602),(1232,597),(1255,608),(1264,609),(1280,603),(1290,597),(1310,592),(1342,593),(1362,599),(1400,610),(1425,620),(1441,629),(1452,667),(1470,708),(1448,751),(1453,775),(1427,790),(1427,796),(1395,793),(1380,796),(1363,805),(1344,810),(1330,803),(1311,796),(1309,789),(1269,766),(1250,754),(1230,738),(1212,724),(1206,700)],
    under=[([(1269,755),(1309,755),(1318,770),(1312,794),(1268,768)],'ink'),([(1158,530),(1232,530),(1260,560),(1300,573),(1342,594),(1300,620),(1215,640),(1214,725),(1198,708),(1176,660),(1160,600)],'ink'), ([(1360,796),(1427,786),(1427,800),(1362,806)],'ink')],
    over=[([(1160,540),(1213,540),(1216,600),(1224,640),(1230,694),(1212,712),(1196,704),(1176,658),(1162,600)],'ink'), ([(1284,600),(1306,593),(1342,594),(1300,574),(1262,562),(1236,556),(1214,568),(1240,586)],'cloth')])
# The far panel of the coat, hanging down the far leg and lying on it when it is raised: it goes with the cloth under it. more: how far it stands out before that, mm.
FLAP_DOWN = dict(picture='side', tones=('ink', 'coat'), torn=True,
    outline=[(309,552),(322,590),(334,640),(345,684),(336,682),(326,664),(322,660),(327,690),(333,698),(339,726),(331,718),(327,722),(321,740),(316,735),(317,700),(313,640)],
    under=[([(284,440),(302,440),(312,552),(318,700),(312,640),(300,560)],'ink')], leg='Left', on=STRAIGHT_FAR, more=3.4)
FLAP_ON_THIGH = dict(picture='wide', tones=('ink', 'coat'),
    outline=[(1206,548),(1238,553),(1252,555),(1265,572),(1288,567),(1304,580),(1328,583),(1344,595),(1320,591),(1300,592),(1285,598),(1276,604),(1262,609),(1254,608),(1232,598),(1216,590),(1206,570)],
    under=[([(1196,534),(1238,534),(1240,556),(1204,560)],'ink')], leg='Left', on=BENT)

SHIN_NEAR = dict(picture='side', tones=('ink', 'wrap'),
    outline=[(144,800),(200,802),(196,812),(193,824),(186,838),(179,856),(173,872),(170,880),(168,886),(136,884),(139,866),(139,850),(143,835)],
    under=[([(146,812),(152,770),(192,770),(199,812)],'wrap'), ([(139,876),(168,876),(160,892),(145,892)],'ink')])
SHIN_FAR = dict(picture='side', tones=('ink', 'wrap'),
    outline=[(246,808),(294,808),(293,825),(290,850),(291,876),(259,882),(257,866),(255,850),(251,835),(247,826)],
    under=[([(247,812),(254,772),(290,772),(294,814)],'wrap'), ([(260,872),(291,870),(283,888),(267,888)],'ink')])
SHIN_BEHIND = dict(picture='wide', tones=('ink', 'wrap'),
    outline=[(922,808),(932,803),(945,810),(956,826),(962,838),(954,846),(935,862),(922,874),(920,882),(910,892),(895,880),(880,879),(883,868),(893,852),(903,838),(917,818)],
    under=[([(918,818),(936,770),(985,790),(962,842),(955,846)],'wrap'), ([(889,872),(899,860),(917,870),(905,889),(894,891)],'ink')])
SHIN_AHEAD = dict(picture='wide', tones=('ink', 'wrap'),
    outline=[(1363,804),(1384,794),(1427,790),(1426,806),(1422,812),(1419,840),(1419,858),(1421,870),(1400,878),(1384,880),(1383,870),(1380,864),(1378,842),(1372,824),(1366,818)],
    under=[([(1364,806),(1376,764),(1422,764),(1427,792),(1426,800)],'wrap'), ([(1381,856),(1420,856),(1418,872),(1411,884),(1394,884),(1385,874)],'ink')])
FOOT_NEAR = dict(picture='side', tones=('ink', 'coat', 'linen'),
    outline=[(128,880),(150,880),(171,882),(172,898),(177,905),(184,920),(190,921),(205,930),(212,940),(208,950),(150,950),(110,946),(110,935),(117,933),(117,920),(122,910),(128,900)],
    at=(150,890))
FOOT_FAR = dict(picture='side', tones=('ink', 'coat', 'linen'),
    outline=[(253,884),(292,876),(299,888),(312,895),(332,913),(352,919),(363,929),(368,938),(362,946),(300,945),(245,944),(244,931),(248,927),(250,908),(256,904)],
    at=(277,886))
FOOT_AHEAD = dict(picture='wide', tones=('ink', 'coat', 'linen'),
    outline=[(1380,878),(1402,876),(1422,869),(1429,880),(1441,890),(1450,897),(1472,911),(1486,918),(1504,924),(1511,934),(1515,940),(1508,946),(1440,944),(1368,943),(1367,932),(1372,926),(1374,908),(1380,896)],
    at=(1402,884))
FOOT_TOWARD = dict(picture='wide', tones=('ink', 'coat', 'linen'),
    outline=[(877,876),(895,876),(914,890),(912,900),(907,902),(908,912),(912,926),(920,934),(920,940),(924,944),(922,952),(880,953),(845,951),(843,940),(845,928),(855,916),(862,900),(866,888)],
    at=(893,882))

STAMPS = {'shin near side':SHIN_NEAR, 'shin far side':SHIN_FAR, 'shin behind':SHIN_BEHIND, 'shin ahead':SHIN_AHEAD,
          'foot near side':FOOT_NEAR, 'foot far side':FOOT_FAR, 'foot ahead':FOOT_AHEAD, 'foot toward us':FOOT_TOWARD}
# The joints each was painted on.
STOOD = {'shin near side':('side','Right'), 'shin far side':('side','Left'), 'shin behind':('wide','Right'), 'shin ahead':('wide','Left'),
         'foot near side':('side','Right'), 'foot far side':('side','Left'), 'foot ahead':('wide','Left'), 'foot toward us':('wide','Right')}

PRINTS = {'leg near side|straight':STRAIGHT_NEAR, 'leg far side|straight':STRAIGHT_FAR, 'leg|stretched':STRETCHED, 'leg|bent':BENT, 'flap|straight':FLAP_DOWN, 'flap|bent':FLAP_ON_THIGH}

STEPS, LONG = (0.,10.,16.3,25.,31.,36.,41.,46.), 47.


def leg(waist, hip, knee, ankle, down):
    """The ribs of a leg: where each is on it, and the way down the leg there."""
    thigh, shin = unit(knee-hip), unit(ankle-knee)
    return [waist,hip,lerp(hip,knee,.3),lerp(hip,knee,.7),knee,lerp(knee,ankle,.22),lerp(knee,ankle,.5),lerp(knee,ankle,.74)], [down,unit(unit(down)+thigh*1.02),thigh,thigh,unit(thigh*1.02+shin),shin,shin,shin]


def waist_of(belt, hip, down):
    """Right over a hip, at the height of the belt."""
    d = unit(down)
    return hip+d*((belt-hip)@d)


def painted(key):
    J, s, down = JOINTS[key['picture']], key['leg'], np.array((0.,-1.))
    return (*leg(waist_of(J['belt'],J[s+'hip'],down),J[s+'hip'],J[s+'knee'],J[s+'ankle'],down),STEPS,LONG)


def slope(x, a, b):
    """0 at a, 1 at b, smooth between."""
    t = min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)


class Legs:
    def bends(self, side):
        """How a leg is held: which way its front looks in the picture, how far its thigh is swung behind him (to -1) or ahead (to 1), how far its knee is bent (0 to 1), by how many degrees, and how far
        the thigh is from straight down his hips and from straight down."""
        facing, (hip, knee, ankle) = self.facing(), (self.T[side+j] for j in ('hip','knee','ankle'))
        lean = lambda v: degrees(atan2(v[0],-v[1]))
        bend = (lean(knee-hip)-lean(ankle-knee)+180)%360-180
        if abs(bend)>22:
            facing = 1 if bend>0 else -1            # a knee bends one way only
        plumb = lean(knee-hip)*facing
        thigh = (plumb-self.T['hips_turn']*facing+180)%360-180
        way = plumb if abs(thigh)<abs(plumb)<100 else thigh
        return facing, -slope(-way,11,42) if way<0 else slope(way,16,62), slope(abs(bend),10,60), abs(bend), thigh, plumb

    def facing(self):
        """1: his hips look where the picture does, -1: he has turned round."""
        return 1 if cos(radians(self.A.get('hips_yaw',0)))>-.3 else -1

    def leg_parts(self):
        P, T = JOINTS, self.T
        for side,name,toes in (('Left','far side',1),('Right','near side',0)):
            hip, knee, ankle = (T[side+j] for j in ('hip','knee','ankle'))
            down = rot((0,-1),T['hips_turn'])
            facing, swing, bent, bend, thigh, _ = self.bends(side)
            self.trousers('leg '+name,leg(waist_of(T['belt'],hip,down)+unit(down),hip,knee,ankle,down),swing,bent,bend,thigh,facing)
            # ---- shin and sandal: those of the wide stance as soon as the leg is in it
            wide = 'ahead' if bent>.5 else 'behind' if swing<-.5 else None
            part = 'shin '+(wide or name)
            J, s = P[STOOD[part][0]], STOOD[part][1]
            self.lay('shin '+name+'|'+part,part,Along(*([K[a+'knee'],lerp(K[a+'knee'],K[a+'ankle'],.5),K[a+'ankle'],lerp(K[a+'knee'],K[a+'ankle'],1.2)] for K,a in ((J,s),(T,side)))))
            turned = float(self.A.get('toes',(0,0))[toes])
            part = 'foot toward us' if cos(radians(turned))<.6 else 'foot ahead' if wide else 'foot '+name
            J, s = P[STOOD[part][0]], STOOD[part][1]
            self.lay('foot '+name+'|'+part,part,Fixed(J[s+'ankle'],T[side+'ankle'],T[side+'foot_turn']))

    def trousers(self, name, line, swing, bent, bend, thigh, facing):
        """The ribs go over from one painted leg to another with the pose. The print is that of the nearest one: whole shapes, never a mixture."""
        straight, stretched, bow = (np.array(self.parts_of[part]['reach']) for part in (name+'|straight','leg|stretched','leg|bent'))
        if swing>0:
            stretched = stretched[:,::-1]
        wide = (straight*(1-abs(swing))+stretched*abs(swing))*(1-bent)+bow*bent
        # In the hollow of a knee there is only so much room.
        wide[4,0] = min(wide[4,0],6.4/max(.2,np.sin(radians(min(170,bend))/2)))
        # The fork of the trousers is right under the hip: the nearer the thigh comes to upright, the less of it hangs behind the thigh.
        if bent>0:
            up = np.sin(radians(min(90,max(0,thigh))))
            for rib,least,more in ((2,5.,4.6),(3,5.5,6.2),(4,5.5,8.3),(5,6.,9.9)):
                wide[rib,0] = min(wide[rib,0],least+more*up*up)
        # Around the outside of a hip bent far the cloth is tight, and on the inside there is no room.
        for c,far in ((0,thigh),(1,-thigh)):
            tight = slope(far,70,110)
            wide[1,c] = lerp(wide[1,c],min(wide[1,c],5.5),tight)
            wide[1,1-c] = min(wide[1,1-c],max(4.,7./max(.3,np.sin(radians(min(170,max(0,far)))/2))))
        back, front = ribs(*line,wide,facing)
        # Its top is under the belt, however far apart his hips are seen.
        ahead = rot((self.facing(),0),self.T['hips_turn'])
        for edge in (back,front):
            out = (edge[0]-self.T['belt'])@ahead
            edge[0] += ahead*(min(3.8,max(-6.2,out))-out)
        part = 'leg|bent' if bent>.5 else 'leg|stretched' if abs(swing)>.5 else name+'|straight'
        if part=='leg|stretched' and swing>0:
            back, front = front, back
        net = Net(STEPS,back,front,near=[.9,.9,.9,.9,.6,.3,.1,0])
        self.lay(name+'|'+part,part,net)
        if name=='leg far side' and part=='leg|bent':
            self.lay('flap','flap|bent',net)
        elif name=='leg far side':
            # A strong wind blows it flat against the leg.
            out = self.parts_of['flap|straight']['more']*(1-.8*slope(self.wind,.6,1.3))*(1+.18*np.sin(self.beat(.21)-np.arange(len(STEPS))*.7))
            wide = np.stack([wide[:,0],wide[:,1]+out],1)
            self.lay('coat far','flap|straight',Net(STEPS,*ribs(*line,wide,facing)))
