"""The upper half of Corrupted Rem: the coat with its stiff collar and its lapels, the shoulder plate, the sleeves and their mouths, the wrapped forearms, the hands.

The trunk is bent from the belt to the neck. An arm is one line from the shoulder round the elbow to the wrist, and sleeve, mouth and forearm all lie along it: the forearm comes out between the two.
"""
from math import cos, radians, sin
import numpy as np
from characters.corrupted_rem_flat import JOINTS, PLACE, REST, Along, Bent, Held, Turned, ang, dense, frames, place, rot, round_joint, turn



def cap(x, y, r):
    """The round end of a forearm, under the hand: so a bent wrist has no corner."""
    ring = lambda r: [(x+r*cos(radians(a)),y+r*sin(radians(a))) for a in range(0,360,20)]
    return [(ring(r-2.2),'wrap'),(ring(r),'ink')]



def finger(points, r0, r1, line=2.):
    """A finger through points, px, r0 thick at its root and r1 at its tip, as polygons: its paint, and its ink round it."""
    p = dense(points,24)
    across = frames(p)[1]
    def shape(less):
        r = np.linspace(r0,r1,24)-less
        end = [p[-1]+rot((max(.2,r[-1]),0),ang(p[-1]-p[-2])+a) for a in (60,30,0,-30,-60)]
        return [tuple(q) for q in (*(p+across*r[:,None]),*end,*(p-across*r[:,None])[::-1])]
    return shape(line),shape(0.)


def claw(x, y, way, k):
    """The hand the claw of light sits on: spread and hooked, drawn to the measures of the painted open one. x, y: where its wrist begins, px; way: degrees its forearm points; k: px to a mm."""
    at = lambda q: tuple(np.array((x,y))+rot(q,way)*(k,-k))
    parts = []
    def bent(points, r0, r1):
        inner, outer = finger([at(q) for q in points],r0*k,r1*k)
        parts.extend([(outer,'ink'),(inner,'wrap')])
    bent([(3.3,1.5),(5.0,3.0),(6.5,3.1),(7.4,2.0)],.56,.20)
    bent([(3.8,1.0),(6.1,2.1),(7.9,1.6),(8.6,.2)],.60,.20)
    bent([(4.0,.2),(6.7,.6),(8.4,-.4),(8.7,-2.0)],.62,.20)
    bent([(3.7,-.7),(6.1,-1.1),(7.5,-2.3),(7.4,-3.9)],.60,.20)
    palm = [(-.4,1.1),(1.2,1.5),(2.9,2.15),(4.0,1.9),(4.6,.6),(4.3,-.8),(3.2,-1.6),(1.4,-1.5),(-.4,-1.1)]
    small = [(-.4,.92),(1.2,1.32),(2.85,1.95),(3.85,1.72),(4.4,.55),(4.1,-.7),(3.1,-1.42),(1.4,-1.32),(-.4,-.92)]
    parts.extend([([at(q) for q in palm],'ink'),([at(q) for q in small],'wrap'),([at(q) for q in ((.5,-1.3),(1.5,-.6),(3.0,-.75),(4.15,-.1),(4.1,-.9),(3.1,-1.5),(1.4,-1.4))],'ink')])
    for a,b in (((3.0,1.05),(4.3,1.3)),((3.1,.3),(4.5,.45))):
        parts.append((finger([at(a),at(((a[0]+b[0])/2,(a[1]+b[1])/2)),at(b)],.9,.9,0.)[1],'ink'))
    bent([(1.3,-.9),(2.5,-2.9),(4.0,-3.9),(5.6,-3.7)],.66,.22)
    return parts


