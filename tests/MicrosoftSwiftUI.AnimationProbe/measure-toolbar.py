import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

root = Path(sys.argv[1])
attachments = [
    attachment
    for test in json.loads((root / "manifest.json").read_text())
    for attachment in test["attachments"]
]
for state in ("focus", "after", "right", "done"):
    images = []
    for kind in ("plain", "dotnet"):
        attachment, = [
            a for a in attachments
            if a["suggestedHumanReadableName"].startswith(f"{kind}-toolbar-{state}_")
        ]
        image = Image.open(root / attachment["exportedFileName"]).convert("RGB")
        assert image.size == (1206, 2622), "Use the documented iPhone 17 Pro simulator"
        images.append(image.crop((0, 180 if state == "done" else 1470, 1206,
                                  2450 if state == "done" else 1610)))
    difference = ImageChops.difference(*images)
    assert difference.getbbox() is None, f"Keyboard toolbar differs after {state}"
    print(f"MEASURED {state}: keyboard toolbar, 0 differing pixels")
