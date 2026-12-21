"""Original stylized wolf hero mesh family. Run with Blender 4.3+ in background.
Six mobile-oriented mesh assets, local animated groups, PBR-ready material palette.
No third-party models/assets. Front is Blender -Y; Z is up.
"""
import bpy, math, sys, json
from mathutils import Vector
from pathlib import Path
from math import sin,cos,pi
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Resources/Models/Wolf';OUT.mkdir(parents=True,exist_ok=True)
PREVIEW=ROOT.parent/'art_review';PREVIEW.mkdir(exist_ok=True)
PALETTE={
'FurSlate':((.115,.132,.15),0,.76),'FurShadow':((.064,.077,.091),0,.79),'FurTip':((.24,.23,.22),0,.77),'FurCream':((.47,.405,.33),0,.82),
'EarInside':((.38,.22,.20),0,.85),'Nose':((.052,.043,.039),0,.34),'EyeWhite':((.9,.85,.65),0,.44),'Amber':((.9,.43,.055),.1,.38),'Pupil':((.025,.02,.016),0,.25),
'Leather':((.125,.063,.033),0,.84),'LeatherEdge':((.26,.13,.055),0,.71),'Steel':((.35,.41,.46),.8,.32),'SteelDark':((.12,.18,.23),.75,.38),'Silver':((.64,.72,.76),.78,.24),
'Bronze':((.53,.28,.095),.72,.33),'Gold':((.72,.45,.135),.72,.27),'Cloth':((.058,.19,.34),0,.83),'ClothLight':((.09,.28,.48),0,.75),
'AccentGem':((.05,.61,.86),.38,.24),'AccentRune':((.03,.63,.87),.25,.3),'AccentInlay':((.10,.34,.43),.35,.38)
}
MATS={}
def material(key):
    if key in MATS and MATS[key].name in bpy.data.materials:return MATS[key]
    col,metal,rough=PALETTE[key]
    m=bpy.data.materials.new('BNB_'+key);m.diffuse_color=(*col,1);m.use_nodes=True
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*col,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
    if key in ('AccentGem','AccentRune'):
        bs.inputs['Emission Color'].default_value=(*col,1);bs.inputs['Emission Strength'].default_value=.65 if key=='AccentGem' else .45
    MATS[key]=m;return m
def group(name,loc=(0,0,0),parent=None):
    ob=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(ob)
    ob.empty_display_type='PLAIN_AXES';ob.empty_display_size=.09
    if parent:ob.parent=parent
    ob.location=loc;return ob
def attach(ob,p,name,mat):
    ob.name=name;ob.parent=p
    ob.data.materials.clear();ob.data.materials.append(material(mat));return ob
def shade(ob,smooth=True):
    for poly in ob.data.polygons:poly.use_smooth=smooth
def mesh(p,name,vertices,faces,mat,smooth=False,bevel=0):
    me=bpy.data.meshes.new(name);me.from_pydata(vertices,[],faces);me.update()
    ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);attach(ob,p,name,mat)
    shade(ob,smooth)
    # Correct closed mesh winding; non-watertight fabric is deliberately double-sided in Unity.
    if bevel>0:
        md=ob.modifiers.new('Edge radii','BEVEL');md.width=bevel;md.segments=2
        md=ob.modifiers.new('Weighted normals','WEIGHTED_NORMAL');md.keep_sharp=True
    return ob
def sphere(p,name,loc,scale,mat,seg=16,rings=10,rot=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings,location=(0,0,0))
    ob=bpy.context.object;attach(ob,p,name,mat);ob.location=loc;ob.scale=scale;ob.rotation_euler=rot;shade(ob)
    return ob
