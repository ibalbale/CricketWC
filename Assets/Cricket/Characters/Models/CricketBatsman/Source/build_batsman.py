"""Original procedural cricket batsman. Run: blender -b -t 4 --python build_batsman.py -- --out /path/package
All coordinates in meters, Blender +Z up, character faces -Y. No external assets."""
import bpy, math, os, sys, json
from mathutils import Vector, Quaternion
from math import pi, sin, cos
from pathlib import Path
argv=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
out=Path(argv[argv.index('--out')+1]) if '--out' in argv else Path(__file__).resolve().parents[1]
for f in ['Models','Source','Preview','Unity']: (out/f).mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
for d in bpy.data.materials: bpy.data.materials.remove(d)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'; scene.unit_settings.scale_length=1
scene.render.engine='CYCLES'; scene.cycles.samples=24; scene.cycles.use_denoising=False
scene.render.resolution_x=1200; scene.render.resolution_y=1400; scene.render.resolution_percentage=100
M={}
def mat(n,c,rough=.52,metal=0):
    m=bpy.data.materials.new(n); m.diffuse_color=(*c,1); m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=(*c,1); p.inputs['Roughness'].default_value=rough; p.inputs['Metallic'].default_value=metal
    M[n]=m; return n
skin=mat('Skin • warm umber',(.42,.225,.135),.56)
skin2=mat('Lips / ear',(.27,.10,.075),.6)
hair=mat('Dark brown hair',(.028,.019,.014),.8)
eye=mat('Eye white',(.74,.72,.65),.32); iris=mat('Iris',(.08,.045,.022),.35); pupil=mat('Pupil',(.009,.008,.007),.22)
navy=mat('Uniform • midnight navy',(.012,.038,.077),.65)
teal=mat('Uniform • ocean teal',(.012,.27,.265),.6)
teal2=mat('Uniform • bright jade',(.018,.42,.34),.56)
gold=mat('Uniform • warm gold',(.82,.45,.065),.48)
white=mat('Gear • ivory',(.88,.90,.84),.48)
gray=mat('Gear • grey fabric',(.32,.37,.41),.7)
black=mat('Gear • charcoal rubber',(.021,.032,.039),.68)
steel=mat('Grille • brushed steel',(.29,.34,.38),.27,.7)
helmet=mat('Helmet shell • navy',(.013,.047,.088),.32)
wood=mat('Bat • light willow',(.74,.49,.25),.51)
wood2=mat('Bat • grain',(.52,.31,.135),.58)
groups={}
def add_group(o,g): groups.setdefault(g,[]).append(o); return o
# rig
bpy.ops.object.armature_add(enter_editmode=True,location=(0,0,0))
rig=bpy.context.object; rig.name='Batsman_Rig'; rig.data.name='Cricket_Humanoid'
for b in list(rig.data.edit_bones): rig.data.edit_bones.remove(b)
bones={}
def bone(n,h,t,p=None):
    b=rig.data.edit_bones.new(n); b.head=h; b.tail=t
    if p: b.parent=rig.data.edit_bones[p]; b.use_connect=False
    bones[n]=(Vector(h),Vector(t)); return n
bone('Hips',(0,0,.93),(0,0,1.05))
bone('Spine',(0,0,1.05),(0,0,1.24),'Hips')
bone('Chest',(0,0,1.24),(0,0,1.42),'Spine')
bone('UpperChest',(0,0,1.42),(0,0,1.51),'Chest')
bone('Neck',(0,0,1.51),(0,0,1.60),'UpperChest')
bone('Head',(0,0,1.60),(0,0,1.83),'Neck')
fingers={'Index':(-.038,.088),'Middle':(-.012,.100),'Ring':(.014,.091),'Little':(.039,.074)}
for s,sg in [('L',1),('R',-1)]:
    def pt(x,y,z):return(sg*x,y,z)
    bone('Shoulder.'+s,pt(.035,0,1.49),pt(.215,0,1.47),'UpperChest')
    bone('UpperArm.'+s,pt(.215,0,1.47),pt(.49,0,1.47),'Shoulder.'+s)
    bone('LowerArm.'+s,pt(.49,0,1.47),pt(.733,0,1.47),'UpperArm.'+s)
    bone('Hand.'+s,pt(.733,0,1.47),pt(.812,0,1.47),'LowerArm.'+s)
    for fn,(y,length) in fingers.items():
        x=.811; z=1.47
        for i,mul in enumerate([.42,.34,.24]):
            end=x+length*mul
            bone(fn+str(i+1)+'.'+s,pt(x,y,z),pt(end,y,z),('Hand.'+s if i==0 else fn+str(i)+'.'+s)); x=end
    th=[pt(.755,-.044,1.465),pt(.787,-.082,1.457),pt(.817,-.093,1.454),pt(.839,-.090,1.454)]
    for i in range(3):bone('Thumb'+str(i+1)+'.'+s,th[i],th[i+1],('Hand.'+s if i==0 else 'Thumb'+str(i)+'.'+s))
    bone('UpperLeg.'+s,pt(.105,0,.965),pt(.109,0,.535),'Hips')
    bone('LowerLeg.'+s,pt(.109,0,.535),pt(.115,0,.105),'UpperLeg.'+s)
    bone('Foot.'+s,pt(.115,0,.105),pt(.115,-.115,.045),'LowerLeg.'+s)
    bone('Toes.'+s,pt(.115,-.115,.045),pt(.115,-.20,.035),'Foot.'+s)
