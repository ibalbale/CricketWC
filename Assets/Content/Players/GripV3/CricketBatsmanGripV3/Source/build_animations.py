"""Original keyframed animation pack for the exact STRIKE CricketBatsman rig.
Blender 4.3+. Not motion-capture. No external assets. 
Run: blender -b -t 8 --python build_animations.py -- --model /path/CricketBatsman.blend --out /path/CricketBatsmanAnimations
All animation is baked to FK transforms. Analytic two-bone IK is used during authoring.
"""
import bpy, math, sys, json, csv, copy
from mathutils import Vector, Quaternion, Matrix
from math import pi, sin, cos, sqrt
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
out=Path(args[args.index('--out')+1]).resolve() if '--out' in args else Path(__file__).resolve().parents[1]
model=Path(args[args.index('--model')+1]) if '--model' in args else out.parent/'CricketBatsman/Source/CricketBatsman.blend'
for sub in ['Clips','Source','Preview','Unity','Models']:(out/sub).mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(model))
rig=bpy.data.objects['Batsman_Rig'];scene=bpy.context.scene
scene.render.fps=30;scene.render.fps_base=1;scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.preferences.filepaths.save_version=0
rig.animation_data_create()
for action in list(bpy.data.actions):bpy.data.actions.remove(action)
# Preserve original 52 human bones and replace hand/glove geometry.
sys.path.insert(0,str(Path(__file__).resolve().parent))
from build_gloves import remake_gloves
gloves=remake_gloves(rig)
# Blade points along +Y in independent bat rest space. Left and right
# wrist targets are separate, calibrated to distinct palm rolls.
RIGHT_OFFSET=Vector((-.072,0,-.044))
LEFT_OFFSET=Vector((.072,0,-.044))
TILT={'L':22.,'R':40.}
SEPARATION=.108
TOE=.787
OLD_CENTER=Vector((-.78,-.013,1.47))
NEW_CENTER=Vector((-.802,0,1.427))
DREST=Vector((0,1,0))
rot_bat=Quaternion(Vector((1,0,0)),math.pi/2)
bat=bpy.data.objects['Equipment_Bat']
for v in bat.data.vertices:
    old=bat.matrix_world@v.co
    delta=rot_bat@(old-OLD_CENTER)
    delta.y=(delta.y-.115)*.985
    v.co=bat.matrix_world.inverted()@(NEW_CENTER+delta)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
def equipment_bone(name,loc,parent,deform):
    b=rig.data.edit_bones.new(name);b.head=loc;b.tail=loc+DREST*.045
    b.parent=rig.data.edit_bones[parent];b.use_connect=False;b.use_deform=deform
equipment_bone('BatController',NEW_CENTER,'Hips',True)
equipment_bone('BottomHandGrip',NEW_CENTER,'BatController',False)
equipment_bone('TopHandGrip',NEW_CENTER-DREST*SEPARATION,'BatController',False)
for side,label in [('L','LeftWristIKTarget'),('R','RightWristIKTarget')]:
    w=rig.data.edit_bones.new(label);h=rig.data.edit_bones['Hand.'+side]
    w.head=h.head.copy();w.tail=h.tail.copy();w.roll=h.roll
    w.parent=rig.data.edit_bones['BatController'];w.use_connect=False;w.use_deform=False
bpy.ops.object.mode_set(mode='OBJECT')
bat.vertex_groups.clear()
bat.vertex_groups.new(name='BatController').add(list(range(len(bat.data.vertices))),1.,'REPLACE')
rig.data.bones['BatController']['purpose']='Independent bat; two separate wrist IK targets. Local +Y points to blade.'
bpy.context.view_layer.update()
rest={b.name:b.matrix_local.copy() for b in rig.data.bones}
head={n:m.translation.copy() for n,m in rest.items()}
rq={n:m.to_quaternion() for n,m in rest.items()}
parents={b.name:(b.parent.name if b.parent else None) for b in rig.data.bones}
length={b.name:b.length for b in rig.data.bones}
fingers=['Index','Middle','Ring','Little','Thumb']
X=Vector((1,0,0));Y=Vector((0,1,0));Z=Vector((0,0,1))
def V(x):return Vector(x)
def rot(axis,deg):return Quaternion(axis,math.radians(deg))
def Q(yaw,lean=0,roll=0):return rot(Z,yaw)@rot(X,lean)@rot(Y,roll)
def normalized(v,backup=(0,0,-1)):
    v=V(v)
    return v.normalized() if v.length>1e-7 else V(backup).normalized()
def clamp(x,lo,hi):return max(lo,min(x,hi))
# Default stance. Player is right-handed, side-on to bowler along Blender -Y.
# Grip is the lower-hand shaft center. Bat blade points along D, from grip to toe.
BASE={
    'hip':(0,.015,.805),'yaw':-78.,'lean':6.,'roll':0.,'chestYaw':-74.,'chestLean':9.,'headYaw':-10.,
    'Lfoot':(.035,-.25,.105),'Rfoot':(-.01,.23,.105),'LfootYaw':-56.,'RfootYaw':-92.,
    'grip':(-.252,.085,.945),'d':(-.22,-.035,-.975),'free':(.25,-.10,1.1),'two':1.,'curl':.85,
    'elbow':.65,'leftRaise':0.
}
def S(**kw):
    a=copy.deepcopy(BASE);a.update(kw);return a
# pose shorthand: semantically distinct pre-delivery, load, impact, follow-through.
stance=S()
load=S(hip=(0,.09,.85),yaw=-85,chestYaw=-88,chestLean=5,headYaw=-12,grip=(-.23,.20,1.19),d=(-.11,.62,.78),Lfoot=(.035,-.25,.105),Rfoot=(-.01,.23,.105))
guard=S(hip=(0,.04,.82),lean=10,chestLean=15,grip=(-.22,.045,.938),d=(.03,-.035,-.999))
def front(g,d,**kw):
    a=dict(hip=(.01,-.105,.80),yaw=-46,chestYaw=-29,chestLean=16,headYaw=-9,Lfoot=(.02,-.53,.105),Rfoot=(-.015,.23,.105),LfootYaw=-30,RfootYaw=-65,grip=g,d=d)
    a.update(kw);return S(**a)
