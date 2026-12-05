"""Run with Blender --background --python recortar_exteriores.py -- [A1 B2 ...]."""

import json
import re
import sys
import uuid
from math import pi, radians
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

SOURCE = Path(__file__).resolve().parent
ART = SOURCE.parents[2] / "Freyja/Assets/_Project/Art/Environment"
TRIPO = ART / "Islands/Island023Tripo"
EXPORT = ART / "CasasTripo147/Exteriores"
IMPORTER = ART / "CasaTripoB1146/Paredes.fbx.meta"

# Rectangles measured in orthographic projections of the active FBX.
# For the front, x = (pixel_x - 240)*0.003, z = (430-pixel_y)*0.003.
# S/N/W/E camera positions are -Y/+Y/-X/+X respectively.
LOTS = {
    "A1": {
        "piece": 2, "scale": 5.8012247, "offset": (-.00019260, -.00004464, -.00016536),
        "door": ("S", (144, 302, 211, 417), -.19, -.292),
        "roof": ("Y", .040, .675, .55),
        "room": (-.350, .380, -.276, .350, .039, .436),
        "windows": {
            "JanelaFrente": ("S", (229, 281, 372, 384), -.20),
            "JanelaFundos1": ("N", (134, 283, 252, 382), .29),
            "JanelaFundos2": ("N", (258, 283, 336, 382), .29),
            "JanelaOeste": ("W", (151, 286, 218, 377), -.31),
            "JanelaLeste1": ("E", (170, 285, 237, 376), .35),
            "JanelaLeste2": ("E", (263, 285, 331, 376), .35),
        },
    },
    "B2": {
        "piece": 3, "scale": 5.8987665, "offset": (.0001624, -.0002874, -.0002374),
        "door": ("S", (153, 286, 225, 414), -.185, -.255),
        "roof": ("Y", .041, .737, .55),
        "room": (-.405, .407, -.250, .298, .045, .454),
        "windows": {
            "JanelaFrente": ("S", (245, 276, 367, 370), -.19),
            "JanelaFundos1": ("N", (111, 275, 231, 371), .24),
            "JanelaFundos2": ("N", (248, 270, 365, 371), .24),
            "JanelaOeste": ("W", (192, 261, 272, 359), -.37),
            "JanelaLeste": ("E", (209, 261, 288, 359), .37),
        },
    },
    "B4": {
        "piece": 1, "scale": 7.500547, "offset": (.0001397, -.0003673, -.0003227),
        "door": ("S", (172, 332, 226, 421), -.13, -.188),
        "roof": ("Y", .020, .747, .48),
        "room": (-.365, .385, -.177, .333, .026, .380),
        "windows": {
            "JanelaFrente1": ("S", (271, 348, 359, 404), -.13),
            "JanelaFrente2": ("S", (270, 236, 346, 288), -.13),
            "JanelaOeste": ("W", (158, 232, 278, 300), -.31),
        },
    },
    "A3": {
        "piece": 5, "scale": 6.618896, "offset": (.0001985, -.0000827, -.0002945),
        "door": ("S", (137, 309, 210, 418), -.18, -.245),
        "roof": ("Y", .045, .904, .52),
        "room": (-.353, .383, -.226, .253, .035, .420),
        "windows": {
            "JanelaFrente1": ("S", (232, 301, 354, 392), -.19),
            "JanelaFrente2": ("S", (181, 183, 309, 285), -.19),
            "JanelaOeste1": ("W", (179, 296, 248, 385), -.31),
            "JanelaOeste2": ("W", (202, 181, 268, 264), -.31),
        },
    },
    "L3": {
        "piece": 6, "scale": 7.603161, "offset": (0, .04/7.603161, 0), "stairs": True,
        "door": ("S", (300, 209, 363, 307), -.13, -.188),
        "door_near": -.26,
        "yaw": -102,
        "roof": ("Y", .030, .831, .44),
        "room": (-.158, .430, -.168, .386, .368, .728),
        "windows": {"JanelaOeste": ("W", (204, 201, 268, 265), -.14)},
    },
    "B3": {
        "piece": 7, "scale": 6.401825, "offset": (0, .04/6.401825, 0), "stairs": True,
        "door": ("S", (172, 251, 240, 354), -.12, -.179),
        "yaw": -102,
        "roof": ("Y", .078, .766, .55),
        "room": (-.281, .393, -.158, .335, .230, .622),
        "windows": {
            "JanelaFrente": ("S", (262, 246, 369, 330), -.13),
            "JanelaOeste": ("W", (156, 224, 269, 300), -.27),
        },
    },
    "A2": {
        "piece": 9, "scale": 6.803491, "offset": (.0000012, -.0001315, .0002971),
        "door": ("S", (147, 315, 214, 417), -.20, -.284),
        "arch": [(148, 338, 1.6), (160, 322, .54), (202, 322, -.54), (213, 338, -1.6)],
        "roof": ("Y", .075, .900, .39),
        "room": (-.346, .425, -.262, .407, .038, .434),
        "windows": {
            "JanelaFrente1": ("S", (268, 309, 343, 390), -.21),
            "JanelaFrente2": ("S", (216, 183, 334, 268), -.21),
            "JanelaOeste1": ("W", (144, 311, 278, 389), -.34),
            "JanelaOeste2": ("W", (143, 183, 281, 266), -.34),
        },
    },
    "L1": {
        "piece": 10, "scale": 6.599382, "offset": (.0000584, -.0000769, -.0000483),
        "door": ("S", (137, 305, 204, 417), -.18, -.242),
        "roof": ("Y", .059, .641, .51),
        "room": (-.408, .423, -.218, .333, .038, .438),
        "windows": {
            "JanelaFrente": ("S", (310, 305, 365, 379), -.20),
            "JanelaOeste": ("W", (154, 281, 285, 377), -.36),
        },
    },
    "A4": {
        "piece": 14, "scale": 7.439411, "offset": (.0000166, .4998423, -.0005283),
        "rotate": True,
        "door": ("S", (165, 301, 221, 417), -.15, -.197),
        "roof": ("Y", .017, .814, .45),
        "room": (-.317, .338, -.176, .230, .038, .415),
        "windows": {
            "JanelaFrente1": ("S", (245, 304, 353, 376), -.20),
            "JanelaFrente2": ("S", (245, 213, 320, 284), -.20),
            "JanelaOeste": ("W", (195, 288, 258, 373), -.29),
        },
    },
    "L2": {
        "piece": 15, "scale": 5.497742, "offset": (-.0002588, .4081580, -.0003302),
        "rotate": True,
        "door": ("S", (281, 294, 342, 415), -.195, -.251),
        "roof": ("Y", .033, .622, .49),
        "room": (-.407, .425, -.227, .314, .044, .449),
        "windows": {
            "JanelaFrente": ("S", (116, 288, 241, 368), -.21),
            "JanelaOeste": ("W", (165, 286, 280, 374), -.33),
        },
    },
    "L4": {
        "piece": 16, "scale": 4.699033, "offset": (.0001590, .4584638, .0002904),
        "rotate": True,
        "door": ("S", (159, 273, 233, 412), -.18, -.253),
        "roof": ("Y", .040, .705, .49),
        "room": (-.388, .419, -.230, .279, .052, .510),
        "windows": {"JanelaFrente": ("S", (279, 280, 380, 373), -.24)},
    },
}


