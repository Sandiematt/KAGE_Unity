"""Body shading, ink contour and weapons. No motion data here."""
import importlib
import parts
import bpy
from costume import srgb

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

    sword = empty('Weapon')
    sword.parent = rig
    sword.parent_type = 'BONE'
    sword.parent_bone = hand
    sword.location = (0,.215-rig.data.bones[hand].length,.065)
    sword.rotation_mode = 'QUATERNION'
    hilt,tip = empty('Blade_Hilt'),empty('Blade_Tip')
    hilt.parent = tip.parent = sword
    spec = who['weapon']
    if spec=='katana':
        spec = dict(model='katana',hilt=(4.2,0),tip=(40.5,1.3))
    if spec['model']=='katana':
        # Insert before Sumi, which must remain the last material slot.
        for label,color in {'Silver':(223,227,231),'Hone':(250,251,252),'Spine':(143,147,155),
                            'Brass':(206,146,58),'Brass light':(245,205,112),
                            'Grip':(24,21,22),'Ridge':(47,42,43)}.items():
            costume.paint[label] = len(costume.materials)-1
            costume.materials.insert(-1,cel(label,srgb(color)))
    costume.weapon = getattr(parts,spec['model'])()
    costume.mount('Held weapon','RightHand',costume.weapon,socket=sword)
    hilt.location, tip.location = [(x/10,0,z/10) for x,z in (spec['hilt'],spec['tip'])]
    return sword, hilt, tip, costume


def paint_body(body, costume):
    """Flat cel paint chosen by bind position, so the bake's red wraps and soles go.

    Black everywhere, and the tabi boots get a charcoal sole and a toe split.
    """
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
    color = mix(boot, color, rgb((28,25,26)))
    color = mix(band(height,5.4,6.2), color, rgb((40,36,37)))
    color = mix(band(height,4.9,5.4), color, rgb((4,3,3)))
    color = mix(band(height,-1,1.35), color, rgb((35,31,32)))
    color = mix(band(height,1.35,1.85), color, rgb((4,3,3)))
    slit = math_('LESS_THAN', math_('ABSOLUTE', math_('SUBTRACT', back, math_('ADD', math_('MULTIPLY',height,.55), 1.2))), .26)
    color = mix(math_('MULTIPLY', slit, band(height,.0,3.6)), color, rgb((4,3,3)))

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
