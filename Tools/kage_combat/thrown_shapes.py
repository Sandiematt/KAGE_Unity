"""The two weapons of Kage's that leave his hand in a fight, flat, for Vfx.Thrown.cs: Ryujin's trident and the moon of Nisshoku.

  py Tools/kage_combat/thrown_shapes.py        writes Assets/Kage/Scripts/VFX/Weapons/ThrownShapes.cs

In his hands they are part of his drawings. Thrown, they are drawn by the effects, from the same outlines as the models (kage_ryujin_parts.py, kage_nisshoku_parts.py), in metres: +X is the
way the trident points, from his right fist, and the way the knuckles look with the crescent, from the middle of his fist.
"""
import ast, types
from math import cos, pi, sin, tau
from pathlib import Path

HERE, MM = Path(__file__).parent, 1/49          # 49 mm to the metre
OUT = HERE.parents[1]/'Assets/Kage/Scripts/VFX/Weapons/ThrownShapes.cs'


def constants(name, keep):
    """The plain names of a parts file, without the modules it needs inside Blender."""
    tree = ast.parse((HERE/'characters'/name).read_text(encoding='utf-8'))
    tree.body = [n for n in tree.body if isinstance(n,ast.Assign) or isinstance(n,ast.FunctionDef) and n.name in keep]
    paints = [n for c in ast.parse((HERE/'characters'/name).read_text(encoding='utf-8')).body if isinstance(c,ast.ClassDef) for n in c.body if isinstance(n,ast.Assign) and n.targets[0].id=='METAL']
    tree.body += paints
    found = dict(tau=tau,pi=pi,cos=cos,sin=sin)
    exec(compile(tree,name,'exec'),found)
    return types.SimpleNamespace(**{k:v for k,v in found.items() if not k.startswith('__')})


def simple(points, eps):
    """An outline without the points that lie within eps of a straight line (Ramer, Douglas, Peucker)."""
    def part(p):
        (ax,ay),(bx,by) = p[0],p[-1]
        long = ((bx-ax)**2+(by-ay)**2)**.5 or 1e-9
        far, at = max((abs((bx-ax)*(ay-y)-(ax-x)*(by-ay))/long,i) for i,(x,y) in enumerate(p[1:-1],1)) if len(p)>2 else (0,0)
        return part(p[:at+1])[:-1]+part(p[at:]) if far>eps else [p[0],p[-1]]
    half = len(points)//2
    return part(points[:half+1])[:-1]+part(points[half:]+points[:1])[:-1]


