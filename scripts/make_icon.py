"""Make the 256x256 Thunderstore icon from the source artwork.

Thunderstore needs a square PNG of exactly 256x256. The artwork is not square, so it is centred on a transparent square
canvas first and then scaled down, which keeps its proportions.

Usage:
    python make_icon.py <source.png> <output icon.png>
"""

import sys
from pathlib import Path

from PIL import Image

ICON_SIZE = 256


def make_icon(source: Path, output: Path) -> None:
    """Write ``output`` as a 256x256 PNG made from ``source``.

    Args:
        source: The original artwork, any size.
        output: Where to write the icon.
    """
    artwork = Image.open(source).convert("RGBA")
    side = max(artwork.size)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(artwork, ((side - artwork.width) // 2, (side - artwork.height) // 2), artwork)
    output.parent.mkdir(parents=True, exist_ok=True)
    square.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS).save(output)


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 1
    make_icon(Path(sys.argv[1]), Path(sys.argv[2]))
    print(f"Wrote {sys.argv[2]}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
