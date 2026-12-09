import re
import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
sidebars = {}
for kind in ("plain", "next"):
    folder = root / kind
    log = (folder / "app.log").read_text()
    scrolled = re.findall(r"^SCROLLED document=([0-9.]+) clip=([0-9.]+) y=([0-9.]+)", log, re.M)
    assert len(scrolled) == 1, (kind, "expected one sidebar scroll view", scrolled)
    document, clip, y = map(float, scrolled[0])
    assert document > clip and y == document - clip, (kind, "sidebar did not scroll to the bottom", scrolled)
    capture = re.search(r"CAPTURE (\S+) ", log)
    assert capture and Path(capture.group(1)).parent == folder, (kind, "log names another folder")
    assert all(line.endswith("exit=0") for line in (folder / "runner.log").read_text().split("\n") if line), kind
    shots = []
    for shot in ("top", "bottom"):
        image = Image.open(folder / f"onscreen-{shot}.png").convert("RGB")
        # The 260-point sidebar below the title bar; screencapture -l is the window server image.
        sidebar = image.crop((0, 40, 260, image.height))
        dark = sum(1 for value in sidebar.convert("L").getdata() if value < 80)
        assert dark > 500, (kind, shot, "sidebar rows are not drawn on screen", dark)
        shots.append(sidebar)
    assert ImageChops.difference(*shots).getbbox(), (kind, "bottom image equals top image")
    sidebars[kind] = (shots, (document, clip, y))
    print("PASS", kind, "sidebar drawn on screen and scrolled", y, "of", document)
for index, shot in enumerate(("top", "bottom")):
    difference = ImageChops.difference(sidebars["plain"][0][index], sidebars["next"][0][index])
    assert difference.getbbox() is None, (shot, "plain and Next sidebars differ", difference.getbbox())
    print("PASS", shot, "plain and Next on-screen sidebar pixels match")
assert sidebars["plain"][1] == sidebars["next"][1], ("scroll geometry differs", sidebars)
print("PASS scroll geometry matches", sidebars["next"][1])
