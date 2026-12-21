"""Original stylized alpine settlement architecture, front -Y, Z up.
Uses shared geometry helpers and creates independently importable, mobile game meshes.
"""
import sys,json,math,random
from pathlib import Path
from math import sin,cos,pi,sqrt
import bpy
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
import create_wolves as h
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/Resources/Models/City';OUT.mkdir(parents=True,exist_ok=True)
REVIEW=ROOT.parent/'art_review';REVIEW.mkdir(exist_ok=True)
h.PALETTE.update({
'StoneWarm':((.49,.43,.34),0,.92),'StonePale':((.60,.54,.43),0,.92),'StoneMid':((.39,.36,.30),0,.92),'StoneDark':((.28,.27,.24),0,.90),
'Oak':((.22,.102,.045),0,.80),'OakLight':((.40,.205,.075),0,.82),'Plaster':((.67,.53,.35),0,.96),
'SlateBlue':((.055,.12,.19),.08,.69),'SlateBlueLight':((.095,.18,.25),.06,.70),'SlateBlueDark':((.035,.06,.105),.05,.72),
'RoofRust':((.30,.12,.046),0,.80),'RoofRustLight':((.42,.18,.07),0,.80),'RoofForest':((.10,.20,.12),0,.8),
'RoofForestLight':((.18,.29,.17),0,.8),'RoofWine':((.21,.06,.055),0,.8),'RoofWineLight':((.35,.11,.085),0,.8),
'WindowGlow':((.9,.44,.065),.04,.5),'DoorShadow':((.055,.035,.022),0,.9),'Moss':((.13,.24,.09),0,.95),
'PineDeep':((.045,.115,.082),0,.87),'PineGreen':((.082,.19,.115),0,.87),'PineTip':((.17,.29,.13),0,.89),
'Iron':((.19,.23,.24),.68,.46),'BannerBlue':((.047,.14,.29),0,.84),'Wheat':((.61,.40,.11),0,.80),
})
rng=random.Random(22773)
def material_choices(seq):return seq[rng.randrange(len(seq))]
def root(name,front_y=-1.0):
    r=h.group(name)
    h.group('GroundAnchor',(0,0,0),r);h.group('UpAnchor',(0,0,1),r);h.group('FrontAnchor',(0,front_y,0),r)
    return r
def box(r,n,p,s,m,b=.018,rot=(0,0,0)):return h.box(r,n,p,s,m,b,rot)
stone=('StonePale','StoneWarm','StoneWarm','StoneMid')
def masonry(r,n,x1,x2,y,z0,z1,front=True,step=.24,depth=.085):
    """Staggered masonry blocks across a facade; structural core behind them."""
    rows=math.ceil((z1-z0)/step)
    rh=(z1-z0)/rows
    for row in range(rows):
        z=z0+(row+.5)*rh; x=x1
        # offset alternating joints, with smaller end blocks
        while x<x2-.025:
            width=min((.18 if x==x1 and row%2 else .35)+rng.uniform(-.04,.046),x2-x)
            if width<=.035:break
            if front:pos=(x+width*.5,y,z);size=(width-.012,depth,rh-.016)
            else:pos=(y,x+width*.5,z);size=(depth,width-.012,rh-.016)
            box(r,n,pos,size,material_choices(stone),min(.017,width*.12));x+=width
def arch(r,n,x,y,z,width,height):
    """Recessed oak gate and accurately fitted masonry arch ring."""
    radius=width/2;spring=height-radius
    # deep arched backing, assembled from the arch contour.
    outline=[(x-radius,z),(x+radius,z),(x+radius,z+spring)]
    for i in range(1,13):
        a=i*pi/12;outline.append((x+radius*cos(a),z+spring+radius*sin(a)))
    h.plate(r,n+' recess',outline,y,.041,'DoorShadow',.012)
    for i in range(6):
        dx=-radius+(i+.5)*width/6;top=spring+sqrt(max(0,radius*radius-dx*dx))-.035
        box(r,'Gate oak plank',(x+dx,y-.036,z+top/2),(width/6-.011,.046,top),'Oak' if i%2==0 else 'OakLight',.012)
    # Rounded individual arch voussoirs.
    inner=radius+.008;outer=radius+.10
    for i in range(10):
        a0=i*pi/10+.012;a1=(i+1)*pi/10-.012
        poly=[(x+inner*cos(a0),z+spring+inner*sin(a0)),(x+outer*cos(a0),z+spring+outer*sin(a0)),
              (x+outer*cos(a1),z+spring+outer*sin(a1)),(x+inner*cos(a1),z+spring+inner*sin(a1))]
        h.plate(r,'Arch voussoir',poly,y-.055,.10,material_choices(stone),.012)
    for side in (-1,1):
        for row in range(3):
            box(r,'Gate jamb',(x+side*(radius+.054),y-.052,z+(row+.5)*spring/3),(.11,.12,spring/3-.012),material_choices(stone),.012)
    for dz in (.18,spring*.77):
        box(r,'Gate iron hinge',(x,y-.075,z+dz),(width*.80,.026,.035),'Iron',.006)
    h.sphere(r,'Door latch',(x+radius*.35,y-.093,z+spring*.52),(.028,.018,.028),'Bronze',10,8)
