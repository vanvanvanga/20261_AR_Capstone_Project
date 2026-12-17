"""
Exports the exact inline SVGs from plant_growth_design_system_preview.html
into 256x256 transparent RGBA PNG sprites under Assets/UI/PlantGrowth/Icons/
using headless Microsoft Edge and exact black-and-white difference matting.
"""

from __future__ import annotations

import os
import subprocess
import sys
import tempfile
from pathlib import Path
from typing import List, Tuple

from PIL import Image

CELL_SIZE = 256
GRID_COLS = 8
GRID_ROWS = 6
SHEET_WIDTH = GRID_COLS * CELL_SIZE
SHEET_HEIGHT = GRID_ROWS * CELL_SIZE

EDGE_CANDIDATES = [
    r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
    r"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
]


def mono_svg(inner: str, color: str = "#FFFFFF", stroke_width: str = "2.1") -> str:
    return (
        f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 24 24" '
        f'fill="none" stroke="{color}" stroke-width="{stroke_width}" '
        f'stroke-linecap="round" stroke-linejoin="round">{inner}</svg>'
    )


def solid_svg(inner: str, color: str = "#FFFFFF") -> str:
    return f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 24 24" fill="{color}">{inner}</svg>'


def build_icon_specs() -> List[Tuple[str, str]]:
    star_path = (
        "M32 9 L39.2 23.5 L55 25.8 L43.5 37 L46.2 52.5 "
        "L32 45.2 L17.8 52.5 L20.5 37 L9 25.8 L24.8 23.5 Z"
    )
    heart_path = (
        "M18 30.8 C18 30.8 5.2 22.8 5.2 13.4 C5.2 9.2 8.4 6 12.4 6 "
        "C14.9 6 17 7.3 18 9.2 C19 7.3 21.1 6 23.6 6 "
        "C27.6 6 30.8 9.2 30.8 13.4 C30.8 22.8 18 30.8 18 30.8 Z"
    )
    trophy_vessel_path = (
        "M18 10 H62 V27 C62 39 51 45 45 47 V56 L55 61 "
        "C56.5 61.8 57 63 57 64.5 V67 H23 V64.5 C23 63 23.5 61.8 25 61 "
        "L35 56 V47 C29 45 18 39 18 27 Z"
    )

    specs: List[Tuple[str, str]] = [
        # 1. Multi-color baked hero/badge icons (Image.color = white)
        (
            "Icon_QuizHero",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 48 48" fill="none">'
            '<rect x="9" y="9" width="26" height="33" rx="6" fill="#683714"/>'
            '<rect x="9" y="7" width="26" height="32" rx="6" fill="#8F4F20"/>'
            '<rect x="16" y="4" width="12" height="6" rx="3" fill="#683714"/>'
            '<line x1="14" y1="12.5" x2="21" y2="12.5" stroke="#D99B66" stroke-width="2.4" stroke-linecap="round"/>'
            '<line x1="15" y1="19" x2="29" y2="19" stroke="#FFFDF9" stroke-width="2.6" stroke-linecap="round"/>'
            '<line x1="15" y1="25" x2="26" y2="25" stroke="#FFFDF9" stroke-width="2.6" stroke-linecap="round"/>'
            '<line x1="15" y1="31" x2="22" y2="31" stroke="#FFFDF9" stroke-width="2.6" stroke-linecap="round"/>'
            '<circle cx="34" cy="34" r="9" fill="#4A7C38"/>'
            '<polyline points="29.8 34.2 32.8 37.2 38.6 31.2" stroke="#FFFDF9" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/>'
            "</svg>",
        ),
        (
            "Icon_TrophyHero",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 48 48" fill="none">'
            '<path d="M14 11 H8.5 C6.5 11 5.5 12.8 5.5 14.8 C5.5 19.8 9 23.2 14.5 23.2" stroke="#E5A000" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"/>'
            '<path d="M34 11 H39.5 C41.5 11 42.5 12.8 42.5 14.8 C42.5 19.8 39 23.2 33.5 23.2" stroke="#E5A000" stroke-width="3.6" stroke-linecap="round" stroke-linejoin="round"/>'
            '<path d="M13.5 8 H34.5 V19 C34.5 25.5 29.8 30 24 30 C18.2 30 13.5 25.5 13.5 19 Z" fill="#F0B429"/>'
            '<path d="M17.8 11.5 V18.8 C17.8 21.8 19.2 24.1 21 25.4" stroke="#FFF1B8" stroke-width="2.4" stroke-linecap="round"/>'
            '<rect x="21.5" y="29" width="5" height="6.5" fill="#E5A000"/>'
            '<rect x="17" y="35" width="14" height="3.5" rx="1.6" fill="#B87500"/>'
            '<rect x="13.5" y="38.5" width="21" height="4.5" rx="2" fill="#8F4F20"/>'
            "</svg>",
        ),
        (
            "Icon_StarEarned",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 64 64" fill="none">'
            '<g transform="translate(0, 2.5)">'
            f'<path d="{star_path}" fill="#9E6300" stroke="#9E6300" stroke-width="6.5" stroke-linejoin="round" stroke-linecap="round"/>'
            "</g>"
            f'<path d="{star_path}" fill="#F2B705" stroke="#B87B00" stroke-width="5" stroke-linejoin="round" stroke-linecap="round" paint-order="stroke fill"/>'
            '<path d="M15.5 28.2 Q25.2 26.6 30.8 16.2" fill="none" stroke="#FFF2BD" stroke-width="3.8" stroke-linecap="round" opacity="0.92"/>'
            '<path d="M41.5 26.8 L48.5 28.0" fill="none" stroke="#FFF2BD" stroke-width="3.2" stroke-linecap="round" opacity="0.72"/>'
            "</svg>",
        ),
        (
            "Icon_StarEmpty",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 64 64" fill="none">'
            '<g transform="translate(0, 2.5)">'
            f'<path d="{star_path}" fill="#C5B39E" stroke="#C5B39E" stroke-width="6.5" stroke-linejoin="round" stroke-linecap="round"/>'
            "</g>"
            f'<path d="{star_path}" fill="#E3D6C6" stroke="#B8A592" stroke-width="5" stroke-linejoin="round" stroke-linecap="round" paint-order="stroke fill"/>'
            "</svg>",
        ),
        (
            "Icon_HeartBroken",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 36 36" fill="none">'
            '<g transform="translate(0, 1.8)">'
            f'<path d="{heart_path}" fill="#9E2620"/>'
            "</g>"
            f'<path d="{heart_path}" fill="#C93B33"/>'
            '<path d="M9.6 12.8 C9.6 10.6 11.2 9.1 13.2 9.1" stroke="#F5B7B2" stroke-width="2" stroke-linecap="round"/>'
            '<path d="M18 10.5 L15.4 16.2 L20.2 19.6 L16.8 26.8" stroke="#FFFDF9" stroke-width="2.3" stroke-linecap="round" stroke-linejoin="round"/>'
            "</svg>",
        ),
        (
            "Icon_CheckFilled",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 24 24" fill="none">'
            '<circle cx="12" cy="12" r="10.5" fill="#4A7C38"/>'
            '<polyline points="7.5 12.5 10.7 15.7 16.8 9.2" stroke="#FFFDF9" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round"/>'
            "</svg>",
        ),
        (
            "Icon_CloseFilled",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 24 24" fill="none">'
            '<circle cx="12" cy="12" r="10.5" fill="#C93B33"/>'
            '<line x1="8.5" y1="8.5" x2="15.5" y2="15.5" stroke="#FFFDF9" stroke-width="2.8" stroke-linecap="round"/>'
            '<line x1="15.5" y1="8.5" x2="8.5" y2="15.5" stroke="#FFFDF9" stroke-width="2.8" stroke-linecap="round"/>'
            "</svg>",
        ),
        # 2. Tintable shaded leaf hero
        (
            "Icon_LeafHeroFilled",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 40 40" fill="none">'
            '<path d="M18.5 32.5 C12.5 32.5 9.2 28.4 9.2 23.2 C9.2 15.2 16.5 11.4 23.8 9.2 C27.2 8.2 29.8 6.8 32 4.5 C33.8 8 35 11.8 35 17.5 C35 26.2 27.5 32.5 18.5 32.5 Z" fill="#FFFFFF" stroke="#C4C4C4" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/>'
            '<path d="M14.2 20.5 C15.4 16.2 19.6 13.6 25.2 11.8" stroke="#FFFFFF" stroke-width="2.2" stroke-linecap="round" opacity="0.75"/>'
            '<path d="M7 34.5 C7.6 30.2 10.8 26.6 16.2 25.2 C20.4 24.1 24.5 21.4 26.8 18.5" stroke="#C4C4C4" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/>'
            "</svg>",
        ),
        # 3. Exact Progress Trophy Vessel Mask
        (
            "Icon_TrophyLiquidMask",
            f'<svg width="{CELL_SIZE}" height="{CELL_SIZE}" viewBox="0 0 80 80" fill="none">'
            f'<path d="{trophy_vessel_path}" fill="#FFFFFF"/>'
            "</svg>",
        ),
        # 4. Condition state glyphs (tinted via Image.color)
        (
            "Icon_WaterOff",
            mono_svg('<path d="M12 2.69l5.66 5.66a8 8 0 1 1-11.31 0z" fill="none"/>'),
        ),
        (
            "Icon_WaterDrop",
            mono_svg('<path d="M12 2.69l5.66 5.66a8 8 0 1 1-11.31 0z" fill="rgba(255,255,255,0.42)"/>'),
        ),
        (
            "Icon_WaterExcess",
            mono_svg('<path d="M12 2.69l5.66 5.66a8 8 0 1 1-11.31 0z" fill="#FFFFFF"/>'),
        ),
        (
            "Icon_Sun",
            mono_svg(
                '<circle cx="12" cy="12" r="4.2" fill="#FFFFFF"/>'
                '<path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M4.93 19.07l1.41-1.41M17.66 6.34l1.41-1.41"/>'
            ),
        ),
        (
            "Icon_Moon",
            mono_svg(
                '<circle cx="12" cy="12" r="4.2" fill="none"/>'
                '<path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M4.93 19.07l1.41-1.41M17.66 6.34l1.41-1.41"/>'
            ),
        ),
        # 5. White monochrome iconSvg sprites (31)
        (
            "Icon_Leaf",
            mono_svg('<path d="M11 20A7 7 0 0 1 9.8 6.1C15.5 5 17 4.48 19 2c1 2 2 4.18 2 8 0 5.5-4.78 10-10 10Z"/><path d="M2 21c0-3 1.85-5.36 5.08-6C9.5 14.52 12 13 13 12"/>'),
        ),
        (
            "Icon_Compare",
            mono_svg('<rect x="3" y="4" width="7" height="16" rx="1.5"/><rect x="14" y="8" width="7" height="12" rx="1.5"/>'),
        ),
        (
            "Icon_Quiz",
            mono_svg('<path d="M9 11l3 3L22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/>'),
        ),
        (
            "Icon_Help",
            mono_svg('<circle cx="12" cy="12" r="9"/><path d="M9.1 9a3 3 0 0 1 5.8 1c0 2-3 3-3 3"/><line x1="12" y1="17" x2="12.01" y2="17"/>'),
        ),
        ("Icon_Play", solid_svg('<polygon points="6,4 20,12 6,20"/>')),
        ("Icon_Pause", solid_svg('<rect x="6" y="4" width="4" height="16" rx="1"/><rect x="14" y="4" width="4" height="16" rx="1"/>')),
        ("Icon_Replay", mono_svg('<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5"/>')),
        ("Icon_Reset", mono_svg('<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5"/>')),
        (
            "Icon_Camera",
            mono_svg('<path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"/><circle cx="12" cy="13" r="4"/>'),
        ),
        (
            "Icon_Save",
            mono_svg('<path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"/><circle cx="12" cy="13" r="4"/>'),
        ),
        (
            "Icon_Gallery",
            mono_svg('<rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/><polyline points="21 15 16 10 5 21"/>'),
        ),
        (
            "Icon_Eye",
            mono_svg('<path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/>'),
        ),
        (
            "Icon_EyeOff",
            mono_svg('<path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94"/><path d="M1 1l22 22"/>'),
        ),
        (
            "Icon_Hotspot",
            mono_svg('<circle cx="12" cy="12" r="3" fill="#FFFFFF"/><circle cx="12" cy="12" r="8"/>'),
        ),
        (
            "Icon_HotspotOff",
            mono_svg('<circle cx="12" cy="12" r="3" fill="#FFFFFF"/><circle cx="12" cy="12" r="8"/><line x1="3" y1="3" x2="21" y2="21"/>'),
        ),
        (
            "Icon_PartsStack",
            mono_svg(
                '<path d="M9.67 9.67 A5.6 5.6 0 1 1 14.33 14.33"/>'
                '<circle cx="15.2" cy="8.8" r="1.9" fill="#FFFFFF" stroke="none"/>'
                '<circle cx="8.8" cy="15.2" r="5.6"/>'
                '<circle cx="8.8" cy="15.2" r="1.9" fill="#FFFFFF" stroke="none"/>'
            ),
        ),
        (
            "Icon_Zoom",
            mono_svg('<circle cx="11" cy="11" r="7"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>'),
        ),
        (
            "Icon_ZoomPlus",
            mono_svg(
                '<circle cx="11" cy="11" r="7"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>'
                '<line x1="11" y1="8" x2="11" y2="14"/><line x1="8" y1="11" x2="14" y2="11"/>'
            ),
        ),
        (
            "Icon_Sliders",
            mono_svg(
                '<line x1="4" y1="21" x2="4" y2="14"/><line x1="4" y1="10" x2="4" y2="3"/>'
                '<line x1="12" y1="21" x2="12" y2="12"/><line x1="12" y1="8" x2="12" y2="3"/>'
                '<line x1="20" y1="21" x2="20" y2="16"/><line x1="20" y1="12" x2="20" y2="3"/>'
            ),
        ),
        (
            "Icon_Trophy",
            mono_svg(
                '<path d="M6 9H4.5a2.5 2.5 0 0 1 0-5H6"/><path d="M18 9h1.5a2.5 2.5 0 0 0 0-5H18"/>'
                '<path d="M4 22h16"/><path d="M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22"/>'
                '<path d="M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22"/>'
                '<path d="M18 2H6v7a6 6 0 0 0 12 0V2Z"/>'
            ),
        ),
        (
            "Icon_HeartFull",
            '<svg width="256" height="256" viewBox="0 0 24 24" fill="#FFFFFF" stroke="#FFFFFF" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">'
            '<path d="M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z"/>'
            "</svg>",
        ),
        (
            "Icon_HeartEmpty",
            '<svg width="256" height="256" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round">'
            '<path d="M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z"/>'
            "</svg>",
        ),
        (
            "Icon_Lock",
            mono_svg('<rect x="3" y="11" width="18" height="11" rx="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/>'),
        ),
        (
            "Icon_Trash",
            mono_svg('<polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6M14 11v6"/>'),
        ),
        ("Icon_Back", mono_svg('<polyline points="15 18 9 12 15 6"/>')),
        ("Icon_Close", mono_svg('<line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>')),
        ("Icon_Check", mono_svg('<polyline points="20 6 9 17 4 12"/>')),
        (
            "Icon_Warning",
            mono_svg(
                '<path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/>'
                '<line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/>'
            ),
        ),
        ("Icon_ChevronDown", mono_svg('<polyline points="6 9 12 15 18 9"/>')),
        ("Icon_Clock", mono_svg('<circle cx="12" cy="12" r="9"/><polyline points="12 7 12 12 15.5 14"/>')),
        (
            "Icon_Sparkles",
            mono_svg(
                '<path d="M12 3l1.6 4.4L18 9l-4.4 1.6L12 15l-1.6-4.4L6 9l4.4-1.6L12 3z"/>'
                '<path d="M19 15l.8 2.2L22 18l-2.2.8L19 21l-.8-2.2L16 18l2.2-.8L19 15z"/>'
            ),
        ),
    ]

    assert len(specs) == 45, f"Expected 45 icon specs, got {len(specs)}"
    return specs


