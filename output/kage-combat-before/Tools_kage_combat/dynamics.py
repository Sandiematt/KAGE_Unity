"""Secondary motion in FBX millimetres. X is depth, -Y is forward, Z is up."""
import math
import bpy
import bmesh
from mathutils import Vector as V, Matrix

X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
prefix = 'mixamorig:'


def trim_hem(body):
    # On this Tripo bind mesh the joined skirt bridges both legs between
    # the calf wraps and belt. Retain the gloves at the sides and the boots.
    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    remove = []
    for v in mesh.verts:
        x, y, _ = (body.matrix_world @ v.co) * 1000
        # Replace the fused Tripo fringe and face above the scarf with a sculpted hood.
        if -y>69 or (19.6 < -y < 44 and abs(x) < 17):
            remove.append(v)
    bmesh.ops.delete(mesh, geom=remove, context='VERTS')
    mesh.to_mesh(body.data)
    mesh.free()
    body.data.update()
    boots, cuffs = [], [[], []]
    for v in body.data.vertices:
        x, y, _ = (body.matrix_world @ v.co) * 1000
        if -y < 6:
            boots.append(v.index)
        if 16 < -y < 19.6:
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


class Costume:
    def __init__(self, rig, body, emission):
        self.rig = rig
        self.body = body
        self.boots, self.cuffs = trim_hem(body)
        self.parts = {}
        self.materials = [emission(name,color) for name,color in (
            ('Ink seam',(.001,.001,.002)), ('Obsidian',(.009,.008,.014)),
            ('Charcoal',(.029,.026,.037)), ('Ridge',(.065,.058,.071)),
            ('Wine',(.18,.002,.013)), ('Crimson',(.57,.006,.029)),
            ('Scarlet',(.9,.022,.04)), ('Moon white',(1,1,1)),
            ('Pitch',(.004,.0028,.0045)), ('Coal',(.016,.011,.014)),
            ('Carmine rim',(.91,.016,.033)), ('Temple',(.024,.017,.02)),
            ('Lacquer sheen',(.12,.13,.18)), ('Saya brass',(.94,.48,.11)))]
        # The bind pose lies on its back. Upright axes are for parts fixed to the pelvis.
        self.upright = Matrix.Rotation(-math.pi/2,3,'X').to_quaternion()
        self.sheathed = False
        self.reset()

    def reset(self):
        self.chains = {}
        self.last = None
        self.velocity = V()
        self.turn = 0

    def bone(self, name):
        return self.rig.pose.bones[prefix+name]

    def position(self, name):
        return self.rig.matrix_world @ self.bone(name).head * 1000

    def orient_head(self, key):
        # Keep the eyes on the opponent during torso twists. Preserve the roll.
        p = self.bone('Head')
        up = (self.position('HeadTop_End')-self.position('Head')).normalized()
        pitch = math.atan2(-up.y,up.z)
        if key!='Roll':
            pitch = max(-.32,min(.28,pitch*.4-.074))
        forward = (self.rig.matrix_world @ p.matrix).to_quaternion() @ -Y
        yaw = min(.015,max(-.39,forward.x*.42-.10))
        self.key = key
        self.head = Matrix.Rotation(pitch,3,'X') @ Matrix.Rotation(yaw,3,'Z')
        # Keep Mixamo's actual bone transform intact. surface() converts the
        # corrected look direction into the inherited Head socket coordinates.

    def measure(self):
        ob = self.body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        verts = ob.data.vertices
        mat = ob.matrix_world
        # The second vertex bank is the Solidify contour, with the same ordering.
        n = len(self.body.data.vertices)
        assert len(verts)==2*n
        low = min((mat @ verts[i+offset].co).z for offset in (0,n) for i in self.boots)
        cuffs = [sum((mat @ verts[i].co for i in ids),V())*(1000/len(ids)) for ids in self.cuffs]
        return low, cuffs

    def surface(self, name, parent, vertices, faces, colors):
        if name not in self.parts:
            data = bpy.data.meshes.new(name)
            data.from_pydata(vertices,[],faces)
            ob = bpy.data.objects.new(name,data)
            bpy.context.scene.collection.objects.link(ob)
            ob.parent = self.rig
            ob.parent_type = 'BONE'
            ob.parent_bone = prefix+parent
            ob.location.y = -self.bone(parent).bone.length
            ob.scale = (.1,.1,.1)
            for m in self.materials:
                data.materials.append(m)
            for face,idx in zip(data.polygons,colors):
                face.material_index = idx
            self.parts[name] = data
        data = self.parts[name]
        mat = (self.rig.matrix_world @ self.bone(parent).matrix)
        inv = mat.to_quaternion().inverted()
        base = mat.translation*1000
        for v,p in zip(data.vertices,vertices):
            # No garment may sink through the deck.
            v.co = inv @ (V((p.x,p.y,max(.22,p.z)))-base)
        data.update()

    def fold(self, name, parent, path, widths, palette, depth=.35, twist=.0):
        # Faceted convex cross sections with a rolled edge and a contrasting lining.
        verts, faces, colors = [], [], []
        profile = [(-1,0),(-.84,.48),(-.52,.77),(.24,1),(.82,.38),(1,0),(.14,-1)]
        n = len(profile)
        # Fair the interior textile tangents after the constraint solve.
        path = [path[0]]+[(a+2*b+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        for i,(p,w) in enumerate(zip(path,widths)):
            t = i/(len(path)-1)
            tangent=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
            side = X.cross(tangent).normalized()
            ridge = side.cross(tangent).normalized()
            side = side.lerp(ridge,twist*t).normalized()
            for a,b in profile:
                q = p + side*a*w + ridge*b*w*depth
                q.z = max(.22,q.z)
                verts.append(q)
            if not i: continue
            for j in range(n):
                k=(i-1)*n
                a,b=k+j,k+(j+1)%n
                faces.append((a,b,b+n,a+n))
                colors.append(palette[j])
        self.surface(name,parent,verts,faces,colors)

    def trousers(self, name, a, b, radius):
        # Separated gathered trouser legs bridge the real boot cuffs to the belt.
        axis = (b-a).normalized()
        side = X.cross(axis).normalized()
        front = side.cross(axis)
        verts,faces,colors=[],[],[]
        profile = [(-.18,.12),(-.05,.85),(.19,1),(.73,.91),(.94,.77),(1.1,.61),(1.14,.08)]
        for i,(t,r) in enumerate(profile):
            for j in range(14):
                angle = math.tau*j/14
                q = a.lerp(b,t) + (side*math.sin(angle)+front*math.cos(angle))*radius*r
                q.z = max(.2,q.z)
                verts.append(q)
                if i:
                    k=(i-1)*14
                    v,u=k+j,k+(j+1)%14
                    faces.append((v,u,u+14,v+14))
                    colors.append([2,2,1,0,0,0,1,1,1,1,0,0,1,2][j] if i<6 else 0)
        self.surface(name,'Hips',verts,faces,colors)

    def pelvis(self):
        """Pelvis rotation from an upright frame: -Y forward, Z up, +X the left hip."""
        p = self.bone('Hips')
        world = self.rig.matrix_world.to_quaternion()
        rest = world @ p.bone.matrix_local.to_quaternion()
        posed = world @ p.matrix.to_quaternion()
        return posed @ rest.inverted() @ self.upright.inverted()

    def tail(self, name, path, widths):
        """Flat cloth cut on the bias to one hard corner, with a hairline lining.

        Ink and lining widths are absolute, so the red never swells with the cloth.
        """
        path = [path[0]]+[(a+2*b+c)*.25 for a,b,c in zip(path,path[1:],path[2:])]+[path[-1]]
        verts, faces, colors = [], [], []
        last = len(path)-1
        for i,(p,w) in enumerate(zip(path,widths)):
            tangent = (path[min(i+1,last)]-path[max(0,i-1)]).normalized()
            side = X.cross(tangent).normalized()
            if i==last:
                p = p + side*widths[i-1]*.8
            ink, lining = min(.42,w*.25), min(.62,w*.3)
            for a,b in [(-w,0),(ink-w,.1),(ink+lining-w,.2),(-.18*w,.75),(.34*w,.2),(w-ink,.35),(w,0)]:
                q = p + side*a - X*b
                q.z = max(.22,q.z)
                verts.append(q)
            if not i: continue
            for j in range(6):
                k = (i-1)*7+j
                faces.append((k,k+1,k+8,k+7))
                colors.append([0,5,2,1,2,0][j])
        self.surface(name,'Hips',verts,faces,colors)

    def hem(self, hip, chest):
        """Clean haori hem below the belt, open at the front, over a dark core."""
        turn = self.pelvis()
        verts, faces, colors = [], [], []
        ring = 22
        rows = [(5,7.1,6),(2.4,8.2,7),(-1.6,8.9,7.6),(-4.9,9.3,8.1),(-5.4,9.35,8.15)]
        for i,(z,rx,ry) in enumerate(rows):
            for k in range(ring+1):
                a = math.radians(38+284*k/ring)
                # Longest at the back, rising to the open front corners.
                drop = z*(1+.28*(1-math.cos(a))*.5) if z<0 else z
                verts.append(hip+turn@V((rx*math.sin(a),2.7-ry*math.cos(a),drop)))
                if not i or not k: continue
                b = i*(ring+1)+k
                faces.append((b-ring-2,b-ring-1,b,b-1))
                colors.append(0 if i==4 or k in (1,ring) else 1 if k%4==1 else 2)
        self.surface('Haori hem','Hips',verts,faces,colors)
        verts, faces = [], []
        a, b = hip+turn@V((0,2.7,-3)), chest+turn@V((0,2,1))
        for i,r in enumerate((1,.96,.74,.4)):
            for k in range(12):
                angle = math.tau*k/12
                verts.append(a.lerp(b,i*.27)+turn@V((6.5*r*math.sin(angle),5.2*r*math.cos(angle),0)))
                if i:
                    c, d = (i-1)*12+k, (i-1)*12+(k+1)%12
                    faces.append((c,d,d+12,c+12))
        self.surface('Haori core','Hips',verts,faces,[1]*len(faces))

    def saya(self, hip):
        """Sheathed katana through the left of the belt, rigid with the pelvis."""
        turn = self.pelvis()
        axis = V((.10,.915,-.39)).normalized()
        up = V((0,.39,.915))
        up = (up-axis*up.dot(axis)).normalized()
        out = axis.cross(up)
        mouth = V((8.9,-1.2,2.2))
        # Distance along the scabbard, half height, half depth, material of the run.
        runs = [(-11.6,.95,.75,13),(-10.9,.95,.75,4),(-9.3,.8,.6,0),(-8.7,.88,.65,4),(-7.1,.8,.6,0),
                (-6.5,.88,.65,4),(-4.9,.8,.6,0),(-4.3,.88,.65,4),(-2.7,.8,.6,0),(-2.1,.88,.65,4),
                (-.75,.95,.7,13),(-.7,2.15,1.5,13),(-.2,2.15,1.5,13),(-.15,1.18,.86,13),(.75,1.18,.86,1),
                (5.2,1.16,.84,5),(6.7,1.16,.84,1),(14,1.12,.8,1),(22,1.06,.76,1),(29.2,1,.7,13),
                (30.9,.92,.64,13),(31.1,.01,.01,13)]
        ring = 10
        verts, faces, colors = [], [], []
        for i,(d,r,depth,_) in enumerate(runs):
            center = mouth+axis*d+up*(.0032*max(0,d)**2)
            for k in range(ring):
                angle = math.tau*(k+.5)/ring
                verts.append(hip+turn@(center+up*(math.sin(angle)*r)+out*(math.cos(angle)*depth)))
            if not i: continue
            tone = runs[i-1][3]
            for k in range(ring):
                a, b = (i-1)*ring+k, (i-1)*ring+(k+1)%ring
                faces.append((a,b,b+ring,a+ring))
                # One specular line along each shoulder of the lacquer.
                colors.append(12 if tone==1 and k in (0,3) else tone)
        # Keep a tumbling scabbard above the deck without bending it.
        lift = max(0,.3-min(v.z for v in verts))
        self.surface('Saya','Hips',[v+Z*lift for v in verts],faces,colors)

    def step(self, frame, travel, cuffs, draw):
        # Use source-space motion, including horizontal displacement removed at render.
        hip = self.position('Hips') + travel
        head = self.position('Head') + travel
        # Open the chin away from the raised near shoulder in the two tucked
        # moves. Ease through the accent across source frames, before lag.
        for clip, peak, lift in [('Shield',25,3.65),('Chapa',55,2.3),('Chapa',58,5.55),('Chapa',63,4.85)]:
            if self.key == clip:
                head += Z*lift*math.exp(-((frame-peak)/3.5)**2)
        neck = self.position('Neck') + travel
        across = (self.position('LeftUpLeg')-self.position('RightUpLeg')).normalized()
        if self.last is not None:
            oldHip,oldAcross = self.last
            self.velocity = self.velocity.lerp(hip-oldHip,.43)
            self.turn = self.turn*.58 + across.cross(oldAcross).length*.42
        self.last = hip,across
        speed = min(1.5, self.velocity.length*.19)
        spin = min(1, self.turn*2.9)
        wind = math.sin(frame*.21)+.4*math.sin(frame*.49)
        origin = lambda path: [p-travel for p in path]

        def solve(name, path, force, stiffness, drag, bodies=(), floor=None):
            if name not in self.chains:
                arc = sum((a-b).length for a,b in zip(path,path[1:]))
                self.chains[name] = Chain(len(path)-1,arc,stiffness,drag)
            return self.chains[name].step(path,force,bodies,floor)

        legs=[]
        for j,side in enumerate(('Right','Left')):
            a = hip + across*(j*2-1)*4 - Z*2
            b = cuffs[j]+travel
            foot = self.position(side+'Foot')+travel
            legs.extend([(a,b,6.35),(b,foot,4.25)])
            if draw:
                self.trousers(side+' hakama', a-travel,b-travel,5.42)
        if draw:
            self.trousers('Waist',hip-travel+Z*2,hip-travel-Z*6.6,6.75)

        if draw:
            self.hem(hip-travel,self.position('Spine2'))
        if draw and self.sheathed:
            self.saya(hip-travel)

        # Two staggered haori tails sewn under the belt. Gravity hangs them at
        # rest, and hip speed or spin streams them backward.
        turn = self.pelvis()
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
            path=solve(label,guide,V((0,.05+.42*stream,-.62+.3*stream+.16*wind)),.2,.74,thighs,1.2)
            if draw:
                self.tail(label,origin(path),[1.9,2.5,3,3.4,3.7,3.9,4,3.5,.02])

        for j in range(2):
            label = 'Scarf tail '+str(j)
            root = neck+V((j*4-2,2.4,1.1))
            guide = [root]
            for k in range(1,10):
                t=k/9
                wave = math.sin(frame*.32-5*t+j*.9)
                dz = -.48+.36*j+.33*wave+.28*speed+.18*spin
                guide.append(guide[-1]+V((.06*j,1,dz)).normalized()*(3.65+j*.68))
            path=solve(label,guide,V((0,.55+.16*wind,.17*wind-.09)),.14,.79,legs,3.4)
            if draw:
                self.fold(label,'Neck',origin(path),[2.6,2.35,2.5,2,1.55,2.15,2.35,2.2,1.43,.06],
                          [0,4,5,6 if j else 5,0,0,4],.29,.1)

        self.crown(head,travel,solve,frame,wind,speed,draw)

    def crown(self,head,travel,solve,frame,wind,speed,draw):
        # Broad, overlapping tufts. The thin vermilion band follows the exposed
        # upper bevel. Only the crown catches it, leaving the nape nearly black.
        def world(p):
            return head-travel+self.head@V(p)

        if draw:
            # Sculpt the mask from cross sections from the nape to the brow.
            skull=[
                (-3.5,2.6,-2.1,2.5),(-1.5,3.7,-3.9,4.4),(-.5,4.4,-5.25,5.2),(1.35,5.4,-7.25,6.4),
                (1.95,5.6,-7.1,6.7),(3.1,6,-6.3,7.2),(4.5,6.3,-6.75,7.5),(6.6,6.6,-7.15,7.6),
                (8.8,6.2,-6.5,7.3),(10.8,5.2,-5.2,6.5),(12.4,3.7,-3.4,5.2),(13.4,1.9,-1.4,3.4),(13.7,.01,.9,.92)]
            def cheek(y,z):
                # Half-breadth of the mask at a point of the profile.
                for (z0,*a),(z1,*b) in zip(skull,skull[1:]):
                    if z<=z1:
                        r,front,back=[u+(w-u)*(z-z0)/(z1-z0) for u,w in zip(a,b)]
                        d=(y-(front+back)*.5)/((back-front)*.5)
                        return r*math.sqrt(max(0,1-d*d))
            verts,faces,tones=[],[],[]
            for i,(z,r,front,back) in enumerate(skull):
                for k in range(24):
                    a=math.tau*k/24
                    x=r*math.sin(a)
                    y=(front+back)*.5-(back-front)*.5*math.cos(a)
                    verts.append(world((x,y,z)))
                    if i:
                        v=(i-1)*24+k
                        u=(i-1)*24+(k+1)%24
                        faces.append((v,u,u+24,v+24))
                        tones.append(0 if i<3 else 8)
            self.surface('Ink mask','Head',verts,faces,tones)

            for sign in (-1,1):
                # A warm oval socket, its black hollow and one steep, bright almond
                # slit that drops toward the nose.
                verts,faces,tones=[],[],[]
                slope=math.radians(45)
                for i,(along,across,depth) in enumerate([(2.75,1.9,.08),(1.95,1.05,.16),(1.92,1.02,.2),(1.72,.64,.32)]):
                    for k in range(16):
                        a=math.tau*k/16
                        u=along*math.cos(a)
                        w=math.sin(a)
                        # Pointed corners, fuller toward the nose.
                        w=across*(w if i<3 else math.copysign(abs(w)**1.5,w)*(1.06+.2*math.cos(a)))
                        y=-3.7-u*math.cos(slope)-w*math.sin(slope)
                        z=4.1-u*math.sin(slope)+w*math.cos(slope)
                        x=cheek(y,z)+depth*(1 if sign<0 else .3)
                        verts.append(world((sign*x,y,z)))
                        if i:
                            v=(i-1)*16+k
                            u=(i-1)*16+(k+1)%16
                            faces.append((v,u,u+16,v+16))
                            tones.append(11 if i==1 else 8)
                faces.append(tuple(range(48,64)))
                tones.append(7)
                self.surface('Eye '+str(sign),'Head',verts,faces,tones)
            self.eye = world((-5.2,-3.7,4.1))*.001

        # Slicked back from the brow: root, tip, half-width, hook, lit edge, sheen.
        # The first group is the silhouette from nape to fringe, the second
        # sweeps over the near temple.
        locks=[
            ((0,2.6,2.6), (0,11.6,1.7),2.5,-.3,True,False),
            ((0,2,4.8), (0,14.6,5.1),2.9,-.35,True,False),
            ((0,.6,7), (0,17.6,10.4),3.5,.5,True,False),
            ((0,.2,9), (0,15.6,15.4),3.5,.8,True,False),
            ((0,-.4,9.6), (0,10.2,17.7),3.1,.7,True,False),
            ((0,-2,9.7), (0,5.4,20),3.2,1,True,False),
            ((0,-4.5,9.4), (0,-1.1,18.5),2.5,.9,True,False),
            ((0,-5.7,8.9), (0,-4.9,16.8),1.8,.7,True,False),
            ((0,-6,8.2), (0,-8.1,14.3),1.5,.5,True,False),
            ((0,-5.9,7.7), (0,-10.5,11.7),1.4,.6,True,False),
            ((-.6,-5.6,8.2), (-.6,-10.2,6.4),1.35,.55,True,False),
            ((-1.8,-5.7,7.7), (-1.6,-8.9,4.2),1.05,.4,True,False),
            ((-3.2,-3.6,10.6), (-1.6,5.6,16.6),2.3,.8,False,True),
            ((-4.4,-3.6,9.3), (-2.2,11.4,13.6),2.9,.9,False,True),
            ((-4.9,-3.4,8.2), (-2.6,12.6,9.4),2.6,.5,False,True),
            ((-5.1,-1.4,5.6), (-2.6,11,5.9),2.5,-.3,False,False),
            ((-5.6,-3.1,7.2), (-5,6,7.4),1.15,.35,False,True),
            ((-3.6,-4.8,8.9), (-3,-7.7,6.6),1.2,.4,False,False)]
        for j,(start,extent,w,hook,lit,shine) in enumerate(locks):
            root,axis=V(start),V(extent)-V(start)
            label='Wind lock '+str(j)
            guide=[]
            cross=X.cross(axis).normalized()
            for i in range(6):
                t=i/5
                curl=hook*math.sin(t*math.pi)
                guide.append(head+self.head@(root+axis*t-cross*curl))
            flex=min(1,axis.length/12)
            gust=.34*wind+.28*math.sin(frame*.29+j*.55)
            path=solve(label,guide,V((0,.32+speed*.38,gust+speed*.52))*flex,.39,.61)
            if not draw:
                continue
            # Limit bending at the hairline. Tips retain the delayed recoil.
            centers=[]
            for i,p in enumerate(path):
                offset=p-guide[i]
                limit=axis.length*(i/5)**1.55*.33
                if offset.length>limit:
                    offset=offset.normalized()*limit
                centers.append(guide[i]-travel+offset*flex)
            verts,faces,tones=[],[],[]
            # Lozenge sections sweep the convex crown. The rim light has an
            # absolute width that swells toward the tip, where it takes the lock.
            tone=[8,9 if shine else 8,9 if shine else 8,8,10 if lit else 8,8,8]
            for i,c in enumerate(centers):
                t=i/5
                width=w*[.72,1,.93,.68,.38,.012][i]
                rim=[.15,.3,.75,.62,.95,1][i]
                edge=1-min(.62,rim/width) if lit else .9
                profile=[(-1,0),(-.56,.84),(.1,1),(min(.6,edge-.04),.8),(edge,.6),(1,0),(0,-1)]
                tangent=(centers[min(5,i+1)]-centers[max(0,i-1)]).normalized()
                side=X.cross(tangent).normalized()
                depth=side.cross(tangent).normalized()
                for k,(a,b) in enumerate(profile):
                    pt=c+side*(a*width)+depth*(b*width*.76)
                    pt.z=max(.3,pt.z)
                    verts.append(pt)
                    if i:
                        v=(i-1)*7+k
                        u=(i-1)*7+(k+1)%7
                        faces.append((v,u,u+7,v+7))
                        tones.append(10 if lit and i==5 and k in (2,3,4) else tone[k])
            self.surface(label,'Head',verts,faces,tones)
