#!/usr/bin/env python3
"""Build the astrolabe's item shape, the plate's, and the engravings that go on both.

    python3 tools/build_astrolabe_shape.py

The instrument hangs in the XY plane with its face toward +Z, 16 units to a block. From back to
front: alidade, mater, plate, rete, rule, held together by one pin. It is laid out at drawing size
round (0, 0) and brought down by SCALE at the end, small enough to stand between two shelves.

The rete's sun ring and the engraved circles are the ones `AstrolabeProjection` gives, so the brass in
hand and the dial on screen are the same instrument.

The plate is a part of its own with its own texture code, `plate`. The shape carries the blank one;
`AstrolabeMeshes` swaps in the engraving nearest the latitude it was cut for. North and south share
engravings: a southern plate has the same circles, and only the letters on the rim would differ.

A plate on its own is the same disc at the same size, so it plainly fits.
"""

import json
import math
from pathlib import Path

from PIL import Image

ASSETS = Path(__file__).resolve().parent.parent / "assets/astraterra"

SCALE = 0.5
CENTRE = (8.0, 3.05, 8.0)

RIM = 6.0
PLATE = 5.0
EDGE_DECLINATION = -30.0
OBLIQUITY = 23.4392911
LATITUDE_STEP = 15
PIXELS = 32

BLANK = (132, 103, 54)
GROUND = (52, 38, 27)
SKY = (38, 66, 108)
CIRCLE = (92, 128, 172)
MERIDIAN = (128, 98, 56)
HORIZON = (240, 200, 116)

TEXTURES = {
    "metal": "game:block/metal/ingot/brass",
    "rete": "game:block/metal/ingot/gold",
    "silver": "game:block/metal/ingot/silver",
    "dark": "game:block/metal/ingot/blackbronze",
    "plate": "astraterra:item/astrolabe/plate-blank",
}

elements = []


def polar_radius(declination):
    return math.tan(math.radians((90 - declination) / 2))


EDGE = polar_radius(EDGE_DECLINATION)


def altitude_circle(altitude, latitude):
    """Centre height and radius, with 1 at the edge of the plate. See AstrolabeProjection."""
    denominator = max(math.sin(math.radians(latitude)) + math.sin(math.radians(altitude)), 0.01)
    return math.cos(math.radians(latitude)) / denominator / EDGE, math.cos(math.radians(altitude)) / denominator / EDGE


def box(name, centre, size, texture, rz=0.0, faces=None, front_uv=None):
    """A box by centre and size at drawing size, turned about its own centre. `faces` keeps only those named."""
    sizes = {
        "north": (size[0], size[1]), "south": (size[0], size[1]),
        "east": (size[2], size[1]), "west": (size[2], size[1]),
        "up": (size[0], size[2]), "down": (size[0], size[2]),
    }
    middle = [c * SCALE + o for c, o in zip(centre, CENTRE)]
    half = [s * SCALE / 2 for s in size]
    element = {
        "name": name,
        "from": [round(m - h, 4) for m, h in zip(middle, half)],
        "to": [round(m + h, 4) for m, h in zip(middle, half)],
        "rotationOrigin": [round(m, 4) for m in middle],
        "faces": {
            face: {
                "texture": "#" + texture,
                "uv": front_uv if front_uv and face == "south"
                else [0.0, 0.0, round(max(w * SCALE, 0.25), 3), round(max(h * SCALE, 0.25), 3)],
            }
            for face, (w, h) in sizes.items() if faces is None or face in faces
        },
    }
    if rz:
        element["rotationZ"] = round(rz, 4)
    elements.append(element)


def bar(name, start, end, width, z, texture):
    dx, dy = end[0] - start[0], end[1] - start[1]
    box(name, ((start[0] + end[0]) / 2, (start[1] + end[1]) / 2, (z[0] + z[1]) / 2),
        (math.hypot(dx, dy), width, z[1] - z[0]), texture, rz=math.degrees(math.atan2(dy, dx)))


