"""Secondary motion in FBX millimetres. X is depth, -Y is forward, Z is up."""
import math
import bpy
import bmesh
import numpy as np
import head
from mathutils import Vector as V, Matrix

X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
prefix = 'mixamorig:'

# Every ink contour is drawn at this fraction of its nominal width.
INK = .8
# Arc of each coat edge from the belt to the hem, mm: past the knee, above the boot.
COAT = 31.5
# True wears the empty scabbard while the blade is drawn, as the still image does.
EMPTY_SAYA = False

# Flat paint, sampled from the target design (sRGB).
PAINT = dict(
    seam=(4,3,3), face=(12,11,12), hair=(23,22,23), stroke=(34,32,34),
    gi=(31,28,29), gidark=(20,18,19), gilight=(46,42,43), skinny=(17,16,17),
    hak=(36,32,32), hakdark=(25,22,22),
    crimson=(176,17,35), scarlet=(204,27,43), wine=(122,9,24), deep=(82,5,16),
    rim=(206,24,42), rimdark=(150,13,30), trim=(212,32,44), silver=(196,202,212), gold=(206,146,58), goldlight=(245,205,112), white=(255,255,255))
# Trunk bones and how far the costume reaches below them, mm.
BULK = (('Hips',5.5),('Spine1',5.5),('Neck',3.5),('Head',4),('LeftForeArm',2.4),('RightForeArm',2.4),
        ('LeftLeg',4),('RightLeg',4),('LeftHand',2),('RightHand',2))
# Scabbard mouth on the near face of the belt: depth is free in a side view.
SAYA_AT, SAYA_AXIS = (-7.6,-2.6,1.4), (.0,.83,-.55)

# The head is a flat profile, drawn in head.py. (y, z) in mm from the skull bone, eye fixed.
HEAD_SCALE = 1/34   # mm per design pixel
HEAD_TILT = 0       # degrees, chin up
def head_point(p):
    f, h = (p[0]-head.EYE_AT[0])*HEAD_SCALE, (head.EYE_AT[1]-p[1])*HEAD_SCALE
    c, s = math.cos(math.radians(HEAD_TILT)), math.sin(math.radians(HEAD_TILT))
    return -4.2-(f*c-h*s), 3.7+f*s+h*c

def lock_weights(p):
    """How far each lock carries a design point: 0 at its root, 1 at its tip, fading off its sides."""
    out = []
    for (rx,ry),(tx,ty),half in head.LOCKS:
        ax, ay = tx-rx, ty-ry
        size = math.hypot(ax,ay)
        t = ((p[0]-rx)*ax+(p[1]-ry)*ay)/size**2
        off = abs((p[0]-rx)*ay-(p[1]-ry)*ax)/size
        side = min(1,max(0,2-off/(half*max(0,1.1-t)+14)))
        out.append(min(1.05,max(0,t))**1.6*side)
    total = sum(out)
    return [w/max(1,total) for w in out]

HEAD_LAYERS = [('Hair ink',head.HEAD,-5.9,'seam'), ('Head',head.HEAD,-6.1,'seam'), ('Hair red',head.RED,-6.4,'scarlet'),
               ('Hair shade',head.SHADE,-6.6,'crimson'), ('Hair core',head.CORE,-6.8,'hair'),
               ('Hair strand',head.STRANDS,-7.0,'stroke'), ('Eye',head.EYE,-7.3,'white')]
