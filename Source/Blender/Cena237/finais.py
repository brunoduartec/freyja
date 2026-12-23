"""Aviso com o embarque adiado (C15) e cabeça de pedra da enseada (C18), spec 237.
Uso: blender -b --factory-startup --python Source/Blender/Cena237/finais.py"""
import os, re
HERE = os.path.dirname(os.path.abspath(__file__))
src = open(os.path.join(HERE, "build.py"), encoding="utf-8").read()
exec(compile(src[:src.index("import random")].replace("__file__", repr(os.path.join(HERE, "build.py"))), "kit", "exec"))
import random; random.seed(5)

k = Kit("Aviso_Adiado"); k.box((0, 0, .003), (.21, .30, .004), PAPER); z = .006
k.box((0, .105, z), (.13, .018, .002), INK)
for i in range(4): k.box((-.015 * (i == 3), .055 - i * .032, z), (.155 - .03 * (i == 3), .007, .002), INK)
k.box((0, -.10, z), (.15, .016, .002), RED); k.box((0, -.02, z + .002), (.24, .045, .002), BLUE, R(24, "Z")); k.save(0)
# Rocha com perfil de rosto, olhando para +X; a origem fica na linha d'água.
k = Kit("Cabeca_Pedra")
def rock(c, size, rot=None, color=STONE):
    v = k.box(c, size, color, rot, bevel=min(size) * .16)
    for q in v: q.co += Vector([random.uniform(-.07, .07) for _ in range(3)])
rock((0, 0, .2), (3.6, 3.0, 2.6)); rock((-.15, 0, 2.2), (2.5, 2.2, 2.4)); rock((-.3, 0, 3.9), (2.4, 2.1, 1.5), R(-8, "Y"))
rock((1.02, 0, 3.35), (.7, 1.9, .42), R(8, "Y"), STONE2); rock((1.3, 0, 2.65), (.62, .55, 1.05), R(-22, "Y"), STONE2)
rock((1.0, 0, 1.75), (.6, 1.15, .24), R(4, "Y")); rock((.98, 0, 1.42), (.6, 1.1, .22), R(-6, "Y")); rock((.85, 0, .95), (.8, 1.3, .6), None, STONE2)
for s in (-1, 1): k.box((1.08, s * .56, 2.98), (.2, .46, .26), INK); rock((-.1, s * 1.15, 2.7), (.6, .3, .9))
rock((-1.9, 1.3, -.1), (1.8, 1.5, 1.3), R(30, "Z")); rock((1.8, -1.4, -.3), (1.3, 1.2, .9), R(20, "Z"))
k.save(4)
image.pack(); bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Finais237.blend"))
sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.color_type = "TEXTURE"; sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = 600, 500; cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); sc.collection.objects.link(cam); sc.camera = cam
cam.location = (10, -11, 4); cam.rotation_euler = (math.radians(82), 0, math.radians(30)); cam.data.lens = 40
sc.render.filepath = os.environ.get("PRANCHA", "/tmp/x.png"); bpy.ops.render.render(write_still=True); print("KIT", json.dumps(report))
