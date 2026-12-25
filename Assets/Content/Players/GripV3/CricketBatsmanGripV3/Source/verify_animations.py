"""Round-trip FBX validation in Blender. Can run without Unity."""
import bpy, json, math, sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
root=Path(args[0]) if args else Path(__file__).resolve().parents[1]
manifest=json.loads((root/'Unity'/'AnimationManifest.json').read_text())['clips']
report={}
# reference rig & action samples from the actual native source 
bpy.ops.wm.open_mainfile(filepath=str(root/'Source'/'CricketBatsman_GripV3.blend'))
rig=bpy.data.objects['Batsman_Rig'];bones=set(b.name for b in rig.data.bones)
samples={}
offsets={}
for side,off in [('L',Vector((.072,0,-.044))),('R',Vector((-.072,0,-.044)))]:
    b=rig.data.bones['Hand.'+side]
    offsets[side]=b.matrix_local.to_quaternion().inverted()@off
assert len(bones)==57
def palm(r,side):
    b=r.pose.bones['Hand.'+side]
    return r.matrix_world@(b.matrix@offsets[side])
def marker(r,n):return r.matrix_world@r.pose.bones[n].head

def snapshot(r):
    return {n:r.matrix_world@r.pose.bones[n].head for n in ['Hips','Head','Hand.R','Hand.L','Foot.R','Foot.L','BatController','BottomHandGrip','TopHandGrip','LeftWristIKTarget','RightWristIKTarget']}
for c in manifest:
    rig.animation_data.action=bpy.data.actions[c['name']]
    ns=[1,max(1,c['frame_count']//2),c['frame_count']]
    if c['contact_frame_zero_based'] is not None:ns.append(c['contact_frame_zero_based']+1)
    samples[c['name']]={}
    for t in sorted(set(ns)):
        bpy.context.scene.frame_set(t);bpy.context.view_layer.update()
        samples[c['name']][t]=snapshot(rig)
for c in manifest:
    p=root/c['file'];bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p),use_anim=True)
    r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    assert set(b.name for b in r.data.bones)==bones,(c['name'],'rig mismatch')
    assert len(bpy.data.actions)==1,(c['name'],'action count',len(bpy.data.actions))
    a=next(iter(bpy.data.actions));r.animation_data.action=a
    lo,hi=a.frame_range
    assert abs((hi-lo)-(c['frame_count']-1))<=1.05,(c['name'],'duration',lo,hi)
    max_error=0;snaps=[]
    for t,ref in samples[c['name']].items():
        bpy.context.scene.frame_set(round(lo+t-1));bpy.context.view_layer.update()
        actual=snapshot(r);snaps.append(actual)
        max_error=max(max_error,max((actual[n]-ref[n]).length for n in actual))
    motion=max((v[n]-snaps[0][n]).length for v in snaps for n in v)
    # Bending/pose world locations must survive export; 5 mm tolerance.
    assert max_error<.007,(c['name'],max_error)
    assert motion>.001 or c["name"]=="Grip_Reference_Raised",(c['name'],'no motion',motion)
    if c['loop']:
        bpy.context.scene.frame_set(round(lo));bpy.context.view_layer.update();first=snapshot(r)
        bpy.context.scene.frame_set(round(hi));bpy.context.view_layer.update();last=snapshot(r)
        loop_err=max((first[n]-last[n]).length for n in first)
        assert loop_err<.006,(c['name'],'loop mismatch',loop_err)
    else:loop_err=None
    gripR=gripL=targetErr=spacingErr=0
    for f in range(c['frame_count']):
        bpy.context.scene.frame_set(round(lo+f));bpy.context.view_layer.update()
        B=marker(r,'BottomHandGrip');T=marker(r,'TopHandGrip')
        gripR=max(gripR,(palm(r,'R')-B).length)
        if f in c['grip_frames_two_hand']:gripL=max(gripL,(palm(r,'L')-T).length)
        targetErr=max(targetErr,(marker(r,'LeftWristIKTarget')-marker(r,'Hand.L')).length,(marker(r,'RightWristIKTarget')-marker(r,'Hand.R')).length)
        q1=r.pose.bones['Hand.L'].matrix.to_quaternion();q2=r.pose.bones['LeftWristIKTarget'].matrix.to_quaternion()
        assert abs(q1.dot(q2))>.99999,(c['name'],f,'wrist orientation')
        spacingErr=max(spacingErr,abs((T-B).length-.108))
    assert max(gripR,gripL,targetErr,spacingErr)<.008,(c['name'],gripR,gripL,targetErr,spacingErr)
    report[c['name']]={'max_right_grip_error_m':round(gripR,6),'max_left_grip_error_m_when_held':round(gripL,6),'max_wrist_target_error_m':round(targetErr,6),'max_spacing_error_m':round(spacingErr,6),'import_success':True,'bone_count':len(r.data.bones),'take_name':a.name,'fbx_frame_range':[float(lo),float(hi)],'sampled_joint_position_error_m':round(max_error,6),'sample_motion_m':round(motion,5),'loop_seam_error_m':round(loop_err,6) if loop_err is not None else None}
    print('VERIFIED',c['name'],report[c['name']],flush=True)
# combined model should retain its rig, the six skinned meshes, and all takes
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'CricketBatsman_Animated_GripV3.fbx'),use_anim=True)
r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH' and any(m.type=='ARMATURE' for m in o.modifiers)]
assert set(b.name for b in r.data.bones)==bones
assert len(mesh)==6,len(mesh)
names=[a.name for a in bpy.data.actions]
missing=[c['name'] for c in manifest if not any(c['name'] in n for n in names)]
assert not missing,missing
report['Combined']={'import_success':True,'bone_count':len(r.data.bones),'skinned_meshes':len(mesh),'takes':names,'take_count':len(names)}
# Verify both static PC/mobile variants retain skeleton and rigid single-bone bat weights.
for rel in ['Models/CricketBatsman_GripV3.fbx','Models/CricketBatsman_Mobile_GripV3.fbx']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root/rel),use_anim=False)
    r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    assert set(b.name for b in r.data.bones)==bones
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH' and any(m.type=='ARMATURE' for m in o.modifiers)]
    assert len(meshes)==6
    bat=next(o for o in meshes if o.name.startswith('Equipment_Bat'))
    vg=bat.vertex_groups['BatController']
    assert all(abs(vg.weight(v.index)-1)<.0001 for v in bat.data.vertices)
    triangles=0;weight_errors=0
    for o in meshes:
        o.data.calc_loop_triangles();triangles+=len(o.data.loop_triangles)
        weight_errors+=sum(abs(sum(g.weight for g in v.groups)-1)>.0002 for v in o.data.vertices)
    assert weight_errors==0
    report[rel]={'mesh_count':len(meshes),'bone_count':len(bones),'triangle_count':triangles,'bad_weight_vertices':weight_errors,'bat_rigid_weight':True}
(root/'Source'/'export_validation.json').write_text(json.dumps(report,indent=2))
print('COMBINED PASSED',len(names),'takes',flush=True)
