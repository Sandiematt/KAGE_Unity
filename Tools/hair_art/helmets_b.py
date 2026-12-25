"""How the other seven helmets sit on the sprite Kage. The keys are explained in helmets.py.

All of them are traced plane by plane over their portraits (the same shapes, places and colours): the baked regions break up into
blotches at the size of the sheets, where a trim line is two pixels wide. All points are portrait pixels. The fire of the two Legendary
ones is a picture in the same pixels, so their plates stay where the portrait has them, and LegendaryHelmetFire.cs repeats their scale,
tilt and move: keep them alike.
"""
import math

from shapely.geometry import LineString, Point, Polygon
from shapely.ops import unary_union

from head import through
from helmets import HEAD, SEAM, Fit, part

CREAM, CREAMDARK, CREAMLIT = '#eed7b6', '#c6a78c', '#fae9cf'
# The dark behind the plates of a neck guard, so no slit opens between two of them, and the nape from the lowest plate to the neck.
LINING = [(172,232),(236,232),(238,284),(212,321),(196,327),(172,330),(148,330),(166,282)]
NAPE = [(205,235),(290,235),(290,330),(258,342),(242,341),(226,331),(208,317)]

SHADE = [[Fit({})(p) for p in NAPE]]
PX = Fit({}).k/37.5            # mm a portrait pixel


class Drawing:
    """Planes in painter's order. A part gets an ink line where it lies on another one, never beyond the silhouette."""

    def __init__(self):
        self.parts = []

    def part(self, points, colour, line=2.6, on=None):
        """A closed shape. `on` keeps it inside another shape."""
        shape = points if hasattr(points,'geom_type') else Polygon(points)
        shape = shape.buffer(0) if on is None else shape.buffer(0).intersection(on)
        self.parts.append(part(shape,colour,line=line))
        return shape

    def flat(self, points, colour, on=None):
        """A plane on what is there already: no ink round it."""
        return self.part(points,colour,0,on)

    def trim(self, points, width, colour, line=0, on=None, smooth=True):
        """A band along a line."""
        run = LineString(through(points,4) if smooth and len(points)>2 else points)
        return self.part(run.buffer(width/2,cap_style=2,join_style=2,mitre_limit=3),colour,line,on)

    def whole(self):
        """Everything drawn so far."""
        return unary_union([p['shape'] for p in self.parts])

    def rivet(self, x, y, r=5.6, colour=CREAM, dark=CREAMDARK):
        self.part(Point(x,y).buffer(r,8),dark,2)
        self.flat(Point(x-1,y-1.2).buffer(r*.68,8),colour)


def tassel(name, x, y, length, widths, paint, streaks):
    """A thing that hangs: a short ribbon on a chain of its own, so nothing beside it bends with it. length in portrait pixels, widths in mm."""
    n = len(widths)-1
    return dict(name=name,root=(x,y),links=n,step=length*PX/n,widths=widths,paint=paint,streaks=streaks,edge=None,depth=.3,over=0,
                droop=30,sag=0,curl=0,stiff=.16,drag=.8,gravity=.03,wind=.05,wave=.04,waveHz=.7,lift=.35,leash=.42*length*PX)


def ellipse(x, y, rx, ry, turn=0, n=28):
    c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    return [(x+rx*math.cos(a)*c-ry*math.sin(a)*s, y+rx*math.cos(a)*s+ry*math.sin(a)*c) for a in (math.tau*k/n for k in range(n))]


def curve(*points):
    """A closed outline: a list is a smooth run, a pair a corner."""
    out = []
    for p in points:
        out += through(p,4) if isinstance(p,list) else [p]
    return out


