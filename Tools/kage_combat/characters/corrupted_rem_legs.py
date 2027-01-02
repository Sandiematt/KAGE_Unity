"""The legs of Corrupted Rem: full trousers gathered over the shin, the wrapped shins, the sandals.

The trousers are one print from the belt round the knee to the calf, on a net that hangs on the leg (corrupted_rem_net.py). There are three painted ones: the leg he stands on (side view), the one he
bends under him and the one he stretches out behind him (wide stance). A leg stretched ahead of him is the stretched one seen the other way round: the cloth sags under it. Which one is drawn says the
leg itself: how far its thigh is from upright and how far its knee is bent, with prints between them, so nothing jumps. corrupted_rem_prints.py makes the sheet out of this file.
"""
from math import atan2, cos, degrees, radians
import numpy as np
from characters.corrupted_rem_flat import JOINTS, REST, Along, Fixed, lerp, place, rot, two
from characters.corrupted_rem_net import Net, across, ribs, unit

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
    over=[([(1160,540),(1213,540),(1216,600),(1224,640),(1230,694),(1212,712),(1196,704),(1176,658),(1162,600)],'ink'),([(1167,566),(1180,552),(1189,600),(1183,652),(1172,634)],'cloth'),([(1192,552),(1208,556),(1215,640),(1211,702),(1194,684),(1198,612)],'cloth'), ([(1284,600),(1306,593),(1342,594),(1300,574),(1262,562),(1236,556),(1214,568),(1240,586)],'cloth')])
# The far panel of the coat, hanging down the far leg and lying on it when it is raised: it goes with the cloth under it. more: it stands out before that (OUT).
FLAP_DOWN = dict(picture='side', tones=('ink', 'coat'), torn=True,
    outline=[(309,552),(322,590),(334,640),(345,684),(336,682),(326,664),(322,660),(327,690),(333,698),(339,726),(331,718),(327,722),(321,740),(316,735),(317,700),(313,640)],
    under=[([(284,440),(302,440),(312,552),(318,700),(312,640),(300,560)],'ink')], leg='Left', on=STRAIGHT_FAR, more=True)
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

def mirrored(key, twice, **more):
    """The other one of a pair in a picture that is the same on both sides of an upright line (twice: twice the place of that line). Traced where it is painted itself."""
    turn = lambda points: [(twice-x,y) for x,y in points]
    out = {**key,'outline':turn(key['outline']),**{k:[(turn(points),tone) for points,tone in key[k]] for k in ('under','over') if k in key},**more}
    for k in ('at','knee'):
        if k in key:
            out[k] = (twice-key[k][0],key[k][1])
    if 'line' in key:
        out['line'] = turn(key['line'])
    return out


# He stands square to us, or with his back to us.
FRONT_RIGHT = dict(picture='front', tones=('ink','cloth'), seen=dict(cloth=(68,58,70)), leg='Right', knee=(415,985),
    outline=[(452,640),(470,600),(512,600),(512,893),(505,960),(496,1050),(501,1110),(488,1132),(462,1161),(466,1182),(452,1194),(430,1206),(342,1204),(322,1195),(304,1172),(315,1147),(298,1127),(283,1105),(296,1058),(300,1040),(312,1010),(330,970),(360,900),(396,838),(430,760)],
    under=[([(400,590),(515,590),(515,700),(430,760),(396,838),(360,900),(380,700)],'ink')],
    over=[([(500,590),(514,590),(514,893),(508,893),(498,858),(444,876),(470,780),(490,700)],'ink')])
FRONT_LEFT = mirrored(FRONT_RIGHT,1025,leg='Left')
BACK_LEFT = dict(picture='back', tones=('ink','cloth'), leg='Left',
    outline=[(668,470),(671,560),(671,776),(664,784),(657,789),(657,796),(650,803),(602,803),(588,788),(594,770),(568,745),(575,712),(580,680),(586,640),(596,560),(612,470)],
    under=[([(610,430),(672,430),(671,700),(580,700),(590,560)],'ink')],
    over=[([(614,430),(672,430),(672,616),(664,640),(659,700),(650,702),(577,702),(582,670),(590,600),(600,530)],'ink'),([(628,460),(648,460),(642,600),(630,700),(606,703),(616,580)],'cloth')])
