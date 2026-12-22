"""Secondary motion in FBX millimetres. X is depth, -Y is forward, Z is up."""
import math
import bpy
import bmesh
import numpy as np
from mathutils import Vector as V, Matrix

X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
prefix = 'mixamorig:'

# The target design has no coat tails. True brings back the haori tails and long hem.
HAORI_TAILS = False
# True wears the empty scabbard while the blade is drawn, as the still image does.
EMPTY_SAYA = False

# Flat paint, sampled from the target design (sRGB).
PAINT = dict(
    seam=(4,3,3), face=(12,11,12), hair=(23,22,23), stroke=(34,32,34),
    gi=(31,28,29), gidark=(20,18,19), gilight=(46,42,43), skinny=(17,16,17),
    hak=(36,32,32), hakdark=(25,22,22),
    crimson=(176,17,35), scarlet=(204,27,43), wine=(122,9,24), deep=(82,5,16),
    rim=(192,21,40), rimdark=(134,11,27), gold=(206,146,58), goldlight=(245,205,112), white=(255,255,255))
# Trunk bones and how far the costume reaches below them, mm.
BULK = (('Hips',5.5),('Spine1',5.5),('Neck',3.5),('Head',4),('LeftForeArm',2.4),('RightForeArm',2.4),
        ('LeftLeg',4),('RightLeg',4),('LeftHand',2),('RightHand',2))
# Scabbard mouth on the near face of the belt: depth is free in a side view.
SAYA_AT, SAYA_AXIS = (-6.4,-2.6,1.4), (.0,.83,-.55)

# The head is drawn as a flat profile traced from the target, in trace pixels:
# x runs from the nose to the back, y runs down. (350,760) is the eye.
TRACE = 1/42.5      # mm per trace pixel
def head_point(p):
    return -4.2+(p[0]-350)*TRACE, 4-(p[1]-760)*TRACE

# Chin, lips, nose and forehead, bottom to top.
FACE = [(360,1032),(343,1023),(318,998),(297,975),(297,962),(276,955),(274,939),(249,925),
        (226,899),(212,882),(233,857),(253,826),(244,792),(232,752),(228,704)]
# Spikes from the brow over the crown to the nape: valley, tip, valley.
SPIKES = [
    ((228,704),(150,752),(196,628)), ((196,628),(92,664),(184,556)), ((184,556),(108,424),(214,466)),
    ((214,466),(284,200),(322,330)), ((322,330),(494,98),(498,246)), ((498,246),(756,34),(722,226)),
    ((722,226),(986,88),(896,292)), ((896,292),(1178,214),(1024,446)), ((1024,446),(1270,442),(1030,652)),
    ((1030,652),(1180,698),(924,800)), ((924,800),(1056,872),(842,908))]
# Small dark tips under the last spike, then the neck down into the collar.
NAPE = [(758,918),(850,932),(728,934),(786,958),(696,946),(664,958),(648,1012),(628,1100),(440,1100),
        (468,1030),(455,1003),(402,1024)]
# Charcoal lock strokes: start, bend, end, half width.
STROKES = [((205,520),(290,300),(520,240),13), ((230,570),(400,330),(668,286),17),
           ((318,520),(560,330),(884,372),24), ((396,536),(520,450),(700,500),14),
           ((402,626),(640,540),(944,566),22), ((470,650),(700,650),(950,742),20),
           ((548,725),(640,690),(760,668),11), ((600,792),(740,830),(880,858),14),
           ((720,512),(900,470),(1150,486),18), ((700,300),(820,230),(948,158),12),
           ((400,330),(450,270),(478,180),9), ((246,440),(262,350),(288,290),8),
           ((760,612),(900,610),(1090,690),13), ((228,610),(180,600),(128,648),8)]
EYE = [(410,684),(403,722),(389,763),(367,797),(336,824),(292,842),(296,800),(312,764),(340,732),(376,706)]


def srgb(c):
    return tuple((u/255/12.92 if u<11 else ((u/255+.055)/1.055)**2.4) for u in c)


def trim_hem(body):
    # The Tripo bake fuses a skirt across the legs, bell sleeves and a hood.
    # Only the shins and boots are kept; the rest is cut here and rebuilt.
    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    remove = [v for v in mesh.verts if -(body.matrix_world @ v.co).y > .016]
    bmesh.ops.delete(mesh, geom=remove, context='VERTS')
    mesh.to_mesh(body.data)
    mesh.free()
    body.data.update()
    boots, cuffs = [], [[], []]
    for v in body.data.vertices:
        x, y, _ = (body.matrix_world @ v.co) * 1000
        if -y < 6:
            boots.append(v.index)
        if 12.5 < -y < 15.8:
            cuffs[int(x>0)].append(v.index)
    assert len(boots)>300 and all(cuffs), 'Unexpected bind mesh'
    return boots, cuffs


class Chain:
    """Damped Verlet chain, moving root, elastic bend guides and capsule contact."""
    def __init__(self, count, length, stiffness, drag):
        self.count = count
        self.length = length / count
        self.stiffness = stiffness
        self.drag = drag
        self.p = None

    def step(self, path, force, bodies=(), floor=None):
        if self.p is None:
            self.p = [p.copy() for p in path]
            self.old = [p.copy() for p in path]
        p = self.p
        p[0] = path[0]
        for i in range(1, len(p)):
            t = i / self.count
            v = (p[i]-self.old[i]) * self.drag
            self.old[i] = p[i].copy()
            p[i] += v + (path[i]-p[i])*self.stiffness*(1.3-.5*t) + force*t
        for _ in range(5):
            for i in range(1,len(p)):
                axis = p[i]-p[i-1]
                correction = axis.normalized() * (axis.length-self.length)
                if i>1:
                    p[i-1] += correction*.38
                    p[i] -= correction*.62
                else:
                    p[i] -= correction
                # Blend the tangent towards the guide at the root to resist folds.
                direction = (path[i]-path[i-1]).normalized()
                if (p[i]-p[i-1]).dot(direction) < .18*self.length:
                    p[i] = p[i].lerp(p[i-1]+direction*self.length,.48)
                for a,b,r in bodies:
                    ab = b-a
                    t = min(1,max(0,(p[i]-a).dot(ab)/max(.001,ab.length_squared)))
                    radial = p[i]-(a+ab*t)
                    if radial.length < r:
                        p[i] += radial.normalized()*(r-radial.length)
                if floor is not None:
                    p[i].z = max(floor,p[i].z)
        return p


