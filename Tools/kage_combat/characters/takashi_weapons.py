"""Takashi's swords and scabbard. The patterns below are in pixels on the three design sheets.
X along the grip, Y through the blade, Z up. Each model leaves the workshop in mm.
"""
from math import cos, pi, radians, sin, tau
import numpy as np
from mathutils import Vector as V
from costume import X, Y, Z
from characters.raikon_parts import Shape, catmull, panel
from characters.takashi import BUTT, SHEET

CX, CY = 591, 328


def point(x, y, depth=0):
    return V((x,-depth,-y))


def finish(arm, wave=False):
    scale, origin = (92/(1970-40),point(260,353)) if wave else (SHEET,point(25-BUTT/SHEET,CY))
    arm.vertices = [(p-origin)*scale for p in arm.vertices]
    return arm


def smooth(knots, n=4):
    return catmull(len(knots),(len(knots)-1)*n+1)@knots


def drawn(arm, make, line, tone):
    arm.drawn(line,lambda: arm.toned(make,tone))


def section(arm, edges, profile, line, loop=False):
    """Sweep a bevel between two curves. A station of the face gives the fraction across,
    height, paint of the strip that follows and tone. The opposite face mirrors it.
    """
    rings, tones = [], []
    for a,b,scale in edges:
        row = [point(*(a+(b-a)*u),h*scale) for u,h,_,_ in profile]
        rings.append(row+[V((p.x,-p.y,p.z)) for p in row[::-1]])
        tone = [t if not callable(t) else t(*a) for _,_,_,t in profile]
        tones.append(tone+tone[::-1])
    paints = [p for _,_,p,_ in profile]
    paints += paints[-2::-1]+[paints[0]]
    drawn(arm,lambda: arm.loft(rings,lambda i,j: paints[j],loop),line,tones)


def strip(arm, path, profile, line=.2, loop=False):
    """Centre line and half breadth. Follow a bend with the whole section."""
    p = np.asarray(path)
    d = np.roll(p[:,:2],-1,0)-np.roll(p[:,:2],1,0) if loop else np.gradient(p[:,:2],axis=0)
    off = np.column_stack((-d[:,1],d[:,0]))*(np.maximum(.12,p[:,2])/np.linalg.norm(d,axis=1))[:,None]
    section(arm,zip(p[:,:2]-off,p[:,:2]+off,p[:,3] if p.shape[1]>3 else np.ones(len(p))),profile,line,loop)


def ridge(arm, path, h, paint='gold', line=.08, tone=.28, loop=False):
    strip(arm,path,[(0,h*.81,paint,-.26),(.24,h,paint,tone+.36),(.76,h,paint,tone),(1,h*.81,paint,-.45)],line,loop)


def arc(x, y, r, w, a=0, b=360, n=72):
    return [(x+r*cos(t),y-r*sin(t),w) for t in np.linspace(radians(a),radians(b),n,endpoint=b-a!=360)]


def disc(arm, x, y, r, h, paint, line=.35, tone=.2):
    rings = [(d*h,k*r,k*r) for d,k in ((-1,.82),(-.87,.97),(-.65,1),(.65,1),(.87,.97),(1,.82))]
    drawn(arm,lambda: arm.profile(point(x,y),X,Z,rings,[paint]*5,n=56),line,lambda p: tone-.55*(p[:,2]+y)/-r)


def collar(arm, y, stations, facets=16):
    rings = [(x,r*.83,r) for x,r in stations]
    drawn(arm,lambda: arm.profile(point(0,y),Y,Z,rings,['gold']*(len(rings)-1),n=facets),.34,
          lambda p: .05+(p[:,2]+y)/max(r for x,r in stations)*.90)


def grip(arm, wave=False):
    """Two pairs of flat silk bindings over rayskin. One rises where it crosses the next."""
    a,b,r,count,y = (116,415,39,8,353) if wave else (69,401,29,10,CY)
    pitch = (b-a)/count
    ground, silk = ('wrap','wine') if wave else ('gold','wrap')
    core = lambda i,j: ground if abs(sin((j+.5)*tau/32))<.6 else silk
    drawn(arm,lambda: arm.profile(point(0,y),Y,Z,[(a-4,.71*r,.99*r),(b+4,.71*r,.99*r)],core,n=32),.33,
          lambda p: (p[:,2]+y)/r+.12)
    for way in (-1,1):
        for shift in (0,pi):
            rings = []
            for t in np.linspace(.015,count-.015,12*count+1):
                ang = way*pi*t+shift
                lift = 1.3*way*cos(t*pi*2)
                rings.append([point(a+(t+k)*pitch,y-(r+lift+d)*sin(ang),(.83*r+lift+d)*cos(ang))
                              for k,d in ((-.218,-5),(-.192,0),(-.135,1),(-.025,.4),(.08,1.3),(.192,0),(.218,-5))])
            drawn(arm,lambda: arm.loft(rings,lambda i,j: 'seam' if j in (0,5) else silk),.19,
                  lambda p: (.54 if wave else .38)*(p[:,2]+y)/r+.14*np.sin(.42*p[:,0]))
    # Recessed lines separating the metal fittings from the wrap.
    for x,rz in ([(91,42),(116,43),(413,43)] if wave else [(41,35),(60,34),(69,33),(407,35)]):
        path = [point(x,y+rz*sin(t),rz*.85*cos(t)) for t in np.linspace(0,tau,24,endpoint=False)]
        drawn(arm,lambda: arm.cord(path,1.08,'seam',n=6,loop=True),0,0)
    if wave:
        collar(arm,y,[(40,5),(42,16),(49,28),(60,36),(74,40),(96,40),(101,34)])
        collar(arm,y,[(88,38),(95,44),(114,44),(119,39)])
        collar(arm,y,[(411,39),(415,45),(428,45),(433,38)])
    else:
        collar(arm,y,[(25,1),(38,32),(43,37),(64,33),(68,30)],8)
        collar(arm,y,[(57,32),(61,36),(68,36),(71,32)],8)
        collar(arm,y,[(399,29),(402,33),(412,33)])
        collar(arm,y,[(407,34),(411,39),(425,39),(430,35)],10)


