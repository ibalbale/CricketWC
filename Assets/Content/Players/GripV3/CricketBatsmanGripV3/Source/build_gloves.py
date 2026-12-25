"""Rebuild padded, continuous glove shells in the unposed 52-bone model."""
import bpy, bmesh, math
from mathutils import Vector
from math import pi,cos,sin
def remake_gloves(rig):
    # Skin in batting gloves is not visible; remove old fingers/palm skin under gloves,
    # preserving wrist/forearm and the original standalone body rig.
    skin=bpy.data.objects['Player_Skin'];bm=bmesh.new();bm.from_mesh(skin.data)
    remove=[v for v in bm.verts if abs(v.co.x)>.728 and 1.37<v.co.z<1.58]
    bmesh.ops.delete(bm,geom=remove,context='VERTS');bm.to_mesh(skin.data);bm.free();skin.data.update()
    bpy.data.objects.remove(bpy.data.objects['Equipment_Gloves'],do_unlink=True)
    def mat(n,color,rough=.54):
        m=bpy.data.materials.get(n) or bpy.data.materials.new(n);m.diffuse_color=(*color,1);m.use_nodes=True
        bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Roughness'].default_value=rough
        return m
    liner=mat('V3 glove continuous ivory leather',(.72,.75,.72),.62)
    pad=mat('V3 glove soft white foam',(.91,.91,.85),.43)
    blue=mat('V3 glove navy leather',(.018,.046,.095),.49)
    gold=mat('V3 glove gold edge',(.88,.48,.085),.47)
    seam=mat('V3 glove stitching',(.55,.58,.56),.7)
    # Uniform close to approved concept; original shapes retained.
    for name,color in [('Uniform • ocean teal',(.018,.073,.135)),('Uniform • midnight navy',(.009,.023,.052)),('Uniform • bright jade',(.012,.30,.34)),('Gear • charcoal rubber',(.012,.035,.07))]:
        m=bpy.data.materials.get(name)
        if m:m.diffuse_color=(*color,1);m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(*color,1)
    allparts=[]
    def select(o):
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    def applyscale(o):
        select(o);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    def ell(name,loc,scale,material):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,location=loc)
        o=bpy.context.object;o.name=name;o.scale=scale;applyscale(o);o.data.materials.append(material)
        for f in o.data.polygons:f.use_smooth=True
        return o
    def capsule(name,a,b,r,material,aspect=1.):
        a,b=Vector(a),Vector(b);d=b-a
        o=ell(name,(a+b)/2,(r,r*aspect,d.length/2+r*.68),material)
        o.rotation_mode='QUATERNION';o.rotation_quaternion=d.to_track_quat('Z','Y')
        select(o);bpy.ops.object.transform_apply(location=False,rotation=True,scale=False)
        return o
    def roundbox(name,loc,size,material,r=.004,axis=None):
        bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
        o=bpy.context.object;o.name=name;o.dimensions=size;applyscale(o)
        md=o.modifiers.new('Padded rounded seam','BEVEL');md.width=r;md.segments=3
        bpy.ops.object.modifier_apply(modifier=md.name)
        if axis is not None:
            o.rotation_mode='QUATERNION';o.rotation_quaternion=Vector(axis).to_track_quat('X','Z')
            select(o);bpy.ops.object.transform_apply(location=False,rotation=True,scale=False)
        o.data.materials.append(material)
        for f in o.data.polygons:f.use_smooth=True
        return o
    def rigid(o,bn):
        o.vertex_groups.new(name=bn).add(list(range(len(o.data.vertices))),1,'REPLACE');allparts.append(o)
    def join(parts):
        bpy.ops.object.select_all(action='DESELECT')
        for o in parts:o.select_set(True)
        bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();return bpy.context.object
    digits=['Index','Middle','Ring','Little','Thumb']
    for side,sg in [('L',1),('R',-1)]:
        # The shell has an anatomical palm plus all five fingers fused at the
        # roots. Voxel remesh removes internal intersections and welds it.
        parts=[ell('Palm liner',(sg*.775,0,1.47),(.052,.052,.025),liner),
               ell('Wrist liner',(sg*.739,0,1.47),(.034,.032,.027),liner)]
        for f in digits:
            for i in range(1,4):
                bn=f+str(i)+'.'+side;b=rig.data.bones[bn]
                r=([.0145,.0134,.0116] if f=='Thumb' else ([.0118,.0107,.0094] if f=='Little' else [.0132,.0122,.0108]))[i-1]
                parts.append(capsule('Connected digit liner',b.head_local,b.tail_local,r,liner,1.0))
        shell=join(parts);shell.name='Continuous glove '+side;select(shell)
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        shell.data.remesh_voxel_size=.0021
        bpy.ops.object.voxel_remesh()
        md=shell.modifiers.new('Leather smoothing','SMOOTH');md.factor=.72;md.iterations=4;bpy.ops.object.modifier_apply(modifier=md.name)
        shell.data.materials.clear();shell.data.materials.append(liner)
        for p in shell.data.polygons:p.use_smooth=True
        # Skin weight each digit independently, blending at phalange joints and
        # palm transition. The remeshed surface is closed; liner bridges flexion gaps.
        names=['Hand.'+side]+[f+str(i)+'.'+side for f in digits for i in range(1,4)]
        groups={n:shell.vertex_groups.new(name=n) for n in names}
        def seg(p,n):
            b=rig.data.bones[n];a=b.head_local;d=b.tail_local-a;u=(p-a).dot(d)/d.length_squared
            return (p-a-d*max(0,min(1,u))).length,u
        for v in shell.data.vertices:
            p=v.co; x=abs(p.x)
            n=min(names[1:],key=lambda n:seg(p,n)[0])
            f=n[:-3];i=int(n[-3]);dist,u=seg(p,n)
            if f=='Thumb':
                # Preserve thumb base articulation in its web.
                blend=max(0,min(1,(abs(p.y)-.040)/.022))
            else:blend=max(0,min(1,(x-.795)/.024))
            if dist>.028:blend=0
            weights={'Hand.'+side:1-blend}
            if blend:
                weights[n]=blend
                if u<.25 and i>1:
                    a=(.25-u)/.5;a=min(.5,max(0,a));weights[n]-=blend*a;weights[f+str(i-1)+'.'+side]=blend*a
                elif u>.75 and i<3:
                    a=min(.5,max(0,(u-.75)/.5));weights[n]-=blend*a;weights[f+str(i+1)+'.'+side]=blend*a
            for n,w in weights.items():
                if w>1e-7:groups[n].add([v.index],w,'REPLACE')
        allparts.append(shell)
        # Long, continuous dorsal armour plate, gold welt and navy cuff.
        hand='Hand.'+side
        rigid(roundbox('Gold dorsal welt',(sg*.776,.001,1.492),(.067,.092,.018),gold,.009),hand)
        rigid(roundbox('Ivory dorsal protector',(sg*.776,.001,1.503),(.056,.082,.020),pad,.008),hand)
        rigid(roundbox('Navy dorsal inset',(sg*.769,.001,1.514),(.038,.053,.0045),blue,.002),hand)
        # Smooth wrist sleeve follows both forearm and hand; a rigid block
        # attached solely to the bent wrist would expose the forearm seam.
        verts=[];faces=[];material_indices=[]
        rings=[(.683,.034,.032),(.690,.038,.037),(.700,.040,.038),(.708,.040,.038),(.738,.040,.036),(.746,.039,.035),(.755,.035,.032)]
        N=32
        for x,ry,rz in rings:
            for i in range(N):
                a=2*pi*i/N;verts.append((sg*x,ry*cos(a),1.47+rz*sin(a)))
        for j in range(len(rings)-1):
            for i in range(N):
                face=(j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i)
                faces.append(face if sg>0 else face[::-1]);material_indices.append(1 if j==2 else 2 if j==5 else 0)
        mesh=bpy.data.meshes.new('Flexible cuff');mesh.from_pydata(verts,[],faces);mesh.update()
        cuff=bpy.data.objects.new('Flexible leather cuff',mesh);bpy.context.collection.objects.link(cuff)
        for m in [blue,gold,pad]:mesh.materials.append(m)
        for f,mi in zip(mesh.polygons,material_indices):f.material_index=mi;f.use_smooth=True
        vg1=cuff.vertex_groups.new(name='LowerArm.'+side);vg2=cuff.vertex_groups.new(name=hand)
        for v in mesh.vertices:
            w=max(0,min(1,(abs(v.co.x)-.692)/.057))
            if w<1:vg1.add([v.index],1-w,'REPLACE')
            if w>0:vg2.add([v.index],w,'REPLACE')
        allparts.append(cuff)
        for f in digits:
            for i in range(1,4):
                bn=f+str(i)+'.'+side;b=rig.data.bones[bn]
                center=(b.head_local+b.tail_local)*.5;axis=b.tail_local-b.head_local
                # Anatomical articulated protective blocks with underlying connected
                # surface. The palm-side has no bulky dorsal protector.
                width=.024 if f not in ('Little','Thumb') else (.021 if f=='Little' else .027)
                wide=width*(1-.07*(i-1));l=b.length*.90
                if f=='Thumb':center.z+=.009
                else:center.z+=.010
                rigid(roundbox('Ivory phalange pad',center,(l,wide,.021),pad,.005,axis),bn)
                if i<=2:
                    cap=center.copy();cap.z+=.011
                    rigid(roundbox('Navy dorsal finger accent',cap,(l*.67,wide*.74,.003),blue,.0014,axis),bn)
    obj=join(allparts);obj.name='Equipment_Gloves';obj.data.name='GripV3_Continuous_Gloves'
    select(obj);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    obj.parent=rig;obj.matrix_parent_inverse=rig.matrix_world.inverted()
    md=obj.modifiers.new('Glove deform','ARMATURE');md.object=rig;md.use_deform_preserve_volume=False
    return obj
