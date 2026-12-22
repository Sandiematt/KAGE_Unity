"""Body shading, ink contour and weapons. No motion data here."""
import importlib
import math
import bpy
from mathutils import Vector
from costume import grow, srgb

LINE = .0005    # ink contour of the skinned body, metres


def build(rig, body, who):
    """Dress the master rig as a character. Returns (sword, hilt, tip, costume)."""
    s = bpy.context.scene
    hand = 'mixamorig:RightHand'

    def emission(name, color):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        nodes = m.node_tree.nodes
        e = nodes.new('ShaderNodeEmission')
        e.inputs[0].default_value = (*color, 1)
        m.node_tree.links.new(e.outputs[0],nodes['Material Output'].inputs[0])
        return m

    ink = emission('Sumi', srgb((4,3,3)))
    ink.use_backface_culling = True
    module, name = who['dress']
    costume = getattr(importlib.import_module(module),name)(rig,body,emission,*([who] if 'paint' in who else []))
    if 'paint' in who:
        body.hide_render = True      # armour draws every limb itself
    else:
        paint_body(body, costume)
        body.data.materials.append(ink)
        outline = body.modifiers.new('Ink contour','SOLIDIFY')
        outline.use_flip_normals = True
        outline.use_rim = False
        outline.material_offset = 1
        outline.thickness = -LINE / body.matrix_world.to_scale().x

    def empty(name):
        obj = bpy.data.objects.new(name,None)
        s.collection.objects.link(obj)
        return obj

    sword = empty('Weapon')
    sword.parent = rig
    sword.parent_type = 'BONE'
    sword.parent_bone = hand
    sword.location = (0,.215-rig.data.bones[hand].length,.065)
    sword.rotation_mode = 'QUATERNION'
    hilt,tip = empty('Blade_Hilt'),empty('Blade_Tip')
    hilt.parent = tip.parent = sword
    if who['weapon']=='katana':
        hilt.location, tip.location = (.42,0,0), (3.76,0,.11)
        katana(sword, emission)
    else:
        hilt.location, tip.location = forge(sword, emission, who)
    return sword, hilt, tip, costume


def paint_body(body, costume):
    """Flat cel paint chosen by bind position, so the bake's red wraps and soles go.

    Black everywhere. Shins get crimson X lacing, boots a thin sole and a toe split.
    """
    data = body.data
    points = [body.matrix_world @ v.co * 1000 for v in data.vertices]
    # Leg centre per side and height slice, for the angle of the lacing.
    slices = {}
    for p in points:
        if -p.y < 19.6:
            slices.setdefault((p.x>0, int(-p.y)), []).append(p)
    centres = {k: ((min(p.x for p in l)+max(p.x for p in l))/2, (min(p.z for p in l)+max(p.z for p in l))/2)
               for k,l in slices.items()}
    bind = data.attributes.new('bind','FLOAT_VECTOR','POINT')
    wrap = data.attributes.new('wrap','FLOAT_VECTOR','POINT')
    toes = min(p.z for p in points if -p.y<4)
    for i,p in enumerate(points):
        h = -p.y
        # Bind frame: across, height, distance behind the toe tip.
        bind.data[i].vector = (p.x, h, p.z-toes)
        cx, cz = centres.get((p.x>0, int(h)), (p.x, p.z))
        wrap.data[i].vector = (p.x-cx, h, p.z-cz)

    m = data.materials[0]
    tree = m.node_tree
    nodes = tree.nodes
    def node(kind, *args, **props):
        n = nodes.new('ShaderNode' + kind)
        for k,v in props.items():
            setattr(n,k,v)
        for port, value in zip(n.inputs,args):
            if hasattr(value, 'node'):
                tree.links.new(value,port)
            else:
                port.default_value = value
        return n
    def math_(op, a, b=0.):
        return node('Math', a, b, operation=op).outputs[0]
    def attr(name):
        return node('Attribute', attribute_name=name)
    def mix(fac, a, b):
        return node('MixRGB', fac, a, b).outputs[0]
    def rgb(c):
        return (*srgb(c),1)
    def above(a, v):
        return math_('GREATER_THAN', a, v)
    def band(a, low, high):
        return math_('MULTIPLY', above(a,low), math_('LESS_THAN', a, high))

    sep = node('SeparateXYZ', attr('bind').outputs['Vector']).outputs
    w = node('SeparateXYZ', attr('wrap').outputs['Vector']).outputs
    height, back = sep[1], sep[2]
    color = rgb((27,24,25))
    # Lacing: two opposite helices, two turns of thread per wrap of the leg.
    turn = math_('DIVIDE', math_('ARCTAN2', w[0], w[2]), math.pi)
    rise = math_('DIVIDE', height, 2.7)
    strand = lambda u: math_('LESS_THAN', math_('ABSOLUTE', math_('SUBTRACT', math_('FRACT',u), .5)), .15)
    lace = math_('MAXIMUM', strand(math_('ADD',rise,turn)), strand(math_('SUBTRACT',rise,turn)))
    shin = band(height, 4.6, 16.5)
    color = mix(shin, color, rgb((17,14,15)))
    color = mix(math_('MULTIPLY',shin,lace), color, rgb((182,16,34)))
    # Tabi: plain black, a seam over a thin darker sole, one slit at the toe.
    boot = math_('LESS_THAN', height, 4.6)
    color = mix(boot, color, rgb((31,28,29)))
    color = mix(band(height,4.0,4.6), color, rgb((4,3,3)))
    color = mix(band(height,-1,1.05), color, rgb((15,12,11)))
    color = mix(band(height,1.05,1.45), color, rgb((4,3,3)))
    slit = math_('LESS_THAN', math_('ABSOLUTE', math_('SUBTRACT', back, math_('ADD', math_('MULTIPLY',height,.55), 1.2))), .24)
    color = mix(math_('MULTIPLY', slit, band(height,1.2,3.2)), color, rgb((4,3,3)))

    diffuse = node('BsdfDiffuse',(1,1,1,1))
    light = node('ShaderToRGB',diffuse.outputs[0])
    ramp = node('ValToRGB',light.outputs[0]).color_ramp
    ramp.interpolation = 'CONSTANT'
    ramp.elements[0].color = (.55,.55,.55,1)
    ramp.elements[1].position = .37
    shade = next(n for n in nodes if n.type=='VALTORGB').outputs[0]
    mul = node('MixRGB',1,color,shade, blend_type='MULTIPLY')
    tree.links.new(node('Emission',mul.outputs[0]).outputs[0], nodes['Material Output'].inputs[0])