def knot(arm, x, y, size=1, paint='ribbon'):
    """A short crossed binding over a loop through the ring."""
    for k in (-1,1,0):
        t = np.linspace(0,tau,32,endpoint=False)
        path = [point(x+size*(k*11+(4 if k else -7)*cos(a)),y+size*(17 if not k else 13)*cos(a),size*(26 if k==0 else 21)*sin(a)) for a in t]
        drawn(arm,lambda: arm.cord(path,size*8,paint,10,True),.3,lambda p: (p[:,2]+y)*.028)
    for way in (-1,1):
        path = smooth([(x+size*u*way,y+size*v,size*r) for u,v,r in ((-16,11,2),(-13,3,6),(-7,-7,5),(0,-15,3))])
        ridge(arm,path,30*size,paint,.26,.17)


def binding(arm):
    y = 459
    knot(arm,CX,y)
    ridge(arm,smooth([(CX-12,y-19,4),(CX-6,y-13,6),(CX+4,y+8,6),(CX+8,y+20,3)]),34,'ribbon',.19)


def ties(lit):
    arm = Shape()
    binding(arm)
    if lit:
        tails = [[(28,540,541),(50,512,524),(80,491,508),(130,472,496),(180,463,503),(225,464,518),(270,476,524),(320,498,528),
                  (355,511,532),(390,516,536),(430,514,536),(460,508,530),(490,499,518),(514,489,505),(538,475,492)],
                 [(110,621,622),(130,594,604),(150,576,594),(180,557,587),(225,539,583),(270,532,567),(320,537,559),(355,546,572),
                  (390,554,583),(430,552,582),(460,546,574),(490,534,560),(510,520,545),(525,504,529),(540,483,507),(547,470,483)]]
        offset = 46
    else:
        tails = [[(340,525,526),(355,506,515),(375,492,508),(398,483,507),(425,479,510),(445,480,508),(465,484,507),(490,489,509),
                  (515,490,508),(535,488,503),(550,483,497),(570,473,486),(585,462,475)],
                 [(391,580,581),(398,560,572),(410,545,562),(425,533,554),(445,525,549),(465,521,546),(490,521,546),
                  (515,522,545),(535,518,541),(550,511,533),(570,493,516),(583,473,497),(591,466,478)]]
        offset = 0
    for k,path in enumerate(tails):
        edges = []
        for x,a,b in smooth(path):
            dx = x+offset
            dy = -14*lit
            edges.append((np.array([dx,a+dy]),np.array([dx,b+dy]),min(1,(b-a)*.11)))
        gleam = lambda x,y: .35+.46*cos(x*.046+k)
        section(arm,edges,[(0,1,'ribbon',.35),(.16,3,'ribbon',gleam),(.48,5,'ribbon',.05),(.63,4,'ribbon',-.34),(1,1,'ribbon',-.55)],.34)
    return finish(arm)


def ribbons():
    return ties(False)


def ribbons_burning():
    return ties(True)


def ribbons_sheathed():
    """When the edge is up, the silk falls over the outside face of the guard."""
    arm = Shape()
    binding(arm)
    tails = [[(584,450,5),(578,428,8),(585,391,12),(579,354,15),(566,323,13),(567,289,11),(581,251,6),(579,226,.2)],
             [(599,451,6),(599,426,8),(609,401,12),(618,367,13),(615,332,15),(609,304,12),(614,264,13),(631,225,8),(632,196,.2)]]
    for i,path in enumerate(tails):
        start = len(arm.vertices)
        gleam = lambda x,y: .34+.44*cos(y*.05+i)
        strip(arm,smooth(path,6),[(0,1,'ribbon',-.37),(.19,3,'ribbon',gleam),(.54,4,'ribbon',.14),
                                  (.8,3,'ribbon',-.32),(1,1,'ribbon',-.54)],.32)
        for v in arm.vertices[start:]:
            v.y -= 31+4*sin(v.z*.044+i)
    return finish(arm)


def guard(arm):
    # The inside of the ring is circular. Both edges of the crescent are eccentric.
    ridge(arm,arc(CX,CY,120,11,n=112),19,'wrap',.38,-.24,True)
    ridge(arm,arc(CX,CY,130,3.5,n=112),20,'gold',.16,.32,True)
    radial = [(36,147,148),(50,148,153),(70,149,160),(90,148,165),(110,143,168),(130,136,169),(150,129,169),
              (170,125,167),(190,123,166),(210,123,161),(230,124,154),(250,126,146),(270,126,141),(290,126,139),(307,125,140),(324,124,130)]
    # Recessed dark metal behind the gold. It thins out under the raised point.
    shadow = []
    for a,inner,outer in smooth(radial[:6],6):
        d = np.array([cos(radians(a)),-sin(radians(a))])
        under = np.interp(a,[36,50,65,86,125],[147.7,144,138,125,125])
        shadow.append(((CX,CY)+under*d,(CX,CY)+(inner+.5)*d,min(1,(a-36)*.1+.04)))
    section(arm,shadow,[(0,10,'wrap',-.4),(.75,13,'wrap',-.08),(1,11,'wrap',-.4)],.12)
    edges = []
    for a,inner,outer in smooth(radial,8):
        d = np.array([cos(radians(a)),-sin(radians(a))])
        edges.append(((CX,CY)+inner*d,(CX,CY)+outer*d,min(1,(outer-inner)/12+.08)))
    light = lambda x,y: .2+(CY-y)*.004
    section(arm,edges,[(0,12,'gold',-.54),(.12,20,'gold',-.35),(.29,24,'gold',.92),(.36,25,'gold',light),
                       (.84,24,'gold',light),(.96,20,'gold',.95),(1,12,'gold',-.08)],.36)
    ridge(arm,[(CX,163,6),(CX,167,7),(CX,218,5.6),(CX,220,5)],28,'gold',.33)