def split(polygon, plane):
    """Clip one polygon into positive and negative pieces, interpolating its corner data."""
    axis, limit = plane
    positive, negative = [], []
    previous = polygon[-1]
    previous_distance = previous[0].dot(axis) - limit
    for corner in polygon:
        distance = corner[0].dot(axis) - limit
        if (distance >= 0) != (previous_distance >= 0):
            factor = previous_distance / (previous_distance - distance)
            intersection = tuple(a.lerp(b, factor) for a, b in zip(previous, corner))
            positive.append(intersection)
            negative.append(intersection)
        (positive if distance >= 0 else negative).append(corner)
        previous, previous_distance = corner, distance
    return positive, negative


def partition(polygons, planes):
    kept, removed = [], []
    for polygon in polygons:
        for plane in planes:
            polygon, outside = split(polygon, plane)
            if len(outside) >= 3:
                kept.append(outside)
            if len(polygon) < 3:
                break
        else:
            removed.append(polygon)
    return kept, removed


def rectangle(side, box, depth):
    left, top, right, bottom = box
    horizontally, normal = {
        "S": ((1, 0, 0), (0, -1, 0)),
        "N": ((-1, 0, 0), (0, 1, 0)),
        "W": ((0, -1, 0), (-1, 0, 0)),
        "E": ((0, 1, 0), (1, 0, 0)),
    }[side]
    horizontal = Vector(horizontally)
    normal = Vector(normal)
    up = Vector((0, 0, 1))
    depth_sign = next(component for component in normal if component)
    return [(horizontal, (left-240)*.003), (-horizontal, (240-right)*.003),
            (up, (430-bottom)*.003), (-up, (top-430)*.003),
            (normal, depth*depth_sign)]


