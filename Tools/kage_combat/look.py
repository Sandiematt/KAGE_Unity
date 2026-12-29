"""Body shading, ink contour and weapons. No motion data here."""
import importlib
import math
import parts
import bpy
from costume import srgb

LINE = .0005    # ink contour of the skinned body, metres


def build(rig, body, who):
    """Dress the master rig as a character. Returns (sword, hilt, tip, costume)."""
    s = bpy.context.scene

    def emission(name, color):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        nodes = m.node_tree.nodes
        e = nodes.new('ShaderNodeEmission')
        e.inputs[0].default_value = (*color, 1)
        m.node_tree.links.new(e.outputs[0],nodes['Material Output'].inputs[0])
        return m

    def cel(name, color):
        m = emission(name,color)
        # Sumi and eye whites are unlit, like the ink and eyes on Kage.
        if name not in ('Cloth white','Cloth seam','Cloth line'):
            tree = m.node_tree
            shade(tree,tree.nodes['Emission'],(*color,1))
        return m

    ink = emission('Sumi', srgb((4,3,3)))
    ink.use_backface_culling = True
    module, name = who['dress']
    costume = getattr(importlib.import_module(module),name)(rig,body,cel if 'paint' in who else emission,*([who] if 'paint' in who else []))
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

    def socket(side, spec, *names):
        """A weapon's own bone in one hand, +X along the haft, with its hilt and tip."""
        bone = 'mixamorig:'+side+'Hand'
        turn, hilt, tip = (empty(name) for name in names)
        turn.parent = rig
        turn.parent_type = 'BONE'
        turn.parent_bone = bone
        turn.location = (0,.215-rig.data.bones[bone].length,.065)
        turn.rotation_mode = 'QUATERNION'
        hilt.parent = tip.parent = turn
        hilt.location, tip.location = [(x/10,0,z/10) for x,z in (spec['hilt'],spec['tip'])]
        return Held(side,turn,hilt,tip,spec)

    spec = who['weapon']
    drawn = spec=='katana'      # Kage's own
    if drawn:
        spec = dict(model=None,hilt=(4.2,0),tip=(40.5,1.3))
    main = socket('Right',spec or dict(model=None,hilt=(0,0),tip=(4,0)),'Weapon','Blade_Hilt','Blade_Tip')
    if main.spec['model']=='katana':
        # Insert before Sumi, which must remain the last material slot.
        for label,color in {'Silver':(223,227,231),'Hone':(250,251,252),'Spine':(143,147,155),
                            'Brass':(206,146,58),'Brass light':(245,205,112),
                            'Grip':(24,21,22),'Ridge':(47,42,43)}.items():
            costume.paint[label] = len(costume.materials)-1
            costume.materials.insert(-1,cel(label,srgb(color)))
    costume.held = [main]
    if who.get('offhand'):
        costume.held.append(socket('Left',who['offhand'],'Off weapon','Off_Hilt','Off_Tip'))
    if drawn:
        main.solid = drawn_katana(main.socket,emission)
    elif hasattr(costume,'draw_weapon'):
        # One of Kage's katanas with a design of its own, drawn in the same flat layers.
        main.solid = costume.draw_weapon(main.socket,emission)
    for held in costume.held:
        if held.spec['model']:
            held.solid = parts.find(who,held.spec['model'])()
            costume.mount('Held weapon' if held is main else 'Held off weapon',held.side+'Hand',held.solid,socket=held.socket)
    return main.socket, main.hilt, main.tip, costume


class Held:
    """One weapon and where it is. Its spec is weapon or offhand of the character.

    spec['sling'] hangs it on a bone: bone (Spine2), at (mm from the bone, upright: +X his left, -Y ahead, +Z up),
    along (where +X of the model points, in the same axes) and flip (turns its edge to the other side).
    """
    def __init__(self, side, socket, hilt, tip, spec):
        self.side, self.socket, self.hilt, self.tip, self.spec = side, socket, hilt, tip, spec
        self.solid = None       # its model, or None for a bare fist
        self.at = 'hand'        # 'hand', 'back' or 'none' in this drawing
        self.aim = self.yaw = 0.
        self.rest = socket.location.copy()

    def show(self):
        for ob in self.socket.children:
            ob.hide_render = self.at=='none'


