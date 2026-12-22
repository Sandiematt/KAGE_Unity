"""What every fighter's costume shares: chains, outlines, lofts and bone frames.

Units are FBX millimetres. X is depth, -Y is forward, Z is up. A character's own costume
subclasses Costume: dynamics.py is Kage, wardrobe.py is anyone in armour.
"""
import math
import bpy
import bmesh
from mathutils import Vector as V, Matrix

X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
prefix = 'mixamorig:'


def srgb(c):
    return tuple((u/255/12.92 if u<11 else ((u/255+.055)/1.055)**2.4) for u in c)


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
    """Paint is {name: sRGB}. ink is the share of its nominal width every contour is drawn at."""
    def __init__(self, rig, body, emission, paint, ink):
        self.rig = rig
        self.body = body
        self.ink = ink
        self.parts = {}
        self.paint = {name:i for i,name in enumerate(paint)}
        self.materials = [emission('Cloth '+name,srgb(c)) for name,c in paint.items()]
        # The last slot is the inverted-hull line. Solidify clamps every face onto it.
        line = emission('Cloth line',srgb(paint['seam']))
        line.use_backface_culling = True
        self.materials.append(line)
        # The bind pose lies on its back. Upright axes are for parts fixed to a bone.
        self.upright = Matrix.Rotation(-math.pi/2,3,'X').to_quaternion()
        self.sheathed = False
        self.dye = {}            # paint name to paint name, for parts shared between characters
        self.weapon_yaw = 0.
        self.reset()

    def reset(self):
        self.chains = {}
        self.last = None
        self.velocity = V()
        self.turn = 0
        self.tween = None
        self.drift = []          # sway of a gown (gown.py)
        self.aim = 0             # weapon angle of this drawing, degrees
        self.clip = {}           # move table entry of this drawing
        self.weapon_shift = 0    # mm the weapon moves away from the camera

    def snapshot(self):
        """The simulated state after a step, each chain relative to its root."""
        return dict(velocity=self.velocity.copy(), turn=self.turn, drift=self.drift,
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

    def mesh(self, name, parent, vertices, faces, colors, line):
        """One topology per part. Mesh units are mm so scale never distorts the inverted hull."""
        line *= self.ink
        if name not in self.parts:
            data = bpy.data.meshes.new(name)
            data.from_pydata(vertices,[],faces)
            for m in self.materials:
                data.materials.append(m)
            for face,color in zip(data.polygons,colors):
                face.material_index = self.paint[self.dye.get(color,color)]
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
        return self.parts[name]

    def mount(self, name, bone, solid, line=.6, socket=None):
        """Install a closed model once, in upright bind coordinates relative to the joint.
        A weapon has its own animated socket in bone units, local +X along the haft.
        """
        ob = self.mesh(name,bone,solid.vertices,solid.faces,solid.colors,line)
        if socket:
            ob.parent = socket
            ob.parent_type = 'OBJECT'
            ob.location = (0,0,0)
        else:
            rest = self.rig.matrix_world.to_quaternion() @ self.bone(bone).bone.matrix_local.to_quaternion()
            ob.rotation_mode = 'QUATERNION'
            ob.rotation_quaternion = rest.inverted() @ self.upright.inverted()
        return ob

    def articulated(self, name, parent, solid, line=.6):
        """Joint-spanning volumes are skinned to the new pose. Never flatten them at the floor."""
        return self.surface(name,parent,solid.vertices,solid.faces,solid.colors,line,clamp=False)

    def surface(self, name, parent, vertices, faces, colors, line=0, clamp=True):
        """Update a deforming mesh in its parent bone's local space."""
        ob = self.mesh(name,parent,vertices,faces,colors,line)
        mat = self.rig.matrix_world @ self.bone(parent).matrix
        inv = mat.to_quaternion().inverted()
        base = mat.translation*1000
        floor = .22+line*self.ink
        for v,p in zip(ob.data.vertices,vertices):
            if clamp and p.z < floor:
                p = V((p.x,p.y,floor))
            v.co = inv @ (p-base)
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

    def flat(self, name, parent, points, x, paint):
        """One filled outline in the picture plane, at depth x.

        Layers need .1 mm between them, or the depth buffer speckles.
        """
        return self.surface(name,parent,[V((x,y,z)) for y,z in points],[tuple(range(len(points)))],[paint])

    def cut_cloth(self, name, points, x, paint, line=.6):
        """A filled shape with ink behind it. Shapes at one depth merge into one outline."""
        self.flat(name+' ink','Hips',grow(points,line*self.ink),x+.3,'seam')
        self.flat(name,'Hips',points,x,paint)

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

    def plane(self, name):
        """A bone's up and forward, flattened into the picture plane."""
        up = self.frame(name)@Z
        up.x = 0
        if up.length<.5:
            up = up.lerp(Z,1-up.length/.5)
        up.normalize()
        return up, V((0,-up.z,up.y))

    def strip(self, name, left, right, paint):
        """Quads between two polylines of the same length. Folding over itself is harmless."""
        n = len(left)
        verts = list(left)+list(right)
        self.surface(name,'Hips',verts,[(i,i+1,n+i+1,n+i) for i in range(n-1)],[paint]*(n-1))

    def solve(self, name, path, force, stiffness, drag, bodies=(), floor=None, leash=None):
        """Advance one chain toward its guide, or read it between two snapshots."""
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

    def advance(self, hip, across):
        """Track how fast the body moves and turns. Returns (speed, spin), each about 0 to 1."""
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
        return min(1.5, self.velocity.length*.19), min(1, self.turn*2.9)
