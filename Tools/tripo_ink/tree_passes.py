"""blender -b --factory-startup -P tree_passes.py -- <in.glb|.stl> <absolute out folder> <name> <px high> <turn> [tilt] [roll] [flip]
A model from one side as 16-bit pictures for tree2d.py: _n camera-space normals, _z depth, _c its own colours, _l the light of a moon up to the left with its shadows, _o how open each place is."""
import bpy, sys, math, os
from mathutils import Matrix, Vector
src, out, name, px, turn, *rest = sys.argv[sys.argv.index('--')+1:]; px = int(px); turn = float(turn); tilt, roll, flip = ([float(v) for v in rest]+[0, 0, 0][len(rest):])[:3]
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
(bpy.ops.wm.stl_import if src.lower().endswith('.stl') else bpy.ops.import_scene.gltf)(filepath=src)
obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']; bpy.ops.object.select_all(action='DESELECT')
for o in obs: o.select_set(True); w = o.matrix_world.copy(); o.parent = None; o.data.transform(w); o.matrix_world = Matrix()
bpy.context.view_layer.objects.active = obs[0]
if len(obs) > 1: bpy.ops.object.join()
ob = bpy.context.view_layer.objects.active; bpy.ops.object.shade_smooth()
# turned so that the chosen side looks along +Y, as passes.py has it
R = Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Rotation(math.radians(-turn), 4, 'Z'); ob.data.transform(R)
if flip: ob.data.transform(Matrix.Scale(-1, 4, (1, 0, 0))); ob.data.flip_normals()
v = [p.co for p in ob.data.vertices]; lo = Vector(map(min, zip(*v))); hi = Vector(map(max, zip(*v))); k = 2/(hi.z-lo.z); ob.data.transform(Matrix.Scale(k, 4) @ Matrix.Translation(-(lo+hi)/2)); w, d, h = (hi-lo)*k
print('SIZE', round(w, 3), round(h, 3), round(d, 3), len(ob.data.polygons))
s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 24; s.cycles.use_denoising = False; s.cycles.max_bounces = 0
try:
    p = bpy.context.preferences.addons['cycles'].preferences
    for kind in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
        try: p.compute_device_type = kind; p.get_devices()
        except TypeError: continue
        if any(x.type == kind for x in p.devices):
            for x in p.devices: x.use = x.type == kind
            s.cycles.device = 'GPU'; print('GPU', kind); break
except Exception as e: print('CPU', e)
s.render.film_transparent = True; s.view_settings.view_transform = 'Raw'; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.image_settings.color_depth = '16'
pad = 1.04; s.render.resolution_y = px; s.render.resolution_x = round(px*w/h); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam
cam.data.type = 'ORTHO'; cam.location = (0, -8, 0); cam.rotation_euler = (math.pi/2, 0, 0); cam.data.clip_end = 30; cam.data.ortho_scale = max(w, h)*pad
was = ob.data.materials[0] if ob.data.materials else None; image = next((n.image for n in was.node_tree.nodes if n.type == 'TEX_IMAGE' and n.outputs[0].links and n.outputs[0].links[0].to_socket.name == 'Base Color'), None) if was and was.use_nodes else None
def mat(kind):
    m = bpy.data.materials.new(kind); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; o = N('ShaderNodeOutputMaterial')
    if kind in 'lo': g = N('ShaderNodeBsdfDiffuse'); g.inputs[0].default_value = (1, 1, 1, 1); t.links.new(g.outputs[0], o.inputs[0]); return m
    e = N('ShaderNodeEmission'); t.links.new(e.outputs[0], o.inputs[0])
    if kind == 'n':
        g = N('ShaderNodeNewGeometry'); x = N('ShaderNodeVectorMath'); x.operation = 'MULTIPLY_ADD'; x.inputs[1].default_value = x.inputs[2].default_value = (.5, .5, .5); t.links.new(g.outputs['Normal'], x.inputs[0]); t.links.new(x.outputs[0], e.inputs[0])
    elif kind == 'z':
        g = N('ShaderNodeCameraData'); x = N('ShaderNodeMapRange'); x.inputs[1].default_value, x.inputs[2].default_value, x.inputs[3].default_value, x.inputs[4].default_value = 8-d/2, 8+d/2, 1, 0; t.links.new(g.outputs['View Z Depth'], x.inputs[0]); t.links.new(x.outputs[0], e.inputs[0])
    elif image: g = N('ShaderNodeTexImage'); g.image = image; t.links.new(g.outputs[0], e.inputs[0])
    return m
sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); s.collection.objects.link(sun); sun.data.energy = math.pi; sun.data.angle = .12; sun.rotation_euler = (-Vector((-.62, -.5, .72))).to_track_quat('-Z', 'Y').to_euler()
s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.world.node_tree.nodes['Background'].inputs[1].default_value = 0
for k in 'nzclo':
    # how open a place is, is what an even sky with no moon leaves on it
    sun.hide_render = k == 'o'; s.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); s.world.node_tree.nodes['Background'].inputs[1].default_value = k == 'o'
    ob.data.materials.clear(); ob.data.materials.append(mat(k)); s.cycles.samples = 32 if k in 'lo' else 16
    s.render.filepath = os.path.join(out, f'{name}_{k}.png'); bpy.ops.render.render(write_still=True)
print('DONE')