def drawn_katana(sword, emission):
    """Sword profile in local XZ, nearer the camera with more depth. All rigid on one parent.

    The fist is drawn over the grip (dynamics.py), and the guard over the fist. His approved sheets show this one, so
    new clips of his must too. A foe takes the solid katana of parts.py.
    """
    s = bpy.context.scene
    line = emission('Blade line', srgb((5,4,4)))
    silver = emission('Silver', srgb((223,227,231)))
    edge = emission('Honed edge', srgb((250,251,252)))
    spine = emission('Spine band', srgb((143,147,155)))
    gold = emission('Brass', srgb((206,146,58)))
    light = emission('Brass light', srgb((245,205,112)))
    shade = emission('Brass shade', srgb((166,114,44)))
    grip = emission('Grip black', srgb((24,21,22)))
    ridge = emission('Grip ridge', srgb((47,42,43)))

    def polygon(name, mat, points, depth):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([(x,-depth,z) for x,z in points],[],[tuple(range(len(points)))])
        ob = bpy.data.objects.new(name,mesh)
        s.collection.objects.link(ob)
        ob.parent = sword
        mesh.materials.append(mat)

    def bend(x):
        return .11*((x-.42)/3.34)**2

    def blade(mat, low, high, start, end, depth):
        # Parallel edges up to an angled point: the edge sweeps up to meet the spine.
        xs = [start+(end-start)*i/32 for i in range(33)]
        bottom, top = [], []
        for x in xs:
            t = (x-.42)/3.34
            taper = 1-.18*t
            point = max(0,(x-(end-.34))/.34)
            bottom.append((x, bend(x)+(low+(high-low)*point)*taper))
            top.append((x, bend(x)+high*taper*(1-.12*point)))
        polygon(mat.name, mat, bottom+top[::-1], depth)

    blade(line,-.128,.132,.40,4.094,0)
    blade(silver,-.092,.098,.40,4.03,.012)
    blade(spine,.008,.098,.40,3.99,.018)
    blade(edge,-.092,-.052,.40,3.82,.024)
    # The facet of the point.
    polygon('Point', silver, [(3.70,bend(3.70)-.075),(3.99,bend(3.99)+.035),(3.72,bend(3.72)+.078)], .03)

    def handle(name, mat, x0, x1, r, depth, lift=0):
        """A run of the grip. It carries the blade's curve back to the pommel."""
        xs = [x0+(x1-x0)*i/10 for i in range(11)]
        z = lambda x: .032*(min(0,x-.36))**2+lift
        polygon(name, mat, [(x,z(x)-r) for x in xs]+[(x,z(x)+r) for x in xs[::-1]], depth)
    handle('Grip line',line,-1.50,.36,.142,.02)
    handle('Grip',grip,-1.46,.34,.104,.026)
    handle('Grip light',ridge,-1.34,.2,.022,.032,.052)
    handle('Pommel line',line,-1.75,-1.42,.166,.036)
    handle('Pommel',gold,-1.71,-1.47,.128,.042)
    handle('Pommel light',light,-1.69,-1.49,.026,.048,.062)

    # An oval guard seen at a slant.
    lean = math.radians(9)
    def disc(name, mat, x, rx, rz, depth):
        ring = [(rx*math.cos(a),rz*math.sin(a)) for a in (math.tau*i/28 for i in range(28))]
        polygon(name, mat, [(x+u*math.cos(lean)-v*math.sin(lean), u*math.sin(lean)+v*math.cos(lean)) for u,v in ring], depth)
    disc('Guard line',line,.36,.185,.385,.20)
    disc('Guard rim',light,.36,.145,.345,.21)
    disc('Guard groove',shade,.37,.105,.28,.215)
    disc('Guard',gold,.375,.085,.255,.22)
    def box(name, mat, x0, x1, r, depth):
        polygon(name, mat, [(x0,-r),(x1,-r),(x1,r),(x0,r)], depth)
    box('Collar line',line,.40,.652,.142,.24)
    box('Collar',gold,.43,.618,.11,.245)
    box('Collar light',light,.43,.618,.03,.25)
    return sword.children


