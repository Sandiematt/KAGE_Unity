"""blender -b --factory-startup -P sculpt.py -- <out folder>   clay sketches of two storm clouds: the pictures Tripo models from"""
import bpy, bmesh, sys, math, random
from mathutils import Matrix
out = sys.argv[-1]; s = bpy.context.scene; s.render.engine = 'BLENDER_WORKBENCH'; s.render.resolution_x = s.render.resolution_y = 1024; sh = s.display.shading
sh.light = 'STUDIO'; sh.show_cavity = True; sh.cavity_type = 'BOTH'; sh.cavity_ridge_factor = .6; sh.cavity_valley_factor = 1.6; sh.show_shadows = False; sh.color_type = 'SINGLE'; sh.single_color = (.72, .72, .74); s.render.film_transparent = False
s.world = bpy.data.worlds.new('w'); s.world.color = (1, 1, 1); s.view_settings.view_transform = 'Standard'; s.display.render_aa = '16'
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.data.type = 'ORTHO'; cam.location = (0, -20, 0); cam.rotation_euler = (math.pi/2, 0, 0)
def cloud(name, heads, seed, scale):
    for o in [o for o in bpy.data.objects if o.type == 'MESH']: bpy.data.objects.remove(o)
    r = random.Random(seed); B = []
    for x, z, R in heads:
        B.append((x, 0, z, R)); m = int(10+R*9)
        for _ in range(m):
            a = r.uniform(-.25, math.pi+.25); e = r.uniform(-.9, .5); k = r.uniform(.28, .5)*R; B.append((x+math.cos(a)*math.cos(e)*R*.86, math.sin(e)*R*.8, z+math.sin(a)*math.cos(e)*R*.8, k))
        for _ in range(int(m*.8)):          # the torn underside
            B.append((x+r.uniform(-1, 1)*R, r.uniform(-.7, .1)*R, z-R*r.uniform(.45, .8), R*r.uniform(.12, .26)))
    bm = bmesh.new()
    for x, y, z, R in B: bmesh.ops.create_icosphere(bm, subdivisions=3, radius=R, matrix=Matrix.Translation((x, y, z)))
    me = bpy.data.meshes.new('m'); bm.to_mesh(me); o = bpy.data.objects.new('m', me); s.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .045; m = o.modifiers.new('s', 'SMOOTH'); m.iterations = 6; m.factor = .6
    for size, st in ((.75, .3), (.32, .12)):
        t = bpy.data.textures.new('v', 'VORONOI'); t.noise_scale = size; t.distance_metric = 'DISTANCE'; m = o.modifiers.new('d', 'DISPLACE'); m.texture = t; m.strength = -st; m.mid_level = .5; m.texture_coords = 'GLOBAL'
    m = o.modifiers.new('s2', 'SMOOTH'); m.iterations = 2; m.factor = .5; me.shade_smooth(); cam.data.ortho_scale = scale; s.render.filepath = out+f'/ref_{name}.png'; bpy.ops.render.render(write_still=True)
if 'all' in sys.argv: cloud('tower', [(0, .9, 1.15), (-1.35, .1, .95), (1.35, .2, 1.05), (-2.45, -.45, .6), (2.5, -.4, .7), (0, -.35, .95)], 3, 7.2)
cloud('shelf', [(-3.9, -.1, .6), (-3.1, .15, .9), (-2.2, .3, .8), (-1.4, .1, .85), (-.5, .2, .78), (.3, .1, .66), (1.0, .12, .58), (1.7, .05, .46), (2.3, .04, .38), (2.8, .06, .3), (3.25, .1, .24), (3.65, .14, .19), (4.0, .2, .15)], 8, 10.2); print('DONE')