def window(r,n,x,y,z,w=.30,hgt=.40):
    box(r,n+' frame',(x,y,z),(w+.07,.075,hgt+.07),'StoneMid',.014)
    box(r,n+' dark recess',(x,y-.045,z),(w,.026,hgt),'DoorShadow',.009)
    box(r,n+' light',(x,y-.061,z),(w*.78,.014,hgt*.78),'WindowGlow',.008)
    for dx in [-.025,.025]:
        box(r,n+' mullion',(x+dx,y-.078,z),(.023,.018,hgt*.86),'Oak',.004)
    box(r,n+' transom',(x,y-.08,z),(w*.87,.020,.027),'Oak',.005)
    box(r,n+' sill',(x,y-.053,z-hgt/2-.035),(w+.09,.14,.045),'StonePale',.012)
def roof(r,n,w,d,z,rise,colors=('SlateBlueDark','SlateBlue','SlateBlueLight'),gold=False):
    # Long ridge roof, gable panels and individual overlapping tiles.
    a=w/2;b=d/2
    v=[(-a,-b,z),(a,-b,z),(a,b,z),(-a,b,z),(-a,0,z+rise),(a,0,z+rise)]
    f=[(0,1,5,4),(3,4,5,2),(0,4,3),(1,2,5),(0,3,2,1)]
    h.mesh(r,n+' continuous roof',v,f,colors[0],False,.01)
    slope=(b*b+rise*rise)**.5
    rows=max(4,math.ceil(slope/.20));cols=max(5,math.ceil(w/.23))
    theta=math.atan2(rise,b)
    for side in (-1,1):
        for i in range(rows):
            t=(i+.45)/rows;yy=side*b*(1-t);zz=z+rise*t+.022
            for j in range(cols):
                xx=-a+(j+.5)*w/cols
                box(r,'Slate tile',(xx,yy,zz),(w/cols-.012,slope/rows+.028,.036),material_choices(colors),.006,rot=(-side*theta,0,0))
        box(r,'Eaves',(0,side*b,z+.018),(w+.12,.095,.11),'OakLight',.016)
    box(r,'Ridge beam',(0,0,z+rise+.034),(w+.15,.108,.105),'Bronze' if gold else 'OakLight',.018)
    # fascia follows sloped gables
    for x in (-a,a):
        for side in (-1,1):
            box(r,'Gable edging',(x,side*b*.5,z+rise*.5),( .083,slope+.04,.095),'OakLight',.014,rot=(-side*theta,0,0))
    return z+rise
def conical(r,n,cx,cy,z,rad,rise,mat='SlateBlue'):
    nside=12;rows=5;v=[];f=[]
    for i in range(rows):
        t=i/(rows-1);rr=rad*(1-.96*t)
        for j in range(nside):
            a=j*2*pi/nside;v.append((cx+rr*cos(a),cy+rr*sin(a),z+rise*t))
    for i in range(rows-1):
        for j in range(nside):
            a=i*nside+j;b=i*nside+(j+1)%nside;f.append((a,b,b+nside,a+nside))
    ob=h.mesh(r,n,v,f,mat,False,.007)
    # stepped roof tile courses and eave rings
    for i in range(rows-1):
        t=i/(rows-1);rr=rad*(1-.96*t)
        h.ellipse(r,'Turret tile ring',(cx,cy,z+rise*t+.012),rr,rr,.018,'SlateBlueLight',20)
    h.ellipse(r,'Turret brass trim',(cx,cy,z),rad,rad,.024,'Bronze',20)
    h.diamond(r,'Turret finial',(cx,cy,z+rise+.055),(.045,.045,.09),'Gold')
