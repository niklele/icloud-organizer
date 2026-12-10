"""Generates the synthetic test images in tests/fixtures/.

Run it from the repo root with:

    uv run --no-project --with pillow tools/make-fixtures.py

Each image is a plain color with a text label, saved as a JPEG with no metadata,
like a film scan straight from a scanner. The output is deterministic, so running
the script again leaves the committed files unchanged.
"""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent.parent / "tests" / "fixtures" / "roll-01"

# (file name, background color, label)
FRAMES = [
    ("scan-01.jpg", (52, 101, 164), "roll 01 / frame 01"),
    ("scan-02.jpg", (196, 98, 16), "roll 01 / frame 02"),
    ("scan-03.jpg", (78, 154, 6), "roll 01 / frame 03"),
    ("scan-04.jpg", (117, 80, 123), "roll 01 / frame 04"),
]


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    font = ImageFont.load_default(size=48)
    for name, color, label in FRAMES:
        image = Image.new("RGB", (900, 600), color)
        draw = ImageDraw.Draw(image)
        draw.text((60, 260), f"synthetic test image: {label}", fill="white", font=font)
        image.save(OUT / name, "JPEG", quality=85)
        print(f"wrote {OUT / name}")


if __name__ == "__main__":
    main()
