"""Create compact, articulated original animal soldiers and a medieval ballista.
Run: blender -b -t 4 --python Tools/art/create_troops.py -- --preview
Units use Blender -Y forward, Z up. Named anchors make FBX import axes explicit.
"""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi
sys.path.insert(0,str(Path(__file__).resolve().parent))
import create_wolves as w
from create_wolves import group, sphere, tube, box, mesh, plate, stripe, diamond, ellipse, tuft, descendants, apply_and_merge, clear, material
OUT=w.ROOT/'Assets/Resources/Models/Troops';OUT.mkdir(parents=True,exist_ok=True)
w.PALETTE.update({
    'FurFox':((.52,.21,.055),0,.85),'FurFoxShade':((.29,.095,.025),0,.87),
    'FurBadger':((.24,.27,.27),0,.80),'FurInk':((.048,.050,.054),0,.83),
    'FurBoar':((.26,.168,.10),0,.84),'FurBoarDark':((.11,.074,.05),0,.85),
    'Banner':((.036,.15,.30),0,.81),'BannerEdge':((.74,.46,.12),.48,.44),
    'Oak':((.24,.115,.043),0,.79),'OakLight':((.46,.26,.105),0,.73),
    'Rope':((.66,.49,.26),0,.86),'Ivory':((.81,.70,.45),0,.55),
    'ClothHood':((.12,.17,.095),0,.84),'SteelRim':((.41,.46,.48),.74,.36)
})
def anchors(r):
    group('GroundAnchor',(0,0,0),r);group('UpAnchor',(0,0,1),r);group('FrontAnchor',(0,-1,0),r)

def cylinder_between(p,name,a,b,radius,mat,n=10):
    return tube(p,name,[a,b],[radius,radius],mat,n)

def animal_head(p,species):
    if species=='fox':main='FurFox';shadow='FurFoxShade';ear=.16;snout=.30
    elif species=='badger':main='FurBadger';shadow='FurInk';ear=.08;snout=.24
    else:main='FurSlate';shadow='FurShadow';ear=.145;snout=.265
    h=group('HeadPivot',(0,0,.39),p)
    sphere(h,'Skull',(0,.018,.097),(.152,.145,.168),main,16,10)
    for s in (-1,1):
        sphere(h,'Cheek',(s*.087,-.051,.035),(.083,.106,.082),'FurCream',12,8)
        tuft(h,'Cheek fur',(s*.10,0,.08),(s*.205,.10,.025),.043,main,.012)
    tube(h,'Tapered muzzle',[(0,-.074,.07),(0,-.15,.036),(0,-snout,.027)],
         [(.109,.078),(.088,.059),(.048,.043)],'FurCream',12)
    sphere(h,'Nose',(0,-snout-.014,.035),(.052,.028,.031),'Nose',10,7)
    sphere(h,'Lower jaw',(0,-.135,-.01),(.071,.111,.031),'FurCream',12,7)
    for s in (-1,1):
        if species=='badger':
            stripe(h,'Face mask',[(s*.045,-.092,.23),(s*.098,-.125,.145),(s*.119,-.122,.079),(s*.087,-.161,.035)],.071,'FurInk')
            sphere(h,'Round ear',(s*.13,.004,.22),(.063,.047,.066),main,12,8)
            sphere(h,'Ear shadow',(s*.13,-.035,.22),(.042,.013,.041),'EarInside',10,7)
        else:
            tube(h,'Pointed ear',[(s*.091,.005,.20),(s*.121,.013,.20+ear*.53),(s*.133,.018,.20+ear)],[(.064,.035),(.044,.024),(.002,.002)],main,8)
            tube(h,'Ear inset',[(s*.099,-.033,.225),(s*.124,-.015,.20+ear*.55),(s*.133,.007,.20+ear*.89)],[(.038,.011),(.027,.008),(.002,.002)],'EarInside',6)
        sphere(h,'Eye dark',(s*.098,-.122,.119),(.038,.029,.029),shadow,10,7)
        sphere(h,'Amber eye',(s*.100,-.145,.12),(.022,.01,.020),'Amber',10,7)
        sphere(h,'Pupil',(s*.098,-.153,.12),(.009,.005,.012),'Pupil',8,6)
        tube(h,'Brow',[(s*.064,-.145,.147),(s*.10,-.139,.15),(s*.133,-.119,.143)],[.014,.018,.008],shadow,7)
    return h

