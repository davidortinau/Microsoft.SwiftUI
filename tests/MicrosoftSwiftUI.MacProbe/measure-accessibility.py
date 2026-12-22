import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
for mode in ("modal-closed", "modal-open", "modal-control", "modal-no-traits", "modal-hidden-only"):
    images = []
    for kind in ("dotnet", "plain"):
        folder = root / f"{mode}-{kind}"
        log = (folder / "app.log").read_text()
        if kind == "dotnet":
            assert "GUARD rejected unknown accessibility traits" in log, mode
        if mode in ("modal-open", "modal-control", "modal-hidden-only"):
            assert "AX accessibilityIdentifier=background\n" not in log, (mode, kind, "background not hidden")
        else:
            assert log.count("AX accessibilityIdentifier=background\n") == 1, (mode, kind, "background missing")
        if mode != "modal-closed":
            for key in ("modal-card", "modal-action"):
                assert log.count(f"AX accessibilityIdentifier={key}\n") == 1, (mode, kind, key)
        else:
            assert "AX accessibilityIdentifier=modal-action\n" not in log, (mode, kind)
        images.append(Image.open(folder / f"{kind}-{mode}-frame-0.png").convert("RGBA"))
    a, b = images
    assert a.size == b.size, (mode, a.size, b.size)
    assert ImageChops.difference(a, b).getextrema() == ((0, 0),) * 4, (mode, "paired pixels differ")
    print("PASS", mode, "exact paired pixels and accessibility scope")