def finish_leaf(polygons, hinge):
    """Keep the Tripo relief within a door-sized profile before closing its back."""
    min_depth = min(point.y for face in polygons for point, _, _ in face)
    max_depth = max(point.y for face in polygons for point, _, _ in face)
    depth_scale = min(1, .06 / (max_depth - min_depth))
    polygons = [[(Vector((point.x, hinge.y + (point.y - hinge.y)*depth_scale, point.z)), uv,
                  Vector((normal.x, normal.y/depth_scale, normal.z)))
                 for point, uv, normal in face] for face in polygons]
    inward = Vector((0, .06, 0))
    edges = {}
    reverse_faces = []
    for face in polygons:
        reverse_faces.append([(p + inward, uv, -n) for p, uv, n in reversed(face)])
        for first, second in zip(face, face[1:] + face[:1]):
            key = tuple(sorted(tuple(round(v, 6) for v in corner[0]) for corner in (first, second)))
            if key in edges:
                del edges[key]
            else:
                edges[key] = (first, second)
    perimeter = []
    for (a, uv_a, _), (b, uv_b, _) in edges.values():
        normal = inward.cross(b - a).normalized()
        perimeter.append([(b, uv_b, normal), (a, uv_a, normal),
                          (a + inward, uv_a, normal), (b + inward, uv_b, normal)])
    return polygons + reverse_faces + perimeter


def build_mesh(name, polygons, material, pivot):
    vertices, polygons_by_index, corners = [], [], []
    vertex_index = {}
    for polygon in polygons:
        # Clipping may produce a zero-length edge when a vertex is on the plane.
        face_indices, face_corners = [], []
        for point, uv, normal in polygon:
            key = tuple(round(c, 6) for c in point)
            if key not in vertex_index:
                vertex_index[key] = len(vertices)
                vertices.append(point - pivot)
            index = vertex_index[key]
            if index not in face_indices:
                face_indices.append(index)
                face_corners.append((uv, normal))
        if len(face_indices) >= 3:
            polygons_by_index.append(face_indices)
            corners.extend(face_corners)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], polygons_by_index)
    mesh.update()
    mesh.materials.append(material)
    uv_layer = mesh.uv_layers.new(name="UVMap")
    for loop, (uv, _) in zip(uv_layer.data, corners, strict=True):
        loop.uv = uv
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    mesh.normals_split_custom_set([normal.normalized() for _, normal in corners])
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def write_meta(path, material_key):
    meta = path.with_suffix(".fbx.meta")
    if meta.exists():
        return
    material_guid = re.search(r"^guid: (\w+)", (TRIPO / (material_key + ".mat.meta")).read_text(), re.M)[1]
    template = IMPORTER.read_text()
    contents = re.sub(r"^guid: \w+", f"guid: {uuid.uuid4().hex}", template, flags=re.M)
    contents = re.sub(r"^      name: Piece08$", f"      name: {material_key}", contents, flags=re.M)
    contents = re.sub(r"fileID: 2100000, guid: \w+", f"fileID: 2100000, guid: {material_guid}", contents)
    meta.write_text(contents)