def back(g,d,**kw):
    a=dict(hip=(0,.13,.835),yaw=-60,chestYaw=-37,chestLean=5,headYaw=-6,Lfoot=(.035,-.18,.105),Rfoot=(-.015,.38,.105),LfootYaw=-45,RfootYaw=-68,grip=g,d=d)
    a.update(kw);return S(**a)
def high(g,d,**kw):
    a=dict(hip=(0,-.09,.88),yaw=-15,chestYaw=14,chestLean=-2,headYaw=0,Lfoot=(.025,-.50,.105),Rfoot=(-.02,.23,.105),LfootYaw=-26,RfootYaw=-46,grip=g,d=d)
    a.update(kw);return S(**a)
def walk_pose(phase,run=False,disappointed=False):
    # In-place gait; character controller supplies translation along forward axis.
    ang=phase*2*pi
    stride=.46 if run else .32;lift=.18 if run else .075
    L=(-.012+ .112, stride*cos(ang), .105+lift*max(0,sin(ang)))
    R=(-.108,-stride*cos(ang),.105+lift*max(0,-sin(ang)))
    # arm carrying bat stays tucked on right, left arm swings with opposite leg.
    bob=(.027 if run else .014)*(1-cos(ang*2))/2
    hipz=(.835 if run else .875)+bob
    return S(hip=(.008*sin(ang),0,hipz),yaw=4*sin(ang),lean=8 if run else 4,
             chestYaw=-5*sin(ang),chestLean=13 if run else 5,headYaw=0,
             Lfoot=L,Rfoot=R,LfootYaw=-5,RfootYaw=5,
             grip=(-.30,.035+.05*sin(ang),.96 if not run else 1.09),d=(.03,.32,-.947) if not run else (.08,.73,-.67),
             free=(.29,-.10-.18*cos(ang),1.12 if not run else 1.26),two=0.,curl=.82)
# Define timeline in frames relative to clip start (0-indexed). Each clip ends
# in a ready or idle pose; entry/exit and celebration clips intentionally finish standing.
CLIPS=[]
def clip(name,frames,keys,kind,loop=False,contact=None,angle=None,speed=0,desc=''):
    CLIPS.append(dict(name=name,frames=frames,keys=keys,kind=kind,loop=loop,contact=contact,angle=angle,speed=speed,desc=desc))
