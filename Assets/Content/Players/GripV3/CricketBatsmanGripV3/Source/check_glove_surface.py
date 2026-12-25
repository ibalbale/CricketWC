"""Check examined glove vertices against the cylindrical shaft in selected native poses.
The test is not a triangle-level, full-body collision simulation."""
import bpy,math,sys,json
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]).resolve() if '--' in sys.argv else Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(root/'Source'/'CricketBatsman_GripV3.blend'))
r=bpy.data.objects['Batsman_Rig'];g=bpy.data.objects['Equipment_Gloves'];report=[]
for n,f in [('Batting_Idle',1),('Grip_Reference_Raised',1),('Straight_Drive',26),('Cover_Drive',26),('Pull_Shot',25),('Lofted_Cover_Drive',40),('Walk_With_Bat',10)]:
 r.animation_data.action=bpy.data.actions[n];bpy.context.scene.frame_set(f);bpy.context.view_layer.update()
 inv=(r.matrix_world@r.pose.bones['BatController'].matrix).inverted();o=g.evaluated_get(bpy.context.evaluated_depsgraph_get());m=o.to_mesh()
 for side,sg in [('L',1),('R',-1)]:
  a=[inv@(o.matrix_world@v.co) for v in m.vertices if sg*g.data.vertices[v.index].co.x>0]
  rs=[math.hypot(v.x,v.z) for v in a if -.17<v.y<.12]
  report.append({'clip':n,'frame':f,'side':side,'vertices_in_axial_range':len(rs),'vertices_within_16mm_shaft_radius':sum(v<.016 for v in rs),'min_radial_distance_m':round(min(rs),6) if rs else None})
 o.to_mesh_clear()
(root/'Source'/'glove_surface_validation.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report,indent=2))