PATTERNS = [
    dict(name='collar far', picture='side', tones=('ink', 'coat', 'linendeep'),
         outline=[(263.3,233.3),(284.2,245),(277.5,265),(274.2,265),(263.3,260),(253.3,248.3),(254.3,233.3)],
         under=[([(253.3,231.7),(265,233.3),(273.3,264.2),(256.7,255)],'ink')]),
    dict(name='trunk side', picture='side', tones=('ink', 'coat', 'coatlit', 'slate', 'linen', 'linendeep'),
         outline=[(204.2,206.7),(220,206.7),(240,211.7),(255.3,219.7),(254.3,245.8),(277.5,275),(275,264.2),(278.3,263.3),(286.7,278.3),(298,301.7),(297.5,316.7),(300.3,326.7),(300,336.7),(298.3,366.7),(297,396.7),(290,410),(286.7,450),(185,450),(184.2,440),(191.7,428.3),(184,391),(178,350),(172.5,306),(171,281),(175,263),(183,249.5),(200,230.8),(207.5,229.2)],
         # His side, which his arm hides in the picture: the vest with the shade of its armhole, its back edge, and folds that run to the belt.
         over=[([(168,278.3),(182,250),(228.3,250),(230,270),(226.7,333.3),(246.7,336.7),(261.7,345),(280.8,371.7),(280.8,400),(295,396.7),(288.3,416.7),(288.3,445),(186.7,440),(191.7,428.3),(183.3,391.7),(176.7,350),(171.7,306.7)],'coat'),
               ([(183,249),(185,251.5),(177.5,264),(173.5,281),(174.8,306),(180.3,350),(186.5,391),(195,428),(192,441),(186.7,440),(191.7,428.3),(182,391.7),(175,350),(169,306.7),(168,280),(173,262)],'ink'),
               ([(192,262),(212,253),(231,262),(240,292),(238,326),(222,356),(203,344),(217,328),(224,300),(214,276)],'ink'),
               ([(222,352),(236,372),(246,408),(243,428),(232,394)],'ink'),
               ([(288.3,444),(262,440),(220,404),(256,424),(286,420)],'ink'),
               ([(190,441),(198,424),(224,418),(210,430),(209,442)],'ink'),
               ([(183,330),(198,372),(204,410),(190,372)],'ink'),
               # the belt is a part of its own (corrupted_rem_coat.py)
               ([(184.2,440),(188,424),(290,424),(287,450),(185,450)],'ink')],
         line=[(236.7,440),(243.3,383.3),(246.7,316.7),(236.7,250),(230,220)], middle=[(283,440),(283,400),(277,370),(268,340),(260,310),(252,280),(247,255),(253,222)]),
    dict(name='mouth far', picture='side', tones=('ink',),
         outline=[(288.3,426.7),(293.3,415),(320,415),(333.3,435),(324.2,450),(288.3,446.7)],
         over=[([(288.3,428.3),(293.3,416.7),(320,415),(333,435.3),(324.2,450),(291.7,445)],'ink')]),
    dict(name='forearm far', picture='side', tones=('ink', 'wrap'),
         outline=[(293.3,446.7),(293.3,433.3),(300,426.7),(313.3,425),(320,430),(321.7,446.7),(324.2,460),(325.8,500),(303.3,500)],
         under=[([(293.3,446.7),(293.3,416.7),(303.3,405),(318.3,406.7),(321.7,446.7)],'ink'),
               *cap(315,491,10)]),
    dict(name='sleeve far', picture='side', tones=('ink', 'slate', 'linen'),
         outline=[(299.7,333.3),(305,358.3),(320,380),(333.3,397.5),(326.7,415),(330.3,431.7),(320,422.5),(308.3,419.7),(298.3,421.7),(290,427),(293.3,405),(290,402.5),(296.7,383.3)],
         # In the picture the chest covers it from here up to the shoulder. It comes out from there as soon as the arm swings ahead.
         under=[([(288,300),(291,330),(286,372),(281,330)],'ink'),([(276,316),(281,352),(282,388),(277,362)],'ink'),
                ([(282,280),(290,295),(292.5,314),(296.5,331),(296,352),(292,384),(283,389),(278,366),(274.5,338),(273,310),(275,288)],'slate'),
                ([(283,281),(270,267),(256,260.5),(249,266),(250.5,285),(262,306),(276,322)],'slate'),
                ([(282,274),(293,291),(295.5,313),(299.7,333.3),(296.7,383.3),(290,402.5),(293.3,405),(283.3,406.7),(275,370),(271.5,340),(270,309),(272,284)],'ink'),([(284,276),(271,262.5),(256,256),(245,263),(247,287),(259,309),(273,325)],'ink')]),
    dict(name='hand far side', picture='side', tones=('ink', 'wrap', 'linen', 'linendeep'),
         outline=[(311,500),(328,498),(338,508),(339,520),(346,537),(338,546),(337,556),(331,561),(330,567),(321,570),(316,563),(306,556),(305,545),(313,539),(311,520)]),
    dict(name='mouth side', picture='side', tones=('ink',),
         outline=[(213.3,433.3),(220,415),(250,393.3),(277.5,397.5),(280,415),(263.3,433.3),(236.7,443.7),(220,440)],
         over=[([(213.3,433.3),(220,415),(250,391.7),(277.5,396.7),(280,415),(263.3,433.3),(236.7,443.7),(220,440)],'ink')]),
    dict(name='hand near side', picture='side', tones=('ink', 'wrap', 'linen', 'linendeep'),
         outline=[(277,490),(306,489),(309,505),(314,520),(313,533),(312,540),(308,549),(298,552),(291,544),(284,541),(275,536),(272,529),(279,519),(276,505)]),
    dict(name='forearm side', picture='side', tones=('ink', 'wrap'),
         outline=[(243.3,440),(242.5,425),(248.3,410),(260,399.2),(275,396.7),(284.2,415),(288.3,433.3),(292.5,446.7),(300,466.7),(308.3,483.3),(311.7,500),(278.3,500),(268.3,480),(253.3,453.3)],
         under=[([(243.3,440),(242.5,423.3),(248.3,400),(263.3,380),(276.7,381.7),(284.2,415)],'wrap'),
               *cap(293,488,13)]),
    dict(name='sleeve side', picture='side', tones=('ink', 'slate', 'linen'),
         outline=[(175,346.7),(200,336.7),(220,333.3),(223.3,315),(226.7,283.3),(230.8,290),(251.7,310),(261.7,345),(281.3,370),(280.8,386.7),(278.3,398),(270.8,393),(261.7,391.3),(250.8,394.3),(241.7,401.7),(228.3,418.3),(214.7,435),(198.3,424.2),(190.8,424.2),(170.8,406.7),(177.5,380)],
         under=[([(180,347),(190,318),(196,290),(204,322),(198,341)],'ink'),([(178.5,347),(177.5,308),(184,275),(200,260),(220,265),(224,288),(221,331),(200,339)],'slate'),
                ([(175,350),(173.3,306.7),(180,270),(200,255),(226.7,261.7),(236.7,286.7),(226.7,333.3),(200,341.7)],'ink')]),
    dict(name='plate side', picture='side', tones=('ink', 'wood', 'wooddeep', 'rim', 'rimlit'), speck=26.0,
         outline=[(169.2,274.2),(171.7,266.7),(174.2,257.5),(183.3,249.2),(198.3,247.8),(215,250),(230.8,257.5),(231.7,267.5),(226.7,269.2),(227.5,283.3),(225,285.8),(225,304.2),(222,306.7),(221.7,326.7),(203.3,328.3),(183.3,332.5),(168.3,339.2),(155.8,348.7),(152.5,346.7),(158.3,323.3),(157.5,315),(163.7,300),(163.3,293.3)],
         line=[(198.3,248.3),(193.3,280),(190,316.7),(186.7,343.3)]),
    # ---- the wide stance: the chest open to us, the near arm bent back with the fist at the belt, the far one held out with an open hand
    dict(name='trunk wide', picture='wide', tones=('ink', 'coat', 'coatlit', 'slate', 'linen', 'linendeep'), speck=16.,
         outline=[(1150,316),(1165,315),(1186,319.5),(1203,329),(1200,342),(1223,342),(1251,356),(1249,365.5),(1262,368.5),(1270,369.5),(1288,367),(1286.5,374),(1280,395),(1274,418),(1264,441),(1262,467),(1252,474.5),
                  (1246.5,490),(1252,511),(1238,522),(1238,530),(1115,530),(1112,521),(1118,490),(1102,452),(1099,425),(1101,390),(1104,366),(1108,352),(1116,339),(1126,341),(1140,341.5),(1147,338),(1153,338)],
         paint=[([(1094,347),(1122,347),(1141,357),(1151,373),(1151,381),(1146,388),(1138,404),(1137.5,412),(1110,412),(1094,390)],'ink'),
                ([(1113,484),(1131,472),(1161,472),(1170,483),(1171,508),(1160,524),(1113,524)],'ink'),
                ([(1152,466),(1186,466),(1184,506),(1168,500),(1150,486),(1146,474)],'coat'),
                # behind plate and sleeve, and behind his fist: the cloth of his back
                ([(1094,350),(1126,350),(1126,446),(1094,446)],'ink'),
                ([(1111,356),(1120,350),(1139,359),(1147,375),(1143,388),(1134,402),(1134,412),(1130,430),(1120,441),(1107,449),(1104,425),(1106,390),(1109,370)],'coat'),([(1128,386),(1124,432),(1113,448),(1117,420)],'ink'),
                ([(1124,490),(1133,480),(1156,478),(1163,486),(1164,500),(1159,506),(1118.5,506),(1121,492)],'coat'),
                ([(1100,522),(1250,522),(1250,532),(1100,532)],'ink')],
         under=[([(1116,520),(1238,520),(1238,538),(1116,538)],'ink')],
         line=[(1186,536),(1188,473),(1190,409),(1192,346)], middle=[(1190,520),(1191,498),(1192,475),(1197,440),(1197,400),(1194,370),(1197,345),(1203,329)]),
    dict(name='plate wide', picture='wide', tones=('ink', 'wood', 'wooddeep', 'rim', 'rimlit'), speck=26.0,
         outline=[(1042,393),(1049,384.5),(1058,383),(1066,375),(1073,366.5),(1082,361.5),(1094,355.5),(1095.5,349),(1106,345.5),(1118,345),(1131,350),(1143,361),(1151,374),(1151,378),(1146.5,382.5),(1146,387),(1132,397),(1126,400),(1119,408.5),
                  (1112,411),(1101,423),(1097,422),(1088,411),(1075,403),(1060,400.5),(1047,403),(1042,398)],
         line=[(1140,362),(1120,372),(1095,388),(1060,394)]),
    dict(name='mouth near wide', picture='wide', tones=('ink',),
         outline=[(995,514),(1001,500),(1022,474),(1048,454),(1070,465),(1060,482),(1040,505),(1024,513),(1018,511.5)],
         over=[([(996,513),(1003,499),(1022,475),(1048,456),(1070,467),(1060,482),(1040,505),(1024,512.5),(1018,511.5)],'ink')]),
    dict(name='forearm near wide', picture='wide', tones=('ink', 'wrap'),
         outline=[(1037,461),(1050,457),(1062,462),(1073,471),(1085,479.5),(1100,487.5),(1113,487),(1122,482),(1124,521),(1112,519.5),(1100,517),(1085,511),(1065,508),(1050,505),(1036,504),(1029,495),(1028,480),(1031,467)],
         under=cap(1107,501,16.5)),
    dict(name='sleeve near wide', picture='wide', tones=('ink', 'slate', 'linen', 'linendeep'),
         outline=[(1046,401),(1035,409),(1012,415),(1000,418),(995,432),(991,447),(983,457),(975.5,465),(984,480),(993,498),(994,515),(999,513),(1003,500),(1012,489),(1022,475.5),(1034,461.5),(1048,456.5),(1060,459),(1070,467),(1076,473),
                  (1086,466.5),(1087.5,459.5),(1102,452.5),(1118,446),(1132,432),(1138,405),(1130,395),(1100,400),(1075,395)],
         over=[([(1038,407),(1046,400),(1066,385),(1098,361),(1124,351),(1143,364),(1149,390),(1139,407),(1132,416),(1100,427),(1092,419),(1078,408)],'ink'),
               ([(1046,404),(1068,389),(1098,366),(1122,356),(1138,367),(1143,388),(1134,404),(1118,410),(1104,404),(1090,402),(1076,404),(1060,405)],'slate'),
               ([(1104,404),(1122,388),(1136,372),(1126,392),(1114,408)],'ink')],),
    dict(name='fist', picture='wide', tones=('ink', 'wrap', 'linen', 'linendeep'),
         outline=[(1121,483),(1130,480.5),(1132,476.5),(1140,473),(1156,474),(1161,480),(1168.5,486),(1169,498),(1167,506),(1163,513),(1157,519.5),(1140,522),(1121,521)]),
    # the same fist with a finger out of it, and the clawed hand: neither is in a picture
    dict(name='pointing', picture='wide', tones=('ink', 'wrap', 'linen', 'linendeep'),
         outline=[(1121,483),(1130,480.5),(1132,476.5),(1140,473),(1156,474),(1161,480),(1168.5,486),(1169,498),(1167,506),(1163,513),(1157,519.5),(1140,522),(1121,521)],
         under=[(shape,tone) for shape,tone in zip(finger([(1150,482),(1172,480),(1192,481),(1212,484)],5.6,3.6),('wrap','ink'))]),
    dict(name='claw', picture='wide', tones=('ink', 'wrap'), outline=[(1396,387),(1402,387),(1402,395),(1396,395)], over=claw(1400,391,15.9,10.94)),          # further in than the painted hand: its fingers would leave the picture
    dict(name='mouth far wide', picture='wide', tones=('ink',),
         outline=[(1384,380),(1375,385),(1367,397),(1364,411),(1366,426),(1371,435),(1382,428),(1387,405)],
         over=[([(1384,381),(1376,386),(1368,397),(1365,411),(1367,426),(1371,434),(1380,428),(1385,405)],'ink')]),
    dict(name='forearm far wide', picture='wide', tones=('ink', 'wrap'),
         outline=[(1383,380),(1400,382),(1420,383),(1434,381),(1443,377),(1452,375),(1457,404),(1447,407.5),(1434,411),(1420,417),(1400,422.5),(1383,429.5),(1376,428),(1370,410),(1374,395)],
         under=[([(1383,383),(1360,386),(1356,408),(1360,428),(1383,427)],'wrap'),*cap(1446,392,13)]),
    dict(name='sleeve far wide', picture='wide', tones=('ink', 'slate', 'linen', 'linendeep'),
         outline=[(1286,367),(1303,379),(1318,379.5),(1329,372),(1340,378),(1358,369),(1374,379.5),(1384,380),(1376,386),(1369,397),(1366,411),(1368,426),(1372,435),(1364,436),(1354,456),(1345,469),(1337,477),(1330,489),(1320,481),(1300,475),(1273,466),(1262,467),(1264,441),(1274,418),(1280,395)],
         under=[([(1288,368),(1262,374),(1244,392),(1240,420),(1246,452),(1262,468),(1275,466),(1275,420),(1292,372)],'ink')]),
    dict(name='palm', picture='wide', tones=('ink', 'wrap'),
         outline=[(1450,377),(1460,360),(1465,350),(1464,334),(1472,317),(1473,307),(1478,305),(1482,308),(1482,325),(1488,310),(1489,302),(1494,301),(1497,308),(1496,325),(1501,317),(1507,318),(1507,328),(1496,347),(1490,358),(1487,375),(1491,378),(1502,373),(1513,375),(1515,381),(1502,388),(1493,394),(1481,395),(1469,401),(1458,405),(1452,404)]),
    # ---- from behind: the crescent on his back
    dict(name='trunk back', picture='back', tones=('ink', 'coat', 'coatlit', 'linen', 'linendeep'), speck=3.,
         outline=[(635,229),(647,221.5),(660,217),(680,215),(700,217),(713,222),(722,229.5),(718,244.5),(730,250),(745,256),(753,264),(752,280),(748,294),(741,306),(734,322),(726,337.5),(722.5,346),(722,370),(727,387),(727.5,401),
                  (720,413),(720,420),(629,420),(629,413),(620.5,404),(624.5,395),(620,380),(616,345),(605,325),(595,300),(590,285),(588,270),(607,262),(625,253),(640,245.5),(638,240)],
         paint=[([(726,247),(740,250),(756,262),(754,282),(748,298),(741,307),(734,323),(729,300),(729,276),(726,262)],'ink'),([(730,252),(740,254.5),(751,264.5),(749.5,281),(743,297),(736,304),(733,284),(731,266)],'coatlit'),([(625,413),(725,413),(725,424),(625,424)],'ink')],
         under=[([(630,410),(719,410),(719,428),(630,428)],'ink')],
         line=[(675,425),(677,364),(678,304),(680,243)], middle=[(676,425),(677,364),(679,304),(680,215)]),
    dict(name='plate back', picture='back', tones=('ink', 'wood', 'wooddeep', 'rim', 'rimlit'), speck=20.,
         outline=[(728,251),(733,248),(741,253),(757,260),(764,261),(766,270),(773,285),(774.5,293),(779,305),(780,314),(784,325),(786.5,335),(780,341),(771,337),(757,336),(753,333),(750,311),(746.5,309),(747,297),(743,294),(740,283),(738,279),(731,275),(728,265)]),
    dict(name='mouth back', picture='back', tones=('ink',),
         outline=[(748,446),(768,441),(787,446),(786,458),(752,459)], paint=[([(740,430),(800,430),(800,470),(740,470)],'ink')], under=[([(750,447),(768,443),(785,447),(785,456),(753,457)],'ink')]),
    dict(name='forearm back', picture='back', tones=('ink', 'wrap', 'coatlit'), speck=5.,
         outline=[(750,453),(768,450),(786,452),(785,470),(783,500),(784,518),(763,518),(763,505),(759,480),(754,465)],
         under=[([(752,456),(752,436),(784,436),(785,456)],'ink'),*cap(773.5,509,9.5)]),
    dict(name='sleeve back', picture='back', tones=('ink', 'slate', 'linen', 'linendeep'), speck=5.,
         outline=[(741,302),(734,318),(728.5,338),(726.5,365),(728.5,385),(728.5,405),(725.5,416),(737.5,430),(736.5,440),(749,449.5),(750.5,457),(768,451.5),(786.5,455),(787,446),(794,431),(788,415),(794,398),(776,365),(772,337),(770,310),(764,285),(750,278)],
         paint=[([(741,304),(744,328),(749,338),(754,344),(773,344),(790,330),(766,276),(740,276)],'ink')]),
    # his left arm there has no plate, and its sleeve is seen up to the shoulder
    dict(name='mouth left', picture='back', tones=('ink',),
         outline=[(558,446),(577,441),(597,447),(594,459),(559,458)], paint=[([(540,430),(620,430),(620,470),(540,470)],'ink')], under=[([(560,447),(577,443),(595,448),(593,457),(560,456)],'ink')]),
    dict(name='forearm left', picture='back', tones=('ink', 'wrap', 'coatlit'), speck=5.,
         outline=[(558,452),(577,449),(596,454),(590,470),(582,500),(581,517),(557,517),(557,500)],
         under=[([(561,456),(561,436),(592,436),(593,456)],'ink'),*cap(569,507,10)]),
    dict(name='sleeve left', picture='back', tones=('ink', 'slate', 'linen', 'linendeep'), speck=5.,
         outline=[(591,283),(584,297),(579,318),(574,342),(566,364),(557,383),(551,398),(556,411),(547,434),(550,442),(558,448),(558,457),(577,452.5),(594,458),(598,450),(608,443),(608,432),(619,419),(616,404),(620,381),(617,346),(606,326),(597,302)],
         under=[([(593,287),(602,322),(613,338),(616,304),(609,281),(602,275)],'slate'),([(590,285),(598,272),(604,270),(613,277),(620,302),(618,348),(604,330)],'ink')]),
    dict(name='loose', picture='back', tones=('ink', 'wrap', 'coatlit'), speck=5.,
         outline=[(763,514),(785,514),(787,545),(783,566),(776,575),(765,582.5),(760,578),(761,566),(758,562),(756,546),(755,531),(760,521)]),
    # ---- from the front, where he turns past us
    dict(name='trunk front', picture='front', tones=('ink', 'coat', 'dusk>slate', 'linen', 'linendeep'), speck=20.,
         outline=[(441,249),(472,247),(480,258),(545,258),(552,244),(583,249),(577,291),(591,298),(663,329),(662,345),(651,385),(636,425),(616,480),(608,520),(615,546),(602,562),(423,562),(408,546),(417,520),(406,480),(400,450),(393,420),
                  (388,400),(372,360),(361,328),(400,311),(430,301),(449,290)],
         paint=[([(355,325),(430,290),(442,296),(447,330),(424,352),(412,375),(402,400),(399,452),(380,400)],'coat'),([(400,558),(620,558),(620,570),(400,570)],'ink')],
         under=[([(424,555),(601,555),(601,585),(424,585)],'ink')],
         line=[(512,582),(512,484),(512,386),(512,288)], middle=[(478,560),(480,500),(478,430),(474,360),(472,300),(471,250)]),
    dict(name='plate front', picture='front', tones=('ink', 'wood', 'wooddeep', 'rim', 'rimlit'), speck=45.,
         outline=[(335,338),(341,324),(352,319),(366,320),(400,305),(420,295),(432,297),(442,330),(421,352),(410,351),(404,376),(394,380),(390,406),(380,411),(374,431),(366,444),(350,442),(320,442),(307,450),(288,441),(287,434),(294,424),(301,400),(301,394),(310,385),(318,368),(319,360),(328,350)]),
]