def ring(name, centre, radius, width, z, texture, segments, start=0.0, sweep=360.0):
    step = sweep / segments
    length = 2 * (radius + width / 2) * math.tan(math.radians(step / 2))
    for i in range(segments):
        angle = start + step * (i + 0.5)
        x = centre[0] + radius * math.cos(math.radians(angle))
        y = centre[1] + radius * math.sin(math.radians(angle))
        box(f"{name}-{i}", (x, y, (z[0] + z[1]) / 2), (length, width, z[1] - z[0]), texture, rz=angle + 90)


def disc(name, radius, z, texture, rows, faces, mapped=False):
    """A filled circle in rows. Its stepped edge is meant to lie under a ring."""
    height = 2 * radius / rows
    for i in range(rows):
        y = radius - height * (i + 0.5)
        half = math.sqrt(max(0.0, radius ** 2 - (abs(y) - height / 2) ** 2))
        uv = None
        if mapped:
            uv = [round(8 - 8 * half / radius, 3), round(16 * i / rows, 3),
                  round(8 + 8 * half / radius, 3), round(16 * (i + 1) / rows, 3)]
        box(f"{name}-{i}", (0, y, (z[0] + z[1]) / 2), (2 * half, height, z[1] - z[0]), texture, faces=faces, front_uv=uv)


def star_pointer(name, root, tip):
    """A flame-shaped pointer: a stem from the ring to the star it marks, and a bead on the end."""
    bar(name, root, tip, 0.2, (0.52, 0.72), "rete")
    box(name + "-tip", (*tip, 0.64), (0.42, 0.42, 0.28), "silver", rz=45)


def build():
    # The body: a flat back, and the raised rim the plate sits down inside.
    disc("back", PLATE + 0.2, (-0.35, -0.05), "metal", 12, ["north"])
    ring("rim", (0, 0), (RIM + PLATE) / 2 - 0.05, RIM - PLATE + 0.1, (-0.4, 0.55), "metal", 24)
    for i in range(24):
        angle = i * 15.0
        length = 0.55 if i % 6 == 0 else 0.3
        x, y = (math.cos(math.radians(angle)) * (PLATE + 0.45), math.sin(math.radians(angle)) * (PLATE + 0.45))
        box(f"mark-{i}", (x, y, 0.56), (length, 0.12, 0.08), "dark", rz=angle, faces=["south"])

    # Its own part, seated in the body and carrying the engraving.
    disc("plate", PLATE + 0.05, (0.05, 0.25), "plate", 16, ["south"], mapped=True)

    # The pierced star map: a cross bar, the ring the sun rides on, and a pointer for each bright star.
    south, north = polar_radius(-OBLIQUITY) / EDGE * PLATE, polar_radius(OBLIQUITY) / EDGE * PLATE
    sun_ring = ((0.0, (south - north) / 2), (south + north) / 2)
    ring("sun-ring", *sun_ring, 0.36, (0.45, 0.75), "rete", 20)
    ring("outer", (0, 0), PLATE - 0.32, 0.26, (0.45, 0.7), "rete", 10, start=195, sweep=150)
    bar("cross", (-PLATE + 0.3, 0), (PLATE - 0.3, 0), 0.26, (0.46, 0.68), "rete")
    bar("spine", (0, -PLATE + 0.3), (0, sun_ring[0][1] + sun_ring[1]), 0.26, (0.46, 0.68), "rete")
    star_pointer("star-1", (2.9, 2.6), (3.75, 3.0))
    star_pointer("star-2", (-2.9, 2.5), (-3.9, 2.2))
    star_pointer("star-3", (-2.3, -3.95), (-1.7, -2.9))
    star_pointer("star-4", (2.6, -3.75), (2.1, -2.7))
    star_pointer("star-5", (-1.1, 0.1), (-1.5, 1.4))
    star_pointer("star-6", (1.2, 0.1), (1.3, -1.2))

    # The rule across the front, the alidade with its two sights across the back, and the pin.
    turn = math.radians(52)
    end = (math.cos(turn) * (RIM - 0.35), math.sin(turn) * (RIM - 0.35))
    bar("rule", (-end[0], -end[1]), end, 0.42, (0.82, 1.0), "metal")
    turn = math.radians(128)
    end = (math.cos(turn) * (RIM - 0.35), math.sin(turn) * (RIM - 0.35))
    bar("alidade", (-end[0], -end[1]), end, 0.6, (-0.62, -0.42), "metal")
    for side in (-1, 1):
        box(f"sight-{side}", (side * end[0] * 0.8, side * end[1] * 0.8, -0.95), (0.18, 0.75, 0.7), "metal", rz=128)
    box("pin", (0, 0, 0.3), (0.62, 0.62, 2.1), "dark", rz=45)
    box("pin-head", (0, 0, 1.1), (0.9, 0.9, 0.22), "metal")
    box("wedge", (0, 0, 1.26), (1.1, 0.26, 0.16), "dark", rz=52)

    # The throne, the shackle through it, and the ring it hangs from.
    box("throne", (0, RIM + 0.25, 0.08), (2.7, 0.9, 0.7), "metal")
    box("throne-top", (0, RIM + 0.85, 0.08), (1.5, 0.6, 0.6), "metal")
    ring("ring", (0, RIM + 1.95), 0.85, 0.28, (-0.06, 0.22), "metal", 10)


