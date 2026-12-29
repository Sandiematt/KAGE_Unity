"""blender -b --factory-startup -P slim.py -- <in.stl> <out.stl> <tris>   once per model: weld, decimate, centre, unit radius"""
import bpy, sys
from mathutils import Matrix, Vector
src, out, keep = sys.argv[sys.argv.index('--')+1:]; keep = int(keep)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(); bpy.ops.wm.stl_import(filepath=src)
ob = bpy.context.selected_objects[0]; bpy.context.view_layer.objects.active = ob
m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, keep/len(ob.data.polygons)); bpy.ops.object.modifier_apply(modifier='d')
vs = ob.data.vertices; c = sum((v.co for v in vs), Vector())/len(vs); ob.data.transform(Matrix.Translation(-c))
ob.data.transform(Matrix.Scale(1/max(v.co.length for v in vs), 4))
bpy.ops.wm.stl_export(filepath=out, export_selected_objects=True, ascii_format=False); print('SLIM', len(ob.data.polygons), [round(x, 3) for x in ob.dimensions])