bpy.ops.object.mode_set(mode='OBJECT'); rig.show_in_front=True; rig.data.display_type='OCTAHEDRAL'
def blend(a,b,t):
    if a==b:return {a:1.0}
    t=max(0,min(1,t)); return {a:1-t,b:t}
def wz(z,knots):
    if z<=knots[0][0]:return {knots[0][1]:1}
    for (lo,a),(hi,b) in zip(knots,knots[1:]):
        if z<=hi:return blend(a,b,(z-lo)/(hi-lo))
    return {knots[-1][1]:1}
def rigid(b):return lambda p:{b:1}
def torso_w(p):return wz(p.z,[(.91,'Hips'),(1.04,'Hips'),(1.18,'Spine'),(1.35,'Chest'),(1.49,'UpperChest'),(1.57,'Neck')])
def arm_w(s):return lambda p:wz(abs(p.x),[(.15,'UpperChest'),(.25,'UpperArm.'+s),(.415,'UpperArm.'+s),(.49,'LowerArm.'+s),(.70,'LowerArm.'+s),(.755,'Hand.'+s)])
def leg_w(s):return lambda p:wz(p.z,[(.06,'Foot.'+s),(.16,'LowerLeg.'+s),(.46,'LowerLeg.'+s),(.61,'UpperLeg.'+s),(.85,'UpperLeg.'+s),(1.02,'Hips')])
def skin_obj(o,weight,g):
    bpy.context.view_layer.update()
    o.parent=rig; o.matrix_parent_inverse=rig.matrix_world.inverted()
    bpy.context.view_layer.update()
    for v in o.data.vertices:
        p=o.matrix_world @ v.co
        for n,w in weight(p).items():
            if w>1e-6:
                vg=o.vertex_groups.get(n) or o.vertex_groups.new(name=n)
                vg.add([v.index],w,'REPLACE')
    md=o.modifiers.new('Humanoid skin','ARMATURE'); md.object=rig; md.use_deform_preserve_volume=True
    return add_group(o,g)
def mesh(name,vs,fs,mats,weight,g,indices=None,smooth=True):
    me=bpy.data.meshes.new(name); me.from_pydata(vs,[],fs); me.update()
    o=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(o)
    for m in mats: me.materials.append(M[m])
    for i,p in enumerate(me.polygons):
        p.use_smooth=smooth
        if indices:p.material_index=indices[i]
    # Per mesh UVs from local coordinates: use spherical/cylindrical style projection
    uv=me.uv_layers.new(name='UVMap')
    minz=min(v[2] for v in vs); maxz=max(v[2] for v in vs)
    minx=min(v[0] for v in vs); maxx=max(v[0] for v in vs)
    for poly in me.polygons:
        for l in poly.loop_indices:
            v=vs[me.loops[l].vertex_index]
            uv.data[l].uv=((v[0]-minx)/max(.001,maxx-minx),(v[2]-minz)/max(.001,maxz-minz))
    return skin_obj(o,weight,g)
