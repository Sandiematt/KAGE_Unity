"""Kage's head in profile: hair, face and eye as flat shapes, facing right.

Traced from the owner's reference (output/kage-combat-before-gi/reference-facing-right.png).
Coordinates are design units, x forward and y down: four times the reference pixel, from (540,180).
crown() in dynamics.py places them on the skull and bends every layer with LOCKS, so the red bands
stay on their locks as the hair swings. Every polygon here is simple (Blender fills it as one n-gon).
"""
import math

EYE_AT = (954,766)
# Extra paints the head needs, merged into the costume's paints.
HEAD_PAINT = dict(headshadow=(15,14,15), headdark=(112,10,22))
# Root, tip and half width at the root of each lock. The first three are the forehead tufts, which barely
# move; then the spikes from the front of the crown back to the nape.
LOCKS = [((1045,625),(1146,752),22), ((1045,620),(1208,664),25), ((1040,610),(1191,424),35),
         ((1035,560),(1016,209),45), ((960,470),(806,102),60), ((830,420),(546,37),70), ((720,460),(315,93),75),
         ((640,540),(129,218),80), ((600,630),(37,446),80), ((600,740),(126,697),60), ((620,850),(251,871),40)]


def resample(points, step=30, closed=True):
    """Split long edges, so that the layers bend alike and stay on each other."""
    out = []
    for i,(x,y) in enumerate(points):
        if not closed and i==len(points)-1:
            out.append((x,y))
            break
        u, v = points[(i+1)%len(points)]
        n = max(1,math.ceil(math.hypot(u-x,v-y)/step))
        out += [(x+(u-x)*k/n, y+(v-y)*k/n) for k in range(n)]
    return out


def inset(points, width, limit=.6):
    """Offset a closed outline inward. Mitres are clipped, so a sharp tip stays near its corner."""
    area = sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(points,points[1:]+points[:1]))
    turn = 1 if area>0 else -1
    out = []
    for i,p in enumerate(points):
        a, b = points[i-1], points[(i+1)%len(points)]
        normals = []
        for u,v in ((a,p),(p,b)):
            dx, dy = v[0]-u[0], v[1]-u[1]
            n = math.hypot(dx,dy) or 1
            normals.append((-dy/n*turn, dx/n*turn))
        (ax,ay),(bx,by) = normals
        mx, my = ax+bx, ay+by
        n = math.hypot(mx,my)
        if n<.05:
            mx, my, n = ax, ay, 1
        mx, my = mx/n, my/n
        length = width/max(limit, mx*ax+my*ay)
        out.append((p[0]+mx*length, p[1]+my*length))
    return out


def stroke(points, half):
    """A tapered ink line along a polyline: a needle at both ends, `half` wide in the middle."""
    points = resample(points,28,closed=False)
    n = len(points)-1
    left, right = [], []
    for i,(x,y) in enumerate(points):
        (ax,ay), (bx,by) = points[max(0,i-1)], points[min(n,i+1)]
        dx, dy = bx-ax, by-ay
        size = math.hypot(dx,dy) or 1
        w = half*min(1,.15+2.2*min(i,n-i)/n)
        left.append((x-dy/size*w, y+dx/size*w))
        right.append((x+dy/size*w, y-dx/size*w))
    return left+right[::-1]


# The visible edge of the ink: from the nape, up the back of the hair, over the crown, down the
# forehead and face, and back along the jaw. The neck stops at the jaw: the costume's own neck
# carries it into the scarf, so no black stem can cross the wrap when the head leans to the camera.
OUTLINE = [
    (700,1030),(646,1000),(636,953),(590,949),(523,945),(538,933),(487,935),(452,928),(469,912),
    # nape spike
    (420,908),(368,902),(300,886),(251,871),(320,836),(350,820),(374,802),
    # low spike
    (318,790),(274,771),(200,736),(126,697),(201,674),(263,649),
    # rear spike
    (200,611),(165,583),(101,522),(37,446),(102,453),(165,452),(220,448),(272,443),
    # upper rear spike
    (223,389),(193,345),(160,283),(129,218),(170,233),(239,259),(320,276),(401,289),
    # crown, three long spikes
    (372,238),(343,172),(315,92),(412,147),(490,185),(571,220),
    (560,170),(552,127),(546,37),(623,106),(690,157),(755,202),(797,240),
    (796,157),(806,102),(853,176),(932,267),(977,325),
    (995,251),(1016,209),(1040,292),(1065,350),(1091,410),(1099,463),
    # forehead tufts
    (1147,436),(1191,424),(1165,480),(1131,550),(1173,587),(1191,618),(1208,664),(1155,636),(1120,629),
    (1141,681),(1147,722),(1146,752),(1110,704),(1077,675),
    # face: brow, nose, lips, chin, jaw and neck
    (1072,697),(1077,733),(1069,766),(1056,796),(1046,825),(1058,846),(1087,883),(1065,906),(1043,933),
    (1024,946),(1024,958),(1008,964),(1003,979),(976,1008),(949,1033),(939,1036),(895,1022),(851,1004),
    (842,1016),(836,1034),
]
_start, _end = OUTLINE.index((469,912)), OUTLINE.index((1077,675))
# The silhouette in ink. crown() grows its rim by .2 mm, 7.5 units, back out to the traced edge.
HEAD = [resample(inset(OUTLINE,7.5,.42))]
# Crimson round the hair, inside the ink line; CORE covers all of it but the edges of the locks.
RED = [resample(inset(OUTLINE,17)[_start:OUTLINE.index((1120,629))+1]
                +[(1125,681),(1132,712),(1133,730),(1112,704),(1092,666),(1040,700),(900,760),(640,830),(560,870)])]