def box(p,name,loc,size,mat,bevel=.012,rot=(0,0,0)):
    # baked size for predictable bevel width
    x,y,z=(d/2 for d in size)
    v=[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
    f=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
    o=mesh(p,name,v,f,mat,False,bevel);o.location=loc;o.rotation_euler=rot;return o
def tube(p,name,points,radii,mat,n=12,smooth=True):
    """Elliptical sections perpendicular to a curved centreline."""
    pts=[Vector(v) for v in points];v=[];f=[]
    for i,pt in enumerate(pts):
        t=(pts[min(len(pts)-1,i+1)]-pts[max(0,i-1)]).normalized()
        axis=Vector((1,0,0))
        if abs(t.dot(axis))>.94:axis=Vector((0,1,0))
        u=(axis-t*t.dot(axis)).normalized();w=t.cross(u).normalized()
        rr=radii[i];a,b=rr if isinstance(rr,tuple) else (rr,rr)
        for j in range(n):
            h=j*2*pi/n;v.append(tuple(pt+u*(a*cos(h))+w*(b*sin(h))))
    for i in range(len(pts)-1):
        for j in range(n):
            k=(j+1)%n;f.append((i*n+j,i*n+k,(i+1)*n+k,(i+1)*n+j))
    f.append(tuple(reversed(range(n))));f.append(tuple((len(pts)-1)*n+i for i in range(n)))
    return mesh(p,name,v,f,mat,smooth)
def tuft(p,name,base,tip,width,mat,bend=.08):
    a=Vector(base);b=Vector(tip);off=b-a
    ctr=a+off*.44+Vector((0,bend,0))
    return tube(p,name,[a,ctr,a+off*.82,b],[(width*.53,width*.35),(width,width*.53),(width*.50,width*.28),(.003,.003)],mat,8,True)
def ellipse(p,name,loc,rx,ry,r,mat,n=20):
    pts=[Vector((loc[0]+rx*cos(i*2*pi/n),loc[1]+ry*sin(i*2*pi/n),loc[2])) for i in range(n)]
    pts.append(pts[0])
    return tube(p,name,pts,[r]*len(pts),mat,7,True)
def plate(p,name,xz,y,depth,mat,bevel=.012,curve=None):
    """Extruded custom armour/fabric polygon in local X/Z coordinates."""
    n=len(xz);v=[]
    for side in (-1,1):
        for x,z in xz:
            yy=y+(curve(x,z) if curve else 0)+side*depth/2
            v.append((x,yy,z))
    # Front (-Y) outlines must be counterclockwise when viewed from front.
    f=[tuple(range(n)),tuple(n+i for i in reversed(range(n)))]
    for i in range(n):j=(i+1)%n;f.append((i,i+n,j+n,j))
    # Blender automatically handles mesh normals; recalc in export fix for all closed mesh groups.
    return mesh(p,name,v,f,mat,False,bevel)
def diamond(p,name,loc,scale,mat):
    x,y,z=scale;vs=[(0,0,z),(x,0,0),(0,0,-z),(-x,0,0),(0,-y,0),(0,y,0)]
    fs=[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(1,0,5),(2,1,5),(3,2,5),(0,3,5)]
    ob=mesh(p,name,vs,fs,mat);ob.location=loc;return ob
def stripe(p,name,points,width,mat):
    # Ribbon of leather following the chest; thickness visible as a thin bevel.
    pts=[Vector(v) for v in points]
    v=[]
    for i,pos in enumerate(pts):
        d=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
        perp=Vector((d.z,0,-d.x)).normalized()*width/2
        v.extend([tuple(pos-perp),tuple(pos+perp)])
    f=[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(pts)-1)]
    ob=mesh(p,name,v,f,mat,True)
    md=ob.modifiers.new('Leather thickness','SOLIDIFY');md.thickness=.014
    md=ob.modifiers.new('Rounded edges','BEVEL');md.width=.006;md.segments=2
    return ob
def pauldron(p,name,loc,rx,ry,rz,accent,rank):
    x,y,z=loc;v=[];f=[];rings=5;n=20
    for i in range(rings):
        theta=.08+(pi*.53-.08)*i/(rings-1)
        for j in range(n):
            a=j*2*pi/n;v.append((x+rx*sin(theta)*cos(a),y+ry*sin(theta)*sin(a),z+rz*cos(theta)))
    for i in range(rings-1):
        for j in range(n):
            k=(j+1)%n;f.append((i*n+j,(i+1)*n+j,(i+1)*n+k,i*n+k))
    f.append(tuple(reversed(range(n))));f.append(tuple((rings-1)*n+i for i in range(n)))
    o=mesh(p,name,v,f,'Bronze' if rank==1 else 'SteelDark',True)
    ellipse(p,name+'_Rim',(x,y,z-.022),rx*1.01,ry*1.01,.024,accent)
    if rank>=2:
        ellipse(p,name+'_Upper',(x,y,z+rz*.52),rx*.86,ry*.86,.012,accent)
        diamond(p,name+'_Stone',(x,y-ry-.008,z+.05),(.062,.022,.083),'AccentGem')
    return o