# Stations of the split back, cutting edge and temper line from sword1 and sword3.
# Before the join, the first line is the roof of the lower blade.
STEEL = [(705,258,417),(735,285,402),(770,308,395),(820,328,393),(850,332,393),(910,337,392),(980,340,391),
         (1050,339,390),(1100,335,389),(1120,332,389),(1130,327,388),(1140,315,388),(1160,313,387),
         (1220,314,385),(1280,314,382),(1340,312,378),(1400,310,373),(1460,306,368),(1520,300,361),
         (1580,293,352),(1640,284,342),(1700,272,328),(1760,258,312),(1820,241,290),(1870,223,265),
         (1910,206,238),(1940,191,211),(1960,180,188),(1970,171,172)]
HAMON = [(845,375),(865,377),(878,380),(898,375),(914,371),(937,376),(956,376),(982,370),(1017,375),
         (1031,374),(1062,367),(1089,372),(1117,366),(1144,369),(1160,369),(1183,362),(1209,368),
         (1226,363),(1248,365),(1278,357),(1305,363),(1325,356),(1343,358),(1361,354),(1378,356),(1398,349),
         (1420,352),(1443,345),(1461,348),(1483,339),(1503,342),(1520,334),(1540,336),(1564,332),(1589,325),
         (1604,327),(1635,316),(1660,316),(1696,303),(1710,305),(1748,290),(1762,291),(1801,274),(1820,264),
         (1840,254),(1876,239),(1900,225),(1930,202),(1960,181),(1970,171)]
HOT = [(674,260,426),(725,303,411),(780,323,413),(850,331,415),(950,336,417),(1050,334,417),(1100,331,416),
       (1115,327,416),(1125,316,416),(1150,311,415),(1200,311,413),(1280,310,408),(1360,307,401),(1440,300,392),
       (1520,291,380),(1600,279,365),(1680,263,346),(1760,243,320),(1820,225,295),(1880,204,260),(1920,188,230),
       (1960,169,187),(1977,158,159)]
SPINE = [(599,193,197),(628,195,200),(658,205,213),(684,226,237),(711,249,264),(750,269,289),(790,279,298),
         (850,288,305),(910,295,311),(980,301,316),(1050,305,320),(1100,307,323),(1120,308,323),(1131,308,326)]


def profile_at(stations, xs):
    x,a,b = np.asarray(stations).T
    return np.interp(xs,x,a),np.interp(xs,x,b)


def back(arm, lit):
    # The free spur doubles back into the blade at the cusp of the slot.
    delta = 17 if lit else 0
    neck = [(x-delta,a,b) for x,a,b in SPINE]
    neck += [(1140-delta,309,329),(1160-delta,309,325),(1190-delta,310,324)]
    tail = HOT if lit else STEEL
    for x,a,b in tail:
        if x>=1200:
            top = a-min(3,(b-a)*.16)
            neck.append((x,top,top+min(13,(b-a)*.32)))
    profile = [(0,5,'gold',.18),(.16,10,'whitehot' if lit else 'gold',.95),(.34,12,'gold',.84),
               (.57,12,'gold',.10),(.8,11,'gold',-.46),(1,7,'gold',-.75)]
    section(arm,[(np.array([x,a]),np.array([x,b]),min(1,(b-a)/8)) for x,a,b in smooth(neck)],profile,.24)
    ridge(arm,smooth([(1103-delta,343,.25),(1126-delta,336,2.6),(1136-delta,328,5),(1140-delta,324,6),
                      (1160-delta,322,6),(1195-delta,321,3),(1220-delta,320,.2)]),12.5,'gold',.12)


def blade(arm, lit):
    stations = HOT if lit else STEEL
    xs,roof,edge = smooth(stations,7).T
    if lit:
        temper = edge-np.minimum(24,(edge-roof)*.32)*(1+.035*np.sin(.13*xs))
    else:
        temper = np.interp(xs,*np.array(HAMON).T)+.75*np.sin(xs*.39)
        temper = np.where(xs<845,np.interp(xs,[705,730,760,794,845],[417,405,386,378,375]),temper)
    rings, tones = [], []
    for x,a,b,c in zip(xs,roof,temper,edge):
        b = np.clip(b,a+.2,c-.15)
        s = min(1,(c-a)/25)
        row = [(a,4,-.45),(a+.12*(b-a),9,.23),(a+.22*(b-a),10,-.25),(a+.64*(b-a),10,-.28),
               (b,9,-.1),(b+.10*(c-b),8,.05),(b+.57*(c-b),5,.47),(b+.82*(c-b),3,.87),(c,.65,.96)]
        rings.append([point(x,y,sign*h*s) for sign in (1,-1) for y,h,t in (row if sign==1 else row[::-1])])
        tone = [t for y,h,t in row]
        tones.append(tone+tone[::-1])
    face = ['steel']*4+(['blaze','molten','whitehot','ember'] if lit else ['hone']*4)
    colors = face+[face[-1]]+face[::-1]+['steel']
    drawn(arm,lambda: arm.loft(rings,lambda i,j: colors[j]),.21 if lit else .32,tones)
    back(arm,lit)
    # Short overlapping swirls in the folded steel.
    for i in range(19):
        x = 804+i*50
        u = np.linspace(0,1,18)
        xx = x+u*(74+38*sin(i*7))
        a,b = profile_at(stations,xx)
        yy = a+(.36+.095*sin(i*2.4)+.043*np.sin(u*9+i))*(b-a)
        for k in range(2):
            ridge(arm,list(zip(xx,yy+3.4*k,.15+1.4*np.sin(pi*u))),10.3,'steel',0,.07 if k else -.55)
    if lit:
        scrolls(arm)
    filigree(arm,lit)


