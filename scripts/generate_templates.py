"""Regenerate the YAML templates from the world's own options, so they cannot drift from it.

Uses Archipelago's template generator on the world source in ``_deps/Archipelago`` (run it with the venv there) and copies
the Super Battle Golf files into ``templates/``. The hand-written quick start file is left alone.

Usage:
    python generate_templates.py
"""

import os
import shutil
import sys
import tempfile
import unittest  # noqa: F401  Archipelago only honours AP_TEST_WORLDS when unittest is already imported.
from pathlib import Path

REPOSITORY_ROOT = Path(__file__).resolve().parent.parent
ARCHIPELAGO_SOURCE = REPOSITORY_ROOT / "_deps" / "Archipelago"
TEMPLATES = REPOSITORY_ROOT / "templates"
GAME_FILE_PREFIX = "Super Battle Golf"


def main() -> int:
    # Only load this world, and do not try to update requirements: it is much faster and needs no network.
    os.environ["AP_TEST_WORLDS"] = "sbg"
    os.environ["SKIP_REQUIREMENTS_UPDATE"] = "1"
    sys.path.insert(0, str(ARCHIPELAGO_SOURCE))
    from Options import generate_yaml_templates  # noqa: E402  (needs the path set above)

    with tempfile.TemporaryDirectory() as temporary:
        generate_yaml_templates(temporary)
        generated = Path(temporary)
        (TEMPLATES / "Presets").mkdir(parents=True, exist_ok=True)
        for source in generated.glob(f"{GAME_FILE_PREFIX}*.yaml"):
            shutil.copy2(source, TEMPLATES / source.name)
        for source in (generated / "Presets").glob(f"{GAME_FILE_PREFIX}*.yaml"):
            shutil.copy2(source, TEMPLATES / "Presets" / source.name)
    print(f"Templates written to {TEMPLATES}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
