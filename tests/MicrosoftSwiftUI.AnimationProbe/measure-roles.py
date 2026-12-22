import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

root = Path(sys.argv[1])
attachments = [
    a for test in json.loads((root / "manifest.json").read_text())
    for a in test["attachments"]
]
for state in ("initial", "Close", "Confirm", "style"):
    images = []
    for kind in ("plain", "dotnet"):
        attachment, = [
            a for a in attachments
            if a["suggestedHumanReadableName"].startswith(f"{kind}-roles-{state}_")
        ]
        image = Image.open(root / attachment["exportedFileName"]).convert("RGB")
        assert image.size == (1206, 2622), "Use the documented iPhone 17 Pro simulator"
        images.append(image.crop((0, 180, 1206, 2450)))
    assert ImageChops.difference(*images).getbbox() is None, f"Button roles differ: {state}"
    print(f"MEASURED {state}: button-role content, 0 differing pixels")
