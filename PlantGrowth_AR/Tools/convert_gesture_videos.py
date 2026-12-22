# From root, run:
# py PlantGrowth_AR/Tools/convert_gesture_videos.py
# TODO: Fix file references in JOBS and put this in Tools/

import subprocess
import numpy as np
import cv2

# Theme brown: Chestnut #8F4F20 = (143, 79, 32), Walnut #683714 = (104, 55, 20), Espresso #3B2A1E = (59, 42, 30)
STROKE_RGB = np.array([143, 79, 32], dtype=np.float32) / 255.0
# Inside-hand fill: pure white (255, 255, 255) or theme.ivory (255, 253, 249)
HAND_FILL_RGB = np.array([255, 255, 255], dtype=np.float32) / 255.0

JOBS = [
    ("PlantGrowth_AR/Assets/Resources/Videos/swipe.mp4",  "PlantGrowth_AR/Assets/Resources/Videos/swipe.webm"),
    ("PlantGrowth_AR/Assets/Resources/Videos/spread.mp4", "PlantGrowth_AR/Assets/Resources/Videos/spread.webm"),
]

def smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)

def convert_video(src_path, dst_path):
    cap = cv2.VideoCapture(src_path)
    if not cap.isOpened():
        raise RuntimeError(f"Could not open {src_path}")

    w = int(cap.get(cv2.CAP_PROP_FRAME_WIDTH))
    h = int(cap.get(cv2.CAP_PROP_FRAME_HEIGHT))
    fps = cap.get(cv2.CAP_PROP_FPS) or 30.0

    cmd = [
        "ffmpeg", "-y",
        "-f", "rawvideo", "-vcodec", "rawvideo", "-pix_fmt", "rgba",
        "-s", f"{w}x{h}", "-r", f"{fps:.3f}", "-i", "-",
        "-c:v", "libvpx", "-pix_fmt", "yuva420p", "-auto-alt-ref", "0",
        "-b:v", "1M", "-an", dst_path,
    ]
    proc = subprocess.Popen(cmd, stdin=subprocess.PIPE)
    kernel = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5))

    while True:
        ok, bgr = cap.read()
        if not ok:
            break

        rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB).astype(np.float32) / 255.0
        dist_from_white = np.max(1.0 - rgb, axis=2)

        # Flood-fill ONLY the exterior white pixels connected to the 4 image borders
        is_white = (dist_from_white < 0.16).astype(np.uint8) * 255
        flood = is_white.copy()
        ff_mask = np.zeros((h + 2, w + 2), np.uint8)
        for x in range(w):
            if flood[0, x] == 255:     cv2.floodFill(flood, ff_mask, (x, 0), 128)
            if flood[h - 1, x] == 255: cv2.floodFill(flood, ff_mask, (x, h - 1), 128)
        for y in range(h):
            if flood[y, 0] == 255:     cv2.floodFill(flood, ff_mask, (0, y), 128)
            if flood[y, w - 1] == 255: cv2.floodFill(flood, ff_mask, (w - 1, y), 128)

        exterior = (flood == 128).astype(np.uint8)
        # Outer anti-aliasing zone (exterior + 2px stroke boundary)
        outer_zone = cv2.dilate(exterior, kernel, iterations=1) > 0

        # Interior of hand: solid white blended smoothly into brown stroke
        inner_stroke = smoothstep(0.08, 0.42, dist_from_white)
        inner_rgb = (1.0 - inner_stroke[..., None]) * HAND_FILL_RGB + inner_stroke[..., None] * STROKE_RGB
        inner_alpha = np.ones((h, w), dtype=np.float32)

        # Exterior + outer stroke edge: pure brown RGB with alpha anti-aliasing (zero white halo!)
        outer_alpha = smoothstep(0.14, 0.44, dist_from_white)
        outer_rgb = np.broadcast_to(STROKE_RGB, (h, w, 3))

        out_rgb = np.where(outer_zone[..., None], outer_rgb, inner_rgb)
        out_alpha = np.where(outer_zone, outer_alpha, inner_alpha)

        rgba = np.empty((h, w, 4), dtype=np.uint8)
        rgba[..., :3] = np.clip(out_rgb * 255.0 + 0.5, 0, 255).astype(np.uint8)
        rgba[..., 3] = np.clip(out_alpha * 255.0 + 0.5, 0, 255).astype(np.uint8)
        proc.stdin.write(rgba.tobytes())

    cap.release()
    proc.stdin.close()
    proc.wait()
    if proc.returncode != 0:
        raise RuntimeError(f"ffmpeg failed for {dst_path}")
    print(f"Created {dst_path}")

for src, dst in JOBS:
    convert_video(src, dst)