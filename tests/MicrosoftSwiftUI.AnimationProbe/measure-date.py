import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

folder = Path(sys.argv[1])
shots = {
    a["suggestedHumanReadableName"].split("_")[0]:
    Image.open(folder / a["exportedFileName"]).convert("RGB").crop((50, 500, 1150, 2100))
    for test in json.loads((folder / "manifest.json").read_text())
    for a in test["attachments"] if "-date-" in a["suggestedHumanReadableName"]
}
for mode in ["silent", "stateful"]:
    difference = ImageChops.difference(shots[f"plain-date-{mode}"], shots[f"dotnet-date-{mode}"])
    count = sum(pixel != (0, 0, 0) for pixel in difference.getdata())
    print(f"MEASURED DatePicker {mode}: {count} differing pixels")
    assert count == 0
