"""Importa o GLB do Sculta em uma cena vazia e gera o rig e o ciclo Walk."""

from math import atan2, cos, pi, sin, tau
from pathlib import Path

import bpy
from mathutils import Vector


SOURCE = Path(__file__).resolve().parent
UNITY = SOURCE.parents[3] / "Freyja/Assets/_Project/Art/Animals/Caranguejo"
FPS = 30
FRAMES = 24
STRIDE = 0.054
STANCE = 0.65

# Cotas das articulações do Sculta-Pipe, em metros. O último ponto é a ponta da pata.
LEG_POINTS = (
    ((.073,-.030,.045), (.138,-.051,.067), (.169,-.069,.038), (.1821,-.0799,.0027)),
    ((.081,-.010,.047), (.161,-.011,.076), (.200,-.014,.043), (.2157,-.0208,.0030)),
    ((.081, .015,.049), (.155, .037,.074), (.193, .044,.043), (.2117, .0496,.0029)),
    ((.068, .034,.049), (.134, .079,.068), (.161, .104,.041), (.1754, .1135,.0016)),
)
CLAW_POINTS = {
    "D": ((.067,-.038,.049), (.106,-.092,.049), (.090,-.140,.049)),
    "E": ((-.070,-.038,.050), (-.116,-.095,.053), (-.086,-.148,.053)),
}


def create_bone(rig, name, start, end, parent=None, *, control=False, connected=False):
    bone = rig.data.edit_bones.new(name)
    bone.head, bone.tail = start, end
    bone.use_deform = not control
    if parent is not None:
        bone.parent = rig.data.edit_bones[parent]
        bone.use_connect = connected
    return bone


def create_rig(scene):
    armature = bpy.data.armatures.new("Esqueleto_Caranguejo")
    rig = bpy.data.objects.new("Rig_Caranguejo", armature)
    scene.collection.objects.link(rig)
    rig.show_in_front = True
    armature.display_type = "STICK"
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    create_bone(rig, "Raiz", (0,0,0), (0,.065,0))
    create_bone(rig, "Corpo", (0,0,.066), (0,.050,.066), "Raiz")
    legs = {}
    for side, sign in (("D", 1), ("E", -1)):
        for index, points in enumerate(LEG_POINTS, 1):
            name = f"{side}{index}"
            hip, knee, ankle, toe = points = tuple(Vector((sign*x,y,z)) for x,y,z in points)
            names = tuple(f"Pata_{name}_{joint}" for joint in ("Base", "Canela", "Ponta"))
            create_bone(rig, names[0], hip, knee, "Corpo")
            create_bone(rig, names[1], knee, ankle, names[0], connected=True)
            create_bone(rig, names[2], ankle, toe, names[1], connected=True)

            direction = (ankle - hip).normalized()
            bend = knee - hip - direction * (knee - hip).dot(direction)
            pole = knee + bend.normalized() * .065
            foot_control, pole_control = f"CTRL_Pata_{name}", f"Polo_{name}"
            create_bone(rig, foot_control, ankle, toe, "Raiz", control=True)
            create_bone(rig, pole_control, pole, pole + Vector((0,0,.022)), "Raiz", control=True)
            legs[name] = (points, names, foot_control, pole_control)

        shoulder, wrist, end = CLAW_POINTS[side]
        create_bone(rig, f"Braco_{side}", shoulder, wrist, "Corpo")
        create_bone(rig, f"Pinca_{side}", wrist, end, f"Braco_{side}", connected=True)

    bpy.ops.object.mode_set(mode="OBJECT")
    controls = armature.collections.new("Controles de apoio")
    poles = armature.collections.new("Polos dos joelhos")
    deform = armature.collections.new("Membros e pinças")
    for bone in armature.bones:
        if bone.name.startswith("Polo_"):
            poles.assign(bone)
        elif bone.name.startswith("Pata_"):
            deform.assign(bone)
        else:
            controls.assign(bone)
            bone.color.palette = "THEME03" if bone.name.startswith("CTRL_") else "THEME04"
    poles.is_visible = False
    deform.is_visible = False
    return rig, legs


