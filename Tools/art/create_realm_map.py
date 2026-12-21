"""Compact original shared-realm landmarks, optimized for dozens of remote settlements.
Run: blender -b -t 4 --python Tools/art/create_realm_map.py -- --preview
"""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
import create_city as c
import create_wolves as h
OUT=c.ROOT/'Assets/Resources/Models/Realm';OUT.mkdir(parents=True,exist_ok=True)
def octagon(r,name,loc,radius,height,mat,n=8):
    x,y,z=loc
    vs=[(x+radius*math.cos(2*math.pi*i/n),y+radius*math.sin(2*math.pi*i/n),z+k*height) for k in (0,1) for i in range(n)]
    faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    for i in range(n):j=(i+1)%n;faces.append((i,j,n+j,n+i))
    return h.mesh(r,name,vs,faces,mat,False,.012)
def roof(r,n,x,y,z,rad,rise,material='SlateBlue'):
    nside=8;vs=[(x+rad*math.cos(i*2*math.pi/nside),y+rad*math.sin(i*2*math.pi/nside),z) for i in range(nside)]+[(x,y,z+rise)]
    faces=[tuple(reversed(range(nside)))]+[(i,(i+1)%nside,nside) for i in range(nside)]
    o=h.mesh(r,n,vs,faces,material,False,.009)
    o.data.materials.append(h.material('SlateBlueLight'))
    for p in o.data.polygons:
        if p.index%2==0:p.material_index=1
    return o
def pennant(r,x,y,z):
    h.tube(r,'Standard staff',[(x,y,z),(x,y,z+.51)],[.023,.018],'Bronze',8)
    c.flag(r,x+.17,y,z+.48,.34,.28)
    h.diamond(r,'Finial',(x,y,z+.52),(.039,.035,.055),'Gold')
def turret(r,x,y,z,rad=.27,height=.83):
    octagon(r,'Stone tower foot',(x,y,z),rad*1.15,.14,'StoneDark')
    octagon(r,'Stone tower shaft',(x,y,z+.12),rad,height,'StoneWarm')
    for k in (.31,.65):
        octagon(r,'Tower masonry band',(x,y,z+k*height),rad*1.045,.045,'StonePale')
    octagon(r,'Corbel',(x,y,z+.1+height),rad*1.12,.10,'StoneMid')
    roof(r,'Blue turret roof',x,y,z+.20+height,rad*1.25,.42)
    c.box(r,'Turret window',(x,y-rad-.02,z+.54*height),(.095,.035,.21),'DoorShadow',.007)
    c.box(r,'Golden slit',(x,y-rad-.045,z+.54*height),(.050,.014,.14),'WindowGlow',.004)
def crenel_wall(r,x,y,w,d,z=.34,height=.40):
    c.box(r,'Curtain wall',(x,y,z),(w,d,height),'StoneWarm',.018)
    c.box(r,'Wall parapet',(x,y,z+height/2),(w+.06,d+.04,.08),'StoneDark',.012)
    n=max(2,round(max(w,d)/.29))
    for i in range(n):
        f=(i+.5)/n-.5
        if w>d:c.box(r,'Merlon',(x+f*w,y,z+height/2+.10),(.16,d+.03,.17),'StonePale',.007)
        else:c.box(r,'Merlon',(x,y+f*d,z+height/2+.10),(w+.03,.16,.17),'StonePale',.007)
def keep():
    r=c.root('RealmKeep',-1.3)
    c.box(r,'Courtyard foundation',(0,0,.10),(2.44,2.06,.20),'StoneDark',.035)
    c.box(r,'Paved base',(0,0,.215),(2.36,1.98,.07),'StonePale',.022)
    for x in (-.97,.97):crenel_wall(r,x,.04,.20,1.69)
    crenel_wall(r,0,.91,1.81,.19)
    for x in (-.68,.68):crenel_wall(r,x,-.93,.78,.21)
    c.box(r,'Central hall',(0,.06,.70),(1.20,1.04,.89),'StoneWarm',.029)
    c.box(r,'Cornice',(0,.06,1.17),(1.36,1.19,.12),'StoneDark',.017)
    for x in (-.39,0,.39):c.box(r,'Oak gable rib',(x,-.49,1.25),(.048,.07,.20),'Oak',.006)
    # A simple stepped pyramidal roof with material rhythm, not a dense tiled roof.
    roof(r,'Central slate roof',0,.06,1.33,.94,.59)
    for x in (-.92,.92):turret(r,x,-.78,.23,.25,.78)
    for x in (-.77,.77):turret(r,x,.72,.23,.19,.59)
    c.arch(r,'Main gate',0,-.50,.25,.40,.68)
    pennant(r,-.19,.02,1.89)
    return r
