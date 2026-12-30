import bpy as b,os,json,random,math
from pathlib import Path
from mathutils import Vector
os.chdir(Path(__file__).resolve().parent)
b.ops.wm.read_factory_settings(use_empty=True)
parts,palette=json.load(open('build/data.json'))
img=b.data.images.load(os.path.abspath('Madeira.png'))
img.pack()
def shader(name,glow=False):
    m=b.data.materials.new(name)
    m.use_nodes=True
    tree=m.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Roughness'].default_value=.72
    tex=tree.nodes.new('ShaderNodeTexImage')
    tex.image=img
    tex.interpolation='Closest'
    tex.location=(-420,225)
    tree.links.new(tex.outputs[0],bs.inputs['Base Color'])
    if glow:
        bs.inputs['Emission Color'].default_value=(1,.35,.04,1)
        bs.inputs['Emission Strength'].default_value=5
    return m
mat=shader('Maré')
lamp=shader('Chama',True)
random.seed(255)
groups={}
points=[]
seen=set()
for line in open('build/boat.obj'):
    k,*vs=line.split()
    if k=='o':
        name=vs[0]
        seen.add(name)
        g,m=parts[name]
        vertices,faces,uvs,ids=groups.setdefault(g,([],[],[],[]))
        base=len(points)-len(vertices)
        u,v=random.random(),random.random()
    if k=='v':
        p=Vector(list(map(float,vs)))
        points.append(p)
        vertices.append(p)
    if k=='f':
        f=[int(i)-1-base for i in vs]
        faces.append(f)
        ids.append(int(m=='light'))
        a,c,d=[vertices[i] for i in f[:3]]
        normal=(c-a).cross(d-a)
        axis=max(range(3),key=lambda i:abs(normal[i]))
        x,y=[(1,2),(0,2),(0,1)][axis]
        if g in ('Seats','Deck','Cabin') and axis==2:x,y=y,x
        if g=='Cabin' and axis!=2:x,y=y,x
        idx=palette.index(m)
        for i in f:
            p=vertices[i]
            uvs.append(((idx%4+.04+.91*((u+.5+p[x]*.122)%1))/4,1-(idx//4+.04+.91*((v+.5+p[y]*.26)%1))/8))
assert seen==set(parts)
pivots={'DoorL':(.425,-.426,.25),'DoorR':(.425,.426,.25),'Motor':(3.06,0,.79),'Prop':(3.55,0,-.194),'Lamp':(.553,-.65,1.34),'Roof':(-2,0,1.55)}
objects={}
for g,(vertices,faces,uvs,ids) in groups.items():
    origin=Vector(pivots.get(g,(0,0,0)))
    mesh=b.data.meshes.new(g)
    mesh.from_pydata([v-origin for v in vertices],[],faces)
    mesh.update()
    mesh.materials.append(mat)
    if any(ids):mesh.materials.append(lamp)
    layer=mesh.uv_layers.new()
    for p,i in zip(mesh.polygons,ids):p.material_index=i
    for l,t in zip(layer.data,uvs):l.uv=t
    obj=b.data.objects.new(g,mesh)
    b.context.collection.objects.link(obj)
    obj.location=origin
    objects[g]=obj
print('MODEL',len(parts),sum(len(o.data.loop_triangles) for o in objects.values()))
def save(g):
    return os.path.abspath(g)
for state in ['Hit','Repair','Boat']:
    b.ops.object.select_all(action='DESELECT')
    for g,obj in objects.items():obj.select_set(g not in ('Hit','Repair') or state==g)
    b.ops.export_scene.gltf(filepath=save(state+'.glb'),use_selection=True,export_yup=True)
    b.ops.export_scene.fbx(filepath=save(state+'.fbx'),use_selection=True,path_mode='COPY',embed_textures=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False)
for g in ('Hit','Repair'):
    objects[g].hide_render=True
    objects[g].hide_set(True)
scene=b.context.scene
scene.world=b.data.worlds.new('Dia')
scene.world.color=(.42,.46,.55)
scene.render.engine='CYCLES'
scene.cycles.samples=10
scene.cycles.use_denoising=False
scene.cycles.max_bounces=2
scene.render.resolution_percentage=100
scene.render.resolution_x=1440
scene.render.resolution_y=860
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def look(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for loc,power,size,rgb in [((-3,-4,6),680,5,(1,.84,.68)),((3,3,5),830,4,(1,.91,.76)),((5,-4,3),270,3,(.75,.84,1))]:
    b.ops.object.light_add(type='AREA',location=loc)
    l=b.context.object
    l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=rgb
    look(l,(0,0,.6))
b.ops.object.light_add(type='POINT',location=(.68,-.645,1.15))
l=b.context.object
l.data.energy=14;l.data.color=(1,.385,.077);l.data.shadow_soft_size=.13
b.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.408))
plane=b.context.object
plane.name='Studio'
bg=b.data.materials.new('Areia')
bg.diffuse_color=(.37,.31,.26,1)
plane.data.materials.append(bg)
b.ops.object.camera_add()
cam=b.context.object
scene.camera=cam
cam.data.type='ORTHO'
def position(loc,target,scale):
    cam.location=loc
    look(cam,target)
    cam.data.ortho_scale=scale
def render(name):
    scene.render.filepath=save(name+'.png')
    b.ops.render.render(write_still=True)
position((5,-10,4.32),(.22,0,.74),7.18)
b.ops.object.select_all(action='DESELECT')
b.ops.wm.save_as_mainfile(filepath=save('Barco.blend'))
render('Exterior')
objects['DoorL'].rotation_euler.z=-1.47
objects['DoorR'].rotation_euler.z=1.47
objects['Roof'].hide_render=True
position((1.45,-4.7,11),(.25,0,.7),7.52)
render('Deck')
position((1.68,-.54,3.6),(-.82,0,.85),3.52)
render('Cabine')
