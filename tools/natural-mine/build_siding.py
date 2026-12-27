"""Abandoned ore wagon. Blender 4.4 module, metres, Z up before SKM export."""

from mine_data import R, struct, np
import bpy, bmesh, random, math
from mathutils import Vector, Matrix
from collections import defaultdict

random.seed(410)
bpy.ops.wm.read_factory_settings(use_empty=True)
palette = {
    "Haul_oak": ("timber", (1, 0.92, 0.76), (0, 0, 0)),
    "Haul_cast": ("iron", (0.66, 0.63, 0.61), (0, 0, 0)),
    "Haul_brass": ("iron", (1.55, 1.03, 0.47), (0, 0, 0)),
    "Haul_ore": ("slate", (0.67, 0.77, 0.84), (0, 0, 0)),
    "Crystal_cyan_facet_load": ("", (0.12, 0.64, 0.93), (0, 0, 0)),
    "Haul_glass": ("", (0.97, 0.52, 0.08), (0.97, 0.43, 0.07)),
}
groups = defaultdict(lambda: [[], [], {}])
anchor = Vector((-3.815, -8.72, 0.209))
rot = Matrix.Rotation(0.15, 3, "Z") @ Matrix.Diagonal((0.86, 0.86, 0.71))
bulb = anchor + rot @ Vector((0.49, -0.54, 1.34))


def part(key, pos, size, kind="box", angle=(0, 0, 0), edge=0.008):
    bm = bmesh.new()
    if kind == "box":
        bmesh.ops.create_cube(bm, size=1)
    elif kind == "rock":
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.5)
    else:
        bmesh.ops.create_cone(
            bm,
            cap_ends=True,
            cap_tris=False,
            segments=6 if kind == "gem" else (8 if size[0] < 0.15 else 14),
            radius1=0.5,
            radius2=0.04 if kind == "gem" else 0.5,
            depth=1,
        )
    for v in bm.verts:
        for i in range(3):
            v.co[i] *= size[i] * (random.uniform(0.7, 1.25) if kind == "rock" else 1)
    if edge and (kind == "box" or size[0] > 0.15):
        bmesh.ops.bevel(
            bm,
            geom=list(bm.edges),
            offset=edge,
            segments=1,
            affect="EDGES",
            clamp_overlap=True,
        )
    bmesh.ops.triangulate(bm, faces=list(bm.faces))
    bm.normal_update()
    from mathutils import Euler

    r = Euler(angle).to_matrix()
    verts, ids, index = groups[list(palette)[key]]
    for face in bm.faces:
        if face.calc_area() < 1e-10:
            continue
        normal = (rot.inverted().transposed() @ r @ face.normal).normalized()
        axis = max(range(3), key=lambda k: abs(face.normal[k]))
        for v in reversed(list(face.verts)):
            point = anchor + rot @ (Vector(pos) + r @ v.co)
            uv = [v.co[i] for i in range(3) if i != axis]
            lamp = bulb - point
            keylight = max(0, normal.dot(Vector((0.72, -0.36, 0.59))))
            ao = 0.62 + 0.38 * min(1, max(0, (point.z - 0.13) * 1.5))
            baked = ao * (
                np.array([0.42, 0.52, 0.69]) * (0.56 + 0.62 * keylight)
                + np.array([1, 0.53, 0.18])
                * (0.26 + 0.75 * max(0, normal.dot(lamp.normalized())))
                / (1 + lamp.length_squared * 3)
            )
            row = tuple(
                round(float(k), 5)
                for k in (
                    point.x,
                    point.z,
                    point.y,
                    normal.x,
                    normal.z,
                    normal.y,
                    uv[0] + pos[1],
                    uv[1] * 2 + pos[2],
                    *baked,
                )
            )
            if row not in index:
                index[row] = len(verts)
                verts.append(row)
            ids.append(index[row])
    bm.free()


