"""Solta a saia dos dedos: o rig automático prendia o pano aos ossos das mãos, e abrir os braços puxava o vestido.
Abaixo do cotovelo, as mãos são ilhas separadas da roupa; o que sobra não pode ter peso de braço. O peso novo se
espalha a partir do pano vizinho que estava certo.

Blender --factory-startup -b -P Source/Blender/NovosMoradores/saias.py -- RosaMarcal JoanaNogueira ClaraFaria
"""
from pathlib import Path
import re
import sys

import bpy
import numpy as np

ARM = re.compile('(Arm|Hand)')
ROUNDS = 1500


def free_skirt(mesh, rig):
    """Devolve quantos vértices do pano tinham peso de braço."""
    data = mesh.data
    count = len(data.vertices)
    points = np.array([mesh.matrix_world @ v.co for v in data.vertices])
    names = [group.name for group in mesh.vertex_groups]
    weights = np.zeros((count, len(names)))
    for v in data.vertices:
        for g in v.groups:
            weights[v.index, g.group] = g.weight
    arm = np.array([bool(ARM.search(name)) for name in names])
    elbow = min((rig.matrix_world @ rig.data.bones[f'mixamorig:{side}ForeArm'].head_local).z for side in ('Left', 'Right'))

    # Costuras de UV duplicam vértices: a ligação vale pela posição.
    first, same = {}, np.empty(count, int)
    for i, p in enumerate(points):
        same[i] = first.setdefault(tuple(np.round(p, 5)), i)
    edges = np.array([(same[e.vertices[0]], same[e.vertices[1]]) for e in data.edges])
    edges = edges[edges[:, 0] != edges[:, 1]]
    below = points[:, 2] < elbow
    parent = np.arange(count)

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    for a, b in edges[below[edges[:, 0]] & below[edges[:, 1]]]:
        a, b = root(a), root(b)
        if a != b:
            parent[a] = b
    island = np.array([root(i) for i in same])
    pulled = weights[:, arm].sum(1)
    cloth = np.zeros(count, bool)
    for k in np.unique(island[below]):
        part = below & (island == k)
        if pulled[part].mean() < .5:
            cloth |= part
    loose = cloth & (pulled > .001)
    if not loose.any():
        return 0

    clean = np.where(arm, 0, weights)
    total = clean.sum(1, keepdims=True)
    clean = np.divide(clean, total, out=np.zeros_like(clean), where=total > 0)
    # Só o pano ensina o pano: braço e mão ficam fora da vizinhança.
    link = edges[cloth[edges[:, 0]] & cloth[edges[:, 1]]]
    link = np.unique(np.sort(link, axis=1), axis=0)
    unknown = np.zeros(count, bool)
    unknown[same[loose]] = True
    degree = np.zeros(count)
    np.add.at(degree, link[:, 0], 1)
    np.add.at(degree, link[:, 1], 1)
    free = np.flatnonzero(unknown & (degree > 0))
    used = np.flatnonzero(clean[cloth].sum(0) > 0)
    field = clean[:, used]
    for _ in range(ROUNDS):
        spread = np.zeros_like(field)
        np.add.at(spread, link[:, 0], field[link[:, 1]])
        np.add.at(spread, link[:, 1], field[link[:, 0]])
        field[free] = spread[free] / degree[free, None]
    for i in np.flatnonzero(loose):
        row = field[same[i]]
        best = np.argsort(-row)[:4]
        amount = row[best].sum()
        assert amount > 0, i
        for group in np.flatnonzero(weights[i] > 0):
            mesh.vertex_groups[int(group)].remove([int(i)])
        for k in best:
            if row[k] > 0:
                mesh.vertex_groups[int(used[k])].add([int(i)], float(row[k] / amount), 'REPLACE')
    return int(loose.sum())


def main(residents):
    source = Path(__file__).resolve().parent
    art = source.parents[2] / 'Freyja/Assets/_Project/Art/Characters/Residents/NovosMoradores'
    for name in residents:
        bpy.ops.wm.open_mainfile(filepath=str(source / f'{name}.blend'))
        bpy.context.preferences.filepaths.save_version = 0
        rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
        mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
        print('SAIA', name, free_skirt(mesh, rig), 'vértices soltos das mãos', flush=True)
        bpy.ops.object.select_all(action='DESELECT')
        rig.select_set(True)
        mesh.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.wm.save_as_mainfile(filepath=str(source / f'{name}.blend'), compress=True)
        # As mesmas opções de export.py.
        bpy.ops.export_scene.fbx(filepath=str(art / name / f'{name}.fbx'), use_selection=True,
                                 axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                                 apply_scale_options='FBX_SCALE_UNITS', bake_anim=False,
                                 use_custom_props=False, path_mode='STRIP')


if __name__ == '__main__':
    main(sys.argv[sys.argv.index('--') + 1:])
