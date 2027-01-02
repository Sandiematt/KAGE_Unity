"""The head of Corrupted Rem: skull and hair, the ponytail, and the two long ribbons of his headband. Traced from the head of the wide stance (hollow-rem.png), the larger of the two.

The head keeps its shape and turns with the bone. The ponytail hangs on it and bends as a whole; the ribbons leave the knot together, twist once and fly on chains of their own.
"""
import numpy as np
from characters.corrupted_rem_flat import JOINTS, Held, place

# The ribbons as they fly in the side view, px: in his stance they lie along these lines, in the wind of the wide one along their own.
LULL = {'ribbon a':[(224,175),(205,183),(185,193),(165,194),(145,191),(125,194),(105,202),(85,214),(72,224)], 'ribbon b':[(224,178),(205,190),(185,203),(165,219),(145,235),(125,252),(108,268),(95,285)]}
FACE = (1256,298), (1258,324), (1222,262)         # his eye, his mouth and the middle of his head in the wide picture, px
UPRIGHT = -1.5          # degrees the painted profile is turned against the rig's head

PATTERNS = [
    dict(name='ribbon b', picture='wide', tones=('violet', 'violetdeep'), torn=True, speck=3.0,
         outline=[(1140,297.8),(1128.8,301.2),(1115,303.2),(1090,307.5),(1065,310),(1030,312),(1007.5,318),(985,321.2),(940,322.5),(910,367.5),(910,392.5),(990,392.5),(1020,352.5),(1065,332.5),(1115,315),(1140,300)],
         under=[([(1173.5,280),(1173.5,287),(1150,296.2),(1133.8,303),(1127.5,301.5),(1130,298),(1150,288.8)],'violetdeep')],
         line=[(1173.5,283),(1155,290),(1135,300),(1115,307.5),(1095,313.8),(1075,319),(1052.5,320),(1025,325),(997.5,337.5),(972.5,352.5),(947.5,367.5),(917.5,382.5)]),
    dict(name='ribbon a', picture='wide', tones=('violet', 'violetdeep'), torn=True, speck=3.0,
         outline=[(1174,288.5),(1150,295.8),(1140,297.8),(1128.8,301.2),(1115,303.2),(1090,307.5),(1065,310),(1030,312),(1007.5,318),(985,321.2),(940,322.5),(940,260),(1045,260),(1080,270),(1115,285),(1140,280),(1155,276.5),(1174,276.5)],
         line=[(1173.5,282.5),(1155,285.8),(1136.2,292.5),(1118.8,296.5),(1100,293.8),(1080,285),(1060,279.5),(1037.5,277.5),(1015,280),(995,288),(975,296.2),(957.5,303.8)]),
    dict(name='ponytail', picture='wide', tones=('ink', 'hair', 'violet', 'violetlit', 'strand'), speck=5.0,
         outline=[(1215,220),(1205.5,221.5),(1185.5,235),(1168,252),(1153,269),(1150,273.8),(1082.5,277.5),(1082.5,165),(1215,165),(1222.5,190),(1218,213.5)],
         under=[([(1215,219),(1205.5,221.5),(1185.5,235),(1168,252),(1161.2,262.5),(1180,255),(1200,240),(1220,225)],'ink')],
         line=[(1212.5,221),(1190,215),(1165,218),(1140,225.5),(1115,232.5),(1092.5,235)]),
    dict(name='head', picture='wide', tones=('ink', 'hair', 'violet', 'violetdeep', 'violetlit', 'white'), speck=5.0,
         outline=[(1215,220),(1218,213.5),(1240,200),(1330,197.5),(1330,290),(1300,325),(1270,330),(1257.5,351.2),(1230.5,336.5),(1222,338),(1201,330.5),(1180,319.5),(1176.5,314.5),(1165,315.5),(1152.5,307.5),(1152.5,294),(1173,289.5),(1174,288),(1174,276.5),(1155.5,277.5),(1150,273.8),(1150,273.8),(1153,269),(1168,252),(1185.5,235),(1205.5,221.5),(1215,220)],
         paint=[([(1247,289.5),(1270,299.5),(1269,309),(1254,307),(1247,297)],'ink')]),
    # His eye by itself, over everything of the head: as painted, a wedge cut off straight by the brow, but drawn a fifth longer and with harder corners, or the few pixels the game has make it round.
    dict(name='eye', picture='wide', tones=('ink','white'), outline=[(1254,296),(1262,300),(1260,303),(1256,301)],
         over=[([(1241.5,286.5),(1270,300.3),(1265,309),(1253.3,304.9),(1246.5,297.7)],'ink'),([(1243.8,288.2),(1267,299.9),(1262.9,306.8),(1254.2,303.3),(1248.5,297.3)],'white')]),
    dict(name='neck', picture='wide', tones=('ink',),
         outline=[(1178,300),(1235,310),(1234,337),(1227,345),(1227,358),(1187,358),(1174,332)], over=[([(1180,306),(1232,312),(1231,338),(1227,345),(1227,358),(1187,358),(1175,332)],'ink')]),
    # In the middle of a turn: from behind, with the knot of his headband, and from the front. Ponytail and hair are one piece there.
    dict(name='head back', picture='back', tones=('ink', 'hair', 'violet', 'violetdeep', 'violetlit', 'strand'), speck=4.,
         outline=[(655,89),(668,88),(700,90),(728,116),(740,132),(747,163),(735,170),(733,190),(725,209),(714,206),(712,222),(650,222),(648,206),(652,200),(647,192),(653,186),(650,182),(645,182),(637,183),(631,182),(622,184),(620,168),(600,150),
                  (604,146),(612,130),(622,100)],
         paint=[([(640,211),(722,211),(722,240),(640,240)],'ink')], under=[([(650,196),(713,196),(714,236),(650,236)],'ink')], line=[(652,186),(640,190)]),
    dict(name='head front', picture='front', tones=('ink', 'hair', 'violet', 'violetdeep', 'violetlit', 'white'), speck=14.,
         outline=[(396,95),(420,70),(430,35),(480,15),(510,5),(540,30),(560,40),(570,60),(612,100),(624,158),(606,200),(584,230),(576,218),(562,232),(547,246),(546,262),(480,262),(480,243),(465,220),(452,214),(441,216),(440,200),(450,186),(440,166),
                  (414,166),(425,145),(424,130),(430,105)],
         under=[([(479,236),(547,236),(560,300),(468,300)],'ink')], line=[(448,180),(430,188)]),
]


