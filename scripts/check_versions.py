"""Check that every place that states the release version agrees.

The world version, the mod version, the project version, the Thunderstore manifest and the mod's accepted world version
must all describe the same release, or a player could install pieces that refuse to work together.

Usage:
    python check_versions.py
"""

import json
import re
import sys
from pathlib import Path

REPOSITORY_ROOT = Path(__file__).resolve().parent.parent


def find(pattern: str, path: Path) -> str:
    """Return the first capture group of ``pattern`` in the file, or an empty string."""
    match = re.search(pattern, path.read_text(encoding="utf-8-sig"))
    return match.group(1) if match else ""


def collect_versions() -> dict[str, str]:
    """Read the version from every place that has one."""
    root = REPOSITORY_ROOT
    supported_major = find(r"SUPPORTED_MAJOR\s*=\s*(\d+)", root / "Core" / "WorldVersionCheck.cs")
    supported_minor = find(r"SUPPORTED_MINOR\s*=\s*(\d+)", root / "Core" / "WorldVersionCheck.cs")
    return {
        "apworld constants.py WORLD_VERSION": find(r'WORLD_VERSION\s*=\s*"([^"]+)"', root / "apworld" / "sbg" / "constants.py"),
        "apworld archipelago.json world_version": json.loads((root / "apworld" / "sbg" / "archipelago.json").read_text())["world_version"],
        "mod Plugin.cs VERSION": find(r'VERSION\s*=\s*"([^"]+)"', root / "Plugin.cs"),
        "mod csproj Version": find(r"<Version>([^<]+)</Version>", root / "SBG-Archipelago.csproj"),
        "Thunderstore manifest version_number": json.loads((root / "Thunderstore" / "manifest.json").read_text())["version_number"],
        "CHANGELOG.md newest entry": find(r"##\s+(\d+\.\d+\.\d+)", root / "CHANGELOG.md"),
        "mod accepts world (major.minor)": f"{supported_major}.{supported_minor}",
    }


def main() -> int:
    versions = collect_versions()
    release = versions["mod Plugin.cs VERSION"]
    problems = []
    for place, version in versions.items():
        expected = ".".join(release.split(".")[:2]) if place.startswith("mod accepts") else release
        status = "ok" if version == expected else f"MISMATCH (expected {expected})"
        print(f"{place:<42} {version:<10} {status}")
        if version != expected:
            problems.append(place)
    if problems:
        print(f"\nVersion mismatch in: {', '.join(problems)}", file=sys.stderr)
        return 1
    print(f"\nAll versions agree: {release}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
