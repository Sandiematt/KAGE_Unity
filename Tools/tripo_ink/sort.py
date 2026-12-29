"""blender -b --factory-startup -P sort.py -- <in.stl> <out.blend> : tells petals (thin sheets) from wood (thick or long) and buds (round), as a colour on the vertices"""
import bpy, sys, numpy as np
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from mathutils import Vector
src, out = sys.argv[sys.argv.index('--')+1:]
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(); bpy.ops.wm.stl_import(filepath=src); ob = bpy.context.selected_objects[0]; me = ob.data
n = len(me.vertices); P = np.empty(n*3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3); N = np.empty(n*3); me.vertices.foreach_get('normal', N); N = N.reshape(-1, 3)
bvh = BVHTree.FromObject(ob, bpy.context.evaluated_depsgraph_get()); T = np.full(n, .3)
for i in range(n):
    h = bvh.ray_cast(Vector(P[i]-N[i]*2e-4), Vector(-N[i]), .4)
    if h[3]: T[i] = h[3]
# shape of the surroundings on a coarse set, then every vertex takes its nearest
rng = np.random.default_rng(1); s = rng.permutation(n)[:min(n, 24000)]; g = {}; C = .045
key = np.floor(P/C).astype(int); order = np.lexsort(key.T); ks = key[order]; cut = np.flatnonzero(np.any(np.diff(ks, axis=0), axis=1))+1
for a in np.split(order, cut): g[tuple(key[a[0]])] = a
E = np.zeros((len(s), 3)); T2 = np.zeros(len(s))
for m, i in enumerate(s):
    k = key[i]; near = np.concatenate([g[c] for dx in (-1, 0, 1) for dy in (-1, 0, 1) for dz in (-1, 0, 1) if (c := (k[0]+dx, k[1]+dy, k[2]+dz)) in g]); d = P[near]-P[i]; w = (d*d).sum(1) < C*C; q = d[w]; near = near[w]
    T2[m] = np.median(T[near]); q = q-q.mean(0); E[m] = np.sort(np.linalg.eigvalsh(q.T@q/len(q)))[::-1]
r2, r3 = E[:, 1]/E[:, 0], E[:, 2]/E[:, 0]
petal = (T2 < .034) & (r2 > .28) & (r3 < .22); print('thickness', np.percentile(T2, [10, 25, 50, 75, 90]).round(3), 'petals', petal.mean().round(2))
kd = KDTree(len(s)); [kd.insert(P[i], m) for m, i in enumerate(s)]; kd.balance(); v = petal.astype(float)
v = np.array([np.mean([v[j] for _, j, _ in kd.find_n(P[i], 14)]) for i in s]); full = np.array([v[kd.find(p)[1]] for p in P])
col = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); col.data.foreach_set('color', np.c_[full, np.clip(T/.2, 0, 1), full*0, full*0+1].ravel())
bpy.ops.wm.save_as_mainfile(filepath=out); print('SORTED')
