"""Build the Stage 01 source and GLB using the original mung bean mesh.

Run with Blender in background mode: --factory-startup --python normalize_seed.py
"""
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Vector


PROJECT = Path(__file__).resolve().parents[1]
SOURCE = PROJECT / "Assets" / "Models" / "MungBean_Seed_Unity.glb"
DESTINATION = PROJECT / "Assets" / "Models" / "PlantGrowth" / "Stage_01"
DISPLAY_LENGTH_M = 0.0125


def texture_point(mesh, pixel):
    """Interpolate a position at a pixel in the seed coat's embedded PNG."""
    target = Vector((pixel[0] / 1536.0, 1.0 - pixel[1] / 1024.0))
    uvs = mesh.uv_layers.active.data
    mesh.calc_loop_triangles()
    for triangle in mesh.loop_triangles:
        a, b, c = [uvs[i].uv for i in triangle.loops]
        ab, ac, relative = b - a, c - a, target - a
        determinant = ab.cross(ac)
        if abs(determinant) < 1e-12:
            continue
        v = relative.cross(ac) / determinant
        w = ab.cross(relative) / determinant
        u = 1.0 - v - w
        if min(u, v, w) >= -1e-6:
            vertices = [mesh.vertices[index].co for index in triangle.vertices]
            return vertices[0] * u + vertices[1] * v + vertices[2] * w
    raise ValueError(f"No triangle maps to texture pixel {pixel}")


def frame_seed(bounds):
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
            view = viewport.region_3d
            view.view_location = (0.0, 0.0, bounds.z * 0.5)
            view.view_distance = max(bounds) * 2.2
            view.view_rotation = Vector((-0.018, 0.028, -0.025)).to_track_quat("-Z", "Y")
            view.view_perspective = "ORTHO"


def build(source_only=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.length_unit = "MILLIMETERS"
    bpy.ops.import_scene.gltf(
        filepath=str(SOURCE), merge_vertices=True, import_shading="SMOOTH"
    )
    mesh_objects = [obj for obj in scene.objects if obj.type == "MESH"]
    if len(mesh_objects) != 1:
        raise ValueError(f"Expected one mesh in source GLB, got {len(mesh_objects)}")
    seed = mesh_objects[0]
    world = seed.matrix_world.copy()
    seed.parent = None
    seed.matrix_world.identity()
    seed.data.transform(world)
    for obj in list(scene.objects):
        if obj != seed:
            bpy.data.objects.remove(obj, do_unlink=True)

    lo = Vector(min(vertex.co[i] for vertex in seed.data.vertices) for i in range(3))
    hi = Vector(max(vertex.co[i] for vertex in seed.data.vertices) for i in range(3))
    center = (hi + lo) * 0.5
    scale = DISPLAY_LENGTH_M / max((hi - lo).x, (hi - lo).y)
    for vertex in seed.data.vertices:
        x, y, z = vertex.co
        vertex.co = Vector((center.x - x, center.y - y, z - lo.z)) * scale

    surface = bmesh.new()
    surface.from_mesh(seed.data)
    bmesh.ops.recalc_face_normals(surface, faces=list(surface.faces))
    surface.to_mesh(seed.data)
    surface.free()
    for polygon in seed.data.polygons:
        polygon.use_smooth = True
    seed.data.update()

    seed.name = "Seed_Coat"
    seed.data.name = "MungBean_Seed_Normalized"
    hilum_center = texture_point(seed.data, (860, 401))
    hilum_exit = texture_point(seed.data, (859, 330))
    seed["source_asset"] = "Assets/Models/MungBean_Seed_Unity.glb"
    seed["display_scale"] = scale
    seed["hilum_center_m"] = list(hilum_center)
    seed["radicle_exit_m"] = list(hilum_exit)
    seed["pivot"] = "marker-center at the base; Blender +Z up"

    blend_path = DESTINATION / "Source~" / "Stage_01_Seed.blend"
    blend_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.view_layer.objects.active = seed
    seed.select_set(True)
    frame_seed((hi - lo) * scale)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    if not source_only:
        bpy.ops.export_scene.gltf(
            filepath=str(DESTINATION / "Stage_01_Seed.glb"),
            export_format="GLB",
            export_animations=False,
            export_normals=True,
            export_texcoords=True,
            use_selection=True,
        )
    seed.data.calc_loop_triangles()
    print(
        "STAGE01",
        f"bounds_mm={tuple(round(m * scale * 1000, 4) for m in hi - lo)}",
        f"triangles={len(seed.data.loop_triangles)}",
        f"scale={scale:.8f}",
        f"hilum_center_mm={tuple(round(v * 1000, 4) for v in hilum_center)}",
        f"radicle_exit_mm={tuple(round(v * 1000, 4) for v in hilum_exit)}",
    )


if __name__ == "__main__":
    build(source_only="--source-only" in sys.argv)
