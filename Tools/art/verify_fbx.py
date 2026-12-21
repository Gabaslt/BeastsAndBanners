"""Actually reimport every generated FBX with Blender and validate geometry/pivots/materials.
This is not Unity importer or Android runtime validation."""
import bpy, sys, json, math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
MODEL=ROOT/'Assets/Resources/Models'
REVIEW=ROOT.parent/'art_review';REVIEW.mkdir(exist_ok=True)
def clear():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    for me in list(bpy.data.meshes):
        if me.users==0:bpy.data.meshes.remove(me)
def import_model(path):
    bpy.ops.import_scene.fbx(filepath=str(path),use_image_search=False)
    objs=list(bpy.context.selected_objects)
    # Imported object names are checked before any additional scene assets can suffix them.
    return objs
def validate(path,expected,kind):
    clear();objs=import_model(path);meshes=[m for m in objs if m.type=='MESH']
    tris=sum(sum(len(poly.vertices)-2 for poly in m.data.polygons) for m in meshes)
    assert meshes and tris>0,(path,'No geometry')
    assert abs(tris-expected['triangles'])<=max(8,expected['triangles']*.015),(path,tris,expected['triangles'])
    names={o.name for o in objs}
    required=expected.get('anchors') or ['HeadPivot','ChestPivot','HipsPivot','TailPivot','ArmLPivot','ArmRPivot','SwordPivot','Eye-1','Eye1']
    assert set(required).issubset(names),(path,'Missing',set(required)-names)
    mats={m.name for ob in meshes for m in ob.data.materials if m is not None}
    assert mats,(path,'Missing materials')
    if kind=='Wolf' and expected['star']>0:assert any('AccentGem' in m or 'AccentRune' in m for m in mats),(path,'no elemental material')
    if kind=='City':
        if path.stem=='TownHall':assert tris<=32000
        elif path.stem.startswith('Pine'):assert tris<1200
        elif path.stem=='MossRock':assert tris<400
        else:assert tris<13000
    elif kind=='Troops':
        assert 500<=tris<=6500,(path,tris)
        assert any('BNB_Banner' in m for m in mats),(path,'Faction cloth material missing')
    elif kind=='Realm':assert 100<=tris<=4500,(path,tris)
    else:assert tris<=(18000 if expected.get('lod') else 48000)
    bpy.context.view_layer.update();verts=[m.matrix_world@Vector(v) for m in meshes for v in m.bound_box]
    size=[max(v[i] for v in verts)-min(v[i] for v in verts) for i in range(3)]
    assert all(math.isfinite(x) and x>.001 for x in size),(path,size)
    return {'asset':str(path.relative_to(MODEL)),'triangles':tris,'mesh_objects':len(meshes),'materials':len(mats),'required_nodes':required,'bounds_size':[round(x,4) for x in size]}
results=[]
for kind in ('Wolf','City','Troops','Realm'):
    manifest=json.loads((MODEL/kind/'model_manifest.json').read_text())
    for item in manifest:results.append(validate(MODEL/kind/item['file'],item,kind))
# Render actually reimported optimized city meshes to demonstrate decimation didn't collapse the architecture.
if '--preview' in sys.argv:
    clear()
    for file,loc in [('TownHall.fbx',(0,0,0)),('Barracks.fbx',(-2.9,-2.5,0)),('Farm.fbx',(2.8,-2.1,0)),('PineA.fbx',(-3.1,1.5,0)),('PineB.fbx',(2.8,1.9,0))]:
        objs=import_model(MODEL/'City'/file);roots=[o for o in objs if o.parent is None]
        for r in roots:r.location+=Vector(loc)
    bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.04));ob=bpy.context.object
    mat=bpy.data.materials.new('Review ground');mat.use_nodes=True;mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.13,.21,.11,1);ob.data.materials.append(mat)
    def look(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
    for name,loc,power,color in [('Key',(-3,-6,8),1400,(1,.82,.62)),('Fill',(6,-3,6),1000,(.60,.78,1)),('Rim',(0,5,7),1000,(.6,.85,1))]:
        d=bpy.data.lights.new(name,'AREA');d.energy=power;d.size=6;d.color=color;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;look(o,(0,0,1))
    c=bpy.data.cameras.new('Review');o=bpy.data.objects.new('Review',c);bpy.context.collection.objects.link(o);o.location=(4.8,-9,6.6);look(o,(0,0,1));c.type='ORTHO';c.ortho_scale=10
    s=bpy.context.scene;s.camera=o;s.render.engine='CYCLES';s.cycles.samples=32;s.cycles.use_denoising=False;s.render.resolution_x=1100;s.render.resolution_y=780;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.filepath=str(REVIEW/'city_export_roundtrip.png');s.world.color=(.1,.1,.1)
    bpy.ops.render.render(write_still=True)
(ROOT/'Docs/Art/fbx_roundtrip_validation.json').write_text(json.dumps({'validator':'Blender '+bpy.app.version_string,'scope':'Actual Blender reimport, not Unity/Android', 'assets':results},indent=2))
print("VALIDATED_FBX",len(results),sum(x['triangles'] for x in results))
