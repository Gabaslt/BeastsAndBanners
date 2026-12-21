"""Offline composition review, not an engine screenshot. Imports actual mobile FBX meshes,
reproduces the authored representative formations and two faction palettes on a studio clearing.
Run with Blender 4.3+ and -t 4 to constrain CPU use.
"""
import bpy, math, sys, random
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from create_wolves import clear, look_at, ROOT, PREVIEW
MODELS=ROOT/'Assets/Resources/Models'
clear()
def load(name,kind='Troops'):
    bpy.ops.import_scene.fbx(filepath=str(MODELS/kind/(name+'.fbx')),use_image_search=False)
    objs=list(bpy.context.selected_objects)
    roots=[o for o in objs if o.parent is None]
    root=bpy.data.objects.new(name+' placement',None);bpy.context.collection.objects.link(root)
    for o in roots:o.parent=root
    bpy.context.view_layer.update()
    meshes=[o for o in objs if o.type=='MESH']
    pts=[o.matrix_world@Vector(c) for o in meshes for c in o.bound_box]
    min_z=min(v.z for v in pts);max_z=max(v.z for v in pts)
    return root,objs,min_z,max_z
def copy_tree(src,parent=None,mapping=None):
    if mapping is None:mapping={}
    c=src.copy();bpy.context.collection.objects.link(c);c.parent=parent;mapping[src]=c
    # Child transforms remain local. Mesh datablocks are shared like Unity prefab instances.
    for ch in src.children:copy_tree(ch,c,mapping)
    return c
names=['Infantry','Cavalry','Archers','Siege'];heights=[1.03,1.18,1.04,.95];limits=[5,4,4,2]
# Source assets retained off-camera; duplicate hierarchy and linked mesh data.
templates={}
for type,n in enumerate(names):
    root,objs,lo,hi=load(n)
    root.scale=(heights[type]/(hi-lo),)*3;root.location.z=-lo*root.scale.z
    source=bpy.data.objects.new(n+' template origin',None);bpy.context.collection.objects.link(source)
    root.parent=source;source.location=(0,0,-30);templates[type]=source
for team in range(2):
    side=-1 if team==0 else 1
    for t,n in enumerate(names):
        for i in range(limits[t]):
            if t==0:x=(i%3-1)*.83;z=side*(1.7+i//3*.78)
            elif t==1:x=(-1 if team==0 else 1)*(2.12+i%2*.85);z=side*(2+i//2*1.24)
            elif t==2:x=(i%4-1.5)*.79;z=side*3.6
            else:x=(1 if team==0 else -1)*(2.04+i*.95);z=side*4.65
            obj=copy_tree(templates[t]);obj.location=(x,-z,0);obj.rotation_euler.z=0 if team==0 else math.pi
            # Opposing units use individual material overrides on shared mesh slots.
            if team:
                for ob in obj.children_recursive:
                    if ob.type!='MESH':continue
                    for slot in ob.material_slots:
                        if slot.material and 'BNB_Banner' in slot.material.name and 'BannerEdge' not in slot.material.name:
                            key='Rival faction cloth'
                            mat=bpy.data.materials.get(key)
                            if mat is None:
                                mat=slot.material.copy();mat.name=key;mat.diffuse_color=(.36,.048,.027,1)
                                mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.36,.048,.027,1)
                            slot.link='OBJECT';slot.material=mat
# Low-cost original pines/rocks frame the actual unit spacing.
rng=random.Random(9384)
for side in (-1,1):
    for i in range(7):
        root,objs,lo,hi=load('PineA' if i%2==0 else 'PineB','City')
        height=2.1+rng.random()*.9;factor=height/(hi-lo)
        root.scale=(factor,)*3;root.location=(side*(5.0+rng.random()*.8),-7+i*2.2,-lo*factor);root.rotation_euler.z=rng.random()*math.tau
bpy.ops.mesh.primitive_plane_add(size=100,location=(0,0,-.025))
ground=bpy.context.object;mat=bpy.data.materials.new('Review meadow');mat.use_nodes=True
nodes=mat.node_tree.nodes;links=mat.node_tree.links;bs=nodes.get('Principled BSDF')
noise=nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=12;noise.inputs['Detail'].default_value=3
tex=nodes.new('ShaderNodeTexCoord');links.new(tex.outputs['Object'],noise.inputs['Vector'])
ramp=nodes.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.16;ramp.color_ramp.elements[0].color=(.10,.19,.085,1)
ramp.color_ramp.elements[1].position=.85;ramp.color_ramp.elements[1].color=(.37,.40,.16,1)
links.new(noise.outputs['Fac'],ramp.inputs[0]);links.new(ramp.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.92
ground.data.materials.append(mat)
for name,pos,power,size,color in [('Sun',(-5,-6,10),2400,9,(1,.83,.63)),('Sky',(6,-3,8),1400,9,(.60,.78,1)),('Rim',(0,7,9),1400,9,(.65,.82,1))]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.size=size;data.color=color
    o=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(o);o.location=pos;look_at(o,(0,0,0))
data=bpy.data.cameras.new('Formation review');cam=bpy.data.objects.new('Formation review',data);bpy.context.collection.objects.link(cam)
cam.location=(4.4,13.2,9.7);look_at(cam,(0,0,0));data.type='ORTHO';data.ortho_scale=11.2
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=20;s.cycles.use_denoising=False
s.render.resolution_x=900;s.render.resolution_y=1050;s.render.resolution_percentage=100;s.world.color=(.12,.12,.12)
s.render.filepath=str(PREVIEW/'battle_layout_review.png');s.render.image_settings.file_format='PNG'
bpy.ops.render.render(write_still=True)