def iris_fold():
    d = Drawing()
    lit, mid, base, deep, night, edge = '#9a648f', '#794675', '#5c345b', '#41263f', '#26192e', '#be86b3'
    d.flat(LINING,HEAD)
    # neck guard, the lowest plate first
    for plate,trim,shade in (
            ([(158,288),(224,284),(212,320),(184,315),(160,320),(139,331)],[(139,330),(160,318),(185,313),(212,317),(221,290)],[(158,288),(224,284),(221,296),(152,301)]),
            ([(172,250),(226,246),(248,206),(274,212),(247,292),(212,285),(180,284),(144,298)],[(144,297),(164,287),(200,282),(245,288),(271,214)],[(172,250),(226,246),(222,260),(160,266)])):
        d.part(plate,base)
        d.flat(shade,deep)
        d.trim(trim[:4],6,CREAM)
        d.trim(trim[3:],6,CREAMDARK)
    d.part([(240,142),(262,128),(330,128),(348,146),(352,190),(300,206),(240,196)],night)
    # the bowl with the first plate, its brim and the peak over the brow
    top = d.part([(186,190),(300,190),(356,190),(374,216),(386,247),(364,236),(347,222),(326,222),(302,217),(272,209),(248,208),(222,248),(182,246),(160,250),(138,262)],base)
    d.flat([(186,190),(356,190),(362,200),(300,203),(240,199),(178,204)],deep)
    d.flat([(163,229),(176,209),(214,205),(204,238),(182,240)],mid)
    d.trim([(138,261),(160,250),(184,245),(220,246)],6.2,CREAM,on=top)
    d.trim([(219,249),(247,204)],6.2,CREAM,on=top)
    d.trim([(246,205),(264,204),(284,208),(306,215)],5.6,CREAM,on=top)
    d.trim([(334,216),(342,208),(352,203),(366,221),(385,247)],5.6,CREAM,on=top,smooth=False)
    # three folded petals of steel: each a light plane, a dark one, a ridge between them
    petal = d.part([(104,111),(206,103),(248,138),(302,197),(240,194),(174,189)],lit)
    d.flat([(104,111),(228,159),(302,197),(240,194),(174,189)],base)
    d.flat([(216,160),(228,159),(302,197),(240,194),(200,191)],deep)
    d.flat([(104,111),(206,103),(212,109),(140,115)],edge)
    d.trim([(104,111),(162,134),(228,160),(302,198)],5,CREAM,on=petal)
    petal = d.part([(279,22),(334,106),(329,150),(319,184),(306,194),(237,107)],lit)
    d.flat([(279,22),(334,106),(329,150),(319,184),(313,182),(306,130),(297,88)],mid)
    d.flat([(334,106),(329,150),(319,184),(313,182),(310,132)],base)
    d.flat([(237,107),(296,134),(307,146),(313,182),(306,194)],base)
    d.flat([(279,22),(237,107),(246,107),(281,40)],edge)
    d.trim([(279,22),(297,88),(306,130),(314,184)],5,CREAM,on=petal)
    petal = d.part([(353,107),(418,113),(376,187),(346,193),(330,195),(325,184),(335,146)],lit)
    d.flat([(418,113),(376,187),(346,193),(330,195),(370,150)],deep)
    d.flat([(418,113),(394,158),(372,160),(376,146)],base)
    d.flat([(353,107),(418,113),(404,119),(355,115)],edge)
    d.trim([(418,113),(370,151),(330,195)],5,CREAM,on=petal)
    # the blossom that holds them
    for leaf,shade in (([(295,203),(300,195),(311,195),(318,203),(309,212),(298,211)],[(295,203),(318,203),(309,212),(298,211)]),
                       ([(318,203),(325,195),(334,198),(338,206),(331,212),(323,210)],[(318,203),(338,206),(331,212),(323,210)]),
                       ([(315,175),(325,188),(319,203),(306,189)],[(315,175),(325,188),(319,203)]),
                       ([(318,203),(330,214),(323,227),(310,215)],[(318,203),(330,214),(323,227)])):
        d.part(leaf,CREAMLIT,3)
        d.flat(shade,CREAMDARK)
    for x,y in ((211,226),(233,268),(200,300)):
        d.rivet(x,y)
    return dict(parts=d.parts,shade=SHADE)


def night_moth():
    d = Drawing()
    lilac, pale, mauve, base, night = '#be86b3', '#e0b7d0', '#5c345b', '#41263f', '#26192e'
    d.flat(LINING,HEAD)
    d.part([(150,276),(254,258),(249,289),(220,285),(186,284),(160,288),(136,302)],base)
    d.trim([(136,301),(160,288),(188,283),(248,287)],6,CREAM)
    d.trim([(247,290),(253,262)],6,CREAMDARK)
    d.part([(156,290),(232,284),(222,322),(196,317),(162,321),(127,342)],base)
    d.trim([(127,341),(160,320),(194,315),(222,319)],6.4,CREAM)
    d.trim([(220,322),(230,288)],6.4,CREAMDARK)
    d.rivet(207,302)
    # bowl, from under the wing to the peak over the brow
    bowl = d.part(curve([(256,122),(285,119),(312,125),(338,138),(362,158),(384,172),(394,194),(397,218)],(390,240),[(374,218),(350,204),(325,200),(302,205)],(290,190)),mauve)
    d.flat(curve([(276,124),(310,132),(340,150),(362,176)],[(352,184),(330,172),(300,146)]),'#794675',on=bowl)
    d.trim([(256,122),(285,119),(312,125),(338,138),(362,158)],5,lilac,on=bowl)
    # lower wing
    wing = d.part(curve([(109,276),(113,260),(123,243),(136,227),(152,216),(172,209)],[(210,203),(260,194),(300,192),(318,197)],[(306,201),(290,210),(276,228),(262,248),(245,264),(224,276),(200,283),(180,283),(162,277),(150,268),(139,262),(125,265)]),base)
    d.flat(curve((109,276),[(113,260),(123,243),(136,228)],[(130,246),(148,241),(164,246),(174,255),(192,261),(216,262),(242,253),(262,234),(276,212)],[(290,210),(276,228),(262,248),(245,264),(224,276),(200,283),(180,283),(162,277),(150,268),(139,262),(125,265)]),lilac,on=wing)
    d.trim([(109,276),(125,265),(139,262),(150,268),(162,277),(180,283),(200,283),(224,276),(245,264),(262,248),(276,228),(290,210),(306,201),(325,198),(350,203),(373,217),(389,238)],7.6,CREAM,line=2.4,on=unary_union([wing,bowl]))
    d.trim([(388,238),(396,212)],7,CREAMDARK,on=bowl)
    d.flat(ellipse(219,229,20.5,20),pale)
    d.flat(ellipse(219,229,11,11),night)
    # upper wing
    wing = d.part(curve([(71,79),(75,70),(88,64),(110,62),(140,66),(180,78),(215,95),(250,117),(285,143),(315,170),(335,184),(360,197)],[(330,194),(300,189),(270,191),(235,198),(200,208),(180,209),(155,206),(135,197),(124,184),(119,170),(107,162),(95,150),(91,135),(95,118),(92,105),(84,96)]),base)
    d.flat(curve([(116,66),(150,70),(186,86)],[(162,108),(156,132),(168,158),(196,178),(236,186)],[(236,196),(205,196),(176,188),(160,172),(155,155),(137,140),(132,125),(136,110),(125,93),(115,80)]),mauve,on=wing)
    d.flat(curve((60,90),(76,60),(118,60),[(115,80),(125,93),(137,110),(132,125),(137,140),(155,155),(160,172),(176,187),(205,195),(240,194),(300,186)],(300,200),(180,220),(100,190),(70,130)),lilac,on=wing)
    d.trim([(92,105),(95,118),(91,135),(95,150),(107,162),(119,170),(124,184),(135,197),(155,206),(180,209),(200,208),(235,198),(270,191)],7.4,pale,on=wing)
    d.trim([(84,96),(71,79),(75,70),(88,64),(110,62),(140,66),(180,78),(215,95),(250,117),(285,143),(315,170),(335,184),(360,197)],10.5,CREAM,on=wing)
    d.flat(ellipse(209,145,28.5,27),pale)
    d.flat(ellipse(209,145,15,14.5),night)
    # the combed feelers: solid blades with a bright quill and a few cuts
    for blade,quill,cuts in (
            (curve([(296,68),(322,76),(344,90),(360,109),(370,132),(376,158),(377,176)],[(366,172),(352,152),(338,130),(324,108),(308,86)]),[(296,68),(326,86),(350,116),(366,148),(372,176)],
             [((322,108),(334,104)),((332,124),(345,119)),((342,139),(355,134)),((340,86),(337,96)),((355,102),(350,111)),((367,124),(360,130))]),
            (curve([(382,75),(397,88),(407,108),(409,130),(402,150),(388,176)],[(381,172),(385,150),(387,128),(388,102)]),[(382,75),(396,98),(400,128),(394,152),(384,176)],
             [((386,112),(396,108)),((386,130),(397,126)),((384,148),(395,144))])):
        leaf = d.part(blade,CREAMDARK)
        for a,b in cuts:
            d.trim([a,b],2.6,SEAM,on=leaf)
        d.trim(quill,4,CREAMLIT,on=leaf)
    d.part(ellipse(377,190,14,21,-18),CREAM)
    d.part(ellipse(378,190,8.4,14.5,-18),CREAMDARK,2)
    d.flat(ellipse(375,185,4.4,8,-18),CREAMLIT)
    # the locks run up the middle of the feelers and on beyond them: each bends as a whole, and only a little
    sway = dict(stiff=.3,drag=.62,most=.11,sweep=.07)
    return dict(parts=d.parts,shade=SHADE,locks=[((374,178),(290,6),32,sway),((384,178),(400,-22),30,sway)])


