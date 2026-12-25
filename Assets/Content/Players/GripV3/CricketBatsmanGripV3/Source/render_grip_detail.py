"""Render actual GripV3 Blender mesh and motion samples from multiple angles."""
import bpy,math,sys
from pathlib import Path
from mathutils import Vector
p=Path(sys.argv[sys.argv.index('--')+1]).resolve()
bpy.ops.wm.open_mainfile(filepath=str(p/'Source'/'CricketBatsman_GripV3.blend'))
rig=bpy.data.objects['Batsman_Rig'];sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=20;sc.cycles.use_denoising=False
sc.cycles.max_bounces=4
sc.render.resolution_x=760;sc.render.resolution_y=760;sc.render.resolution_percentage=100
sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.15,.19,.25,1);sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.8
sc.view_settings.view_transform='AgX'
for xyz,power,col in [((-3,-4,5),750,(1,.95,.88)),((4,-1,4),650,(.83,.92,1)),((1,4,5),800,(.74,.85,1))]:
 bpy.ops.object.light_add(type='AREA',location=xyz);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=3.5;l.data.color=col;l.rotation_euler=(Vector((0,0,1))-l.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add();cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=.48;sc.camera=cam
seq=[('Batting_Idle',1,'Front',0),('Batting_Idle',1,'Side',1),('Batting_Idle',1,'Rear',2),('Grip_Reference_Raised',1,'Raised',0),('Straight_Drive',26,'Drive_Impact',0),('Lofted_Cover_Drive',40,'Lofted_Followthrough',0),('Walk_With_Bat',10,'One_Handed_Carry',0)]
if '--quick' in sys.argv:seq=[seq[0],seq[3]]
for name,f,label,k in seq:
 rig.animation_data.action=bpy.data.actions[name];sc.frame_set(f);bpy.context.view_layer.update()
 B=rig.matrix_world@rig.pose.bones['BottomHandGrip'].head;T=rig.matrix_world@rig.pose.bones['TopHandGrip'].head
 center=(B+T)*.5
 q=rig.pose.bones['BatController'].matrix.to_quaternion()
 x=q@Vector((1,0,0));z=q@Vector((0,0,1))
 # Correct front view sees dorsal left glove and palm of right glove.
 d=[z*3-x*1.0+Vector((0,0,1.0)),x*3+Vector((0,0,1.0)),-z*3-x*.6+Vector((0,0,1.0))][k]
 cam.location=center+d;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
 sc.render.image_settings.file_format='PNG';sc.render.filepath=str(p/'Preview'/f'{label}_GripV3.png')
 bpy.ops.render.render(write_still=True)
 print('RENDERED',label,flush=True)
# Full-body reference view
if '--quick' not in sys.argv:
 rig.animation_data.action=bpy.data.actions['Batting_Idle'];sc.frame_set(1);cam.data.ortho_scale=2.25;center=Vector((0,0,.92))
 cam.location=center+Vector((-4,-5,1.1));cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
 m=bpy.data.materials.new('Studio turf');m.diffuse_color=(.05,.16,.09,1)
 bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.006));bpy.context.object.data.materials.append(m)
 sc.render.resolution_x=760;sc.render.resolution_y=960;sc.render.filepath=str(p/'Preview'/'Full_Batsman_GripV3.png');bpy.ops.render.render(write_still=True)
print('DETAILS_DONE',flush=True)