clip('Batting_Idle',61,[(0,stance),(15,S(hip=(.005,.017,.85),chestLean=8,grip=(-.235,.085,.950),d=(-.20,-.035,-.979))),(30,S(hip=(0,.015,.839),chestLean=10,grip=(-.237,.082,.946),d=(-.24,-.04,-.970))),(45,S(hip=(-.004,.016,.849),chestLean=8,grip=(-.233,.084,.952))),(60,stance)],'stance',True,desc='Side-on ready stance with grounded toe and subtle breathing.')
clip('Take_Guard_Bat_Tap',61,[(0,stance),(11,guard),(18,S(**{**guard,'grip':(-.225,.05,1.035),'d':(.04,.03,-.998)})),(25,guard),(34,S(**{**guard,'grip':(-.22,.045,1.035)})),(41,guard),(60,stance)],'routine',False,desc='Taps the bat near the crease twice, then returns to guard.')
clip('Forward_Defensive',50,[(0,stance),(9,load),(17,front((-.22,-.16,1.02),(-.03,.45,-.89),chestYaw=-50)),(24,front((-.19,-.27,.936),(.03,-.13,-.991),chestYaw=-38)),(30,front((-.16,-.34,1.00),(.02,-.34,-.94),chestYaw=-29)),(37,front((-.19,-.16,1.04),(.05,-.14,-.99),chestYaw=-45)),(49,stance)],'ground',False,24,0,desc='Front-foot block with compact follow-through.')
clip('Back_Foot_Defensive',50,[(0,stance),(10,load),(18,back((-.26,.13,1.07),(.08,.37,-.92),chestYaw=-61)),(24,back((-.21,.055,.99),(.04,-.15,-.986),chestYaw=-47)),(32,back((-.20,-.09,1.035),(.02,-.35,-.936),chestYaw=-42)),(49,stance)],'ground',False,24,0,desc='Back-foot compact defensive block.')
clip('Straight_Drive',55,[(0,stance),(10,load),(18,front((-.23,-.07,1.05),(.04,.64,-.77),chestYaw=-53)),(25,front((-.12,-.30,.944),(.05,-.12,-.991),chestYaw=-17)),(30,high((-.06,-.39,1.23),(.08,-.88,-.47),chestYaw=-2)),(36,high((-.03,-.23,1.53),(.17,-.71,.68),chestYaw=12)),(43,high((-.05,-.12,1.48),(.11,.37,.92),chestYaw=15)),(54,stance)],'ground',False,25,0,desc='Front-foot straight drive down the ground.')
clip('Cover_Drive',55,[(0,stance),(10,load),(18,front((-.27,-.07,1.06),(-.11,.63,-.77),chestYaw=-61,Lfoot=(-.17,-.51,.105))),(25,front((-.32,-.28,.95),(-.15,-.07,-.986),chestYaw=-48,Lfoot=(-.18,-.50,.105),hip=(-.045,-.12,.805))),(30,high((-.38,-.30,1.23),(-.63,-.69,-.355),chestYaw=-31,Lfoot=(-.18,-.5,.105))),(37,high((-.30,-.12,1.53),(-.50,-.32,.805),chestYaw=-21,Lfoot=(-.16,-.50,.105))),(43,high((-.19,-.04,1.48),(.13,.47,.87),chestYaw=-19)),(54,stance)],'ground',False,25,-40,desc='Off-side cover drive, stepping to the ball.')
clip('On_Drive',55,[(0,stance),(10,load),(18,front((-.18,-.03,1.04),(-.07,.60,-.80),chestYaw=-42,Lfoot=(.13,-.47,.105))),(25,front((.01,-.31,.95),(.11,-.07,-.991),chestYaw=4,hip=(.05,-.11,.80),Lfoot=(.14,-.49,.105))),(30,high((.16,-.34,1.22),(.60,-.67,-.43),chestYaw=20,Lfoot=(.14,-.49,.105))),(37,high((.26,-.1,1.49),(.63,-.23,.742),chestYaw=37,Lfoot=(.14,-.49,.105))),(44,high((.14,.03,1.50),(.36,.42,.83),chestYaw=33)),(54,stance)],'ground',False,25,35,desc='Front-foot drive toward the leg side.')
clip('Square_Cut',51,[(0,stance),(9,load),(17,back((-.31,.10,1.24),(-.73,.54,.41),chestYaw=-70)),(23,back((-.31,-.10,1.22),(-.94,.28,-.19),chestYaw=-53)),(28,back((-.22,-.32,1.31),(-.47,-.86,.18),chestYaw=-37)),(35,back((.02,-.21,1.45),(.36,-.33,.87),chestYaw=3)),(50,stance)],'ground',False,23,-90,desc='Back-foot cross-bat cut toward point; higher contact.')
clip('Late_Cut',47,[(0,stance),(9,load),(16,back((-.29,.12,1.19),(-.66,.60,.44),chestYaw=-75)),(23,back((-.34,.16,1.12),(-.84,.42,-.34),chestYaw=-66)),(29,back((-.37,-.04,1.18),(-.87,-.12,.48),chestYaw=-61)),(36,back((-.21,-.10,1.28),(-.41,-.15,.9),chestYaw=-50)),(46,stance)],'ground',False,23,-125,desc='Abbreviated late-cut swing behind point.')
clip('Pull_Shot',53,[(0,stance),(10,back((-.28,.28,1.27),(-.38,.89,.25),chestYaw=-90)),(17,back((-.28,.03,1.29),(-.72,.67,.15),chestYaw=-51)),(24,back((.01,-.24,1.25),(.20,-.97,-.13),yaw=-20,chestYaw=8)),(30,high((.31,-.10,1.29),(.91,-.20,.36),yaw=12,chestYaw=43,Lfoot=(.10,-.18,.105),Rfoot=(-.02,.35,.105))), (37,high((.25,.10,1.42),(.42,.73,.54),yaw=20,chestYaw=51,Lfoot=(.10,-.18,.105),Rfoot=(-.02,.35,.105))), (52,stance)],'ground',False,24,80,desc='Rotational back-foot pull, waist/chest-height swing.')
clip('Hook_Shot',54,[(0,stance),(10,back((-.24,.23,1.44),(-.40,.82,.41),chestYaw=-92)),(18,back((-.23,.02,1.48),(-.76,.55,.32),chestYaw=-56,headYaw=-3)),(25,back((.04,-.23,1.45),(.24,-.96,.11),yaw=-18,chestYaw=15)),(31,high((.27,-.04,1.50),(.85,.09,.52),yaw=15,chestYaw=40,Lfoot=(.10,-.18,.105),Rfoot=(-.02,.35,.105))), (39,high((.22,.15,1.48),(.27,.73,.62),yaw=21,chestYaw=52,Lfoot=(.10,-.18,.105),Rfoot=(-.02,.35,.105))), (53,stance)],'loft',False,25,110,desc='Higher cross-bat hook toward fine leg.')
clip('Sweep_Shot',61,[(0,stance),(10,load),(19,front((-.21,-.08,.97),(-.21,.69,-.69),hip=(.01,-.16,.66),Lfoot=(.06,-.51,.105),Rfoot=(-.03,.34,.105),chestYaw=-54,chestLean=20)),(28,front((-.08,-.28,.64),(.33,-.72,-.61),hip=(.01,-.16,.55),Lfoot=(.12,-.53,.105),Rfoot=(-.03,.34,.105),chestYaw=-5,chestLean=24)),(35,front((.25,-.25,.72),(.89,-.34,-.31),hip=(.02,-.16,.60),Lfoot=(.12,-.53,.105),Rfoot=(-.03,.34,.105),chestYaw=24,chestLean=18)),(43,front((.22,-.12,1.06),(.49,.20,.85),hip=(.02,-.1,.72),chestYaw=30,Lfoot=(.10,-.47,.105))), (60,stance)],'ground',False,28,75,desc='Low crouched sweeping shot with cross-bat arc.')
clip('Lofted_Straight_Drive',58,[(0,stance),(11,S(**{**load,'grip':(-.23,.20,1.25),'d':(-.10,.37,.923)})),(20,front((-.22,-.06,1.12),(.04,.76,-.65),chestYaw=-50)),(26,front((-.12,-.26,.982),(.055,-.30,-.952),chestYaw=-12)),(31,high((-.06,-.34,1.35),(.10,-.81,.58),chestYaw=5)),(39,high((.02,-.10,1.63),(.02,.22,.975),chestYaw=18)),(47,high((-.04,-.05,1.50),(.10,.70,.707),chestYaw=20)),(57,stance)],'loft',False,26,0,desc='Aggressive upward drive, high full follow-through.')
clip('Lofted_Cover_Drive',58,[(0,stance),(11,S(**{**load,'grip':(-.25,.19,1.24),'d':(-.12,.45,.885)})),(20,front((-.29,-.08,1.1),(-.17,.72,-.67),chestYaw=-60,Lfoot=(-.18,-.5,.105))),(26,front((-.29,-.24,.98),(-.27,-.26,-.927),chestYaw=-47,Lfoot=(-.18,-.5,.105))),(31,high((-.37,-.31,1.32),(-.68,-.52,.51),chestYaw=-31,Lfoot=(-.18,-.5,.105))),(39,high((-.22,-.09,1.60),(-.40,.24,.883),chestYaw=-18,Lfoot=(-.18,-.5,.105))),(47,high((-.15,-.06,1.48),(.15,.52,.84),chestYaw=-18)),(51,S(hip=(0,.025,.835),yaw=-63,chestYaw=-58,chestLean=8,grip=(-.25,.12,1.15),d=(-.66,.64,-.39))),(57,stance)],'loft',False,26,-40,desc='Aggressive lofted off-side drive.')
clip('Leg_Glance',49,[(0,stance),(9,load),(17,back((-.18,.06,1.02),(.06,.50,-.865),chestYaw=-45)),(24,back((-.04,-.05,.95),(.18,-.09,-.979),yaw=-28,chestYaw=-4)),(30,back((.17,-.08,1.02),(.68,-.17,-.713),yaw=-12,chestYaw=18)),(37,back((.20,.02,1.18),(.79,.26,.55),yaw=0,chestYaw=30)),(48,stance)],'ground',False,24,135,desc='Compact wristy leg glance toward fine leg.')
clip('Reverse_Sweep',61,[(0,stance),(10,load),(20,front((-.16,-.09,1.04),(.35,.68,-.64),hip=(0,-.12,.65),chestYaw=-22,chestLean=21,Lfoot=(.1,-.52,.105))), (28,front((-.15,-.26,.65),(-.38,-.69,-.61),hip=(0,-.15,.54),chestYaw=-35,chestLean=23,Lfoot=(.1,-.52,.105),Rfoot=(-.05,.33,.105))), (35,front((-.34,-.16,.75),(-.89,-.10,-.445),hip=(-.01,-.13,.61),chestYaw=-59,chestLean=18,Lfoot=(.10,-.52,.105))), (45,front((-.27,-.1,1.12),(-.65,.22,.725),hip=(0,-.1,.73),chestYaw=-62,Lfoot=(.08,-.49,.105))), (60,stance)],'ground',False,28,-95,desc='Low reverse-direction sweep toward the off side; prototype retargeting clip.')
clip('Leave_Ball',47,[(0,stance),(10,load),(18,S(hip=(.06,.08,.85),yaw=-88,chestYaw=-98,chestLean=-2,headYaw=-8,grip=(-.11,.22,1.3),d=(.08,.35,.93))),(31,S(hip=(.04,.065,.85),yaw=-87,chestYaw=-94,chestLean=0,headYaw=-8,grip=(-.11,.20,1.29),d=(.05,.28,.96))),(46,stance)],'non-contact',False,desc='Raises bat away from the delivery and lets ball pass.')
clip('Missed_Swing',55,[(0,stance),(10,load),(18,front((-.24,-.04,1.12),(-.07,.73,-.68),chestYaw=-55)),(25,front((-.27,-.31,1.12),(-.35,-.67,-.65),chestYaw=-15)),(32,high((.10,-.31,1.47),(.46,-.64,.61),chestYaw=18)),(40,high((.15,-.04,1.49),(.36,.52,.77),chestYaw=24)),(54,stance)],'non-contact',False,desc='Full swing and miss; no intended contact event.')
clip('Walk_With_Bat',41,[(i*5,walk_pose(i/8)) for i in range(9)],'locomotion',True,speed=.96,desc='In-place walk carrying bat in right hand.')
clip('Run_Between_Wickets',25,[(round(i*24/8),walk_pose(i/8,True)) for i in range(9)],'locomotion',True,speed=2.3,desc='In-place sprint with bat in one hand; drive movement from game code.')
clip('Wicket_Disappointed',76,[(0,stance),(13,S(hip=(0,.02,.86),yaw=-70,chestYaw=-75,chestLean=4,headYaw=-32,grip=(-.23,.12,.99),d=(.05,.18,-.98))), (27,S(hip=(0,.03,.855),yaw=-42,chestYaw=-47,chestLean=20,headYaw=-70,grip=(-.27,.10,.94),d=(.13,.43,-.89),two=0,free=(.25,-.04,1.05))), (45,S(hip=(0,.025,.89),yaw=0,chestYaw=0,chestLean=13,headYaw=0,Lfoot=(.11,-.10,.105),Rfoot=(-.11,.12,.105),LfootYaw=0,RfootYaw=0,grip=(-.31,.06,.97),d=(.04,.32,-.947),free=(.27,.01,1.07),two=0)), (75,walk_pose(0,False))],'reaction',False,desc='Checks stumps, slumps, then prepares to walk away.')
clip('Boundary_Celebration',70,[(0,stance),(12,S(hip=(0,.02,.89),yaw=-30,chestYaw=-20,chestLean=0,headYaw=0,grip=(-.27,.10,1.03),d=(.05,.35,-.935),two=0,free=(.30,-.04,1.13))), (27,S(hip=(0,.02,.9),yaw=0,chestYaw=0,chestLean=-3,headYaw=0,Lfoot=(.13,-.10,.105),Rfoot=(-.13,.12,.105),LfootYaw=0,RfootYaw=0,grip=(-.36,-.04,1.55),d=(-.15,.05,.987),two=0,free=(.36,-.08,1.61),leftRaise=1)), (39,S(hip=(0,.02,.895),yaw=0,chestYaw=0,chestLean=-3,headYaw=0,Lfoot=(.13,-.10,.105),Rfoot=(-.13,.12,.105),LfootYaw=0,RfootYaw=0,grip=(-.36,-.04,1.58),d=(-.15,.08,.984),two=0,free=(.38,-.08,1.58),leftRaise=1)), (52,S(hip=(0,.02,.89),yaw=0,chestYaw=0,chestLean=0,headYaw=0,Lfoot=(.13,-.10,.105),Rfoot=(-.13,.12,.105),LfootYaw=0,RfootYaw=0,grip=(-.31,.08,1.04),d=(.03,.32,-.946),two=0,free=(.3,-.01,1.07))), (69,stance)],'reaction',False,desc='Raises bat and free arm in acknowledgment, then returns to stance.')
reference=S(hip=(0,-.03,.83),chestYaw=-45,chestLean=8,grip=(-.24,-.32,1.08),d=(-.45,-.87,-.13),yaw=-58)
clip('Grip_Reference_Raised',31,[(0,reference),(15,copy.deepcopy(reference)),(30,reference)],'reference',True,desc='Static raised-bat comparison pose based on the user photographs.')
approved={'Batting_Idle','Straight_Drive','Cover_Drive','Lofted_Cover_Drive','Pull_Shot','Walk_With_Bat','Grip_Reference_Raised'}
CLIPS=[c for c in CLIPS if c['name'] in approved]
# -------- pose solver --------
def solve_two(A,B,l1,l2,pole):
    direction=normalized(B-A,(0,0,-1));dist=(B-A).length
    dd=clamp(dist,abs(l1-l2)+.001,l1+l2-.001)
    actual=A+direction*dd
    along=(l1*l1-l2*l2+dd*dd)/(2*dd);height=sqrt(max(0,l1*l1-along*along))
    p=V(pole);p-=direction*p.dot(direction)
    if p.length<.001:
        p=direction.cross(Z)
        if p.length<.001:p=direction.cross(Y)
    elbow=A+direction*along+p.normalized()*height
    return elbow,actual,(actual-B).length
