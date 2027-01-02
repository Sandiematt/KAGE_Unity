"""The head of Corrupted Rem: skull and hair, the ponytail, and the two long ribbons of his headband. Traced from the head of the wide stance (hollow-rem.png), the larger of the two.

The head keeps its shape and turns with the bone. The ponytail hangs on it and bends as a whole; the ribbons leave the knot together, twist once and fly on chains of their own.
"""
import numpy as np
from characters.corrupted_rem_flat import JOINTS, Fixed, rot

BOWED = -7.5            # degrees his head is bowed in the side view against the wide stance it is traced from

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
         outline=[(1215,220),(1218,213.5),(1240,200),(1330,197.5),(1330,290),(1300,325),(1270,330),(1257.5,351.2),(1230.5,336.5),(1226.5,345.5),(1215,341),(1201,330.5),(1180,319.5),(1176.5,314.5),(1165,315.5),(1152.5,307.5),(1152.5,294),(1173,289.5),(1174,288),(1174,276.5),(1155.5,277.5),(1150,273.8),(1150,273.8),(1153,269),(1168,252),(1185.5,235),(1205.5,221.5),(1215,220)],
         under=[([(1180.5,318),(1201.5,329),(1227,344.5),(1226.2,357.5),(1187.5,357.5),(1175,332.5)],'ink')]),
]


class Head:
    def head_parts(self):
        """Everything from the neck up."""
        skull, now, turned = JOINTS['wide']['skull'], self.T['skull'], self.T['head_turn']+BOWED
        on = lambda part: now+rot(self.line_of(part)[0]-skull,turned)
        # Flying, a ribbon is as it was painted in the wide stance. In his stance it hangs a little lower.
        for k,part in enumerate(('ribbon b','ribbon a')):
            self.loose(part,on(part),turned,7-k,hang=262.,stream=182.,calm=.45,wave=(3.,10.))
        self.loose('ponytail',on('ponytail'),turned,8,hang=236.,stream=184.,calm=.3,wave=(1.5,5.),stiff=.5,drag=.6)
        self.lay('head','head',Fixed(skull,now,turned))
