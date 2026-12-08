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
    for kind in ("plain", "next"):
        attachment, = [
            a for a in attachments
            if a["suggestedHumanReadableName"].startswith(f"{kind}-trailing-{state}_")
        ]
        image = Image.open(root / attachment["exportedFileName"]).convert("RGB")
        assert image.size == (1206, 2622), "Use the documented iPhone 17 Pro simulator"
        images.append(image.crop((0, 1470, 1206, 1610)))
    assert ImageChops.difference(*images).getbbox() is None, f"Trailing accessory differs: {state}"
    bounds = images[0].convert("L").point(lambda x: 255 if x < 80 else 0).getbbox()
    assert bounds is not None, "Missing X glyph"
    center = (bounds[0] + bounds[2]) / 6
    assert center > 402 * 0.8, f"X is not trailing: {center} pt"
    print(f"MEASURED {state}: X center {center} pt; accessory 0 differing pixels")
