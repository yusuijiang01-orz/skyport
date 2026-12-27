"""Check committed SGP1 and shared atlas without either GLB or Unity."""

from pathlib import Path
import struct
import numpy as np
from PIL import Image

root = (
    Path(__file__).resolve().parents[2] / "SkyportUnity/Assets/Resources/TownLandmarks"
)
for name, srgb in (("albedo", 1), ("surface", 0)):
    path = root / f"grocer-{name}.png"
    meta = Path(str(path) + ".meta").read_text()
    assert (
        f"sRGBTexture: {srgb}" in meta
        and "enableMipMap: 1" in meta
        and "isReadable: 0" in meta
    )
    img = Image.open(path)
    assert img.size == (1024, 1024)
    for x, y, w in (
        (0, 0, 512),
        (512, 0, 512),
        (0, 512, 512),
        (512, 512, 256),
        (768, 512, 256),
        (512, 768, 256),
    ):
        patch = np.asarray(img)[1024 - y - w + 16 : 1024 - y - 16, x + 16 : x + w - 16]
        assert np.all(patch.std((0, 1)) > 0.05)
    print("PASS", name, "6 atlas regions", path.stat().st_size, "bytes")
for mode, triangles, total in (("near", 13338, 13589), ("far", 6134, 8379)):
    raw = (root / f"grocer-{mode}.bytes").read_bytes()
    assert struct.unpack_from("<4sII", raw) == (b"SGP1", 12, triangles)
    offset = 12
    points = []
    count = 0
    for tile in [0, 0, 0, -1, -1, -1, -1, 3, 4, 5, 1, 2]:
        nv, ni, index, *params = struct.unpack_from("<iii6f", raw, offset)
        assert index == tile and 0 < nv <= 65535 and ni > 0 and ni % 3 == 0
        assert all(0 <= v <= 1 for v in params)
        offset += 36
        a = np.frombuffer(raw, "<f4", nv * 12, offset=offset).reshape(nv, 12)
        offset += nv * 48
        b = np.frombuffer(raw, "<u2", ni, offset=offset)
        offset += ni * 2
        assert b.max() < nv and np.isfinite(a).all()
        assert np.allclose(np.linalg.norm(a[:, 3:6], axis=1), 1, atol=0.001)
        assert np.allclose(np.linalg.norm(a[:, 6:9], axis=1), 1, atol=0.001)
        assert np.max(abs((a[:, 3:6] * a[:, 6:9]).sum(1))) < 0.001
        assert np.all(abs(a[:, 9]) == 1) and np.min(np.ptp(a[:, 10:], axis=0)) > 1e-5
        count += ni // 3
        points.append(a[:, :3])
    xyz = np.vstack(points)
    assert len(xyz) == total and count == triangles and offset == len(raw)
    assert np.all(xyz.min(0) >= [-1.61, -0.005, -0.87]) and np.all(
        xyz.max(0) <= [1.61, 2.75, 0.87]
    )
    print("PASS", mode, len(xyz), count, xyz.min(0), xyz.max(0))