def find_edge_exe() -> str:
    for path in EDGE_CANDIDATES:
        if os.path.isfile(path):
            return path
    raise FileNotFoundError("Could not locate msedge.exe in standard install directories.")


def build_sheet_html(specs: List[Tuple[str, str]], bg_hex: str) -> str:
    cells = "\n".join(f'<div class="cell">{svg}</div>' for _, svg in specs)
    return f"""<!doctype html>
<html>
<head>
<meta charset="utf-8">
<style>
  html, body {{
    margin: 0;
    padding: 0;
    width: {SHEET_WIDTH}px;
    height: {SHEET_HEIGHT}px;
    overflow: hidden;
    background: {bg_hex};
  }}
  .grid {{
    display: grid;
    grid-template-columns: repeat({GRID_COLS}, {CELL_SIZE}px);
    grid-auto-rows: {CELL_SIZE}px;
    width: {SHEET_WIDTH}px;
    height: {SHEET_HEIGHT}px;
  }}
  .cell {{
    width: {CELL_SIZE}px;
    height: {CELL_SIZE}px;
    margin: 0;
    padding: 0;
    display: flex;
    align-items: center;
    justify-content: center;
  }}
  .cell svg {{
    display: block;
    width: {CELL_SIZE}px;
    height: {CELL_SIZE}px;
  }}
</style>
</head>
<body>
  <div class="grid">{cells}</div>
</body>
</html>"""