def add_leg_constraints(rig, legs):
    for points, bones, foot, pole in legs.values():
        hip, knee, ankle, _ = points
        upper, shin, toe = (rig.pose.bones[name] for name in bones)
        ik = shin.constraints.new("IK")
        ik.name = "Apoio da pata"
        ik.target = ik.pole_target = rig
        ik.subtarget, ik.pole_subtarget = foot, pole
        ik.chain_count = 2
        ik.use_stretch = False
        bpy.context.view_layer.update()

        # Alinha o plano de flexão com o joelho do modelo em repouso.
        axis = (ankle - hip).normalized()
        expected = knee - hip
        for _ in range(3):
            actual = upper.tail - hip
            sine = axis.dot(actual.cross(expected))
            cosine = actual.dot(expected) - actual.dot(axis)*expected.dot(axis)
            angle = ik.pole_angle + atan2(sine, cosine)
            ik.pole_angle = (angle + pi) % tau - pi
            bpy.context.view_layer.update()
        assert (upper.tail - knee).length < .0001, upper.name

        orientation = toe.constraints.new("COPY_ROTATION")
        orientation.name = "Orientação da ponta"
        orientation.target = rig
        orientation.subtarget = foot
        orientation.target_space = orientation.owner_space = "WORLD"


def skin(mesh, rig, names, points=None):
    groups = [mesh.vertex_groups.new(name=name) for name in names]
    if points is None:
        groups[0].add(list(range(len(mesh.data.vertices))), 1, "REPLACE")
    else:
        segments = [b-a for a,b in zip(points, points[1:])]
        lengths = [segment.length for segment in segments]
        ends = (0, lengths[0], sum(lengths[:2]), sum(lengths))
        blend = .008
        for vertex in mesh.data.vertices:
            ratios = [min(1, max(0, (vertex.co-origin).dot(segment) / segment.length_squared))
                      for origin, segment in zip(points, segments)]
            index = min(range(3), key=lambda ix: (vertex.co - points[ix] - ratios[ix]*segments[ix]).length_squared)
            along = ends[index] + ratios[index]*lengths[index]
            near_joint = min((1, 2), key=lambda j: abs(along - ends[j]))
            distance = along - ends[near_joint]
            if abs(distance) < blend:
                mix = .5 + .5*distance/blend
                groups[near_joint-1].add([vertex.index], 1-mix, "REPLACE")
                groups[near_joint].add([vertex.index], mix, "REPLACE")
            else:
                groups[index].add([vertex.index], 1, "REPLACE")
    mesh.parent = rig
    modifier = mesh.modifiers.new("Esqueleto", "ARMATURE")
    modifier.object = rig


def assign_meshes(rig, meshes, legs):
    for name, mesh in meshes.items():
        if name.startswith("Pata_"):
            points, names, _, _ = legs[name.split("_")[-1]]
            skin(mesh, rig, names, points)
        elif name.startswith(("Braco_", "Pinca_")):
            skin(mesh, rig, (name,))
        else:
            skin(mesh, rig, ("Corpo",))

    # Uma malha e um SkinnedMeshRenderer. Os membros seguem separados no esqueleto.
    bpy.ops.object.select_all(action="DESELECT")
    for mesh in meshes.values():
        mesh.select_set(True)
    body = meshes["Carapaca"]
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    body.name = body.data.name = "Caranguejo"
    assert all(abs(sum(group.weight for group in v.groups)-1) < 1e-5 for v in body.data.vertices)
    return body


def foot_path(phase):
    if phase < STANCE:
        return STRIDE * (.5-phase/STANCE), 0
    swing = (phase-STANCE)/(1-STANCE)
    # Na transição, mantém a velocidade horizontal da fase de contato.
    tangent = -(1-STANCE)/STANCE
    smooth = swing*swing*(3-2*swing)
    hermite = swing*(1-swing)*(1-2*swing)
    return STRIDE * (smooth-.5 + tangent*hermite), sin(pi*swing)**1.65


def build_walk(scene, rig, legs, foot_clearances):
    scene.render.fps = FPS
    scene.frame_start, scene.frame_end = 1, FRAMES+1
    body = rig.pose.bones["Corpo"]
    body.rotation_mode = "XYZ"
    for side in "DE":
        rig.pose.bones[f"Braco_{side}"].rotation_mode = "XYZ"
        rig.pose.bones[f"Pinca_{side}"].rotation_mode = "XYZ"
    for frame in range(1, FRAMES+2):
        phase = ((frame-1) % FRAMES) / FRAMES
        angle = tau*phase
        body.location = (.0024*sin(angle), 0, -.002 + .0018*cos(2*angle))
        body.rotation_euler = (.011*cos(angle), .022*sin(angle), .018*sin(angle-.4))
        body.keyframe_insert("location", frame=frame, group=body.name)
        body.keyframe_insert("rotation_euler", frame=frame, group=body.name)
        for side, sign in (("D", 1), ("E", -1)):
            arm = rig.pose.bones[f"Braco_{side}"]
            claw = rig.pose.bones[f"Pinca_{side}"]
            arm.rotation_euler = (.05*sin(angle+.5*sign), 0, .035*sign*cos(angle))
            claw.rotation_euler = (-.021*sin(angle+.5*sign), .022*cos(angle), 0)
            for bone in (arm, claw):
                bone.keyframe_insert("rotation_euler", frame=frame, group=bone.name)

        for name, (_, _, foot, _) in legs.items():
            side, count = name[0], int(name[1])
            offset = .5*((count + (side == "E")) % 2) + .034*(count-1)
            x, lift = foot_path((phase+offset) % 1)
            target = rig.pose.bones[foot]
            stance_inset = .020 if side == "D" else -.020
            delta = Vector((x-stance_inset, -.005*lift, foot_clearances[name] + (.024+.002*count)*lift))
            target.location = target.bone.matrix_local.to_3x3().inverted() @ delta
            target.keyframe_insert("location", frame=frame, group=target.name)

    action = rig.animation_data.action
    action.name = "Walk"
    action.use_cyclic = True
    slot = rig.animation_data.action_slot
    for curve in action.layers[0].strips[0].channelbag(slot).fcurves:
        for point in curve.keyframe_points:
            point.interpolation = "LINEAR"
    action.asset_mark()
    action.asset_data.description = "Caminhada lateral para +X no lugar; duração de 0,8 s a 30 quadros/s."
    return action


