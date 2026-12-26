"""Objetos de mão das cinematics (spec 237). Y do Blender aponta para trás no Unity; origem na base, salvo o remo.
Uso: blender -b --factory-startup --python Source/Blender/Cena237/build.py"""
import bpy, bmesh, json, math, os
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.abspath(os.path.join(HERE, "../../../Freyja/Assets/_Project/Art/Props/Cena237"))
bpy.ops.wm.read_factory_settings(use_empty=True)
COLORS = [(.52, .50, .47), (.64, .61, .56), (.45, .27, .15), (.62, .40, .22), (.16, .33, .58), (.80, .74, .60),
          (.93, .88, .76), (.20, .17, .15), (.85, .62, .28), (.74, .30, .24), (.88, .82, .86), (.55, .66, .78),
          (.35, .20, .11), (.95, .93, .88), (.30, .45, .62), (.12, .42, .80)]
STONE, STONE2, LEATHER, WOOD, CLOTH, STRAW, PAPER, INK, BRASS, RED, WOOL, WOOL2, DARK, WHITE, WAVE, BLUE = range(16)
N = len(COLORS)
image = bpy.data.images.new("Cena_Paleta", N, 1)
image.pixels = [c for p in COLORS for c in (*p, 1)]
image.filepath_raw, image.file_format = os.path.join(ART, "Cena_Paleta.png"), "PNG"
image.save()
mat = bpy.data.materials.new("Cena237"); mat.use_nodes = True
node = mat.node_tree.nodes.new("ShaderNodeTexImage"); node.image, node.interpolation = image, "Closest"
mat.node_tree.links.new(node.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
report = {}
class Kit:
    def __init__(s, name): s.name, s.bm = name, bmesh.new(); s.uv = s.bm.loops.layers.uv.new("UVMap")
    def paint(s, faces, color):
        for f in faces:
            for l in f.loops: l[s.uv].uv = ((color + .5) / N, .5)
    def of(s, verts, color):
        faces = {f for v in verts for f in v.link_faces}; s.paint(faces, color); return verts
    def box(s, c, size, color, rot=None, bevel=0):
        v = bmesh.ops.create_cube(s.bm, size=1)["verts"]
        bmesh.ops.transform(s.bm, verts=v, matrix=Matrix.Translation(c) @ (rot or Matrix()) @ Matrix.Diagonal((*size, 1)))
        if bevel:
            e = {e for q in v for e in q.link_edges}
            r = bmesh.ops.bevel(s.bm, geom=list(e), offset=bevel, segments=1, affect="EDGES")
            v = list({q for f in r["faces"] for q in f.verts} | {q for q in v if q.is_valid})
        return s.of(v, color)
    def cone(s, c, r1, r2, h, color, seg=10, rot=None):
        v = bmesh.ops.create_cone(s.bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=h,
            matrix=Matrix.Translation(c) @ (rot or Matrix()))["verts"]
        return s.of(v, color)
    def save(s, x):
        mesh = bpy.data.meshes.new(s.name); s.bm.normal_update(); s.bm.to_mesh(mesh); mesh.materials.append(mat)
        o = bpy.data.objects.new(s.name, mesh); bpy.context.collection.objects.link(o)
        for q in bpy.context.selected_objects: q.select_set(False)
        o.select_set(True); bpy.context.view_layer.objects.active = o
        bpy.ops.export_scene.fbx(filepath=os.path.join(ART, s.name + ".fbx"), use_selection=True, object_types={"MESH"},
            apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
            mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
        report[s.name] = [len(mesh.polygons), [round(v, 2) for v in o.dimensions]]
        o.location.x = x
R = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax)
import random; random.seed(3)
# Bloco de cantaria
k = Kit("Bloco_Pedra"); v = k.box((0, 0, .11), (.42, .26, .22), STONE, bevel=.025)
for q in v: q.co += Vector([random.uniform(-.008, .008) for _ in range(3)])
k.paint([f for f in k.bm.faces if f.normal.z > .5], STONE2); k.save(0)
# Marmita: panelinha num pano com nó
k = Kit("Marmita"); k.cone((0, 0, .06), .10, .135, .12, CLOTH, 8); k.cone((0, 0, .15), .135, .05, .06, CLOTH, 8)
k.cone((0, 0, .012), .125, .11, .02, WHITE, 8)
for a in (35, 145, 215, 325):
    d = R(a, "Z"); k.box((Matrix.Translation((0, 0, .20)) @ d @ Vector((.055, 0, 0)))[:], (.10, .04, .018), CLOTH, d @ R(-28, "Y"))
k.cone((0, 0, .185), .035, .03, .035, WHITE, 6); k.save(.7)
# Mala de couro
k = Kit("Mala"); k.box((0, 0, .21), (.62, .20, .40), LEATHER, bevel=.02)
for x in (-.18, .18): k.box((x, 0, .21), (.05, .215, .412), DARK)
for x in (-.18, .18): k.box((x, -.112, .30), (.045, .014, .05), BRASS)
for x in (-.08, .08): k.box((x, 0, .43), (.025, .03, .05), DARK)
k.box((0, 0, .462), (.19, .035, .025), DARK); k.save(1.6)
# Casaquinho de tricô, pendurado entre as mãos
k = Kit("Casaco_Bebe"); k.box((0, 0, -.13), (.24, .045, .26), WOOL, bevel=.012)
for s in (-1, 1): k.box((s * .155, 0, -.06), (.15, .04, .085), WOOL, R(s * 28, "Y"), bevel=.01)
for z in (-.24, -.20): k.box((0, 0, z), (.246, .05, .014), WOOL2)
for z in (-.05, -.11, -.17): k.box((0, -.026, z), (.022, .012, .022), BLUE)
k.box((0, 0, .0), (.10, .05, .02), WOOL2); k.save(2.5)
# Remo: punho em +Y, pá em -Y; origem na forqueta
# Da forqueta à água são 62 cm: com menos cabo para fora, a pá só chegaria nela furando o casco.
k = Kit("Remo"); k.cone((0, -.45, 0), .024, .02, 2.62, WOOD, 6, R(90, "X")); k.box((0, -1.92, 0), (.15, .55, .025), WOOD, bevel=.01)
k.box((0, -2.12, 0), (.154, .10, .029), BLUE); k.box((0, 0, 0), (.055, .10, .055), DARK); k.save(3.2)
# Aviso: folha escrita, com o risco e a correção
k = Kit("Aviso"); k.box((0, 0, .003), (.21, .30, .004), PAPER); z = .006
k.box((0, .105, z), (.13, .018, .002), INK)
for i in range(4): k.box((-.015 * (i == 3), .055 - i * .032, z), (.155 - .03 * (i == 3), .007, .002), INK)
k.box((0, -.10, z), (.15, .016, .002), RED); k.save(4)
# Livro de registro aberto
k = Kit("Registro_Aberto"); k.box((0, 0, .008), (.46, .31, .014), DARK)
for s in (-1, 1):
    k.box((s * .108, 0, .024), (.205, .285, .018), WHITE, R(s * -3, "Y"))
    for i in range(7): k.box((s * .108, .10 - i * .032, .0345), (.15 - .03 * (i % 3), .006, .002), RED if s > 0 and i == 4 else INK, R(s * -3, "Y"))
k.save(4.8)
# Panela da festa, com colher
k = Kit("Panela_Festa"); k.cone((0, 0, .10), .15, .17, .20, INK, 10); k.cone((0, 0, .205), .175, .175, .015, STONE, 10)
k.cone((0, 0, .212), .15, .15, .008, RED, 10)
for s in (-1, 1): k.box((s * .19, 0, .16), (.06, .07, .02), INK)
k.cone((.06, .03, .27), .012, .012, .24, WOOD, 5, R(25, "Y")); k.save(5.6)
image.pack(); bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Cena237.blend"))
# Prancha de conferência
sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.color_type = "TEXTURE"; sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 1500, 420; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 6.8; cam.location = (2.8, -5, 3.6); cam.rotation_euler = (math.radians(55), 0, 0)
bpy.data.objects["Aviso"].rotation_euler.x = bpy.data.objects["Registro_Aberto"].rotation_euler.x = .3
sc.render.filepath = os.environ.get("PRANCHA", "/tmp/x.png"); bpy.ops.render.render(write_still=True); print("KIT", json.dumps(report))