def filigree(arm, lit):
    # Dark shoulder between the ring and the start of the polished edge.
    profile = [(0,8,'wrap',-.45),(.06,13,'wrap',.3),(.85,13,'wrap',-.37),(1,9,'wrap',-.45)]
    path = [(702,254,418),(720,274,410),(739,288,397),(764,305,387),(789,318,379),(817,328,376),(839,348,374),(849,374,375)]
    section(arm,[(np.array([x,a]),np.array([x,b]),1) for x,a,b in smooth(path)],profile,.22)
    ridge(arm,smooth([(640,447,3),(673,430,4),(707,410,4),(734,397,3),(755,389,.3)]),15,'gold',.13)
    ridge(arm,smooth([(709,263,3),(748,294,3),(787,317,3),(810,326,2.6),(827,331,.3)]),14,'gold',.1)
    for x,y,r,a,b in [(740,334,29,20,125),(741,345,24,12,130),(739,345,14,4,102),(742,394,43,25,130),
                      (742,394,28,28,159),(742,394,16,27,161),(800,388,50,16,132),(801,387,36,23,127),
                      (803,381,20,24,146),(809,374,8,7,105)]:
        ridge(arm,arc(x,y,r,2.5,a,b,18),15.8,'goldflat' if lit else 'gold',.10)


def scrolls(arm):
    """Two interleaved rows of breakers and the three cuts across them."""
    rows = [[(793,380,.3),(841,376,3),(887,357,5),(918,353,5.6),(949,360,5),(979,376,3),(1018,377,.2)],
            [(977,385,.2),(1014,383,2),(1064,364,2),(1091,364,2),(1134,379,.2)],
            [(1070,393,.2),(1135,381,2),(1183,356,5),(1218,349,5.4),(1242,354,5),(1277,368,3),(1329,361,.2)],
            [(1245,358,.3),(1306,367,2),(1355,346,2),(1378,347,1.5),(1397,355,.2)],
            [(1338,378,.2),(1392,356,3),(1444,330,5),(1474,328,5.1),(1514,340,4),(1540,342,1),(1581,327,.2)],
            [(1520,353,.2),(1589,330,2),(1636,308,4),(1662,305,3.5),(1692,311,2),(1721,307,.2)],
            [(1652,315,.2),(1706,305,3),(1747,271,4.5),(1785,260,4),(1813,262,2),(1840,255,.2)]]
    for i,row in enumerate(rows):
        for k in range(2):
            path = smooth([(x,y+k*14,r*(1-.44*k)) for x,y,r in row])
            a,b = profile_at(HOT,path[:,0])
            path[:,1] = np.clip(path[:,1],a+11,b-21)
            ridge(arm,path,12.5+k*.5+i*.1,'goldflat' if not k else 'molten',0)
    for i in range(22):
        x = 828+i*47
        a,b = profile_at(HOT,x)
        y = a+(b-a)*(.30+.26*sin(i*4)**2)
        ridge(arm,smooth([(x,y,.12),(x+13,y-6,1.4),(x+25,y-6,1),(x+33,y-10,.1)]),12.3,'molten',0)
    for i in range(15):
        xx = np.linspace(760+77*i,855+77*i,16)
        a,b = profile_at(HOT,xx)
        ridge(arm,list(zip(xx,b-13+6*np.cos(xx*.066),.2+2*np.sin(np.linspace(0,pi,16)))),11.5,'whitehot',0)
    for x,y,u,v in [(976,416,1075,335),(1266,409,1363,307),(1525,378,1607,282)]:
        for w,h,p in [(5.2,15,'blaze'),(2.45,17,'whitehot')]:
            ridge(arm,[(x,y,.3),(x*.76+u*.24,y*.76+v*.24,w),((x+u)*.5,(y+v)*.5,w),(u,v,.25)],h,p,0)


def eclipse(arm):
    disc(arm,CX,CY,112,9,'wrap',.15,-.52)
    for r in (82,100):
        ridge(arm,arc(CX,CY,r,.83),10.4,'goldflat',0,loop=True)
    for i in range(112):
        a = tau*i/112
        end = 83+23*(.5+.5*sin(i*7.81+sin(i*2.1)))**2
        ray = lambda r,w: (CX+r*cos(a),CY+r*sin(a),w)
        ridge(arm,[ray(52,2),ray(70,1.3),ray(end,.12)],11.4,'blaze' if i%3 else 'molten',0)
    for r,h,p in [(70,12,'blaze'),(66,13,'molten'),(62,14,'whitehot'),(57,15,'void')]:
        disc(arm,CX,CY,r,h,p,0)
    for i in range(71):
        t = tau*i/71
        tip = 69+11*(.5+.5*sin(i*2.73))
        ridge(arm,[(CX+cos(a)*r,CY+sin(a)*r,w) for a,r,w in ((t,59,2.4),(t+.016,65,1.8),(t-.017,tip,.14))],
              14.6,'whitehot' if i%3 else 'molten',0)
    for way in (-1,1):
        ridge(arm,[(CX+way*59,CY,2.2),(CX+way*113,CY,.18)],16,'whitehot',0)
        y = CY+way*85
        disc(arm,CX,y,14,13,'blaze',0)
        disc(arm,CX,y,12,14,'whitehot',0)
        disc(arm,CX,y,9,15,'void',0)
    for a,b in [(34,72),(105,147),(155,165),(198,228),(286,323)]:
        strip(arm,arc(CX,CY,188,7.5,a,b,24),[(0,4,'ember',0),(.19,7,'molten',0),(.43,8,'whitehot',0),
                                          (.61,8,'blaze',0),(.8,7,'ember',0),(1,4,'ember',0)],.2)