def rings(name,sections,axis,n,mats,weight,g,colorfn=None):
    # sections (axis value, center u, center v, radius u, radius v)
    vs=[]; fs=[]; idx=[]
    for a,u,v,ru,rv in sections:
        for j in range(n):
            q=2*pi*j/n; p=(u+ru*cos(q),v+rv*sin(q),a) if axis=='z' else (a,u+ru*cos(q),v+rv*sin(q))
            vs.append(p)
    for k in range(len(sections)-1):
        for j in range(n):
            fs.append((k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j))
            idx.append(colorfn(k,j,n) if colorfn else 0)
    fs.extend([tuple(range(n-1,-1,-1)),tuple(range((len(sections)-1)*n,len(sections)*n))]); idx.extend([0,0])
    o=mesh(name,vs,fs,mats,weight,g,idx)
    # correct normals via consistent winding independent of section direction
    bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); o.select_set(False)
    # ring UV layout
    uv=o.data.uv_layers.active
    for p in o.data.polygons:
        if p.index<(len(sections)-1)*n:
            k=p.index//n;j=p.index%n
            for li,co in zip(p.loop_indices,[(j/n,k/(len(sections)-1)),((j+1)/n,k/(len(sections)-1)),((j+1)/n,(k+1)/(len(sections)-1)),(j/n,(k+1)/(len(sections)-1))]):uv.data[li].uv=co
    return o
def ell(name,loc,scale,m,weight,g,seg=20,r=12,rotation=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=r,location=loc)
    o=bpy.context.object;o.name=name;o.scale=scale
    if rotation:o.rotation_euler=rotation
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.data.materials.append(M[m])
    for p in o.data.polygons:p.use_smooth=True
    o.select_set(False)
    return skin_obj(o,weight,g)
