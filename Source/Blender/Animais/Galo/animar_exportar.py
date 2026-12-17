"""Anima e exporta o galo. Roda sobre Galo.blend e pode ser repetido:
Blender --factory-startup -b Source/Blender/Animais/Galo/Galo.blend -P Source/Blender/Animais/Galo/animar_exportar.py
"""
from math import radians, sin, pi
from pathlib import Path
import bpy
from mathutils import Matrix, Quaternion, Vector

SCALE = 0.55  # 1 m na fonte do Tripo -> 0,55 m ao lado do protagonista de 1,80 m
FPS = 30
src = Path(bpy.data.filepath)
root = src.parents[4]
dest = root / "Freyja/Assets/_Project/Art/Characters/Animals/Galo"
dest.mkdir(parents=True, exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
scene = bpy.context.scene
scene.render.fps = FPS
rig, mesh = bpy.data.objects['Galo_Rig'], bpy.data.objects['Galo']


def prepare():
    """Frente em -Y, tamanho real, e vértices das pernas soltos do osso do corpo."""
    if rig.get('preparado'):
        return
    names = {g.index: g.name for g in mesh.vertex_groups}
    body = mesh.vertex_groups['Body']
    legs = [g for g in mesh.vertex_groups if g.name.split('.')[0] in ('Thigh', 'Shin', 'Shank', 'Foot')]
    ids = {g.index for g in legs}
    low = [v for v in mesh.data.vertices if (mesh.matrix_world @ v.co).z < .2
           and any(names[g.group] == 'Body' and g.weight > 0 for g in v.groups)]
    good = [(v.co.copy(), {g.group: g.weight for g in v.groups if g.group in ids})
            for v in mesh.data.vertices if v not in low
            and sum(g.weight for g in v.groups if g.group in ids) > .99]
    for v in low:
        own = {g.group: g.weight for g in v.groups if g.group in ids and g.weight > .01}
        w = own or min(good, key=lambda q: (q[0] - v.co).length)[1]
        total = sum(w.values())
        for g in list(v.groups):
            mesh.vertex_groups[g.group].remove([v.index])
        for i, value in w.items():
            mesh.vertex_groups[i].add([v.index], value / total, 'REPLACE')
    print('## pesos corrigidos', len(low))
    turn = Matrix.Rotation(radians(-90), 4, 'Z') @ Matrix.Scale(SCALE, 4)
    for data, obj in ((rig.data, rig), (mesh.data, mesh)):
        data.transform(turn @ obj.matrix_world)
    mesh.matrix_parent_inverse.identity()
    for obj in (rig, mesh):
        obj.matrix_basis.identity()
    rig['preparado'] = True


def turn(bone, pitch=0, yaw=0, roll=0):
    """Graus nos eixos do personagem. pitch > 0 leva a frente para cima."""
    q = (Quaternion((0, 0, 1), radians(yaw)) @ Quaternion((1, 0, 0), radians(-pitch))
         @ Quaternion((0, 1, 0), radians(roll)))
    b = rig.data.bones[bone].matrix_local.to_quaternion()
    return b.inverted() @ q @ b


def action(name, length, pose):
    old = bpy.data.actions.get(name)
    if old:
        bpy.data.actions.remove(old)
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create().action = act
    for frame in range(length + 1):
        rot, puff = pose(frame)
        for pb in rig.pose.bones:
            pb.rotation_mode = 'QUATERNION'
            pb.rotation_quaternion = turn(pb.name, **rot.get(pb.name, {}))
            s = puff if pb.name == 'Body' else 1 / puff if pb.name.startswith('Thigh') else 1
            pb.scale = (s, s, s)
            pb.keyframe_insert('rotation_quaternion', frame=frame)
            if pb.name == 'Body' or pb.name.startswith('Thigh'):
                pb.keyframe_insert('scale', frame=frame)
    act.use_frame_range = True
    act.frame_start, act.frame_end = 0, length


def curve(frame, *keys):
    """Interpola chaves (quadro, valor) com entrada e saída suaves."""
    for (a, x), (b, y) in zip(keys, keys[1:]):
        if frame <= b:
            t = max(0, (frame - a) / (b - a))
            return x + (y - x) * t * t * (3 - 2 * t)
    return keys[-1][1]


def crow(f):
    k = curve(f, (0, 0), (10, -.35), (24, 1), (58, 1), (72, -.1), (84, 0))
    lag = curve(f, (0, 0), (14, -.35), (29, 1), (60, 1), (76, -.1), (84, 0))
    hold = curve(f, (20, 0), (27, 1), (55, 1), (62, 0))
    shake = sin(2 * pi * f / 4 + pi / 4) * hold
    wing = 10 * max(k, 0) + 4 * shake
    return {
        'Neck': dict(pitch=20 * k + .6 * shake),
        'Head': dict(pitch=28 * k + 1.5 * shake),
        'Tail': dict(pitch=7 * lag),
        'Plumes': dict(pitch=5 * lag + .8 * shake),
        'Wing.L': dict(roll=-wing),
        'Wing.R': dict(roll=wing),
    }, 1 + .035 * curve(f, (0, 0), (12, 1), (24, .8), (58, .2), (72, 0), (84, 0))


def idle(f):
    look = curve(f, (0, 0), (18, 0), (26, 1), (46, 1), (54, -.8), (74, -.8), (84, 0), (90, 0))
    breath = (1 - cos2(f / 45)) / 2
    return {
        'Neck': dict(yaw=10 * look, pitch=1.5 * breath),
        'Head': dict(yaw=24 * look, roll=5 * look),
        'Tail': dict(pitch=-1.5 * breath),
    }, 1 + .015 * breath


def cos2(x):
    return sin(2 * pi * x + pi / 2)


prepare()
action('Galo_Canto', 84, crow)
action('Galo_Idle', 90, idle)
mesh.active_material.name = 'Galo'
scene.frame_start, scene.frame_end = 0, 84
rig.animation_data.action = bpy.data.actions['Galo_Canto']
image = next(n for n in mesh.active_material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0].from_node.image
bpy.ops.wm.save_as_mainfile(filepath=str(src), compress=True)
image.save(filepath=str(dest / 'BaseColor.jpg'), save_copy=True)
for a in ('Galo_Canto', 'Galo_Idle'):
    rig.animation_data.action = bpy.data.actions[a]
    pts = {}
    for f in range(0, 91, 6):
        scene.frame_set(f)
        e = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        p = [e.matrix_world @ v.co for v in e.data.vertices]
        pts[f] = round(min(q.z for q in p), 4), round(max(q.z for q in p), 3)
    print('##', a, 'z min/max', pts)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(dest / 'Galo.fbx'), use_selection=True, axis_forward='-Z', axis_up='Y',
                         add_leaf_bones=False, apply_scale_options='FBX_SCALE_UNITS', bake_anim=True,
                         bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_simplify_factor=0, use_custom_props=False, path_mode='STRIP')
print('## ok', [round(x, 3) for x in mesh.dimensions], [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])
