"""Verify original human bind hierarchy and several samples of every combined FBX take."""
import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:];root=Path(args[0]).resolve();old=Path(args[1]).resolve()
bpy.ops.wm.open_mainfile(filepath=str(old))
r=bpy.data.objects['Batsman_Rig']; core={b.name:(b.matrix_local.copy(),b.parent.name if b.parent else None,b.length) for b in r.data.bones}
bpy.ops.wm.open_mainfile(filepath=str(root/'Source'/'CricketBatsman_GripV3.blend'))
r=bpy.data.objects['Batsman_Rig']
assert len(core)==52
max_bind=0
for n,(m,parent,l) in core.items():
 b=r.data.bones[n];assert (b.parent.name if b.parent else None)==parent and abs(b.length-l)<1e-6
 max_bind=max(max_bind,max(abs(m[i][j]-b.matrix_local[i][j]) for i in range(4) for j in range(4)))
assert max_bind<1e-6
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'CricketBatsman_Animated_GripV3.fbx'),use_anim=True)
r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
bat=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o.name.startswith('Equipment_Bat'))
g=bat.vertex_groups['BatController'];assert all(abs(g.weight(v.index)-1)<.0001 for v in bat.data.vertices)
def pos(n):return r.matrix_world@r.pose.bones[n].head
def palm(s):return r.matrix_world@(r.pose.bones['Hand.'+s].matrix@Vector((0,.072,-.044)))
mx=0;count=0
for c in json.loads((root/'Unity'/'AnimationManifest.json').read_text())['clips']:
 a=next(a for a in bpy.data.actions if a.name.endswith('|'+c['name']) or a.name==c['name'])
 r.animation_data.action=a
 lo,hi=a.frame_range
 assert abs(hi-lo-(c['frame_count']-1))<1.05
 for t in sorted(set([0,c['frame_count']//2,c['frame_count']-1]+([c['contact_frame_zero_based']] if c['contact_frame_zero_based'] is not None else []))):
  bpy.context.scene.frame_set(round(lo+t));bpy.context.view_layer.update()
  err=max((palm('R')-pos('BottomHandGrip')).length,(pos('LeftWristIKTarget')-pos('Hand.L')).length)
  if t in c['grip_frames_two_hand']:err=max(err,(palm('L')-pos('TopHandGrip')).length)
  assert err<.008,(c['name'],t,err)
  mx=max(mx,err);count+=1
report={'original_humanoid_bones':len(core),'max_core_bind_matrix_difference':max_bind,'combined_samples':count,'max_combined_grip_or_wrist_error_m':round(mx,6),'combined_bat_rigid_weight':True}
(root/'Source'/'combined_validation.json').write_text(json.dumps(report,indent=2))
print(report,flush=True)
