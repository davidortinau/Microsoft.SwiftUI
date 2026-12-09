import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
crops = []
for kind in ("plain", "next"):
    image = Image.open(root / kind / f"{kind}-hscroll-0.png").convert("RGB")
    scale = 2 if image.width >= 1800 else 1
    mask = Image.new("L", image.size)
    mask.putdata([255 if max(pixel) - min(pixel) > 80 else 0 for pixel in image.getdata()])
    bounds = mask.getbbox()
    assert bounds is not None, (kind, "no painted tiles")
    size = bounds[2] - bounds[0], bounds[3] - bounds[1]
    # 12 tiles of 60 points with 8-point spacing are 808 points wide; the 300-point frame clips them.
    assert size == (300 * scale, 40 * scale), (kind, size)
    crops.append(image.crop(bounds))
    print("PASS", kind, "horizontal content clipped to the 300-point scroll frame", size)
a, b = crops
assert ImageChops.difference(a, b).getbbox() is None, "paired scroll pixels differ"
print("PASS paired horizontal scroll pixels match")