def check_walk(scene, rig, legs, mesh):
    max_error = 0
    lowest = 1
    poses = []
    for frame in range(scene.frame_start, scene.frame_end+1):
        scene.frame_set(frame)
        matrices = tuple(bone.matrix.copy() for bone in rig.pose.bones)
        if frame in (scene.frame_start, scene.frame_end):
            poses.append(matrices)
        graph = bpy.context.evaluated_depsgraph_get()
        lowest = min(lowest, min(v.co.z for v in mesh.evaluated_get(graph).data.vertices))
        for _, names, foot, _ in legs.values():
            ankle = rig.pose.bones[names[1]].tail
            target = rig.pose.bones[foot].head
            max_error = max(max_error, (ankle-target).length)
    assert max_error < .0015, f"Erro máximo de apoio: {max_error:.5f} m"
    assert lowest > -.002, f"Pata atravessa o piso: {lowest:.5f} m"
    assert all(abs(x-y) < 1e-5 for a,b in zip(*poses) for ar,br in zip(a,b) for x,y in zip(ar,br))
    scene.frame_set(1)
    print(f"Walk: {FRAMES/FPS:.2f}s, erro de apoio {max_error*1000:.2f}mm, chão {lowest*1000:.2f}mm")


def main():
    scene = bpy.context.scene
    if scene.objects:
        raise RuntimeError("Abra uma cena vazia para importar o caranguejo.")
    scene.name = "Walk"
    scene.unit_settings.system = "METRIC"
    bpy.ops.import_scene.gltf(filepath=str(SOURCE / "Caranguejo.glb"))
    bpy.context.view_layer.update()
    copper = bpy.data.materials["Cobre"]
    tint_input = next(socket for socket in copper.node_tree.nodes["Mix"].inputs if socket.name == "B" and socket.type == "RGBA")
    tint = tint_input.default_value[:]
    copper.diffuse_color = tint
    copper.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = tint
    meshes = {obj.name.removeprefix("Caranguejo_"): obj for obj in scene.objects if obj.type == "MESH"}
    assert len(meshes) == 19
    for obj in meshes.values():
        transform = obj.matrix_world.copy()
        obj.parent = None
        obj.data = obj.data.copy()
        obj.data.transform(transform)
        obj.matrix_world.identity()
    for obj in list(scene.objects):
        if obj.type == "EMPTY":
            bpy.data.objects.remove(obj, do_unlink=True)

    rig, legs = create_rig(scene)
    clearances = {name: .0008-min(v.co.z for v in meshes[f"Pata_{name}"].data.vertices) for name in legs}
    add_leg_constraints(rig, legs)
    mesh = assign_meshes(rig, meshes, legs)
    build_walk(scene, rig, legs, clearances)
    check_walk(scene, rig, legs, mesh)

    rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_distance = .79
                area.spaces.active.region_3d.view_location = (0,0,.058)
                area.spaces.active.region_3d.view_rotation = Vector((.43,-.82,.54)).to_track_quat("Z", "Y")
                area.spaces.active.shading.color_type = "MATERIAL"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "Caranguejo_Caminhada.blend"))

    UNITY.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(UNITY / "Caranguejo.fbx"), use_selection=True,
        object_types={"MESH", "ARMATURE"}, add_leaf_bones=False, use_armature_deform_only=True,
        axis_forward="-Z", axis_up="Y", bake_anim=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_step=1, bake_anim_simplify_factor=0,
    )


if __name__ == "__main__":
    main()