# The pinch point leaves the near wheels inside the bent rail. Rest the
# flanges on a salvaged crib beam with two short stops on the sleepers.
part(0, (0.432, 0, -0.156), (0.16, 1.33, 0.28), edge=0.012)
for end in (-1, 1):
    part(
        0, (0.433, end * 0.577, 0.044), (0.137, 0.113, 0.14), angle=(-end * 0.24, 0, 0)
    )
# Flanged wheels, recessed hubs, iron axles, oak undercarriage.
for y in (-0.395, 0.395):
    part(1, (0, y, 0.18), (0.095, 0.095, 1.01), "round", (0, math.pi / 2, 0))
    for s in (-1, 1):
        for x, d, w, k in (
            (0.442, 0.395, 0.022, 1),
            (0.48, 0.36, 0.065, 1),
            (0.516, 0.24, 0.016, 2),
            (0.538, 0.112, 0.045, 1),
        ):
            part(k, (s * x, y, 0.18), (d, d, w), "round", (0, math.pi / 2, 0), 0.004)
part(0, (0, 0, 0.407), (0.97, 1.27, 0.115))
for s in (-1, 1):
    part(1, (s * 0.39, 0, 0.332), (0.098, 1.32, 0.094))
    for j in range(4):
        h = 0.537 + j * 0.164
        part(
            0,
            (s * (0.385 + j * 0.028), 0, h),
            (0.058, 1.19, 0.158),
            angle=(0, s * 0.17, 0),
        )
        part(0, (0, s * 0.615, h), (0.83 + j * 0.055, 0.055, 0.158))
    for y in (-0.533, 0.24, 0.533):
        part(1, (s * 0.462, y, 0.785), (0.032, 0.068, 0.69), angle=(0, s * 0.17, 0))
        for j in (0, 2, 3):
            part(
                2,
                (s * (0.445 + j * 0.028), y, 0.537 + j * 0.164),
                (0.045, 0.045, 0.021),
                "round",
                (0, math.pi / 2, 0),
                0.003,
            )
    part(1, (s * 0.5, 0, 1.13), (0.078, 1.365, 0.063))
    part(1, (0, s * 0.644, 1.13), (0.94, 0.073, 0.063))
    part(2, (0, s * 0.645, 0.421), (0.35, 0.055, 0.082))
for _ in range(30):
    x = random.uniform(-0.37, 0.37)
    y = random.uniform(-0.5, 0.5)
    part(3, (x, y, 1.19 - 0.32 * (x * x + y * y)), (0.33, 0.31, 0.27), "rock", edge=0)
for _ in range(14):
    x = random.uniform(0.13, 0.31)
    y = random.uniform(-0.38, 0.38)
    part(
        4,
        (x, y, 1.34),
        (0.14, 0.16, random.uniform(0.41, 0.81)),
        "gem",
        (y * 1.2, abs(x), x),
        0,
    )
part(5, (0.49, -0.54, 1.34), (0.137, 0.137, 0.245), "round")
for h, d in [(1.19, 0.19), (1.48, 0.19), (1.52, 0.097)]:
    part(2, (0.49, -0.54, h), (d, d, 0.053), "round")
for i in range(4):
    part(
        1,
        (0.49 + 0.076 * math.cos(i * 1.57), -0.54 + 0.076 * math.sin(i * 1.57), 1.34),
        (0.014, 0.014, 0.27),
        edge=0,
    )
with open(R / "siding-prop.bytes", "wb") as f:
    f.write(struct.pack("<4si", b"SKM1", len(groups)))
    for label, (verts, ids, _) in groups.items():
        tex, tint, em = palette[label]
        for s in (label, tex):
            f.write(struct.pack("<H", len(s)) + s.encode())
        f.write(struct.pack("<6fii", *tint, *em, len(verts), len(ids)))
        f.write(np.array(verts, "<f4").tobytes())
        f.write(np.array(ids, "<i4").tobytes())
        print(label, len(verts), len(ids) // 3)
print("lamp", bulb)
