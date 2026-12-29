"""blender -b --factory-startup -P cut.py -- <branch.blend> <blossom out.stl> <petal out.stl>   takes one blossom and one petal of it out of the branch, turned to face the eye"""
import bpy, sys, numpy as np, math
from mathutils import Matrix, Vector
src, blo, pet = sys.argv[sys.argv.index('--')+1:][:3]; bpy.ops.wm.open_mainfile(filepath=src); ob = next(o for o in bpy.data.objects if o.type == 'MESH'); me = ob.data
n = len(me.vertices); P = np.empty(n*3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3); C = np.empty(n*4); me.color_attributes['Col'].data.foreach_get('color', C); C = C.reshape(-1, 4)
F = np.array([p.vertices[:] for p in me.polygons]); NF = np.array([p.normal[:] for p in me.polygons]); A = np.array([p.area for p in me.polygons])
# the front picture is 2400 px over 1.06 of the model's width: from px to the model. It looks along the model's X.
W, H = 2400, 1933; w = P[:, 1].max()-P[:, 1].min(); s = 1.06*w/W; cy, cz = (P[:, 1].max()+P[:, 1].min())/2, (P[:, 2].max()+P[:, 2].min())/2
def at(x, y): return cy+(x*W/950-W/2)*s, cz-(y*W/950-H/2)*s
def save(keep, axis, up, out, thick=None):
    idx = np.flatnonzero(keep); f = F[np.isin(F, idx).all(1)]; u, g = np.unique(f, return_inverse=True); v = P[u]; c = (v.max(0)+v.min(0))/2; v = v-c; y = -np.array(axis)/np.linalg.norm(axis); z = np.array(up)-y*np.dot(up, y); z /= np.linalg.norm(z); x = np.cross(y, z); v = np.c_[v@x, v@y, v@z]; v /= np.linalg.norm(v, axis=1).max()
    m = bpy.data.meshes.new('o'); m.from_pydata(v.tolist(), [], g.reshape(-1, 3).tolist()); o = bpy.data.objects.new('o', m); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.wm.stl_export(filepath=out, export_selected_objects=True); print('CUT', out.split('/')[-1], len(m.polygons), [round(q, 2) for q in o.dimensions]); return v
def largest(keep):          # the largest piece that hangs together, by passing the smallest number round until nothing changes
    q, inv = np.unique(np.round(P, 5), axis=0, return_inverse=True); inv = inv.ravel(); g = inv[F[keep[F].all(1)]]; lab = np.arange(len(q))
    for _ in range(400):
        m = lab[g].min(1); new = lab.copy(); np.minimum.at(new, g.ravel(), np.repeat(m, 3)); new = new[new]
        if (new == lab).all(): break
        lab = new
    return keep & (lab[inv] == np.bincount(lab[g[:, 0]]).argmax())
def blossom(x, y, r):
    Y, Z = at(x, y); R = r*W/950*s; near = np.hypot(P[:, 1]-Y, P[:, 2]-Z) < R*1.1; X0 = np.median(P[near & (C[:, 0] > .3), 0]); ball = near & (np.abs(P[:, 0]-X0) < R*.7); face = ball[F].all(1) & (NF[:, 0] > .3); ax = (NF[face]*A[face, None]).sum(0); ax /= np.linalg.norm(ax); c = np.array([X0, Y, Z])
    for _ in range(3):
        d = P-c; a = d@ax; rad = np.linalg.norm(d-a[:, None]*ax, axis=1); keep = largest((rad < R*1.04) & (a > -R*.2) & (a < R*.55)); v = P[keep]; q = v-c; q -= (q@ax)[:, None]*ax; c = c+(q.max(0)+q.min(0))/2*.7
    return keep, ax, c, R
import json; pick = json.loads(sys.argv[-1]) if sys.argv[-1].startswith('[') else [865, 565, 53]
keep, ax, c, R = blossom(*pick); save(keep, ax, (0, 0, 1), blo)
