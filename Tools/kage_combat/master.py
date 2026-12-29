"""The master body every fighter is posed on, built from master.json, for a PC without 'Standing Melee Attack Horizontal'.

That FBX (the old folder kage_2) was lost in December 2026. Its skeleton is solved from what the approved sheets keep of it: the pose files hold the place
and the turn of 18 joints for ten thousand drawings (layers.joints), and the manifests hold his fists and feet. See README, "The master body".
Only the boots of its mesh were ever drawn. master.json has the pair that stands in for them, cut from the model that came with the Combat Library.
Local units are 10 mm, as Mixamo's are, and the bind pose lies on its back, as costume.py expects.
"""
import json
from pathlib import Path

FILE = Path(__file__).with_name('master.json')
PREFIX = 'mixamorig:'


def build(bpy):
    """The armature and its body mesh, bound. Returns (armature, [every object])."""
    from mathutils import Matrix, Vector
    data = json.loads(FILE.read_text())
    arm = bpy.data.armatures.new('Armature')
    rig = bpy.data.objects.new('Armature',arm)
    bpy.context.scene.collection.objects.link(rig)
    rig.matrix_world = Matrix(data['world'])
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    made = {}
    for b in data['bones']:
        e = made[b['name']] = arm.edit_bones.new(PREFIX+b['name'])
        e.head, e.tail = (0,0,0), (0,b['length'],0)
        e.matrix = Matrix(b['matrix'])
        if b['parent']:
            e.parent = made[b['parent']]
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in rig.pose.bones:
        p.rotation_mode = 'QUATERNION'
    boots = data['boots']
    mesh = bpy.data.meshes.new('Body')
    # in the armature's own space, whose child the body is, as an FBX brings it in
    back = rig.matrix_world.inverted()
    mesh.from_pydata([back @ Vector(v) for v in boots['vertices']],[],boots['faces'])
    for f in mesh.polygons:
        f.use_smooth = True
    mesh.materials.append(bpy.data.materials.new('Body'))
    mesh.materials[0].use_nodes = True
    body = bpy.data.objects.new('Body',mesh)
    bpy.context.scene.collection.objects.link(body)
    body.parent = rig
    for bone, weights in boots['weights'].items():
        group = body.vertex_groups.new(name=PREFIX+bone)
        for i, w in weights:
            group.add([i],w,'REPLACE')
    skin = body.modifiers.new('Armature','ARMATURE')
    skin.object = rig
    bpy.context.view_layer.update()
    return rig, [rig,body]
