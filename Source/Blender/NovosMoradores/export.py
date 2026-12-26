"""Blender --factory-startup -b -P Source/Blender/NovosMoradores/export.py"""
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from saias import free_skirt

source = Path(__file__).resolve().parent
root = source.parents[2]
art = root / "Freyja/Assets/_Project/Art/Characters/Residents/NovosMoradores"
residents = """raul-marcal andre-gomes vitor-gomes roda-marcal caio-marcal
nina-marcal bia-pires lidia-pires clara-faria joana-nogueira rita-nogueira
ines-costa marina-costa cecilia-moura dalva-seixas osvaldo-seixas""".split()


def load(folder):
    path, = (root / 'TripoAi' / folder).glob('*.glb')
    bpy.ops.import_scene.gltf(filepath=str(path))
    return next(obj for obj in bpy.context.selected_objects if obj.type == 'MESH')


def activate(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def bind(mesh):
    # Raul's A-pose, leg spacing and shoulder span closely match both fishermen.
    donor = load('raul-marcal')
    rig = donor.parent
    activate(mesh)
    for group in donor.vertex_groups:
        mesh.vertex_groups.new(name=group.name)
    transfer = mesh.modifiers.new('Weights', 'DATA_TRANSFER')
    transfer.object = donor
    transfer.use_vert_data = True
    transfer.data_types_verts = {'VGROUP_WEIGHTS'}
    transfer.vert_mapping = 'POLYINTERP_NEAREST'
    transfer.layers_vgroup_select_src = 'ALL'
    transfer.layers_vgroup_select_dst = 'NAME'
    bpy.ops.object.modifier_apply(modifier=transfer.name)
    mesh.parent = rig
    mesh.modifiers.new('Skin', 'ARMATURE').object = rig
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(lock_active=False)
    bpy.data.objects.remove(donor, do_unlink=True)


def export(folder):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    name = folder.replace('roda-', 'rosa-').title().replace('-', '')
    mesh = load(folder)
    if folder.endswith('-gomes'):
        bind(mesh)
    rig = mesh.parent
    assert rig.type == 'ARMATURE' and 'mixamorig:Hips' in rig.data.bones
    mesh.name = name + 'Mesh'
    rig.name = name + 'Rig'
    mat = mesh.active_material
    mat.name = name
    shader = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    image = shader.inputs['Base Color'].links[0].from_node.image
    dest = art / name
    dest.mkdir(parents=True, exist_ok=True)
    image.file_format = 'PNG'
    image.save(filepath=str(dest / 'BaseColor.png'), save_copy=True)
    for obj in list(bpy.context.scene.objects):
        if obj not in (rig, mesh):
            bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.orphans_purge(do_recursive=True)
    activate(rig)
    mesh.select_set(True)
    bpy.context.view_layer.update()
    missing = sum(not any(g.weight > 0 for g in v.groups) for v in mesh.data.vertices)
    print('EXPORT', name, len(rig.data.bones), round(mesh.dimensions.z, 4),
          round(min((mesh.matrix_world @ v.co).z for v in mesh.data.vertices), 5),
          'unweighted', missing, 'texture', image.size[:], flush=True)
    assert not missing
    print('SAIA', name, free_skirt(mesh, rig), 'vértices soltos das mãos', flush=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(source / (name + '.blend')), compress=True)
    bpy.ops.export_scene.fbx(filepath=str(dest / (name + '.fbx')), use_selection=True,
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False,
                             apply_scale_options='FBX_SCALE_UNITS', bake_anim=False,
                             use_custom_props=False, path_mode='STRIP')


for resident in residents:
    export(resident)
