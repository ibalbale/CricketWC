"""Add an exact palm socket to the authored role rig, without changing any action
or skin weight. Blender 4.x. blender -b --python ... -- input.blend output.fbx"""
import bpy, sys
from mathutils import Vector
from pathlib import Path
src, dst = map(Path,sys.argv[sys.argv.index('--')+1:])
bpy.ops.wm.open_mainfile(filepath=str(src))
r=bpy.data.objects['Batsman_Rig'];bpy.context.view_layer.objects.active=r
bpy.ops.object.select_all(action='DESELECT');r.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
hand=r.data.edit_bones['Hand.R']
grip=r.data.edit_bones.new('BallGrip.R')
grip.head=hand.head+Vector((-.07,0,-.032))
grip.tail=grip.head+(hand.tail-hand.head).normalized()*.027
grip.parent=hand;grip.use_connect=False;grip.use_deform=False
bpy.ops.object.mode_set(mode='OBJECT')
# Select only the athlete, not any preview object.
for o in bpy.context.scene.objects:
    if o.type=='MESH' and o.parent==r: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(dst),use_selection=True,object_types={'ARMATURE','MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='AUTO')
print('Exported',len(bpy.data.actions),'actions; bones',len(r.data.bones),'including BallGrip.R',flush=True)
