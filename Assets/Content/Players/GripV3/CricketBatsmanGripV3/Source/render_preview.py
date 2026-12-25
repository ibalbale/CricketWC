"""Render a silent gameplay-motion preview from the actual native rig actions."""
import bpy,math,sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
out=Path(args[0]).resolve() if args else Path(__file__).resolve().parents[1]
frames=Path(args[1]).resolve() if len(args)>1 else out/'preview_frames';frames.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(out/'Source'/'CricketBatsman_GripV3.blend'))
rig=bpy.data.objects['Batsman_Rig'];sc=bpy.context.scene
sc.render.engine='CYCLES';sc.cycles.samples=5;sc.cycles.use_denoising=False;sc.cycles.max_bounces=3;sc.cycles.diffuse_bounces=1;sc.cycles.glossy_bounces=1
sc.render.resolution_x=432;sc.render.resolution_y=540;sc.render.resolution_percentage=100;sc.render.fps=10
sc.world.use_nodes=True;sc.world.node_tree.nodes.get('Background').inputs[0].default_value=(.20,.30,.35,1);sc.world.node_tree.nodes.get('Background').inputs[1].default_value=.6
sc.view_settings.view_transform='AgX'
def material(n,c):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.75;return m
green=material('Studio turf',(.045,.16,.085));clay=material('Practice pitch',(.32,.24,.13));line=material('Chalk',(.92,.92,.86))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.007));bpy.context.object.data.materials.append(green)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,-.006));o=bpy.context.object;o.dimensions=(3.05,8,.01);o.data.materials.append(clay)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,.42,.001));o=bpy.context.object;o.dimensions=(3.05,.035,.004);o.data.materials.append(line)
for xyz,power,col in [((-3,-4,5),650,(1,.93,.85)),((4,-1,4),550,(.8,.9,1)),((1,4,5),700,(.7,.85,1))]:
 bpy.ops.object.light_add(type='AREA',location=xyz);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=3.5;l.data.color=col;l.rotation_euler=(Vector((0,0,1))-l.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(-4.2,-5.5,2.65));cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=1.40;cam.rotation_euler=(Vector((0,-.04,1.25))-cam.location).to_track_quat('-Z','Y').to_euler();sc.camera=cam
bpy.context.view_layer.update()
# camera-facing title, same camera and stage for comparison
cu=bpy.data.curves.new('PreviewTitle','FONT');cu.align_x='CENTER';cu.align_y='CENTER';cu.size=.052
title=bpy.data.objects.new('PreviewTitle',cu);sc.collection.objects.link(title);title.parent=cam;title.location=(0,.63,-3.5)
m=bpy.data.materials.new('PreviewTitleMaterial');m.use_nodes=True;n=m.node_tree.nodes;n.clear();e=n.new('ShaderNodeEmission');e.inputs['Color'].default_value=(.9,.95,.90,1);e.inputs['Strength'].default_value=1.15;output=n.new('ShaderNodeOutputMaterial');m.node_tree.links.new(e.outputs[0],output.inputs[0]);title.data.materials.append(m)
seq=[('Grip_Reference_Raised',13,'RAISED GRIP REFERENCE'),('Batting_Idle',19,'TWO-HANDED GRIP'),('Straight_Drive',55,'STRAIGHT DRIVE'),('Lofted_Cover_Drive',58,'LOFTED COVER DRIVE'),('Walk_With_Bat',31,'ONE-HANDED WALK')]
sc.render.image_settings.file_format='JPEG';sc.render.image_settings.quality=90
i=0
for name,count,label in seq:
 rig.animation_data.action=bpy.data.actions[name];cu.body=label
 for f in range(1,count+1,3):
    sc.frame_set(f);bpy.context.view_layer.update()
    g=rig.matrix_world@rig.pose.bones['BottomHandGrip'].head
    t=rig.matrix_world@rig.pose.bones['TopHandGrip'].head
    center=(g+t)*.5
    cam.location=center+Vector((-3,-4,1.5));cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(frames/('%05d.jpg'%i));bpy.ops.render.render(write_still=True);i+=1
 print('PREVIEW',name,i,flush=True)
print('PREVIEW_DONE',i,flush=True)
