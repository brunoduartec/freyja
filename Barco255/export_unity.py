"""Run from repository root with blender -b -P Barco255/export_unity.py."""
import bpy
from pathlib import Path
from mathutils import Matrix
root=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(root/'Barco.blend'))
scene=bpy.context.scene
bpy.ops.object.select_all(action='DESELECT')
for o in scene.objects:
    if o.type!='MESH' or o.name=='Studio':
        continue
    o.hide_set(False)
    o.hide_render=False
    o.select_set(True)
    o.matrix_world=Matrix.Translation((0,1.23,0)) @ Matrix.Rotation(-1.5707963267948966,4,'Z') @ o.matrix_world
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
# Unity imports this baked FBX with Blender Y mapped to -Z. Reflect the geometry, keeping positive object scales.
for part in bpy.context.selected_objects:
    part.location.y *= -1
    part.data.transform(Matrix.Diagonal((1, -1, 1, 1)))
    part.data.flip_normals()
target=root.parent/'Freyja/Assets/_Project/Resources/Boat255/Cabin.fbx'
bpy.ops.export_scene.fbx(filepath=str(target),use_selection=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='STRIP',bake_space_transform=True)
