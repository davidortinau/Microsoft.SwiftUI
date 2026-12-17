import re
import sys
from pathlib import Path

from PIL import Image

root = Path(sys.argv[1])
# Expected plain SwiftUI results (measured): the window toolbar exists only when the page has an
# item or the sidebar toggle is kept, and toolbarVisibility(.visible, for: .windowToolbar) does not add one.
expected = {"l3-items": 52, "l3-empty": 32, "l3-items-visible": 52, "l3-empty-visible": 32,
            "l3-items-toggle": 52, "l3-empty-toggle": 52}


def red_top(path):
    image = Image.open(path).convert("RGBA")
    x = image.width * 3 // 4
    for y in range(image.height):
        r, g, b, a = image.getpixel((x, y))
        if a > 200 and r > 200 and g < 80 and b < 80:
            return y
    raise AssertionError((str(path), "no red bar"))


for mode, inset in expected.items():
    results = {}
    sizes = {}
    for kind in ("plain", "dotnet"):
        folder = root / mode / kind
        log = (folder / "app.log").read_text()
        match = re.search(r"CAPTURE (\S+) bounds=(.*?) key=.*topInset=([0-9.]+)", log)
        assert match, (mode, kind, "no CAPTURE line")
        assert Path(match.group(1)).resolve().parent == folder.resolve(), (mode, kind, "log names another folder", match.group(1))
        # Swift logs (0.0, 0.0, w, h); C# logs {{0, 0}, {w, h}}.
        bounds = tuple(float(value) for value in re.findall(r"-?[0-9.]+", match.group(2)))
        image = folder / f"{kind}-{mode}-0.png"
        size = Image.open(image).size
        # The capture uses the window's backing scale; convert the red bar's row to points.
        scale = size[0] / bounds[2]
        assert scale in (1, 2, 3) and size[1] == bounds[3] * scale, (mode, kind, "capture size", size, "bounds", bounds)
        results[kind] = (float(match.group(3)), red_top(image) / scale)
        sizes[kind] = (bounds, size)
    # The inset compare only means something when both windows have the same size.
    assert sizes["dotnet"] == sizes["plain"], (mode, "unequal window bounds or capture size", sizes)
    assert results["plain"] == (inset, inset), (mode, "plain", results["plain"])
    assert results["dotnet"] == results["plain"], (mode, "dotnet", results["dotnet"], "plain", results["plain"])
    print("PASS", mode, "topInset and red bar top", inset, "in plain and Microsoft.SwiftUI; bounds", sizes["plain"][0][2:])
