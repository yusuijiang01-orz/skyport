"""Compare the actual deterministic mine jump WebGL fixture against a saved run.

The dark warm-pixel proxy is intentionally specific to the overhead timber
in this chamber and viewport; it is not a general occlusion detector.
Inspect the paired images as well as the numerical gate.
"""
from pathlib import Path
import argparse, json
from PIL import Image


def measure(file):
    with Image.open(file) as source:
        image = source.convert("RGB")
        assert image.size == (844, 390), image.size
        # Exclude most HUD, preserve the center and top beam strip.
        pixels = list(image.crop((150, 0, 695, 70)).getdata())
        return sum(r > g + 2 and g > b + 2 and r < 100 for r, g, b in pixels) / len(pixels)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    args = parser.parse_args()
    phases = ("rise", "swing", "contact", "land")
    rows = {}
    for phase in phases:
        file = "crawler-air-" + phase + ".png"
        rows[phase] = {"before": measure(args.before / file), "after": measure(args.after / file)}
    print(json.dumps(rows, indent=2))
    # Prior fixture has a substantial beam in both attack phases.
    for phase in ("swing", "contact"):
        assert rows[phase]["before"] > .40, (phase, "not the obstructed baseline")
        assert rows[phase]["after"] < .10, (phase, "overhead beam still fills the center strip")
    assert rows["land"]["after"] < .10, "ground framing regression"
    print("MINE_CAMERA_TIMBER_STRIP_PASS")


if __name__ == "__main__":
    main()
