"""Round-trip validation in Blender; not a Unity Avatar test."""
import bpy,json,sys,math
from pathlib import Path
from mathutils import Vector,Quaternion
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
root=Path(args[0]) if args else Path(__file__).resolve().parents[1]
report={}
for fn in ('CricketBatsman.fbx','CricketBatsman_Mobile.fbx','CricketBatsman.glb'):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path=str(root/'Models'/fn)
    if fn.endswith('fbx'):bpy.ops.import_scene.fbx(filepath=path)
    else:bpy.ops.import_scene.gltf(filepath=path)
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and any(m.type=='ARMATURE' for m in o.modifiers)]
    original={o.name: [o.matrix_world@v.co for v in o.data.vertices] for o in meshes}
    unweighted=0;triangles=0;deforming=0
    for o in meshes:
        o.data.calc_loop_triangles();triangles+=len(o.data.loop_triangles)
        if any(m.type=='ARMATURE' for m in o.modifiers):deforming+=1
        names={g.index:g.name for g in o.vertex_groups}
        for v in o.data.vertices:
            w=sum(g.weight for g in v.groups if names[g.group] in rig.data.bones)
            if abs(w-1)>.002:unweighted+=1
    all_pts=[p for pts in original.values() for p in pts]
    height=max(v.z for v in all_pts)-min(v.z for v in all_pts)
    # Apply a non-identity local arm pose and test evaluated mesh positions.
    def evaluated(o):
        obj=o.evaluated_get(bpy.context.evaluated_depsgraph_get());me=obj.to_mesh();pts=[obj.matrix_world@v.co for v in me.vertices];obj.to_mesh_clear();return pts
    before={o.name:evaluated(o) for o in meshes}
    pb=rig.pose.bones['UpperArm.R'];pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion((0,0,1),math.radians(32))
    bpy.context.view_layer.update()
    changed={}
    for o in meshes:
        after=evaluated(o);changed[o.name]=round(max((p-q).length for p,q in zip(before[o.name],after)),5)
    assert len(rig.data.bones)==52,(fn,'bone count')
    assert len(meshes)==6 and deforming==6,(fn,'mesh count')
    assert unweighted==0,(fn,'weights',unweighted)
    assert 1.7<height<2.0,(fn,'height',height)
    assert max(changed.values())>.02,(fn,'deformation',changed)
    report[fn]={'imported':True,'bones':len(rig.data.bones),'skinned_meshes':deforming,'triangles':triangles,'height_m':round(height,4),'non_normalized_or_unweighted_vertices':unweighted,'max_displacement_m_after_right_arm_rotation':changed}
(root/'Source'/'export_validation.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))
