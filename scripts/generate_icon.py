"""Generate the geometric folder/search app mark. Requires Pillow."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "HiddenFinder" / "Assets"
ASSETS.mkdir(parents=True, exist_ok=True)
SCALE = 4
canvas = Image.new("RGBA", (256 * SCALE, 256 * SCALE))
draw = ImageDraw.Draw(canvas)

def rounded(box, radius, fill):
    draw.rounded_rectangle(tuple(v * SCALE for v in box), radius * SCALE, fill=fill)

def polygon(points, fill):
    draw.polygon([(x * SCALE, y * SCALE) for x, y in points], fill=fill)

rounded((16, 48, 224, 216), 23, "#D28A16")
rounded((16, 38, 108, 98), 16, "#EAA62B")
polygon([(93, 40), (129, 69), (94, 87)], "#EAA62B")
rounded((24, 82, 218, 207), 16, "#FFD366")
rounded((31, 89, 211, 100), 5, "#FFE7A6")
# A white-edged blue lens remains readable at taskbar sizes.
draw.line([(178 * SCALE, 177 * SCALE), (233 * SCALE, 232 * SCALE)], fill="#FFFFFF", width=33 * SCALE)
draw.line([(178 * SCALE, 177 * SCALE), (233 * SCALE, 232 * SCALE)], fill="#0067C0", width=21 * SCALE)
draw.ellipse((108 * SCALE, 103 * SCALE, 218 * SCALE, 213 * SCALE), fill="#FFFFFF")
draw.ellipse((115 * SCALE, 110 * SCALE, 211 * SCALE, 206 * SCALE), fill="#0067C0")
draw.ellipse((128 * SCALE, 123 * SCALE, 198 * SCALE, 193 * SCALE), fill="#DDF2FF")
draw.arc((139 * SCALE, 134 * SCALE, 187 * SCALE, 182 * SCALE), 190, 265, fill="#FFFFFF", width=6 * SCALE)

icon = canvas.resize((256, 256), Image.Resampling.LANCZOS)
icon.save(ASSETS / "app-icon.png")
icon.save(ASSETS / "app.ico", sizes=[(n, n) for n in (16, 20, 24, 32, 40, 48, 64, 128, 256)])
print(ASSETS / "app.ico")
