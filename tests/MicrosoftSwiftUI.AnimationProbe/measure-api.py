import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

root = Path(sys.argv[1])
attachments = [
    a for test in json.loads((root / "manifest.json").read_text())
    for a in test["attachments"]
]
for state in ("press-hold", "sheet-red", "sheet-blue", "transition-shown"):
    images = []
    for kind in ("plain", "dotnet"):
        attachment, = [
            a for a in attachments
            if a["suggestedHumanReadableName"].startswith(f"{kind}-{state}_")
        ]
        image = Image.open(root / attachment["exportedFileName"]).convert("RGB")
        assert image.size == (1206, 2622), "Use the documented iPhone 17 Pro simulator"
        if state.startswith("sheet"):
            red, green, blue = image.getpixel((100, 2000))
            assert (red > 180 and blue < 100) if state == "sheet-red" else (blue > 180 and red < 100)
        images.append(image.crop((0, 1350 if state.startswith("sheet") else 180, 1206, 2450)))
    assert ImageChops.difference(*images).getbbox() is None, f"API content differs: {state}"
    print(f"MEASURED {state}: content, 0 differing pixels")
