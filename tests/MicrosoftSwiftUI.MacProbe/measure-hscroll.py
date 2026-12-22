import re
import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
crops = []
for kind in ("plain", "dotnet"):
    image = Image.open(root / kind / f"{kind}-hscroll-0.png").convert("RGB")
    # Backing scale: capture pixel width divided by the logged view width in points.
    capture = next(line for line in (root / kind / "app.log").read_text().splitlines()
                   if line.startswith("CAPTURE") and f"{kind}-hscroll-0.png" in line)
    width = float(re.findall(r"[0-9.]+", capture.split("bounds=", 1)[1])[2])
    scale = image.width / width
    assert scale == int(scale), (kind, image.width, width)
    scale = int(scale)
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
