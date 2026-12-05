"""B2 masonry panels on a 1.80 m grid, with the Tripo donor atlas."""
from pathlib import Path
from random import Random
import bpy
from mathutils import Vector, geometry
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / "Freyja/Assets/_Project/Art/Environment"
DEST = ART / "Paineis148"
DONOR = ART / "Islands/Island023Tripo"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(DONOR / "Piece03.fbx"))
ref = next(o for o in bpy.context.scene.objects if o.type == "MESH")
m = ref.data
vertices = [ref.matrix_world @ v.co for v in m.vertices]
indices = [tuple(f.vertices) for f in m.polygons]
bvh = BVHTree.FromPolygons(vertices, indices, all_triangles=True)
atlas = m.materials[0]
atlas.name = "Piece03"
for node in atlas.node_tree.nodes:
    if node.type == "TEX_IMAGE":
        node.image.filepath = str(DONOR/"Piece03.png")
        node.image.pack()
        node.interpolation = "Closest"

def uv_at(x,z):
    point,_,i,_ = bvh.ray_cast(Vector((x,-1,z)),Vector((0,1,0)))
    if point is None:
        raise ValueError((x,z))
    uv = [Vector((*m.uv_layers.active.data[j].uv,0)) for j in m.polygons[i].loop_indices]
    p = geometry.barycentric_transform(point, *(vertices[k] for k in indices[i]), *uv)
    return p.x,p.y

stone=[uv_at(x,z) for x,z in [(-.35,.13),(-.32,.21),(-.30,.30),(.35,.14),(.37,.22),(.25,.09),(-.02,.37)]]
inner=uv_at(.035,.34)
wood=[uv_at(x,z) for x,z in [(-.218,.25),(-.184,.28),(-.156,.25),(-.13,.25)]]
window=uv_at(.134,.32)
bpy.data.objects.remove(ref,do_unlink=True)

def box(low,high,coord,radius=.004):
    pts=[(x,y,z) for z in (low[2],high[2]) for y in (low[1],high[1]) for x in (low[0],high[0])]
    faces=[(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)]
    mesh=bpy.data.meshes.new("Bloco")
    mesh.from_pydata(pts,[],faces)
    mesh.update()
    mesh.materials.append(atlas)
    uv=mesh.uv_layers.new()
    for face in mesh.polygons:
        for loop,(du,dv) in zip(face.loop_indices,[(-1,-1),(1,-1),(1,1),(-1,1)]):
            uv.data[loop].uv=(coord[0]+du*radius,coord[1]+dv*radius)
    o=bpy.data.objects.new("Bloco",mesh)
    bpy.context.scene.collection.objects.link(o)
    return o

def panel(name, opening):
    rng=Random(44)
    if opening:
        a,b,z0,z1=opening
        zones=[(-.9,a,0,2.6),(b,.9,0,2.6),(a,b,z1,2.6)]
        if z0: zones.append((a,b,0,z0))
    else:
        zones=[(-.9,.9,0,2.6)]
    parts=[]
    for a,b,z0,z1 in zones:
        parts.append(box((a,-.09,z0),(b,.09,z1),inner))
        for row in range(9):
            bottom=max(z0,row*2.6/9)
            top=min(z1,(row+1)*2.6/9)
            if top-bottom<.02: continue
            offset=0.18*(row%2)
            edges=sorted({a,b,*[max(a,min(b,-.9+i*.36+offset)) for i in range(7)]})
            for l,r in zip(edges,edges[1:]):
                if r-l<.02: continue
                parts.append(box((l+.006,-rng.uniform(.105,.135),bottom+.008),(r-.006,-.087,top-.008),rng.choice(stone)))
    return export(name,parts)

def export(name,parts):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    if len(parts)>1: bpy.ops.object.join()
    obj=bpy.context.object
    obj.name=name
    bpy.ops.export_scene.fbx(filepath=str(DEST/(name+".fbx")),use_selection=True,axis_forward="-Z",axis_up="Y",
        apply_unit_scale=True,apply_scale_options="FBX_SCALE_UNITS",bake_space_transform=True,
        object_types={"MESH"},bake_anim=False,add_leaf_bones=False)
    return obj

modules=[panel("Parede_Lisa",None),panel("Parede_Porta",(-.49,.49,0,2.09)),panel("Parede_Janela",(-.49,.49,1.04,1.94))]
door=[box((i*.235,-.038,.025),((i+1)*.235-.004,.038,2.065),wood[i],.0025) for i in range(4)]
door += [box((.018,-.055,z),(.922,.055,z+.075),wood[3]) for z in (.24,1.76)]
door += [box((.79,-.065,.98),(.88,.065,1.035),stone[3],.001)]
modules.append(export("Porta",door))
win=[box((-.46,-.055,z),(.46,.055,z+.066),wood[3]) for z in (0,.405,.815)]
win.extend(box((x,-.055,0),(x+.062,.055,.881),wood[0]) for x in (-.46,-.031,.398))
win.append(box((-.43,-.012,.035),(.43,.012,.85),window,.0018))
modules.append(export("Janela",win))
for i,o in enumerate(modules): o.location.x=i*2.1
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name("KitPaineisB2.blend")))
