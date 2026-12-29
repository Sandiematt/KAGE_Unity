"""blender -b --factory-startup -P passes.py -- <in.stl> <outdir> <name> <px> <keep_tris> rx,ry,rz[:tag] ...
Camera-space normals and depth of a mesh from the front (looks along +Y, Z up), one pair of 16-bit PNGs for each turn."""
import bpy, sys, math, os
from mathutils import Matrix, Vector
a = sys.argv[sys.argv.index('--')+1:]
src, out, name, px, keep, *turns = a; px, keep = int(px), int(keep)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
if src.endswith('.blend'): bpy.ops.wm.open_mainfile(filepath=src); ob = next(o for o in bpy.data.objects if o.type == 'MESH'); ob.select_set(True)
else: bpy.ops.wm.stl_import(filepath=src); ob = bpy.context.selected_objects[0]
bpy.context.view_layer.objects.active = ob
if len(ob.data.polygons) > keep:
    m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = keep/len(ob.data.polygons); bpy.ops.object.modifier_apply(modifier='d')
bpy.ops.object.shade_smooth()
vs = ob.data.vertices; c = sum((v.co for v in vs), Vector())/len(vs); ob.data.transform(Matrix.Translation(-c))
r = max(v.co.length for v in vs); ob.data.transform(Matrix.Scale(1/r, 4))
print('SIZE', name, len(ob.data.polygons), [round(x, 3) for x in ob.dimensions])
s = bpy.context.scene
for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
    try: s.render.engine = e; break
    except TypeError: pass
s.render.film_transparent = True; s.view_settings.view_transform = 'Raw'; s.display_settings.display_device = 'sRGB'
s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.image_settings.color_depth = '16'
s.eevee.taa_render_samples = 16
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam
cam.data.type = 'ORTHO'; cam.location = (0, -5, 0); cam.rotation_euler = (math.pi/2, 0, 0); cam.data.clip_end = 20
def mat(kind):
    m = bpy.data.materials.new(kind); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    o = t.nodes.new('ShaderNodeOutputMaterial'); e = t.nodes.new('ShaderNodeEmission'); t.links.new(e.outputs[0], o.inputs[0])
    if kind == 'n':
        g = t.nodes.new('ShaderNodeNewGeometry'); x = t.nodes.new('ShaderNodeVectorMath'); x.operation = 'MULTIPLY_ADD'
        x.inputs[1].default_value = x.inputs[2].default_value = (.5, .5, .5); t.links.new(g.outputs['Normal'], x.inputs[0]); t.links.new(x.outputs[0], e.inputs[0])
    elif kind == 'c':
        g = t.nodes.new('ShaderNodeVertexColor'); g.layer_name = 'Col'; t.links.new(g.outputs[0], e.inputs[0])
    else:
        g = t.nodes.new('ShaderNodeCameraData'); x = t.nodes.new('ShaderNodeMapRange')
        x.inputs[1].default_value, x.inputs[2].default_value, x.inputs[3].default_value, x.inputs[4].default_value = 4, 6, 1, 0
        t.links.new(g.outputs['View Z Depth'], x.inputs[0]); t.links.new(x.outputs[0], e.inputs[0])
    return m
mats = dict(n=mat('n'), z=mat('z'))
if 'Col' in ob.data.color_attributes: mats['c'] = mat('c')
base = ob.data.copy()
for t in turns:
    rot, _, tag = t.partition(':'); rx, ry, rz = (math.radians(float(v)) for v in rot.split(','))
    ob.data = base.copy(); ob.data.transform(Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ Matrix.Rotation(rz, 4, 'Z'))
    xs = [v.co.x for v in ob.data.vertices]; zs = [v.co.z for v in ob.data.vertices]
    w, h = max(xs)-min(xs), max(zs)-min(zs); cam.location.x = (max(xs)+min(xs))/2; cam.location.z = (max(zs)+min(zs))/2
    pad = 1.06; cam.data.ortho_scale = max(w, h)*pad
    s.render.resolution_x = px if w >= h else max(8, round(px*w/h)); s.render.resolution_y = px if h > w else max(8, round(px*h/w))
    for k, m in mats.items():
        ob.data.materials.clear(); ob.data.materials.append(m)
        s.render.filepath = os.path.join(out, f'{name}{tag}_{k}.png'); bpy.ops.render.render(write_still=True)
print('DONE')
