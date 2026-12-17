import re
import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
for phase, expected in [("initial", (1120, 680)), ("resized", (960, 540)), ("restored", (960, 540))]:
    images = []
    for kind in ("dotnet", "plain"):
        folder = root / f"{phase}-{kind}"
        log = (folder / "app.log").read_text()
        assert "accessibilityHelp=API: local | version 1" in log, (phase, kind, "missing help")
        line = next(line for line in log.splitlines() if line.startswith("CAPTURE "))
        bounds = line.split("bounds=", 1)[1].split(" key=", 1)[0]
        size = tuple(float(value) for value in re.findall(r"\d+(?:\.\d+)?", bounds)[-2:])
        assert size == expected, (phase, kind, size)
        images.append(Image.open(folder / f"{kind}-window-frame-0.png").convert("RGB"))
    a, b = images
    assert a.size == b.size, (phase, a.size, b.size)
    top = round(40 * a.width / expected[0])  # Exclude different application titles.
    difference = ImageChops.difference(a.crop((0, top, a.width, a.height)), b.crop((0, top, b.width, b.height)))
    assert difference.getbbox() is None, (phase, "help/mirror content pixels differ")
    print(f"PASS {phase}: {expected}, help, default/explicit scale anchors, exact content pixels")
