"""Prepara o rig aviário do Tripo e exporta a animação Fly para o Freyja."""
from math import pi, radians, sin
from pathlib import Path

import bpy
from mathutils import Quaternion


FOLDER = Path(__file__).resolve().parent
ROOT = FOLDER.parents[3]
DESTINATION = ROOT / "Freyja/Assets/_Project/Art/Characters/Animals/Pombo"
SOURCE = FOLDER / "Pombo_Asas_Abertas_Rig.glb"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE))
scene = bpy.context.scene
rig, = (obj for obj in scene.objects if obj.type == "ARMATURE")
mesh, = (obj for obj in scene.objects if obj.type == "MESH"
         and any(mod.type == "ARMATURE" and mod.object == rig for mod in obj.modifiers))
rig.name = "Pombo_Rig"
rig.show_in_front = True
mesh.name = "Pombo"

names = {
    "tripo::Root": "Root",
    "tripo::Head_0": "Neck",
    "tripo::Head_2": "Head",
    "tripo::Spine_2": "WingShoulder.L", "bone_9": "WingArm.L",
    "bone_10": "WingForearm.L", "bone_11": "WingTip.L",
    "bone_12": "WingShoulder.R", "bone_13": "WingArm.R",
    "bone_14": "WingForearm.R", "bone_15": "WingTip.R",
    "tripo::0_Left_Limb_0": "Leg.L", "tripo::0_Right_Limb_0": "Leg.R",
    "bone_1": "Tail",
}
for old, new in names.items():
    rig.data.bones[old].name = new
    group = mesh.vertex_groups.get(old)
    if group is not None:
        group.name = new

scene.render.fps = 30
scene.frame_start, scene.frame_end = 1, 11
action = bpy.data.actions.new("Fly")
action.use_fake_user = True
rig.animation_data_create().action = action


def rotate(name, axis, degrees, frame):
    pose = rig.pose.bones[name]
    rest = (rig.matrix_world @ pose.bone.matrix_local).to_quaternion()
    pose.rotation_mode = "QUATERNION"
    pose.rotation_quaternion = rest.inverted() @ Quaternion(axis, radians(degrees)) @ rest
    pose.keyframe_insert("rotation_quaternion", frame=frame, group=name)


for frame in range(scene.frame_start, scene.frame_end + 1):
    phase = 2 * pi * (frame - 1) / (scene.frame_end - scene.frame_start)
    pitch = 22 + 2 * sin(phase)
    rotate("Root", (1, 0, 0), pitch, frame)
    rotate("Neck", (1, 0, 0), -9 - 1.5 * sin(phase), frame)
    rotate("Head", (1, 0, 0), -6, frame)
    rotate("Tail", (1, 0, 0), -5 + 4 * sin(phase - 0.5), frame)
    for side, sign in (("L", -1), ("R", 1)):
        rotate(f"WingShoulder.{side}", (0, 1, 0), sign * (4 + 33 * sin(phase)), frame)
        rotate(f"WingArm.{side}", (0, 1, 0), sign * 8 * sin(phase - 0.26), frame)
        rotate(f"WingForearm.{side}", (0, 1, 0), sign * 15 * sin(phase - 0.54), frame)
        rotate(f"WingTip.{side}", (0, 1, 0), sign * 8 * sin(phase - 0.8), frame)
        rotate(f"Leg.{side}", (1, 0, 0), 52, frame)

scene.frame_set(scene.frame_start)
bpy.ops.file.pack_all()
texture = next(node.image for node in mesh.active_material.node_tree.nodes if node.type == "TEX_IMAGE")
texture.save(filepath=str(DESTINATION / "Pombo_BaseColor.jpg"), save_copy=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.object.select_all(action="DESELECT")
for obj in (rig, mesh):
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.wm.save_as_mainfile(filepath=str(FOLDER / "Pombo_Voo.blend"), compress=True)
bpy.ops.export_scene.fbx(filepath=str(DESTINATION / "Pombo.fbx"), use_selection=True,
                         axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_actions=False,
                         bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0,
                         path_mode="STRIP")
