#!/usr/bin/env python3
"""Build the handheld telescopes, the tripod that carries them, and the clock drive.

    python3 tools/build_telescope_shapes.py

Both telescopes lie along X with the objective at +X, on one axis, so they share the hand, icon and
ground poses. Each has a saddle in the same place: that is the part the tripod's ball head holds, and
src/AstraTerra/Blocks/TripodMount.cs carries the same two points.

The tiers are told apart by silhouette before colour. Brass is a two-draw spyglass with a mahogany
grip. Precision is longer, with three draws, a dark barrel, a wide dew shield, a finder and a focus knob.
"""

import json
import math
from pathlib import Path

SHAPES = Path(__file__).resolve().parent.parent / "assets/astraterra/shapes"

AXIS_Y, AXIS_Z = 8.25, 9.75
SADDLE_X, SADDLE_FOOT_Y = 7.0, 6.8   # TripodMount.Saddle
BALL_Y = 12.0                        # TripodMount.Ball

METAL = {
    "metal": "game:block/metal/plate/brass",
    "dark": "game:block/metal/plate/blackbronze",
    "wood": "game:block/wood/debarked/walnut",
    "grip": "game:block/wood/debarked/mahogany",
    "dial": "game:block/metal/ingot/silver",
    "glass": "game:item/resource/ungraded/clearquartz",
}


def box(name, start, end, texture, origin=None, rx=0.0, rz=0.0, faces=None):
    size = [b - a for a, b in zip(start, end)]
    spans = {
        "north": (0, 1), "south": (0, 1), "east": (2, 1), "west": (2, 1), "up": (0, 2), "down": (0, 2),
    }
    element = {
        "name": name,
        "from": [round(v, 4) for v in start],
        "to": [round(v, 4) for v in end],
        "faces": {
            face: {"texture": "#" + texture, "uv": [0.0, 0.0, round(min(size[u], 16), 3), round(min(size[v], 16), 3)]}
            for face, (u, v) in spans.items() if faces is None or face in faces
        },
    }
    if rx or rz:
        element["rotationOrigin"] = [round(v, 4) for v in origin]
        if rx:
            element["rotationX"] = round(rx, 4)
        if rz:
            element["rotationZ"] = round(rz, 4)
    return element


def tube(name, x0, x1, diameter, texture, y=AXIS_Y, z=AXIS_Z):
    """A true octagon: four slabs an eighth of a turn apart, each giving two sides and the ends."""
    half, side = diameter / 2, diameter * math.tan(math.pi / 8) / 2
    slabs = []
    for i in range(4):
        inset = i * 0.004   # keeps the overlapping ends from fighting for the same plane
        slabs.append(box(f"{name}-{i}", (x0 + inset, y - half, z - side), (x1 - inset, y + half, z + side), texture,
                         origin=(x0, y, z), rx=45.0 * i, faces=("up", "down", "east", "west")))
    return slabs


def saddle(diameter):
    return [
        *tube("saddle", SADDLE_X - 0.45, SADDLE_X + 0.45, diameter, "metal"),
        box("saddle-foot", (SADDLE_X - 0.45, SADDLE_FOOT_Y, AXIS_Z - 0.4), (SADDLE_X + 0.45, AXIS_Y - 0.6, AXIS_Z + 0.4), "metal"),
    ]


def brass():
    return [
        *tube("eye-lens", 1.95, 2.1, 0.7, "glass"),
        *tube("eyecup", 2.0, 2.6, 1.3, "metal"),
        *tube("draw", 2.5, 4.8, 0.95, "metal"),
        *tube("collar", 4.6, 5.1, 1.75, "metal"),
        *tube("barrel", 5.0, 10.6, 1.5, "metal"),
        *tube("grip", 5.3, 9.9, 1.64, "grip"),
        *saddle(1.85),
        *tube("bell", 10.3, 10.8, 1.85, "metal"),
        *tube("objective-cell", 10.7, 11.85, 2.15, "metal"),
        *tube("objective", 11.75, 11.92, 1.65, "glass"),
    ]


def precision():
    finder_y = AXIS_Y + 1.62
    return [
        *tube("eye-lens", 0.75, 0.9, 0.75, "glass"),
        *tube("eyecup", 0.8, 1.45, 1.45, "dark"),
        *tube("first-draw", 1.35, 3.0, 0.8, "metal"),
        *tube("first-collar", 2.85, 3.2, 1.25, "metal"),
        *tube("second-draw", 3.1, 4.9, 1.05, "metal"),
        *tube("second-collar", 4.7, 5.2, 2.0, "metal"),
        *tube("barrel", 5.1, 11.0, 1.8, "dark"),
        *saddle(2.05),
        *tube("band", 9.6, 9.95, 2.0, "metal"),
        *tube("shoulder", 10.8, 11.2, 2.15, "metal"),
        *tube("dew-shield", 11.1, 13.1, 2.5, "metal"),
        *tube("lip", 13.0, 13.3, 2.7, "dark"),
        *tube("objective", 13.2, 13.36, 2.1, "glass"),
        box("finder-foot-rear", (6.85, AXIS_Y + 0.9, AXIS_Z - 0.15), (7.15, finder_y, AXIS_Z + 0.15), "metal"),
        box("finder-foot-front", (9.65, AXIS_Y + 0.9, AXIS_Z - 0.15), (9.95, finder_y, AXIS_Z + 0.15), "metal"),
        *tube("finder", 6.0, 10.4, 0.6, "metal", y=finder_y),
        *tube("finder-cell", 10.2, 10.75, 0.85, "metal", y=finder_y),
        *tube("finder-lens", 10.7, 10.8, 0.6, "glass", y=finder_y),
        *tube("finder-eye", 5.8, 6.1, 0.8, "dark", y=finder_y),
        box("focus-shaft", (5.75, AXIS_Y - 0.1, AXIS_Z - 1.5), (5.95, AXIS_Y + 0.1, AXIS_Z + 1.5), "metal"),
        box("focus-knob-left", (5.5, AXIS_Y - 0.35, AXIS_Z - 1.65), (6.2, AXIS_Y + 0.35, AXIS_Z - 1.3), "metal"),
        box("focus-knob-right", (5.5, AXIS_Y - 0.35, AXIS_Z + 1.3), (6.2, AXIS_Y + 0.35, AXIS_Z + 1.65), "metal"),
    ]


