import re
import sys
from pathlib import Path

from PIL import Image, ImageChops

root = Path(sys.argv[1])
# Row pitch in points, measured from the text bands in both apps' captures (46 pt).
ROW_PITCH = 46
# The sidebar is 260 pt wide; x < 240 keeps the overlay scroller out of the shift compare.
SIDEBAR, SHIFT_WIDTH = 260, 240
sidebars = {}


def dark(image):
    return sum(1 for value in image.convert("L").get_flattened_data() if value < 80)


for kind in ("plain", "dotnet"):
    folder = root / kind
    log = (folder / "app.log").read_text()
    scrolled = re.findall(
        r"^SCROLLED document=([0-9.]+) clip=([0-9.]+) from=(-?[0-9.]+) y=([0-9.]+) "
        r"clipTop=([0-9.]+) clipBottom=([0-9.]+) windowHeight=([0-9.]+)$", log, re.M)
    assert len(scrolled) == 1, (kind, "expected one sidebar scroll view", scrolled)
    document, clip, start, y, clip_top, clip_bottom, window_height = map(float, scrolled[0])
    assert document > clip and y == document - clip, (kind, "sidebar did not scroll to the bottom", scrolled)
    capture = re.search(r"CAPTURE (\S+) ", log)
    assert capture and Path(capture.group(1)).resolve().parent == folder.resolve(), (kind, "log names another folder")
    runner = [line for line in (folder / "runner.log").read_text().split("\n") if line]
    assert runner and all(line.endswith("exit=0") for line in runner), (kind, runner)
    images = [Image.open(folder / f"onscreen-{shot}.png").convert("RGB") for shot in ("top", "bottom")]
    scale = images[0].height / window_height
    assert scale in (1, 2, 3) and images[1].height == images[0].height, (kind, "capture is not 1x, 2x or 3x", scale)
    px = lambda points: round(points * scale)
    shots = []
    for shot, image in zip(("top", "bottom"), images):
        # The sidebar below the title bar; screencapture -l is the window server image.
        sidebar = image.crop((0, px(40), px(SIDEBAR), image.height))
        assert dark(sidebar) > 500 * scale * scale, (kind, shot, "sidebar rows are not drawn on screen", dark(sidebar))
        shots.append(sidebar)
    assert ImageChops.difference(*shots).getbbox(), (kind, "bottom image equals top image")
    # The pixels, not the log, must show the scroll: the bottom image is the top image moved up
    # by y - from, where from is the clip origin before the scroll (minus the top content inset).
    shift = y - start
    visible = clip_top - start + 10
    assert clip_bottom - shift - visible > ROW_PITCH, (kind, "no overlap between the top and bottom images", shift)
    moved = ImageChops.difference(
        images[0].crop((0, px(visible + shift), px(SHIFT_WIDTH), px(clip_bottom))),
        images[1].crop((0, px(visible), px(SHIFT_WIDTH), px(clip_bottom - shift))))
    worst = max(max(band) for band in moved.getextrema())
    assert worst <= 8, (kind, "bottom image is not the top image moved by", shift, "max difference", worst)
    # Independent of the other app: after a scroll to y = document - clip, the last row
    # (Row 11) fills the last row pitch above the clip's bottom edge, so text is drawn there.
    last = dark(images[1].crop((0, px(clip_bottom - ROW_PITCH), px(SIDEBAR), px(clip_bottom))))
    assert last > 50 * scale * scale, (kind, "last row is not drawn at the bottom of the sidebar", last)
    sidebars[kind] = (shots, (document, clip, start, y), scale)
    print("PASS", kind, "sidebar moved", shift, "pt on screen, last row drawn; scrolled", y, "of", document)
assert sidebars["plain"][2] == sidebars["dotnet"][2], (
    "plain and Microsoft.SwiftUI windows are on displays with different backing scales; rerun with both on one display",
    sidebars["plain"][2], sidebars["dotnet"][2])
for index, shot in enumerate(("top", "bottom")):
    difference = ImageChops.difference(sidebars["plain"][0][index], sidebars["dotnet"][0][index])
    assert difference.getbbox() is None, (shot, "plain and Microsoft.SwiftUI sidebars differ", difference.getbbox())
    print("PASS", shot, "plain and Microsoft.SwiftUI on-screen sidebar pixels match")
assert sidebars["plain"][1] == sidebars["dotnet"][1], ("scroll geometry differs", sidebars["plain"][1], sidebars["dotnet"][1])
print("PASS scroll geometry matches", sidebars["dotnet"][1])