def hand_rotation(side,D,H):
    # The handle traverses the fingers along rest +Y. Palmar flex is toward -Z.
    D=normalized(D);H=V(H)-D*V(H).dot(D)
    if H.length<.001:H=D.cross(X if abs(D.dot(X))<.88 else Z)
    H.normalize()
    x=H if side=='L' else -H;y=D;z=x.cross(y).normalized()
    x=y.cross(z).normalized()
    return Matrix((x,y,z)).transposed().to_quaternion()
def bat_frame(D,G,shoulders,chestQ,prev,two):
    # A single authored bat frame. Both wrist-to-palm axes have a common
    # radial approach direction; the mirrored anatomy gives opposite dorsal/
    # palmar visibility, NOT mirror-opposed fist axes.
    A=(shoulders['R']+shoulders['L'])*.5 if two>.5 else shoulders['R']
    H=G-A;H-=D*H.dot(D)
    fallback=chestQ@V((0,-1,0));fallback-=D*fallback.dot(D)
    if H.length<.08 and fallback.length>.001:H+=fallback.normalized()*(.08-H.length)
    H=normalized(H,(-1,0,0))
    z=normalized(H.cross(D),(0,0,1));H=normalized(D.cross(z))
    q=Matrix((H,D,z)).transposed().to_quaternion()
    if prev is not None:
        transported=(prev@Y).rotation_difference(D)@prev
        angle=2*math.acos(clamp(abs(transported.dot(q)),-1,1))
        if angle>math.radians(13):q=transported.slerp(q,math.radians(13)/angle)
    return q