# Seen behind his chest, that sleeve has the round of the shoulder too: an arm that swings ahead comes out from under the chest with it.
PATTERNS.append({**next(p for p in PATTERNS if p['name']=='sleeve left'),'name':'sleeve left whole',
    'under':[([(593,287),(602,322),(613,338),(616,304),(609,281),(602,275)],'slate'),([(599,279),(608,266.5),(620,262),(625,268),(624,284),(618,304)],'slate'),
             ([(590,285),(598,272),(607,262),(621,257),(629,266),(628,286),(620,306),(618,348),(604,330)],'ink')]})
# And when he has turned round, his left arm is the near one and its sleeve lies over his back: there is no plate on that shoulder, and no chest before it. It is round and of cloth.
PATTERNS.append({**next(p for p in PATTERNS if p['name']=='sleeve far wide'),'name':'sleeve far wide whole',
    'under':[([(1260,396),(1270,416),(1268,452),(1261,426)],'ink'),([(1288,371.5),(1265,377.5),(1248.5,394),(1244.5,420),(1250,449),(1264,464),(1276,463),(1280,420),(1292,376)],'slate'),
             ([(1288,368),(1262,374),(1244,392),(1240,420),(1246,452),(1262,468),(1275,466),(1275,420),(1292,372)],'ink')]})


