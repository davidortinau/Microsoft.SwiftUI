import json
import sys
from pathlib import Path
from PIL import Image

folder = Path(sys.argv[1])
rows = {"plain": [], "dotnet": []}
for test in json.loads((folder / "manifest.json").read_text()):
    for attachment in test["attachments"]:
        name = attachment["suggestedHumanReadableName"].split("_")[0]
        if "-coalescing-" not in name:
            continue
        kind, _, index = name.split("-")
        image = Image.open(folder / attachment["exportedFileName"]).convert("RGB")
        points = []
        for y in range(900, 1800, 3):
            for x in range(90, 1120, 3):
                r, g, b = image.getpixel((x, y))
                if r > 230 and g < 120 and b < 140:
                    points.append(x)
        assert points, name
        rows[kind].append((int(index), sum(points) / len(points) / 3))
for kind, frames in rows.items():
    frames.sort()
    print(kind, [(i, round(x, 2)) for i, x in frames])
    assert len(frames) == 18, f"{kind}: missing frames"
    assert abs(frames[0][1] - frames[-1][1] - 160) < 1, f"{kind}: missing jump"
    assert not [x for _, x in frames if 123 < x < 279], f"{kind}: false animation"
print("MEASURED: both apps jump 160 points without an intermediate animation frame")