def grip_wrist(side,G,QB,D,shoulders):
    sg=1 if side=='L' else -1
    # TILT rotates wrist direction down the shaft while the bat still crosses
    # the palm. Different radial palm rolls (roughly half a turn apart).
    roll_blend=clamp(-(shoulders['L']-shoulders['R']).dot(QB@Z)/.30,0,1)
    twist=-10-45*roll_blend if side=='L' else 166+54*roll_blend
    QH=QB@rot(Y,twist)@rot(Z,sg*TILT[side])
    grip=G-D*SEPARATION if side=='L' else G
    off=LEFT_OFFSET if side=='L' else RIGHT_OFFSET
    return grip-QH@off,QH
def interp(keys,frame,locomotion=False):
    if frame<=keys[0][0]:return keys[0][1]
    if frame>=keys[-1][0]:return keys[-1][1]
    for i in range(len(keys)-1):
        a,A=keys[i];b,B=keys[i+1]
        if a<=frame<=b:break
    u=(frame-a)/(b-a)
    p,P=keys[max(0,i-1)];q,T=keys[min(len(keys)-1,i+2)]
    # Cubic Hermite with central-difference slopes, endpoints stop naturally.
    def comp(pv,av,bv,tv):
        m0=0. if i==0 else (bv-pv)/(b-p)*(b-a)
        m1=0. if i==len(keys)-2 else (tv-av)/(q-a)*(b-a)
        return (2*u**3-3*u*u+1)*av+(u**3-2*u*u+u)*m0+(-2*u**3+3*u*u)*bv+(u**3-u*u)*m1
    R={}
    for k in A:
        if isinstance(A[k],tuple):R[k]=tuple(comp(x,y,z,w) for x,y,z,w in zip(P[k],A[k],B[k],T[k]))
        else:R[k]=comp(P[k],A[k],B[k],T[k])
    # Interpolate shaft direction on a sphere instead of normalizing a
    # near-zero linearly interpolated vector during the backswing.
    da=normalized(A['d']);db=normalized(B['d'])
    R['d']=tuple(Quaternion().slerp(da.rotation_difference(db),u*u*(3-2*u))@da)
    for foot in ['Lfoot','Rfoot']:
        ax,ay,az=R[foot]
        if not locomotion:
            # Lift a stepping foot instead of sliding it along the playing surface.
            d=math.hypot(B[foot][0]-A[foot][0],B[foot][1]-A[foot][1])
            if d>.045:
                e=u*u*(3-2*u)
                ax=A[foot][0]*(1-e)+B[foot][0]*e
                ay=A[foot][1]*(1-e)+B[foot][1]*e
                az+=min(.095,d*.24)*sin(pi*u)
        R[foot]=(ax,ay,max(.105,az))
    R['two']=clamp(R['two'],0,1);R['curl']=clamp(R['curl'],0,1)
    return R
