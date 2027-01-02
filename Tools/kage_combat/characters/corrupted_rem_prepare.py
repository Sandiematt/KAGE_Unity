"""Corrupted Rem's body out of the owner's Phase 1 rig, once. Runs in Blender and writes assets/corrupted_rem/phase1.npz and phase1_paint.png.

  blender -b --factory-startup -P corrupted_rem_prepare.py

The rig is assets/corrupted_rem/Rem_phase1.fbx (the owner's "Double Dagger Stab.fbx", 2027-01-02): his Tripo body bound to the Mixamo skeleton, the same bone names as the master body.
Rem_rigged.fbx beside it is the older Hollow Rem and has nothing to do with this one.

What is in phase1.npz, all in Rem's own rest pose, upright millimetres (+X his left, -Y ahead, +Z up), at the size he is drawn (BODY 1.0 beside Kage):
  v (n,3)  f (m,3)  uv (m,3,2)  n (n,3) his normals smoothed     w (n,25) weights by bone     bones (25) names     parent (25)     head, tail (25,3)
"""
import sys
from pathlib import Path
import bpy
import numpy as np

MM = 48.6               # mm of the master body to a metre of this rig: his head joint and his hips come out where the master's are
here = Path(__file__).resolve().parents[1]/'assets/corrupted_rem'


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(here/'Rem_phase1.fbx'))
    rig = next(o for o in bpy.data.objects if o.type=='ARMATURE')
    ob = next(o for o in bpy.data.objects if o.type=='MESH')
    me = ob.data
    world = np.array(ob.matrix_world)
    v = np.array([p.co for p in me.vertices])@world[:3,:3].T+world[:3,3]
    me.calc_loop_triangles()
    f = np.array([t.vertices for t in me.loop_triangles])
    loops = np.array([t.loops for t in me.loop_triangles])
    uv = np.array([d.uv for d in me.uv_layers[0].data])[loops]
    bones = [b.name.split(':')[1] for b in rig.data.bones]
    at = np.array(rig.matrix_world)
    head = np.array([b.head_local for b in rig.data.bones])@at[:3,:3].T+at[:3,3]
    tail = np.array([b.tail_local for b in rig.data.bones])@at[:3,:3].T+at[:3,3]
    parent = np.array([bones.index(b.parent.name.split(':')[1]) if b.parent else -1 for b in rig.data.bones])
    w = np.zeros((len(v),len(bones)))
    names = {g.index:bones.index(g.name.split(':')[1]) for g in ob.vertex_groups}
    for p in me.vertices:
        for g in p.groups:
            w[p.index,names[g.group]] = g.weight
    w /= np.maximum(w.sum(1,keepdims=True),1e-9)
    # his middle and his soles on the origin
    shift = np.array([head[0,0],head[0,1],v[:,2].min()])
    v, head, tail = ((p-shift)*MM for p in (v,head,tail))
    n = normals(v,f,6)
    np.savez_compressed(here/'phase1.npz',v=v.astype(np.float32),f=f.astype(np.int32),uv=uv.astype(np.float32),n=n.astype(np.float32),w=w.astype(np.float32),
                        bones=np.array(bones),parent=parent,head=head.astype(np.float32),tail=tail.astype(np.float32))
    image = next(i for i in bpy.data.images if i.name.startswith('REM_basecolor'))
    image.file_format = 'PNG'
    image.filepath_raw = str(here/'phase1_paint.png')
    image.save()
    print('verts',len(v),'faces',len(f),'tall',v[:,2].max().round(2),'mm')
    for b,h in zip(bones,head):
        print(b,h.round(2))


def normals(v, f, rounds):
    """Vertex normals, smoothed over their neighbours so that the edge of a flat tone runs clean."""
    n = np.zeros_like(v)
    cross = np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    for k in range(3):
        np.add.at(n,f[:,k],cross)
    e = np.unique(np.sort(np.concatenate([f[:,[0,1]],f[:,[1,2]],f[:,[2,0]]]),1),axis=0)
    unit = lambda a: a/np.maximum(np.linalg.norm(a,axis=1,keepdims=True),1e-9)
    n = unit(n)
    for _ in range(rounds):
        m = n.copy()
        np.add.at(m,e[:,0],n[e[:,1]])
        np.add.at(m,e[:,1],n[e[:,0]])
        n = unit(m)
    return n


if __name__=='__main__':
    main()