def capture_sheet(edge_exe: str, html_path: Path, png_path: Path, user_data_dir: Path) -> None:
    url = html_path.resolve().as_uri()
    flags_variants = [
        [
            "--headless=new",
            "--disable-gpu",
            "--hide-scrollbars",
            "--force-device-scale-factor=1",
            f"--window-size={SHEET_WIDTH},{SHEET_HEIGHT}",
            f"--user-data-dir={user_data_dir}",
            f"--screenshot={png_path}",
            url,
        ],
        [
            "--headless",
            "--disable-gpu",
            "--hide-scrollbars",
            "--force-device-scale-factor=1",
            f"--window-size={SHEET_WIDTH},{SHEET_HEIGHT}",
            f"--user-data-dir={user_data_dir}",
            f"--screenshot={png_path}",
            url,
        ],
    ]

    last_err = ""
    for args in flags_variants:
        if png_path.exists():
            png_path.unlink()
        proc = subprocess.run([edge_exe, *args], capture_output=True, text=True, check=False)
        if png_path.exists() and png_path.stat().st_size > 0:
            return
        last_err = f"rc={proc.returncode} stderr={proc.stderr.strip()}"

    raise RuntimeError(f"Headless Edge failed to capture {html_path}: {last_err}")


def extract_rgba_tile(black_tile: Image.Image, white_tile: Image.Image) -> Image.Image:
    b_pixels = black_tile.convert("RGB").load()
    w_pixels = white_tile.convert("RGB").load()
    out = Image.new("RGBA", (CELL_SIZE, CELL_SIZE))
    o_pixels = out.load()

    for y in range(CELL_SIZE):
        for x in range(CELL_SIZE):
            br, bg, bb = b_pixels[x, y]
            wr, wg, wb = w_pixels[x, y]
            ar = 1.0 - (wr - br) / 255.0
            ag = 1.0 - (wg - bg) / 255.0
            ab = 1.0 - (wb - bb) / 255.0
            alpha_f = max(0.0, min(1.0, (ar + ag + ab) / 3.0))
            alpha = max(0, min(255, int(round(alpha_f * 255.0))))
            if alpha == 0:
                o_pixels[x, y] = (0, 0, 0, 0)
            else:
                inv_a = 255.0 / alpha
                r = max(0, min(255, int(round(br * inv_a))))
                g = max(0, min(255, int(round(bg * inv_a))))
                b = max(0, min(255, int(round(bb * inv_a))))
                o_pixels[x, y] = (r, g, b, alpha)
    return out


