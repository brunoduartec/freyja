"""Gera o ciclo Walk compartilhado pelas quatro pelagens do gato."""
from math import pi, radians, sin
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree


SOURCE = Path(bpy.data.filepath)
DESTINATION = SOURCE.parents[4] / "Freyja/Assets/_Project/Art/Characters/Animals/Gatos"
rig = bpy.data.objects["Gato_Ruivo_Rig"]
mesh = bpy.data.objects["Gato_Ruivo"]
scene = bpy.context.scene


def align_head_forward():
    """Corrige a cabeça que veio voltada para o lado na pose-base do Tripo."""
    name = "tripo::Head_2"
    pivot = rig.matrix_world @ rig.data.bones[name].head_local
    yaw = radians(-86)

    # A cabeça gira inteira. A passagem pelo pescoço absorve a rotação sem mover o peito.
    mesh_to_world = mesh.matrix_world.copy()
    world_to_mesh = mesh_to_world.inverted()
    for vertex in mesh.data.vertices:
        world = mesh_to_world @ vertex.co
        if world.x > -0.17 or world.z < 0.53:
            continue
        weight = min(1.0, (world.z - 0.53) / 0.105)
        head_width = min(1.0, (-0.17 - world.x) / 0.055)
        weight = weight * weight * (3 - 2 * weight) * head_width * head_width * (3 - 2 * head_width)
        rotation = Matrix.Rotation(yaw * weight, 3, "Z")
        vertex.co = world_to_mesh @ (pivot + rotation @ (world - pivot))
    mesh.data.update()

    rig_to_world = rig.matrix_world.copy()
    transform = (rig_to_world.inverted() @ Matrix.Translation(pivot)
                 @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Translation(-pivot) @ rig_to_world)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for bone_name in (name, "tripo::Head_3"):
        rig.data.edit_bones[bone_name].transform(transform, scale=False)
    bpy.ops.object.mode_set(mode="OBJECT")


def repair_hind_leg():
    """Espelha a cadeia esquerda e redistribui o peso da pata de osso único."""
    existing = ("bone_21", "bone_22", "bone_23")
    replacement = ("Hind_R_Thigh", "Hind_R_Shin", "Hind_R_Paw")
    transform = rig.matrix_world.copy()
    inverse = transform.inverted()
    mirror = transform @ Matrix.Diagonal(Vector((1, -1, 1, 1))) @ inverse
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bones = rig.data.edit_bones
    parent = bones["bone_24"].parent
    for old, name in zip(existing, replacement):
        original = bones[old]
        bone = bones.new(name)
        bone.head = inverse @ (mirror @ (transform @ original.head))
        bone.tail = inverse @ (mirror @ (transform @ original.tail))
        bone.parent = parent
        parent = bone
    bpy.ops.object.mode_set(mode="OBJECT")

    original_groups = {mesh.vertex_groups[name].index: i for i, name in enumerate(existing)}
    new_groups = [mesh.vertex_groups.new(name=name) for name in replacement]
    old_group = mesh.vertex_groups["bone_24"]
    world = mesh.matrix_world.copy()
    samples = []
    affected = []
    for vertex in mesh.data.vertices:
        weights = [0.0, 0.0, 0.0]
        for group in vertex.groups:
            if group.group in original_groups:
                weights[original_groups[group.group]] = group.weight
            if group.group == old_group.index and group.weight > 0:
                affected.append((vertex.index, group.weight))
        position = world @ vertex.co
        if position.y < -0.025 and sum(weights) > 0.25:
            samples.append((position, weights))

    tree = KDTree(len(samples))
    for index, (position, _) in enumerate(samples):
        tree.insert(position, index)
    tree.balance()
    for index, weight in affected:
        position = world @ mesh.data.vertices[index].co
        position.y *= -1
        factors = [0.0, 0.0, 0.0]
        for _, sample, distance in tree.find_n(position, 4):
            for slot, amount in enumerate(samples[sample][1]):
                factors[slot] += amount / max(distance, 0.001)
        total = sum(factors)
        for group, factor in zip(new_groups, factors):
            if factor > 0:
                group.add([index], weight * factor / total, "REPLACE")
    mesh.vertex_groups.remove(old_group)


def make_walk():
    scene.render.fps = 30
    scene.frame_start = 1
    scene.frame_end = 33
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
    legs = (
        ("bone_14", 0), ("bone_18", 0.5),
        ("bone_22", 0.25), ("Hind_R_Shin", 0.75),
    )
    targets = []
    for name, offset in legs:
        joint = rig.pose.bones[name]
        rest = rig.matrix_world @ joint.tail
        target = bpy.data.objects.new(name + "_Walk_Target", None)
        scene.collection.objects.link(target)
        targets.append(target)
        ik = joint.constraints.new("IK")
        ik.target = target
        ik.chain_count = 2
        ik.use_stretch = False
        for frame in range(scene.frame_start, scene.frame_end + 1):
            phase = ((frame - scene.frame_start) / 32 + offset) % 1
            if phase < 0.62:
                stride = 0.19 * (phase / 0.62 - 0.5)
                lift = 0
            else:
                swing = (phase - 0.62) / 0.38
                stride = 0.19 * (0.5 - swing * swing * (3 - 2 * swing))
                lift = 0.058 * sin(pi * swing)
            target.location = rest + Vector((stride, 0, lift))
            target.keyframe_insert("location", frame=frame)

    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.nla.bake(frame_start=1, frame_end=33, step=1, only_selected=False,
                     visual_keying=True, clear_constraints=True, bake_types={"POSE"})
    rig.animation_data.action.name = "Walk"
    for target in targets:
        action = target.animation_data.action
        bpy.data.objects.remove(target, do_unlink=True)
        bpy.data.actions.remove(action)


def make_idle():
    walk = rig.animation_data.action
    walk.use_fake_user = True
    idle = bpy.data.actions.new("Idle")
    idle.use_fake_user = True
    rig.animation_data.action = idle
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
        bone.matrix_basis = Matrix.Identity(4)
        for channel in ("location", "rotation_quaternion", "scale"):
            for frame in (1, 33):
                bone.keyframe_insert(channel, frame=frame)
    rig.animation_data.action = walk


align_head_forward()
repair_hind_leg()
make_walk()
make_idle()
rig.animation_data.action = bpy.data.actions["Idle"]
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE.with_name("Gato_Caminhada.blend")), compress=True)

# Orienta a frente em -Y e coloca rig e malha sob a mesma transformação de exportação.
pivot = bpy.data.objects.new("Gato", None)
scene.collection.objects.link(pivot)
rig.parent = pivot
pivot.rotation_euler.z = radians(90)
bpy.ops.object.select_all(action="DESELECT")
for obj in (pivot, rig, mesh):
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(DESTINATION / "Gato.fbx"), use_selection=True,
                         axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_actions=True,
                         bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0,
                         path_mode="STRIP")