def tube(name,a,b,r1,r2,m,weight,g,n=12):
    a,b=Vector(a),Vector(b); d=(b-a).normalized(); u=d.cross(Vector((0,0,1)))
    if u.length<.01:u=d.cross(Vector((0,1,0)))
    u.normalize();v=d.cross(u)
    vs=[tuple(p+r*(u*cos(2*pi*j/n)+v*sin(2*pi*j/n))) for p,r in [(a,r1),(b,r2)] for j in range(n)]
    fs=[(j,(j+1)%n,(j+1)%n+n,j+n) for j in range(n)]+[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    return mesh(name,vs,fs,[m],weight,g)
def ribbon(name,points,r,m,weight,g,n=8):
    for i in range(len(points)-1):tube(name,points[i],points[i+1],r,r,m,weight,g,n)
def box(name,loc,scale,m,weight,g,bev=.009):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=bpy.context.object;o.name=name;o.dimensions=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bev:
        mod=o.modifiers.new('Rounded edges','BEVEL');mod.width=bev;mod.segments=2;bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(M[m])
    for p in o.data.polygons:p.use_smooth=True
    o.select_set(False);return skin_obj(o,weight,g)
# torso tailored jersey
sections=[(.906,0,.008,.188,.119),(.932,0,.007,.192,.121),(.966,0,.008,.192,.121),(1.01,0,.008,.175,.108),(1.07,0,.01,.165,.10),(1.14,0,.008,.16,.101),(1.22,0,.007,.176,.113),(1.31,0,.005,.193,.121),(1.40,0,.005,.211,.117),(1.47,0,.005,.225,.095),(1.50,0,.004,.188,.083),(1.53,0,.002,.086,.060)]
def jersey_color(k,j,n):
    # shaped separate side panel, gold hem stripe
    if k==0:return 2
    a=abs(cos(j*2*pi/n)); 
    if a>.86:return 1
    if k>=8:return 1 if a>.53 else 0
    return 0
rings('Jersey shell',sections,'z',40,[teal,navy,gold],torso_w,'Player_Uniform',jersey_color)
# neck, collar edge, torso neckline
rings('Neck',[(1.505,0,0,.057,.050),(1.58,0,0,.055,.049),(1.62,0,0,.064,.053)],'z',24,[skin],lambda p:wz(p.z,[(1.5,'UpperChest'),(1.56,'Neck'),(1.62,'Head')]),'Player_Skin')
rings('Collar',[(1.51,0,0,.076,.062),(1.525,0,0,.074,.059),(1.535,0,0,.064,.054)],'z',32,[navy,gold],torso_w,'Player_Uniform',lambda k,j,n:k)
# torso accent panel on front, thin diagonal panel trim flat surface following curved torso
for sgn in [-1,1]:
    points=[(sgn*.174,-.070,1.405),(sgn*.143,-.091,1.35),(sgn*.112,-.109,1.31),(sgn*.075,-.113,1.27)]
    ribbon('Chest chevron',points,.0035,gold,torso_w,'Player_Uniform',8)
# trousers / hips
rings('Trouser waist',[(.853,0,.009,.032,.040),(.883,0,.009,.134,.085),(.922,0,.008,.179,.102),(.961,0,.008,.179,.103),(.988,0,.008,.164,.101)],'z',36,[navy],rigid('Hips'),'Player_Uniform')
# head shape with sculpted jaw and recessed eye area
headsec=[(1.585,0,-.007,.035,.035),(1.605,0,-.014,.048,.048),(1.632,0,-.004,.067,.060),(1.663,0,.001,.083,.068),(1.692,0,.003,.086,.077),(1.722,0,.005,.087,.078),(1.753,0,.010,.082,.078),(1.78,0,.014,.070,.070),(1.805,0,.015,.044,.048),(1.815,0,.015,.010,.015)]
rings('Head shape',headsec,'z',40,[skin],rigid('Head'),'Player_Skin')
# face sculpt features
ell('Nose bridge',(0,-.075,1.694),(.014,.020,.039),skin,rigid('Head'),'Player_Skin')
ell('Nose tip',(0,-.094,1.668),(.025,.020,.017),skin,rigid('Head'),'Player_Skin')
for sgn in [-1,1]:
    ell('Nostril',(sgn*.014,-.102,1.657),(.007,.005,.004),skin2,rigid('Head'),'Player_Skin',12,8)
    ell('Ear',(sgn*.085,.001,1.685),(.014,.020,.034),skin,rigid('Head'),'Player_Skin',16,10)
    ell('Ear inner',(sgn*.093,-.010,1.683),(.006,.011,.018),skin2,rigid('Head'),'Player_Skin',12,8)
    ell('Upper cheek',(sgn*.046,-.056,1.671),(.030,.011,.020),skin,rigid('Head'),'Player_Skin',20,10)
    ell('Eye socket',(sgn*.035,-.070,1.704),(.022,.006,.009),skin2,rigid('Head'),'Player_Skin',20,10)
    ell('Eye',(sgn*.035,-.078,1.704),(.016,.005,.0065),eye,rigid('Head'),'Player_Skin',20,10)
    ell('Iris',(sgn*.035,-.085,1.704),(.0063,.003,.0065),iris,rigid('Head'),'Player_Skin',16,8)
    ell('Pupil',(sgn*.035,-.0874,1.704),(.003,.0017,.0033),pupil,rigid('Head'),'Player_Skin',16,8)
    ell('Brow',(sgn*.036,-.072,1.724),(.026,.007,.006),hair,rigid('Head'),'Player_Skin',18,8,rotation=(0,sgn*.10,0))
ell('Upper lip',(0,-.070,1.637),(.025,.009,.005),skin2,rigid('Head'),'Player_Skin',20,10)
ell('Lower lip',(0,-.070,1.630),(.022,.008,.0055),skin2,rigid('Head'),'Player_Skin',20,10)
# hair cap tapered above temples and nape, scalp surface
vs=[];fs=[];N=40;R=10
for i in range(R+1):
    for j in range(N):
        a=2*pi*j/N
        # back lower than forehead
        t=(.007+(1.70+.22*sin(a))*i/R)
        vs.append((.087*sin(t)*cos(a),.014+.083*sin(t)*sin(a),1.727+.094*cos(t)))
for i in range(R):
    for j in range(N):fs.append((i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j))
mesh('Hair scalp',vs,fs,[hair],rigid('Head'),'Player_Skin')
# arms & gloves
for s,sg in [('L',1),('R',-1)]:
    w=arm_w(s); lw=leg_w(s)
    def sx(secs):return [(sg*a,u,v,ru,rv) for a,u,v,ru,rv in secs]
    rings('Fitted sleeve '+s,sx([(.150,0,1.465,.062,.043),(.190,0,1.465,.071,.060),(.224,0,1.466,.071,.067),(.265,0,1.47,.069,.067),(.315,0,1.47,.061,.065),(.337,0,1.47,.06,.064),(.348,0,1.47,.059,.063)]),'x',28,[teal,navy,gold],w,'Player_Uniform',lambda k,j,n:2 if k==5 else (1 if k==4 else 0))
    rings('Arm '+s,sx([(.315,0,1.47,.052,.057),(.36,0,1.47,.055,.057),(.405,0,1.47,.055,.054),(.46,0,1.47,.044,.045),(.492,0,1.47,.042,.044),(.53,0,1.47,.048,.047),(.59,0,1.47,.044,.043),(.66,0,1.47,.032,.032),(.722,0,1.47,.025,.026),(.75,0,1.47,.025,.023)]),'x',28,[skin],w,'Player_Skin')
    rings('Hand bare '+s,sx([(.721,0,1.47,.026,.023),(.75,0,1.47,.037,.024),(.79,0,1.47,.048,.024),(.812,0,1.47,.047,.019),(.825,0,1.47,.041,.015)]),'x',24,[skin],rigid('Hand.'+s),'Player_Skin')
    # proper skinned fingers; thumb and glove overlays follow same digit skeleton
    for fn,(y,lenf) in fingers.items():
        rr=.0105 if fn!='Little' else .0085
        x=.811
        for i,mul in enumerate([.42,.34,.24]):
            end=x+lenf*mul;bn=fn+str(i+1)+'.'+s
            tube(fn+' skin '+s,(sg*x,y,1.47),(sg*end,y,1.47),rr,rr*.88,skin,rigid(bn),'Player_Skin',12)
            ell(fn+' pad '+s,(sg*(x+end)/2,y,1.473),(abs(end-x)*.62,rr*1.24,rr*1.3),white,rigid(bn),'Equipment_Gloves',14,8)
            x=end;rr*=.91
    for i in range(3):
        b='Thumb'+str(i+1)+'.'+s;a,t=bones[b]
        tube('Thumb skin',a,t,.013-i*.0015,.012-i*.0015,skin,rigid(b),'Player_Skin',12)
        tube('Thumb guard',a,t,.016-i*.0015,.015-i*.0015,white,rigid(b),'Equipment_Gloves',12)
    rings('Glove cuff '+s,sx([(.69,0,1.47,.035,.033),(.717,0,1.47,.039,.038),(.745,0,1.47,.041,.039),(.759,0,1.47,.042,.033)]),'x',24,[navy,white,gold],w,'Equipment_Gloves',lambda k,j,n:2 if k==1 else 0)
    ell('Padded palm '+s,(sg*.786,0,1.473),(.047,.053,.035),white,rigid('Hand.'+s),'Equipment_Gloves')
    for y in [-.028,.003,.032]:
        ell('Knuckle bumper '+s,(sg*.805,y,1.501),(.021,.013,.010),gray,rigid('Hand.'+s),'Equipment_Gloves',14,8)
    # pants, anatomical leg shape, outside contrast stripe
    x=sg*.105
    sect=[(.10,sg*.115,0,.052,.056),(.17,sg*.115,0,.058,.062),(.25,sg*.113,0,.065,.067),(.32,sg*.111,.003,.074,.077),(.43,sg*.109,.001,.072,.071),(.53,sg*.109,-.002,.071,.071),(.62,sg*.106,.006,.074,.085),(.72,sg*.105,.009,.086,.092),(.82,sg*.102,.012,.093,.099),(.89,sg*.092,.011,.095,.099),(.944,sg*.086,.010,.092,.097)]
    def lc(k,j,n):
        c=cos(2*pi*j/n)*sg
        return 1 if c>.96 else (2 if c>.88 else 0)
    rings('Trousers '+s,sect,'z',32,[navy,gold,teal],lw,'Player_Uniform',lc)
    # shoes: sculpted shape with sole and heel
    fw=rigid('Foot.'+s)
    def shoe_w(p):return blend('Foot.'+s,'Toes.'+s,(-p.y-.105)/.065)
    rings('Sole '+s,[(.009,sg*.115,-.067,.066,.138),(.022,sg*.115,-.067,.069,.141),(.036,sg*.115,-.067,.067,.139),(.042,sg*.115,-.067,.066,.137)],'z',32,[black,white],shoe_w,'Player_Uniform',lambda k,j,n:1 if k==2 else 0)
    rings('Shoe upper '+s,[(.039,sg*.115,-.067,.065,.134),(.058,sg*.115,-.059,.064,.124),(.080,sg*.115,-.041,.059,.105),(.103,sg*.115,-.017,.053,.075),(.124,sg*.115,.004,.048,.058)],'z',32,[white,teal,gray],shoe_w,'Player_Uniform',lambda k,j,n:1 if abs(cos(j*2*pi/n))>.89 and k>0 else 0)
    for i in range(4):
        y=-.055-i*.018;z=.104-i*.007
        tube('Lace',(sg*.115-.028,y,z),(sg*.115+.028,y-.006,z),.003,.003,gray,shoe_w,'Player_Uniform',8)
    for y in [-.16,-.08,.025]:
        for dx in [-.031,.031]:
            ell('Rubber stud',(sg*.115+dx,y,.007),(.013,.014,.007),black,shoe_w,'Player_Uniform',10,6)
    # cricket batting pad: shaped shield with separate kneecap and articulated weights.
    # main pad lies on front (negative Y), lower leg. Rounded lobes follow shin.
    padw=rigid('LowerLeg.'+s)
    padsec=[(.115,sg*.115,-.074,.058,.030),(.15,sg*.115,-.081,.075,.036),(.23,sg*.115,-.084,.079,.036),(.34,sg*.109,-.089,.084,.040),(.45,sg*.109,-.09,.087,.044),(.51,sg*.109,-.087,.086,.043),(.535,sg*.109,-.081,.078,.033)]
    rings('Pad outer '+s,padsec,'z',28,[white],padw,'Equipment_Pads')
    for j,dx in enumerate([-.063,-.032,0,.032,.063]):
        loc=(sg*.109+dx,-.124+abs(dx)*.36,.334)
        ell('Vertical cane '+s,loc,(.016,.022,.183-abs(dx)*.32),white,padw,'Equipment_Pads',16,14)
    # knee wing top flap blends thigh at flexion
    ell('Knee cup '+s,(sg*.109,-.097,.535),(.091,.049,.067),white,lw,'Equipment_Pads',24,14)
    ell('Knee inset '+s,(sg*.109,-.136,.536),(.058,.012,.040),gray,lw,'Equipment_Pads',20,10)
    for z in [.22,.40]:
        rings('Pad strap '+s,[(z-.011,sg*.113,0,.078,.083),(z+.011,sg*.113,0,.079,.083)],'z',24,[gray],padw,'Equipment_Pads')
        box('Strap buckle',(sg*.113+sg*.078,.006,z),(.020,.031,.029),black,padw,'Equipment_Pads',.004)
# original team insignia and player number as actual mesh geometry, no trademarks.
def txt(name,body,loc,size,m,w,g,back=False):
    cu=bpy.data.curves.new(name,'FONT');cu.body=body;cu.align_x='CENTER';cu.align_y='CENTER';cu.size=size;cu.extrude=.00035
    o=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(pi/2,0,pi if back else 0)
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False)
    o.data.materials.append(M[m]);return skin_obj(o,w,g)
