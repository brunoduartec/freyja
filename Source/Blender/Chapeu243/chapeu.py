"""Chapéu de palha de Tomás, com a planta da mina dobrada na fita, e o montinho de areia do caranguejo (spec 243).

Uso: Blender -b --factory-startup --python Source/Blender/Chapeu243/chapeu.py
Grava a fonte .blend ao lado, os FBX e a paleta em Art/Props/Caranguejos243 e o ícone em Resources/IslandUI.
Na Unity: Freyja/Caranguejos/Montar. Medidas tiradas da cabeça de Tomás (28 x 27 cm na altura da aba).
"""
import json
import math
import random
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[2] / "Freyja/Assets/_Project"
ART = PROJECT / "Art/Props/Caranguejos243"
ICON = PROJECT / "Resources/IslandUI/InventoryHat.png"
SIDES = 18
STRAW, STRAW_LIGHT, STRAW_DARK, BAND, BAND_DARK, PAPER, PAPER_SHADE, LINING = range(8)
PALETTE = ("D9B25F", "E8C879", "BD9144", "355B74", "27465B", "F1E3C0", "D8C49A", "8A6632")


def rgb(code):
    return tuple(int(code[i:i + 2], 16) / 255 for i in (0, 2, 4))


def palette_image():
    size = 8
    image = bpy.data.images.new("Chapeu_Paleta", len(PALETTE) * size, size)
    pixels = []
    for _ in range(size):
        for code in PALETTE:
            pixels += [*rgb(code), 1.0] * size
    image.pixels = pixels
    image.filepath_raw = str(ART / "Chapeu_Paleta.png")
    image.file_format = "PNG"
    image.save()
    return image


def ring(bm, radius, height, wave=0.0):
    points = []
    for i in range(SIDES):
        angle = math.tau * i / SIDES
        lift = wave * math.cos(2 * angle) + wave * .35 * math.sin(3 * angle + .6)
        points.append(bm.verts.new((radius * math.sin(angle), -radius * .97 * math.cos(angle), height + lift)))
    return points


def bridge(bm, first, second, tones, swatches):
    for i in range(SIDES):
        j = (i + 1) % SIDES
        face = bm.faces.new((first[i], first[j], second[j], second[i]))
        swatches[face] = tones[i % len(tones)]


def cap(bm, border, height, tones, swatches, flip=False):
    center = bm.verts.new((0, 0, height))
    for i in range(SIDES):
        pair = (border[i], border[(i + 1) % SIDES])
        face = bm.faces.new((*(reversed(pair) if flip else pair), center))
        swatches[face] = tones[i % len(tones)]


def build_hat(material):
    bm = bmesh.new()
    swatches = {}
    # De fora para dentro: aba, copa e forro. A aba levanta dos lados e cai na frente e atrás.
    under = ring(bm, .150, -.006, .001)
    edge_low = ring(bm, .268, -.020, .013)
    edge = ring(bm, .272, -.012, .013)
    weave = ring(bm, .215, .000, .006)
    foot = ring(bm, .162, .004, .001)
    crown = [ring(bm, r, h) for r, h in ((.160, .050), (.153, .102), (.137, .141), (.098, .160))]
    plain, light, dark = (STRAW,), (STRAW_LIGHT, STRAW), (STRAW_DARK, STRAW)
    bridge(bm, under, edge_low, (LINING, STRAW_DARK), swatches)
    bridge(bm, edge_low, edge, (STRAW_DARK,), swatches)
    bridge(bm, edge, weave, light, swatches)
    bridge(bm, weave, foot, dark, swatches)
    bridge(bm, foot, crown[0], plain, swatches)
    bridge(bm, crown[0], crown[1], light, swatches)
    bridge(bm, crown[1], crown[2], dark, swatches)
    bridge(bm, crown[2], crown[3], light, swatches)
    cap(bm, crown[3], .152, plain, swatches)
    inner = [under] + [ring(bm, r, h) for r, h in ((.150, .046), (.143, .098), (.110, .140))]
    for low, high in zip(inner, inner[1:]):
        bridge(bm, high, low, (LINING,), swatches)
    cap(bm, inner[-1], .143, (LINING,), swatches, flip=True)

    ribbon = [ring(bm, r, h) for r, h in ((.163, .008), (.1665, .012), (.1655, .042), (.160, .046))]
    for low, high, tone in zip(ribbon, ribbon[1:], (BAND_DARK, BAND, BAND_DARK)):
        bridge(bm, low, high, (tone,), swatches)

    # A planta: folha dobrada em três, presa na fita do lado direito e um pouco à frente.
    angle = math.radians(52)
    place = Matrix.Translation((.171 * math.sin(angle), -.166 * math.cos(angle), .052)) @ \
        Euler((math.radians(-9), 0, angle)).to_matrix().to_4x4() @ Euler((0, math.radians(11), 0)).to_matrix().to_4x4()
    for depth, width, tall, tone in ((.0, .066, .098, PAPER_SHADE), (-.005, .062, .090, PAPER)):
        corners = [(-width / 2, depth, -.030), (width / 2, depth, -.030), (width / 2, depth, tall - .030), (-width / 2, depth, tall - .030)]
        front = [bm.verts.new(place @ Vector(c)) for c in corners]
        back = [bm.verts.new(place @ Vector((x, y + .004, z))) for x, y, z in corners]
        swatches[bm.faces.new(front)] = tone
        swatches[bm.faces.new(back[::-1])] = PAPER_SHADE
        for i in range(4):
            j = (i + 1) % 4
            swatches[bm.faces.new((front[j], front[i], back[i], back[j]))] = PAPER_SHADE

    # O forro e a copa já saem com o lado certo; a normal é conferida depois, no arquivo exportado.
    uv = bm.loops.layers.uv.new("UVMap")
    for face, tone in swatches.items():
        for loop in face.loops:
            loop[uv].uv = ((tone + .5) / len(PALETTE), .5)
    mesh = bpy.data.meshes.new("Chapeu_Palha")
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    hat = bpy.data.objects.new("Chapeu_Palha", mesh)
    bpy.context.scene.collection.objects.link(hat)
    return hat


