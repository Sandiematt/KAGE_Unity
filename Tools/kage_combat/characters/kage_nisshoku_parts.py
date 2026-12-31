"""Nisshoku, the eclipse crescents (SAN-324), after docs/reference/final-act-weapons/07-nisshoku.png: a sun of black iron and gold with feathers of fire for his right hand, a
moon of silver with a night sky in it for his left. 49 mm to the metre.

The middle of his fist is the origin. He holds the wrapped bar that stands across the open side, so +X, the way his knuckles look, runs out through the eclipse in the middle of
the arc, and the horns sweep back over and under his forearm. The points below are the picture's own pixels (px). The arc stands 0.25 m past the knuckles.

A crescent lies along the forearm of the very drawing, as a claw of Yamaneko's does, but it may wheel in the fist: that is what makes a blow round.

Clip fields read here, beside those of kage_weapons_parts.py and kage_heavy_parts.py:
  wrist, off_wrist   degrees the crescent is turned up from the line of the forearm. 0 is the default. One value, or one per exposure
  roll, off_roll     180 turns it over, long horn below: for a blow from below. One value, or one per exposure
"""
from math import cos, pi, radians, sin, tau
from mathutils import Vector as V
from characters.kage_yamaneko_parts import Yamaneko
from costume import X, Y, Z
from parts import Solid

S = .0337                       # mm to a pixel of the picture
BAR, MID = 452, 405             # the pixels the middle of the bar stands at in the picture of the sun


def at(x, y):
    return (BAR-x)*S, (MID-y)*S


# (outer edge, inner edge) from one point of a piece to its other point
UPPER = [((236,100),(238,102)),((292,64),(306,86)),((345,48),(372,92)),((395,43),(396,140)),((440,45),(392,212)),((484,53),(440,236)),((532,67),(505,236)),((588,92),(548,203)),
         ((642,124),(600,186)),((692,164),(662,200)),((740,212),(724,232)),((782,266),(779,266))]
LOWER = [((36,752),(38,749)),((95,757),(104,730)),((170,754),(166,697)),((250,740),(214,640)),((320,720),(258,574)),((390,690),(338,550)),((450,656),(420,560)),((510,620),(490,560)),
         ((565,592),(548,571)),((605,562),(592,553)),((634,528),(632,527))]
RING = [((322,146),(402,232)),((238,196),(334,262)),((166,264),(280,326)),((118,340),(256,378)),((98,414),(250,420)),((112,490),(258,470)),((160,560),(286,515)),((226,612),(332,550)),((292,640),(398,560))]


