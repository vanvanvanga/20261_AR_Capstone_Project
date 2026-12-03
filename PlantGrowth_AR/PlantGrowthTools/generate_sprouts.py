"""Build Phase 01 static growth models from the normalized Stage 01 GLB.

Run from the Unity project with Blender --background --python-exit-code 1
--python PlantGrowthTools/generate_sprouts.py. Modeling coordinates below
are millimeters in Blender's Z-up frame; exported geometry is in meters.
"""

import bpy
import json
import math
from pathlib import Path
import sys

from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[1]
MODELS = PROJECT / "Assets" / "Models" / "PlantGrowth"
SEED_MODEL = MODELS / "Stage_01" / "Stage_01_Seed.glb"
MM = 0.001
# These two points are image UV samples on the source hilum, measured by
# barycentric interpolation after the Stage 01 scale and yaw were baked.
HILUM = Vector((-1.598, -2.087, 6.364))
RADICLE_SITE = Vector((-1.490, -3.311, 6.145))
HILUM_NORMAL = Vector((-0.239, -0.246, 0.939)).normalized()

MATERIALS = {
    "Seed_Interior_Ivory": ("#F1E5BC", 0.51),
    "Seed_Coat_Inner": ("#B9A373", 0.59),
    "Seed_Coat_Rim": ("#C3AF78", 0.48),
    "Mung_Root_Ivory": ("#F4E6C7", 0.48),
    "Mung_Hypocotyl_Cream": ("#F3E9CB", 0.42),
    "Mung_Cotyledon_YellowGreen": ("#D6D778", 0.46),
    "Mung_Cotyledon_Underside": ("#DAD68B", 0.49),
}


def color_linear(hex_color):
    channels = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
                 for c in channels) + (1.0,)