def sword():
    arm = Shape()
    grip(arm)
    guard(arm)
    blade(arm,False)
    return finish(arm)


def burning():
    arm = Shape()
    grip(arm)
    guard(arm)
    blade(arm,True)
    eclipse(arm)
    return finish(arm)


def flames():
    """Forked tongues and shed sparks. Separate from the blade and without a contour."""
    arm = Shape()
    # Flames counted across the back in phase III. Each section runs parallel
    # to the blade below it, tapering and curling back into the wind.
    roof = np.array([(x-17,a) for x,a,_ in SPINE]+[(x,a-3) for x,a,_ in HOT if x>1140])
    tongues = [
        [(777,0,54),(781,16,33),(792,33,18),(788,49,11),(772,72,.2)],
        [(843,0,67),(835,20,48),(823,35,24),(827,57,11),(813,76,.2)],
        [(944,0,123),(936,37,103),(947,61,82),(982,90,67),(1003,130,44),(996,157,24),(973,181,9),(968,197,.2)],
        [(1069,0,69),(1071,21,51),(1082,45,26),(1081,69,10),(1065,85,.2)],
        [(1190,0,123),(1199,39,86),(1220,68,65),(1221,99,34),(1193,133,16),(1159,165,.2)],
        [(1163,0,62),(1166,39,44),(1177,79,17),(1167,96,.2)],
        [(1294,0,63),(1306,34,29),(1285,71,.2)],
        [(1430,0,134),(1414,43,91),(1414,82,76),(1441,115,76),(1486,162,51),(1499,188,27),(1482,214,7),(1469,223,.2)],
        [(1381,0,68),(1383,43,43),(1355,79,17),(1324,119,.2)],
        [(1425,0,60),(1465,45,39),(1487,84,19),(1521,113,.2)],
        [(1600,0,96),(1603,28,69),(1621,63,42),(1616,82,23),(1588,112,.2)],
        [(1698,0,80),(1694,37,62),(1737,62,64),(1745,91,43),(1721,120,18),(1686,149,.2)],
        [(1801,0,58),(1808,31,38),(1837,58,16),(1841,76,.2)],
        [(1882,0,75),(1898,19,52),(1924,45,27),(1932,69,11),(1924,89,.2)]]
    bands = [('ember',1,1),('blaze',.91,.86),('molten',.74,.71),('whitehot',.38,.38)]
    for k,tongue in enumerate(tongues):
        # Follow the bend of the same flame at each height. At its tip each
        # colour retreats under the next, leaving a narrow orange rim.
        curve = smooth(tongue,7)
        tall = curve[-1,1]
        for j,(paint,high,wide) in enumerate(bands):
            if j==3 and tall<100:
                continue
            edges = []
            for height in np.linspace(0,tall*high,32):
                x = np.interp(height,curve[:,1],curve[:,0])
                w = np.interp(height,curve[:,1],curve[:,2])
                t = height/(tall*high)
                u = (1-t**(6-j))**.75 if j else 1
                gust = sin(tau*height/tall+k)*w*.12
                x += gust*(1+.14*j)
                if j==3:
                    x += sin(pi*t*1.7)*w*.15
                w = max(.14,w*wide*u)
                xx = np.array([x-w,x+w])
                yy = np.interp(xx,*roof.T)-height+1
                edges.append((np.array([xx[0],yy[0]]),np.array([xx[1],yy[1]]),1))
            d = 3+j*2.5+.04*k
            section(arm,edges,[(0,d-.55,paint,0),(.5,d,paint,0),(1,d-.55,paint,0)],0)
    paths = [
        [(660,223,.1),(709,238,9),(754,231,14),(806,205,15),(856,199,16),(886,207,13),(925,241,13),
         (973,266,12),(1012,268,12),(1058,255,15),(1106,228,6),(1148,222,3),(1194,231,.2)],
        [(720,246,.2),(764,247,4),(803,211,6),(835,191,4),(883,193,9),(922,230,.2)],
        [(750,230,.25),(819,177,2),(863,173,3),(901,182,7),(927,203,4),(929,221,.2)],
        [(868,230,.2),(912,256,4),(955,265,.3)],
        [(937,258,.2),(1002,279,6),(1077,285,5),(1148,270,14),(1196,244,16),(1234,208,12),
         (1264,185,8),(1309,171,3),(1352,171,.2)],
        [(1101,290,.2),(1176,269,6),(1223,249,11),(1249,225,.2)],
        [(1193,241,.2),(1254,192,2),(1318,160,6),(1360,157,4),(1397,169,5),(1405,176,.2)],
        [(1346,171,.2),(1390,179,6),(1440,193,2),(1474,193,.2)],
        [(1301,271,.15),(1324,244,6),(1355,228,7),(1390,222,9),(1450,213,16),(1505,192,19),
         (1548,153,23),(1594,121,17),(1640,106,8),(1691,99,3),(1744,107,.15)],
        [(1380,226,.2),(1452,225,8),(1528,222,10),(1572,197,8),(1586,165,3),(1626,130,.2)],
        [(1500,193,.2),(1540,139,5),(1596,105,4),(1642,97,2),(1681,99,.2)],
        [(1614,127,.25),(1680,112,7),(1726,125,.2)],
        [(1642,111,.2),(1698,102,4),(1744,109,5),(1790,122,7),(1838,123,6),(1868,106,4),(1880,85,.2)],
        [(1749,127,.2),(1783,134,5),(1815,136,2),(1855,118,.2)],
        [(1358,231,.2),(1415,229,4),(1463,242,6),(1527,264,7),(1585,274,5),(1647,263,6),
         (1693,238,11),(1724,207,8),(1750,194,3),(1782,193,.2)],
        [(842,299,.1),(879,296,6),(914,283,10),(939,266,8),(957,258,.2)],
        [(1024,310,.2),(1081,304,7),(1120,287,9),(1166,276,.2)],
        [(1262,312,.2),(1301,303,5),(1346,278,12),(1361,250,6),(1386,233,.2)],
        [(1480,293,.2),(1528,278,7),(1554,254,10),(1562,217,5),(1586,190,.2)],
        [(1738,249,.2),(1779,227,8),(1796,201,10),(1794,179,4),(1808,161,.2)]]
    for k,path in enumerate(paths):
        h = 3.8+(k%15)*.075
        strip(arm,smooth(path,6),[(0,h*.52,'ember',0),(.18,h*.84,'blaze',0),(.33,h,'molten',0),
                                 (.57,h,'blaze',0),(.82,h*.84,'ember',0),(1,h*.52,'ember',0)],0)
    sparks = [(787,164,19,3),(839,125,20,6),(886,141,11,2),(972,87,32,8),(953,106,15,3),(1051,170,55,6),
              (1124,167,32,5),(1185,110,28,4),(1284,125,21,4),(1336,190,18,4),(1325,97,16,4),
              (1427,119,43,8),(1477,49,16,3),(1507,74,17,3),(1618,51,25,4),(1641,170,42,7),(1683,180,13,2),
              (1719,141,13,3),(1804,53,26,5),(1831,170,33,4),(1871,53,65,8),(1934,86,30,6)]
    for x,y,l,r in sparks:
        path = [(x+l*t,y-t*l*.51+r*.46*sin(t*6),max(.1,k*r)) for t,k in ((-.5,0),(-.2,.76),(0,1),(.21,.7),(.5,0))]
        strip(arm,smooth(path,3),[(0,1,'ember',0),(.31,3,'molten',0),(.69,3,'ember',0),(1,1,'ember',0)],0)
    return finish(arm)


