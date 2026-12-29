"""blender -b --factory-startup -P turntable.py -- <in.glb|.stl> <out.png> [px] [tilt] : a model seen from twelve sides in its own colours, on one sheet, to choose its best one by. The number is the turn for passes."""
import bpy, sys, math, os, numpy as np
from mathutils import Matrix, Vector
src, out, *rest = sys.argv[sys.argv.index('--')+1:]; px = int(rest[0]) if rest else 420; tilt = float(rest[1]) if len(rest) > 1 else 0
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
(bpy.ops.wm.stl_import if src.lower().endswith('.stl') else bpy.ops.import_scene.gltf)(filepath=src)
obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']; print('PARTS', [(o.name, len(o.data.polygons)) for o in obs])
pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]; lo = Vector(map(min, zip(*pts))); hi = Vector(map(max, zip(*pts))); mid = (lo+hi)/2; r = (hi-lo).length/2; print('SIZE', hi-lo)
root = bpy.data.objects.new('r', None); bpy.context.scene.collection.objects.link(root)
for o in obs:
    if o.parent is None or o.parent not in obs: w = o.matrix_world.copy(); o.parent = root; o.matrix_world = w
s = bpy.context.scene; s.render.engine = 'BLENDER_WORKBENCH'; s.display.shading.light = 'STUDIO'; s.display.shading.color_type = 'TEXTURE'; s.display.shading.show_cavity = True; s.render.film_transparent = False
s.world = bpy.data.worlds.new('w'); s.display.shading.background_type = 'VIEWPORT'; s.display.shading.background_color = (.75, .75, .78)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = r*1.85; cam.data.clip_end = r*20
s.render.resolution_x = s.render.resolution_y = px; s.render.image_settings.file_format = 'PNG'; sheet = np.zeros((px*3, px*4, 4), np.float32)
for i in range(12):
    a = math.radians(i*30); d = Vector((math.sin(a)*math.cos(math.radians(tilt)), -math.cos(a)*math.cos(math.radians(tilt)), math.sin(math.radians(tilt))))
    cam.location = mid+d*r*5; cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    s.render.filepath = out+f'.{i}.png'; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(s.render.filepath); p = np.empty(px*px*4, np.float32); im.pixels.foreach_get(p); row = 2-i//4; sheet[row*px:(row+1)*px, i % 4*px:(i % 4+1)*px] = p.reshape(px, px, 4); os.remove(s.render.filepath)
im = bpy.data.images.new('s', px*4, px*3); im.pixels.foreach_set(sheet.ravel()); im.filepath_raw = out; im.file_format = 'PNG'; im.save(); print('DONE')
