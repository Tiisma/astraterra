#!/usr/bin/env python3
"""Paint what each telescope looks like from the eye end: its lens, and the eyepiece around it.

    python3 tools/generate_scope_overlays.py

Radii are shares of half the image. TelescopeAperture.Radius puts the edge of the field at 0.90, so
the eyepiece is painted outside that and nothing opaque may come inside it. The lens itself is only
ever a tint: stars are drawn additively and a few percent of grey over them is enough to lose faint
ones, so everything on the glass keeps to its outer third and leaves the middle clear.
"""

from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

OUTPUT = Path(__file__).resolve().parent.parent / "assets/astraterra/textures/gui"
SIZE = 1280
FIELD_EDGE = 0.90

y, x = (np.mgrid[:SIZE, :SIZE] + 0.5) / (SIZE / 2) - 1
R = np.hypot(x, y)
ANGLE = np.arctan2(-y, x)
PIXEL = 2 / SIZE


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def line(distance, width):
    """Coverage of a stroke `width` pixels wide, antialiased."""
    return np.clip((width / 2 + 0.5) - np.abs(distance) / PIXEL, 0, 1)


class Canvas:
    """Straight-alpha compositing, which is what the interface pass blends with."""

    def __init__(self):
        self.rgb = np.zeros((SIZE, SIZE, 3))
        self.alpha = np.zeros((SIZE, SIZE))

    def over(self, color, alpha):
        alpha = np.clip(alpha, 0, 1)
        color = np.broadcast_to(np.asarray(color, float), self.rgb.shape)
        out = alpha + self.alpha * (1 - alpha)
        mixed = color * alpha[..., None] + self.rgb * (self.alpha * (1 - alpha))[..., None]
        self.rgb = np.where(out[..., None] > 0, mixed / np.maximum(out, 1e-9)[..., None], color)
        self.alpha = out

    def save(self, name):
        outside = np.clip((R - 0.996) / PIXEL + 0.5, 0, 1)   # the glass has no business past the metal
        rgba = np.dstack([self.rgb, self.alpha * (1 - outside) * 255]).round().clip(0, 255).astype(np.uint8)
        Image.fromarray(rgba, "RGBA").save(OUTPUT / name, optimize=True)
        print(name, (OUTPUT / name).stat().st_size // 1024, "KiB")


def lens(canvas, coating, fringe, vignette):
    """The falloff, coating and colour error of a round piece of glass seen at its rim."""
    canvas.over((0, 0, 0), vignette * smooth(0.62, FIELD_EDGE, R) ** 1.6)
    # A coating reflects as two opposed crescents, not as an even wash.
    crescent = smooth(0.70, 0.88, R) * (0.35 + 0.65 * np.cos(ANGLE - np.radians(125)) ** 4)
    canvas.over(coating, 0.11 * crescent)
    canvas.over((225, 90, 50), fringe * np.exp(-(((R - 0.884) / 0.006) ** 2)))
    canvas.over((80, 130, 235), fringe * np.exp(-(((R - 0.872) / 0.006) ** 2)))


def wear(canvas, seed, scratches, specks):
    """Hairlines and dust on plain glass, soft-edged and kept out of the middle of the view."""
    rng = np.random.default_rng(seed)
    marks = np.zeros_like(R)
    for _ in range(scratches):
        radius, at = rng.uniform(0.60, 0.84), rng.uniform(-np.pi, np.pi)
        bend, half = rng.uniform(0.35, 1.2), rng.uniform(0.05, 0.13)
        cx, cy = radius * np.cos(at), -radius * np.sin(at)
        turn = rng.uniform(0, np.pi)
        along = (x - cx) * np.cos(turn) + (y - cy) * np.sin(turn)
        across = -(x - cx) * np.sin(turn) + (y - cy) * np.cos(turn) - bend * along**2
        marks = np.maximum(marks, line(across, 1.0) * (1 - smooth(half * 0.3, half, np.abs(along))) * rng.uniform(0.10, 0.22))
    for _ in range(specks):
        radius, at = rng.uniform(0.52, 0.87), rng.uniform(-np.pi, np.pi)
        size = rng.uniform(0.002, 0.006)
        gap = np.hypot(x - radius * np.cos(at), y + radius * np.sin(at))
        marks = np.maximum(marks, np.exp(-((gap / size) ** 2)) * rng.uniform(0.08, 0.2))
    canvas.over((214, 206, 188), marks)


def brushed(seed):
    """Lathe marks: fine rings that waver slightly round the turn."""
    rng = np.random.default_rng(seed)
    rings = np.repeat(rng.normal(0, 1, (1, 400)), 720, axis=0) + rng.normal(0, 0.6, (720, 400))
    picture = Image.fromarray((rings * 28 + 128).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8))
    table = np.asarray(picture, float) / 128 - 1
    turn = ((ANGLE + np.pi) / (2 * np.pi) * 719).astype(int).clip(0, 719)
    return table[turn, ((R - 0.88) / 0.13 * 399).astype(int).clip(0, 399)]


GRAIN = brushed(7)