def build_mound(material):
    rng = random.Random(243)
    bm = bmesh.new()
    sides = 11
    rings = []
    for radius, height in ((.215, -.030), (.170, .010), (.105, .040)):
        rings.append([bm.verts.new((radius * rng.uniform(.88, 1.1) * math.sin(math.tau * i / sides),
                                    -radius * .85 * rng.uniform(.88, 1.1) * math.cos(math.tau * i / sides),
                                    height * rng.uniform(.8, 1.2))) for i in range(sides)])
    top = bm.verts.new((.01, 0, .046))
    for low, high in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((low[i], low[j], high[j], high[i]))
    for i in range(sides):
        bm.faces.new((rings[-1][i], rings[-1][(i + 1) % sides], top))
    uv = bm.loops.layers.uv.new("UVMap")
    for face in bm.faces:
        for loop in face.loops:
            loop[uv].uv = loop.vert.co.xy  # em metros: a areia do terreno entra no mesmo tamanho
    mesh = bpy.data.meshes.new("Monte_Areia")
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    mound = bpy.data.objects.new("Monte_Areia", mesh)
    bpy.context.scene.collection.objects.link(mound)
    return mound


def export(obj, name):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=str(ART / name), use_selection=True, object_types={"MESH"}, axis_forward="-Z",
                             axis_up="Y", bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL",
                             mesh_smooth_type="FACE", bake_anim=False)


def render_icon(hat, path, size, eye, focus):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.cycles.device = "CPU"
    scene.render.threads_mode, scene.render.threads = "FIXED", 4
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.view_settings.view_transform = "Standard"
    scene.world = scene.world or bpy.data.worlds.new("Mundo")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.85, .8, .72, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .55
    sun = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", "SUN"))
    sun.data.energy, sun.data.angle = 2.6, .2
    sun.rotation_euler = Euler((math.radians(38), math.radians(-24), 0))
    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    camera.data.type, camera.data.ortho_scale = "ORTHO", .60
    camera.location = eye
    camera.rotation_euler = (Vector(focus) - Vector(eye)).to_track_quat("-Z", "Y").to_euler()
    for obj in (sun, camera):
        scene.collection.objects.link(obj)
    scene.camera = camera
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ART.mkdir(parents=True, exist_ok=True)
    material = bpy.data.materials.new("Chapeu_Palha")
    material.use_nodes = True
    texture = material.node_tree.nodes.new("ShaderNodeTexImage")
    texture.image, texture.interpolation = palette_image(), "Closest"
    shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = .9
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    sand = bpy.data.materials.new("Monte_Areia")
    sand.diffuse_color = (.87, .77, .55, 1)

    hat, mound = build_hat(material), build_mound(sand)
    export(hat, "Chapeu_Palha.fbx")
    export(mound, "Monte_Areia.fbx")
    mound.hide_render = True
    mound.location.x = .6
    render_icon(hat, ICON, 192, (.62, -.95, .62), (0, 0, .055))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "Chapeu243.blend"))
    size = lambda o: [round(v, 3) for v in o.dimensions]
    print("RESUMO " + json.dumps({"chapeu": {"faces": len(hat.data.polygons), "m": size(hat)},
                                  "monte": {"faces": len(mound.data.polygons), "m": size(mound)}}))


main()
