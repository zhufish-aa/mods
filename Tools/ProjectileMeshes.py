"""Pack the six Homeward Effekseer projectile parts for TideFX.Prism.

python -B Tools/ProjectileMeshes.py D:/Homeward/assets/vfx/Projectile
The game supplies the live heading, travel, collision path and contact event.
"""
from pathlib import Path
from struct import pack, unpack
import sys
import numpy as np
from PIL import Image

library = Path(sys.argv[1]).resolve()
source = library / "Effekseer"
out = Path(__file__).resolve().parents[1] / "Aftertides/Assets/Armory"
sys.path.insert(0, str(library / "Source"))
from Stage import Page

# FNA premultiplies the texture, then multiplies the additive pass by alpha again.
ink = Image.open(source / "Texture/Brush.png").convert("RGBA")
light = np.array(ink)
light[:, :, 3] = np.rint(np.sqrt(255. * light[:, :, 3]))
atlas = Image.new("RGBA", (ink.width * 2, ink.height))
atlas.paste(ink)
atlas.paste(Image.fromarray(light), (ink.width, 0))
atlas.save(out / "ShotBrush.png")


def read(name):
    with (source / "Model" / (name + ".efkmodel")).open("rb") as file:
        version, scale, models, count = unpack("<ifii", file.read(16))
        assert (version, scale, models) == (5, 1., 1)
        for _ in range(count):
            n, = unpack("<i", file.read(4))
            vertices = np.frombuffer(file.read(60*n), "<f4").reshape(n, 15)
            faces, = unpack("<i", file.read(4))
            indices = np.frombuffer(file.read(12*faces), "<i4")
            if "Wake" in name:
                # 9 strips, 49 samples each. Keep both ends and one pair every 6 game pixels.
                strips = vertices[:882].reshape(9, 49, 2, 15)
                assert np.allclose(strips[:, :, :, 0].mean(axis=2), np.linspace(-1.44, 0, 49), atol=1e-6)
                vertices = np.vstack((strips[:, ::2].reshape(-1, 15), vertices[882:]))
                start = np.arange(450).reshape(9, 25, 2)[:, :-1, 0, None]
                tris = start + [0, 2, 3, 0, 3, 1]
                indices = np.r_[tris.ravel(), indices[9*48*6:] - 432]
            yield vertices, indices
        assert not file.read(1)


def layer(vertices, indices, additive):
    assert len(vertices) <= 32767 and indices.min() >= 0 and indices.max() < len(vertices)
    data = np.empty((len(vertices), 6), "<i2")
    data[:, :2] = np.rint(vertices[:, :2] * [800, -800])
    # U >= 4 selects the atlas branch of Engraving.
    data[:, 2] = np.rint((4 + (vertices[:, 12] + additive) * .5) * 4096)
    data[:, 3] = np.rint(vertices[:, 13] * 4096)
    rgba = data.view("u1")[:, 8:]
    rgba[:] = vertices.view("u1")[:, 56:]
    if additive:
        rgba[:, 3] = np.rint(np.sqrt(255. * rgba[:, 3]))
    return pack("<ii", len(vertices), len(indices)) + data.tobytes() + indices.astype("<i2").tobytes()


for base in ("Gale", "Glaze"):
    for part in ("Head", "Wake", "Hit"):
        name = base + part
        frames = [layer(*a, False) + layer(*b, True)
                  for a, b in zip(read(name+"Ink"), read(name+"Light"), strict=True)]
        assert len(frames) == (17 if part == "Hit" else 24)
        (out / ("Shot_"+name+".mesh")).write_bytes(pack("<ii", -2, len(frames)) + b"".join(frames))

# The original follow-through has independent gameplay anchors. Use local marks for these.
from Plumes import ivory, clay, cloud, sky
for name, cell, tint in (("Chip", 12, ivory), ("Shell", 7, clay), ("Down", 14, cloud), ("Wind", 11, sky)):
    page = Page()
    page.card(cell, (0, 0), 1, 1, c=tint)
    vertices = np.frombuffer(page.v[0], "<f4").reshape(-1, 15)
    indices = np.frombuffer(page.tris[0], "<i4")
    (out / ("Shot_"+name+".mesh")).write_bytes(pack("<i", 1) + layer(vertices, indices, False))
