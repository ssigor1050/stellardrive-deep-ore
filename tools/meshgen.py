"""Builds the mod's .obj meshes from simple shapes. No dependencies, run with python3.

The game's loader flips X, so everything written here is mirrored in game; the preview does the same.
"""
import math
import os
import random

OUT = os.path.join(os.path.dirname(__file__), "..", "content", "meshes")


def _tri(a, b, c):
    return (a, b, c)


def box(sx, sy, sz, at=(0.0, 0.0, 0.0)):
    """A box of the given size, centred on `at`."""
    x, y, z = sx / 2.0, sy / 2.0, sz / 2.0
    cx, cy, cz = at
    v = [
        (cx - x, cy - y, cz - z), (cx + x, cy - y, cz - z), (cx + x, cy - y, cz + z), (cx - x, cy - y, cz + z),
        (cx - x, cy + y, cz - z), (cx + x, cy + y, cz - z), (cx + x, cy + y, cz + z), (cx - x, cy + y, cz + z),
    ]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0), (6, 7, 3, 2), (5, 6, 2, 1), (7, 4, 0, 3)]
    tris = []
    for a, b, c, d in faces:
        tris.append(_tri(v[a], v[b], v[c]))
        tris.append(_tri(v[a], v[c], v[d]))
    return tris


def cylinder(radius, height, at=(0.0, 0.0, 0.0), segments=16, top=None, axis="y"):
    """A cylinder or, when `top` differs, a cone. Sits centred on `at`."""
    top = radius if top is None else top
    cx, cy, cz = at
    bottom, upper = [], []
    for i in range(segments):
        angle = 2.0 * math.pi * i / segments
        ca, sa = math.cos(angle), math.sin(angle)
        bottom.append((radius * ca, -height / 2.0, radius * sa))
        upper.append((top * ca, height / 2.0, top * sa))
    tris = []
    for i in range(segments):
        j = (i + 1) % segments
        tris.append(_tri(bottom[i], upper[i], upper[j]))
        tris.append(_tri(bottom[i], upper[j], bottom[j]))
    if top > 0.0:
        for i in range(1, segments - 1):
            tris.append(_tri(upper[0], upper[i + 1], upper[i]))
    if radius > 0.0:
        for i in range(1, segments - 1):
            tris.append(_tri(bottom[0], bottom[i], bottom[i + 1]))
    tris = [_rotate_tri(t, axis) for t in tris]
    return [_place_tri(t, (cx, cy, cz)) for t in tris]


def _place_tri(triangle, at):
    return tuple((p[0] + at[0], p[1] + at[1], p[2] + at[2]) for p in triangle)


def _rotate_tri(triangle, axis):
    return tuple(_rotate(p, axis) for p in triangle)


def _rotate(point, axis):
    x, y, z = point
    if axis == "x":
        return (x, -z, y)
    if axis == "z":
        return (y, x, z)
    return point


