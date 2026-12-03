"""Build the Phase 02 seed blend-shape source and GLB from the Stage 01 seed.

Run Blender in background mode with --factory-startup --python-exit-code 1
--python PlantGrowthTools/generate_seed_growth.py.
"""

from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

from generate_sprouts import (
    HILUM,
    MM,
    MODELS,
    RADICLE_SITE,
    coat_midline,
    crack_width,
    geom_stats,
    load_seed,
    material,
    mesh_object,
    skin_piece,
    swollen,
)


DESTINATION = MODELS / "Animation"


def index_surface(triangles):
    """Unify spatial coordinates while the shell builder keeps UVs per corner."""
    points, faces = [], []
    indexed_points = {}
    for triangle in triangles:
        face = []
        for point, _uv in triangle:
            key = tuple(round(value, 6) for value in point)
            if key not in indexed_points:
                indexed_points[key] = len(points)
                points.append(point.copy())
            face.append(indexed_points[key])
        if len(set(face)) == len(face):
            faces.append(tuple(face))
    return points, faces


def source_normals(points, faces):
    """Reconstruct the original continuous outer surface before it is split."""
    mesh = bpy.data.meshes.new("SeedNormalReference")
    mesh.from_pydata(points, [], faces)
    mesh.update()
    normals = [vertex.normal.copy() for vertex in mesh.vertices]
    bpy.data.meshes.remove(mesh)
    return normals


def preserve_exterior_normals(coat, pivot, tree, points, faces, normals):
    # Both visible halves use the same pre-split surface lighting at rest.
    mesh = coat.data
    outer = {}
    corner_normals = [(0.0, 0.0, 0.0)] * len(mesh.loops)
    for polygon in mesh.polygons:
        if polygon.material_index != 0:
            continue
        for index in polygon.loop_indices:
            vertex_index = mesh.loops[index].vertex_index
            if vertex_index not in outer:
                world = pivot + mesh.vertices[vertex_index].co / MM
                hit, _, face_index, _ = tree.find_nearest(world)
                face = faces[face_index]
                outer[vertex_index] = barycentric_transform(
                    hit, *(points[i] for i in face), *(normals[i] for i in face)
                ).normalized()
            corner_normals[index] = outer[vertex_index]
    mesh.normals_split_custom_set(corner_normals)


def add_shape(obj, name, position_at_weight_one):
    """Author target coordinates from the undeformed basis in millimeters."""
    key = obj.shape_key_add(name=name, from_mix=False)
    basis = obj.data.shape_keys.reference_key
    pivot = obj.location / MM
    for initial, target in zip(basis.data, key.data, strict=True):
        point = pivot + initial.co / MM
        target.co = (position_at_weight_one(point) - pivot) * MM
    key.slider_min = 0.0
    key.slider_max = 1.0
    key.value = 0.0


def seed_coat(name, side, source, coat_material, points, faces, normals, tree):
    pivot = swollen(Vector((HILUM.x, HILUM.y + 3.9, 1.2)))
    obj = skin_piece(
        name,
        source,
        coat_material,
        pivot,
        [lambda point: side * (point.x - coat_midline(point))],
        lambda point: point,
        0.075,
    )
    preserve_exterior_normals(obj, pivot, tree, points, faces, normals)
    obj.shape_key_add(name="Basis", from_mix=False)
    add_shape(obj, "Hydrate", swollen)

    def split_coat(point):
        # Additive to Hydrate. A local opening spreads from the hilum,
        # leaving the opposite side joined, which retains the seed silhouette.
        opening = side * crack_width(point)
        return point + Vector((opening, 0.0, 0.0))

    add_shape(obj, "Crack", split_coat)
    obj["growth_usage"] = "Hydrate first, then apply Crack while Hydrate stays at 1."
    obj["radicle_site_blender_m"] = list(RADICLE_SITE * MM)
    return obj


def seed_interior(points, faces):
    center = Vector((0.0, 0.0, 3.15))
    inset_vertices = [center + (point - center) * 0.965 for point in points]
    obj = mesh_object(
        "Seed_Interior", center, inset_vertices, faces,
        [material("Seed_Interior_Ivory")],
    )
    surface = bmesh.new()
    surface.from_mesh(obj.data)
    bmesh.ops.holes_fill(
        surface, edges=[edge for edge in surface.edges if edge.is_boundary],
    )
    surface.to_mesh(obj.data)
    surface.free()

    # Match the Phase 01 kernel resolution and preserve editable target IDs.
    decimate = obj.modifiers.new("Kernel Retopology", "DECIMATE")
    decimate.ratio = 0.15
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    obj.shape_key_add(name="Basis", from_mix=False)
    add_shape(obj, "Hydrate", swollen)
    return obj


def frame_model():
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type != "VIEW_3D":
                continue
            viewport = area.spaces.active
            viewport.clip_start = 0.0001
            viewport.clip_end = 1.0
            viewport.overlay.show_floor = False
            viewport.overlay.show_axis_x = False
            viewport.overlay.show_axis_y = False
            viewport.shading.color_type = "TEXTURE"
            view = viewport.region_3d
            view.view_location = (0.0, 0.0, 0.0035)
            view.view_distance = 0.0275
            view.view_perspective = "ORTHO"
            view.view_rotation = Vector((0.8, -1.0, 0.7)).to_track_quat("Z", "Y")


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.preferences.filepaths.file_preview_type = "NONE"
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.length_unit = "MILLIMETERS"
    source, coat = load_seed()
    points, faces = index_surface(source)
    normals = source_normals(points, faces)
    tree = BVHTree.FromPolygons(points, faces, all_triangles=True)
    left = seed_coat("Seed_Coat_Left", -1, source, coat, points, faces, normals, tree)
    seed_coat("Seed_Coat_Right", 1, source, coat, points, faces, normals, tree)
    seed_interior(points, faces)

    for obj in scene.objects:
        obj.select_set(obj == left)
    bpy.context.view_layer.objects.active = left
    frame_model()
    source_folder = DESTINATION / "Source~"
    source_folder.mkdir(parents=True, exist_ok=True)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(source_folder / "SeedGrowth.blend"))
    bpy.ops.export_scene.gltf(
        filepath=str(DESTINATION / "SeedGrowth.glb"),
        export_format="GLB",
        export_animations=False,
        export_skins=False,
        export_morph=True,
        export_morph_normal=True,
        export_normals=True,
        export_yup=True,
    )
    print("SEED_GROWTH", geom_stats(), flush=True)


if __name__ == "__main__":
    build()