def sample(path, t):
    """Point of a polyline at fraction t of its point count. Ends extrapolate."""
    u = t*(len(path)-1)
    i = min(len(path)-2, max(0,int(u)))
    return path[i].lerp(path[i+1], u-i)


def smooth(p):
    """Catmull-Rom midpoints, so long cloth reads as a curve and not as facets."""
    out = []
    for i in range(len(p)-1):
        a, b = p[max(0,i-1)], p[min(len(p)-1,i+2)]
        out += [p[i], (p[i]+p[i+1])*.5625-(a+b)*.0625]
    return out+[p[-1]]


def lens(p0, p1, p2, width):
    """A tapered stroke along a quadratic curve in the picture plane."""
    pts = [[],[]]
    for i in range(9):
        t = i/8
        y, z = ((1-t)**2*p0[k]+2*t*(1-t)*p1[k]+t*t*p2[k] for k in (0,1))
        dy, dz = ((1-t)*(p1[k]-p0[k])+t*(p2[k]-p1[k]) for k in (0,1))
        n = math.hypot(dy,dz) or 1
        w = width*math.sin(math.pi*min(1,t*.9+.02))
        for s,side in ((1,pts[0]),(-1,pts[1])):
            side.append((y-dz/n*w*s, z+dy/n*w*s))
    return pts[0]+pts[1][::-1][1:-1]


def rounded(p):
    """Catmull-Rom midpoints round a closed outline."""
    out = []
    for i,(y,z) in enumerate(p):
        a, b, c = p[i-1], p[(i+1)%len(p)], p[(i+2)%len(p)]
        out += [(y,z), tuple((u+v)*.5625-(s+t)*.0625 for u,v,s,t in zip((y,z),b,a,c))]
    return out


def interp(table, t):
    for (a,*p),(b,*q) in zip(table,table[1:]):
        if t<=b:
            return [u+(w-u)*max(0,t-a)/(b-a) for u,w in zip(p,q)]
    return list(table[-1][1:])


def grow(points, width):
    """Offset a closed 2D outline outward, with clipped mitres at the spike tips."""
    area = sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(points,points[1:]+points[:1]))
    turn = 1 if area>0 else -1
    out = []
    for i,p in enumerate(points):
        a, b = points[i-1], points[(i+1)%len(points)]
        normals = []
        for u,v in ((a,p),(p,b)):
            dy, dz = v[0]-u[0], v[1]-u[1]
            n = math.hypot(dy,dz) or 1
            normals.append((dz/n*turn, -dy/n*turn))
        (ay,az),(by,bz) = normals
        my, mz = ay+by, az+bz
        n = math.hypot(my,mz)
        if n<.05:
            my, mz, n = ay, az, 1
        my, mz = my/n, mz/n
        length = width/max(.42, my*ay+mz*az)
        out.append((p[0]+my*length, p[1]+mz*length))
    return out


