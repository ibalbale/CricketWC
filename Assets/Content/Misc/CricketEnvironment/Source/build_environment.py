"""Original modular cricket venue generator. Blender 4.3+. Meters, Z up, pitch along Y.
Run: blender -b -t 8 --python build_environment.py -- --out /path/CricketEnvironment
No purchased or borrowed models or artwork."""
import bpy, math, sys, json, csv, os
import numpy as np
from math import pi,sin,cos,sqrt
from mathutils import Vector
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
out=Path(args[args.index('--out')+1]).resolve() if '--out' in args else Path(__file__).resolve().parents[1]
for sub in ['Models','Textures','Source','Preview','Unity']:(out/sub).mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene;scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
M={}; objects={}; rng=np.random.default_rng(27)
def material(n,c,rough=.65,metal=0):
    m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
    M[n]=m;return n
def texture(n,base,kind,size=512):
    # Procedurally authored, seamless repeating albedo. Noise is periodic in texture coordinates.
    x,y=np.meshgrid(np.arange(size)/size,np.arange(size)/size)
    # Seamless fractal noise: independent random values, periodically interpolated.
    # Avoid visibly repeating sine-wave/checker textures at ground-level camera angles.
    def periodic(n,m):
        grid=rng.normal(0,1,(m,n))
        xx=x*n;yy=y*m;i=np.floor(xx).astype(int);j=np.floor(yy).astype(int)
        u=xx-i;v=yy-j;u=u*u*(3-2*u);v=v*v*(3-2*v)
        return (grid[j%m,i%n]*(1-u)*(1-v)+grid[j%m,(i+1)%n]*u*(1-v)+grid[(j+1)%m,i%n]*(1-u)*v+grid[(j+1)%m,(i+1)%n]*u*v)
    if n=='Wicket_Willow':
        low=.025*periodic(4,20)+.040*periodic(30,5)+.018*periodic(80,10)
        grain=rng.normal(0,.012,(size,size))
    elif kind=='grass':
        low=.016*periodic(4,4)+.016*periodic(15,15)+.012*periodic(51,51)
        grain=.022*periodic(177,85)+rng.normal(0,.035,(size,size))
    else:
        low=.055*periodic(4,5)+.028*periodic(17,17)+.018*periodic(81,67)
        grain=rng.normal(0,.032,(size,size))
    val=np.clip(np.array(base)[None,None,:]*(1+low[:,:,None]*2+grain[:,:,None]*2),0,1)
    rgba=np.ones((size,size,4),dtype=np.float32);rgba[:,:,:3]=val
    im=bpy.data.images.new(n,width=size,height=size,alpha=True);im.colorspace_settings.name='sRGB';im.pixels.foreach_set(rgba.flatten());im.update()
    # Set PNG file via save; pack into blend. Relative references in native source.
    im.filepath_raw=str(out/'Textures'/(n+'.png'));im.file_format='PNG';im.save();im.pack()
    m=M[n];node=m.node_tree.nodes.new('ShaderNodeTexImage');node.image=im;node.extension='REPEAT';m.node_tree.links.new(node.outputs['Color'],m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
    return n
grassA=material('Grass_Light',(.15,.35,.08),.9)
grassB=material('Grass_Dark',(.105,.27,.055),.91)
texture(grassA,(.26,.49,.14),'grass');texture(grassB,(.205,.41,.106),'grass')
clay=material('Pitch_Dry_Turf',(.52,.36,.16),.91);texture(clay,(.54,.43,.25),'soil',768)
square=material('Prepared_Square',(.34,.38,.12),.9);texture(square,(.36,.43,.19),'grass')
chalk=material('Crease_White',(.91,.91,.86),.85)
ropewhite=material('Boundary_Rope_White',(.89,.92,.89),.68)
ropegold=material('Boundary_Rope_Gold',(.88,.49,.053),.6)
earth=material('Ground_Edge',(.10,.13,.072),.95)
concrete=material('Concrete_Warm',(.37,.40,.415),.87)
concrete2=material('Concrete_Dark',(.16,.19,.21),.8)
walk=material('Concourse',(.26,.30,.32),.83)
navy=material('Strike_Midnight',(.012,.036,.075),.52)
teal=material('Strike_Teal',(.01,.27,.26),.51)
jade=material('Strike_Jade',(.025,.43,.37),.5)
gold=material('Strike_Gold',(.92,.49,.055),.43)
roof=material('Roof_Aluminum',(.65,.77,.80),.47,.28)
roofdark=material('Roof_Shadow',(.22,.31,.36),.53,.20)
steel=material('Structural_Steel',(.19,.25,.31),.4,.55)
glass=material('Facade_Glass',(.035,.14,.18),.24,.4)
black=material('Scoreboard_Black',(.012,.021,.027),.55)
screen=material('LED_Screen',(.012,.055,.073),.40)
lightmat=material('Floodlight_Lens',(.88,.93,.91),.22,.15)
p=bpy.data.materials[lightmat].node_tree.nodes.get('Principled BSDF');p.inputs['Emission Color'].default_value=(.65,.8,1,1);p.inputs['Emission Strength'].default_value=.5
willow=material('Wicket_Willow',(.67,.43,.20),.53);texture(willow,(.72,.55,.33),'soil',256)
blackrubber=material('Bench_Rubber',(.027,.032,.038),.7)
class Builder:
    def __init__(self):self.v=[];self.f=[];self.mi=[];self.uv=[];self.mats=[]
    def add(self,verts,faces,m,uvmode='world',uvscale=2.0,uvcoords=None):
        off=len(self.v);self.v.extend([tuple(v) for v in verts])
        if m not in self.mats:self.mats.append(m)
        for face in faces:
            self.f.append(tuple(i+off for i in face));self.mi.append(self.mats.index(m))
            if uvcoords is not None:self.uv.append([uvcoords[i] for i in face])
            else:self.uv.append([(verts[i][0]/uvscale,verts[i][1]/uvscale) if uvmode=='world' else (verts[i][0]/uvscale,verts[i][2]/uvscale) for i in face])
    def quad(self,vs,m,uvscale=2):self.add(vs,[(0,1,2,3)],m,uvscale=uvscale)
    def box(self,loc,dim,m,a=0):
        x,y,z=loc;dx,dy,dz=[d/2 for d in dim]; c=cos(a);s=sin(a)
        vs=[(x+c*i-s*j,y+s*i+c*j,z+k) for k in [-dz,dz] for j in [-dy,dy] for i in [-dx,dx]]
        self.add(vs,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)],m)
    def tube(self,A,B,r,m,n=8,r2=None):
        A,B=Vector(A),Vector(B);d=B-A
        if d.length<1e-7:return
        d.normalize();u=d.cross(Vector((0,0,1)))
        if u.length<.01:u=d.cross(Vector((0,1,0)))
        u.normalize();v=d.cross(u);rr=r if r2 is None else r2
        verts=[tuple(p+rad*(u*cos(2*pi*j/n)+v*sin(2*pi*j/n))) for p,rad in [(A,r),(B,rr)] for j in range(n)]
        faces=[(j,(j+1)%n,(j+1)%n+n,j+n) for j in range(n)]+[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
        self.add(verts,faces,m)
    def obj(self,name,group,smooth=False):
        mesh=bpy.data.meshes.new(name+'_Mesh');mesh.from_pydata(self.v,[],self.f);mesh.update()
        o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
        for name_ in self.mats:mesh.materials.append(M[name_])
        uvl=mesh.uv_layers.new(name='UVMap')
        for i,p in enumerate(mesh.polygons):
            p.material_index=self.mi[i];p.use_smooth=smooth
            for k,L in enumerate(p.loop_indices):uvl.data[L].uv=self.uv[i][k]
        objects.setdefault(group,[]).append(o);return o
def text_obj(name,body,loc,size,mat,group,rotation=(0,0,0)):
    cu=bpy.data.curves.new(name,'FONT');cu.body=body;cu.align_x='CENTER';cu.align_y='CENTER';cu.size=size;cu.extrude=.005
    o=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=rotation;o.data.materials.append(M[mat])
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.convert(target='MESH');o.select_set(False);objects.setdefault(group,[]).append(o);return o
def p_ell(t,rx,ry,z=0):return (rx*cos(t),ry*sin(t),z)
def ring(builder,rx1,ry1,rx2,ry2,z1,z2,t0,t1,n,m):
    for j in range(n):
        a=t0+(t1-t0)*j/n;b=t0+(t1-t0)*(j+1)/n
        builder.quad([p_ell(a,rx1,ry1,z1),p_ell(a,rx2,ry2,z2),p_ell(b,rx2,ry2,z2),p_ell(b,rx1,ry1,z1)],m)
def arc_wall(builder,rx,ry,z0,z1,a,b,n,m):ring(builder,rx,ry,rx,ry,z0,z1,a,b,n,m)
# ---------- GROUND: continuous stripe strips cut exactly to ellipse ----------
RX,RY=79.,75.; BRX,BRY=70.,65.; PITCH=20.1168; PW=3.048; HALF=PITCH/2
g=Builder()
N=256
# angular slicing at y values, using shared x extents. Mesh surface at z=0.
for i in range(50):
    a=-pi/2+pi*i/50;b=-pi/2+pi*(i+1)/50
    verts=[]
    for j in range(9):
        t=a+(b-a)*j/8;y=RY*sin(t);x=RX*cos(t)
        verts.extend([(-x,y,0),(x,y,0)])
    fs=[(2*j,2*j+1,2*j+3,2*j+2) for j in range(8)]
    g.add(verts,fs,grassA if i%2 else grassB,uvscale=3)
g.obj('Outfield_Grass','Ground')
rim=Builder();arc_wall(rim,RX,RY,-.30,0,0,2*pi,256,earth);rim.obj('Outfield_Edge','Ground')
# stable separate square visually below pitch; markings on top, no colliders needed for overlay.
p=Builder();p.quad([(-6.2,-13.5,.003),(6.2,-13.5,.003),(6.2,13.5,.003),(-6.2,13.5,.003)],square,uvscale=4);p.obj('Prepared_Cricket_Square','Pitch')
p=Builder();p.quad([(-PW/2,-13.1,.008),(PW/2,-13.1,.008),(PW/2,13.1,.008),(-PW/2,13.1,.008)],clay,uvscale=3);p.obj('Pitch_Dry_Surface','Pitch')
# narrow unused adjoining practice strips, distinct from central match pitch
p=Builder()
for x in [-3.65,3.65]:
    p.quad([(x-1.35,-12.55,.006),(x+1.35,-12.55,.006),(x+1.35,12.55,.006),(x-1.35,12.55,.006)],square,uvscale=3)
p.obj('Adjacent_Pitches','Pitch')
# legal line is back edge of white line. Paint extends toward center of pitch.
p=Builder();z=.012;w=.052;bow=2.6416;pop=1.2192;ret=1.3208
def rect(x0,x1,y0,y1,z=.012):p.quad([(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)],chalk)
for sign in [-1,1]:
    y=sign*HALF;yy=sign*(HALF-pop)
    rect(-bow/2,bow/2,min(y,y-sign*w),max(y,y-sign*w))
    rect(-1.8288,1.8288,min(yy,yy-sign*w),max(yy,yy-sign*w))
    for x in [-ret,ret]:
        # inside edge is line; paint extends away from center.
        x2=x+math.copysign(w,x)
        back=yy+sign*2.4384
        rect(min(x,x2),max(x,x2),min(yy,back),max(yy,back))
p.obj('Painted_Creases','Pitch')
# dotted 30-yard fielding restriction marking centered at the wickets.
# Stroke is optional and separate.
p=Builder();rad=27.432
pts=[]
for j in range(30):
    a=pi*j/29;pts.append((rad*cos(a),HALF+rad*sin(a)))
for j in range(19):pts.append((-rad,HALF-(2*HALF)*(j+1)/20))
for j in range(30):
    a=pi+pi*j/29;pts.append((rad*cos(a),-HALF+rad*sin(a)))
for j in range(19):pts.append((rad,-HALF+(2*HALF)*(j+1)/20))
for x,y in pts:
    verts=[(x,y,.005)]+[(x+.105*cos(2*pi*j/10),y+.105*sin(2*pi*j/10),.005) for j in range(10)]
    p.add(verts,[(0,j+1,(j+1)%10+1) for j in range(10)],chalk)
p.obj('Fielding_Circle_Dots','Ground')
# boundary rope: inner edge at nominal ellipse radii, center at radius + .055.
p=Builder();n=360;q=10;rr=.055;vs=[]
for i in range(n):
    t=2*pi*i/n;x=(BRX+rr)*cos(t);y=(BRY+rr)*sin(t);u=Vector((cos(t)/BRX,sin(t)/BRY,0)).normalized()
    for j in range(q):
        a=2*pi*j/q;vs.append((x+rr*cos(a)*u.x,y+rr*cos(a)*u.y,rr+rr*sin(a)))
for i in range(n):
    for j in range(q):
        face=[i*q+j,((i+1)%n)*q+j,((i+1)%n)*q+(j+1)%q,i*q+(j+1)%q]
        p.add([vs[k] for k in face],[(0,1,2,3)],ropegold if i%15 in [0,1] else ropewhite)
p.obj('Boundary_Rope','Boundary',True)
# ---------- WICKETS: all five bodies separate, origins suitable for colliders ----------
wicket_width=.2286;diam=.0368;radius=diam/2;spacing=(wicket_width-diam)/2;height=.7112
def stump(name,x):
    b=Builder();secs=[(0,radius*.90),(.009,radius),(.690,radius),(.706,radius),(.7112,radius*.88)]
    n=24;verts=[]
    for k,(z,r) in enumerate(secs):
        for j in range(n):
            a=2*pi*j/n;dy=r*sin(a);zz=z
            if k==len(secs)-1:zz-=.006*(1-abs(dy)/r)
            verts.append((r*cos(a),dy,zz))
    faces=[(k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j) for k in range(len(secs)-1) for j in range(n)]
    faces.extend([tuple(range(n-1,-1,-1)),tuple(range((len(secs)-1)*n,len(secs)*n))])
    uv=[(.5+math.atan2(v[1],v[0])/(2*pi),v[2]/.71) for v in verts]
    b.add(verts,faces,willow,uvcoords=uv);o=b.obj(name,'Wicket',True);o.location.x=x;return o
for n,x in [('Stump_Left',-spacing),('Stump_Middle',0),('Stump_Right',spacing)]:stump(n,x)
def bail(name,x):
    b=Builder();secs=[(-.05475,.0045),(-.033,.0045),(-.027,.0075),(.027,.0075),(.033,.0045),(.05475,.0045)]
    n=14;verts=[(a,r*cos(2*pi*j/n),r*sin(2*pi*j/n)) for a,r in secs for j in range(n)]
    f=[(k*n+j,k*n+(j+1)%n,(k+1)*n+(j+1)%n,(k+1)*n+j) for k in range(len(secs)-1) for j in range(n)]
    f.extend([tuple(range(n-1,-1,-1)),tuple(range((len(secs)-1)*n,len(secs)*n))]);b.add(verts,f,willow,uvcoords=[((v[0]+.055)/.11,(math.atan2(v[2],v[1])/(2*pi)+.5)) for v in verts])
    o=b.obj(name,'Wicket',True);o.location=(x,0,.714);return o
bail('Bail_Left',-.05475);bail('Bail_Right',.05475)
# ---------- STADIUM: sixteen modular sectors, two-tier grandstands ----------
# radii relative to pitch - inner wall behind ground, stand x/y ellipses.
SX,SY=81.5,77.5; SECTORS=16; steps=2*pi/SECTORS
def point(t,offset,z=0):return p_ell(t,SX+offset,SY+offset,z)
def arc(b,o1,o2,z1,z2,a,c,m,n=16,flip=False):
    ring(b,SX+o1,SY+o1,SX+o2,SY+o2,z1,z2,a,c,n,m)
    if flip:
        for i in range(len(b.f)-n,len(b.f)):b.f[i]=tuple(reversed(b.f[i]));b.uv[i]=list(reversed(b.uv[i]))
terr=Builder();rail=Builder();fac=Builder();seats=Builder();seatmobile=Builder();canopy=Builder();steelb=Builder();signs=Builder();ancillary=Builder()
# continuous concourse and outside plinth
arc(terr,-2,30.2,-.008,-.008,0,2*pi,walk,256)
arc(terr,-1.8,0,0,0,0,2*pi,concrete,256)
arc(terr,0,0,0,1.2,0,2*pi,concrete2,256)
# perimeter wall, lower front rail, ad ring
arc(fac,0,0,0,1.05,0,2*pi,navy,256)
arc(fac,.03,.03,1.05,1.16,0,2*pi,gold,256)
arc(fac,28,28,0,11.3,0,2*pi,concrete2,256,True)
arc(fac,28.05,28.05,4.4,9.2,0,2*pi,glass,256,True)
arc(fac,28.12,28.12,9.25,9.65,0,2*pi,teal,256,True)
# lower tier 10 rows, upper 10, designed aisles between sections
anchors=[]
def seat(b,t,offset,z,m,width=.48):
    # tangent width; front toward center. low-poly solid seat pan and reclined back.
    P=Vector(point(t,offset,z))
    tangent=Vector((sin(t),-cos(t),0)); outward=Vector((cos(t),sin(t),0))
    def q(x,y,h):return tuple(P+tangent*x+outward*y+Vector((0,0,h)))
    w=width/2
    # pan (top, bottom and front/sides); back sloped with solid thickness.
    verts=[q(-w,-.21,.10),q(w,-.21,.10),q(w,.16,.12),q(-w,.16,.12),q(-w,-.21,.02),q(w,-.21,.02),q(w,.16,.04),q(-w,.16,.04)]
    b.add(verts,[(0,1,2,3),(0,4,5,1),(0,3,7,4),(1,5,6,2),(4,7,6,5)],m)
    verts=[q(-w,.13,.12),q(w,.13,.12),q(w,.23,.51),q(-w,.23,.51),q(-w,.21,.12),q(w,.21,.12),q(w,.31,.51),q(-w,.31,.51)]
    b.add(verts,[(0,1,2,3),(4,7,6,5),(3,2,6,7),(0,3,7,4),(1,5,6,2)],m)
for s in range(SECTORS):
    seats=Builder()
    a=s*steps;c=(s+1)*steps;lo=a+.009;hi=c-.009
    # lower bank, rows .88m deep .43m risers
    for tier,rows,origin,start,depth,rise in [(0,10,1.0,1.25,.90,.46),(1,10,13.2,7.65,1.00,.56)]:
        for r in range(rows):
            o=origin+r*depth;z=start+r*rise
            arc(terr,o,o+depth,z,z,a,c,concrete,18)
            arc(terr,o,o,z-rise,z,a,c,concrete2,18)
            # mobile row has simple sloped continuous seat bars segmented by aisle.
            mat=navy if (s+r//3)%4==0 else (teal if (s+r//3)%3==0 else jade)
            if r in [2,7]:mat=gold if s%4==0 else mat
            arc(seatmobile,o+.25,o+.68,z+.12,z+.12,lo,hi,mat,12)
            arc(seatmobile,o+.68,o+.77,z+.12,z+.49,lo,hi,mat,12)
            arc(seatmobile,o+.77,o+.80,z+.49,z+.11,lo,hi,mat,12)
            # individual seats, each with separate seat anchor for crowd instancing
            radiusavg=(SX+SY)/2+o;count=max(2,int((hi-lo)*radiusavg/.64))
            for j in range(count):
                t=lo+(hi-lo)*(j+.5)/count
                color=mat if (j+s+r)%17 else (navy if mat!=navy else teal)
                seat(seats,t,o+.45,z,color)
                x,y,zz=point(t,o+.45,z+.14);anchors.append([tier,s,r,j,round(x,4),round(zz,4),round(-y,4),round(math.degrees(math.atan2(-x,y)),3)])
        end=origin+rows*depth;zend=start+(rows-1)*rise
        arc(terr,end,end+1.5,zend,zend,a,c,walk,18)
        arc(fac,end+1.5,end+1.5,zend,zend+.92,a,c,navy,18)
        arc(fac,end+1.51,end+1.51,zend+.88,zend+1.0,a,c,gold,18)
    # raised middle concourse and access gap/tunnel facades
    arc(terr,11,13.2,6.6,6.6,a,c,walk,18)
    arc(fac,11.2,11.2,5.75,6.6,a,c,concrete2,18)
    arc(fac,12.9,12.9,6.6,7.65,a,c,navy,18)
    # columns framing each section and pedestrian stair spine
    for t in [a,c]:
        p0=point(t,27.8,0);p1=point(t,27.8,16.1)
        steelb.tube(p0,p1,.30,steel,8)
        steelb.tube(point(t,25.8,11),point(t,22.3,17.1),.17,steel,8)
        # railing posts at each row aisle edge
        for o,z in [(1.5,1.27),(4.6,2.85),(7.9,4.55),(14,7.7),(18,10),(22,12.8)]:
            rail.tube(point(t+.004,o,z),point(t+.004,o,z+.87),.045,steel,6)
        for ob,zb,oe,ze in [(1.5,1.27,9.5,5.41),(14,7.7,22.6,12.8)]:
            rail.tube(point(t+.004,ob,zb+.87),point(t+.004,oe,ze+.87),.055,steel,8)
    # sweeping roof canopy, elevated inner edge with three rib bands
    # each roof segment has a slight radial rise, and narrow gap to adjacent canopy.
    if s not in [0,8]:
        r0,r1,r2=17.3,23.2,29.1
        roofa=a+.004;roofb=c-.004
        arc(canopy,r0,r1,16.05,18.15,roofa,roofb,roof,18)
        arc(canopy,r1,r2,18.15,17.6,roofa,roofb,roof,18)
        arc(canopy,r0,r0,15.77,16.05,roofa,roofb,teal,18)
        arc(canopy,r2,r2,17.30,17.6,roofa,roofb,roofdark,18,True)
        arc(canopy,r0,r1,15.77,17.87,roofa,roofb,roofdark,18,True)
        arc(canopy,r1,r2,17.87,17.30,roofa,roofb,roofdark,18,True)
        for t in [roofa,(a+c)/2,roofb]:
            P=[point(t,r0,15.77),point(t,r1,17.87),point(t,r2,17.30)]
            for x,y in zip(P,P[1:]):steelb.tube(x,y,.15,steel,8)
            steelb.tube(point(t,27.7,10.4),point(t,23.2,17.9),.20,steel,8)
    # repeating facade panels, exterior buttresses and gates
    tc=(a+c)/2;px,py,_=point(tc,28.4);ang=tc+pi/2
    fac.box((px,py,1.85),(4.8,1.15,3.7),teal,ang)
    fac.box((px,py,1.60),(3.4,1.2,3.0),black,ang)
    # scoreboard screen space / gate marker visible from outside not required for gameplay.
    # fieldside vomitory tunnel mouth: dark portal in lower tier wall, shallow real opening visual.
    px,py,_=point(tc,0);fac.box((px,py,.66),(3.1,.38,1.27),black,tc+pi/2)
    fac.box((px,py,1.31),(3.2,.45,.18),gold,tc+pi/2)
    seats.obj('Stadium_Individual_Seats_Sector_%02d'%(s+1),'Stadium')
# exterior bands and coping
for o,z0,z1,m in [(28.14,10.1,10.5,gold),(28.18,11.3,11.7,navy),(28.28,0,.28,concrete),(28.16,4.30,4.52,steel)]:
    arc(fac,o,o,z0,z1,0,2*pi,m,256,True)
# glass hospitality lounge along east and west upper deck, seated beneath scoreboard
for t in [0,pi]:
    a=t-.19;c=t+.19
    arc(fac,24,24,12.7,15.8,a,c,glass,18)
    arc(fac,23.8,28.0,15.8,15.8,a,c,roof,18)
    arc(fac,24,28,12.65,12.65,a,c,concrete,18)
    for j in range(11):
        q=a+(c-a)*j/10;steelb.tube(point(q,24,12.7),point(q,24,15.8),.075,steel,6)
# front advertising board ring, separate mesh, at safe distance outside rope
ads=Builder()
for j in range(96):
    t=(j+.5)*2*pi/96;rx,ry=76.1,71.1;x,y,_=p_ell(t,rx,ry)
    ads.box((x,y,.43),(min(5.0,(rx+ry)*pi/96-.25),.16,.86),navy if j%5 else teal,t+pi/2)
    ads.box((x-.10*cos(t),y-.10*sin(t),.79),(min(4.98,(rx+ry)*pi/96-.28),.025,.065),gold,t+pi/2)
    if j%8==0:
        # Text local normal faces inward; rotate about Z to align local -Y with inward direction.
        text_obj('Board_Brand_%02d'%j,'STRIKE' if j%16==0 else 'T20', (x-.095*cos(t),y-.095*sin(t),.42),.37,chalk,'Stadium',(pi/2,0,t-pi/2))
ads.obj('Perimeter_Advertising','Stadium')
# light towers at four quadrant angles: tapered monopoles, triangular arms, panels
for t in [pi/4,3*pi/4,5*pi/4,7*pi/4]:
    cx,cy,_=point(t,29.5);o=Vector((cx,cy,0));tan=Vector((-sin(t),cos(t),0));inward=Vector((-cos(t),-sin(t),0))
    steelb.tube(o,o+Vector((0,0,31)),.46,steel,12,.23)
    for dx in [-2.6,2.6]:
        steelb.tube(o+Vector((0,0,27.5)),o+tan*dx+Vector((0,0,31.8)),.15,steel,8)
    steelb.tube(o-tan*3.6+Vector((0,0,32)),o+tan*3.6+Vector((0,0,32)),.20,steel,8)
    for i in range(7):
        for k in range(3):
            P=o+tan*((i-3)*.95)+Vector((0,0,31+k*.77))
            ancillary.box(tuple(P),(.85,.41,.68),steel,t+pi/2)
            L=P+inward*.23;ancillary.box(tuple(L),(.74,.045,.55),lightmat,t+pi/2)
# Scoreboards oriented inward on both long sides (east, west).
for t in [0,pi]:
    x,y,z=point(t,20,16.3);ang=t+pi/2
    ancillary.box((x,y,18.05),(13.4,.65,5.7),navy,ang)
    dx,dy=-cos(t),-sin(t)
    ancillary.box((x+dx*.36,y+dy*.36,18.0),(12.7,.05,4.95),screen,ang)
    # keep scoreboard replaceable panel geometry and modest fictional venue branding
    text_obj('Scoreboard_Header','STRIKE PARK',(x+dx*.41,y+dy*.41,19.6),1.05,chalk,'Stadium',(pi/2,0,t-pi/2))
    text_obj('Scoreboard_Display','T20  |  MATCH SCORE',(x+dx*.41,y+dy*.41,17.65),.62,gold,'Stadium',(pi/2,0,t-pi/2))
    for q in [-.065,.065]:steelb.tube(point(t+q,20,12),point(t+q,20,16),.25,steel,8)
# sight screens behind both wickets, outside boundary.
for sign in [-1,1]:
    y=sign*70.7
    ancillary.box((0,y,2.9),(9.8,.20,5.8),black,0)
    for x in [-4.5,0,4.5]:steelb.tube((x,y,.15),(x,y,6),.075,steel,8)
# two small team dugouts at sidelines, benches + roofs.
for sign in [-1,1]:
    x=sign*76.9;y=-13.
    ancillary.box((x,y,.15),(2.0,8.0,.3),walk)
    ancillary.box((x,y,2.65),(2.25,8.25,.22),teal)
    ancillary.box((x+sign*.95,y,1.27),(.15,8,2.4),navy)
    ancillary.box((x+sign*.38,y,.55),(.62,7.45,.20),gold)
    for yy in [y-3.9,y+3.9]:steelb.tube((x-sign*.93,yy,.3),(x-sign*.93,yy,2.6),.06,steel,6)
# build logical stadium mesh groups
terr.obj('Grandstand_Terraces','Stadium');fac.obj('Stadium_Facade_and_Concourse','Stadium')
seatmobile.obj('Stadium_Mobile_Seat_Bands','MobileSeats')
rail.obj('Aisle_Handrails','Stadium');canopy.obj('Roof_Canopies','Stadium');steelb.obj('Structural_Steel_and_Floodlight_Masts','Stadium')
ancillary.obj('Screens_Lights_and_Dugouts','Stadium')
# Unity positions are x,z,-y because FBX exports -Z forward/Y up.
with (out/'Unity'/'CrowdSeatAnchors.csv').open('w',newline='') as f:
    w=csv.writer(f);w.writerow(['tier','section','row','seat','unity_x','unity_y','unity_z','unity_yaw_degrees_face_center']);w.writerows(anchors)
layout={'units':'meters','unity_coordinate_convention':'X horizontal / Y up / Z along pitch',
 'pitch':{'length_between_wickets':PITCH,'width':PW,'popping_crease_offset':1.2192,'wicket_a':[0,.008,-HALF],'wicket_b':[0,.008,HALF]},
 'boundary':{'shape':'ellipse','center':[0,0,0],'inner_radius_x':BRX,'inner_radius_z':BRY,'rope_radius':rr},
 'ground':{'radius_x':RX,'radius_z':RY,'playing_surface_y':0},'stadium':{'sections':SECTORS,'individual_seats':len(anchors),'design':'Fictional STRIKE PARK'}}
(out/'Unity'/'VenueLayout.json').write_text(json.dumps(layout,indent=2))
# normals correct, material slots and object origins retained.
# meshes with manually wound surfaces have top normals; recalc closed components and leave open planes as constructed.
for o in list(objects.get('Wicket',[])):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False)
# object organization as collections (makes source practical)
for group,arr in objects.items():
    col=bpy.data.collections.new(group);scene.collection.children.link(col)
    for o in arr:
        for prev in list(o.users_collection):prev.objects.unlink(o)
        col.objects.link(o)
# export individual and assembled assets
def export(name,arr,glb=False):
    bpy.ops.object.select_all(action='DESELECT')
    for o in arr:o.hide_set(False);o.hide_viewport=False;o.select_set(True)
    bpy.context.view_layer.objects.active=arr[0]
    if glb:bpy.ops.export_scene.gltf(filepath=str(out/'Models'/(name+'.glb')),export_format='GLB',use_selection=True,export_animations=False,export_apply=True)
    else:bpy.ops.export_scene.fbx(filepath=str(out/'Models'/(name+'.fbx')),use_selection=True,object_types={'MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,mesh_smooth_type='OFF',path_mode='COPY',embed_textures=True)
    print('EXPORTED',name,flush=True)
for group in ['Wicket','Pitch','Ground','Boundary','Stadium']:export('Cricket'+group,objects[group])
mobile=[o for o in objects['Stadium'] if not o.name.startswith('Stadium_Individual_Seats')]+objects['MobileSeats']
export('CricketStadium_Mobile',mobile)
# create assembly: retain local wicket pivots for both ends
wickets=[]
for sign,endname in [(1,'North'),(-1,'South')]:
    col=bpy.data.collections.new('Wicket_'+endname);scene.collection.children.link(col)
    for src in objects['Wicket']:
        o=src.copy();o.data=src.data;o.name=endname+'_'+src.name;o.location.y=sign*HALF;o.location.z+=.008;col.objects.link(o);wickets.append(o)
assembly=objects['Ground']+objects['Pitch']+objects['Boundary']+objects['Stadium']+wickets
assembly_mobile=objects['Ground']+objects['Pitch']+objects['Boundary']+mobile+wickets
export('CricketVenue_Complete',assembly);export('CricketVenue_Mobile',assembly_mobile)
export('CricketVenue_Complete',assembly,True)
# source: hide template wicket at center and mobile seats; save PC version view.
for o in objects['Wicket']+objects['MobileSeats']:o.hide_set(True);o.hide_render=True
bpy.ops.object.select_all(action='DESELECT')
for o in objects['Stadium']:o.select_set(False)
for screen_ in bpy.data.screens:
    for ar in screen_.areas:
        if ar.type=='VIEW_3D':
            sp=ar.spaces.active;sp.region_3d.view_distance=275;sp.region_3d.view_location=(0,0,0);sp.shading.color_type='MATERIAL'
# save native source with textures packed
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Source'/'CricketVenue.blend'))
def count(arr):
    n=0
    for o in arr:o.data.calc_loop_triangles();n+=len(o.data.loop_triangles)
    return n
stats={key:{'objects':len(arr),'triangles':count(arr)} for key,arr in objects.items()}
stats.update({'Complete':{'objects':len(assembly),'triangles':count(assembly)},'Mobile':{'objects':len(assembly_mobile),'triangles':count(assembly_mobile)},'StadiumMobile':{'objects':len(mobile),'triangles':count(mobile)},'seat_anchors':len(anchors)})
(out/'Source'/'mesh_statistics.json').write_text(json.dumps(stats,indent=2));print('STATISTICS',stats,flush=True)
# -------- render actual assets --------
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False
scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
scene.world.use_nodes=True;bg=scene.world.node_tree.nodes.get('Background');bg.inputs[0].default_value=(.29,.43,.62,1);bg.inputs[1].default_value=.55
bpy.ops.object.light_add(type='SUN',location=(0,0,100));sun=bpy.context.object;sun.rotation_euler=(math.radians(28),math.radians(-29),math.radians(-30));sun.data.energy=2.9;sun.data.angle=.10
# oversized floor beyond stadium gives uncluttered model-view studio shadow.
base=Builder();base.quad([(-400,-400,-.31),(400,-400,-.31),(400,400,-.31),(-400,400,-.31)],walk)
o=base.obj('Preview_Floor','Preview')
def camera(loc,target,ortho=None,lens=48):
    bpy.ops.object.camera_add(location=loc);o=bpy.context.object;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
    if ortho:o.data.type='ORTHO';o.data.ortho_scale=ortho
    else:o.data.lens=lens
    scene.camera=o
def render(name,x,y):
    scene.render.resolution_x=x;scene.render.resolution_y=y;scene.render.resolution_percentage=100
    scene.render.filepath=str(out/'Preview'/name);bpy.ops.render.render(write_still=True)
camera((174,-205,178),(0,0,4),252)
render('Stadium_Aerial.png',1300,1050)
camera((24,-32,8.6),(0,8,5.0),None,32)
render('Stadium_Field_View.png',1300,760)
# closeup actual pitch and wickets: crop in camera from front of crease, stadium in back.
camera((2.7,-13.6,1.65),(0,-9.1,.65),None,45)
render('Wicket_and_Crease.png',1000,850)