def solve(state,hand_history):
    P={}; R={}; metrics={}
    def add(n,q,loc=None):
        par=parents[n]
        if loc is None:loc=P[par]+R[par]@(head[n]-head[par])
        P[n]=V(loc);R[n]=q.normalized()
    hQ=Q(state['yaw'],state['lean']*.38,state['roll'])
    chestQ=Q(state['chestYaw'],state['chestLean'],state['roll'])
    # interpolate torso quaternion rotations, maintaining a connected spine.
    hip=V(state['hip'])
    # Preserve the authored planted ankle target: lower pelvis as required by
    # fixed femur/shin lengths rather than stretching or hovering the foot.
    for side in ['L','R']:
        n='UpperLeg.'+side
        off=hQ@(head[n]-head['Hips'])
        F=V(state[side+'foot'])
        horiz=(hip.x+off.x-F.x)**2+(hip.y+off.y-F.y)**2
        maxlen=length[n]+length['LowerLeg.'+side]-.012
        maxz=F.z+sqrt(max(.002,maxlen*maxlen-horiz))-off.z
        hip.z=min(hip.z,maxz)
    add('Hips',hQ,hip)
    add('Spine',hQ.slerp(chestQ,.42));add('Chest',hQ.slerp(chestQ,.78));add('UpperChest',chestQ)
    headQ=Q(state['headYaw'],4+state['chestLean']*.16,0)
    add('Neck',chestQ.slerp(headQ,.55));add('Head',headQ)
    for s in ['L','R']:
        add('Shoulder.'+s,chestQ)
    D=normalized(state['d'])
    G=V(state['grip'])+D*.125 # retain original blade-toe path
    # Keep raised hands and the upward bat away from the helmet in follow-through.
    headcenter=P['Head']+R['Head']@V((0,0,.09))
    if G.z>headcenter.z-.27 and D.z>.15:
        sep=Vector((G.x-headcenter.x,G.y-headcenter.y,0))
        if sep.length<.26:
            if sep.length<.10:sep=chestQ@V((0,-1,0));sep.z=0
            G+=normalized(sep,(0,-1,0))*(.26-max(.0,Vector((G.x-headcenter.x,G.y-headcenter.y,0)).length))
    # If a proposed grip lies beyond a shoulder's reach, project it toward
    # the shared reach volume. All baked bones keep exact rest lengths.
    # Right hand's bat geometry follows the solved right wrist; left matches near handle top.
    two=state['two']
    shoulders={s:P['Shoulder.'+s]+R['Shoulder.'+s]@(head['UpperArm.'+s]-head['Shoulder.'+s]) for s in ['L','R']}
    # Iteratively choose bat translation in both fixed-length arm reach volumes.
    # The bat drives wrist targets; neither wrist drives the bat.
    minG=.025-D.z*TOE
    for j in range(180):
        if G.z<minG:G.z=minG
        QB=bat_frame(D,G,shoulders,chestQ,hand_history.get('bat'),two)
        WR,QR=grip_wrist('R',G,QB,D,shoulders);WL,QL=grip_wrist('L',G,QB,D,shoulders)
        correction=V((0,0,0))
        for side,W in [('R',WR),('L',WL)]:
            if side=='L' and two<.95:continue
            A=shoulders[side];dist=(W-A).length
            limit=length['UpperArm.'+side]+length['LowerArm.'+side]-.004
            if dist>limit:correction+=(A-W).normalized()*(dist-limit)
        if correction.length<.00008:break
        G+=correction*.30
    if G.z<minG:G.z=minG
    QB=bat_frame(D,G,shoulders,chestQ,hand_history.get('bat'),two)
    WR,QR=grip_wrist('R',G,QB,D,shoulders);WL,QL=grip_wrist('L',G,QB,D,shoulders)
    hand_history['bat']=QB.copy()
    def arm(side,W,QH):
        sg=1 if side=='L' else -1
        A=shoulders[side];bend=chestQ@V((sg*.55,.4,-.9))
        # Bias elbow circle toward a neutral wrist rather than forcing a fixed elbow pole.
        handaxis=QH@V((sg,0,0));prefer=W-handaxis*length['LowerArm.'+side]-A
        aim=normalized(W-A);prefer-=aim*prefer.dot(aim)
        if prefer.length>.01:bend=bend*.30+prefer.normalized()*1.25
        E,W2,err=solve_two(A,W,length['UpperArm.'+side],length['LowerArm.'+side],bend)
        n='UpperArm.'+side;restDir=normalized(head['LowerArm.'+side]-head[n]);d=normalized(E-A)
        qA=(chestQ@restDir).rotation_difference(d)@chestQ
        add(n,qA,A)
        n='LowerArm.'+side;restDir=normalized(head['Hand.'+side]-head[n]);d=normalized(W2-E)
        qB=(qA@restDir).rotation_difference(d)@qA
        add(n,qB,E);add('Hand.'+side,QH,W2)
        metrics[side+'_reach_error']=err
        return W2
    W2=arm('R',WR,QR)
    # Place the controller independently of the arm and retain target errors.
    add('BatController',QB,G);add('BottomHandGrip',QB);add('TopHandGrip',QB)
    targetL=G-D*SEPARATION
    if two<.999:
        free=V(state['free'])
        FH=normalized(free-shoulders['L'],(0,0,-1));fD=normalized((.15,.97,.15))
        FQ=hand_rotation('L',fD,FH)
        WL=free.lerp(WL,two);QL=FQ.slerp(QL,two)
    W2L=arm('L',WL,QL)
    actualG=W2+QR@RIGHT_OFFSET
    actualL=W2L+QL@LEFT_OFFSET
    add('RightWristIKTarget',QR,WR);add('LeftWristIKTarget',QL,WL)
    metrics['right_grip_error']=(actualG-G).length
    metrics['left_grip_error']=(actualL-targetL).length if two>.999 else 0
    metrics['two_hand_weight']=two
    metrics['left_grip']=tuple(actualL)
    metrics['bat_toe_z']=G.z+D.z*TOE
    metrics['bat_grip']=tuple(G);metrics['bat_dir']=tuple(D)
    # Articulated finger curl from the same rig; right hand holds bat, left hand cups grip.
    for s in ['L','R']:
        sg=1 if s=='L' else -1
        curl=1.0 if s=='R' else (.22+.78*two)
        for fn in fingers:
            par='Hand.'+s
            for i in range(1,4):
                n=fn+str(i)+'.'+s
                # Lower hand is intentionally less clenched; each digit uses
                # slightly different flexion to fit the diagonal shaft across palm.
                tableL={'Index':[65,40,45],'Middle':[50,55,55],'Ring':[40,40,60],'Little':[25,35,30],'Thumb':[43,32,20]}
                tableR={'Index':[75,40,40],'Middle':[50,55,55],'Ring':[25,40,55],'Little':[15,20,10],'Thumb':[40,30,18]}
                a=(tableL if s=='L' else tableR)[fn][i-1]*curl
                q=R[par]@rot(Y,sg*a)
                # Thumb flexes across the palm toward the opposite side of the handle.
                if fn=='Thumb':q=q@rot(Z,sg*([45,24,8][i-1])*curl)
                add(n,q);par=n
    # legs with planted ankles and knees angled toward the body front.
    for s in ['L','R']:
        sg=1 if s=='L' else -1;n='UpperLeg.'+s
        A=P['Hips']+R['Hips']@(head[n]-head['Hips'])
        target=V(state[s+'foot']);pole=hQ@V((sg*.14,-1,.02))
        K,W,err=solve_two(A,target,length[n],length['LowerLeg.'+s],pole)
        d0=normalized(head['LowerLeg.'+s]-head[n]);qA=(hQ@d0).rotation_difference(normalized(K-A))@hQ;add(n,qA,A)
        n='LowerLeg.'+s;d0=normalized(head['Foot.'+s]-head[n]);qB=(qA@d0).rotation_difference(normalized(W-K))@qA;add(n,qB,K)
        qF=Q(state[s+'footYaw']);add('Foot.'+s,qF,W);add('Toes.'+s,qF)
        metrics[s+'_foot_error']=err
    assert set(P)==set(rest),set(rest)-set(P)
    matrices={n:Matrix.Translation(P[n])@(R[n]@rq[n]).to_matrix().to_4x4() for n in P}
    return matrices,metrics