def tower(r,x,y,base=.18,height=1.97,rad=.37):
    # Octagonal masonry shaft comprised of staggered blocks, with thick corbel.
    n=8;rows=8;vs=[];fs=[]
    for i in range(rows+1):
        z=base+i*height/rows
        for j in range(n):
            a=(j+.5)*2*pi/n;vs.append((x+rad*.92*cos(a),y+rad*.92*sin(a),z))
    for i in range(rows):
        for j in range(n):
            a=i*n+j;b=i*n+(j+1)%n;fs.append((a,b,b+n,a+n))
    h.mesh(r,'Tower inner masonry',vs,fs,'StoneMid',False)
    for i in range(rows):
        zz=base+(i+.5)*height/rows
        for j in range(n):
            a=(j+.5+(i%2)*.5)*2*pi/n
            px=x+rad*.94*cos(a);py=y+rad*.94*sin(a)
            box(r,'Turret masonry',(px,py,zz),(.245,.09,height/rows-.015),material_choices(stone),.013,rot=(0,0,a-pi/2))
    for zz,rr in [(base+.04,rad*1.13),(base+height-.05,rad*1.15)]:
        h.ellipse(r,'Stone collar',(x,y,zz),rr,rr,.052,'StoneDark',20)
    z=base+height
    conical(r,'Slate turret roof',x,y,z,rad*1.35,.54)
    box(r,'Tower window inset',(x,y-rad-.045,base+height*.66),(.18,.05,.34),'StoneDark',.013)
    box(r,'Tower golden slit',(x,y-rad-.075,base+height*.66),(.095,.02,.24),'WindowGlow',.009)
    h.tube(r,'Finial staff',[(x,y,z+.52),(x,y,z+.73)],[.012,.012],'Gold',8)
    flag(r,x,y,z+.74,.24,.15)
def flag(r,x,y,z,w=.40,length=.58):
    outline=[(x-w/2,z),(x+w/2,z),(x+w/2,z-length*.82),(x,z-length),(x-w/2,z-length*.82)]
    h.plate(r,'Gold banner border',outline,y,.025,'Gold',.005)
    h.plate(r,'Royal blue cloth',[(x+(a-x)*.86,z-.026+(b-z)*.91) for a,b in outline],y-.017,.019,'BannerBlue',.005)
    h.diamond(r,'Banner sigil',(x,y-.035,z-length*.42),(.046,.009,.079),'Gold')
    for side in (-1,1):
        h.stripe(r,'Banner branch',[(x,y-.033,z-length*.48),(x+side*.11,y-.033,z-length*.27),(x+side*.065,y-.033,z-length*.17)],.012,'Gold')
def castle():
    r=root('AlpineKeep',-1.4)
    box(r,'Keep foundation',(0,0,.15),(2.85,2.30,.30),'StoneDark',.045)
    box(r,'Foundation paving',(0,0,.315),(2.94,2.36,.08),'StonePale',.022)
    box(r,'Central stone keep',(0,.04,1.10),(2.10,1.80,1.55),'StoneMid',.034)
    for y in (-.885,.965):masonry(r,'Ashlar wall',-1.04,1.04,y,.34,1.89,True,.235,.075)
    for x in (-1.07,1.07):masonry(r,'Side masonry',-.85,.90,x,.34,1.89,False,.235,.075)
    box(r,'Cornice masonry',(0,.04,1.91),(2.30,1.99,.22),'StoneDark',.030)
    box(r,'Half timber upper hall',(0,.06,2.06),(1.70,1.41,.37),'Plaster',.019)
    for x in (-.78,-.40,0,.40,.78):
        box(r,'Upper oak joist',(x,-.67,2.05),(.062,.07,.41),'Oak',.008)
    for x in (-.45,.45):window(r,'Keep window',x,-.71,2.055,.24,.25)
    roof_top=roof(r,'Great hall roof',2.26,1.88,2.25,.72,gold=True)
    # Twin stone bastions integrated into front corners.
    tower(r,-1.20,-.58,.28,2.19,.35);tower(r,1.20,-.58,.28,2.19,.35)
    for x in (-.80,-.40,0,.40,.80):box(r,"Stone battlement",(x,-.91,2.09),(.23,.21,.22),"StonePale",.022)
    arch(r,'Grand entry',0,-.965,.34,.72,1.10)
    for x in (-.61,.61):
        window(r,'Amber window',x,-.96,1.48,.24,.33)
        flag(r,x,-1.02,1.81,.30,.62)
        box(r,'Banner crossbar',(x,-.99,1.83),(.40,.085,.055),'Bronze',.009)
    for i in range(3):
        box(r,'Entry stairs',(0,-1.10-.13*i,.27-.078*i),(1.02+.11*i,.29,.15),'StonePale',.025)
        box(r,'Royal path carpet',(0,-1.12-.13*i,.36-.078*i),(.43,.24,.016),'BannerBlue',.006)
    # Decorative original golden antler heraldry with a luminous crystal.
    h.tube(r,'Crest pedestal',[(0,0,roof_top),(0,0,roof_top+.12)],[(.17,.12),(.086,.08)],'Bronze',16)
    h.diamond(r,'Crest crystal',(0,0,roof_top+.25),(.13,.091,.225),'AccentGem')
    for side in (-1,1):
        h.tube(r,'Antler crest',[(side*.067,0,roof_top+.11),(side*.20,0,roof_top+.26),(side*.29,.015,roof_top+.42),(side*.27,.02,roof_top+.60)],[(.065,.047),(.062,.047),(.044,.036),(.003,.004)],'Gold',12)
        h.tube(r,'Antler branch',[(side*.19,0,roof_top+.27),(side*.35,0,roof_top+.36),(side*.40,.01,roof_top+.48)],[(.040,.032),(.031,.025),(.002,.002)],'Gold',10)
    return r