# ---- how he turns --------------------------------------------------------------------------------------------------
# A turn of 0 is profile, 90 facing us, -90 his back to us. The side view was painted at 34, the wide stance at 52. Between two drawings of his trunk its edges lie between theirs.
# The drawings of an arm: picture, whose arm it is there, and its parts
ARMS = dict(
    side=('side','Right','mouth side','forearm side','sleeve side'), far=('side','Left','mouth far','forearm far','sleeve far'), bent=('wide','Right','mouth near wide','forearm near wide','sleeve near wide'),
    level=('wide','Left','mouth far wide','forearm far wide','sleeve far wide'), back=('back','Right','mouth back','forearm back','sleeve back'),
    left=('back','Left','mouth left','forearm left','sleeve left'))
# His shoulder plate in each picture, px: the middle of its upper and of its lower edge, and its breadth
PLATES = dict(side=((207,254),(188,337),58),wide=((1123,360),(1071,408),64),back=((745,256),(770,335),34),front=((388,318),(327,441),86))
# An empty hand: picture, whose it is there, its part, where its wrist begins, px, and how far on from there its middle is, mm. It sits on the end of the forearm that is drawn: ENDS
HANDS = dict(fist=('wide','Right','fist',(1124,501.5),2.1), open=('wide','Left','palm',(1456,391),3.6), claw=('wide','Left','claw',(1400,391),4.6), loose=('back','Right','loose',(773.5,518),2.8),
             point=('wide','Right','pointing',(1124,501.5),2.1))