HEAD_LAYERS = [(f'{name} {k}',[(head_point(p),lock_weights(p)) for p in shape],depth,paint)
               for name,shapes,depth,paint in HEAD_LAYERS for k,shape in enumerate(shapes)]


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
        """Create or update one costume mesh. line is its nominal ink contour in mm."""
        line *= INK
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
                ('Under lapel',[(5.4,40),(4.4,28),(3.2,16),(2.4,6),(1.7,-2),(1.1,-8)],1.0,'gilight'),
                ('Lapel',[(5.3,-66),(4.6,-60),(3.8,-54),(2.9,-49),(2,-46),(1,-45),(.2,-45)],1.5,'trim'),
                ('Front edge',[(5.2,-30),(4.4,-24),(3.4,-20),(2.4,-19),(1.4,-19),(.2,-20)],1.9,'trim'),
                ('Side seam',[(4.6,-104),(3.2,-100),(2,-98),(1,-102),(.1,-106)],.35,'seam'),
                ('Back seam',[(5.6,180),(4,180),(2.5,180),(1,180),(.1,180)],.35,'seam')):
            verts, faces, colors = [], [], []
            for i,(k,deg) in enumerate(path):
                angle = math.radians(deg)
                verts += [thin(at(k,angle+s*width/11,1.0 if edge=='trim' else .3),k) for s in (-1,-.45,.55,1)]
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
        # The coat sleeve runs past the elbow and ends in a crimson band.
        self.loft(side+' lower sleeve','Hips',self.tube([s,e,w],
                  [(.36,2.9),(.5,3.0),(.62,3.0),(.72,3.05)],ring),lambda i,j:'gidark' if under(j) else 'gi',.55)
        self.loft(side+' cuff','Hips',self.tube([e,w],[(.38,3.1),(.48,3.15)],ring,steps=2),lambda i,j:'trim',.5)
        # The dark mouth keeps the band a thin rim when the arm points at the camera.
        self.loft(side+' sleeve mouth','Hips',self.tube([e,w],[(.36,2.6),(.53,2.6)],ring,steps=2),lambda i,j:'gidark',.3)
        self.loft(side+' wrist','Hips',self.tube([e,w],[(.8,1.75),(1.03,1.7)],ring,steps=3),
                  lambda i,j:'gidark',.45)
        self.fist(side,w)
        # Upper sleeve, down to the elbow.
        self.loft(side+' sleeve','Hips',self.tube([s,e],
                  [(-.2,1.2),(-.08,2.7),(.12,3.15),(.45,3.3),(.7,3.3),(.95,3.1),(1.04,2.8)],ring),
                  lambda i,j:'gidark' if under(j) else 'gi',.58)

    # ---- hakama and sash ------------------------------------------------
    def flat(self, name, parent, points, x, paint):
        """One filled outline in the picture plane, at depth x.

        Layers need .1 mm between them, or the depth buffer speckles.
        """
        return self.surface(name,parent,[V((x,y,z)) for y,z in points],[tuple(range(len(points)))],[paint])

    def cut_cloth(self, name, points, x, paint, line=.6):
        """A filled shape with ink behind it. Shapes at one depth merge into one outline."""
        self.flat(name+' ink','Hips',grow(points,line*INK),x+.3,'seam')
        self.flat(name,'Hips',points,x,paint)

    def trousers(self, side, hip, knee, cuff, x):
        """One slim leg, seen through the splits of the coat."""
        h, k, c = (V((0,p.y,p.z)) for p in (hip,knee,cuff))
        thigh, shin = k-h, c-k
        if shin.length<.5:
            shin = V((0,0,-.5))
        length = thigh.length+shin.length
        # A leg that reaches toward the camera must not turn into a pumpkin.
        full = min(4.7, 2.6+length*.13)
        raised = min(1,max(0,(c.z-h.z+14)/10))
        top, joint = 4.3*(1-.12*raised), min(4.6,full)*(1-.2*raised)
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
        calf = [(0,joint),(.45,full*.95),(.74,full*.86),(.91,full*.74),(1,2.9)]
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

    def sash(self, hip):
        """A flat crimson belt with a square silver buckle at the front."""
        up, ahead = self.plane('Hips')
        def yz(f, h):
            p = hip+ahead*f+up*h
            return (p.y,p.z)
        x = hip.x-8.3
        band = [(-6.3,-2.7),(-6.5,0),(-6.3,2.7),(-2,3.0),(3,2.9),(6.3,2.9),(6.6,0),(6.3,-2.8),(2,-3.0),(-3,-2.9)]
        self.cut_cloth('Sash',[yz(*p) for p in band],x,'crimson',.55)
        self.flat('Sash lit','Hips',[yz(*p) for p in ((-6.3,.3),(-2,.6),(3,.5),(6.4,.5),(6.2,2.3),(3,2.3),(-2,2.4),(-6.2,2.1))],
                  x-.2,'scarlet')
        for k,(a,b,c,w) in enumerate((((-6.4,.1),(0,.5),(6.5,.2),.26),((-6.2,-1.5),(-1,-2.1),(3,-1.6),.26))):
            self.flat('Sash wrap '+str(k),'Hips',lens(yz(*a),yz(*b),yz(*c),w),x-.35,'deep')
        def square(f, h, r, s):
            return [yz(f-r,h-s),yz(f-r,h+s),yz(f+r,h+s),yz(f+r,h-s)]
        self.cut_cloth('Buckle',square(4.2,0,2.25,2.75),x-.9,'white',.55)
        self.flat('Buckle shade','Hips',[yz(1.95,-2.75),yz(1.95,-1.9),yz(5.6,-1.9),yz(5.6,2.75),yz(6.45,2.75),yz(6.45,-2.75)],
                  x-1.0,'silver')
        self.flat('Buckle ink','Hips',square(4.2,0,1.3,1.75),x-1.1,'seam')
        self.flat('Buckle hole','Hips',square(4.2,0,.95,1.4),x-1.2,'scarlet')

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
        # A close wrap: little wider than the neck, leaning with it.
        outline = [at(low,-4.1,.5), at(low,-1.8,-.7), at(low,1.4,-1.5), at(low,3.7,-1.3), at(low,4.3,0),
                   at(mid,3.7,-.1), at(high,3.5,-.3), at(high,3.1,.7), at(high,-.4,.9), at(high,-2.9,.8),
                   at(high,-3.4,-.4), at(mid,-3.6,-.1)]
        self.cut_cloth('Collar',rounded(outline),x,'scarlet',.55)
        belly = [at(mid,-3.4,-.9), at(mid,0,-1.5), at(mid,3.6,-1.3), at(low,4.0,.1), at(low,3.4,-1.1), at(low,1.3,-1.3),
                 at(low,-1.7,-.5), at(low,-3.8,.5)]
        self.flat('Collar belly','Neck',belly,x-.15,'crimson')
        for k,(a,b,c,w) in enumerate((
                (at(high,-2.4,-.7),at(high,.3,-1.7),at(high,3.0,-1.0),.2),
                (at(mid,-3.1,-.6),at(mid,0,-1.7),at(mid,3.2,-1.3),.24))):
            self.flat('Collar fold '+str(k),'Neck',lens(a,b,c,w),x-.32,'deep')

    def scarf(self, neck, travel, legs, frame, wind, speed, spin, solve, draw):
        # Two long tails leave the knot together and part toward their ends.
        turn = self.frame('Spine2')
        for j in range(2):
            label = 'Scarf tail '+str(j)
            root = neck+turn@V((0,3.2,.7-j*1.3))
            guide = [root]
            for k in range(1,13):
                t = k/12
                wave = math.sin(frame*.32-6.4*t+j*.5)
                dz = -.10-.20*t-.42*j*t*t+.52*wave*(.35+.65*t)+.3*speed+.18*spin
                guide.append(guide[-1]+V((0,1,dz)).normalized()*(3.95-j*.75))
            path = solve(label,guide,V((0,.3+.1*wind,.1*wind-.07)),.24,.76,legs,1.4)
            if draw:
                path = [V((-8.6+j*.5,p.y-travel.y,p.z-travel.z)) for p in path]
                # Even cloth that narrows to a point. A bulge in the middle reads as a paddle.
                widths = ([1.5,1.8,2.1,2.35,2.5,2.55,2.5,2.4,2.2,1.9,1.45,.85,.03],
                          [1.4,1.6,1.85,2.05,2.2,2.25,2.2,2.1,1.9,1.6,1.2,.7,.03])[j]
                path, widths = smooth(path), smooth(widths)
                self.ribbon(label,'Neck',path,widths,'crimson' if j else 'scarlet','wine' if j else 'crimson',.6)

    # ---- coat ---------------------------------------------------------------
    def strip(self, name, left, right, paint):
        """Quads between two polylines of the same length. Folding over itself is harmless."""
        n = len(left)
        verts = list(left)+list(right)
        self.surface(name,'Hips',verts,[(i,i+1,n+i+1,n+i) for i in range(n-1)],[paint]*(n-1))

    def drape(self, thigh, shin, root, front, split):
        """Resting line of one coat edge, from the belt down, for the pose of its leg.

        The edge on the side the leg swings to lies on the leg and falls from the knee.
        The other hangs, and follows the leg only a little.
        """
        up, ahead = self.plane('Hips')
        # Cloth hangs down, unless he is upside down in a roll: then it wraps the body.
        down = (-up).lerp(-Z,min(1,max(0,(up.z+.1)/.7)))
        down = down.normalized() if down.length>.2 else -up
        fore = V((0,down.z,-down.y))
        def angle(v):
            return math.atan2(v.dot(fore),v.dot(down))
        def heading(a):
            return down*math.cos(a)+fore*math.sin(a)
        for v in (thigh,shin):
            v.x = 0
        # A leg aimed at the camera has no useful angle in the picture.
        one = angle(thigh)*min(1,thigh.length/9) if thigh.length>.3 else 0
        two = angle(shin)*min(1,shin.length/9) if shin.length>.3 else 0
        s = 1 if front else -1
        n = 10
        t = min(1,max(0,(s*one+.2)/.4))
        t = t*t*(3-2*t)
        # The cloth is cut full enough to fall past a raised knee.
        step = (COAT+7.5*t*min(1,abs(one)))/n
        # On the leg: round the outside of the knee, then down.
        # A straight leg carries the edge down in one line. A bent knee pushes it out.
        crook = min(1,abs(one-two)/.9)
        knee = thigh+heading(one+s*math.pi/2)*(4.7+.7*crook)+heading(one)*1.6*crook
        rest = two*(.65 if s*two>0 else .12)*crook+(one*.75+two*.25)*(1-crook)+s*.05
        first = knee-root
        on, off, p, q = [V()], [V()], V(), V()
        for i in range(n):
            d = first.normalized() if (i+.5)*step<first.length else heading(rest)
            p = p+d*step
            on.append(p)
            q = q+heading(one*(.42 if split else .16)*(1-.3*i/n)+s*(.03 if split else .09))*step
            off.append(q)
        return [a.lerp(b,t) for a,b in zip(off,on)]

    def grounded(self, path, side, floor):
        """Cloth that reaches the deck gathers there and trails a little way outward."""
        out = [path[0]]
        for a,b in zip(path,path[1:]):
            length, p = (b-a).length, out[-1]+(b-a)
            if p.z<floor:
                length *= .4
                drop = max(-length,min(length,floor-out[-1].z))
                p = out[-1]+V((0,-side*math.sqrt(max(0,length**2-drop**2)),drop))
            out.append(p)
        # Equal steps again, for the chain.
        run = [0.]
        for a,b in zip(out,out[1:]):
            run.append(run[-1]+(b-a).length)
        even, i = [], 0
        for k in range(len(out)):
            want = run[-1]*k/(len(out)-1)
            while i<len(out)-2 and run[i+1]<want:
                i += 1
            even.append(out[i].lerp(out[i+1],min(1,(want-run[i])/max(.001,run[i+1]-run[i]))))
        return even

    def coat(self, hip, travel, limbs, depth, near, frame, wind, speed, spin, solve, draw):
        """The split skirt of the haori: one panel over each leg, simulated along both edges."""
        up, ahead = self.plane('Hips')
        for j,(top,knee,foot) in enumerate(limbs):
            close = j==near
            thigh, shin = knee-hip, foot-knee
            lean = max(-1,min(1,math.atan2(-thigh.y,-thigh.z if thigh.z<-.1 else .1)/1.05))
            # Where the panel is sewn to the belt. A leg that swings out takes its panel with it.
            roots = (1.4+3.9*max(0,lean), -6.0) if close else (6.1, -.6+4.6*min(0,lean))
            edges = []
            for front,f in ((True,roots[0]),(False,roots[1])):
                sewn = hip+ahead*f-up*1.6
                sewn.x = 0
                guide = self.drape(thigh.copy(),shin.copy(),sewn-V((0,hip.y,hip.z)),front,front==close)
                guide = self.grounded([sewn+p for p in guide],1 if front else -1,1.2)
                flap = math.sin(frame*.27+j*1.3+(0 if front else .8))
                force = V((0,.05+.1*wind+.42*speed+.2*spin,-.12+.05*flap+.12*speed+.2*spin))
                edges.append(solve(f'Coat {j}{int(front)}',guide,force,.3,.66,(),1.2,7))
            if draw:
                fore, aft = ([V((0,p.y-travel.y,max(1.2,p.z))) for p in smooth(e)] for e in edges)
                self.panel(('Far','Near')[close],fore,aft,*depth[j],close)

    def panel(self, name, fore, aft, x, low, close):
        """Paint one coat panel. u runs from the split edge to the outer one, v from belt to hem.

        Depth runs evenly from x at the belt to low at the hem, the same for every layer.
        """
        def deep(p, v, layer):
            return V((x+(low-x)*v+layer,p.y,p.z))
        split, outer = (fore,aft) if close else (aft,fore)
        def at(u, v, drop=0):
            a, b = sample(split,v), sample(outer,v)
            p = a.lerp(b,u)
            fall = ((a+b)*.5-(sample(split,max(0,v-.12))+sample(outer,max(0,v-.12)))*.5)
            fall = fall.normalized() if fall.length>.2 else V((0,0,-1))
            p = p+fall*(1.5*math.sin(math.pi*min(1,max(0,u)))*v*v+drop)
            p.z = max(1.2,p.z)
            return p
        def wide(v):
            return max(2.5,(sample(split,v)-sample(outer,v)).length)
        rows = [i/16 for i in range(17)]
        def grid(label, u0, u1, end, depth, paint, line=0):
            # line grows the shape on every side, for the ink behind it.
            cols, verts, faces = 8, [], []
            for i,v in enumerate(rows):
                for k in range(cols+1):
                    u = u0-line/wide(v)+(u1-u0+2*line/wide(v))*k/cols
                    p = at(u,v*end,line if i==16 else -line if i==0 else 0)
                    verts.append(deep(p,v*end,depth))
                    if i and k:
                        b = i*(cols+1)+k
                        faces.append((b-cols-2,b-cols-1,b,b-1))
            self.surface(f'{name} {label}','Hips',verts,faces,[paint]*len(faces))
        def line(label, left, right, layer, paint):
            """A strip between two runs of (u, v)."""
            self.strip(f'{name} {label}',*[[deep(at(u,v),v,layer) for u,v in run] for run in (left,right)],paint)
        def along(label, inset, width, v0, v1, layer, paint, side=0):
            """A line of constant width beside the split edge (side 0) or the outer one."""
            vs = [v0+(v1-v0)*i/16 for i in range(17)]
            line(label,*[[(1-mm/wide(v) if side else mm/wide(v), v) for v in vs] for mm in (inset,inset+width)],layer,paint)
        ink = .6*INK
        # A second layer shows past the split: the dark inner skirt with a fine wine edge.
        tuck = -min(.3,4.6/wide(1))
        grid('lining ink',tuck,.2,.955,.75,'seam',ink)
        grid('lining',tuck,.2,.955,.6,'hakdark')
        line('lining edge',*[[(tuck+mm/wide(v),v*.955) for v in rows] for mm in (.1,.55)],.48,'wine')
        grid('ink',0,1,1,.32,'seam',ink)
        grid('cloth',0,1,1,0,'gi')
        # Long folds fan out from the belt: a shaded band beside a lit crease.
        for k,(u,shade) in enumerate(((.36,.13),(.60,.12),(.82,.1))):
            fan = [.05+.9*i/16 for i in range(17)]
            line(f'fold {k}',[(u,v) for v in fan],[(u+shade*min(1,v*1.6),v) for v in fan],-.14,'gidark')
            line(f'crease {k}',[(u,v) for v in fan],
                 [(u-.34*math.sin(math.pi*i/16)/wide(v),v) for i,v in enumerate(fan)],-.26,'gilight')
        base, high = 1-1.0/COAT, 1-2.5/COAT
        band = 1.75 if close else 2.0
        def level(v):
            a, b = .45/wide(v), 1-1.15/wide(v)
            return [(a+(b-a)*i/16,v) for i in range(17)]
        line('hem',level(high),level(base),-.4,'trim')
        along('trim',.45,band,0,base,-.4,'trim')
        along('trim shade',.45+band*.72,band*.28,0,high,-.52,'crimson')
        along('side trim',1.1,.5,.1,base,-.4,'rim',1)
        # Two small whorls above the hem, at the corners.
        for k,u in enumerate((.36,.74)):
            v = 1-6.2/COAT
            centre, right, below = at(u,v), at(u+.1,v)-at(u-.1,v), at(u,v+.05)-at(u,v-.05)
            # They shrink away where the hem lies on the deck.
            size = 1.95*min(1,wide(v)/11)*min(1,max(.01,(centre.z-1.6)/2.4))
            right = right.normalized() if right.length>.05 else Y
            below = below.normalized() if below.length>.05 else -Z
            pts = [[],[]]
            for i in range(33):
                s = i/32
                a = math.tau*1.45*s+(.4 if k else 2.2)
                r, w = size*(.16+.84*s), size*.17*(.55+.45*math.sin(math.pi*min(1,s*1.15)))
                for side,run in ((-1,pts[0]),(1,pts[1])):
                    reach = math.sin(a)*(r+side*w)
                    p = centre+right*(math.cos(a)*(1 if k else -1)*(r+side*w))+below*reach
                    run.append(deep(p,v+reach/COAT,-.6))
            self.strip(f'{name} whorl {k}',*pts,'trim')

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
                # It lies over the coat, which slopes toward the camera on its way down.
                centre = mouth+axis*d+up*(.0022*max(0,d)**2)-X*(.45*max(0,d))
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
        skull = self.position('Head') + travel
        # Open the chin away from the raised near shoulder in the two tucked
        # moves. Ease through the accent across source frames, before lag.
        for peak, lift in self.lifts:
            skull += Z*lift*math.exp(-((frame-peak)/3.5)**2)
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

        def solve(name, path, force, stiffness, drag, bodies=(), floor=None, leash=None):
            if self.tween:
                before, after, part = self.tween
                return [path[0]+a.lerp(b,part) for a,b in zip(before['chains'][name],after['chains'][name])]
            if name not in self.chains:
                arc = sum((a-b).length for a,b in zip(path,path[1:]))
                self.chains[name] = Chain(len(path)-1,arc,stiffness,drag)
            chain = self.chains[name]
            if leash is None:
                return chain.step(path,force,bodies,floor)
            # The coat: its edges change length with the pose, and never swing far from rest.
            chain.length = sum((a-b).length for a,b in zip(path,path[1:]))/chain.count
            chain.step(path,force,bodies,floor)
            for i,(p,q) in enumerate(zip(chain.p,path)):
                far, most = p-q, .3+leash*i/chain.count
                if far.length>most:
                    chain.p[i] = q+far*(most/far.length)
            return chain.p

        legs, limbs = [], []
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
        # Each coat panel starts just in front of its thigh and slopes nearer the camera, to
        # pass in front of its own calf. x at the belt and at the hem. A low hand stays in front.
        def slope(top, calf):
            return top, top+(calf-top)/.65
        top = depth[near]-.9
        calf = min(top, cuffs[near].x-travel.x-3.4)
        leg = cuffs[near]-hip
        for side in ('Right','Left'):
            hand = self.position(side+'Hand')+travel
            low = min(1,(hip.z-hand.z)/COAT)
            if low>.2 and self.plane('Hips')[0].z>.3 and abs(hand.y-hip.y-leg.y*low)<10:
                calf = max(calf,min(top,top+(hand.x-travel.x+2.4-top)*.65/low))
        skirt = [None,None]
        skirt[near] = slope(top,calf)
        far = depth[1-near]-.9
        skirt[1-near] = slope(far,max(calf+1.8, cuffs[near].x-travel.x+2.8, min(far,cuffs[1-near].x-travel.x-3.4)))
        # That panel may slope away from the camera. Its leg stays behind all of it.
        depth[1-near] = max(depth[1-near],max(skirt[1-near])+1.1)
        for j,side in enumerate(('Right','Left')):
            a = hip + across*(j*2-1)*3.6 - Z*.5
            b = cuffs[j]
            knee = self.position(side+'Leg')+travel
            foot = self.position(side+'Foot')+travel
            limbs.append((a,knee,foot))
            legs.extend([(a,knee,6.0),(knee,b,5.5),(b,foot,3.2)])
            if draw:
                self.trousers(side, a-travel, knee-travel, b-travel, depth[j])
                end = b+(b-foot).normalized()*3
                self.gather(side, b-travel, foot-travel, knee-travel, min(b.x,end.x)-travel.x-2.5,
                            math.hypot(b.y-hip.y,b.z-hip.z)<15)
                self.arm(side)
        if draw:
            self.waist(hip-travel)
            self.torso()
            self.neck()
            self.saya(hip-travel)
            self.sash(hip-travel)
        self.coat(hip,travel,limbs,skirt,near,frame,wind,speed,spin,solve,draw)
        self.scarf(neck,travel,legs,frame,wind,speed,spin,solve,draw)
        self.crown(skull,travel,solve,frame,wind,speed,draw)
        if draw:
            jaw = skull-travel+Z*2.6+self.head@V((0,.3,-2.8))
            self.collar(neck-travel,jaw)

    # ---- head and hair ----------------------------------------------------
    def crown(self, skull, travel, solve, frame, wind, speed, draw):
        """The head profile, held facing the camera. Each lock tip lags on its own chain."""
        drifts = []
        for j,(root,tip,_) in enumerate(head.LOCKS):
            root, tip = (V((0,*head_point(p))) for p in (root,tip))
            arm = tip-root
            guide = [skull+self.head@(root+arm*(i/4)) for i in range(5)]
            flex = min(1,arm.length/9)
            gust = .34*wind+.3*math.sin(frame*.29+j*.7)
            path = solve('Lock '+str(j),guide,V((0,.3+speed*.42,gust*.8+speed*.5))*flex,.36,.62)
            drift = self.head.inverted()@(path[-1]-guide[-1])
            drift.x = 0
            # At rest he keeps the drawn shape. The short brow locks would fold into the mass.
            limit = arm.length*(.05 if j<3 else .08+.11*min(1,speed))
            if drift.length>limit:
                drift *= limit/drift.length
            drifts.append((drift.y,drift.z))
        if not draw:
            return
        def world(p, depth):
            return skull-travel+Z*2.6+self.head@V((depth,p[0],p[1]))
        def flat(name, points, depth, paint):
            self.surface(name,'Head',[world(p,depth) for p in points],[tuple(range(len(points)))],[paint])
        # The neck runs from under the jaw into the scarf.
        flat('Nape',[(-2.4,.4),(1.5,1.2),(2.6,.6),(2.6,-5.2),(-2.2,-5.2)],-6.0,'hair')
        for name,points,depth,paint in HEAD_LAYERS:
            # Every layer bends by the same field, so nothing slides or tears.
            bent = [(y+sum(w*d[0] for w,d in zip(ws,drifts)), z+sum(w*d[1] for w,d in zip(ws,drifts)))
                    for (y,z),ws in points]
            if not name.startswith('Hair ink'):
                flat(name,bent,depth,paint)
                continue
            # The design carries its own ink edge. This rim brings it to the width of the other
            # contours. Quads, since a filled outline this jagged would close its valleys.
            n, rim = len(bent), grow(bent,-.12)+grow(bent,.2)
            self.surface(name,'Head',[world(p,depth) for p in rim],
                         [(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],[paint]*n)
        self.eye = world(head_point(head.EYE_AT),-7.3)*.001