def shrine_stag():
    d = Drawing()
    brown, warm, black, gold, golddark = '#362016', '#5a341b', '#0f0b0a', '#e0aa52', '#ab7128'
    horn, hornlit, horndark = '#e3b968', '#fbe0a0', '#b07a35'
    d.flat([(190,190),(256,220),(256,286),(210,284),(168,288),(190,250)],HEAD)
    # plates of the neck guard, from below
    plate = d.part([(180,248),(262,246),(256,292),(210,287),(166,292),(129,301)],brown)
    d.flat([(196,254),(262,250),(258,270),(182,274)],warm,on=plate)
    d.trim([(129,300),(166,290),(210,286),(258,290)],6,gold,on=plate)
    d.trim([(129,301),(182,248)],7.5,gold,on=plate)
    plate = d.part([(206,182),(264,210),(258,243),(230,236),(200,234),(172,235),(147,239)],brown)
    d.flat([(206,192),(262,212),(258,226),(196,214)],warm,on=plate)
    d.trim([(147,238),(172,233),(202,232),(258,241)],6.2,gold,on=plate)
    d.trim([(147,239),(210,182)],7.5,gold,on=plate)
    d.part([(186,157),(232,172),(264,211),(234,212),(200,190)],black)
    bowl = d.part(curve((184,156),[(245,147),(284,143),(314,150),(340,167),(366,200)],(379,226),(387,250),[(362,237),(326,222),(290,214),(262,212)],[(244,192),(220,173),(184,156)]),brown)
    d.flat(curve([(292,146),(318,154),(342,172),(364,202)],[(344,190),(318,172),(296,156)]),warm,on=bowl)
    d.trim([(184,157),(218,171),(242,190),(263,211)],7,gold,on=bowl)
    d.trim([(261,210),(292,212),(328,221),(362,235),(388,251)],7,gold,on=bowl)
    d.trim([(184,156),(245,147),(284,143),(314,150),(340,167),(366,200)],5,golddark,on=bowl)
    # far antler, then the near one: a flat blade, lit above, dark below
    far = d.part(curve([(371,11),(386,30),(399,55),(408,80),(411,102)],[(402,121),(391,140),(385,162),(379,184),(371,206)],[(356,184),(362,166),(364,146),(360,129),(350,112),(337,88)],[(352,97),(377,117)],[(385,100),(388,80),(384,55),(378,32)]),horn)
    d.flat(curve([(371,11),(386,30),(399,55),(408,80),(411,102)],[(402,121),(391,140),(385,162),(379,184),(371,206)],[(374,180),(378,150),(388,126),(400,102),(396,72),(386,42)]),hornlit,on=far)
    d.flat(curve([(337,88),(350,112),(360,129),(364,146),(362,166),(356,184)],[(368,184),(371,164),(372,144),(367,126),(355,108)]),horndark,on=far)
    near = d.part(curve([(160,43),(168,63),(186,85)],[(184,66),(187,44),(195,23),(206,8)],[(201,30),(202,55),(207,78),(217,95),(231,108),(245,119)],(244,100),(249,81),[(258,98),(266,118),(272,134)],[(287,149),(306,167),(326,179),(346,188)],(366,226),[(348,216),(328,204),(308,197),(292,186)],[(282,173),(268,160),(250,150),(220,139),(194,127),(176,112),(164,92),(156,66),(157,52)]),horn)
    d.flat(curve([(157,52),(156,66),(164,92),(176,112),(194,127),(220,139),(250,150),(268,160),(282,173),(292,186)],[(308,197),(328,204),(348,216),(366,226)],[(352,206),(330,194),(300,180),(280,162),(258,146),(224,130),(196,117),(178,100),(166,74)]),horndark,on=near)
    d.flat(curve([(206,8),(201,30),(202,55),(207,78),(217,95),(231,108),(245,119),(272,134),(287,149),(306,167),(326,179),(346,188)],[(324,185),(300,174),(276,152),(240,128),(214,108),(200,84),(194,54),(196,30)]),hornlit,on=near)
    d.flat(curve([(160,43),(168,63),(186,85),(204,102)],[(184,95),(168,76),(159,56)]),hornlit,on=near)
    # the shrine's jewel where they meet
    d.part(curve([(340,190),(344,181),(354,177),(364,182),(370,194),(371,208)],(365,227),[(352,214),(344,202)]),hornlit)
    d.part(ellipse(357,197,8.6,13.5,-14),'#a8402c',2.4)
    d.flat(ellipse(354,191,3.2,4.6,-14),'#e88a62')
    # cord, knot and tassels
    cord, bell, belldark = '#b24a30', '#d99a4e', '#a5672c'
    d.trim([(216,248),(268,251)],7.4,cord,line=2.4)
    for x in (204,221):
        d.part(Point(x,249).buffer(11.5,10).difference(Point(x,249).buffer(4.6,8)),cord,2.2)
    d.part([(256,216),(287,220),(284,248),(253,244)],gold,3)
    d.flat([(256,216),(287,220),(286,226),(256,222)],hornlit)
    d.rivet(270,232,6.4,hornlit,warm)
    tails = [tassel(f'Tassel {k}',x,y,length,[.3,.5,.44,.6,.7],(bell,belldark),[(-1,1,0,.4,cord)]) for k,(x,y,length) in enumerate(((205,257,48),(222,258,54),(269,253,46)))]
    return dict(parts=d.parts,shade=SHADE,tails=tails)