def _icosahedron():
    t = (1.0 + math.sqrt(5.0)) / 2.0
    v = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0),
         (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
         (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    v = [tuple(c / math.sqrt(1.0 + t * t) for c in p) for p in v]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
         (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
         (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
         (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    return v, f


def _subdivide(v, f):
    mid, out = {}, []
    verts = list(v)

    def middle(a, b):
        key = (min(a, b), max(a, b))
        if key in mid:
            return mid[key]
        pa, pb = verts[a], verts[b]
        p = tuple((pa[i] + pb[i]) / 2.0 for i in range(3))
        length = math.sqrt(sum(c * c for c in p)) or 1.0
        verts.append(tuple(c / length for c in p))
        mid[key] = len(verts) - 1
        return mid[key]

    for a, b, c in f:
        ab, bc, ca = middle(a, b), middle(b, c), middle(c, a)
        out += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
    return verts, out


def rock(radius=0.5, seed=1, levels=1, rough=0.22, squash=1.0, at=(0.0, 0.0, 0.0)):
    """An irregular lump of stone, the same every time for the same seed."""
    v, f = _icosahedron()
    for _ in range(levels):
        v, f = _subdivide(v, f)
    rng = random.Random(seed)
    shaken = []
    for i, point in enumerate(v):
        k = 1.0 + rng.uniform(-rough, rough) * (0.6 + 0.4 * ((i * 37) % 7) / 7.0)
        shaken.append((point[0] * radius * k, point[1] * radius * k * squash, point[2] * radius * k))
    cx, cy, cz = at
    shaken = [(p[0] + cx, p[1] + cy, p[2] + cz) for p in shaken]
    return [_tri(shaken[a], shaken[b], shaken[c]) for a, b, c in f]


def heap(radius=0.5, seed=1, pieces=7):
    """A pile of small lumps, for crushed ore."""
    rng = random.Random(seed)
    tris = []
    for i in range(pieces):
        angle = rng.uniform(0.0, 2.0 * math.pi)
        reach = rng.uniform(0.0, radius * 0.7)
        size = rng.uniform(radius * 0.22, radius * 0.4)
        height = rng.uniform(0.0, radius * 0.25)
        tris += rock(size, seed + i * 13, levels=0, rough=0.3, squash=0.8,
                     at=(math.cos(angle) * reach, height + size * 0.5, math.sin(angle) * reach))
    return tris


def write(name, tris):
    """Writes one colour of one model: flat shaded, one normal per face."""
    path = os.path.join(OUT, name)
    lines = []
    normals = []
    faces = []
    index = 1
    for a, b, c in tris:
        u = [b[i] - a[i] for i in range(3)]
        w = [c[i] - a[i] for i in range(3)]
        n = (u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0])
        length = math.sqrt(sum(x * x for x in n)) or 1.0
        n = tuple(x / length for x in n)
        normals.append(n)
        faces.append((index, index + 1, index + 2, len(normals)))
        index += 3
    for a, b, c in tris:
        for point in (a, b, c):
            lines.append("v %.5f %.5f %.5f" % point)
    for n in normals:
        lines.append("vn %.5f %.5f %.5f" % n)
    for a, b, c, n in faces:
        lines.append("f %d//%d %d//%d %d//%d" % (a, n, b, n, c, n))
    with open(path, "w") as handle:
        handle.write("\n".join(lines) + "\n")
    return path, len(tris), len(tris) * 3


def build():
    os.makedirs(OUT, exist_ok=True)
    made = []

    # Ore: four different lumps, so iron, copper, bauxite and quartz are not the same rock.
    for letter, seed in (("a", 11), ("b", 27), ("c", 43), ("d", 61)):
        made.append(write("do_ore_%s.obj" % letter, rock(0.16, seed, levels=1, rough=0.28, squash=0.85, at=(0, 0.14, 0))))

    made.append(write("do_crushed.obj", heap(0.17, 5, pieces=8)))
    made.append(write("do_pellet.obj", rock(0.11, 3, levels=2, rough=0.06, squash=0.75, at=(0, 0.08, 0))))
    made.append(write("do_slag.obj", rock(0.15, 17, levels=1, rough=0.35, squash=0.45, at=(0, 0.07, 0))))

    # Crusher: body, hopper on top, one roller showing, an orange stripe.
    made.append(write("do_crusher_body.obj", box(0.9, 0.8, 0.8, (0, 0.4, 0))))
    made.append(write("do_crusher_hopper.obj", cylinder(0.28, 0.3, (0, 0.95, 0), segments=4, top=0.42)))
    made.append(write("do_spin_x_roller.obj", cylinder(0.2, 0.84, (0, 0.62, 0.42), segments=14, axis="x")))
    made.append(write("do_crusher_accent.obj", box(0.7, 0.12, 0.03, (0, 0.28, 0.41))))

    # Concentrator: base, funnel, tank, ring, side pipe.
    made.append(write("do_concentrator_body.obj", box(0.9, 0.3, 0.8, (0, 0.15, 0))))
    made.append(write("do_concentrator_funnel.obj", cylinder(0.34, 0.24, (0, 0.42, 0), segments=16, top=0.12)))
    made.append(write("do_concentrator_tank.obj", cylinder(0.34, 0.55, (0, 0.82, 0), segments=16)))
    made.append(write("do_concentrator_ring.obj", cylinder(0.36, 0.05, (0, 0.62, 0), segments=16)))
    made.append(write("do_concentrator_pipe.obj", cylinder(0.06, 0.6, (0.4, 0.45, 0), segments=8)))
    stirrer = (cylinder(0.035, 0.24, (0, 1.2, 0), segments=8)
               + box(0.36, 0.03, 0.06, (0, 1.3, 0))
               + box(0.06, 0.03, 0.36, (0, 1.3, 0)))
    made.append(write("do_spin_y_stirrer.obj", stirrer))

    # Furnace: body, door, fire, chimney, cap.
    made.append(write("do_furnace_body.obj", box(0.9, 0.9, 0.8, (0, 0.45, 0))))
    made.append(write("do_furnace_door.obj", box(0.56, 0.42, 0.04, (0, 0.35, 0.41))))
    made.append(write("do_fire_glow.obj", box(0.4, 0.26, 0.02, (0, 0.33, 0.44))))
    made.append(write("do_furnace_chimney.obj", cylinder(0.12, 0.55, (-0.25, 1.15, 0), segments=12)))
    made.append(write("do_furnace_cap.obj", cylinder(0.16, 0.06, (-0.25, 1.44, 0), segments=12)))

    # Prospector: base, mast, dish, light.
    made.append(write("do_prospector_body.obj", box(0.5, 0.24, 0.5, (0, 0.12, 0))))
    made.append(write("do_prospector_mast.obj", cylinder(0.04, 0.36, (0, 0.42, 0), segments=8)))
    made.append(write("do_prospector_dish.obj", cylinder(0.3, 0.12, (0, 0.62, 0), segments=14, top=0.12)))
    made.append(write("do_lamp_beacon.obj", rock(0.055, 9, levels=1, rough=0.05, at=(0, 0.72, 0))))

    # Extractor: base, tower, head, a turning bit, and a stripe. The three marks share the model.
    made.append(write("do_extractor_body.obj", box(0.8, 0.45, 0.8, (0, 0.225, 0))))
    made.append(write("do_extractor_tower.obj", box(0.22, 1.0, 0.22, (0, 0.95, 0))))
    made.append(write("do_extractor_head.obj", box(0.5, 0.22, 0.36, (0, 1.5, 0.06))))
    made.append(write("do_spin_y_bit.obj", cylinder(0.03, 0.5, (0, 1.12, 0.28), segments=6, top=0.11)))
    made.append(write("do_extractor_accent.obj", box(0.6, 0.1, 0.03, (0, 0.3, 0.4))))

    for path, faces, verts in made:
        print("%-34s %5d faces %6d verts" % (os.path.basename(path), faces, verts))
    print("%d meshes" % len(made))


if __name__ == "__main__":
    build()