ENDS = dict(side=(294,498),far=(316,498),bent=(1122,501.5),level=(1455,391),back=(773.5,516),left=(569,515))


def apart(p, a, b):
    """How far a place is from a bone, mm."""
    d = b-a
    return float(np.hypot(*(p-a-d*min(1,max(0,(p-a)@d/max(1e-6,d@d))))))


def view_of(yaw):
    """Which drawing of the trunk shows a turn of the chest, and whether it is turned over, for a man who looks the other way."""
    yaw = (yaw+155)%360-155            # -155 to 205
    for to,name,flip in ((-25,'back',1),(37,'side',1),(85,'wide',1),(95,'front',1),(143,'wide',-1),(205,'side',-1)):
        if yaw<=to:
            return yaw, name, flip


class Strapped:
    """Carries the shoulder plate: it goes with the upper arm, and between two turns of the chest it lies, leans and is as broad as between the two pictures."""
    KEYS = (-90,'back'),(0,'side'),(34,'side'),(52,'wide'),(90,'front')

    @staticmethod
    def told(picture):
        """How it lies in a picture: its middle from the shoulder and its way down, both as the upper arm points, its length and its breadth, mm."""
        top, low, broad = PLATES[picture]
        top, low, q = place(picture,*top), place(picture,*low), JOINTS[picture]
        way = ang(q['Rightelbow']-q['Rightshoulder'])
        return [*rot((top+low)/2-q['Rightshoulder'],-way),turn(way,ang(low-top)),np.hypot(*(low-top)),broad/PLACE[picture][2]]

    def __init__(self, picture, shoulder, upper, yaw, trunk):
        f, u, lean, long, broad = (np.interp(min(90,max(-90,yaw)),[k for k,_ in self.KEYS],v) for v in zip(*(self.told(p) for _,p in self.KEYS)))
        top, low, was = PLATES[picture]
        top, low = place(picture,*top), place(picture,*low)
        self.p0, self.a0 = (top+low)/2, ang(low-top)
        # On an arm that is raised it lies along the arm. It hangs behind it only while the arm hangs.
        raised = np.clip((abs(turn(trunk-180,upper))-50)/70,0,1)
        f, u, lean = f+1.2*raised, u*(1-raised), lean*(1-raised)
        self.p1, self.a1 = np.asarray(shoulder)+rot((f,u),upper), upper+lean
        self.grow = np.array((long/np.hypot(*(low-top)),broad/(was/PLACE[picture][2])))

    def __call__(self, p, spot=None):
        return rot(rot(p-self.p0,-self.a0)*self.grow,self.a1)+self.p1