BACK_RIGHT = mirrored(BACK_LEFT,1342,leg='Right')
FOOT_AWAY_LEFT = dict(picture='back', tones=('ink','coat','linen'),
    outline=[(607,884),(612,878),(640,878),(643,884),(641,900),(645,915),(648,932),(649,943),(615,945),(579,943),(579,933),(585,923),(597,915),(604,906),(610,896)],
    at=(627,886))
FOOT_AWAY_RIGHT = mirrored(FOOT_AWAY_LEFT,1335)

STAMPS = {'shin near side':SHIN_NEAR, 'shin far side':SHIN_FAR, 'shin behind':SHIN_BEHIND, 'shin ahead':SHIN_AHEAD,
          'foot near side':FOOT_NEAR, 'foot far side':FOOT_FAR, 'foot ahead':FOOT_AHEAD, 'foot toward us':FOOT_TOWARD, 'foot away Right':FOOT_AWAY_RIGHT, 'foot away Left':FOOT_AWAY_LEFT}
# The joints each was painted on.
STOOD = {'shin near side':('side','Right'), 'shin far side':('side','Left'), 'shin behind':('wide','Right'), 'shin ahead':('wide','Left'),
         'foot near side':('side','Right'), 'foot far side':('side','Left'), 'foot ahead':('wide','Left'), 'foot toward us':('wide','Right'), 'foot away Right':('back','Right'), 'foot away Left':('back','Left')}

PRINTS = {'leg near side|straight':STRAIGHT_NEAR, 'leg far side|straight':STRAIGHT_FAR, 'leg|stretched':STRETCHED, 'leg|bent':BENT, 'flap|straight':FLAP_DOWN, 'flap|bent':FLAP_ON_THIGH,
          'leg|front Right':FRONT_RIGHT, 'leg|front Left':FRONT_LEFT, 'leg|back Right':BACK_RIGHT, 'leg|back Left':BACK_LEFT}
PLAIN = {'seat':'ink'}          # a patch of one paint

OUT = (0.,.6,1.8,3.2,3.4,3.4,3.4,3.4)          # how far the far flap stands out before the leg, at each rib, mm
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
    knee = place(key['picture'],*key['knee']) if 'knee' in key else J[s+'knee']
    return (*leg(waist_of(J['belt'],J[s+'hip'],down),J[s+'hip'],knee,J[s+'ankle'],down),STEPS,LONG)


GIVES = 28.          # degrees the knee of a runner is bent at least, as he comes down on it


def slope(x, a, b):
    """0 at a, 1 at b, smooth between."""
    t = min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)


class OnDeck:
    """A net of cloth that does not go into the deck: what would be lower lies on it."""
    LEAST, SOFT = .5, 3.4          # mm over the deck: where it lies, and from where on it is gathered up

    def __init__(self, net):
        self.net = net

    def __call__(self, p, spot=None):
        q = self.net(p)
        low = q[:,1]<self.SOFT
        q[low,1] = self.LEAST+(self.SOFT-self.LEAST)*np.exp((q[low,1]-self.SOFT)/(self.SOFT-self.LEAST))
        return q


def straight_down(edge, other, most, least):
    """From his belt to the middle of the thigh the front of his trousers is nearly one line: no hip stands out ahead of the belly, and no waist is like a stalk. most: mm each of the two ribs between may
    stand out of it. least: mm they may lie behind it."""
    way = unit(edge[3]-edge[0])
    out = across(way)
    out = out if (edge[3]-other[3])@out>0 else -out
    for rib,far in zip((1,2),most):
        off = (edge[rib]-edge[0])@out
        edge[rib] += out*(min(far,max(-least,off))-off)