def outpost():
    r=c.root('TerritoryOutpost',-.8)
    octagon(r,'Rocky outpost platform',(0,0,.0),.91,.18,'StoneDark')
    octagon(r,'Paved watch ring',(0,0,.18),.86,.08,'StonePale')
    octagon(r,'Tall watchtower',(0,0,.25),.48,1.03,'StoneWarm')
    for z in (.37,.75,1.18):
        octagon(r,'Masonry collar',(0,0,z),.51,.07,'StoneMid')
    octagon(r,'Watch tower ledge',(0,0,1.26),.66,.14,'StoneDark')
    for i in range(8):
        a=i*math.pi/4
        c.box(r,'Watch merlon',(.56*math.cos(a),.56*math.sin(a),1.47),(.20,.18,.18),'StonePale',.012,rot=(0,0,a))
    roof(r,'Beacon canopy',0,0,1.54,.48,.38,'SlateBlueDark')
    c.arch(r,'Guard entry',0,-.49,.25,.34,.62)
    c.box(r,'Tower watch slit',(0,-.49,1.05),(.11,.04,.23),'DoorShadow',.006)
    c.box(r,'Tower lantern',(0,-.52,1.05),(.060,.018,.15),'WindowGlow',.005)
    pennant(r,.16,0,1.90)
    return r
def export(r,name):
    h.apply_and_merge(r)
    meshes=[o for o in h.descendants(r) if o.type=='MESH']
    for ob in meshes:
        tri=sum(len(p.vertices)-2 for p in ob.data.polygons)
        if tri>2200:
            bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
            mod=ob.modifiers.new('Map mesh budget','DECIMATE');mod.ratio=min(1,2200/tri);bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.object.select_all(action='DESELECT');r.select_set(True)
    for ob in h.descendants(r):ob.select_set(True)
    bpy.context.view_layer.objects.active=r
    path=OUT/(name+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=False)
    return dict(file=path.name,triangles=sum(sum(len(p.vertices)-2 for p in ob.data.polygons) for ob in meshes),mesh_objects=len(meshes),anchors=['GroundAnchor','UpAnchor','FrontAnchor'])
def preview():
    h.clear()
    for name,x in [('RealmKeep',-1.65),('TerritoryOutpost',1.65)]:
        bpy.ops.import_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_image_search=False)
        for ob in bpy.context.selected_objects:
            if ob.parent is None:ob.location.x+=x
    bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.025))
    ground=bpy.context.object;mat=bpy.data.materials.new('Highland grass');mat.use_nodes=True;mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.12,.20,.085,1);ground.data.materials.append(mat)
    for name,pos,power,size,color in [('Sun',(-4,-5,7),1200,5,(1,.84,.65)),('Sky',(4,-2,5),900,5,(.61,.81,1)),('Rim',(0,5,5),800,4,(.71,.85,1))]:
        data=bpy.data.lights.new(name,'AREA');data.energy=power;data.size=size;data.color=color
        light=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(light);light.location=pos;h.look_at(light,(0,0,.8))
    d=bpy.data.cameras.new('Map landmark review');cam=bpy.data.objects.new('Map landmark review',d);bpy.context.collection.objects.link(cam);cam.location=(4,-10,6);h.look_at(cam,(0,0,.9));d.type='ORTHO';d.ortho_scale=6.8
    s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=20;s.cycles.use_denoising=False;s.render.resolution_x=960;s.render.resolution_y=650;s.render.resolution_percentage=100;s.world.color=(.1,.1,.1);s.render.filepath=str(c.REVIEW/'realm_landmarks.png')
    bpy.ops.render.render(write_still=True)
if __name__=='__main__':
    h.clear();stats=[]
    for name,constructor in [('RealmKeep',keep),('TerritoryOutpost',outpost)]:
        stats.append(export(constructor(),name));h.clear()
    (OUT/'model_manifest.json').write_text(json.dumps(stats,indent=2));print('REALM_MAP_ASSETS',json.dumps(stats),flush=True)
    if '--preview' in sys.argv:preview()