def tripod():
    apex = (8.0, 9.4, 8.0)
    lean = math.radians(30)
    length = apex[1] / math.cos(lean)
    parts = []
    for name, azimuth in (("north", 180), ("southeast", 60), ("southwest", -60)):
        # Straight down, tipped by two quarter-axis turns that end up at this lean and azimuth.
        x, z = math.sin(lean) * math.sin(math.radians(azimuth)), math.sin(lean) * math.cos(math.radians(azimuth))
        rz = math.asin(x)
        turn = {"origin": apex, "rz": math.degrees(rz), "rx": math.degrees(math.asin(-z / math.cos(rz)))}

        def section(part, top, bottom, width, texture):
            half = width / 2
            parts.append(box(f"{name}-{part}", (8 - half, apex[1] - bottom, 8 - half), (8 + half, apex[1] - top, 8 + half),
                             texture, **turn))

        section("socket", 0.3, 2.6, 1.15, "metal")
        section("leg", 0.4, length - 0.9, 0.9, "wood")
        section("band", length * 0.55, length * 0.55 + 0.5, 1.1, "metal")
        section("shoe", length - 1.1, length - 0.25, 1.05, "dark")
    return parts + [
        box("hub", (6.6, 8.6, 6.6), (9.4, 9.5, 9.4), "dark"),
        box("hub-plate", (6.9, 9.5, 6.9), (9.1, 9.85, 9.1), "metal"),
        box("post", (7.6, 9.85, 7.6), (8.4, 11.5, 8.4), "metal"),
        box("lock-screw", (8.4, 10.4, 7.8), (9.3, 10.8, 8.2), "dark"),
        box("ball", (7.45, BALL_Y - 0.65, 7.45), (8.55, BALL_Y + 0.05, 8.55), "dark"),
    ]


def clock_drive():
    """A drum clock with its shaft along X, centred in its block. BlockEntityDeepSkyTelescope places it."""
    at = {"y": 8.0, "z": 8.0}
    parts = [
        *tube("shaft", 6.6, 9.4, 0.9, "dark", **at),
        *tube("drum", 7.05, 8.95, 4.0, "metal", **at),
        *tube("rim-out", 6.8, 7.1, 4.4, "metal", **at),
        *tube("rim-in", 8.9, 9.2, 4.4, "metal", **at),
        *tube("dial", 6.74, 6.9, 3.6, "dial", **at),
        *tube("back", 9.1, 9.26, 3.6, "dark", **at),
        box("key-stem", (7.9, 9.9, 7.9), (8.1, 10.7, 8.1), "dark"),
        box("key", (7.85, 10.6, 7.4), (8.15, 11.2, 8.6), "metal"),
    ]
    for hour in range(12):
        # Marks round the dial, longer at the quarters.
        inner = 1.15 if hour % 3 == 0 else 1.4
        parts.append(box(f"hour-{hour}", (6.66, 8 + inner, 7.92), (6.78, 9.65, 8.08), "dark", origin=(6.7, 8, 8), rx=30.0 * hour))
    parts.append(box("hour-hand", (6.58, 7.8, 7.88), (6.7, 8.95, 8.12), "dark", origin=(6.6, 8, 8), rx=60.0))
    parts.append(box("minute-hand", (6.54, 7.7, 7.93), (6.66, 9.4, 8.07), "dark", origin=(6.6, 8, 8), rx=-60.0))
    return parts


def write(path, elements, used):
    shape = {
        "textureWidth": 16,
        "textureHeight": 16,
        "textures": {key: METAL[key] for key in used},
        "elements": elements,
    }
    (SHAPES / path).write_text(json.dumps(shape, indent=2) + "\n")
    print(f"{path}: {len(elements)} elements")


write("item/brass-telescope.json", brass(), ("metal", "grip", "glass"))
write("item/precision-telescope.json", precision(), ("metal", "dark", "glass"))
write("item/clock-drive.json", clock_drive(), ("metal", "dark", "dial"))
write("block/telescope-tripod.json", tripod(), ("metal", "dark", "wood"))