ROOFS={'Barracks':('RoofWine','RoofWineLight','RoofWine'),'Farm':('RoofRust','RoofRustLight','RoofRust'),
       'LumberMill':('SlateBlueDark','SlateBlue','SlateBlueLight'),'Forge':('RoofRust','RoofRustLight','StoneDark'),
       'Academy':('SlateBlueDark','SlateBlue','SlateBlueLight'),'Hospital':('RoofForest','RoofForestLight','RoofForest')}
def timber_house(kind):
    r=root(kind,-.86);w=1.72;d=1.40
    box(r,'Stone foundation',(0,0,.15),(1.93,1.61,.30),'StoneDark',.038)
    for y in (-.77,.77):masonry(r,'Foundation masonry',-.92,.92,y,.045,.29,True,.15,.065)
    box(r,'Plaster wall core',(0,0,.87),(w,d,1.17),'Plaster',.02)
    for x in (-.84,.84):
        for y in (-.70,.70):box(r,'Corner oak post',(x,y,.85),(.12,.13,1.23),'Oak',.012)
    for yy in (-.73,.73):
        for z in (.34,1.39):box(r,'Timber sill',(0,yy,z),(1.86,.095,.105),'OakLight',.015)
        for x in (-.44,.44):
            box(r,'Timber beam',(x,yy,.89),(.081,.075,1.1),'Oak',.009)
        for side in (-1,1):
            box(r,'Timber brace',(side*.67,yy,.51),(.08,.075,.50),'Oak',.008,rot=(0,side*.68,0))
    for side in (-1,1):
        for yy in (-.32,.32):box(r,'Side frame',(side*.865,yy,.87),(.09,.081,1.08),'Oak',.010)
    roof(r,'Gabled roof',2.04,1.74,1.48,.63,ROOFS[kind])
    # Vertical front face under eaves and small doorway
    arch(r,'Oak doorway',0,-.762,.30,.45,.76)
    for x in (-.55,.55):window(r,'Shuttered window',x,-.765,1.075,.27,.30)
    # Back roof chimney with masonry and bevelled cap.
    box(r,'Chimney stack',(.61,.29,1.94),(.27,.30,.80),'StoneMid',.02)
    for i in range(4):
        box(r,'Chimney course',(.61,.29,1.61+i*.19),(.29,.32,.055),material_choices(stone),.008)
    box(r,'Chimney cap',(.61,.29,2.35),(.36,.39,.10),'StoneDark',.025)
    if kind=='Barracks':
        flag(r,-.62,-.844,1.44,.25,.47);flag(r,.62,-.844,1.44,.25,.47)
        for x in (-.75,.75):box(r,'Stone buttress',(x,-.62,.43),(.19,.26,.65),'StonePale',.026)
    elif kind=='Farm':
        for x in (-.65,.65):
            box(r,'Planter box',(x,-.858,.69),(.32,.18,.15),'OakLight',.013)
            for j in range(3):h.tuft(r,'Plant',(x+(j-1)*.09,-.88,.76),(x+(j-1)*.12,-.93,.90),.045,'Moss',-.016)
        for i in range(3):box(r,'Hay bales',(.70,-.33,.19+i*.18),(.4,.33,.17),'Wheat',.025)
    elif kind=='LumberMill':
        # Runtime rotating wheel is attached to a separate inherited building pivot.
        for yy in (-.4,.4):box(r,'Mill framing',(.90,yy,.65),(.15,.1,.85),'OakLight',.010)
        h.diamond(r,'Mill sign',(0,-.816,1.37),(.10,.03,.11),'Bronze')
    elif kind=='Forge':
        box(r,'Metal awning',(0,-.87,1.43),(1.51,.53,.09),'Iron',.024,rot=(.17,0,0))
        box(r,'Forge anvil sign',(0,-.82,1.30),(.22,.06,.10),'Iron',.014)
    elif kind=='Academy':
        flag(r,.65,-.84,1.44,.25,.47)
        h.diamond(r,'Academy crystal',(0,-.806,1.42),(.10,.035,.12),'AccentGem')
    elif kind=='Hospital':
        box(r,'Herbalist sign',(0,-.82,1.41),(.20,.055,.20),'RoofForest',.014)
        box(r,'Leaf symbol',(0,-.86,1.41),(.052,.025,.15),'StonePale',.006)
        box(r,'Leaf symbol',(0,-.86,1.41),(.15,.025,.052),'StonePale',.006)
    return r
