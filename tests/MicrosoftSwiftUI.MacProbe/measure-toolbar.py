import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
captures = {}
for mode in ("toolbar-visible", "toolbar-hidden", "window-zero", "window-negative"):
    images = []
    for kind in ("dotnet", "plain"):
        folder = root / f"{mode}-{kind}"
        log = (folder / "app.log").read_text()
        if kind == "dotnet":
            assert log.count("GUARD rejected non-finite scale/anchor") == 3, mode
            if mode.startswith("toolbar"):
                for placement in ("NavigationBar", "TabBar", "BottomBar"):
                    assert f"GUARD rejected {placement}" in log, (mode, placement)
        images.append(Image.open(folder / f"{kind}-{mode}-frame-0.png").convert("RGBA"))
    a, b = images
    assert a.size == b.size, (mode, a.size, b.size)
    assert ImageChops.difference(a, b).getextrema() == ((0, 0),) * 4, (mode, "paired pixels differ")
    captures[mode] = a
    print("PASS", mode, "exact paired pixels and managed input guards")
visible = captures["toolbar-visible"]
hidden = captures["toolbar-hidden"]
assert ImageChops.difference(visible.crop((0, 0, 900, 52)), hidden.crop((0, 0, 900, 52))).convert("RGB").getbbox(), "Visibility did not change the window chrome"
