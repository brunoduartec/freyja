"""Blender -b --factory-startup -P figurino.py. Acessórios em metros, frente em -Y."""
import bpy as b
from pathlib import Path
from math import pi, cos, sin
from mathutils import Matrix
src=Path(__file__).resolve().parent
dst=src.parents[2]/'Freyja/Assets/_Project/Resources/Hotel248'
dst.mkdir(exist_ok=True,parents=True)
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
def tinta(name,hexcolor):
    m=b.data.materials.new(name)
    m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(hexcolor))+(1,)
    shader=m.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=m.diffuse_color
    shader.inputs['Roughness'].default_value=.52
    m.roughness=.52
    return m
night=tinta('Sarja','14233B')
band=tinta('Marinho','284565')
gold=tinta('Distintivo','FFC25A')
black=tinta('Ferro','20232B')
steel=tinta('Aco','758995')
green=tinta('Esmalte','38706A')
red=tinta('Cobre','BC6239')
blue=tinta('Indigo','244677')
edge=tinta('Fio','8DC6E0')
parts=[]
def add(o,m):
    o.data.materials.append(m)
    parts.append(o)
def box(x,y,z,a,d,h,m,rot=0):
    b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z),rotation=(rot,0,0))
    o=b.context.object
    o.dimensions=(a,d,h)
    add(o,m)
def disk(x,y,z,r,h,m,rot=0,r2=None):
    b.ops.mesh.primitive_cone_add(vertices=12,radius1=r,radius2=r if r2 is None else r2,
        depth=h,location=(x,y,z),rotation=(rot,0,0))
    add(b.context.object,m)
def finish(name):
    b.ops.object.select_all(action='DESELECT')
    for obj in parts: obj.select_set(True)
    b.context.view_layer.objects.active=parts[0]
    b.ops.object.join()
    o=b.context.object
    o.name=o.data.name=name
    o.data.transform(o.matrix_world)
    o.matrix_world=Matrix.Identity(4)
    parts.clear()
disk(0,0,.01,.148,.072,night,0,.178)
disk(0,0,-.031,.148,.045,band)
disk(0,0,-.045,.15,.008,gold)
disk(0,-.102,-.059,.119,.014,black,.14)
disk(0,-.155,.002,.034,.015,gold,pi/2)
disk(0,-.166,.002,.017,.006,band,pi/2)
finish('Quepe')
box(0,-.066,.062,.054,.228,.058,black)
box(0,-.079,.075,.056,.167,.023,steel)
box(0,.011,0,.049,.069,.132,night,.23)
box(0,-.16,.097,.012,.015,.013,black)
finish('Arma')
box(0,0,0,.41,.36,.23,green)
box(0,0,.12,.44,.38,.035,steel)
box(0,0,.195,.38,.33,.12,green)
for x in (-.153,.153):
    for y in (-.135,.135): disk(x,y,.26,.02,.021,gold)
disk(0,0,.27,.065,.036,black)
disk(0,0,.292,.06,.014,red)
for x in (-.168,.135):
    disk(x,.2,-.03,.078,.068,black,pi/2)
    disk(x,.241,-.03,.045,.022,steel,pi/2)
    disk(x,.257,-.03,.016,.012,gold,pi/2)
for z in (-.098,.039): box(0,.208,z,.31,.033,.017,black)
for x in (-.233,.233):
    disk(x,0,.013,.033,.32,red)
    disk(x,0,.16,.041,.04,gold)
for z in (.157,.185,.213): box(0,.17,z,.24,.017,.009,night)
finish('Motor')
def fabric(levels):
    n=20
    v=[]; faces=[]
    for j,(r,z,back,point) in enumerate(levels):
        for i in range(n):
            a=i*2*pi/n
            R=r*(1+.05*(-1)**i)
            v.append((R*sin(a),back-R*.82*cos(a),z-point*abs(cos(a))**4))
            k=j*n+i; u=j*n+(i+1)%n
            if j: faces.append((k,u,u-n,k-n))
    mesh=b.data.meshes.new('tecido')
    mesh.from_pydata(v,[],faces)
    o=b.data.objects.new('tecido',mesh)
    b.context.collection.objects.link(o)
    add(o,blue)
    mesh.materials.append(edge)
    for f in list(mesh.polygons)[-n:]: f.material_index=1
fabric([(.135,1.48,0,.02),(.305,1.35,0,.08),(.33,1.22,.02,.19),(.337,1.195,.02,.19)])
fabric([(.16,1.17,0,0),(.226,.94,0,.02),(.30,.56,.09,.04),(.41,.16,.21,.12),(.42,.135,.21,.12)])
disk(0,-.217,1.317,.049,.021,edge,pi/2)
for i in range(20):
    a=i*pi/10
    disk(.326*sin(a),.02-.27*cos(a),1.157-.19*abs(cos(a))**4,.005,.1,edge,0,.012)
# Mechas em fitas facetadas presas à nuca. Frente do vestido em -Y.
for strand in range(-4,5):
    v=[]; faces=[]
    for j in range(9):
        t=j/8
        x=strand*.036 + t*t*.24 + sin(t*8+strand)*.045
        y=.067+t*.47-.005*strand**2
        z=1.67 - t*(.68+.12*cos(strand*2.3))
        for i in range(5):
            a=i*2*pi/5
            w=.062*(1-.93*t*t)
            v.append((x+cos(a)*w,y+sin(a)*w,z+sin(a)*w*.45))
            k=j*5+i; u=j*5+(i+1)%5
            if j: faces.append((k,u,u-5,k-5))
    mesh=b.data.meshes.new('ondas')
    mesh.from_pydata(v,[],faces)
    o=b.data.objects.new('ondas',mesh)
    b.context.collection.objects.link(o)
    add(o,edge if strand in (-3,2) else blue)
finish('Xale')
b.ops.wm.save_as_mainfile(filepath=str(src/'Figurino.blend'))
b.ops.export_scene.fbx(filepath=str(dst/'Detalhes.fbx'),axis_forward='-Z',axis_up='Y',apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,add_leaf_bones=False,bake_anim=False)
print('Prologo',[(o.name, len(o.data.polygons)) for o in b.context.scene.objects])