def apply_matrices(matrices,previous=None,frame=None):
    for n,m in matrices.items():
        pn=parents[n]
        base=rest[n] if pn is None else matrices[pn]@rest[pn].inverted()@rest[n]
        basis=base.inverted()@m
        loc,qr,scale=basis.decompose()
        if previous is not None and n in previous and previous[n].dot(qr)<0:qr.negate()
        if previous is not None:previous[n]=qr.copy()
        pb=rig.pose.bones[n];pb.rotation_mode='QUATERNION';pb.location=(loc if n in ('Hips','BatController','LeftWristIKTarget','RightWristIKTarget') else (0,0,0));pb.rotation_quaternion=qr;pb.scale=(1,1,1)
        if frame is not None:
            pb.keyframe_insert(data_path='rotation_quaternion',frame=frame,group=n)
            if n in ('Hips','BatController','LeftWristIKTarget','RightWristIKTarget'):pb.keyframe_insert(data_path='location',frame=frame,group=n)
def select_rig(meshes=False):
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
    if meshes:
        for o in bpy.context.scene.objects:
            if o.type=='MESH' and o.parent==rig:o.select_set(True)
def export(path,all_actions=False,meshes=False):
    select_rig(meshes)
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'ARMATURE','MESH'} if meshes else {'ARMATURE'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=all_actions,bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0,path_mode='AUTO')
def export_static(path):
    select_rig(True)
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'ARMATURE','MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=False,path_mode='AUTO')
# Pose-space corrective fit for cylindrical handle, transferred to bind mesh.
# This is a local vertex correction, not a claim of a general collision solver.
m,_=solve(stance,{})
apply_matrices(m);bpy.context.view_layer.update()
bone_mats={g.index:rig.pose.bones[g.name].matrix@rest[g.name].inverted() for g in gloves.vertex_groups}
B=rig.pose.bones['BatController'].matrix;BI=B.inverted()
fit_count=0;max_fit=0
for v in gloves.data.vertices:
    M=Matrix(((0.,0.,0.,0.),)*4)
    for g in v.groups:M+=bone_mats[g.group]*g.weight
    pos=BI@(M@v.co)
    rad=math.hypot(pos.x,pos.z)
    if -.176<pos.y<.129 and rad<.0185:
        delta=.0185-rad
        if rad>1e-6:
            pos.x*=.0185/rad;pos.z*=.0185/rad
        else:pos.x=.0185
        v.co=M.inverted_safe()@(B@pos)
        fit_count+=1;max_fit=max(max_fit,delta)
