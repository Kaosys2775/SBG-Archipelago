"""Pack the ``sbg`` folder into ``sbg.apworld`` (a zip) and optionally install it.

Usage:
    python pack_apworld.py [--install]
"""

import argparse
import json
import shutil
import zipfile
from pathlib import Path

WORLD_FOLDER_NAME = "sbg"
OUTPUT_NAME = "sbg.apworld"
SKIPPED_FOLDER_NAMES = {"__pycache__", "test"}
DEFAULT_CUSTOM_WORLDS = Path("C:/ProgramData/Archipelago/custom_worlds")

MANIFEST_NAME = "archipelago.json"
# Matches `container_version` in Archipelago's worlds/Files.py (0.6.x). The source manifest must not contain these
# keys; they only belong in the packaged file, and Archipelago warns about an invalid manifest without them.
CONTAINER_VERSION = 7


def pack(source_root: Path, output_folder: Path) -> Path:
    """Zip the world folder so its top-level entry is ``sbg/``, as Archipelago expects.

    Args:
        source_root: Folder that contains the ``sbg`` folder.
        output_folder: Where to write ``sbg.apworld``.

    Returns:
        The path of the written archive.
    """
    world_folder = source_root / WORLD_FOLDER_NAME
    output_folder.mkdir(parents=True, exist_ok=True)
    archive_path = output_folder / OUTPUT_NAME
    with zipfile.ZipFile(archive_path, "w", zipfile.ZIP_DEFLATED) as archive:
        for path in sorted(world_folder.rglob("*")):
            if path.is_dir() or SKIPPED_FOLDER_NAMES.intersection(path.relative_to(world_folder).parts):
                continue
            archive_name = path.relative_to(source_root).as_posix()
            if path.name == MANIFEST_NAME and path.parent == world_folder:
                archive.writestr(archive_name, _packaged_manifest(path))
            else:
                archive.write(path, archive_name)
    return archive_path


def _packaged_manifest(manifest_path: Path) -> str:
    """Return the manifest text with the container version keys that packaged worlds need."""
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    manifest["compatible_version"] = CONTAINER_VERSION
    manifest["version"] = CONTAINER_VERSION
    return json.dumps(manifest)


def main() -> None:
    """Parse arguments, pack the world and optionally copy it into ``custom_worlds``."""
    parser = argparse.ArgumentParser(description="Pack the Super Battle Golf apworld.")
    parser.add_argument("--install", action="store_true", help="Copy the result into Archipelago's custom_worlds.")
    parser.add_argument("--custom-worlds", type=Path, default=DEFAULT_CUSTOM_WORLDS)
    arguments = parser.parse_args()

    source_root = Path(__file__).resolve().parent
    archive_path = pack(source_root, source_root / "dist")
    print(f"Packed {archive_path}")

    if arguments.install:
        if not arguments.custom_worlds.is_dir():
            raise SystemExit(f"custom_worlds folder not found: {arguments.custom_worlds}")
        installed_path = shutil.copy2(archive_path, arguments.custom_worlds / OUTPUT_NAME)
        print(f"Installed {installed_path}")


if __name__ == "__main__":
    main()
