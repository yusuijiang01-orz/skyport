"""Offline loader, texture and swept walkable-centre boundary checks."""

from mine_data import R, mesh, np, nav, x, z, p
from PIL import Image
from pathlib import Path
import re

shader = (R / "NaturalMineLit.shader").read_text(encoding="utf8")
loader = (R.parent.parent / "Scripts/NaturalMineAsset.cs").read_text(encoding="utf8")
for key in ("_WagonLamp", "_ReliefScale", "_Relief", "_GroundMode", "_CrystalMode"):
    assert key in loader and key in shader
assert 'LoadNaturalMineProp("siding",model)' in loader
for name in ("earth", "slate"):
    for suffix in ("-detail-base", "-relief"):
        file = R / (name + suffix + ".png")
        assert Image.open(file).size == (512, 512)
        meta = Path(str(file) + ".meta").read_text(encoding="utf8")
        assert (
            "enableMipMap: 1" in meta
            and "sRGBTexture: " + str(int(suffix != "-relief")) in meta
        )
for filename in ("mine-mesh", "siding-prop", "supply-prop", "support-prop"):
    parts = list(mesh(filename))
    print(
        filename,
        len(parts),
        "groups",
        sum(len(b) for l, t, c, a, b in parts),
        "triangles",
    )
    for label, tex, c, a, b in parts:
        if tex:
            assert (R / (tex + "-base.png")).exists()
        if tex in ("slate", "earth"):
            ij = a[b[:, 1:], 6:8] - a[b[:, :1], 6:8]
            assert np.all(np.abs(np.linalg.det(ij)) > 1e-8), label
        if filename != "siding-prop":
            continue
        assert np.allclose(np.linalg.norm(a[:, 3:6], axis=1), 1, atol=0.0001)
        u, v = (a[b[:, i], :3] - a[b[:, 0], :3] for i in (1, 2))
        assert np.all((np.cross(u, v) * a[b[:, 0], 3:6]).sum(1) > 0), label
        if label == "Haul_glass":
            origin = np.array(
                re.search(r"siding.TransformPoint\(new V\((.*?)\)", loader)[1]
                .replace("f", "")
                .split(","),
                float,
            )
            assert np.allclose(origin, a[:, :3].mean(0), atol=0.002)
# The left edge is bounded by the two left corner probes in NaturalMineNav.Surface.
# Split at every probe row change; extrema occur at triangle edge intersections.
points = np.vstack([a[b, :3] for _, _, _, a, b in mesh("siding-prop")])
edges = np.vstack([points[:, [i, (i + 1) % 3], :] for i in range(3)])
lo, hi = points[:, :, 2].min(), points[:, :, 2].max()
cuts = sorted(
    [lo, hi]
    + [
        z + (j + 0.5) * p + d
        for j in range(len(nav))
        for d in (-0.23, 0.23)
        if lo < z + (j + 0.5) * p + d < hi
    ]
)
gaps = []
for start, end in zip(cuts, cuts[1:]):
    mid = (start + end) / 2
    limit = (
        max(
            x + p * np.where(nav[round((mid + d - z) / p)] > -30)[0][0]
            for d in (-0.23, 0.23)
        )
        - 0.5 * p
        + 0.23
    )
    slab = edges[
        (edges[:, :, 2].max(1) >= start) & (edges[:, :, 2].min(1) <= end)
    ].astype(float)
    if not len(slab):
        continue
    diff = slab[:, 1] - slab[:, 0]
    for plane in (start, end):
        u = np.clip(
            (plane - slab[:, 0, 2]) / np.where(diff[:, 2] == 0, 1, diff[:, 2]), 0, 1
        )
        xs = np.where(
            diff[:, 2] == 0, slab[:, :, 0].max(1), slab[:, 0, 0] + u * diff[:, 0]
        )
        gaps.append((limit - xs.max(), mid))
print("Minimum centre clearance and local z", min(gaps))
assert min(gaps)[0] > 0