class Costume:
    def __init__(self, rig, body, emission):
        self.rig = rig
        self.body = body
        self.boots, self.cuffs = trim_hem(body)
        self.parts = {}
        self.paint = {name:i for i,name in enumerate(PAINT)}
        self.materials = [emission('Cloth '+name,srgb(c)) for name,c in PAINT.items()]
        # The last slot is the inverted-hull line. Solidify clamps every face onto it.
        line = emission('Cloth line',srgb(PAINT['seam']))
        line.use_backface_culling = True
        self.materials.append(line)
        # The bind pose lies on its back. Upright axes are for parts fixed to a bone.
        self.upright = Matrix.Rotation(-math.pi/2,3,'X').to_quaternion()
        self.sheathed = False
        self.reset()

    def reset(self):
        self.chains = {}
        self.last = None
        self.velocity = V()
        self.turn = 0
        self.tween = None

    def snapshot(self):
        """The simulated state after a step, each chain relative to its root."""
        return dict(velocity=self.velocity.copy(), turn=self.turn,
                    chains={name:[p-c.p[0] for p in c.p] for name,c in self.chains.items()})

    def bone(self, name):
        return self.rig.pose.bones[prefix+name]

    def position(self, name):
        return self.rig.matrix_world @ self.bone(name).head * 1000

    def orient_head(self, level, lifts=()):
        # Keep the eyes on the opponent during torso twists. Preserve the roll.
        p = self.bone('Head')
        up = (self.position('HeadTop_End')-self.position('Head')).normalized()
        pitch = math.atan2(-up.y,up.z)
        if level:
            pitch = max(-.32,min(.28,pitch*.4-.074))
        forward = (self.rig.matrix_world @ p.matrix).to_quaternion() @ -Y
        yaw = min(.015,max(-.39,forward.x*.42-.10))
        # (source frame, millimetres) chin lifts for shoulders that cover the mask.
        self.lifts = lifts
        self.head = Matrix.Rotation(pitch,3,'X') @ Matrix.Rotation(yaw*.5,3,'Z')
        # Keep Mixamo's actual bone transform intact. surface() converts the
        # corrected look direction into the inherited Head socket coordinates.

    def measure(self):
        """Lowest boot point, lowest body point (metres) and both calf cuffs (mm)."""
        ob = self.body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        n = len(self.body.data.vertices)
        # The second vertex bank is the Solidify contour, with the same ordering.
        assert len(ob.data.vertices)==2*n
        flat = np.empty(6*n,dtype=np.float32)
        ob.data.vertices.foreach_get('co',flat)
        mat = np.array(ob.matrix_world)
        points = flat.reshape(-1,3) @ mat[:3,:3].T + mat[:3,3]
        height = points[:,2].reshape(2,n)
        cuffs = [V(points[ids].mean(axis=0)*1000) for ids in self.cuffs]
        # The trunk is costume only, so its lowest point comes from the bones.
        trunk = min(self.position(name).z-r for name,r in BULK)/1000
        return float(height[:,self.boots].min()), min(float(height.min()), trunk), cuffs

    def surface(self, name, parent, vertices, faces, colors, line=0):
        """Create or update one costume mesh. line is its ink contour in mm."""
        if name not in self.parts:
            data = bpy.data.meshes.new(name)
            data.from_pydata(vertices,[],faces)
            for m in self.materials:
                data.materials.append(m)
            for face,color in zip(data.polygons,colors):
                face.material_index = self.paint[color]
            if line:
                mesh = bmesh.new()
                mesh.from_mesh(data)
                bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
                mesh.to_mesh(data)
                mesh.free()
            ob = bpy.data.objects.new(name,data)
            bpy.context.scene.collection.objects.link(ob)
            ob.parent = self.rig
            ob.parent_type = 'BONE'
            ob.parent_bone = prefix+parent
            ob.location.y = -self.bone(parent).bone.length
            ob.scale = (.1,.1,.1)
            if line:
                hull = ob.modifiers.new('Ink contour','SOLIDIFY')
                hull.use_flip_normals = True
                hull.use_rim = False
                hull.material_offset = 100
                hull.thickness = -line
            self.parts[name] = ob
        ob = self.parts[name]
        mat = (self.rig.matrix_world @ self.bone(parent).matrix)
        inv = mat.to_quaternion().inverted()
        base = mat.translation*1000
        floor = .22+line
        for v,p in zip(ob.data.vertices,vertices):
            # No garment may sink through the deck.
            v.co = inv @ (V((p.x,p.y,max(floor,p.z)))-base)
        ob.data.update()
        return ob

    def loft(self, name, parent, rings, tone, line=.6, caps=True):
        """Skin equal rings. tone(i,j) is the paint of band i, segment j."""
        n = len(rings[0])
        verts = [p for ring in rings for p in ring]
        faces, colors = [], []
        for i in range(1,len(rings)):
            for j in range(n):
                a, b = (i-1)*n+j, (i-1)*n+(j+1)%n
                faces.append((a,b,b+n,a+n))
                colors.append(tone(i-1,j))
        if caps:
            faces += [tuple(range(n-1,-1,-1)), tuple(range(len(verts)-n,len(verts)))]
            colors += [tone(0,0), tone(len(rings)-2,0)]
        return self.surface(name,parent,verts,faces,colors,line)

    def tube(self, path, radii, angles, depth=1., steps=12):
        """Rings along a polyline. radii is [(t, silhouette radius)], depth flattens toward the camera."""
        rings, side = [], Y.copy()
        for i in range(steps+1):
            t = radii[0][0]+(radii[-1][0]-radii[0][0])*i/steps
            axis = (sample(path,t+.06)-sample(path,t-.06)).normalized()
            across = X.cross(axis)
            side = across.normalized() if across.length>.3 else (side-axis*side.dot(axis)).normalized()
            front = side.cross(axis)
            r, = interp(radii,t)
            p = sample(path,t)
            rings.append([p+side*(math.sin(a)*r)+front*(math.cos(a)*r*depth) for a in angles])
        return rings

    def frame(self, name):
        """Bone rotation from an upright frame: -Y forward, Z up, +X his left."""
        p = self.bone(name)
        world = self.rig.matrix_world.to_quaternion()
        rest = world @ p.bone.matrix_local.to_quaternion()
        posed = world @ p.matrix.to_quaternion()
        return posed @ rest.inverted() @ self.upright.inverted()

    # ---- gi, arms -------------------------------------------------------
    def torso(self):
        hips, low, mid, high = (self.frame(n) for n in ('Hips','Spine','Spine1','Spine2'))
        a, b, c, d, neck = (self.position(n) for n in ('Hips','Spine','Spine1','Spine2','Neck'))
        # Centre, frame, half width, front, back. The third ring blouses over the sash.
        stack = [(a+hips@V((0,0,1.5)),hips,6.6,5.3,5.6), (a.lerp(b,.8),low,7.8,6.6,6.6),
                 (c,mid,7.1,6.0,6.0), (d,high,7.8,6.9,6.7), (d.lerp(neck,.55),high,7.8,5.9,6.3),
                 (d.lerp(neck,.86),high,5.8,4.0,4.9), (neck.copy(),high,3.4,2.4,2.8)]
        def at(k, angle, lift=0):
            i = min(len(stack)-2,int(k))
            f = k-i
            (p,q,w,fr,bk),(p2,q2,w2,fr2,bk2) = stack[i], stack[i+1]
            w, fr, bk = w+(w2-w)*f, fr+(fr2-fr)*f, bk+(bk2-bk)*f
            c = math.cos(angle)
            off = V(((w+lift)*math.sin(angle), -((fr if c>0 else bk)+lift)*c, 0))
            return p.lerp(p2,f)+q.slerp(q2,f)@off
        n = 24
        def thin(p, k):
            p.x = stack[int(k)][0].x+(p.x-stack[int(k)][0].x)*.6
            return p
        rings = [[thin(at(k,math.tau*j/n),k) for j in range(n)] for k in range(len(stack))]
        def tone(i,j):
            deg = (j+.5)*360/n
            return 'gidark' if 150<deg<250 else 'gi'
        self.loft('Gi','Hips',rings,tone,.55)
        # A V overlap that reads head on, and seams for the side and back views.
        for label,path,width,edge in (
                ('Lapel',[(5.4,-64),(4.4,-44),(3.2,-27),(2.1,-13),(1.2,-2),(.3,8)],1.5,'gilight'),
                ('Under lapel',[(5.4,64),(4.4,44),(3.2,26),(2.4,14),(1.7,3),(1.1,-7)],1.3,'gilight'),
                ('Side seam',[(4.6,-104),(3.2,-100),(2,-98),(1,-102),(.1,-106)],.35,'seam'),
                ('Back seam',[(5.6,180),(4,180),(2.5,180),(1,180),(.1,180)],.35,'seam')):
            verts, faces, colors = [], [], []
            for i,(k,deg) in enumerate(path):
                angle = math.radians(deg)
                verts += [thin(at(k,angle+s*width/11,.3),k) for s in (-1,-.45,.55,1)]
                if i:
                    for j,paint in enumerate(('seam',edge,'seam')):
                        v = (i-1)*4+j
                        faces.append((v,v+1,v+5,v+4))
                        colors.append(paint)
            self.surface(label,'Hips',verts,faces,colors)
        # Cloth folds, drawn on whichever side faces the camera.
        near = min(a.x,d.x)-6.2
        up, ahead = self.plane('Spine1')
        def point(base, f, h):
            p = base+ahead*f+up*h
            return (p.y,p.z)
        waist = a.lerp(b,.8)
        for k,(base,p0,p1,p2,w) in enumerate((
                (c,(-3.4,1.6),(-1.6,-1.4),(1.6,-3.0),.42), (d,(-4.0,.4),(-2.8,-2.4),(-.6,-4.4),.36),
                (waist,(-4.2,-.2),(-1.0,-1.7),(2.8,-.5),.38))):
            self.flat('Fold '+str(k),'Hips',lens(point(base,*p0),point(base,*p1),point(base,*p2),w),near,'gilight')

    def neck(self):
        a, b = self.position('Neck'), self.position('Head')+Z*3
        ring = [math.tau*j/12 for j in range(12)]
        self.loft('Neck','Hips',self.tube([a,b],[(0,2.3),(1,2.1)],ring,steps=3),lambda i,j:'face',0)

    def fist(self, side, wrist):
        """A closed glove in one piece, so no sliver of paper shows between fingers."""
        turn = self.rig.matrix_world.to_3x3()
        along = (turn@self.bone(side+'Hand').vector).normalized()
        across = X.cross(along)
        across = across.normalized() if across.length>.3 else Z.cross(along).normalized()
        deep = along.cross(across)
        ring = [math.tau*j/14 for j in range(14)]
        def part(name, start, axis, shape, line):
            rings = [[start+axis*t+(across*math.cos(a)*w+deep*math.sin(a)*w*.85) for a in ring]
                     for t,w in shape]
            self.loft(side+name,'Hips',rings,lambda i,j:'skinny',line)
        part(' fist',wrist,along,[(-.3,1.3),(.8,1.75),(2.0,2.15),(3.2,2.15),(4.2,1.75),(4.8,.9)],.55)
        part(' thumb',wrist+along*1.3-across*1.5-deep*.6,(along*.8-across*.35).normalized(),
             [(0,.8),(.8,1.0),(1.8,.85),(2.5,.45)],.4)

    def arm(self, side):
        s, e, w = (self.position(side+n) for n in ('Arm','ForeArm','Hand'))
        ring = [math.tau*j/16 for j in range(16)]
        seam = lambda deg: (lambda j: abs((j+.5)*22.5-deg)<12)
        under = seam(300)
        # Black under sleeve and glove cuff.
        self.loft(side+' forearm','Hips',self.tube([s.lerp(e,.5),e,w],
                  [(0,2.3),(.35,2.2),(.5,2.05),(.7,2.05),(1,1.35)],ring),lambda i,j:'skinny',.55)
        self.loft(side+' wrist','Hips',self.tube([e,w],[(.8,1.75),(1.03,1.7)],ring,steps=3),
                  lambda i,j:'gidark',.45)
        self.fist(side,w)
        # Wide short gi sleeve that stops above the elbow.
        self.loft(side+' sleeve','Hips',self.tube([s,e],
                  [(-.2,1.2),(-.08,2.7),(.12,3.15),(.45,3.35),(.7,4.0),(.86,3.9),(.9,3.0)],ring),
                  lambda i,j:'gidark' if under(j) or i>=10 else 'gi',.58)

    # ---- hakama and sash ------------------------------------------------
    def flat(self, name, parent, points, x, paint):
        """One filled outline in the picture plane, at depth x.

        Layers need .1 mm between them, or the depth buffer speckles.
        """
        return self.surface(name,parent,[V((x,y,z)) for y,z in points],[tuple(range(len(points)))],[paint])

    def cut_cloth(self, name, points, x, paint, line=.6):
        """A filled shape with ink behind it. Shapes at one depth merge into one outline."""
        self.flat(name+' ink','Hips',grow(points,line),x+.3,'seam')
        self.flat(name,'Hips',points,x,paint)

    def trousers(self, side, hip, knee, cuff, x):
        """One leg: narrow at the waist, straight to its widest just above the gather."""
        h, k, c = (V((0,p.y,p.z)) for p in (hip,knee,cuff))
        thigh, shin = k-h, c-k
        if shin.length<.5:
            shin = V((0,0,-.5))
        length = thigh.length+shin.length
        # A leg that reaches toward the camera must not turn into a pumpkin.
        full = min(8.7, 3.4+length*.24)
        raised = min(1,max(0,(c.z-h.z+14)/10))
        top, joint = 4.3*(1-.12*raised), min(6.6,full)*(1-.2*raised)
        def side_of(axis):
            d = axis.normalized() if axis.length>.3 else V((0,0,-1))
            return V((0,-d.z,d.y)), abs(d.y)
        def width(n, hang, s, w):
            # Gravity: a level leg is bare along the top and the cloth bags underneath.
            return w*(1-s*n.z*hang*.45)
        def shape(start, axis, stations):
            n, hang = side_of(axis)
            edges = [[start+axis*t+n*s*width(n,hang,s,w) for t,w in stations] for s in (1,-1)]
            return [(p.y,p.z) for p in edges[0]+edges[1][::-1]]
        calf = [(0,joint),(.45,full),(.74,full*.93),(.91,full*.58),(1,2.9)]
        self.cut_cloth(side+' thigh',shape(h,thigh,[(-.04,top),(1,joint)]),x,'hak')
        self.cut_cloth(side+' calf',shape(k,shin,calf),x,'hak')
        hang = side_of(thigh)[1]
        ball = []
        for i in range(10):
            a = math.tau*(i+.5)/10
            r = joint*(1-math.sin(a)*hang*.3)
            ball.append((k.y+math.cos(a)*r, k.z+math.sin(a)*r))
        self.cut_cloth(side+' knee',ball,x,'hak')
        # Long pleats from the waist to the gather: a fold shadow and its ink edge.
        # A sharply bent knee creases the cloth, so each half then keeps its own.
        upper = [(h,thigh,.1,top+(joint-top)*.1),(h,thigh,.96,joint)]
        lower = [(k,shin,.45,full),(k,shin,.74,full*.9),(k,shin,.98,2.9)]
        bent = thigh.normalized().dot(shin.normalized())<.7
        runs = [upper,[(k,shin,.12,joint+(full-joint)*.3)]+lower] if bent else [upper+lower]
        def pleat(run, f):
            out = []
            for start,axis,t,w in run:
                n, hang = side_of(axis)
                p = start+axis*t+n*f*width(n,hang,1 if f>0 else -1,w)
                out.append((p.y,p.z))
            return out
        # A mesh keeps its point count, so each kind of run has parts of its own.
        for name,ob in self.parts.items():
            if name.startswith((side+' shade',side+' pleat')):
                ob.hide_render = True
        for r,run in enumerate(runs):
            if sum(axis.length for _,axis,_,_ in run)/len(run)<5:
                continue
            for i,(f,wedge) in enumerate(((-.58,.2),(-.08,.17),(.44,.2))):
                a, b, edge = pleat(run,f), pleat(run,f+wedge), pleat(run,f+.055)
                tag = f'{r}{i}-{len(run)}'
                self.flat(f'{side} shade {tag}','Hips',a+b[::-1],x-.15,'hakdark').hide_render = False
                self.flat(f'{side} pleat {tag}','Hips',a+edge[::-1],x-.3,'seam').hide_render = False

    def gather(self, side, cuff, foot, knee, depth, folded):
        """The tied band that closes a leg round the calf, seen from any angle."""
        axis = foot-cuff
        axis.x = 0
        if axis.length<2:
            axis = cuff-knee
            axis.x = 0
        axis = axis.normalized() if axis.length>.3 else V((0,0,-1))
        n = V((0,-axis.z,axis.y))
        outline = [cuff+axis*t+n*w for t,w in ((-2.3,2.9),(.9,2.8),(1.6,2.4),(1.6,-2.4),(.9,-2.8),(-2.3,-2.9))]
        self.cut_cloth(side+' gather',rounded([(p.y,p.z) for p in outline]),depth,'hakdark',.55)
        # A leg tucked up to the belt keeps some trouser above its band, or the
        # band floats on the sash like a loose block.
        up = knee-cuff
        up.x = 0
        up = up.normalized() if up.length>.5 else -axis
        m = V((0,-up.z,up.y))
        bag = [cuff+up*t+m*w for t,w in ((.8,2.8),(2.6,4.0),(4.6,3.4),(4.6,-3.4),(2.6,-4.0),(.8,-2.8))]
        for name in (side+' bag ink',side+' bag'):
            if name in self.parts:
                self.parts[name].hide_render = not folded
        if folded:
            self.cut_cloth(side+' bag',rounded([(p.y,p.z) for p in bag]),depth+.4,'hak',.55)
        # Seen end on, the band is a disc: it hides the cut top of the shin.
        flat = foot-cuff
        flat.x = 0
        size = 2.9 if flat.length<4 else 1.6
        ring = [(cuff.y+size*math.cos(a), cuff.z+size*math.sin(a)) for a in (math.tau*i/12 for i in range(12))]
        self.cut_cloth(side+' gather cap',ring,depth,'hakdark',.55)

    def waist(self, hip):
        up, ahead = self.plane('Hips')
        half = [(1.8,4.9),(-1.5,5.5),(-4.5,4.9),(-7,2.6)]
        outline = [(hip+ahead*w+up*z) for z,w in half]+[(hip-ahead*w+up*z) for z,w in half[::-1]]
        self.cut_cloth('Hakama waist',[(p.y,p.z) for p in outline],hip.x-2.75,'hak')

    def sash(self, hip, travel, frame, solve, draw):
        at = hip-travel
        up, ahead = self.plane('Hips')
        def yz(f, h):
            p = at+ahead*f+up*h
            return (p.y,p.z)
        if draw:
            # One flat band wound three times; the two turns show as slanted creases.
            band = [(-6.2,-2.9),(-6.7,-1.6),(-6.3,-.5),(-6.7,.7),(-6.2,2.9),(-2,3.3),(3,3.0),(6.2,3.2),
                    (6.7,1.7),(6.3,.5),(6.7,-.8),(6.1,-3.1),(2,-3.3),(-3,-3.0)]
            self.cut_cloth('Sash',[yz(*p) for p in band],at.x-7.3,'crimson',.55)
            self.flat('Sash lit','Hips',[yz(*p) for p in ((-6.5,-.3),(-2,.4),(3,0),(6.4,.4),(6.4,1.9),(3,1.6),
                                                          (-2,2.1),(-6.5,1.4))],at.x-7.5,'scarlet')
            for k,(a,b,c,w) in enumerate((((-6.6,-.6),(0,-1.6),(6.6,-.3),.32),((-6.6,1.2),(0,.3),(6.6,1.9),.32),
                                          ((-6,-2.6),(-1,-3.2),(4,-2.3),.45))):
                self.flat('Sash wrap '+str(k),'Hips',lens(yz(*a),yz(*b),yz(*c),w),at.x-7.65,'deep')
        knot = at+ahead*3.4-up*.2
        knot.x = at.x-8.05
        if draw:
            shape = [(1.9,.7),(1.2,1.9),(-.3,1.6),(-1.6,2.0),(-2.2,.6),(-1.8,-1.2),(-.4,-1.9),(1.4,-1.6),(2.2,-.4)]
            self.cut_cloth('Sash knot',[yz(3.4+f,-.2+h) for f,h in shape],knot.x,'scarlet',.55)
            self.flat('Sash knot crease','Hips',lens(yz(2.0,1.1),yz(3.6,-.2),yz(5.0,-1.2),.34),knot.x-.2,'deep')
        # Two square-cut ends from the knot to the knee.
        for j,(length,lean,width) in enumerate(((17.5,.04,1.55),(15,-.2,1.4))):
            root = knot+travel+V((-.3-j*.2,.5-j*1.3,-.9))
            guide = [root]
            for k in range(1,8):
                t = k/7
                sway = .05*math.sin(frame*.23-t*3+j)*t
                guide.append(guide[-1]+V((0,lean+sway,-1)).normalized()*length/7)
            path = solve('Sash tail '+str(j),guide,V((0,0,-.2)),.2,.7,(),1.0)
            if draw:
                # A low knot leaves no room to hang: swing the tail out, one each way,
                # tilting more toward the end until it just meets the deck.
                deck = 1.2+j*.2
                laid = [V((0,p.y,max(deck,p.z))) for p in path]
                lengths = [(b-a).length for a,b in zip(path,path[1:])]
                if min(p.z for p in path)<deck:
                    def swung(tilt):
                        out = [V((0,path[0].y,max(deck,path[0].z)))]
                        for k,length in enumerate(lengths):
                            a = min(math.pi/2, tilt*(.45+1.1*k/len(lengths)))
                            out.append(out[-1]+V((0,math.sin(a)*(1 if j==0 else -1),-math.cos(a)))*length)
                        return out
                    low, high = 0., 3.6
                    for _ in range(14):
                        mid = (low+high)*.5
                        low, high = (mid,high) if min(p.z for p in swung(mid))<deck else (low,mid)
                    laid = [V((0,p.y,max(deck,p.z))) for p in swung(high)]
                flat = [max(0,min(1,(3.5-p.z)/2)) for p in laid]
                path = [V((at.x-8.3-j*.3,p.y-travel.y,p.z-travel.z)) for p in laid]
                widths = [width*w*(1-.45*f) for w,f in zip((.6,.72,.85,.95,1,1.08,1.14,1.18),flat)]
                self.ribbon('Sash tail '+str(j),'Hips',path,widths,
                            'crimson' if j else 'scarlet','crimson' if not j else 'wine',.55,square=True)

    def ribbon(self, name, parent, path, widths, bright, shade, line, square=False):
        """A flat cloth band in the picture plane: lit upper half, one crease, shaded lower half."""
        path = [path[0]]+[(a+2*b+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        verts, faces, colors = [], [], []
        profile = [(-1,0),(-.62,.3),(-.2,.42),(-.06,.44),(.5,.4),(1,0),(0,-.3)]
        paint = [shade,shade,'deep',bright,bright,shade,shade]
        n, last = len(profile), len(path)-1
        for i,(p,w) in enumerate(zip(path,widths)):
            tangent = (path[min(i+1,last)]-path[max(0,i-1)]).normalized()
            across = X.cross(tangent)
            side = across.normalized() if across.length>.3 else Z
            if side.z<0:
                side = -side
            for a,b in profile:
                # The crease wanders, so the two tones read as a fold and not a stripe.
                if 0>a>-.5:
                    a += .34*math.sin(i*.8)
                verts.append(p+side*a*w-X*b)
            if i:
                for j in range(n):
                    a, b = (i-1)*n+j, (i-1)*n+(j+1)%n
                    faces.append((a,b,b+n,a+n))
                    colors.append(paint[j])
        faces += [tuple(range(n-1,-1,-1)), tuple(range(len(verts)-n,len(verts)))]
        colors += [shade,shade]
        self.surface(name,parent,verts,faces,colors,line)

    # ---- scarf ------------------------------------------------------------
    def plane(self, name):
        """A bone's up and forward, flattened into the picture plane."""
        up = self.frame(name)@Z
        up.x = 0
        if up.length<.5:
            up = up.lerp(Z,1-up.length/.5)
        up.normalize()
        return up, V((0,-up.z,up.y))

    def collar(self, neck, jaw):
        up, ahead = self.plane('Spine2')
        low = neck-up*2.2
        lean = jaw-low
        high = low+up*max(2.6,lean.dot(up))+ahead*lean.dot(ahead)
        x = neck.x-8.5
        def at(base, f, h):
            p = base+ahead*f+up*h
            return (p.y,p.z)
        mid = low.lerp(high,.5)
        outline = [at(low,-5.6,.3), at(low,-2.5,-1.6), at(low,1.8,-2.6), at(low,5.0,-1.8), at(low,6.0,0),
                   at(mid,4.6,-.2), at(high,4.4,-.4), at(high,3.4,.9), at(high,-.5,1.1), at(high,-3.3,.9),
                   at(high,-4.2,-.6), at(mid,-4.4,-.2)]
        self.cut_cloth('Collar',rounded(outline),x,'crimson',.55)
        lit = [at(high,-3.8,.2), at(high,-.5,.5), at(high,3.7,.2), at(high,3.9,-.5), at(high,-.2,-.6), at(high,-3.9,-.5)]
        self.flat('Collar lit','Neck',lit,x-.15,'scarlet')
        belly = [at(mid,-4.2,.2), at(mid,0,-.5), at(mid,4.6,-.6), at(low,5.0,.3), at(low,1,-.3), at(low,-4.6,.9)]
        self.flat('Collar belly','Neck',belly,x-.15,'scarlet')
        for k,(a,b,c,w,paint) in enumerate((
                (at(high,-4.0,-.2),at(high,.4,-2.0),at(high,4.4,-.6),.5,'deep'),
                (at(mid,-4.4,-.4),at(low,.6,-.2),at(low,5.6,-.2),.55,'deep'),
                (at(low,-4.8,.2),at(low,-.5,-2.0),at(low,3.6,-1.6),.34,'wine'))):
            self.flat('Collar fold '+str(k),'Neck',lens(a,b,c,w),x-.32,paint)

    def scarf(self, neck, travel, legs, frame, wind, speed, spin, solve, draw):
        turn = self.frame('Spine2')
        for j in range(2):
            label = 'Scarf tail '+str(j)
            root = neck+turn@V((0,3.2,.6-j*2.4))
            guide = [root]
            for k in range(1,10):
                t = k/9
                wave = math.sin(frame*.32-5*t+j*1.7)
                dz = -.06-.52*j+.3*wave*t+.3*speed+.18*spin
                guide.append(guide[-1]+V((0,1,dz)).normalized()*(4.55-j*.6))
            path = solve(label,guide,V((0,.3+.1*wind,.1*wind-.05)),.26,.74,legs,1.4)
            if draw:
                path = [V((-8.6+j*.5,p.y-travel.y,p.z-travel.z)) for p in path]
                widths = ([1.2,1.25,1.65,2.3,2.95,3.3,3.0,2.15,1.1,.03],
                          [1.05,1.05,1.4,1.95,2.55,2.9,2.65,1.9,1.0,.03])[j]
                path, widths = smooth(path), smooth(widths)
                self.ribbon(label,'Neck',path,widths,'crimson' if j else 'scarlet','wine' if j else 'crimson',.6)

    # ---- haori, only with HAORI_TAILS ---------------------------------------
    def haori(self, hip, travel, chest, legs, frame, wind, speed, spin, solve, draw):
        turn = self.frame('Hips')
        if draw:
            ring = 22
            rows = [(5,7.1,6),(2.4,8.2,7),(-1.6,8.9,7.6),(-4.9,9.3,8.1),(-5.4,9.35,8.15)]
            verts, faces, colors = [], [], []
            for i,(z,rx,ry) in enumerate(rows):
                for k in range(ring+1):
                    a = math.radians(38+284*k/ring)
                    # Longest at the back, rising to the open front corners.
                    drop = z*(1+.28*(1-math.cos(a))*.5) if z<0 else z
                    off = turn@V((rx*math.sin(a),2.7-ry*math.cos(a),drop))
                    off.x *= .5
                    verts.append(hip-travel+off)
                    if not i or not k: continue
                    b = i*(ring+1)+k
                    faces.append((b-ring-2,b-ring-1,b,b-1))
                    colors.append('seam' if i==4 or k in (1,ring) else 'gidark' if k%4==1 else 'gi')
            self.surface('Haori hem','Hips',verts,faces,colors)
        # Two staggered tails sewn under the belt. Gravity hangs them at rest,
        # and hip speed or spin streams them backward.
        thighs = [(a,b,r*.72) for a,b,r in legs]
        for j in range(2):
            label = 'Haori tail '+str(j)
            root = hip+turn@V((j*7-3.5,8.7,-1.5))
            length = (22,26)[j]
            stream = min(1.02,.72*speed+.55*spin)
            guide = [root]
            for k in range(1,9):
                t = k/8
                a = .36+.15*j+stream*(.75+.25*t)+(.05+.1*stream)*math.sin(frame*.24-t*3+j)
                away = V((.05*(2*j-1),math.sin(a),-math.cos(a)))
                away = away.lerp(turn@V((0,.42,-.9)),max(0,.8-2.6*t))
                guide.append(guide[-1]+away.normalized()*length/8)
            path = solve(label,guide,V((0,.05+.42*stream,-.62+.3*stream+.16*wind)),.2,.74,thighs,1.2)
            if draw:
                self.ribbon(label,'Hips',[p-travel for p in path],[1.9,2.5,3,3.4,3.7,3.9,4,3.5,.02],
                            'gi','gidark',.55)

    # ---- scabbard ---------------------------------------------------------
    def saya(self, hip):
        """Scabbard through the belt, rigid with the pelvis. Sheathed it carries the grip."""
        turn = self.frame('Hips')
        axis = turn@V(SAYA_AXIS).normalized()
        axis.x = 0
        if axis.length<.6:
            axis = axis.lerp(V(SAYA_AXIS).normalized(),1-axis.length/.6)
        axis.normalize()
        out = -X
        up = out.cross(axis)
        if up.z<0:
            up = -up
        mouth = turn@V((0,SAYA_AT[1],SAYA_AT[2]))
        mouth.x = SAYA_AT[0]
        # Distance along the scabbard, half height, half depth, paint of the run.
        hilt = [(-12.6,.85,.7,'gold'),(-12.2,1.05,.8,'gold'),(-11.3,.95,.75,'skinny'),(-9.6,.85,.66,'gilight'),
                (-9.0,.9,.68,'skinny'),(-7.3,.85,.66,'gilight'),(-6.7,.9,.68,'skinny'),(-5.0,.85,.66,'gilight'),
                (-4.4,.9,.68,'skinny'),(-2.7,.85,.66,'gilight'),(-2.1,.9,.68,'skinny'),(-.9,.95,.7,'gold'),
                (-.85,2.3,1.5,'goldlight'),(-.3,2.3,1.5,'gold'),(.3,2.3,1.5,'gold'),(.35,1.25,.95,'gold')]
        sheath = [(1.2,1.2,.9,'skinny'),(8,1.16,.86,'skinny'),(16,1.12,.84,'skinny'),(24,1.08,.8,'skinny'),
                  (28.4,1.06,.8,'gold'),(28.5,1.22,.92,'gold'),(30.8,1.1,.84,'goldlight'),(31.6,.6,.5,'gold')]
        def build(name, runs, shift):
            ring = [math.tau*(k+.5)/10 for k in range(10)]
            rings = []
            for d,r,depth,_ in runs:
                centre = mouth+axis*d+up*(.0022*max(0,d)**2)
                rings.append([hip+centre+up*(math.sin(a)*r)+out*(math.cos(a)*depth*.3) for a in ring])
            lift = max(0,.9-min(p.z for r in rings for p in r))
            def tone(i,j):
                paint = runs[i][3]
                # One specular line along the upper shoulder of the lacquer.
                return 'gilight' if paint=='skinny' and runs[i][1]<1.21 and runs[i][0]>=1 and j==1 else paint
            return self.loft(name,'Hips',[[p+Z*lift for p in r] for r in rings],tone,shift)
        if self.sheathed:
            build('Saya',hilt+sheath,.55)
        if EMPTY_SAYA:
            mouthpiece = [(-.2,1.2,.9,'gold'),(1.1,1.25,.95,'gold')]
            if not self.sheathed:
                build('Saya empty',mouthpiece+sheath,.55)
            if 'Saya empty' in self.parts:
                self.parts['Saya empty'].hide_render = self.sheathed

    def step(self, frame, travel, cuffs, draw):
        # Use source-space motion, including horizontal displacement removed at render.
        hip = self.position('Hips') + travel
        head = self.position('Head') + travel
        # Open the chin away from the raised near shoulder in the two tucked
        # moves. Ease through the accent across source frames, before lag.
        for peak, lift in self.lifts:
            head += Z*lift*math.exp(-((frame-peak)/3.5)**2)
        neck = self.position('Neck') + travel
        across = (self.position('LeftUpLeg')-self.position('RightUpLeg')).normalized()
        if self.tween:
            # Draw between two snapshots (a, b, fraction) without simulating.
            before, after, part = self.tween
            self.velocity = before['velocity'].lerp(after['velocity'],part)
            self.turn = before['turn']+(after['turn']-before['turn'])*part
        elif self.last is not None:
            oldHip,oldAcross = self.last
            self.velocity = self.velocity.lerp(hip-oldHip,.43)
            self.turn = self.turn*.58 + across.cross(oldAcross).length*.42
        self.last = hip,across
        speed = min(1.5, self.velocity.length*.19)
        spin = min(1, self.turn*2.9)
        wind = math.sin(frame*.21)+.4*math.sin(frame*.49)

        def solve(name, path, force, stiffness, drag, bodies=(), floor=None):
            if self.tween:
                before, after, part = self.tween
                return [path[0]+a.lerp(b,part) for a,b in zip(before['chains'][name],after['chains'][name])]
            if name not in self.chains:
                arc = sum((a-b).length for a,b in zip(path,path[1:]))
                self.chains[name] = Chain(len(path)-1,arc,stiffness,drag)
            return self.chains[name].step(path,force,bodies,floor)

        legs=[]
        cuffs = [c+travel for c in cuffs]
        # Depth of each flat leg: the nearer one is cut in front, so one contour
        # separates the two. A hand resting on a leg pushes that leg back behind it.
        near = 0 if cuffs[0].x<cuffs[1].x else 1
        depth = [hip.x-travel.x-(3.7 if j==near else 2.0) for j in (0,1)]
        for hand in (self.position(side+'Hand')+travel for side in ('Right','Left')):
            for j,side in enumerate(('Right','Left')):
                knee = self.position(side+'Leg')+travel
                for spot in (knee, knee.lerp(hip,.4), knee.lerp(cuffs[j],.5)):
                    if math.hypot(hand.y-spot.y,hand.z-spot.z)<9 and hand.x<spot.x+4:
                        depth[j] = max(depth[j],hand.x-travel.x+3)
        depth[1-near] = max(depth[1-near],depth[near]+1.7)
        for j,side in enumerate(('Right','Left')):
            a = hip + across*(j*2-1)*3.6 - Z*.5
            b = cuffs[j]
            knee = self.position(side+'Leg')+travel
            foot = self.position(side+'Foot')+travel
            legs.extend([(a,knee,6.0),(knee,b,5.5),(b,foot,3.2)])
            if draw:
                self.trousers(side, a-travel, knee-travel, b-travel, depth[j])
                end = b+(b-foot).normalized()*3
                self.gather(side, b-travel, foot-travel, knee-travel, min(b.x,end.x)-travel.x-3.0,
                            math.hypot(b.y-hip.y,b.z-hip.z)<15)
                self.arm(side)
        if draw:
            self.waist(hip-travel)
            self.torso()
            self.neck()
            self.saya(hip-travel)
        self.sash(hip,travel,frame,solve,draw)
        if HAORI_TAILS:
            self.haori(hip,travel,self.position('Spine2'),legs,frame,wind,speed,spin,solve,draw)
        self.scarf(neck,travel,legs,frame,wind,speed,spin,solve,draw)
        self.crown(head,travel,solve,frame,wind,speed,draw)
        if draw:
            jaw = head-travel+Z*2.6+self.head@V((0,.3,-3.2))
            self.collar(neck-travel,jaw)

    # ---- head and hair ----------------------------------------------------
    def crown(self,head,travel,solve,frame,wind,speed,draw):
        # A layered flat profile, held facing the camera: ink, black mane,
        # crimson rim on every spike, charcoal locks, face, eye.
        def world(p, depth):
            return head-travel+Z*2.6+self.head@V((depth,p[0],p[1]))

        def flat(name, points, depth, paint):
            self.surface(name,'Head',[world(p,depth) for p in points],
                         [tuple(range(len(points)))],[paint])

        # Each spike tip lags behind the skull on its own chain.
        spikes = []
        for j,(a,tip,b) in enumerate(SPIKES):
            a, tip, b = (V((0,*head_point(p))) for p in (a,tip,b))
            root = a.lerp(b,.5)
            if j>2:
                tip = root+(tip-root)*1.14
            arm = tip-root
            guide = [head+self.head@(root+arm*(i/4)) for i in range(5)]
            flex = min(1,arm.length/9)
            gust = .34*wind+.3*math.sin(frame*.29+j*.7)
            path = solve('Lock '+str(j),guide,V((0,.3+speed*.42,gust*.8+speed*.5))*flex,.36,.62)
            drift = self.head.inverted()@(path[-1]-guide[-1])
            drift.x = 0
            limit = arm.length*.17
            if drift.length>limit:
                drift *= limit/drift.length
            spikes.append((a,tip+drift,b,drift,root))
        if not draw:
            return
        def yz(p):
            return (p.y,p.z)
        # Core and spikes are separate simple shapes, so a swinging tip can
        # never tangle the fill. Fills cover the ink where they overlap.
        outline = [head_point(p) for p in FACE]
        heart = V((0,*head_point((560,650))))
        shapes, rims = [], []
        for j,(a,tip,b,drift,root) in enumerate(spikes):
            small = j<3
            def edge(p,q,width):
                # A slightly convex edge and its inner rim line.
                d = q-p
                n = V((0,d.z,-d.y)).normalized()
                if n.dot(p.lerp(q,.5)-root)<0:
                    n = -n
                m = p.lerp(q,.5)+n*d.length*.035+drift*.25
                return m, m-n*width
            upper = .92 if small else 1.4
            m1,i1 = edge(a,tip,upper)
            m2,i2 = edge(tip,b,upper*.62)
            deep = tip+(root-tip).normalized()*min(3.6,(root-tip).length*.42)
            if j:
                outline.append(yz(a))
            if j==len(spikes)-1:
                outline.append(yz(b))
            shapes.append([yz(p) for p in (a,m1,tip,m2,b,root.lerp(heart,.3))])
            rims.append([yz(p) for p in (a,m1,tip,m2,b,i2,deep,i1)])
        outline += [head_point(p) for p in NAPE]
        flat('Hair ink',grow(outline,.55),-6.5,'seam')
        flat('Hair mass',outline,-6.6,'hair')
        for j,shape in enumerate(shapes):
            flat('Hair spike ink '+str(j),grow(shape,.55),-6.5-j*.001,'seam')
            flat('Hair spike '+str(j),shape,-6.6-j*.001,'hair')
        for j,rim in enumerate(rims):
            # Lit upper flank, darker under flank, as the target paints each spike.
            a,m1,tip,m2,b,i2,deep,i1 = rim
            flat('Hair rim '+str(j),[a,m1,tip,deep,i1],-6.7-j*.004,'rim')
            flat('Hair rim under '+str(j),[tip,m2,b,i2,deep],-6.701-j*.004,'rimdark')
        for j,(a,b,c,w) in enumerate(STROKES):
            stroke = lens(head_point(a),head_point(b),head_point(c),w*TRACE)
            flat('Hair lock '+str(j),stroke,-7.0-j*.003,'stroke')
            # A hairline of ink under each lock keeps them separate.
            lift = [(y,z-w*TRACE*.75) for y,z in lens(head_point(a),head_point(b),head_point(c),w*TRACE*.45)]
            flat('Hair shade '+str(j),lift,-6.86-j*.003,'face')
        face = [head_point(p) for p in FACE+[(236,660),(262,596),(330,566),(430,640),(486,790),(560,930),
                                           (640,975),(628,1100),(440,1100),(468,1030),(455,1003),(402,1024)]]
        flat('Face',face,-7.15,'face')
        centre = (352,762)
        eye = [head_point((centre[0]+(p[0]-centre[0])*1.18,centre[1]+(p[1]-centre[1])*1.18)) for p in EYE]
        flat('Eye',eye,-7.3,'white')
        self.eye = world(head_point(centre),-7.3)*.001
