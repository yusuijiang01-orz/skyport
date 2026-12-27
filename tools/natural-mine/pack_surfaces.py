"""Run from project root with the six CC0 downloads in .mine-work."""

from mine_data import R, Path, np
from PIL import Image
import hashlib

for row in (
    Path(__file__).with_name("cc0-sha256.txt").read_text(encoding="utf8").splitlines()
):
    digest, filename = row.split()
    if (
        hashlib.sha256((Path(".mine-work") / filename).read_bytes()).hexdigest()
        != digest
    ):
        raise ValueError("Unexpected source: " + filename)

for dest, src, tint in [
    ("slate", "rock_face_03", [130, 132, 134]),
    ("earth", "gravelly_sand", [143, 132, 118]),
]:

    def read(channel):
        path = Path(".mine-work") / f"{src}_{channel}_1k.jpg"
        print(hashlib.sha256(path.read_bytes()).hexdigest(), path.name)
        return np.asarray(
            Image.open(path).resize((512, 512), Image.Resampling.LANCZOS), float
        )

    def save(name, data):
        Image.fromarray(np.clip(data + 0.5, 0, 255).astype("uint8")).save(
            R / (dest + name + ".png")
        )

    rgb = read("diff")
    # Keep iron staining but bring the two scan palettes into the same light.
    delta = rgb - rgb.mean((0, 1))
    save("-detail-base", tint + 0.47 * delta + 0.78 * delta.mean(2, keepdims=True))
    xy = read("nor_gl")[:, :, :2]
    rough = read("rough")
    save("-relief", np.dstack((xy, 155 + 1.65 * (rough - rough.mean()))))
    meta = (R / (dest + "-detail-base.png.meta")).read_text()
    guid = hashlib.sha256(("Skyport/" + dest + "-relief").encode()).hexdigest()[:32]
    meta = meta.replace(meta.splitlines()[1], "guid: " + guid).replace(
        "sRGBTexture: 1", "sRGBTexture: 0"
    )
    (R / (dest + "-relief.png.meta")).write_text(meta, encoding="utf8", newline="\n")
