"""Render the actual V11 and role animation source meshes in the authored venue.
Usage: blender -b --python render_asset_review.py -- <workspace containing source packs> <output>
Materials are a look-development study, not a Unity screenshot or a new human mesh.
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi
root, out = map(Path, sys.argv[sys.argv.index("--")+1:])
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(root/'CricketEnvironment/Source/CricketVenue.blend'))
scene=bpy.context.scene
def append_actor(path, prefix, action_name, frame, pos, turn=0):
    with bpy.data.libraries.load(str(path), link=False) as (src,dst):
        dst.objects=[n for n in src.objects if n=='Batsman_Rig' or n.startswith(('Player_', 'Equipment_'))]
        dst.actions=[n for n in src.actions if n==action_name]
    rig=next(o for o in dst.objects if o.type=='ARMATURE')
    for o in dst.objects:
        scene.collection.objects.link(o); o.name=prefix+'_'+o.name
        if o.type=='MESH':
            for p in o.data.polygons:p.use_smooth=True
    rig.animation_data_create()
    rig.animation_data.action=dst.actions[0]
    rig.location=pos;rig.rotation_euler.z=turn
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    return rig,dst.objects
v11=root/'CricketV11Gameplay/CricketBatsman_V11_Gameplay.blend'
role=root/'CricketBowlerFielderAnimations/Source/CricketBowlerFielder_Animations.blend'
batter,batter_objs=append_actor(v11,'Striker','Batting_Ready_V11',1,(-.68,-8.8,0),pi)
bowler,bowl_objs=append_actor(role,'Bowler','Bowler_Idle_Ball',1,(.25,11.35,0))
# Retain all V11 geometry including hand position; alter only role materials.
for o in bowl_objs:
    if o.type!='MESH':continue
    for slot in o.material_slots:
        if slot.material and 'Uniform' in slot.material.name:
            m=slot.material.copy();slot.material=m
            col=(.22,.025,.045,1) if 'teal' in m.name else (.075,.018,.028,1) if 'navy' in m.name else (.86,.72,.39,1)
            m.diffuse_color=col
            if m.use_nodes:
                p=m.node_tree.nodes.get('Principled BSDF')
                if p:p.inputs['Base Color'].default_value=col
# Physically based material look study: fine weave and leather roughness.
for m in list(bpy.data.materials):
    if not m.use_nodes:continue
    n=m.node_tree.nodes;p=n.get('Principled BSDF')
    if not p:continue
    nm=m.name.lower()
    if 'uniform' in nm or 'skin' in nm or 'leather' in nm or 'foam' in nm:
        tex=n.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=155 if 'uniform' in nm else 240
        tex.inputs['Detail'].default_value=2.0
        b=n.new('ShaderNodeBump');b.inputs['Strength'].default_value=.19 if 'uniform' in nm else .12
        b.inputs['Distance'].default_value=.0005
        m.node_tree.links.new(tex.outputs['Fac'],b.inputs['Height']);m.node_tree.links.new(b.outputs['Normal'],p.inputs['Normal'])
        p.inputs['Roughness'].default_value=.78 if 'uniform' in nm else .5
        if 'uniform' in nm:p.inputs['Sheen Weight'].default_value=.18
        if 'skin' in nm:p.inputs['Subsurface Weight'].default_value=.06

def mat(name,color,rough):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1);p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;return m
leather=mat('Match ball ivory leather',(.92,.89,.79),.38)
seam=mat('Raised cream seam',(.55,.48,.35),.62)
thread=mat('Stitch cotton',(.85,.77,.63),.82)
# Rendered physical-sized 72 mm leather ball. Separate geometry follows the ball root.
ballroot=bpy.data.objects.new('CricketBall_Visual',None);scene.collection.objects.link(ballroot)
bpy.ops.mesh.primitive_uv_sphere_add(segments=64,ring_count=32,radius=.036)
o=bpy.context.object;o.parent=ballroot;o.data.materials.append(leather)
for p in o.data.polygons:p.use_smooth=True
def line(name,pts,r,material):
    c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=r;c.bevel_resolution=2;s=c.splines.new('POLY');s.points.add(len(pts)-1)
    for i,p in enumerate(pts):s.points[i].co=(*p,1)
    ob=bpy.data.objects.new(name,c);scene.collection.objects.link(ob);ob.parent=ballroot;ob.data.materials.append(material)
for z in (-.0015,.0015):
    radius=math.sqrt(.036**2-z*z)+.00010
    line('Seam ridge',[(radius*cos(i*2*pi/128),radius*sin(i*2*pi/128),z) for i in range(129)],.00042,seam)
for row in (-1,1):
    for i in range(56):
        a=i*2*pi/56;pts=[]
        for j in range(3):
            ang=a+(j-1)*.020;z=row*(.0023+(j-1)*.0011);rad=math.sqrt(.036**2-z*z)+.00022
            pts.append((rad*cos(ang),rad*sin(ang),z))
        line('Lock stitch',pts,.00023,thread)
# Ball at bowler palm. Source rig uses local hand offset calibrated by its animation pack.
b=bowler.pose.bones['Hand.R'];rest=bowler.data.bones['Hand.R']
ballroot.location=bowler.matrix_world@(b.head+(b.matrix@rest.matrix_local.inverted()).to_quaternion()@Vector((-.07,0,-.032)))
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.cycles.max_bounces=5
scene.render.image_settings.file_format='PNG';scene.render.resolution_percentage=100
scene.world.use_nodes=True;bg=scene.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.52,.68,.86,1);bg.inputs[1].default_value=.48
bpy.ops.object.light_add(type='SUN',location=(10,-12,20));sun=bpy.context.object;sun.data.energy=2.4;sun.data.angle=.12;sun.rotation_euler=(math.radians(29),math.radians(-32),math.radians(-28))
scene.view_settings.view_transform='AgX'
bpy.ops.object.camera_add();cam=bpy.context.object;scene.camera=cam
def shot(name,pos,focus,lens,w,h):
    cam.location=pos;cam.rotation_euler=(Vector(focus)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.lens=lens
    scene.render.resolution_x=w;scene.render.resolution_y=h;scene.render.filepath=str(out/name)
    bpy.ops.render.render(write_still=True);print('RENDERED',name,flush=True)
# Show actual meshes together in the authored stadium at true scale.
shot('01_Broadcast_Asset_Study.png',(2.75,-16.1,3.55),(-.25,-3.9,1.05),34,1280,720)
p=batter.location
shot('02_V11_Batter_Asset_Study.png',p+Vector((-3.1,2.6,1.5)),p+Vector((-.05,0,.92)),57,850,1000)
p=bowler.location
shot('03_Bowler_Asset_Study.png',p+Vector((2.6,-3.7,1.75)),p+Vector((0,0,.96)),64,850,1000)
ballroot.location=(-.31,-10.27,.055);ballroot.rotation_euler=(.8,.45,.1)
shot('04_Ball_Wicket_Asset_Study.png',(-1.15,-11.85,.70),(-.12,-10.13,.35),49,1000,850)
shot('05_Stadium_Asset_Study.png',(58,-79,47),(0,0,0),32,1280,720)
ballroot.location=(-.36,-10.4,.055)
shot('06_Ball_Seam_Asset_Study.png',(-.52,-10.61,.185),ballroot.location,88,850,750)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Realism_Asset_Study.blend'))
