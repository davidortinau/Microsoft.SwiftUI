import re
import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
images = []
for kind in ("plain", "next"):
    log = (root / kind / "app.log").read_text()
    match = re.search(r"CAPTURE (\S+) .*topInset=([0-9.]+)", log)
    assert match, (kind, "no CAPTURE line with topInset")
    assert Path(match.group(1)).parent == root / kind, (kind, "log names another folder", match.group(1))
    image = Image.open(root / kind / f"{kind}-uniform-scale-frame-0.png").convert("RGBA")
    # Captures are at 1x. Drop the title bar so active (colored) traffic lights cannot enter a mask.
    image = image.crop((0, round(float(match.group(2))), image.width, image.height))
    for name, predicate, expected in (
        ("uniform", lambda r, g, b, a: r > 180 and g < 120 and b < 130, (60, 60)),
        ("anchored", lambda r, g, b, a: b > 150 and r < 100 and g < 200, (60, 60)),
        ("x-only", lambda r, g, b, a: g > 100 and r < 150 and b < 130, (60, 40)),
        ("y-only", lambda r, g, b, a: r > 180 and g > 150 and b < 130, (40, 60)),
    ):
        mask = Image.new("L", image.size)
        # Gray chrome and title text are unsaturated; only colored square pixels count.
        mask.putdata([255 if predicate(*pixel) and max(pixel[:3]) - min(pixel[:3]) > 80 else 0
                      for pixel in image.getdata()])
        bounds = mask.getbbox()
        assert bounds is not None, (kind, name, "no painted square")
        size = bounds[2] - bounds[0], bounds[3] - bounds[1]
        assert size == expected, (kind, name, size, expected)
    if kind == "next":
        assert "GUARD rejected non-finite uniform scale" in log
    # Compare only the box around the colored squares below the title bar, so window chrome
    # and unrelated window titles do not change the result.
    saturated = Image.new("L", image.size)
    saturated.putdata([255 if max(r, g, b) - min(r, g, b) > 80 and a > 0 else 0 for r, g, b, a in image.getdata()])
    images.append(image.crop(saturated.getbbox()))
    print("PASS", kind, "uniform, anchored, and named-axis painted sizes")
a, b = images
assert a.size == b.size, ("painted square layouts differ", a.size, b.size)
assert ImageChops.difference(a, b).getextrema() == ((0, 0),) * 4, "paired scale pixels differ"
print("PASS paired square pixels match, title bar excluded")
