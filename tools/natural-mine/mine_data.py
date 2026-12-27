from pathlib import Path
import numpy as np, struct

R = Path("SkyportUnity/Assets/Resources/NaturalMine")


def mesh(name):
    with open(R / (name + ".bytes"), "rb") as f:

        def read(fmt):
            return struct.unpack(fmt, f.read(struct.calcsize(fmt)))

        def string():
            size = read("<H")[0]
            assert size <= 512
            return f.read(size).decode()

        magic, n = read("<4si")
        assert magic == b"SKM1" and 0 < n <= 64
        for _ in range(n):
            label, tex = string(), string()
            *colors, v, i = read("<6fii")
            a = np.fromfile(f, "<f4", v * 11).reshape(-1, 11)
            b = np.fromfile(f, "<i4", i).reshape(-1, 3)
            assert (
                3 <= v <= 250000
                and 3 <= i <= 750000
                and 0 <= b.min() <= b.max() < v
                and np.isfinite(a).all()
            )
            yield label, tex, colors, a, b
        assert not f.read()


m = (R / "mine-nav.bytes").read_bytes()
magic, x, z, p, w, h = struct.unpack("<4s3fii", m[:24])
assert magic == b"SKN1" and 0 < p <= 0.5 and len(m) == 24 + 2 * w * h
nav = np.frombuffer(m[24:], "<i2").reshape(h, w) * 0.001