def sun_fan():
    d = Drawing()
    lit, dark, deep, edge = '#fbc23f', '#b5761d', '#7c4a14', '#ffe08a'
    brown, brownlit, browndark = '#6f3d20', '#8f5430', '#3e2114'
    d.flat(LINING,HEAD)
    for plate,trim,shade in (
            ([(148,298),(230,286),(220,320),(190,315),(160,320),(125,335)],[(125,334),(160,318),(190,313),(219,317),(228,290)],[(148,298),(230,286),(226,299),(142,308)]),
            ([(164,250),(256,250),(244,288),(214,280),(186,278),(160,284),(132,299)],[(132,298),(160,282),(188,276),(243,285),(252,256)],[(164,250),(256,250),(252,264),(156,264)])):
        d.part(plate,brown)
        d.flat(shade,browndark)
        d.trim(trim[:4],6.4,CREAM)
        d.trim(trim[3:],6.4,CREAMDARK)
    top = d.part(curve((184,184),(366,190),[(378,212),(387,232),(391,246)],[(372,232),(345,220),(314,215),(286,218),(268,225)],(256,254),[(226,241),(196,236),(166,241),(138,254)]),brown)
    d.flat([(184,184),(366,190),(372,202),(300,206),(176,204)],browndark,on=top)
    d.flat([(166,226),(178,210),(236,208),(228,232),(196,229)],brownlit,on=top)
    d.trim([(138,252),(166,239),(196,234),(226,239),(256,251)],7,CREAM,on=top)
    d.trim([(253,254),(268,218)],7,CREAM,on=top)
    d.trim([(264,223),(286,214),(314,210),(345,215),(371,228),(391,248)],10,CREAM,on=top)
    d.trim([(264,226),(286,217.5),(314,213.5),(345,218.5),(371,231.5),(391,251)],4,CREAMDARK,on=top)
    # the fan: pleats lit and dark by turns, open between its ribs over the hub
    rim = [(104,186),(110,172),(121,143),(134,114),(152,91),(173,68),(196,54),(220,40),(243,33),(267,25),(288,26),(310,25),(328,31),(348,40),(367,48),(382,64),(399,78),(411,97),(424,117),(428,138),(436,156),(437,169)]
    hub = (314,204)
    def inner(p):
        """Where the pleat's edge meets the open half circle over the hub."""
        a, b = 0, 1
        for _ in range(30):
            t = (a+b)/2
            x, y = hub[0]+(p[0]-hub[0])*t, hub[1]+(p[1]-hub[1])*t
            a, b = (t,b) if ((x-304)/68)**2+((y-197)/62)**2<1 else (a,t)
        return x, y
    ring = [inner(p) for p in rim]
    d.part(rim+[(350,204),(278,204)],browndark)
    for x,y in ring[1:-1:2]:
        d.trim([hub,(x,y)],5.6,'#d99a2e')
    d.part(rim+ring[::-1],dark,2)
    for i in range(1,len(rim)-1,2):
        (x,y), (u,v), end = rim[i], rim[i+1], ring[i+1]
        d.flat([(x,y),(u,v),end,ring[i]],lit)
        d.flat([(u,v),(u+(x-u)*.16,v+(y-v)*.16),end],edge)
    d.flat([rim[0],rim[1],ring[1],ring[0]],deep)
    d.flat([rim[-2],rim[-1],ring[-1],ring[-2]],deep)
    small = d.part(curve([(277,200),(284,185),(296,173),(314,167),(332,173),(344,185),(351,199)],(338,209),(292,209)),CREAM)
    for x in (288,302,316,330,342):
        d.flat([(314,212),(x-2.6,164),(x+3.4,164)],CREAMDARK,on=small)
    d.rivet(229,264)
    d.rivet(204,300)
    return dict(parts=d.parts,shade=SHADE)