def material(name):
    cached = bpy.data.materials.get(name)
    if cached is not None:
        return cached
    hex_color, roughness = MATERIALS[name]
    item = bpy.data.materials.new(name)
    item.diffuse_color = color_linear(hex_color)
    if item.node_tree is None:
        item.use_nodes = True
    shader = next(node for node in item.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = item.diffuse_color
    shader.inputs["Roughness"].default_value = roughness
    return item


def mesh_object(name, pivot, vertices, faces, materials, uvs=None, zones=None):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata([(position - pivot) * MM for position in vertices], [], faces)
    mesh.validate(verbose=False)
    mesh.update()
    for item in materials:
        mesh.materials.append(item)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
        if zones is not None:
            polygon.material_index = zones[polygon.index]
    if uvs is not None:
        uv_map = mesh.uv_layers.new(name="SeedUV")
        for polygon, corner_uvs in zip(mesh.polygons, uvs, strict=True):
            for index, uv in zip(polygon.loop_indices, corner_uvs, strict=True):
                uv_map.uv[index].vector = uv
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = pivot * MM
    return obj


def load_seed():
    bpy.ops.import_scene.gltf(filepath=str(SEED_MODEL), merge_vertices=True)
    seed = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    bpy.context.view_layer.update()
    mesh = seed.data
    mesh.calc_loop_triangles()
    points = [(seed.matrix_world @ v.co) / MM for v in mesh.vertices]
    if mesh.uv_layers.active is None or not mesh.materials:
        raise ValueError("Normalized Stage 01 seed must retain its coat UV and material.")
    uv_map = mesh.uv_layers.active.uv
    triangles = [
        tuple((points[mesh.loops[index].vertex_index], uv_map[index].vector.copy())
              for index in triangle.loops)
        for triangle in mesh.loop_triangles
    ]
    size = Vector(tuple(max(p[axis] for p in points) - min(p[axis] for p in points)
                        for axis in range(3)))
    # Reject a seed source with a different transform than the measured hilum frame.
    if any(abs(got - reference) > 0.08
           for got, reference in zip(size, (8.66255, 12.5, 6.9077), strict=True)):
        raise ValueError(f"Stage 01 bounds changed: {tuple(size)} mm. Update hilum data.")
    coat = mesh.materials[0]
    for obj in list(bpy.context.scene.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    return triangles, coat


def clip_polygon(polygon, field):
    if not polygon:
        return []
    result = []
    point_before, uv_before = polygon[-1]
    value_before = field(point_before)
    for point, uv in polygon:
        value = field(point)
        if (value_before >= 0.0) != (value >= 0.0):
            t = value_before / (value_before - value)
            result.append((point_before.lerp(point, t), uv_before.lerp(uv, t)))
        if value >= 0.0:
            result.append((point, uv))
        point_before, uv_before, value_before = point, uv, value
    return result


def skin_piece(name, source, coat, pivot, cuts, transform, thickness, reverse_winding=False):
    """Clip original seed triangles in 3D and interpolate UVs at new edges."""
    positions, faces, uvs = [], [], []
    indexed_positions = {}
    for triangle in source:
        polygon = triangle
        for boundary in cuts:
            polygon = clip_polygon(polygon, boundary)
        face, corner_uvs = [], []
        for point, uv in polygon:
            position = transform(point)
            key = tuple(round(value, 6) for value in position)
            if key not in indexed_positions:
                indexed_positions[key] = len(positions)
                positions.append(position)
            index = indexed_positions[key]
            if index not in face:
                face.append(index)
                corner_uvs.append(uv)
        if len(face) >= 3:
            if reverse_winding:
                face.reverse()
                corner_uvs.reverse()
            faces.append(face)
            uvs.append(corner_uvs)
    obj = mesh_object(name, pivot, positions, faces,
                      [coat, material("Seed_Coat_Inner"), material("Seed_Coat_Rim")], uvs)
    solid = obj.modifiers.new("Coat Thickness", "SOLIDIFY")
    solid.thickness = thickness * MM
    solid.offset = -1.0
    solid.material_offset = 1
    solid.material_offset_rim = 2
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=solid.name)
    return obj


def swollen(point):
    """Seed imbibition preserves original UVs and the bottom contact plane."""
    return Vector((point.x * 1.05, point.y * 1.035, point.z * 1.075))


def coat_midline(point):
    y = point.y - HILUM.y
    return HILUM.x + 0.18 * math.sin(y * 1.21) + 0.1 * math.sin(2.65 * y + point.z)


def crack_width(point):
    return 0.34 * math.exp(-((point.y - RADICLE_SITE.y) / 2.3) ** 2
                           - ((point.z - RADICLE_SITE.z) / 2.25) ** 2)


def opened_seed(source, coat):
    for side, name in ((-1, "Seed_Coat_Left"), (1, "Seed_Coat_Right")):
        def split(point):
            return side * (point.x - coat_midline(point))

        def deform(point):
            result = swollen(point)
            result.x += side * crack_width(point)
            return result

        pivot = swollen(Vector((HILUM.x, HILUM.y + 3.9, 1.2)))
        skin_piece(name, source, coat, pivot, [split], deform, 0.075)

    # A single internal body follows the exact source shape, with a modest inset.
    # Deduplicate by position to avoid carrying UV seams into the interior.
    positions, faces = [], []
    indexed_positions = {}
    center = Vector((0.0, 0.0, 3.15))
    for triangle in source:
        face = []
        for point, _ in triangle:
            key = tuple(round(value, 6) for value in point)
            if key not in indexed_positions:
                indexed_positions[key] = len(positions)
                positions.append(swollen(center + (point - center) * 0.965))
            face.append(indexed_positions[key])
        if len(set(face)) == 3:
            faces.append(face)
    kernel = mesh_object("Seed_Interior", swollen(center), positions, faces,
                         [material("Seed_Interior_Ivory")])
    reduce = kernel.modifiers.new("Hidden Kernel Retopology", "DECIMATE")
    reduce.ratio = 0.15
    bpy.context.view_layer.objects.active = kernel
    bpy.ops.object.modifier_apply(modifier=reduce.name)


def interpolated(knots, t):
    """Cubic Catmull-Rom interpolation of position and taper knots."""
    scaled = t * (len(knots) - 1)
    j = min(int(scaled), len(knots) - 2)
    u = scaled - j
    a, b, c, d = (knots[k] for k in (max(j - 1, 0), j, j + 1, min(j + 2, len(knots) - 1)))
    return b + 0.5 * u * ((c - a) + u * ((2 * a - 5 * b + 4 * c - d)
                                          + u * (3 * (b - c) + d - a)))


def tube_vertices(points, radii, rings, sides):
    """Sweep an asymmetric tapered section using a parallel-transport frame."""
    centers = [interpolated(points, i / (rings - 1)) for i in range(rings)]
    vertices = []
    side_axis = None
    for ring, mid in enumerate(centers):
        u = ring / (rings - 1)
        tangent = (centers[min(ring + 1, rings - 1)] - centers[max(ring - 1, 0)]).normalized()
        if side_axis is None:
            guide = Vector((1.0, 0.0, 0.0))
            if abs(guide.dot(tangent)) > 0.94:
                guide = Vector((0.0, 1.0, 0.0))
            side_axis = guide
        side_axis = (side_axis - tangent * side_axis.dot(tangent)).normalized()
        binormal = tangent.cross(side_axis).normalized()
        radius = max(0.024, interpolated(radii, u))
        for side in range(sides):
            theta = math.tau * side / sides
            variation = 1.0 + 0.045 * math.cos(3 * theta + 6.2 * u) + 0.02 * math.sin(5 * theta - 12 * u)
            offset = (side_axis * math.cos(theta) + binormal * (0.94 * math.sin(theta))) * radius * variation
            vertices.append(mid + offset)
    return vertices


def tube_faces(rings, sides):
    faces = []
    for ring in range(1, rings):
        start = (ring - 1) * sides
        for side in range(sides):
            nxt = (side + 1) % sides
            faces.append((start + side, start + nxt, start + sides + nxt, start + sides + side))
    faces.append(tuple(reversed(range(sides))))
    faces.append(tuple((rings - 1) * sides + side for side in range(sides)))
    return faces


def tube(name, knots, radii, surface, rings=36, sides=12):
    points = [Vector(point) for point in knots]
    return mesh_object(name, points[0], tube_vertices(points, radii, rings, sides),
                       tube_faces(rings, sides), [material(surface)])


def sprout_axis(primary, hypocotyl):
    """Split one tapered sweep into root and stem at a common section."""
    sides = 16
    samples = 8
    points = [Vector(point) for point in list(reversed(primary)) + hypocotyl]
    radii = [0.036, 0.19, 0.4, 0.58, 0.75, 0.98, 1.35, 1.58, 1.55, 1.35, 1.04, 0.80, 0.6]
    total = (len(points) - 1) * samples + 1
    junction = (len(primary) - 1) * samples
    junction_pivot = Vector(primary[0])
    all_vertices = tube_vertices(points, radii, total, sides)
    axis = mesh_object("Axis_Normal_Source", junction_pivot, all_vertices,
                       tube_faces(total, sides), [])
    axis_mesh = axis.data
    axis_normals = [value.vector.copy() for value in axis_mesh.vertex_normals]
    bpy.data.objects.remove(axis, do_unlink=True)
    bpy.data.meshes.remove(axis_mesh)

    for name, start, stop, surface in (
        ("Primary_Root", 0, junction + 1, "Mung_Root_Ivory"),
        ("Hypocotyl", junction, total, "Mung_Hypocotyl_Cream"),
    ):
        obj = mesh_object(name, junction_pivot, all_vertices[start * sides:stop * sides],
                          tube_faces(stop - start, sides), [material(surface)])
        loop_normals = [axis_normals[start * sides + loop.vertex_index] for loop in obj.data.loops]
        obj.data.normals_split_custom_set(loop_normals)


def branches(parent_points, specifications):
    """Use points on the same centerline interpolant as the main root."""
    points = [Vector(point) for point in parent_points]
    pivot = points[0]
    parent = bpy.data.objects.new("Lateral_Roots", None)
    bpy.context.collection.objects.link(parent)
    parent.location = pivot * MM
    for index, (along, deltas, width) in enumerate(specifications, 1):
        at = interpolated(points, along)
        path = [at] + [at + Vector(change) for change in deltas]
        obj = tube(f"Lateral_Root_{index:02d}", path, [width, width * 0.72, width * 0.4, 0.028],
                   "Mung_Root_Ivory", rings=15, sides=8)
        obj.parent = parent
        obj.location -= parent.location


def sprout_roots(source, coat):
    opened_seed(source, coat)
    emergence = swollen(RADICLE_SITE)
    contact = emergence - 0.54 * HILUM_NORMAL
    throw = emergence + 0.78 * HILUM_NORMAL
    return [contact, throw, (-1.36, -6.15, 6.59), (-0.66, -7.9, 4.33)]


def build_radicle(source, coat):
    start = sprout_roots(source, coat)
    points = start + [(0.18, -9.3, 2.73)]
    tube("Radicle", points, [0.46, 0.47, 0.36, 0.19, 0.037], "Mung_Root_Ivory")


def build_root(source, coat):
    start = sprout_roots(source, coat)
    points = start + [(0.85, -11.8, 1.68), (3.47, -16.3, 1.08),
                      (4.13, -21.0, 0.83), (1.9, -27.2, 0.51)]
    tube("Primary_Root", points, [0.53, 0.52, 0.48, 0.37, 0.18, 0.042], "Mung_Root_Ivory")
    branches(points, [
        (0.57, [(0.35, -0.84, 0.15), (1.6, -1.34, 0.02), (3.23, -2.93, -0.57)], 0.15),
        (0.73, [(-0.42, -0.69, 0.04), (-1.62, -1.26, 0.23), (-2.29, -3.81, -0.53)], 0.14),
    ])
    contact = start[0]
    tube("Hypocotyl", [contact, (-1.57, -2.68, 6.67), (-2.08, -1.58, 7.61), (-2.35, -0.96, 7.84)],
         [0.52, 0.54, 0.46, 0.14], "Mung_Hypocotyl_Cream", rings=22, sides=10)


def cotyledon_surface(path, width, depth, u, theta):
    center = interpolated(path, u)
    along = (path[-1] - path[0]).normalized()
    side = Vector((0.0, 0.0, 1.0)).cross(along).normalized()
    rise = along.cross(side).normalized()
    envelope = max(0.065, math.sin(math.pi * u ** 0.82) ** 0.73)
    side_offset = math.cos(theta) * width * envelope
    bow = math.sin(theta) * depth * envelope
    fold = 0.35 * math.sin(u * math.pi) * (abs(math.cos(theta)) ** 1.25)
    return center + side * side_offset + rise * (bow + fold)


def cotyledon(name, path, width, depth):
    rings, sides = 22, 24
    vertices, faces, zones = [], [], []
    for ring in range(rings):
        u = ring / (rings - 1)
        for side in range(sides):
            vertices.append(cotyledon_surface(path, width, depth, u, math.tau * side / sides))
        if ring:
            start = (ring - 1) * sides
            for side in range(sides):
                nxt = (side + 1) % sides
                faces.append((start + side, start + nxt, start + sides + nxt, start + sides + side))
                zones.append(int(side >= sides // 2))
    faces.extend((tuple(reversed(range(sides))), tuple((rings - 1) * sides + side for side in range(sides))))
    zones.extend((1, 1))
    return mesh_object(name, path[0], vertices, faces,
                       [material("Mung_Cotyledon_YellowGreen"), material("Mung_Cotyledon_Underside")],
                       zones=zones)


def peeled_coat(source, coat, side, path, width, depth):
    # Project a curved, UV-preserving fragment from the original hull onto
    # the cotyledon's surface. The free edge lifts away from the attachment.
    name = "Seed_Coat_Left" if side < 0 else "Seed_Coat_Right"
    start_u, span_u = (0.53, 0.42) if side < 0 else (0.71, 0.26)

    def map_patch(point):
        y = (point.y + 4.0) / 7.25
        x = point.x / 4.28
        u = start_u + y * span_u
        theta = math.pi * 0.5 + side * (0.44 + x * 1.52)
        along = (path[-1] - path[0]).normalized()
        c = interpolated(path, u)
        p = cotyledon_surface(path, width, depth, u, theta)
        lift = 0.028 + (0.62 if side < 0 else 0.41) * (1.0 - y) ** 2
        return p + (p - c - along * (p - c).dot(along)).normalized() * lift

    patch = skin_piece(name, source, coat, interpolated(path, start_u),
                       [lambda p: p.y + 4.0, lambda p: 3.25 - p.y,
                        lambda p: p.z - (4.1 if side < 0 else 5.03)], map_patch, 0.06,
                       reverse_winding=side < 0)
    if side > 0:
        # This adjacent strip of the source atlas contains plain olive coat.
        # Keep the one original hilum mark on the left fragment.
        for uv in patch.data.uv_layers.active.uv:
            uv.vector.y -= 0.23
    return patch


def build_sprout(source, coat):
    # Base is just above the marker; limbs meet inside their respective mesh
    # envelopes. Roots sweep outward along the plane as the upper axis rises.
    base = Vector((-4.7, -4.5, 10.1))
    fork = Vector((5.2, 2.8, 62.0))
    primary = [tuple(base), (-7.6, -6.8, 6.3), (-6.8, -10.2, 3.2),
               (-2.5, -15.9, 1.2), (1.4, -22.4, 0.77), (-2.4, -31.4, 0.62)]
    hypocotyl = [(-2.8, -1.73, 16.7), (1.9, 1.3, 26.7), (3.4, 2.4, 40.1),
                 (1.1, 2.67, 51.3), (1.6, 2.95, 58.15), (3.8, 2.94, 61.8), tuple(fork)]
    sprout_axis(primary, hypocotyl)
    branches(primary, [
        (0.35, [(0.9, -0.4, -0.3), (3.8, -1.8, -1.52), (5.65, -4.45, -2.32)], 0.25),
        (0.47, [(-0.9, -0.47, -0.12), (-3.3, -0.98, -0.59), (-6.1, -4.7, -1.44)], 0.21),
        (0.62, [(0.82, -0.39, 0.15), (3.59, -2.23, 0.25), (6.14, -6.85, -0.57)], 0.18),
        (0.77, [(-0.67, -0.72, -0.12), (-2.87, -2.16, 0.12), (-4.1, -5.65, -0.25)], 0.145),
    ])
    paths = [
        [Vector((4.65, 2.64, 61.93)), Vector((1.52, 2.27, 64.37)),
         Vector((-3.10, 1.50, 67.80)), Vector((-7.39, 0.18, 69.70))],
        [Vector((5.03, 2.77, 62.04)), Vector((7.86, 3.35, 64.62)),
         Vector((12.2, 5.4, 67.67)), Vector((16.1, 7.57, 67.57))],
    ]
    widths, depths = (3.22, 3.02), (1.16, 1.06)
    for path, side, width, depth in zip(paths, (-1, 1), widths, depths, strict=True):
        name = "Cotyledon_Left" if side < 0 else "Cotyledon_Right"
        cotyledon(name, path, width, depth)
        peeled_coat(source, coat, side, path, width, depth)


def geom_stats():
    bpy.context.view_layer.update()
    result = []
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        obj.data.calc_loop_triangles()
        vertices = [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]
        mins = [min(v[axis] for v in vertices) for axis in range(3)]
        maxs = [max(v[axis] for v in vertices) for axis in range(3)]
        result.append({
            "name": obj.name,
            "parent": obj.parent.name if obj.parent else None,
            "triangles": len(obj.data.loop_triangles),
            "pivot_mm": [round(value / MM, 4) for value in obj.matrix_world.translation],
            "min_mm": [round(value / MM, 5) for value in mins],
            "max_mm": [round(value / MM, 5) for value in maxs],
            "materials": [item.name for item in obj.data.materials if item],
        })
    return result


def export_stage(folder_name, model_name, generate):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.preferences.filepaths.file_preview_type = "NONE"
    bpy.context.scene.unit_settings.system = "METRIC"
    source, coat = load_seed()
    generate(source, coat)
    folder = MODELS / folder_name
    source_folder = folder / "Source~"
    source_folder.mkdir(parents=True, exist_ok=True)
    for obj in bpy.context.view_layer.objects:
        obj.select_set(False)
    bpy.context.view_layer.objects.active = None
    stats = geom_stats()
    low = Vector(tuple(min(item["min_mm"][axis] for item in stats) for axis in range(3)))
    high = Vector(tuple(max(item["max_mm"][axis] for item in stats) for axis in range(3)))
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            view = area.spaces.active
            view.clip_start = 0.0001
            view.shading.color_type = "MATERIAL"
            view.region_3d.view_location = (low + high) * (MM * 0.5)
            view.region_3d.view_distance = max(high - low) * MM * 2.2
            view.region_3d.view_rotation = Vector((0.8, -1, 0.7)).to_track_quat("Z", "Y")
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(source_folder / (model_name + ".blend")))
    bpy.ops.export_scene.gltf(filepath=str(folder / (model_name + ".glb")),
                              export_format="GLB", export_animations=False,
                              export_skins=False, export_normals=True, export_yup=True)
    print("PHASE01_MESH_STATS", model_name, json.dumps(stats), flush=True)


def main():
    builders = {
        "Stage_02": ("Stage_02_Radicle", build_radicle),
        "Stage_03": ("Stage_03_Root", build_root),
        "Stage_04": ("Stage_04_Sprout", build_sprout),
    }
    selected = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else tuple(builders)
    for folder_name in selected:
        export_stage(folder_name, *builders[folder_name])


if __name__ == "__main__":
    main()