gloves.data.update()
for pb in rig.pose.bones:pb.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
print('Grip surface fit:',fit_count,'vertices; maximum pose-space displacement',max_fit,flush=True)
# Save clean T pose + both geometry levels. The extra bones retain rest transforms.
export_static(out/'Models'/'CricketBatsman_GripV3.fbx')
original=[o for o in bpy.context.scene.objects if o.type=='MESH' and o.parent==rig]
mobile=[]
for src in original:
    o=src.copy();o.data=src.data.copy();bpy.context.collection.objects.link(o);o.name=src.name+'_Mobile'
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    for md in list(o.modifiers):o.modifiers.remove(md)
    # Preserve full hand & bat surface detail even in mobile version; decimate others.
    if 'Bat' not in o.name:
        md=o.modifiers.new('Mobile reduction','DECIMATE');md.ratio=.43 if 'Uniform' not in o.name else .62
        bpy.ops.object.modifier_apply(modifier=md.name)
    for v in o.data.vertices:
        w=[(g.group,g.weight) for g in v.groups if g.weight>1e-7]
        total=sum(a for _,a in w)
        if total:
            for gi,value in w:o.vertex_groups[gi].add([v.index],value/total,'REPLACE')
        else:raise RuntimeError('unweighted mobile vertex')
    md=o.modifiers.new('Humanoid skin','ARMATURE');md.object=rig;md.use_deform_preserve_volume='Gloves' not in o.name
    mobile.append(o)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in mobile:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'Models'/'CricketBatsman_Mobile_GripV3.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,primary_bone_axis='Y',secondary_bone_axis='X',bake_anim=False,path_mode='AUTO')
for o in mobile:bpy.data.objects.remove(o,do_unlink=True)
# Hand offset in bone-local coordinates, for Unity wrist IK calibration.
meta={'rest_humanoid_bones':52,'attachment_bones':['BatController','BottomHandGrip','TopHandGrip','LeftWristIKTarget','RightWristIKTarget'],'grip_separation_m':SEPARATION,'shaft_radius_m':.017,'left_hand_grip_offset_blender_bone_local':list(rest['Hand.L'].to_quaternion().inverted()@LEFT_OFFSET),'right_hand_grip_offset_blender_bone_local':list(rest['Hand.R'].to_quaternion().inverted()@RIGHT_OFFSET),'note':'FBX/Unity transform local axes may differ. Calibrate offsets using visible grip markers on imported skeleton. TopHandGrip is a shaft centre, not a wrist position.'}
(out/'Unity'/'GripSetup.json').write_text(json.dumps(meta,indent=2))
manifest=[];checks={}
for c in CLIPS:
    name=c['name'];action=bpy.data.actions.new(name);action.use_fake_user=True;rig.animation_data.action=action
    previous={};hand_history={};rows=[];minz=1e6;maxleft=0;maxright=0;maxfoot=0
    for f in range(c['frames']):
        m,metrics=solve(interp(c['keys'],f,c['kind']=='locomotion'),hand_history);apply_matrices(m,previous,f+1)
        minz=min(minz,metrics['bat_toe_z'])
        maxleft=max(maxleft,metrics['left_grip_error']);maxright=max(maxright,metrics['right_grip_error'])
        maxfoot=max(maxfoot,metrics['L_foot_error'],metrics['R_foot_error'])
        rows.append(metrics)
    scene.frame_start=1;scene.frame_end=c['frames'];scene.frame_set(1)
    # Each take is precisely frames 1..N. Interpolation of baked samples is linear.
    for fc in action.fcurves:
        for kp in fc.keyframe_points:kp.interpolation='LINEAR'
    scene.name=name
    export(out/'Clips'/(name+'.fbx'))
    rec=dict(name=name,grip_frames_two_hand=[i for i,r in enumerate(rows) if r['two_hand_weight']>.999],left_hand_ik_weight_by_frame=[round(r['two_hand_weight'],4) for r in rows],file='Clips/'+name+'.fbx',fps=30,frame_count=c['frames'],duration_seconds=round((c['frames']-1)/30,4),loop=c['loop'],kind=c['kind'],contact_frame_zero_based=c['contact'],contact_time_seconds=round(c['contact']/30,4) if c['contact'] is not None else None,shot_yaw_degrees=c['angle'],suggested_controller_speed_mps=c['speed'] or None,description=c['desc'])
    if c['contact'] is not None:
        a=rows[c['contact']]
        rec['approx_contact_blade_tip_blender_xyz']=[round(a['bat_grip'][i]+TOE*a['bat_dir'][i],4) for i in range(3)]
        rec['approx_contact_grip_blender_xyz']=[round(x,4) for x in a['bat_grip']]
        rec['approx_bat_blade_direction_blender_xyz']=[round(x,4) for x in a['bat_dir']]
    manifest.append(rec);checks[name]={'max_right_grip_target_error_m':round(maxright,4),'max_left_grip_target_error_m':round(maxleft,4),'max_ankle_target_error_m':round(maxfoot,4),'min_approx_bat_toe_height_m':round(minz,4)}
    print('MADE',name,rec['duration_seconds'],checks[name],flush=True)
# Save native source with all clips (active stance).
scene.name='CricketBatsmanAnimations'
rig.animation_data.action=bpy.data.actions['Batting_Idle'];scene.frame_start=1;scene.frame_end=61;scene.frame_set(1)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active;sp.region_3d.view_distance=3.8;sp.region_3d.view_location=(0,0,.95);sp.shading.color_type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Source'/'CricketBatsman_GripV3.blend'))
# Combined fully skinned character FBX with all compatible named actions as separate takes.
export(out/'CricketBatsman_Animated_GripV3.fbx',True,True)
(out/'Unity'/'AnimationManifest.json').write_text(json.dumps({'character':'CricketBatsman GripV3 (52 humanoid + 5 equipment/IK bones)','frame_rate':30,'coordinate_convention':'Blender Z up, bowler toward -Y; Unity Y up, bowler toward +Z. Right-handed. Locomotion is in-place.','clips':manifest},indent=2))
(out/'Source'/'pose_checks.json').write_text(json.dumps(checks,indent=2))
with (out/'Unity'/'AnimationManifest.csv').open('w',newline='') as f:
    keys=['name','file','fps','frame_count','duration_seconds','loop','kind','contact_frame_zero_based','contact_time_seconds','shot_yaw_degrees','suggested_controller_speed_mps','description'];w=csv.DictWriter(f,keys,extrasaction='ignore');w.writeheader();w.writerows(manifest)
print('FINISHED',len(manifest),'clips',flush=True)