def torii_warden():
    d = Drawing()
    gold, goldlit, golddark, bronze, bronzedark, trim = '#cf902f', '#ecb346', '#865120', '#ab7128', '#5a341b', '#fbd47b'
    roof, roofdark, roofedge = '#4a3024', '#26150e', '#967d72'
    d.flat(LINING,HEAD)
    for plate,line,shade in (
            ([(150,300),(226,284),(217,322),(190,316),(160,320),(127,335)],[(127,334),(160,318),(190,314),(217,319),(224,288)],[(150,300),(226,284),(222,299),(143,309)]),
            ([(168,246),(244,240),(233,290),(205,283),(176,283),(133,299)],[(133,298),(176,281),(206,281),(232,287),(241,248)],[(168,246),(244,240),(241,262),(158,264)])):
        d.part(plate,bronze)
        d.flat(shade,bronzedark)
        d.trim(line[:4],6.4,trim)
        d.trim(line[3:],6.4,goldlit)
    d.rivet(202,300,colour=trim,dark=golddark)
    # the far turn-back, short of his face
    flap = d.part([(368,202),(386,192),(406,232),(384,244),(376,236)],roof)
    d.trim([(368,202),(386,192)],7,trim,on=flap)
    d.trim([(382,243),(406,231)],7,trim,on=flap)
    d.flat(ellipse(389,218,5.5,8,-20),CREAM)
    bowl = d.part(curve((176,184),[(182,174),(196,163),(212,157)],(240,157),[(262,165),(288,174),(312,176),(334,171)],(348,184),(368,212),(384,242),[(362,226),(335,215),(306,211),(276,214),(256,222)],(243,246),(232,240)),bronze)
    d.flat([(250,166),(290,178),(334,175),(352,196),(300,190),(258,200)],gold,on=bowl)
    d.flat([(240,157),(254,170),(246,220),(238,244),(228,236)],golddark,on=bowl)
    d.trim([(239,246),(254,219),(275,209),(306,206),(336,210),(362,221),(386,243)],9.5,trim,line=2,on=bowl)
    # the gate: two posts, the tie beam through them, the lintel and the roof
    def beam(front, side):
        d.part(Polygon(front).buffer(0).union(Polygon(side).buffer(0)),golddark)
        d.flat(front,gold)
    beam([(192,110),(219,113),(219,131),(192,128)],[(184,114),(193,110),(193,129),(219,131),(210,135),(185,132)])
    beam([(366,127),(387,129),(387,145),(366,143)],[(366,127),(387,145),(380,149),(366,147)])
    beam([(236,115),(348,126),(348,142),(236,131)],[(236,130),(348,141),(340,147),(236,138)])
    for front,side in (([(221,86),(242,86),(241,206),(221,196)],[(209,86),(222,86),(222,196),(207,188)]),
                       ([(349,98),(366,98),(371,214),(352,192)],[(337,98),(350,98),(353,192),(338,180)])):
        beam(front,side)
        _, (x1,y1), (x2,y2), _ = front
        d.flat([(x1-5,y1),(x1,y1),(x2,y2),(x2-5,y2-3)],goldlit)
    beam(curve([(180,57),(210,66),(250,76),(300,85),(350,88),(402,84)],(395,101),[(350,101),(300,97),(250,89),(190,78)]),
         curve((170,62),(181,57),(190,77),[(250,88),(300,96),(350,100),(395,100)],[(382,108),(340,108),(300,105),(250,98),(204,91)],(179,85)))
    ridge = d.part(curve((148,33),[(163,23),(200,41),(240,54),(290,64),(340,69),(380,67),(417,57)],(409,84),[(395,86),(350,87),(300,84),(250,75),(210,65),(178,56)],(161,62)),roof)
    d.flat([(148,33),(163,23),(178,56),(161,62)],roofdark)
    d.trim([(163,23),(200,41),(240,54),(290,64),(340,69),(380,67),(417,57)],6.4,roofedge,on=ridge)
    # the near turn-back with its three stars
    flap = d.part(curve((157,174),[(182,176),(212,188),(244,210)],(236,228),(222,263),[(200,250),(165,238),(122,234)],(138,206)),trim)
    d.flat(flap.buffer(-7.4,join_style=2),roof)
    d.trim([(122,234),(165,238),(200,250),(222,263)],4,goldlit,on=flap)
    for x,y in ((194,202),(182,217),(202,220)):
        d.part(Point(x,y).buffer(9.4,10),CREAMDARK,1.6)
        d.flat(Point(x-1,y-1.4).buffer(7,10),CREAMLIT)
    return dict(parts=d.parts,shade=SHADE)


# Enamel of the two Legendary helmets, from cold to hot.
CHAR, CHARLIT, WINE, RED, SCARLET = '#1d171b', '#4a3e46', '#5a0f1a', '#a81c28', '#d3322c'
FLAME, AMBER, HONEY, PALE, BRONZE = '#ee6a1a', '#ffb64b', '#ffdb81', '#fff1c0', '#b4561b'


