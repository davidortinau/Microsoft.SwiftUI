import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

root = Path(sys.argv[1])
attachments = [
    a for test in json.loads((root / "manifest.json").read_text())
    for a in test["attachments"]
]
previous = None
for state in ("initial", "reversed"):
    images = []
    for kind in ("plain", "dotnet"):
        attachment, = [
            a for a in attachments
            if a["suggestedHumanReadableName"].startswith(f"{kind}-gradient-{state}_")
        ]
        image = Image.open(root / attachment["exportedFileName"]).convert("RGB")
        assert image.size == (1206, 2622), "Use the documented iPhone 17 Pro simulator"
        images.append(image.crop((0, 180, 1206, 2450)))
    assert ImageChops.difference(*images).getbbox() is None, f"Gradient differs: {state}"
    assert images[0].getpixel((300, 900)) != images[0].getpixel((900, 900)), "Missing gradient fill"
    stops = images[0].crop((243, 1050, 963, 1230))
    for channel, y in enumerate((8, 36, 172)):
        pixel = stops.getpixel((360, y))
        assert pixel[channel] > max(pixel[i] for i in range(3) if i != channel), \
            f"Missing red/green/blue background stop {channel}: {pixel}"
    if previous is not None:
        assert ImageChops.difference(previous, images[0]).getbbox() is not None, "Reverse action had no effect"
    previous = images[0]
    print(f"MEASURED {state}: gradient content, 0 differing pixels")