class Tucked:
    """Carries the sleeve of an arm that is behind his trunk. What of it goes on past the shoulder is there to close the gap under the chest, and never comes out beyond the outline of the trunk. And it
    comes out on that side only where its elbow is: thrown back behind him, nothing of it hangs out ahead of his chest."""
    def __init__(self, arm, elbow, chest, rows):
        self.arm, self.chest, self.rows = arm, chest, rows
        _, _, x, _, low, high = self.seen(elbow[None],chest,rows)
        soft = lambda v: (lambda t: float(t*t*(3-2*t)))(min(1,max(0,(v[0]-2.5)/3)))          # mm the elbow is inside that edge
        self.shut = soft(x-low), soft(high-x)

    @staticmethod
    def seen(p, chest, rows):
        """Places by the line of the trunk: the place of it that is nearest, its two directions there, how far across it they are, how far along, and where the two edges of the trunk are there."""
        line, along, across = (v[rows[0]:rows[1]+1] for v in (chest.b,*chest.fb))
        k = ((p[:,None]-line[None])**2).sum(-1).argmin(1)
        off, sides = p-line[k], chest.now[[0,-1]][:,rows[0]:rows[1]+1][:,k]
        return line[k], (along[k],across[k]), (off*across[k]).sum(1), (off*along[k]).sum(1), sides.min(0), sides.max(0)

    @classmethod
    def within(cls, p, chest, rows, inset):
        """Places, moved into the outline of the trunk by the shortest way across it. chest: how the trunk is carried (Turned); rows: between which places of its line there is anything of it."""
        at, (along, across), x, over, low, high = cls.seen(p,chest,rows)
        low, high = low+inset, high-inset
        return at+across*np.where(low<high,np.clip(x,low,high),(low+high)/2)[:,None]+along*np.clip(over,-.2,.2)[:,None]

    def spot(self, p):
        return None

    def __call__(self, p, spot=None):
        q, k = self.arm(p).copy(), Along.spot(self.arm,p)[0]
        if max(self.shut)>0:
            _, (_, across), x, _, low, high = self.seen(q[:,:2],self.chest,self.rows)
            q[:,:2] += across*(np.maximum(0,low+.5-x)*self.shut[0]-np.maximum(0,x-high+.5)*self.shut[1])[:,None]
        root = np.clip((25-k)/5.,0,1)          # the shoulder is the 20th place of an arm's line
        on = root>0
        if on.any():
            q[on,:2] += (self.within(q[on,:2],self.chest,self.rows,.5)-q[on,:2])*root[on][:,None]
        return q