def sword(parent,star,side=-1):
    # Sword sits in left paw; grip axis slopes down and away from body.
    g=group('SwordPivot',(side*.015,-.035,-.025),parent);g.rotation_euler=(math.radians(-9),math.radians(30),math.radians(-9))
    tube(g,'Wrapped grip',[(0,0,.05),(0,0,-.09),(0,0,-.15)],[.037,.038,.032],'Leather',10)
    for i in range(4):ellipse(g,'Grip band',(0,0,.045-i*.045),.037,.037,.007,'LeatherEdge',12)
    diamond(g,'Pommel',(0,0,.09),(.055,.043,.058),'Bronze' if star else 'Steel')
    gripmat='Bronze' if star else 'Steel'
    box(g,'Guard',(0,0,-.15),(.25,.10,.075),gripmat,.018)
    if star>=3:
        for x in (-.11,.11):
            tuft(g,'Guard wing',(x*.55,0,-.15),(x*1.5,0,-.23),.035,'Gold')
        diamond(g,'Guard gem',(0,-.055,-.15),(.047,.023,.050),'AccentGem')
    # True rhombic-section sharpened blade.
    widths=[.070,.089 if star>=2 else .068,.073,.040,.001]
    zs=[-.18,-.30,-.70,-.83,-.91]
    if star==5:widths[1]=.107;zs[-1]=-.99
    vs=[];fs=[]
    for z,w in zip(zs,widths):vs += [(-w,0,z),(0,-.026,z),(w,0,z),(0,.026,z)]
    for i in range(len(zs)-1):
        for j in range(4):fs.append((i*4+j,i*4+(j+1)%4,(i+1)*4+(j+1)%4,(i+1)*4+j))
    fs += [(3,2,1,0),(16,17,18,19)]
    blade=mesh(g,'Forged blade',vs,fs,'Silver',False)
    blade.data.materials.append(material('Steel'))
    for i,face in enumerate(blade.data.polygons):face.material_index=0 if i%4 in (0,3) else 1
    if star>=1:
        stripe(g,'Blade rune',[(0,-.028,-.27),(0,-.028,-.45),(0,-.028,-.69),(0,-.026,-.80)],.015 if star<4 else .027,'AccentRune')
    if star>=4:
        for x in (-1,1):stripe(g,'Engraved blade vein',[(x*.04,-.017,-.30),(x*.025,-.023,-.45),(x*.038,-.015,-.60)],.012,'AccentRune')
    return g
def cape(p,star):
    g=group('CapePivot',(0,.19,.30),p)
    # flowing cloth with a broad semicircular back and long, flared lower folds
    nx,ny=10,9;v=[]
    for j in range(ny):
        t=j/(ny-1);width=.37+(.38 if star==5 else .25 if star>=4 else .14)*t
        for i in range(nx):
            u=i/(nx-1)*2-1
            z=-(1.33 if star==5 else 1.18)*t+.18*abs(u)*t**2
            y=.01+.26*t+.08*cos(u*3*pi)*(.1+.9*t)+.09*(1-u*u)
            x=u*width+.10*t*t
            v.append((x,y,z))
    fs=[]
    for j in range(ny-1):
        for i in range(nx-1):
            a=j*nx+i;fs.append((a,a+1,a+1+nx,a+nx))
    ob=mesh(g,'Woven cloak',v,fs,'Cloth',True);md=ob.modifiers.new('Fabric thickness','SOLIDIFY');md.thickness=.018
    md=ob.modifiers.new('Soft folds','SUBSURF');md.levels=1
    for i in (0,nx-1):
        path=[v[j*nx+i] for j in range(ny)];tube(g,'Cape edge',path,[.011]*len(path),'Gold',7)
    path=v[(ny-1)*nx:];tube(g,'Cape hem',path,[.013]*len(path),'Gold',7)
    return g
