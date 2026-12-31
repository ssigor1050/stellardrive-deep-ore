"""Renders the mod's meshes to PNG and to text, so shapes can be checked without the game.

Usage: python3 tools/preview.py [--ascii]
"""
import math
import os
import struct
import sys
import zlib

ROOT = os.path.join(os.path.dirname(__file__), "..")
MESHES = os.path.join(ROOT, "content", "meshes")
OUT = os.path.join(ROOT, "docs", "previews")

DARK = (0.30, 0.30, 0.32)
MID = (0.62, 0.62, 0.64)
LIGHT = (0.86, 0.86, 0.86)
ACCENT = (1.00, 0.54, 0.24)
FIRE = (1.00, 0.72, 0.25)
YELLOW = (1.00, 0.89, 0.25)
IRON = (0.55, 0.55, 0.58)
COPPER = (0.72, 0.42, 0.22)
BAUXITE = (0.62, 0.45, 0.35)
QUARTZ = (0.85, 0.86, 0.90)
SLAG = (0.32, 0.30, 0.28)


def load(name):
    """Reads one .obj and mirrors X, the way the game's loader does."""
    tris = []
    verts, normals = [], []
    with open(os.path.join(MESHES, name)) as handle:
        for line in handle:
            parts = line.split()
            if not parts:
                continue
            if parts[0] == "v":
                x, y, z = (float(c) for c in parts[1:4])
                verts.append((-x, y, z))
            elif parts[0] == "vn":
                x, y, z = (float(c) for c in parts[1:4])
                normals.append((-x, y, z))
            elif parts[0] == "f":
                face = []
                for token in parts[1:]:
                    bits = token.split("/")
                    vi = int(bits[0]) - 1
                    ni = int(bits[2]) - 1 if len(bits) > 2 and bits[2] else None
                    face.append((verts[vi], normals[ni] if ni is not None else None))
                for i in range(1, len(face) - 1):
                    tris.append((face[0], face[i], face[i + 1]))
    return tris


def normalize(a, b, c):
    u = [b[i] - a[i] for i in range(3)]
    w = [c[i] - a[i] for i in range(3)]
    n = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
    length = math.sqrt(sum(x * x for x in n)) or 1.0
    return tuple(x / length for x in n)


def render(scene, width=420, height=260, scale=170.0):
    """scene: list of (file, colour, shift_x, shift_y). Orthographic, flat shaded, z-buffered."""
    pixels = [[(0.09, 0.10, 0.12) for _ in range(width)] for _ in range(height)]
    depth = [[-1e9] * width for _ in range(height)]
    light = (0.42, 0.78, 0.46)
    light_len = math.sqrt(sum(c * c for c in light))
    light = tuple(c / light_len for c in light)

    azimuth = math.radians(-35.0)
    elevation = math.radians(18.0)
    ca, sa = math.cos(azimuth), math.sin(azimuth)
    ce, se = math.cos(elevation), math.sin(elevation)

    def project(point):
        x, y, z = point
        rx = x * ca - z * sa
        rz = x * sa + z * ca
        ry = y * ce - rz * se
        rd = y * se + rz * ce
        return (width / 2.0 + rx * scale, height * 0.62 - ry * scale, rd)

    for name, colour, sx, sy in scene:
        for (pa, na), (pb, nb), (pc, nc) in load(name):
            pa = (pa[0] + sx, pa[1] + sy, pa[2])
            pb = (pb[0] + sx, pb[1] + sy, pb[2])
            pc = (pc[0] + sx, pc[1] + sy, pc[2])
            n = na or normalize(pa, pb, pc)
            shade = max(0.0, sum(n[i] * light[i] for i in range(3)))
            tone = 0.28 + 0.72 * shade
            rgb = tuple(min(1.0, c * tone) for c in colour)
            a, b, c = project(pa), project(pb), project(pc)
            min_x = max(0, int(min(a[0], b[0], c[0])))
            max_x = min(width - 1, int(max(a[0], b[0], c[0])) + 1)
            min_y = max(0, int(min(a[1], b[1], c[1])))
            max_y = min(height - 1, int(max(a[1], b[1], c[1])) + 1)
            area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
            if abs(area) < 1e-6:
                continue
            for py in range(min_y, max_y + 1):
                for px in range(min_x, max_x + 1):
                    w0 = ((b[0] - px) * (c[1] - py) - (c[0] - px) * (b[1] - py)) / area
                    w1 = ((c[0] - px) * (a[1] - py) - (a[0] - px) * (c[1] - py)) / area
                    w2 = 1.0 - w0 - w1
                    if w0 < -0.002 or w1 < -0.002 or w2 < -0.002:
                        continue
                    d = w0 * a[2] + w1 * b[2] + w2 * c[2]
                    if d <= depth[py][px]:
                        continue
                    depth[py][px] = d
                    pixels[py][px] = rgb
    return pixels