def tongue(d, shape, tip, root, heat=1.):
    """A flame-shaped plate: wine at its root, red, then licks of orange and honey out to the tip, and a hot lower edge."""
    shape = Polygon(shape).buffer(0)
    d.part(shape,RED)
    ax, ay = root[0]-tip[0], root[1]-tip[1]
    def on(along, side):
        """`along` 0 at the tip to 1 at the root, `side` across it, up positive."""
        return tip[0]+ax*along+ay*side, tip[1]+ay*along-ax*side
    def lick(reach, colour, wide=1.):
        d.flat([on(-.2,1),on(.42*reach,1),on(.62*reach,.16*wide),on(.38*reach,.09*wide),on(.86*reach,.0),on(.46*reach,-.05*wide),on(.66*reach,-.12*wide),on(.5*reach,-1),on(-.2,-1)],colour,on=shape)
    d.flat([on(.62,1),on(.72,.1),on(.6,.02),on(.7,-.08),on(.6,-1),on(1.3,-1),on(1.3,1)],WINE,on=shape)
    lick(heat,FLAME)
    lick(heat*.62,AMBER)
    d.flat(shape.difference(Polygon([(x+1.4,y-4.4) for x,y in shape.exterior.coords]).buffer(0)),AMBER)


def framed(d, points, colour, width=5, frame=AMBER, line=2.6):
    """A plate in a gold frame."""
    shape = d.part(points,frame,line)
    d.flat(shape.buffer(-width,join_style=2,mitre_limit=8),colour)
    return shape


def cinder_fox():
    d = Drawing()
    d.flat([(206,184),(300,206),(296,262),(262,306),(212,300),(196,284),(196,240)],HEAD)
    d.part([(196,164),(214,157),(234,153),(262,172),(226,168)],AMBER)
    # the swept plates of the neck, from below
    tongue(d,curve([(166,312),(171,298),(182,285),(196,275),(216,267),(244,262)],(244,284),[(216,285),(196,290),(180,298),(166,312)]),(166,312),(238,270),.8)
    tongue(d,curve([(137,268),(148,272),(158,267),(170,254),(185,242),(205,234),(235,229),(254,234)],(244,256),[(225,263),(200,268),(180,275),(165,281),(150,279),(137,268)]),(137,268),(236,244))
    tongue(d,curve([(133,218),(142,226),(153,227),(165,219),(178,208),(195,200),(225,197),(254,202)],(252,226),[(225,233),(200,235),(180,241),(158,242),(143,235),(133,218)]),(133,218),(236,214))
    tongue(d,curve([(152,169),(160,177),(172,179),(186,175),(202,169),(225,166),(258,172)],(262,199),[(228,199),(200,202),(180,201),(165,192),(152,169)]),(152,169),(240,186))
    # crown of black lacquer, the far ear, the red bridge down to the beak
    d.part(curve((217,40),[(262,82),(300,114),(316,133),(350,150),(378,182)],(398,240),(380,238),[(340,222),(300,212),(262,200)],(232,150)),CHAR)
    ear = d.part(curve([(329,61),(321,76),(315,100),(312,132)],(336,150),(372,172),[(370,140),(358,110),(345,85),(329,61)]),WINE)
    d.flat(curve([(331,90),(343,104),(347,120),(359,135),(366,158)],[(350,146),(334,138),(327,114)],[(336,126),(341,118),(338,106)]),FLAME,on=ear)
    d.flat([(344,122),(356,136),(361,150),(348,140)],HONEY,on=ear)
    d.trim([(329,61),(321,76),(315,100),(312,132)],10,AMBER,on=ear)
    d.trim([(329,61),(345,85),(358,110),(370,140),(373,172)],9,AMBER,on=ear)
    cheek = d.part(curve([(312,134),(340,146),(364,164),(378,182),(389,196)],[(396,222),(403,274)],[(388,232),(368,204),(348,182),(330,158)]),SCARLET)
    d.flat([(330,150),(364,176),(384,212),(396,252),(372,214),(350,184)],RED,on=cheek)
    d.trim([(312,134),(340,146),(364,164),(378,182),(390,198),(397,226),(403,274)],7.4,AMBER,on=cheek)
    # the near ear: flames in a gold frame, and the lacquer strip with its gold beside it
    ear = d.part(curve([(217,39),(214,60),(214,82),(217,106),(224,130),(234,150)],(262,192),(324,186),[(310,156),(290,126),(262,88),(217,39)]),WINE)
    d.flat(curve([(228,70),(234,86),(252,97),(268,110),(275,130)],[(264,121),(254,122),(256,133),(272,140),(288,150),(300,172)],[(284,162),(272,154),(268,164)],[(258,152),(246,146),(234,132)],[(244,132),(238,120),(228,100)],[(238,110),(246,112),(242,100)]),FLAME,on=ear)
    d.flat(curve([(246,100),(262,112),(266,120),(252,116),(250,128),(262,142),(284,154)],[(266,150),(248,138),(242,122),(248,112)]),HONEY,on=ear)
    d.trim([(217,39),(214,60),(214,82),(217,106),(224,130),(236,154)],11,AMBER,on=ear)
    d.trim([(217,39),(262,88),(290,126),(310,156),(324,186)],10,AMBER,on=ear)
    d.trim([(217,39),(262,86),(292,125),(314,158)],3,HONEY,on=ear)
    for x,y,r in ((296,124,6),(307,141,5.2),(317,158,4.4)):
        d.flat([(x-r*.8,y-r*1.3),(x+r*.9,y-r*.2),(x+r*.8,y+r*1.3),(x-r*.9,y+r*.2)],AMBER)
    d.trim([(262,82),(300,114),(328,146),(346,178)],3.4,CHARLIT,on=d.whole())
    # temple under the ear, visor with the fox's own eye, and its brow
    d.part(curve((224,135),[(250,154),(290,174)],(330,206),[(300,206),(270,196)]),CHAR)
    d.flat([(262,168),(290,182),(312,202),(280,196)],CHARLIT)
    d.part(curve([(223,134),(246,150),(270,162),(292,170)],(292,178),[(266,174),(242,162)]),AMBER)
    visor = d.part(curve((276,200),[(310,204),(345,212),(372,226),(392,248)],(404,275),[(386,262),(366,247),(340,236),(308,231),(282,222)]),WINE)
    d.flat([(282,206),(330,214),(368,232),(380,246),(340,230),(290,218)],SCARLET,on=visor)
    d.trim([(280,221),(308,230),(340,235),(366,246),(386,261),(404,275)],6,AMBER,on=visor)
    brow = d.part(curve((275,152),[(292,167),(320,180),(345,189),(366,203),(386,226)],[(398,250),(404,276)],[(392,260),(376,240),(352,226),(330,221),(306,213)],(330,208),[(306,192),(288,174)]),SCARLET)
    d.flat(curve([(326,206),(346,216),(370,226),(392,258)],(376,240),[(352,226),(330,221),(306,213)]),AMBER,on=brow)
    d.trim([(275,152),(292,167),(320,180),(345,189),(366,203),(386,226),(398,250),(404,276)],7,AMBER,on=brow)
    d.trim([(275,152),(290,176),(308,194),(332,211)],8,AMBER,on=brow)
    d.trim([(275,152),(292,166),(320,179),(345,188),(366,202)],2.8,HONEY,on=brow)
    d.part([(339,205),(352,206),(368,221),(350,220)],HONEY,2)
    framed(d,[(264,238),(284,218),(294,222),(297,250),(305,290),(288,268)],SCARLET)
    # the blossom at the temple, with its beads and tassels
    petals = [(k*math.tau/8,(35,30)[k%2]) for k in range(8)]
    def petal(angle, near, far, wide):
        c, s = math.cos(angle), math.sin(angle)
        return [(255+c*a-s*b,212+s*a+c*b) for a,b in ((near,0),((near+far)*.52,wide),(far,0),((near+far)*.52,-wide))]
    for angle,far in petals:
        d.part(petal(angle,2,far,10.5),AMBER)
    for angle,far in petals:
        d.flat(petal(angle,8,far-6.5,5.6),SCARLET)
    d.part(Point(255,212).buffer(9.5,10),HONEY,2)
    d.flat(Point(255,212).buffer(6,10),SCARLET)
    tails = [tassel(f'Tassel {k}',x,238,72,[.14,.46,.34,.46,.62,.74,.84],(SCARLET,RED),[(-1,1,0,.24,AMBER),(-1,1,.2,.46,AMBER)]) for k,x in enumerate((243,264))]
    return dict(parts=d.parts,shade=SHADE,tails=tails)


