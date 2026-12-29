"""blender -b --factory-startup -P trim.py -- <blossomB.stl> <blossom out> <petal out>   what still hangs on the cut blossom goes, and its lowest petal is taken out alone. Outlines in px of its front picture, 500 wide"""
import bpy, sys, numpy as np
src, blo, pet = sys.argv[sys.argv.index('--')+1:]
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(); bpy.ops.wm.stl_import(filepath=src); me = bpy.context.selected_objects[0].data
P = np.array([v.co[:] for v in me.vertices]); F = np.array([p.vertices[:] for p in me.polygons]); c = (P.max(0)+P.min(0))/2; s = 1.06*max(np.ptp(P[:, 0]), np.ptp(P[:, 2]))/500; px = np.c_[(P[:, 0]-c[0])/s+250, 250-(P[:, 2]-c[2])/s]
def inside(p, q):
    x, y = p.T; r = np.zeros(len(p), bool)
    for (a, b), (d, e) in zip(q, q[1:]+q[:1]): r ^= ((b > y) != (e > y)) & (x < (d-a)*(y-b)/((e-b) or 1e-9)+a)
    return r
def save(keep, out, turn=None):
    f = F[keep[F].all(1)]; u, g = np.unique(f, return_inverse=True); v = P[u]
    if turn: a = np.radians(turn); v = np.c_[v[:, 0]*np.cos(a)-v[:, 2]*np.sin(a), v[:, 1], v[:, 0]*np.sin(a)+v[:, 2]*np.cos(a)]
    v = v-(v.max(0)+v.min(0))/2; v /= np.linalg.norm(v, axis=1).max(); m = bpy.data.meshes.new('o'); m.from_pydata(v.tolist(), [], g.reshape(-1, 3).tolist()); o = bpy.data.objects.new('o', m); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.wm.stl_export(filepath=out, export_selected_objects=True); print('TRIM', out.split('/')[-1], len(m.polygons), [round(q, 2) for q in o.dimensions])
off = inside(px, [(352, 322), (380, 330), (432, 302), (500, 285), (500, 500), (295, 500), (318, 400)]) | inside(px, [(424, 212), (470, 145), (495, 150), (440, 226)]) | inside(px, [(50, 215), (133, 214), (70, 128), (50, 150)])
save(~off, blo); save(inside(px, [(259, 293), (240, 303), (222, 322), (140, 400), (140, 470), (235, 470), (310, 450), (310, 360), (297, 322), (278, 303)]) & (P[:, 1] > -9), pet, 180)