def make_material(key):
    material = bpy.data.materials.new(key)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    texture = nodes.new("ShaderNodeTexImage")
    texture.image = bpy.data.images.load(str(TRIPO / (key + ".png")))
    texture.image.pack()
    texture.interpolation = "Closest"
    nodes.active = texture
    shader = nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value = .95
    material.node_tree.links.new(texture.outputs["Color"], shader.inputs["Base Color"])
    return material


def unity_vector(point):
    return [round(point[index], 5) for index in (0, 2, 1)]


def verify_door(objects, hinge, width, height, name, yaw, arch):
    shell = next(o for o in objects if o.name.endswith("_Paredes"))
    door = next(o for o in objects if o.name.endswith("_Porta"))
    def tree(obj, translation, rotation=None):
        return BVHTree.FromPolygons([(rotation @ v.co if rotation else v.co) + translation
                                     for v in obj.data.vertices],
                                    [tuple(f.vertices) for f in obj.data.polygons])
    walls = tree(shell, Vector())
    leaf = tree(door, hinge)
    open_leaf = tree(door, hinge, Matrix.Rotation(-radians(yaw), 3, 'Z'))
    sample_count = 0
    for along in (.20, .50, .80):
        for up in (.10, .55, .86 if arch else .93):
            point = (hinge.x + along * width, hinge.y - .90, hinge.z + up * height)
            direction = (0, 1, 0)
            assert walls.ray_cast(point, direction, 1.35)[0] is None, (name, point, "blocked")
            assert open_leaf.ray_cast(point, direction, 1.35)[0] is None, (name, point, "open leaf blocks")
            assert leaf.ray_cast(point, direction, 1.35)[0] is not None, (name, point, "leaf gap")
            sample_count += 1
    return sample_count