def crescent(p, corona):
    w = Solid()

    def ribbon(pairs, half, tones, thin=.12, ridge=.34):
        """A piece with sharp edges and a flat between two bevels. tones: the outer bevel, the flat, the inner bevel; each a paint or one for every length of it."""
        rings = []
        for i,(o,q) in enumerate(pairs):
            a, b = at(*o), at(*q)
            full = min(1,.25+1.2*min(i,len(pairs)-1-i)/2)
            along = lambda u: (a[0]+(b[0]-a[0])*u, a[1]+(b[1]-a[1])*u)
            h = half*full
            rings.append([V((*(lambda c: (c[0],y*h,c[1]))(along(u)),)) for u,y in ((0,-thin),(ridge*.62,-1),(1-ridge*.5,-1),(1,-thin*2),(1,thin*2),(1-ridge*.5,1),(ridge*.62,1),(0,thin))])
        pick = lambda t,i: t[i%len(t)] if isinstance(t,(list,tuple)) else t
        w.loft(rings,lambda i,j: pick((tones[0],tones[1],tones[2],tones[2],tones[2],tones[1],tones[0],tones[0])[j],i))

    def slab(points, d0, d1, paint):
        """A flat shape on both faces, from d0 to d1 mm off the middle plane. The points are pixels."""
        flat = [at(*q) for q in points]
        for s in (-1,1):
            w.loft([[V((x,s*d,z)) for x,z in flat] for d in (d0,d1)],[paint])

    def round_(centre, r, d0, d1, paint, n=18, r1=None):
        x, z = at(*centre)
        for s in (-1,1):
            w.loft([[V((x+q*S*cos(tau*k/n),s*d,z+q*S*sin(tau*k/n))) for k in range(n)] for q,d in ((r,d0),(r1 or r,d1))],[paint])

    # The two fangs and the arc between them.
    ribbon(RING,.86,(p['rim'],p['dark'],p['lit']))
    ribbon(UPPER,1.0,([p['rim']]*7+[p['edge']]*5,p['body'],p['lit']))
    ribbon(LOWER,1.0,([p['edge']]*4+[p['rim']]*7,p['body'],p['lit']))
    # The antlers that grow along the arc: gold on the sun, silver on the moon.
    for shape in ([(196,352),(214,300),(200,262),(166,240),(164,184),(186,232),(222,250),(262,232),(258,196),(232,150),(278,182),(300,222),(340,196),(330,142),(306,112),(352,140),(364,196),(326,236),(276,262),(250,290),(236,330),(222,366)],
                  [(212,466),(236,504),(262,560),(290,612),(270,640),(238,596),(206,566),(186,520),(190,476)],
                  [(222,330),(268,312),(300,322),(282,338),(244,350)],[(226,486),(268,496),(300,490),(286,508),(240,512)]):
        slab(shape,.8,1.12,p['horn'])
    # Three feathers of fire, or three clouds, over each fang.
    for shape in ([(402,70),(470,72),(556,108),(628,150),(560,140),(480,112),(420,104)],[(404,122),(470,130),(560,160),(600,178),(520,172),(440,160),(400,150)],
                  [(190,728),(250,720),(330,684),(396,640),(330,664),(250,700)],[(262,690),(330,652),(408,604),(486,588),(420,628),(330,680)]):
        slab(shape,.94,1.1,p['fire'])
    for shape in p['marks']:
        slab(shape,1.02,1.2,p['mark'])
    # The eclipse.
    eye = (175,412)
    if corona:
        for k in range(16):
            a, long = tau*k/16, (164 if k%4==0 else 126 if k%2==0 else 100)
            x = lambda r,b: (eye[0]+r*cos(b),eye[1]+r*sin(b))
            if cos(a)>.5: long = 84
            slab([x(48,a-.2),x(long,a),x(48,a+.2)],1.0,1.24,p['flare'])
    round_(eye,66,1.05,1.42,p['halo'],r1=60)
    round_(eye,46 if corona else 50,1.4,1.66,p['disc'],r1=40)
    if corona:
        slab([(150,394),(160,380),(178,376),(168,386),(158,398)],1.64,1.74,p['gleam'])
    else:           # what the shadow leaves of the moon: a thin sickle
        slab([(eye[0]+52*cos(a),eye[1]+52*sin(a)) for a in [pi*(.62+.09*k) for k in range(13)]]+[(eye[0]+13+45*cos(a),eye[1]+45*sin(a)) for a in [pi*(1.62-.08*k) for k in range(12)]],1.6,1.78,p['gleam'])
    # The bar: a wrap of leather between two collars.
    for z0,z1,r,paint in ((-5.7,-4.3,1.55,p['collar']),(4.0,5.4,1.55,p['collar'])):
        w.profile(V((0,0,0)),X,-Y,[(z0,r*.8,r*.8),(z0+.3,r,r),(z1-.3,r,r),(z1,r*.8,r*.8)],[p['lit'],paint,p['lit']],bevel=.55)
    w.profile(V((0,0,0)),X,-Y,[(-4.5+.72*k,1.0+.16*(k%2),1.0+.16*(k%2)) for k in range(13)],lambda i,j: 'wrap' if (i+j)%3 else 'wraplit',bevel=.6)
    return w


SUN = dict(rim='sunrim', edge='sunedge', lit='sungold', dark='sunblack', body='ember', horn='sungold', fire='emberlit', marks=[], mark='sungold', flare='flare', halo='halo', disc='void', gleam='flash',
           collar='sundeep')
_star = lambda x,y,r: [(x+(r if k%2==0 else r*.3)*cos(tau*k/8),y+(r if k%2==0 else r*.3)*sin(tau*k/8)) for k in range(8)]
MOON = dict(rim='moonrim', edge='moonedge', lit='moonsteel', dark='night', body='night', horn='moonsteel', fire='cloud', flare='cloud', halo='moonsteel', disc='void', gleam='moonlight', collar='moondeep',
            marks=[_star(452,186,20),_star(520,134,14),_star(300,632,18),_star(372,640,13)], mark='moonlight')


def sun():
    return crescent(SUN,True)


def moon():
    return crescent(MOON,False)


class Nisshoku(Yamaneko):
    """Sun in the right hand, moon in the left. It rides on his fists as the claws do: along the forearm of each drawing, wrist straight, and free to wheel by wrist."""
    METAL = dict(sunblack=(34,30,34), sunrim=(206,142,52), sunedge=(255,232,170), sungold=(236,186,84), sundeep=(168,112,44), ember=(226,104,26), emberlit=(252,166,52), flare=(255,150,30),
                 halo=(255,206,96), void=(12,10,14), flash=(255,246,220),
                 night=(38,50,112), moonrim=(188,196,214), moonedge=(236,246,255), moonsteel=(214,220,234), moondeep=(130,138,160), cloud=(122,146,204), moonlight=(238,250,255),
                 wrap=(38,34,40), wraplit=(66,60,70))
    UNLIT = ('flare','halo','flash','moonlight','sunedge','moonedge')