def quarry():
    r=root('Quarry',-.75)
    box(r,'Quarry stone base',(0,0,.10),(2.15,1.63,.20),'StoneDark',.04)
    for i in range(3):
        for j in range(2):
            box(r,'Cut stone',(-.61+i*.56,-.16+j*.38,.29),(.47,.34,.31),material_choices(stone),.045,rot=(0,0,(i-j)*.10))
    for i in range(3):
        box(r,'Stone pile',(.15+i*.18,.37,.50+i*.10),(.39,.39,.22),material_choices(stone),.06,rot=(.1,.15,i*.3))
    for x in (-.84,.84):box(r,'Hoist pillar',(x,.40,.83),(.15,.17,1.46),'Oak',.024)
    box(r,'Hoist beam',(0,.40,1.58),(1.92,.17,.16),'OakLight',.024)
    for x in (-.84,.84):box(r,'Diagonal brace',(x*.76,.40,1.31),(.12,.14,.58),'Oak',.015,rot=(0,(-1 if x<0 else 1)*.57,0))
    h.tube(r,'Hoist rope',[(.21,.39,1.53),(.21,.39,1.02),(.21,.39,.64)],[.022,.021,.018],'LeatherEdge',8)
    return r
def pine(variant):
    r=root("AlpinePine"+str(variant),-.5)
    h.tube(r,"Tapered trunk",[(0,0,0),(.02,0,.48),(-.015,.01,1.20),(0,0,2.25)],[(.128,.115),(.075,.074),(.053,.05),(.009,.009)],"Oak",10)
    rng2=random.Random(77+variant*11)
    rows=[(.57,.55,.74),(1.02,.47,.78),(1.43,.37,.74),(1.79,.26,.60)]
    for index,(z,rad,height) in enumerate(rows):
        n=14;v=[];f=[]
        for ring in range(4):
            fraction=[0,.25,.61,1][ring];radius=rad*[1,.91,.53,.018][ring]
            for j in range(n):
                a=j*2*pi/n+index*.31+variant*.29;rr=radius*(1+(rng2.random()-.5)*.16)
                zz=z+height*fraction+(0 if ring==3 else (rng2.random()-.5)*.12)
                v.append((rr*cos(a)+.035*variant*sin(index),rr*sin(a),zz))
        for i in range(3):
            for j in range(n):
                a=i*n+j;b=i*n+(j+1)%n;f.append((a,b,b+n,a+n))
        f.append(tuple(reversed(range(n))));f.append(tuple(3*n+j for j in range(n)))
        ob=h.mesh(r,"Tiered alpine needles",v,f,"PineGreen",False)
        ob.data.materials.append(h.material("PineDeep"));ob.data.materials.append(h.material("PineTip"))
        for i,face in enumerate(ob.data.polygons):face.material_index=1 if i<n and i%3==0 else 2 if i%6==0 else 0
    for i in range(3):
        a=i*2*pi/3+variant;h.tube(r,"Exposed lower bough",[(0,0,.67),(.26*cos(a),.26*sin(a),.60),(.34*cos(a),.34*sin(a),.64)],[.044,.028,.005],"Oak",7)
    return r