def validate_tile(name: str, img: Image.Image) -> float:
    if img.size != (CELL_SIZE, CELL_SIZE) or img.mode != "RGBA":
        raise AssertionError(f"{name}: expected (256, 256) RGBA, got {img.size} {img.mode}")

    px = img.load()
    corners = [(0, 0), (CELL_SIZE - 1, 0), (0, CELL_SIZE - 1), (CELL_SIZE - 1, CELL_SIZE - 1)]
    for cx, cy in corners:
        if px[cx, cy][3] != 0:
            raise AssertionError(f"{name}: corner ({cx},{cy}) has non-zero alpha {px[cx, cy][3]}")

    non_zero = sum(1 for y in range(CELL_SIZE) for x in range(CELL_SIZE) if px[x, y][3] > 0)
    coverage = non_zero / float(CELL_SIZE * CELL_SIZE)
    if coverage <= 0.005:
        raise AssertionError(f"{name}: coverage {coverage:.4%} <= 0.5%")
    return coverage


def main() -> int:
    repo_root = Path(__file__).resolve().parent.parent
    icons_dir = repo_root / "Assets" / "UI" / "PlantGrowth" / "Icons"
    icons_dir.mkdir(parents=True, exist_ok=True)

    specs = build_icon_specs()
    edge_exe = find_edge_exe()

    with tempfile.TemporaryDirectory(prefix="plantgrowth_icons_") as tmp_str:
        tmp_dir = Path(tmp_str)
        user_data_black = tmp_dir / "edge_b"
        user_data_white = tmp_dir / "edge_w"
        black_html = tmp_dir / "sheet_black.html"
        white_html = tmp_dir / "sheet_white.html"
        black_png = tmp_dir / "sheet_black.png"
        white_png = tmp_dir / "sheet_white.png"

        black_html.write_text(build_sheet_html(specs, "#000000"), encoding="utf-8")
        white_html.write_text(build_sheet_html(specs, "#FFFFFF"), encoding="utf-8")

        capture_sheet(edge_exe, black_html, black_png, user_data_black)
        capture_sheet(edge_exe, white_html, white_png, user_data_white)

        black_img = Image.open(black_png)
        white_img = Image.open(white_png)

        if black_img.size != (SHEET_WIDTH, SHEET_HEIGHT) or white_img.size != (SHEET_WIDTH, SHEET_HEIGHT):
            raise AssertionError(
                f"Expected {SHEET_WIDTH}x{SHEET_HEIGHT} captures, got black={black_img.size}, white={white_img.size}"
            )

        for idx, (name, _) in enumerate(specs):
            col = idx % GRID_COLS
            row = idx // GRID_COLS
            box = (col * CELL_SIZE, row * CELL_SIZE, (col + 1) * CELL_SIZE, (row + 1) * CELL_SIZE)
            tile = extract_rgba_tile(black_img.crop(box), white_img.crop(box))
            cov = validate_tile(name, tile)
            out_path = icons_dir / f"{name}.png"
            tile.save(out_path, format="PNG")
            print(f"[OK] {name}.png (256x256 RGBA, coverage={cov:.2%})")

    print(f"Exported and validated {len(specs)}/45 icons to {icons_dir}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
