"""Render per-stage review images from the packed Blender sources.

Example:
    blender -b -t 8 --python PlantGrowthTools/render_previews.py -- --stage 01
"""

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


STAGES = {
    "01": "Stage_01_Seed",
    "02": "Stage_02_Radicle",
    "03": "Stage_03_Root",
    "04": "Stage_04_Sprout",
}

# Azimuth is relative to the -Y side of the model, facing the seed hilum.
VIEWS = {
    "hilum": (18, 24),
    "side": (103, 18),
    "three_quarter": (-49, 48),
}


def arguments():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", choices=STAGES, action="append")
    parser.add_argument("--view", choices=VIEWS, action="append")
    parser.add_argument("--size", type=int, default=880)
    parser.add_argument("--samples", type=int, default=24)
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return parser.parse_args(argv)


def model_points(scene):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    points = []
    for obj in scene.objects:
        if obj.type != "MESH" or obj.hide_render:
            continue
        evaluated = obj.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        try:
            points.extend(evaluated.matrix_world @ vertex.co for vertex in mesh.vertices)
        finally:
            evaluated.to_mesh_clear()
    if not points:
        raise ValueError("The Blender source has no renderable mesh vertices")
    return points


def point_at(obj, target):
    obj.rotation_euler = (target - obj.location).to_track_quat("-Z", "Y").to_euler()


def add_area_light(scene, name, target, direction, span, size, strength, color):
    data = bpy.data.lights.new(name, "AREA")
    data.shape = "DISK"
    data.size = size * span
    data.energy = strength * span ** 2
    data.color = color
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = target + Vector(direction) * span
    point_at(obj, target)


def studio(scene, low, high, span, config):
    center = (low + high) / 2
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = config.samples
    scene.cycles.use_denoising = True
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 3
    scene.render.resolution_x = config.size
    scene.render.resolution_y = config.size
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    scene.render.image_settings.color_depth = "8"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = 0.2
    scene.view_settings.gamma = 1.0

    world = bpy.data.worlds.new("Review Studio World")
    world.use_nodes = True
    background = world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (0.24, 0.31, 0.37, 1.0)
    background.inputs["Strength"].default_value = 0.27
    scene.world = world

    floor_data = bpy.data.meshes.new("Review Studio Floor")
    floor_width = 25 * span
    ground_z = low.z - span * 0.003
    floor_data.from_pydata(
        [
            (center.x - floor_width, center.y - floor_width, ground_z),
            (center.x + floor_width, center.y - floor_width, ground_z),
            (center.x + floor_width, center.y + floor_width, ground_z),
            (center.x - floor_width, center.y + floor_width, ground_z),
        ],
        [],
        [(0, 1, 2, 3)],
    )
    floor = bpy.data.objects.new("Review Studio Floor", floor_data)
    scene.collection.objects.link(floor)
    material = bpy.data.materials.new("Review Studio Slate")
    material.use_nodes = True
    surface = material.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = (0.019, 0.028, 0.036, 1)
    surface.inputs["Roughness"].default_value = 0.89
    floor.data.materials.append(material)

    add_area_light(scene, "Warm key", center, (-1.5, -2.15, 2.45), span, 2.35, 320, (1.0, 0.91, 0.77))
    add_area_light(scene, "Cool fill", center, (1.9, -0.8, 1.1), span, 2.15, 145, (0.76, 0.87, 1.0))
    add_area_light(scene, "Soft rim", center, (0.2, 2.2, 2.0), span, 1.6, 265, (1.0, 0.98, 0.89))

    camera_data = bpy.data.cameras.new("Review Camera")
    camera_data.type = "ORTHO"
    camera_data.clip_start = max(0.000001, span * 0.001)
    camera_data.clip_end = span * 70
    camera = bpy.data.objects.new("Review Camera", camera_data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    return camera


def view_direction(view):
    azimuth, elevation = (math.radians(angle) for angle in VIEWS[view])
    return Vector((
        math.sin(azimuth) * math.cos(elevation),
        -math.cos(azimuth) * math.cos(elevation),
        math.sin(elevation),
    ))


def frame_camera(camera, points, center, span, direction):
    rotation = (-direction).to_track_quat("-Z", "Y")
    right = rotation @ Vector((1, 0, 0))
    up = rotation @ Vector((0, 1, 0))
    projected_x = [right.dot(point - center) for point in points]
    projected_y = [up.dot(point - center) for point in points]
    left, right_edge = min(projected_x), max(projected_x)
    bottom, top = min(projected_y), max(projected_y)
    target = center + right * ((left + right_edge) * 0.5) + up * ((bottom + top) * 0.5)

    camera.location = target + direction * span * 3.0
    camera.rotation_euler = rotation.to_euler()
    camera.data.ortho_scale = max(right_edge - left, top - bottom) * 1.31


def render_source(project_root, stage, config):
    models = project_root / "Assets" / "Models" / "PlantGrowth"
    source = models / f"Stage_{stage}" / "Source~" / f"{STAGES[stage]}.blend"
    if not source.is_file():
        raise FileNotFoundError(source)
    bpy.ops.wm.open_mainfile(filepath=str(source), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    points = model_points(scene)
    low = Vector(tuple(min(point[axis] for point in points) for axis in range(3)))
    high = Vector(tuple(max(point[axis] for point in points) for axis in range(3)))
    center = (low + high) / 2
    span = max(high - low)
    if span <= 0:
        raise ValueError(f"{source.name} has degenerate bounds")

    camera = studio(scene, low, high, span, config)
    output = project_root / "PlantGrowthPreviews" / f"Stage_{stage}"
    output.mkdir(parents=True, exist_ok=True)
    for view in config.view or VIEWS:
        frame_camera(camera, points, center, span, view_direction(view))
        image = output / f"{STAGES[stage]}_{view}.png"
        scene.render.filepath = str(image)
        bpy.ops.render.render(write_still=True)
        print(f"PREVIEW {image}", flush=True)


if __name__ == "__main__":
    opts = arguments()
    root = Path(__file__).resolve().parents[1]
    for stage_number in opts.stage or STAGES:
        render_source(root, stage_number, opts)
