import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

root = Path(sys.argv[1])
attachments = [
    a for test in json.loads((root / "manifest.json").read_text())
    for a in test["attachments"]
]
for state in ("focus", "after"):
    images = []
    for kind in ("plain", "dotnet"):
        attachment, = [
            a for a in attachments
            if a["suggestedHumanReadableName"].startswith(f"{kind}-trailing-{state}_")
        ]
        image = Image.open(root / attachment["exportedFileName"]).convert("RGB")
        assert image.size == (1206, 2622), "Use the documented iPhone 17 Pro simulator"
        images.append(image.crop((0, 1470, 1206, 1610)))
    difference = ImageChops.difference(*images)
    maximum = max(high for low, high in difference.getextrema())
    changed = sum(pixel != (0, 0, 0) for pixel in difference.getdata())
    # Glass rendering can differ by one channel level on 49 halo pixels across simulators.
    assert maximum <= 1 and changed <= 64, f"Trailing accessory differs: {state}, {changed}px, delta {maximum}"
    bounds = images[0].convert("L").point(lambda x: 255 if x < 80 else 0).getbbox()
    assert bounds is not None, "Missing X glyph"
    center = (bounds[0] + bounds[2]) / 6
    assert center > 402 * 0.8, f"X is not trailing: {center} pt"
    dotnet_bounds = images[1].convert("L").point(lambda x: 255 if x < 80 else 0).getbbox()
    assert dotnet_bounds == bounds, "X glyph bounds differ"
    print(f"MEASURED {state}: X center {center} pt; accessory {changed} differing pixels, max delta {maximum}")
