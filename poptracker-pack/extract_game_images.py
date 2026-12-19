"""Export the game's item icons, course icons and hole thumbnails into ``static/game_images`` for the tracker.

Run once after a game update, with the development virtualenv (it has UnityPy):

    ..\\_deps\\venv\\Scripts\\python.exe -I extract_game_images.py

The images are used with the game developers' permission. ``generate_pack.py`` falls back to its drawn tiles for any
image that is missing here.
"""

import sys
from pathlib import Path

import UnityPy

GAME_DATA = Path(r"C:\Program Files (x86)\Steam\steamapps\common\Super Battle Golf\Super Battle Golf_Data")
OUTPUT = Path(__file__).resolve().parent / "static" / "game_images"
ICON_PREFIXES = ("ICN_Items_", "ICN_Courses_")
THUMBNAIL_SUFFIX = "_270"


def export_matching(bundle: Path, is_wanted, destination_for) -> int:
    """Save every Sprite in ``bundle`` that ``is_wanted`` accepts. Returns how many were written."""
    environment = UnityPy.load(str(bundle))
    written = 0
    for obj in environment.objects:
        if obj.type.name != "Sprite":
            continue
        sprite = obj.read()
        if not is_wanted(sprite.m_Name):
            continue
        destination = destination_for(sprite.m_Name)
        destination.parent.mkdir(parents=True, exist_ok=True)
        sprite.image.save(destination)
        written += 1
    return written


def main() -> int:
    bundles = GAME_DATA / "StreamingAssets" / "aa" / "StandaloneWindows64"
    # Item icons are in the shared bundle; a course added later keeps its icon in its own course bundle.
    wanted = [*bundles.glob("managers_assets_all_*.bundle"), *bundles.glob("course*_assets_all_*.bundle")]
    icons = sum(
        export_matching(bundle, lambda name: name.startswith(ICON_PREFIXES), lambda name: OUTPUT / f"{name}.png")
        for bundle in wanted
    )
    print(f"icons: {icons}")

    thumbnails = export_matching(
        GAME_DATA / "data.unity3d",
        lambda name: name.endswith(THUMBNAIL_SUFFIX),
        lambda name: OUTPUT / "holes" / f"{name[:-len(THUMBNAIL_SUFFIX)]}.png",
    )
    print(f"hole thumbnails: {thumbnails}")
    return 0 if icons and thumbnails else 1


if __name__ == "__main__":
    sys.exit(main())