def hip_offsets():
    """How far each hip is drawn from the rig's, mm ahead and up, at the turns of his hips that the pictures show. Turned over, his left is where his right was."""
    own = {n:{s:JOINTS[n][s+'hip']-REST[n]['J'][s+'UpLeg'] for s in ('Right','Left')} for n in ('side','wide','front','back')}
    over = {s:own['side'][o]*(-1,1) for s,o in (('Right','Left'),('Left','Right'))}
    keys = [(-180,over),(-90,own['back']),(-20,own['side']),(43,own['side']),(52,own['wide']),(90,own['front']),(146,over),(180,over)]
    return {s:([k for k,_ in keys],np.array([o[s]-own['side'][s] for _,o in keys])) for s in ('Right','Left')}


OFFSETS = hip_offsets()


class Legs:
    def leg_joints(self, side):
        """Hip, knee and ankle of a leg as it is drawn at this turn of his hips."""
        yaws, off = OFFSETS[side]
        yaw = (self.A.get('hips_yaw',0)+180)%360-180
        moved = rot([np.interp(yaw,yaws,off[:,i]) for i in (0,1)],self.T['hips_turn'])
        hip, knee, ankle = self.T[side+'hip']+moved, self.T[side+'knee']+moved*.5, self.T[side+'ankle']
        if self.runs():          # a runner comes down on a knee that gives: it is never locked, and does not snap straight in one drawing
            way = ankle-hip
            gives = GIVES*slope(degrees(atan2(way[0]*self.facing(),-way[1])),-12,26)          # the one ahead of him: the one that pushes him off is stretched
            long = [np.hypot(*(knee-hip)),np.hypot(*(ankle-knee))]
            grow = max(1,np.hypot(*way)/cos(radians(gives)/2)/sum(long))
            knee = two(hip,ankle,long[0]*grow,long[1]*grow,knee+rot((self.facing()*4,0),self.T['hips_turn']))
        return hip, knee, ankle

    def bends(self, side):
        """How a leg is held: which way its front looks in the picture, how far its thigh is swung behind him (to -1) or ahead (to 1), how far its knee is bent (0 to 1), by how many degrees, and how far
        the thigh is from straight down his hips and from straight down."""
        facing, (hip, knee, ankle) = self.facing(), self.leg_joints(side)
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
        turned = min(1,max(0,(abs((self.A.get('hips_yaw',0)+180)%360-180)-85)/80))
        return 1 if self.wear('facing',{'ahead':1-turned,'round':turned})=='ahead' else -1

    # ---- which print ----
    def wear(self, what, weights, keep=.35):
        """The print that weighs most, but the one worn last stays until another weighs clearly more: in a hold nothing flickers, and a change falls where the pose itself changes. weights: {print: 0 to 1}.
        What was worn is kept in the snapshots beside the chains, and drawings read it there."""
        if not hasattr(self,'worn'):
            self.worn = {}
        self.wearing = getattr(self,'wearing',{})
        tween = getattr(self,'tween',None)
        told = (tween[0 if tween[2]<.5 else 1] if tween else self.fields or {}).get('worn',{}).get(what)
        if told not in weights:
            best, last = max(weights,key=weights.get), self.worn.get(what)
            told = last if last in weights and weights[last]>weights[best]-keep else best
            if not tween:
                self.worn[what] = told
        self.wearing[what] = told
        return told

    def snapshot(self):
        return dict(super().snapshot(),worn=dict(self.worn))

    def reset(self):
        super().reset()
        self.worn = {}

    def view(self):
        """'front' or 'back' when his hips stand square to us."""
        yaw = (self.A.get('hips_yaw',0)+180)%360-180
        front, back = (max(0,1-abs(yaw-at)/56) for at in (90,-90))
        seen = self.wear('view',{'front':front,'back':back,'':1-max(front,back)},.25)
        return seen or None

    def leg_parts(self):
        P, T = JOINTS, self.T
        self.hips_of = []
        for side,name,toes in (('Left','far side',1),('Right','near side',0)):
            hip, knee, ankle = self.leg_joints(side)
            now = {'hip':hip,'knee':knee,'ankle':ankle}
            down = rot((0,-1),T['hips_turn'])
            facing, swing, bent, bend, thigh, _ = self.bends(side)
            self.trousers('leg '+name,leg(waist_of(T['belt'],hip,down)+unit(down),hip,knee,ankle,down),swing,bent,bend,thigh,facing,side)
            # ---- shin and sandal: those of the wide stance as soon as the leg is in it
            wide = {'bent':'ahead','behind':'behind'}.get(self.wearing.get('leg '+name))
            part = 'shin '+(wide or name)
            J, s = P[STOOD[part][0]], STOOD[part][1]
            self.lay('shin '+name+'|'+part,part,Along(*([K[a+'knee'],lerp(K[a+'knee'],K[a+'ankle'],.5),K[a+'ankle'],lerp(K[a+'knee'],K[a+'ankle'],1.2)] for K,a in ((J,s),(now,'')))))
            turned = float(self.A.get('toes',(0,0))[toes])
            part = 'foot '+('ahead' if wide else name) if cos(radians(turned))>=.6 else 'foot toward us' if np.sin(radians(turned))>0 else 'foot away '+side
            own = self.parts_of[part]['at'] if 'away' in part else P[STOOD[part][0]][STOOD[part][1]+'ankle']
            self.lay('foot '+name+'|'+part,part,Fixed(own,ankle+rot((0,own[1]-P['side'][side+'ankle'][1]),T[side+'foot_turn']),T[side+'foot_turn']))

        # Between his belt and his thighs, where the coat flies off them.
        belt, ahead = T['belt'], rot((self.facing(),0),T['hips_turn'])
        behind, before = (sorted(edges,key=lambda p: (p-belt)@ahead) for edges in zip(*self.hips_of)) if self.hips_of else ((),())
        down = rot((0,-1),T['hips_turn'])
        if isinstance(self.fields,dict):
            self.fields['worn'] = dict(self.wearing)          # for the quick view
        self.lay('seat','seat',Net((0.,10.),[belt-ahead*5.6+down*.6,behind[0]],[belt+ahead*3.8+down*.6,before[-1]]))

    def steps(self):
        """A loop of his in which his legs pass each other."""
        return bool(self.clip.get('loop')) and 'period' in self.clip

    def walks(self):
        """And slowly."""
        return self.steps() and self.paint_wind()<1

    def runs(self):
        return self.steps() and not self.walks()

    def trousers(self, name, line, swing, bent, bend, thigh, facing, side):
        """The ribs go over from one painted leg to another with the pose. The print is that of the nearest one: whole shapes, never a mixture."""
        straight, stretched, bow = (np.array(self.parts_of[part]['reach']) for part in (name+'|straight','leg|stretched','leg|bent'))
        if swing>0:
            stretched = stretched[:,::-1]
        wide = (straight*(1-abs(swing))+stretched*abs(swing))*(1-bent)+bow*bent
        # In the hollow of a knee there is only so much room.
        wide[4,0] = min(wide[4,0],6.4/max(.2,np.sin(radians(min(170,bend))/2)))
        # The fork of the trousers is right under the hip: the nearer the thigh comes to upright, the less of it hangs behind the thigh.
        if bent>0:
            up = np.sin(radians(min(90,max(0,thigh)*1.17)))
            for rib,least,more in ((2,5.,4.6),(3,5.5,6.2),(4,5.5,8.3),(5,6.,9.9)):
                wide[rib,0] = min(wide[rib,0],least+more*up*up)
        # Crouched, thigh and calf part behind the knee: else he is a sack.
        deep = slope(bend,68,104)
        for rib,least in ((3,6.2),(4,4.2),(5,4.6)):
            wide[rib,0] = lerp(wide[rib,0],min(wide[rib,0],least),deep)
        # Around the outside of a hip bent far the cloth is tight, and on the inside there is no room.
        for c,far in ((0,thigh),(1,-thigh)):
            tight = slope(far,70,110)
            wide[1,c] = lerp(wide[1,c],min(wide[1,c],5.5),tight)
            wide[1,1-c] = min(wide[1,1-c],max(4.,7./max(.3,np.sin(radians(min(170,max(0,far)))/2))))
        weights = {'straight':(1-abs(swing))*(1-bent),'behind':max(0,-swing)*(1-bent),'ahead':max(0,swing)*(1-bent),'bent':bent}
        # He walks all the time, and there a change of print is a flash: one print for the whole of a step.
        # A straight and a bent leg are alike enough to wait; one stretched out behind him is not.
        alike = {max(weights,key=weights.get),getattr(self,'worn',{}).get(name)}<={'straight','bent'}
        worn = self.wear(name,{'straight':1.} if self.walks() else weights,.6 if alike else .35)
        view = self.view() if worn=='straight' else None
        if view:
            wide, facing = np.array(self.parts_of[f'leg|{view} {side}']['reach']), 1
        back, front = ribs(*line,wide,facing)
        # Its top is under the belt, however far apart his hips are seen.
        ahead = rot((self.facing(),0),self.T['hips_turn'])
        for edge in (back,front):
            out = (edge[0]-self.T['belt'])@ahead
            edge[0] += ahead*(min(3.8,max(-6.2,out))-out)
        # A leg that is swung out makes his outline there: it comes from the end of the belt on that side, and not from the middle.
        edge, end = (front,3.6) if swing>0 else (back,-5.8)
        edge[0] += ahead*(end-(edge[0]-self.T['belt'])@ahead)*min(1,abs(swing)*2)
        # The fork of the trousers hangs there only as far as the other leg is ahead of this one, and not under a leg that is kicked up.
        ways, *_, other = self.bends('Left' if side=='Right' else 'Right')
        other *= ways*facing
        apart = slope(other-self.bends(side)[5],15,60)*(1-slope(other,71,76)*(1-slope(-self.bends(side)[5],20,38)))
        plain = front.copy()
        straight_down(plain,back,(2.2,1.6),1.2)
        straight_down(front,back,(2.2,lerp(1.6,5.2,max(0,-swing)*apart)),1.2)
        if other<-60:          # kicked up behind him: the leg he stands on has no seat to be round under
            round_ = back.copy()
            straight_down(back,front,(1.2,.8),1.2)
            back[:] = lerp(round_,back,slope(-other,60,84))
        down, along = rot((0,-1),self.T['hips_turn']), lambda v, way: (np.asarray(v)-self.T['belt'])@way
        if side=='Left':
            self.far_front = along(front,down), along(front,ahead)
        elif facing==self.facing():          # and it is never an outline of its own, ahead of the other leg
            deep, out = self.far_front
            for rib in (1,2):
                most = max(along(plain[rib],ahead),apart and np.interp(along(front[rib],down),np.maximum.accumulate(deep),out)-.2)
                front[rib] -= ahead*max(0,along(front[rib],ahead)-most)
        self.hips_of.append((back[2],front[2]) if self.facing()==facing else (front[2],back[2]))
        part = f'leg|{view} {side}' if view else {'bent':'leg|bent','straight':name+'|straight'}.get(worn,'leg|stretched')
        if worn=='ahead':
            back, front = front, back
        net = Net(STEPS,back,front,near=[.9,.9,.9,.9,.6,.3,.1,0])
        self.lay(name+'|'+part,part,net)
        if name=='leg far side' and part=='leg|bent':
            self.lay('flap','flap|bent',net)
        elif name=='leg far side' and not view and worn!='ahead':
            # A strong wind blows it flat against the leg.
            out = np.array(OUT)*(1-.8*slope(self.wind,.6,1.3))*(1-.8*max(0,swing))*(1+.18*np.sin(self.beat(.21)-np.arange(len(STEPS))*.7))
            self.lay('coat far','flap|straight',OnDeck(Net(STEPS,back,front+np.stack([unit(f-b) for b,f in zip(back,front)])*out[:,None])))