def saya(worn=False):
    """An open U section at the throat. The two lips close over the back beyond the split. worn: at his hip its edge is up, so the ends of the cord hang the other way."""
    arm = Shape()
    # A pair of fair curves along the two visible edges. The angle omitted
    # from the oval changes the depth of the shell, never its outer contour.
    stations = smooth([(732,250,425),(832,270,414),(932,283,408),(1032,291,404),(1132,295,401),(1232,296,398),
                       (1332,294,393),(1432,289,385),(1532,279,374),(1632,264,358),(1732,245,336),
                       (1832,216,303),(1900,189,265),(1940,169,235),(1970,151,211),(2000,134,188),(2030,122,170)],12)
    def cross(x):
        a,b = profile_at(stations,x)
        gap = .002+.36*(1+cos(pi*np.clip((x-1090)/164,0,1)))
        reach = cos(gap)/(sin(gap)**2.45+cos(gap)**2.45)**(1/2.45)
        h = (b-a)/(1+reach)
        return b-h,h,28-.006*(x-732),gap

    def shell(xs, paint, extra=0, cap=False):
        rings, tones = [], []
        for i,x in enumerate(xs):
            c,h,w,gap = cross(x)
            bevel = extra if cap else extra*min(1,.68+i*.22,.68+(len(xs)-i-1)*.22)
            taper = max(.04,1-((x-1970)/39)**2)**.5 if x>1970 else 1
            # Keep the faces under the lacquer highlight aligned as the slot closes.
            side = np.r_[np.linspace(gap,.81,7,endpoint=False),np.linspace(.81,1.37,16,endpoint=False),
                         np.linspace(1.37,pi,15)]
            angles = np.r_[side,tau-side[-2::-1]] if not cap else np.linspace(0,tau,72,endpoint=False)
            u,v = np.sin(angles),np.cos(angles)
            sq = (abs(u)**2.45+abs(v)**2.45)**(-1/2.45)
            rim = 7*max(0,1-(x-732)/44)
            ring = [point(x+rim*z*z,c-(h+bevel)*z*taper,(w+bevel)*y*taper) for y,z in zip(u*sq,v*sq)]
            if paint=='gold':
                shade = .07+.79*v+.45*np.exp(-((v-.34)/.16)**2)
            else:
                reach = v[0]*sq[0]
                z = (1-reach+2*v*sq)/(1+reach)
                gleam = np.exp(-((z-.49-.025*sin(x*.005))/.163)**2)
                shade = -.39+.25*z+gleam*(1.05+.08*cos(x*.007))
            if not cap:
                ring += [point(x+rim*z*z,c-(h-5)*z,(w-6)*y) for y,z in zip((u*sq)[::-1],(v*sq)[::-1])]
                shade = np.r_[shade,-np.ones(len(angles))]
            rings.append(ring)
            tones.append(shade)
        drawn(arm,lambda: arm.loft(rings,lambda i,j: 'wrap' if 75<=j<149 else paint),.24,tones)
    shell(np.linspace(735,1923,161),'lacquer')
    for x,w in [(732,34),(809,13),(941,22)]:
        shell(np.linspace(x,x+w,11),'gold',3)
    shell(np.linspace(1922,1973,12),'gold',2)
    shell(1970+39*np.sin(np.linspace(.05,pi/2,22)),'gold',2,True)
    # A pair of chased lines where the cap clasps the lacquer.
    for x,paint in ((1924,'plumline'),(1930,'gold')):
        c,h,w,_ = cross(x)
        rim = []
        for t in np.linspace(0,tau,56,endpoint=False):
            u,v = sin(t),cos(t)
            sq = (abs(u)**2.45+abs(v)**2.45)**(-1/2.45)
            rim.append(point(x,c-(h+2)*v*sq,(w+2)*u*sq))
        drawn(arm,lambda: arm.cord(rim,1.35,paint,6,True),.06,.9)
    # Close the seam beyond the slot.
    ridge(arm,[(x,a+2,2) for x,a,b in stations if 1250<=x<=1924],3,'lacquer',0)
    for i in range(3):
        x = 840+i*10
        c,h,w,gap = cross(x)
        path = [point(x+4*cos(t),c-(h+3)*cos(t),(w+4)*sin(t)) for t in np.linspace(gap,tau-gap,40)]
        drawn(arm,lambda: arm.cord(path,6,'ribbon',8),.25,.1)
    c = cross(851)[0]
    hang = (lambda y: 2*c-y) if worn else (lambda y: y)
    knot(arm,851,hang(410),.77)
    for dx in (0,31):
        tail = [(851,414,5),(857+dx*.3,440,6),(890+dx*.6,455,5),(930+dx,462-dx*.55,4),(956+dx,475-dx*.55,.2)]
        ridge(arm,smooth([(x,hang(y),w) for x,y,w in tail]),4,'ribbon',.28)
    return finish(arm)