def png(pixels, path):
    height, width = len(pixels), len(pixels[0])
    raw = bytearray()
    for row in pixels:
        raw.append(0)
        for r, g, b in row:
            raw += bytes((int(r * 255), int(g * 255), int(b * 255)))

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    header = struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)
    with open(path, "wb") as handle:
        handle.write(b"\x89PNG\r\n\x1a\n")
        handle.write(chunk(b"IHDR", header))
        handle.write(chunk(b"IDAT", zlib.compress(bytes(raw), 9)))
        handle.write(chunk(b"IEND", b""))


def ascii_art(pixels, columns=64):
    ramp = " .:-=+*#%@"
    height, width = len(pixels), len(pixels[0])
    rows = int(columns * height / width * 0.5)
    out = []
    for r in range(rows):
        line = []
        for c in range(columns):
            x0, x1 = int(c * width / columns), int((c + 1) * width / columns)
            y0, y1 = int(r * height / rows), int((r + 1) * height / rows)
            total = 0.0
            count = 0
            for y in range(y0, y1):
                for x in range(x0, x1):
                    p = pixels[y][x]
                    total += (p[0] + p[1] + p[2]) / 3.0
                    count += 1
            value = total / max(1, count)
            line.append(ramp[min(len(ramp) - 1, int(value * len(ramp) * 1.35))])
        out.append("".join(line))
    return "\n".join(out)


ITEMS = [
    ("do_ore_a.obj", IRON, -0.55, 0.0),
    ("do_ore_b.obj", COPPER, -0.28, 0.0),
    ("do_ore_c.obj", BAUXITE, 0.0, 0.0),
    ("do_ore_d.obj", QUARTZ, 0.28, 0.0),
    ("do_crushed.obj", IRON, 0.62, 0.0),
    ("do_pellet.obj", IRON, 0.92, 0.0),
    ("do_slag.obj", SLAG, 1.20, 0.0),
]

PARTS = {
    "crusher": [
        ("do_crusher_body.obj", DARK, 0, 0),
        ("do_crusher_hopper.obj", LIGHT, 0, 0),
        ("do_spin_x_roller.obj", MID, 0, 0),
        ("do_crusher_accent.obj", ACCENT, 0, 0),
    ],
    "concentrator": [
        ("do_concentrator_body.obj", DARK, 0, 0),
        ("do_concentrator_funnel.obj", MID, 0, 0),
        ("do_concentrator_tank.obj", LIGHT, 0, 0),
        ("do_concentrator_ring.obj", ACCENT, 0, 0),
        ("do_concentrator_pipe.obj", MID, 0, 0),
        ("do_spin_y_stirrer.obj", ACCENT, 0, 0),
    ],
    "furnace": [
        ("do_furnace_body.obj", DARK, 0, 0),
        ("do_furnace_door.obj", LIGHT, 0, 0),
        ("do_fire_glow.obj", FIRE, 0, 0),
        ("do_furnace_chimney.obj", MID, 0, 0),
        ("do_furnace_cap.obj", DARK, 0, 0),
    ],
    "prospector": [
        ("do_prospector_body.obj", DARK, 0, 0),
        ("do_prospector_mast.obj", MID, 0, 0),
        ("do_prospector_dish.obj", LIGHT, 0, 0),
        ("do_lamp_beacon.obj", ACCENT, 0, 0),
    ],
    "extractor": [
        ("do_extractor_body.obj", DARK, 0, 0),
        ("do_extractor_tower.obj", MID, 0, 0),
        ("do_extractor_head.obj", LIGHT, 0, 0),
        ("do_spin_y_bit.obj", MID, 0, 0),
        ("do_extractor_accent.obj", YELLOW, 0, 0),
    ],
}


SCALES = {"extractor": 105.0}


def main():
    os.makedirs(OUT, exist_ok=True)
    show = "--ascii" in sys.argv

    pixels = render(ITEMS, 460, 200, scale=200.0)
    png(pixels, os.path.join(OUT, "items.png"))
    if show:
        print("items (ore x4, crushed, pellet, slag)")
        print(ascii_art(pixels))

    for name, scene in PARTS.items():
        pixels = render(scene, 360, 320, scale=SCALES.get(name, 190.0))
        png(pixels, os.path.join(OUT, "%s.png" % name))
        if show:
            print()
            print(name)
            print(ascii_art(pixels, 56))
    print()
    print("wrote", len(PARTS) + 1, "previews to docs/previews")


if __name__ == "__main__":
    main()