# Darker crimson on the lower flank of each lock.
_inner = inset(OUTLINE,17)
def flank(valley, tip, black):
    """The band from the crimson's edge on one side of a lock in to the black: outline run, then black run."""
    i, j = OUTLINE.index(valley), OUTLINE.index(tip)
    return (_inner[i:j+1] if i<=j else _inner[j:i+1][::-1])+black


SHADE = [resample(flank(*s)) for s in (
    # nape, low, rear and upper rear spikes
    ((469,912),(251,871), [(345,866),(380,874),(430,884)]),
    ((374,802),(126,697), [(222,706),(243,716),(315,756),(352,777)]),
    ((263,649),(37,446), [(125,498),(149,522),(204,573),(285,628)]),
    ((272,443),(129,218), [(216,306),(262,381),(298,427)]),
    # crown spikes
    ((401,289),(315,92), [(399,198),(431,259)]),
    ((571,220),(546,37), [(590,131),(604,179),(606,215)]),
    ((797,240),(806,102), [(829,208),(836,275)]),
    ((977,325),(1016,209), [(1009,300),(998,357)]),
    # tufts
    ((1131,550),(1191,424), [(1134,468),(1117,501),(1100,536)]),
    ((1120,629),(1208,664), [(1164,614),(1136,601),(1105,606)]),
)]+[resample([(1137,731),(1112,691),(1085,662),(1099,641),(1119,680),(1132,691)])]
# The black of the face inside the ink, from the brow down to the corner of the jaw.
FACE_CORE = [
    (1057,697),(1061,733),(1052,766),(1038,797),(1028,827),(1042,852),(1067,883),(1048,903),(1030,922),
    (1009,933),(1009,950),(993,956),(987,972),(964,998),(941,1019),(900,1008),(852,988),
]
# The black inside the red bands: every lock, the face and the neck.
CORE = [resample([
    (470,906),(424,898),(380,876),(345,866),(421,825),(457,798),
    (352,777),(315,756),(243,716),(222,706),(307,680),(352,654),
    (285,628),(204,573),(149,522),(125,498),(150,503),(210,503),(281,494),(351,477),
    (298,427),(262,381),(216,306),(267,321),(349,332),(415,338),(484,341),
    (431,259),(399,198),(493,243),(558,268),(625,287),
    (606,215),(604,179),(590,131),(636,177),(716,241),(786,297),(853,337),
    (836,275),(829,208),(877,280),(939,350),(994,418),
    (998,357),(1009,300),(1026,352),(1052,430),(1072,507),(1089,497),
    (1134,468),(1117,501),(1100,536),(1099,550),
    (1113,564),(1155,606),(1164,614),(1136,601),(1105,606),
    (1092,629),(1118,651),(1132,691),(1122,677),(1093,648),(1078,668),
    *FACE_CORE,
    # neck
    (830,1008),(824,1018),(706,1014),(660,992),(650,940),(590,933),(540,928),(540,920),(490,920),
])]
# Lighter planes on the black, one for each inner lock.
PLANES = [resample(s) for s in (
    # upper rear spike
    [(217,303),(262,315),(330,323),(420,335),(478,341),(540,360),(600,382),(640,420),(556,497),(490,478),
     (430,458),(362,418),(300,369),(248,330)],
    # crown spikes
    [(397,188),(450,214),(520,243),(590,269),(622,283),(660,330),(668,364),(636,368),(610,352),(560,335),
     (505,296),(455,250),(420,212)],
    [(586,124),(640,174),(700,220),(760,264),(822,318),(786,318),(712,286),(662,250),(628,212),(605,184)],
    [(829,213),(884,278),(942,345),(988,408),(1008,480),(1030,560),(1000,510),(975,455),(925,420),(884,372),
     (860,330),(848,300),(834,240)],
    [(1012,296),(1040,370),(1064,440),(1074,508),(1056,560),(1040,615),(1032,545),(1024,470),(1010,380)],
    # rear spike
    [(134,498),(200,496),(280,486),(345,478),(450,484),(565,506),(598,528),(525,556),(400,565),(340,568),
     (262,546),(190,524)],
    # forehead tufts
    [(1138,465),(1118,520),(1096,556),(1066,592),(1046,620),(1050,575),(1070,520),(1103,488)],
    [(1100,562),(1140,590),(1166,616),(1120,608),(1086,615),(1052,630),(1072,590)],
    # inner locks, from the crown down to the cheek
    [(636,218),(692,272),(750,303),(822,336),(885,366),(942,402),(986,452),(1016,505),(1032,560),(1034,605),
     (1008,586),(988,540),(958,488),(918,450),(858,418),(780,388),(722,358),(690,328),(650,262)],
    [(430,386),(520,378),(600,381),(700,396),(775,421),(850,451),(902,487),(950,536),(980,580),(994,612),
     (962,590),(920,562),(868,556),(830,546),(780,546),(700,530),(640,520),(575,499),(505,445)],
    [(610,503),(662,522),(742,541),(812,561),(862,596),(888,627),(830,616),(758,592),(700,566),(658,546),
     (622,516)],
    [(372,569),(470,556),(580,549),(548,570),(600,590),(690,608),(650,620),(560,622),(478,608),(420,592)],
    [(356,726),(430,709),(500,690),(562,690),(532,712),(470,726),(402,736)],
    [(625,672),(700,650),(780,645),(790,660),(760,678),(690,682),(650,678)],
    [(520,744),(580,752),(590,767),(545,766)],
    [(400,840),(470,828),(560,812),(610,800),(560,825),(470,846),(415,852)],
)]
# Highlights along the top edge of the locks.
GLINTS = [resample(s) for s in (
    [(700,297),(780,322),(860,360),(930,406),(975,450),(1000,494),(968,466),(925,424),(860,382),(780,340)],
    [(498,385),(620,390),(712,404),(790,434),(860,477),(915,512),(935,535),(888,515),(828,480),(760,444),
     (690,420),(600,405),(520,396)],
    [(645,523),(720,535),(790,557),(850,593),(800,581),(720,552),(664,536)],
    [(412,570),(490,558),(576,550),(504,573),(432,580)],
    [(362,724),(430,708),(500,689),(448,715),(400,728)],
)]
# Ink lines between the locks.
STRANDS = [stroke(line,half) for line,half in (
    ([(630,213),(690,270),(748,303),(850,348),(948,404),(1000,470),(1030,560),(1036,615)],6),
    ([(422,384),(520,375),(600,379),(700,393),(800,427),(880,470),(946,530),(995,616)],7),
    ([(424,388),(500,448),(576,500)],5),
    ([(603,501),(660,546),(725,587),(800,628),(850,640)],6),
    ([(366,562),(430,601),(500,636),(585,676),(660,706),(747,744)],6),
    ([(360,722),(420,756),(500,785),(580,800),(645,792)],5),
    ([(795,634),(700,650),(600,671),(500,692),(420,716),(362,723)],4),
    ([(470,840),(540,820),(620,792),(655,775)],4),
    ([(560,860),(640,864),(708,872)],4),
    ([(545,945),(620,940),(690,920)],4),
    ([(625,320),(665,362),(712,395)],4),
    ([(652,296),(682,340),(724,362)],4),
    ([(890,452),(955,525),(985,610)],3),
    ([(940,425),(1000,510),(1028,625)],3),
    ([(1005,455),(1045,525),(1048,618)],2.5),
)]