def build_plate():
    """The plate out of the instrument: the same face, a back, an edge, the pin hole and the locating tab."""
    disc("back", PLATE - 0.4, (-0.12, 0.0), "metal", 20, ["north"])
    disc("plate", PLATE - 0.4, (0.0, 0.12), "plate", 20, ["south"], mapped=True)
    ring("edge", (0, 0), PLATE - 0.15, 0.6, (-0.16, 0.18), "metal", 24)
    box("hole", (0, 0, 0), (0.62, 0.62, 0.32), "dark", rz=45)
    box("tab", (0, -PLATE - 0.25, 0.01), (1.0, 0.7, 0.34), "metal")


def write_shape(name, textures):
    shape = {
        "editor": {"allAngles": True},
        "textureWidth": 16,
        "textureHeight": 16,
        "textures": {code: TEXTURES[code] for code in textures},
        "elements": elements,
    }
    (ASSETS / f"shapes/item/{name}.json").write_text(json.dumps(shape, indent=2) + "\n")
    print(f"{name}: {len(elements)} elements, {max(e['to'][1] for e in elements):.2f} units tall")
    elements.clear()


def engraving(latitude):
    """One plate, or the blank when latitude is None.."""
    if latitude is None:
        return Image.new("RGB", (PIXELS, PIXELS), BLANK)
    image = Image.new("RGB", (PIXELS, PIXELS), GROUND)
    circles = [altitude_circle(a, latitude) for a in range(0, 90, 30)]
    pixel = 2 / PIXELS
    for py in range(PIXELS):
        for px in range(PIXELS):
            x, y = (px + 0.5) * pixel - 1, 1 - (py + 0.5) * pixel
            off = [math.hypot(x, y - centre) - radius for centre, radius in circles]
            colour = SKY if off[0] < 0 else GROUND
            if abs(x) < pixel / 2:
                colour = MERIDIAN
            if any(abs(o) < pixel * 0.5 for o in off[1:]):
                colour = CIRCLE
            if abs(off[0]) < pixel * 0.62:
                colour = HORIZON
            image.putpixel((px, py), colour)
    return image


if __name__ == "__main__":
    build()
    write_shape("astrolabe", TEXTURES)
    build_plate()
    write_shape("astrolabe-plate", ["metal", "dark", "plate"])
    folder = ASSETS / "textures/item/astrolabe"
    folder.mkdir(parents=True, exist_ok=True)
    engraving(None).save(folder / "plate-blank.png")
    for latitude in range(0, 91, LATITUDE_STEP):
        engraving(latitude).save(folder / f"plate-{latitude}.png")