def create_wolf(star):
    r=group('WolfRoot')
    hips=group('HipsPivot',(0,0,.99),r)
    chest=group('ChestPivot',(0,0,1.37),r)
    # Athletic silhouette: long, tapered legs and a muscular torso narrower at the waist.
    tube(hips,'Pelvis',[(0,0,-.16),(0,0,-.06),(0,0,.12),(0,0,.23)],[(.20,.16),(.265,.185),(.25,.18),(.20,.145)],'FurShadow',20)
    core=tube(chest,'Athletic torso',[(0,0,-.27),(0,0,-.15),(0,0,.02),(0,-.004,.21),(0,.015,.35),(0,.025,.48)],[(.19,.15),(.22,.18),(.30,.20),(.365,.23),(.31,.20),(.17,.14)],'FurSlate',24)
    for side in (-1,1):
        sphere(chest,'Pectoral',(.135*side,-.125,.12),(.18,.074,.17),'FurTip',20,12,rot=(0,side*.10,0))
        for i in range(2):
            sphere(chest,'Abdominal plane',(side*(.08+.02*i),-.162,-.04-i*.105),(.095,.06,.08),'FurShadow',16,9)
    tube(chest,'Neck',[(0,.015,.30),(0,.015,.43),(0,-.014,.57)],[(.20,.18),(.18,.17),(.16,.14)],'FurSlate',16)
    # Light mane under jaw, layered tapered locks behind cheeks and along collar.
    sphere(chest,'Mane base',(0,-.105,.405),(.238,.135,.183),'FurCream',20,12)
    for i in range(5):
        x=(i-2)*.081
        tuft(chest,'Mane lock',(x,-.15,.43),(x*1.15,-.205,.25-abs(x)*.13),.047,'FurCream' if i%2==0 else 'FurTip',-.026)
    for side in (-1,1):
        for i in range(3):
            a=(side*(.15+.029*i),.025+i*.03,.40-i*.05)
            b=(side*(.36+.045*i),.075+i*.03,.24-i*.08)
            tuft(chest,'Shoulder ruff',a,b,.075 if star<3 else .09,'FurCream' if star>=3 else 'FurTip',.018)
    # Hero has a carefully shaped canine head. Facial parts sit under the animated head pivot.
    head=group('HeadPivot',(0,-.018,.56),chest)
    sphere(head,'Cranium',(0,.012,.115),(.222,.203,.245),'FurSlate',24,16)
    sphere(head,'Forehead',(0,-.035,.222),(.168,.160,.142),'FurSlate',20,12)
    for side in (-1,1):
        sphere(head,'Cheek',(side*.125,-.064,.035),(.107,.141,.112),'FurCream',20,12)
        # Stylized cheek tufts point back and sideways, producing the wolf silhouette.
        for i in range(3):
            tuft(head,'Cheek fringe',(side*.13,.005,.10-i*.07),(side*(.239+.018*i),.12+i*.027,.06-i*.075),.065,'FurTip' if i==0 else 'FurCream',.028)
    # Long muzzle, brow and black nose; lower jaw split by a dark mouth seam.
    tube(head,'Upper snout',[(0,-.105,.105),(0,-.20,.064),(0,-.305,.052),(0,-.405,.048)],[(.147,.108),(.135,.092),(.110,.075),(.082,.061)],'FurCream',20)
    sphere(head,'Nose',(0,-.418,.074),(.090,.046,.050),'Nose',20,12)
    sphere(head,'Lower jaw',(0,-.242,-.015),(.112,.166,.050),'FurCream',20,10)
    # Thin tapered jawline curves at both sides.
    for side in (-1,1):
        tube(head,'Mouth line',[(side*.119,-.145,-.004),(side*.112,-.23,-.025),(side*.081,-.358,-.014)],[(.009,.009),(.009,.009),(.004,.004)],'Nose',6)
    # Ear outer wedge with real tapered volume and soft inner inset.
    for side in (-1,1):
        ear=group('Ear'+str(side),(side*.137,.012,.275),head)
        ear.rotation_euler=(math.radians(8),math.radians(side*13),math.radians(-side*5))
        tube(ear,'Long wolf ear',[(0,0,0),(0,.004,.075),(side*.015,.018,.135),(side*.029,.02,.209)],[(.087,.047),(.077,.045),(.051,.032),(.004,.005)],'FurSlate',10)
        tube(ear,'Inner ear',[(0,-.043,.035),(0,-.038,.090),(side*.013,-.015,.142),(side*.02,.003,.185)],[(.049,.012),(.047,.013),(.027,.010),(.003,.003)],'EarInside',8)
        tuft(ear,'Ear fringe',(-side*.019,-.035,.005),(-side*.037,-.055,.09),.032,'FurCream',-.018)
        # Almond inset eyes angled to the head, plus a pronounced brow ridge.
        eye=group('Eye'+str(side),(side*.142,-.165,.171),head);eye.rotation_euler=(math.radians(4),math.radians(-side*8),math.radians(side*19))
        sphere(eye,'Eye socket',(0,0,0),(.074,.024,.039),'FurShadow',20,12)
        sphere(eye,'Ivory eye',(0,-.017,0),(.055,.016,.020),'EyeWhite',20,12)
        sphere(eye,'Golden iris',(-side*.005,-.035,0),(.025,.009,.022),'Amber',20,12)
        sphere(eye,'Pupil',(-side*.005,-.045,0),(.011,.005,.017),'Pupil',14,10)
        sphere(eye,'Catchlight',(-side*.012,-.05,.012),(.007,.004,.007),'EyeWhite',10,8)
        tuft(head,'Brow',(side*.069,-.155,.211),(side*.206,-.145,.229),.043,'FurShadow',-.017)
        tuft(head,'Cream eyebrow',(side*.084,-.177,.207),(side*.194,-.170,.236),.023,'FurCream',-.016)
    # Forehead tufts and sideburns; no human hair.
    for i in range(3):
        x=(i-1)*.063
        tuft(head,'Crown fur',(x,.094,.280),(x*1.45,.19,.347-abs(x)*.10),.046,'FurTip',.014)
    # Arms with subtle anatomical bends, leather gloves and bracers.
    arms=[]
    for side in (-1,1):
        arm=group('ArmLPivot' if side<0 else 'ArmRPivot',(side*.345,.006,.27),chest);arms.append(arm)
        tube(arm,'Upper arm',[(0,0,0),(side*.075,.012,-.13),(side*.13,-.004,-.30),(side*.16,-.035,-.38)],[(.130,.135),(.145,.13),(.111,.105),(.087,.09)],'FurSlate',16)
        sphere(arm,'Biceps',(side*.073,-.066,-.15),(.115,.089,.165),'FurTip',16,10)
        # Forearm mesh contains angular natural fur clumps.
        tube(arm,'Forearm',[(side*.155,-.035,-.35),(side*.186,-.07,-.50),(side*.205,-.095,-.64)],[(.089,.09),(.11,.099),(.069,.074)],'FurSlate',16)
        for i in range(3):
            tuft(arm,'Forearm fur',(side*(.17+.015*i),.014,-.40-.055*i),(side*(.25+.01*i),.027,-.49-.065*i),.035,'FurTip',.003)
        hand=group('PawGrip',(side*.21,-.104,-.69),arm)
        sphere(hand,'Palm',(0,0,0),(.09,.072,.11),'FurShadow',20,12)
        for i in range(4):
            x=(i-1.5)*.039
            sphere(hand,'Finger',(x,-.036,-.041),(.025,.042,.041),'FurCream',12,8)
        sphere(hand,'Thumb',(-side*.078,-.024,-.005),(.038,.047,.066),'FurTip',12,8,rot=(0,-side*.35,0))
        # Wraps follow the wrist taper and show layered seams.
        for i in range(3):
            z=-.51-i*.046;ellipse(arm,'Wrist wrap',(side*(.183+i*.012),-.072-i*.010,z),.105-i*.006,.113-i*.008,.023,'Leather' if i%2==0 else 'LeatherEdge',16)
        if star>=1 and (star>1 or side==-1):
            pauldron(arm,'Forged pauldron',(side*.04,.005,-.028),.194+.018*star,.187+.009*star,.115+.023*star,'Gold' if star>=2 else 'Bronze',star)
            if star>=3:
                pauldron(arm,'Lapped shoulder plate',(side*.092,.012,-.106),.18,.178,.085,'Bronze',star)
            if star>=4:
                pauldron(arm,'Elite layered shield',(side*.108,.013,-.15),.203,.190,.071,'Gold',star)
                for j in range(2):
                    tuft(arm,'Shoulder crest',(side*(.15+j*.031),.023,.07-j*.02),(side*(.29+j*.075),.065,.27-j*.02),.046,'Gold',.026)
        if star>=2:
            x=side*.19;outline=[(x-.088,-.47),(x,-.405),(x+.088,-.47),(x+.070,-.625),(x,-.664),(x-.07,-.625)]
            plate(arm,'Bracer gilt framing',outline,-.145,.039,'Gold',.012)
            inner=[(x+(a-x)*.74,-.535+(b+.535)*.78) for a,b in outline]
            plate(arm,'Bracer inlay',inner,-.172,.026,'SteelDark',.006)
            if star>=3:diamond(arm,'Bracer rune',(x,-.193,-.53),(.034,.013,.055),'AccentGem')
        if side==-1:sword(hand,star)
    # Legs, digitigrade profile with wide, padded feet.
    for side in (-1,1):
        leg=group('LegLPivot' if side<0 else 'LegRPivot',(side*.167,.008,0.97),r)
        tube(leg,'Thigh',[(0,0,.025),(side*.028,-.012,-.15),(side*.054,-.044,-.31),(side*.072,-.053,-.42)],[(.145,.16),(.156,.145),(.117,.116),(.087,.093)],'FurSlate',16)
        sphere(leg,'Knee',(side*.075,-.072,-.39),(.112,.097,.095),'FurTip',16,10)
        tube(leg,'Lower leg',[(side*.074,-.045,-.405),(side*.082,.032,-.55),(side*.086,.066,-.69),(side*.093,.01,-.83)],[(.089,.089),(.105,.098),(.083,.081),(.073,.083)],'FurShadow',16)
        # Paw toes front -Y.
        sphere(leg,'Paw',(side*.098,-.077,-.865),(.139,.181,.095),'FurCream',20,12)
        for toe in range(4):
            x=side*.098+(toe-1.5)*.064
            sphere(leg,'Toe',(x,-.190,-.884),(.039,.074,.049),'FurCream',12,8)
            sphere(leg,'Claw',(x,-.250,-.893),(.020,.040,.022),'Nose',10,8)
        for j in range(3):ellipse(leg,'Ankle wrap',(side*.089,.044-j*.01,-.61-j*.052),.112-j*.012,.106-j*.006,.020,'Leather' if j%2==0 else 'LeatherEdge',16)
        if star>=2:
            x=side*.080;shape=[(x-.095,-.45),(x,-.365),(x+.10,-.45),(x+.075,-.63),(x,-.74),(x-.077,-.63)]
            plate(leg,'Shin armour trim',shape,-.073,.040,'Gold',.013)
            plate(leg,'Shin steel',[(x+(a-x)*.72,-.545+(b+.545)*.80) for a,b in shape],-.10,.03,'SteelDark',.009)
            diamond(leg,'Knee reinforcement',(x,-.125,-.445),(.062,.026,.079),'Steel')
            if star>=4:diamond(leg,'Knee elemental jewel',(x,-.150,-.445),(.032,.017,.041),'AccentGem')
    tail=group('TailPivot',(0,.143,-.01),hips)
    tube(tail,'Full tail',[(0,0,0),(.015,.18,-.17),(.07,.34,-.30),(.18,.46,-.41),(.24,.51,-.52),(.24,.515,-.60)],[(.09,.105),(.115,.13),(.133,.14),(.12,.105),(.075,.069),(.004,.004)],'FurSlate',16)
    tuft(tail,'Tail tip',(.18,.43,-.40),(.25,.52,-.615),.093,'FurCream',.02)
    # Waist belt and a ragged leather tabard, layered leg straps, satchel.
    ellipse(hips,'Wide belt',(0,0,.14),.268,.194,.046,'Leather',28)
    ellipse(hips,'Belt upper border',(0,0,.173),.268,.194,.012,'LeatherEdge',28)
    ellipse(hips,'Belt low border',(0,0,.106),.268,.194,.011,'LeatherEdge',28)
    buckle='Gold' if star>=2 else 'Bronze'
    box(hips,'Buckle frame',(0,-.229,.14),(.177,.046,.137),buckle,.017)
    box(hips,'Buckle recess',(0,-.254,.14),(.112,.025,.080),'Leather',.010)
    if star>=3:diamond(hips,'Belt jewel',(0,-.283,.14),(.058,.024,.065),'AccentGem')
    box(hips,'Satchel',(-.24,-.087,.015),(.175,.115,.215),'Leather',.020,rot=(.06,.18,.16))
    box(hips,'Satchel flap',(-.24,-.151,.061),(.161,.036,.103),'LeatherEdge',.017,rot=(.08,.18,.16))
    for side in (-1,1):
        x=side*.19
        outline=[(x-.112,.085),(x+.10,.075),(x+.125,-.20),(x+.06,-.33),(x+.00,-.26),(x-.065,-.34),(x-.13,-.20)]
        plate(hips,'Leather skirt',outline,-.144,.048,'Leather',.013,curve=lambda x,z:abs(x)*.14)
        if star>=3:
            oa=[(x-.104,.072),(x+.105,.073),(x+.112,-.10),(x,-.25),(x-.10,-.11)]
            plate(hips,'Hip armour edging',oa,-.189,.039,'Bronze',.015)
            plate(hips,'Hip steel plate',[(x+(a-x)*.78,-.075+(b+.075)*.79) for a,b in oa],-.214,.029,'SteelDark',.010)
    if star>=1:
        shape=[(-.096,.08),(.096,.08),(.105,-.26),(0,-.41),(-.105,-.26)]
        plate(hips,'Tabard border',shape,-.197,.022,'Gold' if star>=3 else 'LeatherEdge',.006)
        plate(hips,'Tabard',[(a*.83,-.08+(b+.08)*.92) for a,b in shape],-.212,.020,'Cloth',.005)
        if star>=3:
            diamond(hips,'Tabard emblem',(0,-.232,-.145),(.031,.007,.071),'Gold')
            for side in (-1,1):stripe(hips,'Emblem branch',[(0,-.233,-.15),(side*.046,-.233,-.082),(side*.032,-.233,-.035)],.012,'Gold')
    # Cross harness around armour, distinct silhouette upgrades.
    for side in (-1,1):
        path=[(side*.25,-.174,.31),(side*.16,-.242,.18),(0,-.239,.02),(-side*.15,-.190,-.13),(-side*.19,-.157,-.25)]
        stripe(chest,'Leather harness',path,.075,'Leather')
        stripe(chest,'Harness edging',[(x+side*.023,y-.012,z) for x,y,z in path],.009,'LeatherEdge')
        for x,y,z in path[1:4]:sphere(chest,'Harness rivet',(x,y-.018,z),(.015,.009,.015),'Bronze',10,7)
    if star>=2:
        bs=[(-.25,.18),(-.19,.27),(0,.255),(.19,.27),(.25,.18),(.185,-.05),(0,-.185),(-.185,-.05)]
        plate(chest,'Breastplate gold rim',bs,-.181,.055,'Bronze',.017,curve=lambda x,z:abs(x)*.19)
        plate(chest,'Breastplate dark steel',[(x*.84,z*.81) for x,z in bs],-.224,.043,'SteelDark',.015,curve=lambda x,z:abs(x)*.16)
        for side in (-1,1):
            stripe(chest,'Armour contour',[(0,-.252,-.12),(side*.13,-.238,-.01),(side*.178,-.218,.12)],.017,'Gold')
        diamond(chest,'Chest gem bezel',(0,-.257,.113),(.094,.030,.111),'Gold')
        diamond(chest,'Chest elemental crystal',(0,-.285,.113),(.064,.033,.078),'AccentGem')
    elif star==1:
        diamond(chest,'First awakening medallion',(0,-.271,.09),(.059,.02,.077),'Bronze')
        diamond(chest,'First elemental crystal',(0,-.295,.09),(.041,.018,.056),'AccentGem')
    if star>=3:
        cape(chest,star)
        for side in (-1,1):
            for i in range(4):
                tuft(chest,'White shoulder mantle',(side*(.15+i*.022),.00,.40-i*.030),(side*(.37+i*.022),.13,.29-i*.058),.074,'FurCream',.034)
    if star>=4:
        for side in (-1,1):
            tuft(chest,'Crest ridge',(side*.20,-.08,.27),(side*.34,-.02,.44),.076,'Gold',.036)
            diamond(chest,'Collar gem',(side*.18,-.17,.29),(.047,.018,.066),'AccentGem')
    if star==5:
        # High rank frontal circlet without masking the canine head.
        for side in (-1,1):
            tube(head,'Crown wing',[(side*.08,-.112,.27),(side*.16,-.09,.32),(side*.225,-.025,.35)],[(.026,.025),(.032,.024),(.008,.009)],'Gold',9)
        diamond(head,'Crown crystal',(0,-.137,.29),(.043,.022,.077),'AccentGem')
        # Long tiered crest extensions and rare pale outer mane below the collar.
        for side in (-1,1):
            for i in range(3):
                tuft(chest,'High-rank mantle',(side*(.23+i*.04),.12,.31-i*.035),(side*(.55+i*.075),.30,.21-i*.10),.087,'FurCream',.038)
    return r
