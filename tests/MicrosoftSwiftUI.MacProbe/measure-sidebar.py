import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
for mode, size in (("sidebar-scroll", (900, 700)), ("sidebar-short", (1280, 420)), ("sidebar-tall", (1280, 900))):
    for kind in ("dotnet", "plain"):
        log = (root / f"{mode}-{kind}" / "app.log").read_text()
        for row in range(12):
            assert log.count(f"AX accessibilityIdentifier=row-{row}\n") == 1, (mode, kind, row)
    for capture in ("0", "frame-0"):
        images = [Image.open(root / f"{mode}-{kind}" / f"{kind}-{mode}-{capture}.png").convert("RGBA")
                  for kind in ("dotnet", "plain")]
        a, b = images
        assert a.size == b.size == size, (mode, a.size, b.size)
        assert ImageChops.difference(a, b).getextrema() == ((0, 0),) * 4, (mode, capture, "paired pixels differ")
    print("PASS", mode, "same cache captures and all 12 AX rows; not an on-screen rendering assertion")
