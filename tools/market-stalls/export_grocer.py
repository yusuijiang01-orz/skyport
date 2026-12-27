"""Convert the two approved GLBs into SGP1. Python 3 + numpy + Pillow."""

import hashlib, io, json, struct, sys
from pathlib import Path
import numpy as np
from PIL import Image

source = Path(sys.argv[1])
res = Path(__file__).resolve().parents[2] / "SkyportUnity/Assets/Resources"
out = res / "TownLandmarks"
approved = json.loads(Path(__file__).with_name("grocer-sources.json").read_text())[
    "glb_sha256"
]
for filename, digest in approved.items():
    if hashlib.sha256((source / filename).read_bytes()).hexdigest() != digest:
        raise ValueError(f"Unexpected GLB: {filename}")


def save(name, raw, template):
    (out / name).write_bytes(raw)
    meta = (res / template).read_text()
    guid = hashlib.sha256(("grocer/" + name).encode()).hexdigest()[:32]
    meta = meta.replace(meta.splitlines()[1], "guid: " + guid).replace(
        "filterMode: 1", "filterMode: 2"
    )
    if name == "grocer-surface.png":
        meta = meta.replace("sRGBTexture: 1", "sRGBTexture: 0")
    (out / (name + ".meta")).write_text(meta, newline="\n")


# Pixel origins measured from bottom left. Opposite-edge padding keeps tiled
# cloth and timber continuous through the first four mip levels.
tiles = [
    (0, 0, 512),
    (512, 0, 512),
    (0, 512, 512),
    (512, 512, 256),
    (768, 512, 256),
    (512, 768, 256),
]
slot_tiles = [0, 0, 0, -1, -1, -1, -1, 3, 4, 5, 1, 2]
atlases = [Image.new("RGB", (1024, 1024), c) for c in ("white", (128, 128, 255))]
seen = {}


def tile(index, images):
    if index in seen:
        assert images == seen[index]
        return
    seen[index] = images
    x, y, w = tiles[index]
    albedo, norm, orm = [
        Image.open(io.BytesIO(raw))
        .convert("RGB")
        .resize((w - 32, w - 32), Image.Resampling.LANCZOS)
        for raw in images
    ]
    packed = Image.merge(
        "RGB", (norm.getchannel("R"), norm.getchannel("G"), orm.getchannel("G"))
    )
    for atlas, image in zip(atlases, (albedo, packed)):
        atlas.paste(
            Image.fromarray(
                np.pad(np.asarray(image), ((16, 16), (16, 16), (0, 0)), mode="wrap")
            ),
            (x, 1024 - y - w),
        )


def export(mode, expected):
    data = (source / f"market-grocer-{mode}.glb").read_bytes()
    magic, ver, size, length, kind = struct.unpack_from("<4sIII4s", data)
    assert (magic, ver, size, kind) == (b"glTF", 2, len(data), b"JSON")
    g = json.loads(data[20 : 20 + length])
    assert len(g["nodes"]) == 1 and set(g["nodes"][0]) == {"mesh", "name"}

    def view(i):
        b = g["bufferViews"][i]
        assert "byteStride" not in b
        o = 28 + length + b.get("byteOffset", 0)
        return data[o : o + b["byteLength"]]

    def read(i):
        a = g["accessors"][i]
        assert not a.get("byteOffset", 0)
        return np.frombuffer(
            view(a["bufferView"]),
            {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]],
        ).reshape(a["count"], -1)

    def texture(t):
        return view(g["images"][g["textures"][t["index"]]["source"]]["bufferView"])

    parts = g["meshes"][0]["primitives"]
    assert len(parts) == len(g["materials"]) == 12
    buf = io.BytesIO()
    buf.write(struct.pack("<4sII", b"SGP1", 12, expected))
    count = 0
    for k, p in enumerate(parts):
        assert p["material"] == k and p.get("mode", 4) == 4
        mat = g["materials"][k]
        mr = mat["pbrMetallicRoughness"]
        v, n, t, uv = [
            read(p["attributes"][key]).copy()
            for key in ("POSITION", "NORMAL", "TANGENT", "TEXCOORD_0")
        ]
        ix = read(p["indices"]).reshape(-1, 3)
        assert ix.max() < len(v) < 65536 and np.ptp(uv, axis=0).min() > 1e-5
        # Blender glTF maps X,Z,-Y. Restore X,Z,Y like build_market.py.
        # Mirror TBN handedness, flip the image addressing V only.
        v[:, 2] *= -1
        n[:, 2] *= -1
        t[:, 2:] *= -1
        uv[:, 1] = 1 - uv[:, 1]
        tangent = t[:, :3]
        tangent -= n * (n * tangent).sum(1, keepdims=True)
        assert np.linalg.norm(tangent, axis=1).min() > 0.01
        tangent /= np.linalg.norm(tangent, axis=1, keepdims=True)
        values = np.c_[v, n, t, uv].astype("<f4")
        assert np.isfinite(values).all()
        assert (
            np.all(np.abs(v[:, [0, 2]]) <= [1.61, 0.87])
            and -0.005 <= v[:, 1].min() <= v[:, 1].max() <= 2.75
        )
        index = slot_tiles[k]
        if index >= 0:
            tile(
                index,
                tuple(
                    map(
                        texture,
                        (
                            mr["baseColorTexture"],
                            mat["normalTexture"],
                            mr["metallicRoughnessTexture"],
                        ),
                    )
                ),
            )
        params = [
            *mr.get("baseColorFactor", [1] * 4)[:3],
            mr["metallicFactor"],
            mr.get("roughnessFactor", 1),
            mat.get("normalTexture", {}).get("scale", 1),
        ]
        buf.write(struct.pack("<iii6f", len(v), ix.size, index, *params))
        buf.write(values.tobytes())
        buf.write(ix[:, [0, 2, 1]].astype("<u2").tobytes())
        count += len(ix)
    assert count == expected
    save(f"grocer-{mode}.bytes", buf.getvalue(), "TownLandmarks/market-2.bytes.meta")
    print(mode, count, len(buf.getvalue()), hashlib.sha256(data).hexdigest())


export("near", 13338)
export("far", 6134)
for atlas, name in zip(atlases, ["albedo", "surface"]):
    buf = io.BytesIO()
    atlas.save(buf, format="PNG")
    save(f"grocer-{name}.png", buf.getvalue(), "NaturalMine/slate-detail-base.png.meta")