def descendants(root):
    result=[]
    for ch in root.children:result.append(ch);result.extend(descendants(ch))
    return result
def apply_and_merge(root):
    # Collapse geometry by animated parent. Retain the explicit transform hierarchy.
    for ob in list(descendants(root)):
        if ob.type!='MESH':continue
        bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
        for mod in list(ob.modifiers):
            try:bpy.ops.object.modifier_apply(modifier=mod.name)
            except RuntimeError:pass
        # Recalculate normals (closed armour parts) without changing material slots.
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
    parents=[root]+[o for o in descendants(root) if o.type=='EMPTY']
    for p in parents:
        objs=[o for o in p.children if o.type=='MESH']
        if not objs:continue
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs:o.select_set(True)
        bpy.context.view_layer.objects.active=objs[0]
        if len(objs)>1:bpy.ops.object.join()
        ob=bpy.context.object;ob.name=p.name+'_Geometry'
        # Keep all orientation/bounds in genuinely metre-sized coordinates as generated.
    bpy.ops.object.select_all(action='DESELECT')
def clear():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    # The material factory uses cached names; mesh orphans are removed for memory.
    for m in list(bpy.data.meshes):
        if m.users==0:bpy.data.meshes.remove(m)
def export_root(r,star,lod=False):
    bpy.ops.object.select_all(action='DESELECT')
    r.select_set(True)
    for ob in descendants(r):ob.select_set(True)
    bpy.context.view_layer.objects.active=r
    path=OUT/f'Wolf_{star}{"_LOD" if lod else ""}.fbx'
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',global_scale=1.0,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=True,path_mode='AUTO')
    meshes=[o for o in descendants(r) if o.type=='MESH']
    tris=sum(sum(len(p.vertices)-2 for p in m.data.polygons) for m in meshes)
    bpy.context.view_layer.update()
    coords=[m.matrix_world@Vector(pt) for m in meshes for pt in m.bound_box]
    bounds=[[round(min(c[i] for c in coords),4),round(max(c[i] for c in coords),4)] for i in range(3)]
    return {'star':star,'lod':lod,'file':path.name,'mesh_objects':len(meshes),'triangles':tris,'bounds':bounds,'pivots':sorted(o.name for o in descendants(r) if o.type=='EMPTY')}