def boulders():
    r=root("MossRock",-.3)
    rr=random.Random(423)
    for i,(px,py,z,w,d,hgt) in enumerate([(-.19,.05,.12,.55,.43,.31),(.19,-.05,.09,.36,.31,.22),(.06,.22,.075,.22,.21,.18)]):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,location=(0,0,0))
        ob=bpy.context.object;h.attach(ob,r,"Weathered stone","StoneMid");ob.location=(px,py,z);ob.scale=(w/2,d/2,hgt/2);ob.rotation_euler=(.1*i,.2*i,rr.random()*2)
        ob.data.materials.append(h.material("StonePale"));ob.data.materials.append(h.material("Moss"))
        for poly in ob.data.polygons:poly.material_index=2 if poly.normal.z>.52 else 1 if poly.index%4==0 else 0
    return r
def export(r,name):
    h.apply_and_merge(r)
    for m in [q for q in h.descendants(r) if q.type=='MESH']:
        tri=sum(len(p.vertices)-2 for p in m.data.polygons)
        if tri>5000:
            bpy.ops.object.select_all(action='DESELECT');m.select_set(True);bpy.context.view_layer.objects.active=m
            mod=m.modifiers.new("Mobile architecture reduction","DECIMATE");mod.ratio=.43
            try:bpy.ops.object.modifier_apply(modifier=mod.name)
            except RuntimeError:pass
    bpy.ops.object.select_all(action='DESELECT');r.select_set(True)
    for ob in h.descendants(r):ob.select_set(True)
    bpy.context.view_layer.objects.active=r;path=OUT/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
    meshes=[m for m in h.descendants(r) if m.type=='MESH'];tri=sum(sum(len(p.vertices)-2 for p in m.data.polygons) for m in meshes)
    return {'file':path.name,'triangles':tri,'meshes':len(meshes),'anchors':['GroundAnchor','UpAnchor','FrontAnchor']}
def preview():
    h.clear();r=castle();r.location=(0,0,0)
    for i,kind in enumerate(('Barracks','Farm','LumberMill','Forge','Academy','Hospital')):
        ob=timber_house(kind);ob.location=((i%3-1)*2.65,-3.2 if i<3 else 3.1,0);ob.scale=(.85,.85,.85)
    bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.045));ob=bpy.context.object
    mat=bpy.data.materials.new('Studio grass');mat.diffuse_color=(.18,.25,.15,1);mat.use_nodes=True;mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.18,.25,.15,1);ob.data.materials.append(mat)
    for n,pos,pw,sz,c in [('Sun',(-6,-7,9),1700,6,(1,.82,.57)),('Fill',(5,-5,8),1000,7,(.57,.77,1)),('Rim',(0,6,5),900,5,(.7,.85,1))]:
        d=bpy.data.lights.new(n,'AREA');d.energy=pw;d.shape='DISK';d.size=sz;d.color=c;o=bpy.data.objects.new(n,d);bpy.context.collection.objects.link(o);o.location=pos;h.look_at(o,(0,0,0))
    d=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',d);bpy.context.collection.objects.link(cam);cam.location=(6.8,-10.5,8);h.look_at(cam,(0,0,.7));d.type='ORTHO';d.ortho_scale=11.5
    s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=28;s.cycles.use_denoising=False;s.render.resolution_x=1200;s.render.resolution_y=820;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.filepath=str(REVIEW/'city_models.png')
    s.world.color=(.12,.12,.12);bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    h.clear();stats=[]
    for name,constructor in [('TownHall',castle),*((k,lambda k=k:timber_house(k)) for k in ROOFS),('Quarry',quarry),('PineA',lambda:pine(0)),('PineB',lambda:pine(1)),('MossRock',boulders)]:
        ob=constructor();stats.append(export(ob,name));h.clear()
    (OUT/'model_manifest.json').write_text(json.dumps(stats,indent=2));print('CITY_EXPORT_STATS',json.dumps(stats))
    if '--preview' in sys.argv:preview()