txt('Jersey front wordmark','STRIKE',(0,-.118,1.365),.046,white,torso_w,'Player_Uniform')
txt('Jersey front number','27',(0,-.113,1.222),.070,gold,torso_w,'Player_Uniform')
txt('Jersey player name','PLAYER',(0,.128,1.401),.038,white,torso_w,'Player_Uniform',True)
txt('Jersey back number','27',(0,.129,1.285),.110,white,torso_w,'Player_Uniform',True)
# helmet shell: sculpted dome with longer coverage at back, front open for face
hw=rigid('Head')
vs=[];fs=[];n=56;nr=16
for i in range(nr+1):
    for j in range(n):
        a=2*pi*j/n; end=1.47+.31*(sin(a)+1)/2
        theta=.015+(end-.015)*i/nr
        vs.append((.107*sin(theta)*cos(a),.012+.108*sin(theta)*sin(a),1.732+.113*cos(theta)))
for i in range(nr):
    for j in range(n):fs.append((i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j))
mesh('Helmet shell',vs,fs,[helmet],hw,'Equipment_Helmet')
# peak - brim curved from brow, slight protrusion; top and underside
vs=[];fs=[]
for iz in range(2):
    for ir in range(2):
        for j in range(25):
            a=pi+pi*j/24
            radius=.095 if ir==0 else .15
            vs.append((radius*cos(a),.013+radius*sin(a),1.750-.017*(ir)+.005*iz))