def through(points, parts=6):
    """A curve through every one of the points, cut into parts between two of them."""
    out = []
    for i,(b,c) in enumerate(zip(points,points[1:])):
        a, d = points[max(0,i-1)], points[min(len(points)-1,i+2)]
        for t in (k/parts for k in range(parts)):
            out.append(tuple(.5*(2*q+(r-p)*t+(2*p-5*q+4*r-s)*t*t+(3*q-p-3*r+s)*t**3) for p,q,r,s in zip(a,b,c,d)))
    return out+[points[-1]]


# The head without hair, which every set but his tachi's and the yari's is drawn with: the face, jaw and neck of OUTLINE closed by a small shaved
# skull, from the nape over the crown to the brow. It lies 40 units or more inside CORE, but for the neck and the brow, so any hair covers it, and what a
# hairstyle leaves open is a shaved head. Rigid: no lock bends it.
_face = OUTLINE[_end:]
SKULL = through([(716,1032),(712,985),(696,930),(664,880),(636,820),(622,750),(630,680),(660,612),(708,558),(772,520),(846,503),(918,508),(982,533),
                 (1030,574),(1060,625),(1077,675)])
BALD = _face+SKULL[:1]+SKULL[3:-1]       # the ink's inset would fold over itself in a shorter first edge
BALD_HEAD = [inset(BALD,7.5,.42)]
BALD_CORE = [FACE_CORE+[(830,1008),(824,1018),(732,1016)]+inset(BALD,20)[len(_face)+3:-3]]
# White, no pupil. Traced, then drawn 5% larger.
EYE = [
    [(893,686),(916,695),(939,706),(958,721),(976,740),(990,761),(999,784),(1003,810),(1003,836),(986,834),
     (969,827),(950,812),(933,791),(918,765),(908,734),(899,708)],
]