def tabard(p):
    shape=[(-.11,.04),(.11,.04),(.092,-.19),(0,-.27),(-.092,-.19)]
    plate(p,'Tabard trim',shape,-.118,.021,'BannerEdge',.004)
    plate(p,'Faction tabard',[(x*.83,z*.89) for x,z in shape],-.133,.017,'Banner',.004)
    diamond(p,'Crest',(0,-.147,-.066),(.036,.008,.054),'Gold')

def soldier(p,kind,species='badger',mounted=False):
    # All limbs are actual movable geometry groups rather than baked pose-only silhouettes.
    root=group('RiderRoot' if mounted else 'SoldierRoot',(0,0,0),p)
    hips=group('HipsPivot',(0,0,.60),root)
    main='FurFox' if species=='fox' else 'FurBadger' if species=='badger' else 'FurSlate'
    tube(hips,'Waist',[(0,0,-.10),(0,0,.05),(0,0,.14)],[.15,.16,.13],'Leather',12)
    ellipse(hips,'Waist belt',(0,0,.07),.177,.125,.025,'LeatherEdge',12)
    box(hips,'Belt buckle',(0,-.14,.07),(.10,.03,.073),'Bronze',.008)
    tabard(hips)
    chest=group('ChestPivot',(0,0,.78),root)
    tube(chest,'Tunic',[(0,0,-.13),(0,0,.02),(0,0,.15),(0,0,.26)],[(.135,.108),(.185,.13),(.23,.145),(.12,.10)],'Banner',12)
    tube(chest,'Neck',[(0,.005,.22),(0,.003,.35),(0,.0,.41)],[.105,.099,.093],main,10)
    # Quilted collars and sculpted armour plates.
    if kind=='Infantry':
        outline=[(-.185,.17),(-.13,.25),(0,.20),(.13,.25),(.185,.17),(.15,-.04),(0,-.15),(-.15,-.04)]
        plate(chest,'Breastplate rim',outline,-.134,.045,'Bronze',.010,curve=lambda x,z:abs(x)*.14)
        plate(chest,'Breastplate',[(x*.83,z*.81) for x,z in outline],-.159,.038,'SteelDark',.010,curve=lambda x,z:abs(x)*.12)
        for z in (-.02,.035,.09):
            stripe(chest,'Forged ribs',[(-.11,-.176,z),(0,-.19,z-.026),(.11,-.176,z)],.014,'SteelRim')
    else:
        for s in (-1,1):
            stripe(chest,'Cross harness',[(s*.17,-.115,.20),(s*.084,-.147,.075),(0,-.16,-.035),(-s*.10,-.115,-.14)],.048,'Leather')
        diamond(chest,'Bronze clasp',(0,-.179,.035),(.043,.015,.052),'Bronze')
    head=animal_head(chest,species)
    if kind=='Infantry':
        # Broad open-face ridge helmet leaves the animal muzzle visible.
        sphere(head,'Helmet dome',(0,.026,.176),(.166,.15,.114),'SteelDark',14,9)
        stripe(head,'Helmet ridge',[(0,-.117,.226),(0,-.042,.278),(0,.092,.262)],.041,'SteelRim')
        for s in (-1,1):plate(head,'Cheek guard',[(s*.14,.17),(s*.17,.12),(s*.15,.025),(s*.12,.065)],-.022,.045,'Steel',.006)
    if kind=='Archers':
        sphere(head,'Soft hood',(0,.054,.148),(.172,.139,.155),'ClothHood',14,10)
        for side in (-1,1):
            plate(head,'Hood edge',[(side*.136,.14),(side*.17,.12),(side*.155,-.015),(side*.114,.016)],-.034,.04,'ClothHood',.006)
    for side in (-1,1):
        label='L' if side<0 else 'R'
        leg=group('Leg'+label+'Pivot',(side*.105,0,.57),root)
        # bent digitigrade legs; mounted rider has thighs extended to sides
        y=.035 if not mounted else .22
        x=.033*side if not mounted else .10*side
        tube(leg,'Thigh',[(0,0,0),(x*.5,-.045,-.18),(x,-.025,-.28)],[.095,.086,.065],'Leather',10)
        knee=group('Knee'+label+'Pivot',(x,-.025,-.28),leg)
        tube(knee,'Calf',[(0,0,0),(side*.02,y,-.15),(side*.028,y,-.22)],[.068,.056,.045],main,10)
        sphere(knee,'Boot',(side*.025,y-.065,-.225),(.074,.116,.053),'Leather',12,8)
        plate(knee,'Shin plate',[(-.048,.005),(.048,.005),(.05,-.10),(0,-.18),(-.048,-.10)],-.045,.028,'SteelDark',.005)
        arm=group('Arm'+label+'Pivot',(side*.227,0,.18),chest)
        tube(arm,'Upper arm',[(0,0,0),(side*.06,-.015,-.09),(side*.065,-.055,-.19)],[.084,.079,.061],main,10)
        if kind=='Infantry':
            sphere(arm,'Pauldrons',(side*.015,0,-.018),(.126,.112,.064),'SteelDark',12,8)
            ellipse(arm,'Pauldron rim',(side*.015,0,-.030),.115,.102,.015,'Bronze',12)
        else:sphere(arm,'Leather shoulder',(side*.025,.015,-.025),(.092,.10,.071),'LeatherEdge',12,8)
        hand=group('Hand'+label+'Pivot',(side*.065,-.055,-.19),arm)
        # Arms carry gear forward of the chest.
        tube(hand,'Forearm',[(0,0,0),(side*.012,-.09,-.045),(side*.009,-.18,-.019)],[.060,.052,.042],'Leather',10)
        sphere(hand,'Paw',(side*.008,-.197,-.016),(.052,.064,.048),main,10,7)
        if side==-1 and kind=='Infantry':
            shield=group('ShieldPivot',(-.025,-.19,-.015),hand)
            outline=[(-.13,.125),(0,.176),(.13,.125),(.15,-.015),(.09,-.16),(0,-.22),(-.09,-.16),(-.15,-.015)]
            plate(shield,'Shield rim',outline,-.071,.045,'Bronze',.009,curve=lambda x,z:abs(x)*.13)
            plate(shield,'Shield face',[(x*.83,z*.86) for x,z in outline],-.097,.036,'Banner',.008,curve=lambda x,z:abs(x)*.115)
            diamond(shield,'Shield crest',(0,-.125,.02),(.048,.024,.074),'Gold')
            for side2 in (-1,1):stripe(shield,'Crest wing',[(0,-.126,-.014),(side2*.064,-.116,.038),(side2*.04,-.113,.091)],.016,'Gold')
        if side==1 and kind=='Infantry':
            weapon=group('WeaponPivot',(.01,-.20,-.01),hand)
            cylinder_between(weapon,'Sword grip',(0,0,-.10),(0,0,.07),.024,'Leather',8)
            box(weapon,'Crossguard',(0,0,.08),(.15,.053,.04),'Bronze',.008)
            plate(weapon,'Short steel blade',[(-.047,.10),(.047,.10),(.039,.38),(0,.49),(-.039,.38)],0,.024,'Silver',.005)
        if side==-1 and kind=='Archers':
            weapon=group('WeaponPivot',(0,-.21,0),hand)
            points=[(0,(-.09+.18*(1-(i/8*2-1)**2)),(i/8*2-1)*.37) for i in range(9)]
            tube(weapon,'Laminated bow',points,[.012,.017,.021,.026,.033,.026,.021,.017,.012],'OakLight',8)
            cylinder_between(weapon,'Bow string',points[0],points[-1],.005,'Rope',6)
            group('ProjectileAnchor',(0,-.05,.045),weapon)
        if side==1 and kind=='Cavalry':
            weapon=group('WeaponPivot',(0,-.19,0),hand)
            cylinder_between(weapon,'Lance shaft',(0,.34,-.32),(0,-.74,.43),.023,'OakLight',9)
            tube(weapon,'Spear point',[(0,-.69,.39),(0,-.82,.49),(0,-.94,.57)],[.033,.049,.002],'Silver',8)
            flag=[(-.035,.34),(-.035,.02),(.19,.12),(.10,.23),(.19,.32)]
            plate(weapon,'Lance pennant',flag,-.47,.016,'Banner',.002)
    if kind=='Archers':
        q=group('QuiverPivot',(.08,.14,.03),chest);q.rotation_euler=(.16,-.22,.10)
        tube(q,'Leather quiver',[(0,0,-.17),(0,0,.13),(0,0,.24)],[.068,.08,.087],'Leather',10)
        ellipse(q,'Quiver ring',(0,0,.237),.086,.086,.018,'Bronze',12)
        for i in range(4):
            x=(i%2-.5)*.065;y=(i//2-.5)*.05
            cylinder_between(q,'Arrow shaft',(x,y,.02),(x,y,.42-i*.012),.007,'OakLight',6)
            plate(q,'Fletching',[(x-.018,.32),(x+.018,.33),(x+.018,.42-i*.012),(x,.39)],y,.004,'FurCream',.001)
        tail=group('TailPivot',(0,.10,-.035),hips)
        tube(tail,'Fox tail',[(0,0,0),(0,.20,-.085),(.07,.33,-.16),(.12,.43,-.15),(.14,.50,-.12)],[.057,.075,.10,.068,.005],'FurFox',10)
        tuft(tail,'Tail tip',(.09,.35,-.16),(.15,.51,-.12),.065,'FurCream',.008)
    return root

def infantry(r):soldier(r,'Infantry','badger')
def archers(r):soldier(r,'Archers','fox')

def cavalry(r):
    mount=group('MountPivot',(0,0,.52),r)
    # Distinct stocky boar mount with articulated hooves, curved head and tusks.
    tube(mount,'Boar torso',[(0,.45,.03),(0,.28,.08),(0,-.05,.095),(0,-.35,.085),(0,-.48,.04)],[(.19,.21),(.30,.28),(.33,.29),(.27,.26),(.15,.17)],'FurBoar',16)
    h=group('MountHeadPivot',(0,-.44,.06),mount)
    tube(h,'Boar head',[(0,.04,.085),(0,-.12,.06),(0,-.32,-.015),(0,-.44,-.02)],[(.19,.18),(.18,.16),(.12,.09),(.11,.084)],'FurBoarDark',12)
    sphere(h,'Snout',(0,-.457,-.02),(.12,.051,.084),'EarInside',12,8)
    for s in (-1,1):
        sphere(h,'Nostril',(s*.045,-.497,-.01),(.022,.009,.025),'FurInk',8,6)
        sphere(h,'Eye',(s*.137,-.204,.079),(.032,.028,.025),'Amber',10,7)
        tube(h,'Boar ear',[(s*.12,-.025,.16),(s*.17,.023,.27),(s*.18,.038,.32)],[.058,.037,.003],'FurBoar',8)
        tube(h,'Ivory tusk',[(s*.098,-.29,-.087),(s*.16,-.35,-.055),(s*.18,-.36,.018),(s*.154,-.35,.098)],[.034,.029,.017,.002],'Ivory',10)
    for j in range(6):
        y=-.30+j*.12;tuft(mount,'Bristled mane',(0,y,.28),(0,y+.065,.40),.073,'FurBoarDark',.005)
    for side in (-1,1):
        for end in (-1,1):
            name=('Front' if end<0 else 'Rear')+('L' if side<0 else 'R')
            leg=group('Mount'+name+'Pivot',(side*.19,end*.31,-.11),mount)
            tube(leg,'Boar leg',[(0,0,0),(side*.02,.035,-.17),(side*.023,0,-.33)],[.09,.06,.048],'FurBoarDark',10)
            box(leg,'Cloven hoof',(side*.023,-.025,-.35),(.11,.125,.075),'FurInk',.008)
    tail=group('MountTailPivot',(0,.43,.075),mount)
    tube(tail,'Curled tail',[(0,0,0),(.025,.14,.09),(.07,.16,.15),(.09,.095,.17)],[.033,.028,.023,.007],'FurBoarDark',8)
    # Saddle leather and faction blanket; rider is parented to the saddle's animated root.
    box(mount,'Saddle blanket',(0,.07,.295),(.59,.53,.06),'Banner',.016)
    for s in (-1,1):
        plate(mount,'Saddle skirt',[(s*.24,.25),(s*.31,.23),(s*.34,.10),(s*.27,.05)],.03,.30,'Banner',.01)
        stripe(mount,'Harness',[(s*.19,-.36,.17),(s*.29,-.30,.02),(s*.24,-.22,-.17)],.045,'Leather')
    box(mount,'Leather saddle',(0,.09,.365),(.37,.35,.12),'LeatherEdge',.035)
    rider=group('RiderSeat',(0,.10,.30),mount)
    char=soldier(rider,'Cavalry','wolf',True);char.scale=(.66,.66,.66)
    # Rider root is offset downward so the seated pose fits the saddle.
    char.location.z=-.31

def siege(r):
    chassis=group('ChassisPivot',(0,0,.27),r)
    for s in (-1,1):
        box(chassis,'Oak side beam',(s*.27,0,0),(.105,1.20,.125),'Oak',.015)
        box(chassis,'Iron rail',(s*.27,0,.065),(.11,1.16,.028),'SteelDark',.005)
        for y in (-.47,.45):
            box(chassis,'Crossbrace',(0,y,-.01),(.67,.11,.10),'OakLight',.012)
            wheel=group(('Front' if y<0 else 'Rear')+('L' if s<0 else 'R')+'WheelPivot',(s*.37,y,-.06),chassis)
            # Wheel lies in Y/Z plane, rotates around X.
            points=[(0,.19*cos(i*2*pi/16),.19*sin(i*2*pi/16)) for i in range(17)]
            tube(wheel,'Iron wheel rim',points,[.024]*len(points),'SteelDark',8)
            points=[(0,.157*cos(i*2*pi/16),.157*sin(i*2*pi/16)) for i in range(17)]
            tube(wheel,'Oak wheel',points,[.028]*len(points),'OakLight',8)
            for i in range(6):
                ang=i*pi/3;cylinder_between(wheel,'Wheel spoke',(0,0,0),(0,.15*cos(ang),.15*sin(ang)),.022,'Oak',8)
            cylinder_between(wheel,'Axle cap',(-.053,0,0),(.053,0,0),.052,'Bronze',10)
        box(chassis,'Diagonal support',(s*.20,.16,.22),(.095,.62,.10),'Oak',.012,rot=(.64,0,0))
    stand=group('LauncherPivot',(0,.04,.31),chassis)
    box(stand,'Ballista bed',(0,-.02,.06),(.20,.91,.105),'OakLight',.014)
    box(stand,'Steel bolt track',(0,-.05,.126),(.068,.84,.04),'SteelDark',.007)
    for s in (-1,1):
        tube(stand,'Curved bow arm',[(0,-.25,.12),(s*.21,-.24,.13),(s*.44,-.12,.15),(s*.50,.05,.17)],[.049,.047,.035,.019],'OakLight',10)
        cylinder_between(stand,'Tension rope',(s*.50,.05,.17),(0,.24,.145),.011,'Rope',8)
    bolt=group('BoltPivot',(0,-.18,.15),stand)
    cylinder_between(bolt,'Heavy shaft',(0,.25,0),(0,-.27,0),.014,'OakLight',8)
    tube(bolt,'Bolt head',[(0,-.25,0),(0,-.37,0),(0,-.43,0)],[.022,.048,.002],'Silver',8)
    for s in (-1,1):plate(bolt,'Bolt fletch',[(0,-.028),(s*.045,-.022),(s*.045,.023),(0,.035)],.18,.005,'FurCream',.001)
    group('ProjectileAnchor',(0,-.37,.155),stand)
    box(chassis,'Ammunition crate',(0,.38,.090),(.39,.27,.21),'Oak',.015)
    for s in (-1,1):
        box(chassis,'Iron crate strap',(s*.127,.38,.205),(.04,.27,.027),'SteelDark',.004)
    flag=group('FlagPivot',(.23,.46,.30),chassis)
    cylinder_between(flag,'Banner staff',(0,0,0),(0,0,.65),.021,'OakLight',8)
    shape=[(.025,.60),(.29,.60),(.25,.32),(.15,.38),(.025,.32)]
    plate(flag,'Faction pennant',shape,0,.018,'Banner',.004)
    diamond(flag,'Banner crest',(.13,-.016,.47),(.046,.007,.062),'Gold')
    sphere(flag,'Staff finial',(0,0,.66),(.038,.038,.047),'Gold',10,7)

MODELS={'Infantry':infantry,'Archers':archers,'Cavalry':cavalry,'Siege':siege}
def build_model(name):
    r=group(name+'Root');anchors(r);MODELS[name](r);return r

def optimize(root,ratio):
    apply_and_merge(root)
    for ob in descendants(root):
        if ob.type!='MESH':continue
        bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
        if len(ob.data.polygons)>60:
            mod=ob.modifiers.new('Mobile triangle reduction','DECIMATE');mod.ratio=ratio
            bpy.ops.object.modifier_apply(modifier=mod.name)

def export(name,root):
    bpy.ops.object.select_all(action='DESELECT');root.select_set(True)
    for ob in descendants(root):ob.select_set(True)
    bpy.context.view_layer.objects.active=root
    path=OUT/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',global_scale=1,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=True,path_mode='AUTO')
    meshes=[o for o in descendants(root) if o.type=='MESH']
    tris=sum(sum(len(p.vertices)-2 for p in m.data.polygons) for m in meshes)
    required=['GroundAnchor','UpAnchor','FrontAnchor']
    if name=='Siege':required+=['LauncherPivot','BoltPivot','FrontLWheelPivot','FrontRWheelPivot','RearLWheelPivot','RearRWheelPivot','ProjectileAnchor']
    else:
        required+=['ChestPivot','HeadPivot','LegLPivot','LegRPivot','KneeLPivot','KneeRPivot','ArmLPivot','ArmRPivot','WeaponPivot']
        if name=='Archers':required+=['ProjectileAnchor','TailPivot']
        if name=='Cavalry':required+=['MountPivot','MountHeadPivot','MountFrontLPivot','MountFrontRPivot','MountRearLPivot','MountRearRPivot']
    return dict(file=path.name,triangles=tris,mesh_objects=len(meshes),anchors=required)

def preview():
    clear()
    positions=[('Infantry',(-2.8,0,0)),('Archers',(-.9,0,0)),('Cavalry',(1.05,0,0)),('Siege',(3.05,0,0))]
    for i,(name,loc) in enumerate(positions):
        bpy.ops.import_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_image_search=False)
        roots=[o for o in bpy.context.selected_objects if o.parent is None]
        for r in roots:r.location+=Vector(loc);r.rotation_euler.z+=math.radians(12 if i%2==0 else -15)
    bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.035))
    floor=bpy.context.object;mat=bpy.data.materials.new('Forest floor');mat.use_nodes=True;mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.063,.10,.09,1);floor.data.materials.append(mat)
    for name,pos,power,size,color in [('Key',(-3,-6,7),1250,5,(1,.8,.62)),('Fill',(5,-3,5),850,5,(.56,.76,1)),('Rim',(0,4,5),1300,5,(.52,.77,1))]:
        data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=color
        o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=pos;w.look_at(o,(0,0,.65))
    data=bpy.data.cameras.new('Troop review');cam=bpy.data.objects.new('Troop review',data);bpy.context.collection.objects.link(cam)
    cam.location=(2.7,-13,6.0);w.look_at(cam,(0,0,.65));data.type='ORTHO';data.ortho_scale=8.5
    s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=False
    s.render.resolution_x=1200;s.render.resolution_y=620;s.render.resolution_percentage=100;s.world.color=(.10,.10,.10)
    s.render.filepath=str(w.PREVIEW/'troops_export_roundtrip.png');s.render.image_settings.file_format='PNG'
    bpy.ops.render.render(write_still=True)

if __name__=='__main__':
    clear();results=[]
    for name in MODELS:
        root=build_model(name);optimize(root,.44 if name=='Cavalry' else .50)
        results.append(export(name,root));clear()
    (OUT/'model_manifest.json').write_text(json.dumps(results,indent=2))
    print('TROOP_MODELS',json.dumps(results),flush=True)
    if '--preview' in sys.argv:preview()
