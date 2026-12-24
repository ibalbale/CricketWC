"""Blender round-trip checks; not an in-engine Unity test."""
import bpy, json, sys, math
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
root=Path(args[0]).resolve() if args else Path(__file__).resolve().parents[1]
report={}
for path in sorted((root/'Models').iterdir()):
    if path.suffix not in ['.glb','.fbx']:continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.suffix=='.fbx':bpy.ops.import_scene.fbx(filepath=str(path))
    else:bpy.ops.import_scene.gltf(filepath=str(path))
    objs=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert objs, path.name
    points=[o.matrix_world@v.co for o in objs for v in o.data.vertices]
    lo=[min(p[i] for p in points) for i in range(3)];hi=[max(p[i] for p in points) for i in range(3)]
    dims=[round(hi[i]-lo[i],5) for i in range(3)]
    tris=0
    for o in objs:o.data.calc_loop_triangles();tris+=len(o.data.loop_triangles)
    if 'Wicket' in path.stem:
        assert len(objs)==5,path.name
        assert abs(dims[0]-.2286)<.001 and .711<dims[2]<.73,dims
        for name in ['Stump_Left','Stump_Middle','Stump_Right','Bail_Left','Bail_Right']:assert any(o.name.startswith(name) for o in objs),name
    if 'Pitch' in path.stem:
        assert any(o.name.startswith('Painted_Creases') for o in objs)
        target=next(o for o in objs if o.name.startswith('Pitch_Dry_Surface'))
        pts=[target.matrix_world@v.co for v in target.data.vertices]
        assert abs(max(p.x for p in pts)-min(p.x for p in pts)-3.048)<.001
    if 'Venue' in path.stem:
        centers=[]
        for n in ['North_Stump_Middle','South_Stump_Middle']:
            o=next(o for o in objs if o.name.startswith(n));centers.append(o.matrix_world.translation)
        assert abs((centers[0]-centers[1]).length-20.1168)<.001,centers
        assert any(o.name.startswith('Outfield_Grass') for o in objs)
        assert any(o.name.startswith('Boundary_Rope') for o in objs)
    if 'Ground' in path.stem:assert abs(dims[0]-158)<.01 and abs(dims[1]-150)<.01,dims
    if 'Boundary' in path.stem:assert abs(dims[0]-140.22)<.01 and abs(dims[1]-130.22)<.01,dims
    if 'Stadium' in path.stem:assert dims[0]>200 and dims[1]>200 and dims[2]>30,dims
    report[path.name]={'import_ok':True,'mesh_objects':len(objs),'triangles':tris,'bounds_m_blender_xyz':dims,'materials':len({m.name for o in objs for m in o.data.materials if m is not None})}
    print(path.name,report[path.name],flush=True)
(root/'Source'/'export_validation.json').write_text(json.dumps(report,indent=2))
