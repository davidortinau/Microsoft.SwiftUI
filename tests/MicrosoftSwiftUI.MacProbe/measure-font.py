"""Compare the plain and Microsoft.SwiftUI `font` captures: identical ink, and a bolder third row."""
import sys
from PIL import Image, ImageChops

def ink(path):
    source = Image.open(path).convert("RGBA")
    image = Image.alpha_composite(Image.new("RGBA", source.size, "white"), source).convert("L")
    box = image.point(lambda v: 255 if v < 128 else 0).getbbox()
    if box is None:
        sys.exit(f"{path}: no text")
    return image.crop(box)

def rows(image):
    # Three text rows: dark pixel counts in the left (Hangul) half of each third.
    width, height = image.size
    counts = []
    for index in range(3):
        band = image.crop((0, index * height // 3, width // 2, (index + 1) * height // 3))
        counts.append(band.point(lambda v: 1 if v < 128 else 0).histogram()[1])
    return counts

plain, nxt = ink(sys.argv[1]), ink(sys.argv[2])
print("plain ink", plain.size, "rows", rows(plain))
print("dotnet  ink", nxt.size, "rows", rows(nxt))
same = plain.size == nxt.size and ImageChops.difference(plain, nxt).getbbox() is None
print("identical", same)
fixed, regular, bold = rows(nxt)
print("dotnet bold row darker", bold > regular * 1.3, "regular == fixed", regular == fixed)
sys.exit(0 if same and bold > regular * 1.3 else 1)