def build_lot(name, config):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    key = f"Piece{config['piece']:02}"
    stairs = config.get("stairs")
    facade_name = f"Fachada_{name}"
    origin = ART / f"Architecture/Escadas059/{name}.fbx" if stairs else TRIPO / (key + ".fbx")
    bpy.ops.import_scene.fbx(filepath=str(origin))
    source = next(o for o in bpy.context.scene.objects
                  if o.type == "MESH" and (not stairs or o.name == facade_name))
    scale = config["scale"]
    x, y, z = config["offset"]
    offset = Vector((x, z, y))
    def metric(point):
        return (point + offset) * scale
    mesh = source.data
    uv = mesh.uv_layers.active.data
    normals = mesh.corner_normals
    rotation = source.matrix_world.to_3x3()
    points = [source.matrix_world @ v.co for v in mesh.vertices]
    if config.get("rotate"):
        adjustment = Matrix.Rotation(-pi / 2, 3, 'Z')
        points = [adjustment @ point + Vector((0, 0, y)) for point in points]
        rotation = adjustment @ rotation
        offset.z = 0
    if stairs:
        # Spec 059 split the stairs, posts and façade in the active model. Its
        # façade is already metric, Y faces the street and the plinth is at 4 cm.
        adjustment = Matrix.Diagonal((-1, -1, 1))
        points = [adjustment @ (point - Vector((0, 0, .04))) / scale for point in points]
        rotation = adjustment @ rotation
    polygons = [[(points[mesh.loops[i].vertex_index], uv[i].uv.copy(), rotation @ normals[i].vector)
                 for i in face.loop_indices] for face in mesh.polygons]
    side, box, depth, hinge_plane = config["door"]
    door_planes = rectangle(side, box, depth)
    if "door_near" in config:
        door_planes.append((Vector((0, 1, 0)), config["door_near"]))
    if "arch" in config:
        for pixel_x, pixel_y, slope in config["arch"]:
            anchor_x = (pixel_x - 240) * .003
            anchor_z = (430 - pixel_y) * .003
            door_planes.append((Vector((slope, 0, -1)), slope * anchor_x - anchor_z))
    polygons, door = partition(polygons, door_planes)
    axis, ridge, peak, slope = config["roof"]
    horizontal = Vector((0, 1, 0) if axis == "Y" else (1, 0, 0))
    up = Vector((0, 0, 1))
    left, right = partition(polygons, [(horizontal, ridge)])
    left, roof_left = partition(left, [(up - slope*horizontal, peak - slope*ridge)])
    right, roof_right = partition(right, [(up + slope*horizontal, peak + slope*ridge)])
    polygons = left + right
    modules = {"Porta": door, "Telhado": roof_left + roof_right}
    for module, (window_side, window_box, window_depth) in config["windows"].items():
        polygons, window = partition(polygons, rectangle(window_side, window_box, window_depth))
        modules[module] = window
    modules["Paredes"] = polygons
    for original in list(bpy.context.scene.objects):
        bpy.data.objects.remove(original, do_unlink=True)
    material = make_material(key)
    hinge = metric(Vector(((box[0]-240)*.003, hinge_plane, (430-box[3])*.003)))
    width, height = (box[2]-box[0])*.003*scale, (box[3]-box[1])*.003*scale
    objects = []
    for module, polygons in modules.items():
        assert polygons, (name, module, "empty")
        is_door = module == "Porta"
        pivot = hinge if is_door else Vector()
        scaled = [[(metric(point), uv, normal) for point, uv, normal in face] for face in polygons]
        if is_door:
            scaled = finish_leaf(scaled, hinge)
        obj = build_mesh(f"{name}_{module}", scaled, material, pivot)
        path = EXPORT / f"{obj.name}.fbx"
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH"},
                                 axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                                 bake_anim=False, path_mode="STRIP")
        write_meta(path, key)
        obj.location = pivot
        objects.append(obj)
    yaw = config.get("yaw", 102)
    verified_rays = verify_door(objects, hinge, width, height, name, yaw, "arch" in config)
    scene = bpy.context.scene
    scene.name = f"Casa Tripo {name}"
    scene.unit_settings.system = "METRIC"
    scene.display.shading.color_type = "TEXTURE"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / f"{name}.blend"), compress=True)
    left, right, front, back, floor, ceiling = config["room"]
    minimum = unity_vector(metric(Vector((left, front, floor))))
    maximum = unity_vector(metric(Vector((right, back, ceiling))))
    return {
        "lot": name, "original": f"Fachada e escada {name}" if stairs else f"Tripo{config['piece']:02}",
        "replaceRenderer": facade_name if stairs else None, "piece": key,
        "houseYaw": 0, "visualYaw": 180, "floor": minimum[1], "ceiling": maximum[1],
        "interiorMin": minimum, "interiorMax": maximum, "hinge": unity_vector(hinge),
        "doorWidth": round(width, 5), "doorHeight": round(height, 5),
        "doorOpenYaw": yaw, "doorThickness": .12, "verifiedDoorRays": verified_rays,
        "meshes": [f"{obj.name}.fbx" for obj in objects],
    }


if __name__ == "__main__":
    EXPORT.mkdir(parents=True, exist_ok=True)
    names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    output = SOURCE / "medidas.json"
    previous = {item["lot"]: item for item in json.loads(output.read_text())} if output.exists() else {}
    for name in names or LOTS:
        previous[name] = build_lot(name, LOTS[name])
        output.write_text(json.dumps([previous[key] for key in sorted(previous)], indent=2) + "\n")