for j in range(24):
    fs.extend([(j,j+1,j+26,j+25),(50+j,75+j,76+j,51+j),(j,50+j,51+j,j+1),(25+j,26+j,76+j,75+j)])
fs.extend([(0,25,75,50),(24,74,99,49)])
mesh('Helmet visor',vs,fs,[helmet],hw,'Equipment_Helmet')
for sg in [-1,1]:
    ell('Ear guard',(sg*.100,.003,1.684),(.019,.043,.052),helmet,hw,'Equipment_Helmet',24,14)
    ell('Mount rivet',(sg*.119,-.009,1.702),(.004,.008,.008),steel,hw,'Equipment_Helmet',14,8)
# face grille cage bars
for z,rx,dep in [(1.685,.111,.133),(1.651,.108,.131),(1.622,.089,.110)]:
    pts=[(rx*cos(pi+pi*j/20),-.005+dep*sin(pi+pi*j/20),z+.012*abs(cos(pi+pi*j/20))) for j in range(21)]
    ribbon('Grille horizontal',pts,.0034,steel,hw,'Equipment_Helmet')
for dx in [-.068,.068]:
    ribbon('Grille support',[(dx,-.083,1.724),(dx,-.117,1.686),(dx*.91,-.114,1.646),(dx*.80,-.085,1.624)],.0034,steel,hw,'Equipment_Helmet')