def forge(sword, emission, who):
    """A weapon out of catalogue pieces: painting px along the grip and toward the spine.

    Rigid on one parent, like the katana. Returns the local hilt and tip.
    """
    s = bpy.context.scene
    unit = who['px']/10      # a bone unit is 10 mm
    ink = .6*.8*1.07/who['size']/10
    paints = {}
    depth = 0

    def polygon(points, paint):
        nonlocal depth
        depth += .004
        if paint not in paints:
            paints[paint] = emission('Weapon '+paint, srgb(who['paint'][paint]))
        mesh = bpy.data.meshes.new('Weapon '+paint)
        mesh.from_pydata([(x,-depth,z) for x,z in points],[],[tuple(range(len(points)))])
        mesh.materials.append(paints[paint])
        ob = bpy.data.objects.new(mesh.name,mesh)
        s.collection.objects.link(ob)
        ob.parent = sword

    local = lambda points: [(x*unit,y*unit) for x,y in points]
    for part in who['weapon']['parts']:
        shape = local(part['shape'])
        polygon(grow(shape,ink),'seam')
        polygon(shape,part['paint'])
        for paint, points in part['marks']:
            polygon(local(points),paint)
        for a,b,width,paint in part['rims']:
            inner = grow(shape,-width*unit)
            run = [i%len(shape) for i in range(a,b+1)]
            polygon([shape[i] for i in run]+[inner[i] for i in run[::-1]],paint)
    return tuple((x*unit,0,z*unit) for x,z in (who['weapon']['hilt'],who['weapon']['tip']))


def katana(sword, emission):
    """Sword profile in local XZ, nearer the camera with more depth. All rigid on one parent."""
    s = bpy.context.scene
    line = emission('Blade line', srgb((5,4,4)))
    silver = emission('Silver', srgb((226,229,232)))
    edge = emission('Honed edge', srgb((255,255,255)))
    spine = emission('Spine band', srgb((146,151,160)))
    gold = emission('Brass', srgb((206,146,58)))
    light = emission('Brass light', srgb((245,205,112)))
    grip = emission('Grip black', srgb((20,18,19)))
    wrap = emission('Grip braid', srgb((52,47,48)))

    def polygon(name, mat, points, depth):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([(x,-depth,z) for x,z in points],[],[tuple(range(len(points)))])
        ob = bpy.data.objects.new(name,mesh)
        s.collection.objects.link(ob)
        ob.parent = sword
        mesh.materials.append(mat)

    def blade(mat, low, high, start, end, depth):
        # Parallel edges up to an angled point: the edge sweeps up to meet the spine.
        xs = [start+(end-start)*i/24 for i in range(25)]
        def bend(x):
            return .11*((x-.42)/3.34)**2
        bottom, top = [], []
        for x in xs:
            t = (x-.42)/3.34
            taper = 1-.2*t
            point = max(0,(x-(end-.34))/.34)
            bottom.append((x, bend(x)+(low+(high-low)*point)*taper))
            top.append((x, bend(x)+high*taper*(1-.12*point)))
        polygon(mat.name, mat, bottom+top[::-1], depth)

    blade(line,-.126,.130,.40,3.804,0)
    blade(silver,-.09,.096,.40,3.74,.012)
    blade(spine,.022,.096,.40,3.70,.018)
    blade(edge,-.09,-.045,.40,3.55,.024)
    def box(name, mat, x0, x1, r, depth):
        polygon(name, mat, [(x0,-r),(x1,-r),(x1,r),(x0,r)], depth)
    def disc(name, mat, x, rx, rz, depth):
        polygon(name, mat, [(x+rx*math.cos(a),rz*math.sin(a)) for a in (math.tau*i/24 for i in range(24))], depth)
    box('Grip line',line,-.908,.36,.126,.02)
    box('Grip',grip,-.86,.34,.092,.026)
    for i in range(7):
        x = -.78+i*.16
        polygon('Braid',wrap,[(x,0),(x+.06,-.06),(x+.12,0),(x+.06,.06)],.032)
    box('Pommel line',line,-1.012,-.826,.142,.036)
    box('Pommel',gold,-.98,-.85,.11,.042)
    box('Collar line',line,.406,.652,.142,.036)
    box('Collar',gold,.43,.62,.112,.042)
    box('Collar light',light,.43,.62,.03,.043)
    # A round guard seen at a slant.
    disc('Guard line',line,.36,.126,.33,.046)
    disc('Guard',gold,.36,.09,.29,.052)
    disc('Guard light',light,.34,.04,.21,.058)
    disc('Guard hub',gold,.375,.028,.12,.064)