def look_at(ob,target):ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
def render_preview():
    clear()
    for i,rank in enumerate((0,3,5)):
        ob=create_wolf(rank);ob.location=((i-1)*2.38,0,0);ob.rotation_euler.z=math.radians(-16)
    # scene floor, soft cinematic lights
    floor=bpy.data.objects.new('Studio floor',None);bpy.context.collection.objects.link(floor)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.045));ob=bpy.context.object
    mat=bpy.data.materials.new('Studio navy');mat.diffuse_color=(.055,.071,.095,1);mat.use_nodes=True;mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.055,.071,.095,1);ob.data.materials.append(mat)
    for name,pos,power,size,color in [('Key',(-4,-5,7),1000,5,(1,.79,.58)),('Fill',(4,-4,5),850,5,(.58,.76,1)),('Rim',(1,4,4),1300,4,(.49,.72,1))]:
        light=bpy.data.lights.new(name,'AREA');light.energy=power;light.shape='DISK';light.size=size;light.color=color
        o=bpy.data.objects.new(name,light);bpy.context.collection.objects.link(o);o.location=pos;look_at(o,(0,0,1.3))
    c=bpy.data.cameras.new('Review');cam=bpy.data.objects.new('Review',c);bpy.context.collection.objects.link(cam);cam.location=(1.9,-13,4.3);look_at(cam,(0,0,1.13));c.type='ORTHO';c.ortho_scale=8.0
    scene=bpy.context.scene;scene.camera=cam;scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False
    scene.render.resolution_x=1200;scene.render.resolution_y=650;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG'
    scene.world.color=(.10,.10,.10);scene.render.filepath=str(PREVIEW/'wolves_0_3_5.png')
    bpy.ops.wm.save_as_mainfile(filepath=str(PREVIEW/'wolf_review.blend'))
    bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    clear();stats=[]
    for star in range(6):
        ob=create_wolf(star);apply_and_merge(ob);stats.append(export_root(ob,star))
        for m in [q for q in descendants(ob) if q.type=='MESH']:
            bpy.ops.object.select_all(action='DESELECT');m.select_set(True);bpy.context.view_layer.objects.active=m
            mod=m.modifiers.new('Mobile detail reduction','DECIMATE');mod.ratio=.39
            try:bpy.ops.object.modifier_apply(modifier=mod.name)
            except RuntimeError:pass
        stats.append(export_root(ob,star,True));clear()
    (OUT/'model_manifest.json').write_text(json.dumps(stats,indent=2))
    print('WOLF_EXPORT_STATS',json.dumps(stats))
    if '--preview' in sys.argv:render_preview()