class Trunk:
    def curves(self, name):
        """At the 160 places of the line of a drawing of the trunk: how far beside it are its edge behind him, the line down its middle, and its edge ahead of him, mm."""
        if not hasattr(self,'curves_'):
            self.curves_, self.rows_ = {}, {}
        if name not in self.curves_:
            d = self.parts_of['trunk '+name]
            line = Along(*[self.chest_line(name)]*2)
            steps = np.arange(160)
            def beside(points):
                k, across, _ = line.spot(np.array(points,float)+d['at'])
                order = np.argsort(k,kind='stable')
                return np.interp(steps,k[order],across[order])
            behind, ahead, middle = beside([(r[1],r[0]) for r in d['rows']]), beside([(r[2],r[0]) for r in d['rows']]), beside(d['middle'])
            self.curves_[name] = np.stack([behind,np.clip(middle,ahead+.3,behind-.3),ahead])
            k = line.spot(np.array([(r[i],r[0]) for r in d['rows'] for i in (1,2)],float)+d['at'])[0]
            self.rows_[name] = int(k.min()), int(k.max())
        return self.curves_[name]

    def chest_line(self, name):
        b, n = JOINTS[name]['belt'], JOINTS[name]['neck']
        return dense([b-(n-b)*.25,n+(n-b)*.3])

    def edges(self, yaw):
        """Where the edges of his trunk are at a turn of the chest, with the edge of his lapel and his spine between them: behind, spine, lapel, ahead."""
        def key(name, flip=1, hid=0.):
            behind, middle, ahead = self.curves(name)
            spine, lapel = (middle,ahead) if name=='back' else (behind,middle+(ahead-middle)*hid if hid>=0 else middle+(middle-behind)*hid)
            return np.stack([behind,spine,lapel,ahead] if flip>0 else [-ahead,-spine,-lapel,-behind])
        # Nearly facing us he still has the outline of the wide stance, and only his lapels have come to his middle.
        keys = [(-180,('side',-1,.6)),(-90,('back',)),(0,('side',1,.6)),(34,('side',)),(52,('wide',)),(80,('wide',1,-.35)),(90,('front',)),(100,('wide',-1,-.35)),(128,('wide',-1)),(146,('side',-1)),(180,('side',-1,.6)),
                (270,('back',))]
        for (y0,a),(y1,b) in zip(keys,keys[1:]):
            if yaw<=y1:
                t = max(0,(yaw-y0)/(y1-y0))
                return key(*a)*(1-t)+key(*b)*t

    def chest_now(self, yaw):
        """The line of his trunk from the belt to the neck, now: it leaves the belt as his hips lean and comes to the neck as his chest does."""
        # The painted trunk and the rig's differ by a few degrees in how they lean, each picture by its own.
        keys = [(-180,'side',-1),(-90,'back',1),(0,'side',1),(34,'side',1),(52,'wide',1),(90,'front',1),(128,'wide',-1),(146,'side',-1),(180,'side',-1),(270,'back',1)]
        own = [[(ang(JOINTS[n]['neck']-JOINTS[n]['belt'])-90-REST[n]['A'][bone])*f for _,n,f in keys] for bone in ('hips','chest')]
        hips, chest = (self.A[bone]+np.interp(yaw,[k[0] for k in keys],o) for bone,o in zip(('hips','chest'),own))
        b, n = self.T['belt'], self.T['neck']
        v = np.array((0,np.hypot(*(n-b))))
        t0, t1 = rot(v,hips), rot(v,chest)
        at = lambda s: b*(1+2*s)*(1-s)**2+t0*s*(1-s)**2+n*s*s*(3-2*s)+t1*s*s*(s-1)
        return dense([b-t0*.25]+[at(s) for s in (0,.25,.5,.75,1)]+[n+t1*.3])

    def trunk_parts(self):
        T, D = self.T, self.D
        # Bowed deep he shows his back to the sky. As thick as in the picture, where his arm hides it, it would be a hump, and the back of the wide stance is all shade: there it is the side view's.
        bow = min(1,max(0,(abs(turn(self.A['hips'],self.A['chest']))-30)/50))
        turned = self.A['chest_yaw']-(18*bow if 37<self.A['chest_yaw']<=70 else 0)
        seen = lambda d: '{1}|{2}'.format(*view_of(turned+d))
        name, flip = self.keep('trunk',seen(0),{seen(d) for d in (-5,0,5)}).split('|')
        yaw, flip = view_of(self.A['chest_yaw'])[0], int(flip)
        behind, spine, lapel, ahead = self.edges(yaw)
        behind = np.where(behind>0,behind*(1-.3*bow),behind) if name!='back' else behind
        now = np.stack([behind,np.minimum(spine if name=='back' else lapel,behind-.2),ahead])
        chest = self.chest = Turned(self.chest_line(name),self.chest_now(yaw),self.curves(name),now if flip>0 else now[::-1],flip)
        self.lay('trunk side|'+name,'trunk '+name,chest)
        if name=='side':
            self.lay('collar far','collar far',chest)
        self.shields()
        for side in ('Right','Left'):
            self.arm(side,yaw,name,chest)

    def shields(self):
        """What would lie over his face goes behind his head: an arm (self.raised), and the sword with the hands on it (self.covered)."""
        T, face = self.T, self.face
        down = ang(T['belt']-T['neck'])
        self.raised, self.covered = {}, False
        for side in ('Right','Left'):
            a, b, c = T[side+'shoulder'], T[side+'elbow'], T[side+'wrist']
            # An arm raised past his head, too: degrees over the limit, or mm.
            over = abs(turn(down,ang(b-a)))-105
            if face is not None:
                breadth = 6.4 if side=='Right' else 5.6
                over = max(over,*((breadth-apart(p,a,b))*2.5 for p in face[:2]),*((4.2-apart(p,b,c))*2.5 for p in face[:2]))
            self.raised[side] = self.more('raised '+side,over,0,3.)
        if not self.sword or face is None:
            return
        on, near = np.array(self.sword['on']), 0.
        near = max(2.6-apart(face[0],T['grip']-on*10.4,T['grip']+on*51.),*(3.6-np.hypot(*(face[0]-T[s+'hand'])) for s in self.gripping))
        near = max([near]+[9.5-np.hypot(*(face[2]-T[s+'hand'])) for s in self.gripping if self.raised[s]])
        self.covered = self.more('covered',near,0,1.)

    def drawing_of(self, side, upper, bend, yaw, name):
        """Which drawing of an arm, and whether it is turned over."""
        flip = -1 if bend<-25 or abs(bend)<=25 and cos(radians(upper))<-.35 else 1
        how = upper if flip>0 else 180-upper
        idle = JOINTS['side']
        still = side=='Left' and abs(turn(ang(idle['Leftelbow']-idle['Leftshoulder']),upper))<16 and abs(bend-turn(ang(idle['Leftelbow']-idle['Leftshoulder']),ang(idle['Leftwrist']-idle['Leftelbow'])))<20 and -10<yaw<48
        flat = .6 if name!='front' else .5 if side=='Right' else .72          # square to us, each arm as it hangs in that picture
        kind = 'far' if still else 'bent' if abs(bend)>62 else 'level' if cos(radians(how))>flat else 'left' if side=='Left' or abs(bend)>24 or name=='front' else 'back' if name=='back' else 'side'
        return f'{kind}|{flip}'

    def arm(self, side, yaw, name, chest):
        """One arm with its sleeve, over his trunk or behind it as it is nearer to us or further."""
        P, T, D = self.P, self.T, self.D
        mid = (D['RightArm']+D['LeftArm'])/2
        a, b, c = T[side+'shoulder'], T[side+'elbow'], T[side+'wrist']
        upper = ang(b-a)
        bend = turn(upper,ang(c-b))
        near = {self.drawing_of(side,upper+u,bend+b,yaw+y,name) for u in (-7,0,7) for b in (-9,0,9) for y in (-4,0,4)}
        kind, flip = self.keep('arm '+side,self.drawing_of(side,upper,bend,yaw,name),near).split('|')
        flip = int(flip)
        picture, whose, mouth, forearm, sleeve = ARMS[kind]
        p = JOINTS[picture]
        sleeve_over = self.more('sleeve over '+side,-(.35*(D[side+'Arm']-mid)+.65*(D[side+'ForeArm']-mid)),1.5,1.2)
        behind = not sleeve_over
        if behind:
            # Its shoulder is under the chest, however the rig's stands off from him.
            a = Tucked.within(a[None],chest,self.rows_[name],.3)[0]
        arm = (Bent if kind=='bent' else Along)(round_joint(*(p[whose+j] for j in ('shoulder','elbow','wrist'))),round_joint(a,b,c),flip=flip)
        arm_over = self.more('forearm over '+side,-(.4*(D[side+'ForeArm']-mid)+.6*(D[side+'Hand']-mid)),1.5,1.2)
        up, far = self.raised[side], side=='Left'
        slot = lambda part, front: part+' far|'+side if not front else part+(' up far' if far else ' up') if up else part+(' far front' if far else ' side')
        cloth = Tucked(arm,b,chest,self.rows_[name]) if behind else arm
        self.lay(slot('mouth',arm_over and sleeve_over),mouth,cloth)
        self.lay(slot('forearm',arm_over),forearm,arm)
        whole = {('sleeve left',True):'sleeve left whole',('sleeve far wide',False):'sleeve far wide whole' if side=='Left' else sleeve}
        self.lay(slot('sleeve',sleeve_over),whole.get((sleeve,behind),sleeve),cloth)
        if side=='Right':
            plate = name if name in ('side','wide','front','back') else 'side'
            front = self.keep('plate over',bool(sleeve_over or 0<yaw<110),{bool(sleeve_over or d<yaw<110-d) for d in (-5,5)})
            self.lay(('plate up' if up else 'plate side') if front else 'plate far','plate '+plate,Strapped(plate,T[side+'shoulder'],upper,yaw,ang(T['neck']-T['belt'])))
        self.hand(side,flip,c-b,arm_over,arm(place(picture,*ENDS[kind])[None])[0][:2])

    def hand(self, side, flip, fore, over, end):
        T, f = self.T, self.fields
        held = self.sword and side in self.gripping
        up = self.covered if held else self.raised[side]
        slot = ('hand up' if up else 'hand near side') if side=='Right' else ('hand up far' if up else 'hand far side')
        if not over and not held:
            slot = 'hand back|'+side
        if held:
            part = 'hand near side' if side=='Right' else 'hand far side'
            if side in self.grips:
                self.lay(slot,part,self.grips[side])
                return
            self.lay(slot,part,Held(JOINTS['side'][side+'hand'],T[side+'hand'],ang(JOINTS['side'][side+'wrist']-JOINTS['side'][side+'elbow']),ang(fore),flip))
            return
        picture, whose, part, wrist, middle = HANDS[f['right' if side=='Right' else 'left']]
        p = JOINTS[picture]
        self.lay(slot,part,Held(place(picture,*wrist),end,ang(p[whose+'wrist']-p[whose+'elbow']),ang(fore),flip))
        T[side+'hand'] = end+fore/np.hypot(*fore)*middle          # the game hangs the claw of light on it (RemCostume.anchors): it is always the middle of the hand that is drawn