class Head:
    def head_parts(self):
        """Everything from the neck up. In nearly all of his drawings his head is in profile; between the two ways he can look it is seen from behind or from the front."""
        now, yaw, lean = self.T['skull'], (self.A['head_yaw']+180)%360-180, self.A['head']
        looks = lambda yaw: 'head back' if -140<yaw<-40 else 'head front' if 40<yaw<140 else 'ahead' if abs(yaw)<=90 else 'behind'
        seen = self.keep('head',looks(yaw),{looks((yaw+d+180)%360-180) for d in (-7,0,7)})
        flip, past = 1 if abs(yaw)<=90 else -1, seen if seen[:4]=='head' else None
        if past:
            skull, turned = JOINTS[past[5:]]['skull'], lean
            head = Held(skull,now,90.,90.+turned)
        else:
            skull, turned = JOINTS['wide']['skull'], lean+UPRIGHT*flip
            head = Held(skull,now,90.,90.+turned,flip)
        # They fly on as he turns his head.
        for k,part in enumerate(('ribbon b','ribbon a')):
            self.loose(part,head(self.line_of(past or part)[:1])[0],turned,7-k,hang=262.,stream=182.,calm=.62,wave=(2.5,10.),
                       lull=(.3,[place('side',*p) for p in LULL[part]]))
        if not past:
            self.loose('ponytail',head(self.line_of('ponytail')[:1])[0],turned,8,hang=214.,stream=184.,calm=.3,wave=(1.5,5.),stiff=.5,drag=.6,flip=flip,whole=42.,ahead=207.)
        # Where his face is, for the arms and the sword (Trunk.shields): his eye, his mouth and the middle of his head.
        self.face = None if past else head(np.array([place('wide',*p) for p in FACE]))
        if past:
            self.lay('neck',past,head)          # it comes out of the collar
            return
        self.lay('neck','neck',head)
        self.lay('head','head',head)
        self.lay('eye','eye',head)
