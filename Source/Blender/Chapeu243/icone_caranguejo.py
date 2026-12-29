"""Ícone do contador de caranguejos (spec 243). Uso: blender -b Source/Blender/Animais/Caranguejo/Caranguejo_Caminhada.blend --python este.py"""
import json
import math
from pathlib import Path

import bpy
from mathutils import Euler, Vector

ICON = Path(__file__).resolve().parents[3] / "Freyja/Assets/_Project/Resources/IslandUI/CrabCounter.png"

scene = bpy.context.scene
crab = max((o for o in scene.objects if o.type == "MESH"), key=lambda o: len(o.data.polygons))
for other in scene.objects:
    if other.type in {"MESH", "LIGHT", "CAMERA"} and other is not crab:
        other.hide_render = True
scene.frame_set(scene.frame_start)
box = [crab.matrix_world @ Vector(c) for c in crab.bound_box]
low = Vector(min(p[i] for p in box) for i in range(3))
high = Vector(max(p[i] for p in box) for i in range(3))
middle, width = (low + high) / 2, max(high - low)

scene.render.engine = "CYCLES"
scene.cycles.samples, scene.cycles.device = 48, "CPU"
scene.render.threads_mode, scene.render.threads = "FIXED", 4
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 128
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format, scene.render.image_settings.color_mode = "PNG", "RGBA"
scene.view_settings.view_transform = "Standard"
scene.world = bpy.data.worlds.new("Icone")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (1, .95, .88, 1)
scene.world.node_tree.nodes["Background"].inputs[1].default_value = .8
sun = bpy.data.objects.new("Sol do icone", bpy.data.lights.new("Sol do icone", "SUN"))
sun.data.energy = 3
sun.rotation_euler = Euler((math.radians(35), math.radians(-22), 0))
camera = bpy.data.objects.new("Camera do icone", bpy.data.cameras.new("Camera do icone"))
camera.data.type, camera.data.ortho_scale = "ORTHO", width * 1.08
camera.location = middle + Vector((0, -1.0, 1.15)) * width * 2
camera.rotation_euler = (middle - camera.location).to_track_quat("-Z", "Y").to_euler()
for obj in (sun, camera):
    scene.collection.objects.link(obj)
scene.camera = camera
scene.render.filepath = str(ICON)
bpy.ops.render.render(write_still=True)
print("RESUMO " + json.dumps({"malha": crab.name, "largura": round(width, 3), "materiais": [m.name for m in crab.data.materials]}))