def ring(canvas, inner, outer, color, bevel, gloss=1.0):
    """One turned metal ring. `bevel` is +1 for a raised round edge and -1 for a groove."""
    across = np.clip((R - inner) / (outer - inner), 0, 1) * 2 - 1
    # Light from the upper left. The slope across the ring decides which side of it catches.
    facing = np.cos(ANGLE - np.radians(125))
    shade = 0.50 + 0.38 * bevel * across * facing + 0.14 * (1 - across**2)
    # Polished metal wraps the room round itself as pairs of streaks.
    streak = np.cos(2 * (ANGLE - np.radians(125))) ** 8 * (0.6 + 0.4 * facing)
    shade = shade * (1 + 0.10 * GRAIN) + 0.22 * gloss * streak * (1 - across**2)
    metal = np.asarray(color, float) * shade[..., None] * 1.55 + 60 * gloss * (np.maximum(shade - 0.72, 0) ** 1.2)[..., None]
    edge = np.clip((R - inner) / PIXEL + 0.5, 0, 1) * np.clip((outer - R) / PIXEL + 0.5, 0, 1)
    canvas.over(metal.clip(0, 255), edge)


def groove(canvas, radius, width=2.0, alpha=0.75):
    canvas.over((8, 6, 4), alpha * line(R - radius, width))


def notches(canvas, count, inner, outer, width, color, alpha, skip=None):
    """Marks cut across a ring at even turns."""
    step = 2 * np.pi / count
    index = np.round(ANGLE / step)
    away = (ANGLE - index * step) * R
    mark = line(away, width) * (R > inner) * (R < outer)
    if skip:
        mark = mark * (np.mod(index, skip) != 0)
    canvas.over(color, alpha * mark)


def barrel_shadow(canvas):
    """The inside of the tube, just before the metal: a soft step rather than a cut edge."""
    canvas.over((0, 0, 0), smooth(0.868, 0.892, R) * (R < 1.0))


def brass():
    canvas = Canvas()
    lens(canvas, (255, 214, 150), fringe=0.20, vignette=0.60)
    wear(canvas, seed=11, scratches=7, specks=46)
    barrel_shadow(canvas)
    ring(canvas, 0.892, 0.912, (120, 88, 40), -1, 0.4)
    ring(canvas, 0.912, 0.972, (176, 134, 62), 1)
    ring(canvas, 0.972, 0.996, (140, 102, 46), 1, 0.7)
    groove(canvas, 0.912)
    groove(canvas, 0.972)
    groove(canvas, 0.940, 1.2, 0.35)
    canvas.save("telescope-scope.png")


def precision():
    canvas = Canvas()
    lens(canvas, (150, 225, 190), fringe=0.10, vignette=0.45)
    etched = (222, 190, 120)
    # The cross stops short of the middle so it never covers what it is pointing at.
    for along, across in ((x, y), (y, x)):
        reach = np.abs(along)
        canvas.over(etched, 0.42 * line(across, 1.2) * smooth(0.055, 0.075, reach) * (1 - smooth(0.80, 0.86, reach)))
        for i in range(1, 9):
            tall = 0.018 if i % 2 == 0 else 0.010
            canvas.over(etched, 0.42 * line(reach - i * 0.1, 1.2) * (np.abs(across) < tall))
    canvas.over(etched, 0.38 * line(R - 0.055, 1.2))
    barrel_shadow(canvas)
    ring(canvas, 0.892, 0.908, (186, 144, 70), 1)
    ring(canvas, 0.908, 0.968, (62, 54, 48), 1, 0.45)
    ring(canvas, 0.968, 0.996, (176, 134, 62), 1)
    notches(canvas, 72, 0.918, 0.932, 1.6, (206, 170, 98), 0.75, skip=6)
    notches(canvas, 12, 0.918, 0.946, 2.6, (226, 188, 108), 0.9)
    groove(canvas, 0.908)
    groove(canvas, 0.968)
    canvas.save("telescope-scope-precision.png")


def deep_sky():
    canvas = Canvas()
    lens(canvas, (140, 170, 255), fringe=0.05, vignette=0.35)
    # Lit red so it can be seen without spoiling a dark-adapted eye, and only a hint at the middle.
    lamp = (214, 58, 40)
    for along, across in ((x, y), (y, x)):
        reach = np.abs(along)
        canvas.over(lamp, 0.55 * line(across, 1.8) * smooth(0.70, 0.74, reach) * (R < 0.89))
    canvas.over(lamp, 0.30 * line(R - 0.10, 1.2) * (np.abs(np.sin(2 * ANGLE)) > 0.75))
    barrel_shadow(canvas)
    ring(canvas, 0.892, 0.934, (50, 46, 46), -1, 0.35)
    ring(canvas, 0.934, 0.950, (186, 144, 70), 1)
    ring(canvas, 0.950, 0.996, (56, 50, 48), 1, 0.4)
    notches(canvas, 120, 0.956, 0.992, 3.2, (10, 8, 8), 0.6)   # knurling for a gloved hand
    groove(canvas, 0.934)
    groove(canvas, 0.950)
    canvas.save("telescope-scope-deepsky.png")


brass()
precision()
deep_sky()