for sg in [-1,1]:
    ribbon('Side grille stay',[(sg*.112,-.008,1.708),(sg*.105,-.024,1.647),(sg*.089,-.009,1.634)],.0038,steel,hw,'Equipment_Helmet')
# bat in right hand: handle centered inside palm, blade extends below (rest pose).
# sole prop mesh weights follow right hand; grip socket location documented.
bw=rigid('Hand.R')
bx=-.78;by=-.013;gripz=1.47
tube('Bat handle',(bx,by,1.535),(bx,by,1.225),.016,.017,black,bw,'Equipment_Bat',20)
for i in range(15):
    z=1.525-i*.017
    tube('Grip bands',(bx,by,z),(bx,by,z-.004),.0172,.0172,gray,bw,'Equipment_Bat',16)
# blade cross sections with bevel edges, full cricket bat angular back spine
vs=[];fs=[];idx=[]
for z,half,thick in [(1.24,.018,.017),(1.19,.041,.022),(1.12,.054,.028),(.99,.055,.030),(.79,.055,.035),(.59,.054,.028),(.556,.048,.020)]:
    vs += [(bx-half,by-.008,z),(bx-half+.008,by-.016,z),(bx+half-.008,by-.016,z),(bx+half,by-.008,z),(bx+half,by+.009,z),(bx,by+thick,z),(bx-half,by+.009,z)]
for k in range(6):
    for j in range(7):fs.append((k*7+j,k*7+(j+1)%7,(k+1)*7+(j+1)%7,(k+1)*7+j));idx.append(0)
fs+=[tuple(range(6,-1,-1)),tuple(range(42,49))];idx += [0,0]
mesh('Willow blade',vs,fs,[wood],bw,'Equipment_Bat',idx,False)
for dx in [-.037,-.014,.022,.040]:
    tube('Willow grain',(bx+dx,by-.0164,1.10),(bx+dx*.97,by-.0164,.60),.00065,.00065,wood2,bw,'Equipment_Bat',6)
box('Bat decal',(bx,by-.0167,1.09),(.076,.001,.095),navy,bw,'Equipment_Bat',.0005)
txt('Bat mark','S',(bx,by-.019,1.09),.065,gold,bw,'Equipment_Bat')
# Consolidate to 6 logical skinned meshes. All vertices were explicitly weighted.
bpy.ops.object.select_all(action='DESELECT')
final=[]
for g,objs in groups.items():
    for o in objs:o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0];bpy.ops.object.join()
    o=bpy.context.object;o.name=g;o.data.name=g+'_Mesh';o.select_set(False)
    # ensure one armature modifier
    for md in list(o.modifiers):
        if md.type=='ARMATURE':o.modifiers.remove(md)
    md=o.modifiers.new('Humanoid skin','ARMATURE');md.object=rig;md.use_deform_preserve_volume=True
    # object transforms standardized, triangulated at export (quad topology kept in source)
    o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.select_set(False)
    final.append(o)
# Fix normals across all disconnected surfaces
for o in final:
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
# deduplicate material slots and unused groups
for o in final:
    mats=list(o.data.materials); unique=list(dict.fromkeys(mats)); inds=[unique.index(mats[p.material_index]) for p in o.data.polygons]
    o.data.materials.clear()
    for m in unique:o.data.materials.append(m)
    for p,i in zip(o.data.polygons,inds):p.material_index=i
# exports
def select_model():
    bpy.ops.object.select_all(action='DESELECT')
    for o in [rig]+final:o.select_set(True)
    bpy.context.view_layer.objects.active=rig
select_model()
# Native blend source with T-pose skeleton. Source has editable combined meshes and material slots.
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Source'/'CricketBatsman.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Models'/'CricketBatsman.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=False,path_mode='AUTO',mesh_smooth_type='OFF')
bpy.ops.export_scene.gltf(filepath=str(out/'Models'/'CricketBatsman.glb'),export_format='GLB',use_selection=True,export_animations=False,export_apply=True)
stats={'height_m':round(max((o.matrix_world@v.co).z for o in final for v in o.data.vertices),3),'bone_count':len(rig.data.bones),'meshes':[]}
for o in final:
    o.data.calc_loop_triangles(); err=0
    for v in o.data.vertices:
        w=sum(g.weight for g in v.groups)
        if abs(w-1)>1e-4:err+=1
    stats['meshes'].append({'name':o.name,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'material_slots':len(o.data.materials),'invalid_weight_vertices':err})
