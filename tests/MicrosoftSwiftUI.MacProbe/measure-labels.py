import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
captures = {}
for mode in ("labels-visible", "labels-hidden"):
    images = []
    for kind in ("dotnet", "plain"):
        folder = root / f"{mode}-{kind}"
        log = (folder / "app.log").read_text()
        for key in ("account", "secret"):
            assert log.count(f"AX accessibilityIdentifier={key}\n") == 1, (mode, kind, key)
        assert "AX accessibilityValue=sample value\n" in log, (mode, kind)
        for label in ("Account prompt", "Secret prompt"):
            attribute = "accessibilityLabel" if mode == "labels-hidden" else "accessibilityValue"
            assert f"AX {attribute}={label}\n" in log, (mode, kind, label)
        images.append(Image.open(folder / f"{kind}-{mode}-frame-0.png").convert("RGBA"))
    a, b = images
    assert a.size == b.size, (mode, a.size, b.size)
    assert ImageChops.difference(a, b).getextrema() == ((0, 0),) * 4, (mode, "paired pixels differ")
    captures[mode] = a
    print("PASS", mode, "exact paired pixels, fields, values, and labels")
assert ImageChops.difference(captures["labels-visible"], captures["labels-hidden"]).convert("RGB").getbbox(), "LabelsHidden had no visible effect"