def fan(arm):
    """The gold ribs are laid into the crests of the folded silk."""
    pivot = np.array([427,353])
    rim = [(466,171),(487,172),(500,182),(524,185),(540,197),(548,207),(571,221),(583,244),(603,271),(612,302),
           (611,311),(619,339),(615,377),(607,412),(595,439),(578,469),(552,494),(525,519),(497,526),(474,537),(460,540)]
    ribs = [0,3,6,8,11,13,15,17,20]
    rings,tones = [],[]
    for i,p in enumerate(rim):
        d = np.array(p)-pivot
        u = (i in ribs)
        fold = 22 if u else 14
        levels = [(.04,20),(.89,fold),(.905,fold+1),(.97,fold+1),(1,fold-2)]
        rings.append([point(*(pivot+d*f),s*h) for s in (-1,1) for f,h in (levels if s<0 else levels[::-1])])
        shade = [.08,.4 if u else -.72,.48 if u else -.16,.25 if u else -.2,-.2]
        tones.append(shade+shade[::-1])
    paint = ['wrap','gold','scarlet','scarlet','lining','scarlet','scarlet','gold','wrap','wrap']
    drawn(arm,lambda: arm.loft(rings,lambda i,j: paint[j]),.42,tones)
    for i in ribs:
        d = np.array(rim[i])-pivot
        ridge(arm,[(*pivot,5.6),(*(pivot+d*.91),4.5)],26,'gold',.28)
    for i in range(len(ribs)-1):
        d = (np.array(rim[ribs[i]])+rim[ribs[i+1]])/2-pivot
        ridge(arm,[(*pivot,.2),(*(pivot+d*.66),2.5),(*(pivot+d*.92),.35)],19,'plumline',.14,-.6)
    for i in ribs:
        d = np.array(rim[i])-pivot
        ridge(arm,[(*(pivot+d*.91),1.5),(*(pivot+d),.7)],24,'lining',.02)
    disc(arm,427,353,27,38,'gold',.4)
    ridge(arm,arc(427,353,26,1.5),39,'seam',0,loop=True)
    disc(arm,427,353,17,42,'gold',.28,.38)
    ridge(arm,arc(427,353,16,1),43,'plumline',0,loop=True)


def tassels(arm):
    """The cord passes around the pommel and comes through the knot in two ends."""
    for side in (-1,1):
        path = [point(87-side*13*sin(t),353+77*t/pi,side*37*(1-t/pi)) for t in np.linspace(0,pi,17)]
        drawn(arm,lambda: arm.cord(path,7,'wine',n=10),.36,.2)
        root = 86+side*23
        path = [point(x,y) for x,y in smooth([(86,430),(86+side*15,451),(root,490)])]
        drawn(arm,lambda: arm.cord(path,7,'wine',n=10),.32,.18)
        for start,end,r in [(484,504,16),(503,517,17)]:
            rings = [(-y,k*r,k*r) for y,k in [(start,.8),(start+4,1),(end-3,1),(end,.89)]]
            drawn(arm,lambda: arm.profile(point(root,0),X,Y,rings,['gold']*3,n=16),.39,lambda p: .25-.055*(p[:,0]-root))
        rings,tones = [],[]
        for y,r in [(512,12),(526,18),(548,23),(573,27),(595,30),(599,28)]:
            ring,tone = [],[]
            for i in range(48):
                a = tau*i/48
                thick = r*(1+.054*cos(16*a))
                ring.append(point(root+side*(y-512)*.088+thick*cos(a),y+(5*abs(sin(a))-cos(16*a))*(y-512)/87,thick*sin(a)))
                tone.append(.3+.55*cos(16*a)-.38*cos(a)-.005*(y-530))
            rings.append(ring)
            tones.append(tone)
        drawn(arm,lambda: arm.loft(rings,lambda i,j: 'ivory'),.38,tones)
    knot(arm,86,431,1.19,'wine')


# The lower edge turns upwards to form the last breaker. Above it the narrow
# hook between the first two fingers of foam is open right through.
WAVE = [(586,304),(640,308),(720,316),(800,322),(880,326),(960,327),(1040,325),(1120,320),
        (1200,312),(1280,300),(1360,284),(1440,265),(1520,245),(1560,236),(1587,234)]
HOOK = [(1587,234),(1616,248),(1650,257),(1674,258),(1701,253),(1724,242),(1743,222),(1747,201),
        (1736,184),(1726,179),(1717,180),(1715,188),(1724,193),(1724,200),(1715,208),(1704,209),(1689,199),(1686,192),
        (1687,178),(1661,174),(1644,177),(1620,190),(1619,193),(1626,199),(1621,211),(1607,214),(1599,211),(1589,198),
        (1588,189),(1594,173),(1617,151),(1630,146),(1651,131),(1672,126),(1685,113),(1709,101),(1746,92),
        (1786,91),(1826,98),(1857,109),(1905,139),(1926,160),(1944,185),(1959,216),(1970,266)]