def ash_dragon():
    d = Drawing()
    d.flat([(150,170),(260,160),(300,206),(290,262),(260,306),(214,304),(180,280),(150,250)],HEAD)
    # the burning mane, from the nape up
    for outline,tip,root,heat in (
            (curve([(143,336),(151,316),(170,300),(195,288),(232,276)],(240,300),[(215,305),(190,313),(165,321),(143,336)]),(143,336),(228,288),.8),
            (curve([(114,318),(125,300),(145,284),(170,274),(206,264)],(220,286),[(190,291),(165,295),(140,303),(114,318)]),(114,318),(210,275),.85),
            (curve([(116,288),(126,268),(142,252),(165,240),(206,229)],(216,262),[(190,265),(165,267),(140,275),(116,288)]),(116,288),(208,246),.85),
            (curve([(112,207),(122,214),(138,214),(156,204)],(160,224),[(138,229),(121,221),(112,207)]),(112,207),(156,214),1.4),
            (curve([(88,243),(110,243),(125,232),(140,216),(165,202),(195,195),(236,202)],(238,228),[(205,229),(180,237),(160,247),(140,255),(115,255),(88,243)]),(88,243),(226,213),1.),
            (curve([(94,155),(106,167),(122,173),(146,168),(175,170),(220,178)],(246,208),[(200,202),(160,207),(130,201),(108,183),(94,155)]),(94,155),(226,193),1.),
            (curve([(111,118),(125,131),(145,138),(170,137),(200,141),(240,152)],(266,188),[(225,178),(190,180),(165,172),(140,157),(122,141),(111,118)]),(111,118),(244,172),1.),
            (curve([(156,97),(164,109),(178,115),(200,117),(225,123),(266,138)],(276,166),[(230,154),(200,146),(180,138),(165,124),(156,97)]),(156,97),(258,150),1.),
            (curve([(191,67),(194,81),(205,91),(218,97),(236,109),(262,124)],(276,150),[(230,143),(205,128),(195,110),(187,93),(191,67)]),(191,67),(258,136),1.)):
        tongue(d,outline,tip,root,heat)
    # scales that lie over it
    for outline,ridge in (
            (curve([(195,127),(225,132),(255,139),(296,160)],(304,182),[(260,170),(230,157),(195,127)]),[(195,127),(225,132),(255,139),(296,160)]),
            (curve([(226,147),(245,156),(280,157),(314,170)],(306,188),[(262,182),(240,168),(226,147)]),[(226,147),(245,156),(280,157),(314,170)]),
            (curve([(147,195),(165,182),(190,172),(215,169),(240,173),(264,187),(280,206)],(254,216),[(228,202),(205,193),(180,189),(147,195)]),[(147,195),(180,189),(205,193),(228,202),(254,216)])):
        scale = d.part(outline,RED)
        d.flat(scale.difference(Polygon([(x+9,y+9) for x,y in scale.exterior.coords]).buffer(0)),SCARLET)
        d.trim(ridge,8,AMBER,on=scale)
    # horns: far, near, and the small one behind the brow
    d.part(curve([(275,78),(300,83),(321,92),(337,108),(349,136)],(334,140),[(320,114),(305,100),(290,90),(275,78)]),BRONZE)
    d.trim([(275,78),(300,83),(321,92),(337,108),(349,136)],7,AMBER,on=d.whole())
    for outline,top,bands in (
            (curve([(221,100),(232,111),(250,119),(275,122),(294,130),(306,150)],(286,158),[(268,147),(245,139),(228,123),(221,100)]),[(221,100),(232,111),(250,119),(275,122),(294,130),(306,150)],
             [((240,113),(236,134)),((258,118),(252,143)),((277,120),(270,150))]),
            (curve([(225,35),(229,54),(240,69),(258,81),(285,91),(311,102),(332,122),(349,154)],(314,158),[(298,137),(288,124),(268,115),(248,106),(232,92),(221,75),(217,55),(225,35)]),[(225,35),(229,54),(240,69),(258,81),(285,91),(311,102),(332,122),(349,154)],
             [((237,63),(222,79)),((256,78),(241,102)),((280,87),(266,116)),((308,98),(290,128))])):
        horn = d.part(outline,BRONZE)
        d.trim(top,19,AMBER,on=horn)
        d.trim(top,8,HONEY,on=horn)
        for a,b in bands:
            d.trim([a,b],3,'#77361a',on=horn)
    # the dragon's head: dark scales, a red snout and bridge, an eye of its own
    skull = d.part(curve((262,166),(288,148),(338,152),[(345,128),(358,138),(370,147),(382,163),(396,183),(409,189)],(410,177),[(422,190),(429,208),(423,226)],(404,226),[(385,214),(365,205),(345,202),(325,207),(300,200),(268,194)]),CHAR)
    for scale in ([(286,148),(316,154),(336,168),(306,166)],[(326,150),(352,160),(372,180),(346,170)],[(276,168),(304,170),(326,184),(296,180)],[(370,182),(392,192),(404,204),(384,200)],[(296,184),(322,190),(338,200),(314,198)]):
        d.flat(scale,CHARLIT,on=skull)
    d.flat(curve([(340,124),(358,137),(371,147),(383,163),(398,185)],[(382,182),(364,166),(346,152)]),SCARLET,on=skull)
    d.trim([(345,128),(358,138),(371,147),(383,163),(398,185)],6,AMBER,on=skull)
    d.flat([(409,175),(424,190),(430,208),(423,228),(417,210),(405,192)],SCARLET,on=skull)
    d.flat(curve([(316,172),(338,168),(362,178),(380,194),(402,206)],[(384,208),(360,200),(338,196)]),SCARLET,on=skull)
    d.part([(338,175),(355,176),(372,190),(350,190)],HONEY,2)
    # teeth and the gold jaw
    for x,y,u,v in ((341,200,350,218),(353,202,362,220),(364,204,373,223),(375,208,383,228),(386,212,393,233),(397,216,403,237)):
        d.part([(x,y),(x+12,y+3),(u,v)],HONEY,2)
    d.part([(404,217),(422,219),(410,248)],HONEY,2)
    d.part(curve([(266,193),(300,186),(324,192),(340,204)],[(332,212),(314,220)],[(320,208),(300,200)]),AMBER)
    # plates round the great jewel
    for plate in ([(186,270),(198,248),(216,236),(236,244),(216,260)],[(194,304),(204,276),(216,258),(240,258),(240,280),(214,288)],[(262,246),(284,236),(290,252),(296,289),(281,270),(262,262)]):
        framed(d,plate,RED)
    d.part(curve([(179,240),(192,220),(214,204),(238,206)],(238,218),[(216,216),(202,226),(179,240)]),AMBER)
    d.part(curve((254,204),[(270,217),(282,221)],[(288,209),(306,200)],[(296,212),(291,225),(296,239)],[(282,231),(262,233)]),AMBER)
    spikes = [(k*math.tau/8-math.tau/4,(38,29)[k%2]) for k in range(8)]
    for angle,far in spikes:
        c, s = math.cos(angle), math.sin(angle)
        d.part([(243+c*a-s*b,231+s*a+c*b) for a,b in ((14,5.5),(far,0),(14,-5.5))],HONEY,2)
    d.part(Point(243,231).buffer(21.5,12),AMBER)
    d.part(Point(243,231).buffer(14.5,12),SCARLET,2.4)
    d.flat(ellipse(243,237,10,6.5),FLAME)
    d.flat(ellipse(243,240,6,3.4),HONEY)
    d.flat(ellipse(239,223,4.4,3),PALE)
    return dict(parts=d.parts,shade=SHADE,tails=[tassel('Sash',243.5,254,58,[.6,.62,.68,.74,.82],(SCARLET,None),[(-.34,.34,.3,.96,AMBER)])])


FIT = {
    'iris_fold': iris_fold(),
    'night_moth': night_moth(),
    'shrine_stag': shrine_stag(),
    'sun_fan': sun_fan(),
    'torii_warden': torii_warden(),
    'cinder_fox': cinder_fox(),
    'ash_dragon': ash_dragon(),
}