def paint_body(body, costume):
    """Flat cel paint chosen by bind position, so the bake's red wraps and soles go.

    Black everywhere, and the tabi boots get a charcoal sole and a toe split.
    """
    own = getattr(costume,'BOOTS',{})      # a costume may paint the pair in colours of its own: shoe, collar, sole, and a strap over the instep
    data = body.data
    points = [body.matrix_world @ v.co * 1000 for v in data.vertices]
    bind = data.attributes.new('bind','FLOAT_VECTOR','POINT')
    toes = min(p.z for p in points if -p.y<4)
    for i,p in enumerate(points):
        h = -p.y
        # Bind frame: across, height, distance behind the toe tip.
        bind.data[i].vector = (p.x, h, p.z-toes)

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
    height, back = sep[1], sep[2]
    color = rgb((27,24,25))
    # The shins are black under the crimson tape that dynamics.py crosses over them.
    color = mix(band(height, 6.6, 16.5), color, rgb((21,17,18)))
    # Tabi: matte black with a turned collar, a charcoal sole and one slit at the toe.
    boot = math_('LESS_THAN', height, 6.6)
    color = mix(boot, color, rgb(own.get('shoe',(28,25,26))))
    color = mix(band(height,*((4.9,7) if own else (5.4,6.2))), color, rgb(own.get('collar',(40,36,37))))
    color = mix(band(height,4.9,5.4), color, rgb((4,3,3)))
    color = mix(band(height,-1,1.35), color, rgb(own.get('sole',(35,31,32))))
    color = mix(band(height,1.35,1.85), color, rgb((4,3,3)))
    slit = math_('LESS_THAN', math_('ABSOLUTE', math_('SUBTRACT', back, math_('ADD', math_('MULTIPLY',height,.55), 1.2))), .26)
    color = mix(math_('MULTIPLY', slit, band(height,.0,3.6)), color, rgb((4,3,3)))
    if 'strap' in own:
        across = math_('ADD', back, math_('MULTIPLY',height,-1.1))
        color = mix(math_('MULTIPLY', band(across,2.6,5.2), band(height,1.85,4.9)), color, rgb(own['strap']))

    paint = node('Emission')
    shade(tree,paint,color)
    tree.links.new(paint.outputs[0], nodes['Material Output'].inputs[0])


def shade(tree, emission, color):
    """The same two constant bands for the master skin and every equipment material."""
    nodes, link = tree.nodes, tree.links.new
    diffuse = nodes.new('ShaderNodeBsdfDiffuse')
    diffuse.inputs[0].default_value = (1,1,1,1)
    light = nodes.new('ShaderNodeShaderToRGB')
    link(diffuse.outputs[0],light.inputs[0])
    ramp = nodes.new('ShaderNodeValToRGB')
    link(light.outputs[0],ramp.inputs[0])
    ramp.color_ramp.interpolation = 'CONSTANT'
    ramp.color_ramp.elements[0].color = (.55,.55,.55,1)
    ramp.color_ramp.elements[1].position = .37
    mul = nodes.new('ShaderNodeMixRGB')
    mul.blend_type = 'MULTIPLY'
    mul.inputs[0].default_value = 1
    if hasattr(color,'node'):
        link(color,mul.inputs[1])
    else:
        mul.inputs[1].default_value = color
    link(ramp.outputs[0],mul.inputs[2])
    link(mul.outputs[0],emission.inputs[0])
