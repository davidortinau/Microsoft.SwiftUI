import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
images = []
for kind in ("plain", "next"):
    image = Image.open(root / kind / f"{kind}-uniform-scale-frame-0.png").convert("RGBA")
    for name, predicate, expected in (
        ("uniform", lambda r, g, b, a: r > 180 and g < 120 and b < 130, (60, 60)),
        ("anchored", lambda r, g, b, a: b > 150 and r < 100 and g < 200, (60, 60)),
        ("x-only", lambda r, g, b, a: g > 100 and r < 150 and b < 130, (60, 40)),
        ("y-only", lambda r, g, b, a: r > 180 and g > 150 and b < 130, (40, 60)),
    ):
        mask = Image.new("L", image.size)
        mask.putdata([255 if predicate(*pixel) else 0 for pixel in image.getdata()])
        bounds = mask.getbbox()
        assert bounds is not None, (kind, name, "no painted square")
        size = bounds[2] - bounds[0], bounds[3] - bounds[1]
        assert size == expected, (kind, name, size, expected)
    if kind == "next":
        assert "GUARD rejected non-finite uniform scale" in (root / kind / "app.log").read_text()
    images.append(image)
    print("PASS", kind, "uniform, anchored, and named-axis painted sizes")
a, b = images
assert a.size == b.size
assert ImageChops.difference(a, b).getextrema() == ((0, 0),) * 4, "paired scale pixels differ"