def triangles(points):
    """Ear clipping of a simple outline."""
    area = sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(points,points[1:]+points[:1]))
    p, found = list(points if area>0 else points[::-1]), []
    turn = lambda a,b,c: (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    while len(p)>3:
        for i in range(len(p)):
            a, b, c = p[i-1], p[i], p[(i+1)%len(p)]
            if turn(a,b,c)>1e-9 and not any(q not in (a,b,c) and turn(a,b,q)>=0 and turn(b,c,q)>=0 and turn(c,a,q)>=0 for q in p):
                found.append((a,b,c)); p.pop(i)
                break
        else:
            p.pop(min(range(len(p)),key=lambda i:abs(turn(p[i-1],p[i],p[(i+1)%len(p)]))))      # a fold: the flattest corner goes
    return found+[tuple(p)]


def trident():
    r = constants('kage_ryujin_parts.py',('at',))
    collar = r.at((716,556))[0][0]
    bar = lambda x0,x1,h: [(x0,-h),(x1,-h),(x1,h),(x0,h)]
    found = [('ryubraid',bar(r.BUTT+4,collar,r.R)), ('ryubraidlit',bar(r.BUTT+5,collar,r.R*.3)), ('ryugold',bar(r.BUTT,r.BUTT+4.6,1.8)), ('ryugoldlit',bar(r.BUTT+1,r.BUTT+2.4,2.0)),
             ('ryugold',bar(collar-.4,collar+5.3,2.1)), ('ryugoldlit',bar(collar+3.2,collar+5,2.6))]
    found[1:1] = [('ryubraiddark',[(x,-r.R),(x+.5,-r.R),(x+1.3,r.R),(x+.8,r.R)]) for x in [r.BUTT+6+(collar-r.BUTT-8)*k/12 for k in range(13)]]
    for paint,names in (('ryuviolet','HORN LOW'),('ryudark','HORN_DARK LOW_DARK'),('ryusheen','HORN_LIT LOW_LIT'),('ryuivory','POINT'),('ryugold','POINT_GOLD'),('ryugoldlit','POINT_HOOK CUFF'),('ryudark','MANE'),
                        ('ryuviolet','MANE_LIT'),('ryuivory','SCALES'),('ryugold','PETAL FIN'),('ryumaw','MAW'),('ryuivory','JAW SKULL'),('ryushade','SKULL_LOW'),('ryusheen','SKULL_TOP'),('ryumaw','NOSE'),('ryueye','EYE')):
        found += [(paint,getattr(r,n)) for n in names.split()]
    return found, r.METAL, {'ryuviolet','ryuivory','ryugold','ryubraid'}


def moon():
    n = constants('kage_nisshoku_parts.py',('at',))
    at, found = n.at, []

    def ribbon(pairs, bands):
        for u0,u1,paint in bands:
            edge = lambda u: [at(o[0]+(q[0]-o[0])*u,o[1]+(q[1]-o[1])*u) for o,q in pairs]
            found.append((paint,edge(u0)+edge(u1)[::-1]))
    ribbon(n.RING,((0,1,'moonrim'),(.2,.84,'night')))
    for piece in (n.UPPER,n.LOWER):
        ribbon(piece,((0,1,'moonedge'),(.2,.84,'night'),(.84,1,'moonsteel')))
    for paint,shapes in (('moonsteel',[[(196,352),(214,300),(200,262),(166,240),(164,184),(186,232),(222,250),(262,232),(258,196),(232,150),(278,182),(300,222),(340,196),(330,142),(306,112),(352,140),(364,196),(326,236),
                                        (276,262),(250,290),(236,330),(222,366)],[(212,466),(236,504),(262,560),(290,612),(270,640),(238,596),(206,566),(186,520),(190,476)]]),
                         ('cloud',[[(402,70),(470,72),(556,108),(628,150),(560,140),(480,112),(420,104)],[(190,728),(250,720),(330,684),(396,640),(330,664),(250,700)]]), ('moonlight',n.MOON['marks'])):
        found += [(paint,[at(*q) for q in s]) for s in shapes]
    ring = lambda r,k=18: [at(175+r*cos(tau*i/k),412+r*sin(tau*i/k)) for i in range(k)]
    found += [('moonsteel',ring(66)),('void',ring(50))]
    found.append(('moonlight',[at(175+52*cos(a),412+52*sin(a)) for a in [pi*(.62+.09*k) for k in range(13)]]+[at(188+45*cos(a),412+45*sin(a)) for a in [pi*(1.62-.08*k) for k in range(12)]]))
    found.append(('wrap',[(-1.1,-5),(1.1,-5),(1.1,5),(-1.1,5)]))
    return found, n.METAL, {'moonrim','moonedge'}


def write():
    lines = ['using UnityEngine;','','namespace Kage','{','    /// <summary>',
             '    /// Ryūjin\'s trident and the moon of Nisshoku as flat pieces, for while they are out of his hands (<see cref="Vfx.ThrownFx"/>). Written by Tools/kage_combat/thrown_shapes.py from the outlines of the',
             '    /// models: change those and run it again. Metres; three corners a triangle, and the pieces marked as its outline carry the dark rim.','    /// </summary>',
             '    internal static class ThrownShapes','    {','        internal readonly struct Piece','        {','            public readonly Color color;','            public readonly bool rim;','            public readonly float[] at;',
             '            public Piece(string hex, bool rim, params float[] at) { color = KMath.Hex(hex); this.rim = rim; this.at = at; }','        }']
    for name,(pieces,paints,rims) in dict(Trident=trident(),Moon=moon()).items():
        lines += ['',f'        internal static readonly Piece[] {name} =','        {']
        for paint,points in pieces:
            corners = [f'{round(v*MM,3):g}f' for t in triangles(simple([tuple(q) for q in points],.16)) for q in t for v in q]
            lines.append('            new("#%02x%02x%02x", %s, %s),' % (*paints[paint],str(paint in rims).lower(),', '.join(corners)))
        lines.append('        };')
        print(name,len(pieces),'pieces,',sum(l.count('f,')+l.count('f)') for l in lines if 'new("#' in l)//6,'triangles so far')
    OUT.write_text('\n'.join(lines+['    }','}',''])  ,encoding='utf-8',newline='\n')


if __name__=='__main__': write()