SURF = [(603,445),(640,450),(720,460),(800,468),(880,473),(960,476),(1040,478),(1120,478),(1200,477),
        (1280,475),(1360,471),(1440,464),(1520,457),(1600,446),(1680,431),(1760,409),(1800,394),
        (1840,373),(1880,344),(1914,303),(1929,266),(1932,231)]


def foam(arm):
    # The curl is carried by the broad gold edge, which narrows to a hook.
    ridge(arm,smooth([(1676,128,1),(1701,111,5),(1746,98,5),(1786,97,5),(1826,104,5),(1858,116,6),
                      (1900,142,6),(1921,163,6),(1941,189,5),(1955,216,5),(1970,266,.3)]),19,'gold',.21)
    fingers = [
        [(1625,198,1),(1617,204,7),(1608,204,10),(1601,197,11),(1604,182,13),(1623,163,14),(1647,151,15),
         (1670,142,16),(1707,130,20),(1739,123,20),(1772,120,20),(1810,125,19),(1850,135,13),(1872,145,.2)],
        [(1722,193,.3),(1713,199,8),(1701,195,12),(1700,176,14),(1713,154,16),(1742,136,17),(1770,131,14),(1798,134,.3)],
        [(1776,160,.2),(1771,168,6),(1763,163,10),(1769,148,11),(1794,137,15),(1826,141,17),
         (1860,159,18),(1888,187,19),(1907,223,16),(1911,253,10),(1901,292,.5)],
        [(1837,234,1),(1827,238,8),(1822,229,11),(1829,215,12),(1850,208,13),(1871,207,13),(1892,216,12),
         (1908,239,11),(1910,266,10),(1893,303,.2)],
        [(1852,229,.2),(1855,218,8),(1867,209,11),(1884,211,9),(1901,224,.2)]]
    for i,curve in enumerate(fingers):
        relief(arm,smooth(curve,5),22+i*2)


def relief(arm, path, h):
    strip(arm,path,[(0,h-1,'seam',0),(.065,h,'gold',.17),(.18,h+.2,'ivory',.24),(.43,h+1,'ivory',.75),
                    (.8,h+.2,'gold',.06),(.93,h,'seam',.28),(1,h-1,'seam',0)],.12)


def waves(arm):
    # The crests overlap like scales. Their feet are buried in the gold edge.
    arcs = [(674,404,751,369,831,405),(1042,411,1158,366,1210,372),(1170,399,1290,343,1411,406),
            (1508,357,1617,300,1675,319),(1633,340,1762,280,1860,329),(642,430,714,404,794,451),
            (761,446,843,405,919,449),(923,456,1018,410,1101,449),(1080,455,1231,382,1360,442),
            (1462,403,1585,335,1642,351),(1538,426,1716,329,1804,363),(1326,449,1447,388,1532,434)]
    for i,(x0,y0,x,y,x1,y1) in enumerate(arcs):
        path = []
        for t in np.linspace(-1,1,40):
            u = x+t*(x1-x if t>=0 else x-x0)
            v = y+((y1 if t>=0 else y0)-y)*t*t
            w = 11 if x1-x0<220 else 14
            limit = np.interp(u,*np.array(SURF).T)-14
            path.append((u,min(v+w,limit),w*min(1,(1.03-abs(t))*5)))
        relief(arm,path,15+i*.63)
        if i in (2,6,7,8,10,11):
            ridge(arm,[(u,v+1.65*w,2.5) for u,v,w in path[9:31]],15.6+i*.63,'gold' if i in (6,7,11) else 'wine',.14,.31)
    outer = smooth(SURF)
    d = np.gradient(outer,axis=0)
    normal = np.column_stack((d[:,1],-d[:,0]))/np.linalg.norm(d,axis=1)[:,None]
    edges = [(pt+offset*28,pt,1) for pt,offset in zip(outer,normal)]
    section(arm,edges,[(0,24,'seam',-.17),(.055,26,'gold',.98),(.16,26,'gold',.47),(.67,25,'gold',.06),
                       (.92,16,'gold',.84),(1,1,'gold',.44)],.32)


def wave_blade():
    arm = Shape()
    grip(arm,True)
    tassels(arm)
    fan(arm)
    outline = [*smooth(WAVE)[:-1],*smooth(HOOK)[:-1],HOOK[-1],(1945,239),*smooth(SURF)[::-1]]
    def body(x,z):
        return min(13,1+max(0,np.interp(x,*np.array(SURF).T)+z)) if x<1914 else 9
    drawn(arm,lambda: panel(arm,[(x,-y) for x,y in outline],'wine',cell=24,lift=(lambda x,z: -body(x,z),body),edge='plumline'),.33,
          lambda q: np.clip(((-q[:,2]-340)*.008-(q[:,0]-900)*.00096)-.26,-1,.35))
    lip = [(x,y+9,9) for x,y in [(634,307),*WAVE[1:]]]+[(1616,257,8),(1650,266,8),(1680,265,8),(1710,259,8),
                                     (1740,240,7),(1754,208,6),(1741,181,6),(1723,174,.2)]
    ridge(arm,smooth(lip),15,'wine',.21,.44)
    ridge(arm,[(624,305,12),(625,345,12),(623,390,12),(616,427,12)],19,'gold',.32)
    disc(arm,1451,326,42,20,'gold',.42,.33)
    ridge(arm,arc(1451,326,42,1.3),20,'seam',0,loop=True)
    waves(arm)
    foam(arm)
    return finish(arm,True)