stats['total_triangles']=sum(m['triangles'] for m in stats['meshes'])
(out/'Source'/'mesh_validation.json').write_text(json.dumps(stats,indent=2))
print('MODEL STATS',stats)
# Reduced geometry export for distant/mobile players, still with the full skeleton.
mobile=[]
for src in final:
    o=src.copy();o.data=src.data.copy();bpy.context.collection.objects.link(o);o.name=src.name+'_Mobile'
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    for md in list(o.modifiers):o.modifiers.remove(md)
    md=o.modifiers.new('Mobile reduction','DECIMATE');md.ratio=.43 if 'Uniform' not in o.name else .62
    bpy.ops.object.modifier_apply(modifier=md.name)
    # normalize all surviving weights; guard against zero-weight vertices.
    for v in o.data.vertices:
        assignments=[(g.group,g.weight) for g in v.groups if g.weight>1e-7]
        total=sum(w for _,w in assignments)
        if total:
            for gi,w in assignments:o.vertex_groups[gi].add([v.index],w/total,'REPLACE')
        else:
            vg=o.vertex_groups.get('Hips') or o.vertex_groups.new(name='Hips');vg.add([v.index],1,'REPLACE')
    md=o.modifiers.new('Humanoid skin','ARMATURE');md.object=rig;md.use_deform_preserve_volume=True
    o.data.calc_loop_triangles();mobile.append(o)
stats['mobile_triangles']=sum(len(o.data.loop_triangles) for o in mobile)
stats['mobile_meshes']=[{'name':o.name,'triangles':len(o.data.loop_triangles),'invalid_weight_vertices':sum(abs(sum(g.weight for g in v.groups)-1)>1e-4 for v in o.data.vertices)} for o in mobile]
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in mobile:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'Models'/'CricketBatsman_Mobile.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=False,path_mode='AUTO',mesh_smooth_type='OFF')
for o in mobile:bpy.data.objects.remove(o,do_unlink=True)
(out/'Source'/'mesh_validation.json').write_text(json.dumps(stats,indent=2))
print('FINAL STATS',stats,flush=True)
# Studio render: actual asset, not a concept. 3/4 natural standing pose plus T-pose front.
def set_pose_world(n,axis,angle):
    b=rig.pose.bones[n]; axis=Vector(axis)
    local=rig.data.bones[n].matrix_local.to_quaternion().inverted()@axis
    b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion(local,math.radians(angle))
def reset_pose():
    for b in rig.pose.bones:b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion()
def cam_at(loc,target,ortho):
    bpy.ops.object.camera_add(location=loc);c=bpy.context.object;c.rotation_euler=(Vector(target)-c.location).to_track_quat('-Z','Y').to_euler();c.data.type='ORTHO';c.data.ortho_scale=ortho;scene.camera=c;return c
def area(loc,power,size,color,target=(0,0,1)):
    bpy.ops.object.light_add(type='AREA',location=loc);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=color;l.rotation_euler=(Vector(target)-l.location).to_track_quat('-Z','Y').to_euler()
ground=mat('Studio floor',(.045,.061,.079),.82)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.005));bpy.context.object.data.materials.append(M[ground])
scene.world.color=(.28,.28,.28)
area((3,-4,5),650,4,(.86,.94,1));area((-3,-2,2.7),420,3,(1,.80,.65));area((0,3,4),650,3,(.56,.80,1))
scene.view_settings.view_transform='AgX'
scene.render.image_settings.file_format='PNG'
# T pose (camera straight forward)
cam_at((0,-6,.99),(0,0,.99),2.10)
scene.render.resolution_x=850;scene.render.resolution_y=850
scene.render.filepath=str(out/'Preview'/'Batsman_TPose.png');bpy.ops.render.render(write_still=True)
# lower arms and rotate bat away from leg, slightly bend elbow
reset_pose()
set_pose_world('UpperArm.L',(0,1,0),69);set_pose_world('UpperArm.R',(0,1,0),-40)
set_pose_world('LowerArm.L',(0,1,0),7);set_pose_world('LowerArm.R',(0,1,0),-8)
set_pose_world('Hand.R',(0,1,0),32)
for fn in fingers:
    for i,a in enumerate([-35,-44,-30],1):set_pose_world(fn+str(i)+'.R',(0,1,0),a)
# bat rotates with hand resulting extended across ground; orient toward camera instead 
# use hand local additional rotation; keep simple demo stance
bpy.context.view_layer.update()
cam_at((3.0,-6,2.05),(0,0,.95),2.12)
scene.render.resolution_x=800;scene.render.resolution_y=1050
scene.render.filepath=str(out/'Preview'/'Batsman_Studio.png');bpy.ops.render.render(write_still=True)
