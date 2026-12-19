"""Generate the PopTracker pack for Super Battle Golf from the apworld's own tables.

The item names, item IDs, location IDs and hole list come straight from the apworld, so the pack cannot drift out of
step with it. Run it with the development virtualenv, which has Pillow and the Archipelago source on hand:

    ..\\_deps\\venv\\Scripts\\python.exe generate_pack.py [--install <PopTracker packs folder>]
"""

import argparse
import json
import os
import shutil
import sys
import unittest  # noqa: F401  Importing it makes Archipelago load only the world named below, which is much faster.
import zipfile
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

PROJECT_ROOT = Path(__file__).resolve().parents[1]
PACK_ROOT = Path(__file__).resolve().parent
ARCHIPELAGO_SOURCE = PROJECT_ROOT / "_deps" / "Archipelago"

os.environ["AP_TEST_WORLDS"] = "sbg"
os.environ["SKIP_REQUIREMENTS_UPDATE"] = "1"
sys.path.insert(0, str(ARCHIPELAGO_SOURCE))

from worlds.sbg.constants import (  # noqa: E402
    BONUS_TIER_ID_BASE,
    BONUS_TIER_ID_STEP,
    DIVE_ITEM_NAME,
    DRIVING_RANGE_LOCATION_ID,
    FREE_AIM_ITEM_NAME,
    GOAL_IDS_BY_NAME,
    ITEM_BOX_TYPES,
    JUMP_ITEM_NAME,
    MAX_BONUS_TIERS,
    PLAYER_SPEED_ITEM_NAME,
    POWER_CAP_ITEM_NAME,
    WIND_ITEM_NAME,
    WORLD_VERSION,
)
from worlds.sbg.items import (  # noqa: E402
    UNLOCKABLE_ANGLES,
    angle_item_name,
    box_item_name,
    course_item_name,
    hole_item_name,
)
from worlds.sbg.locations import COURSE_NAMES, HOLES  # noqa: E402

PACK_FOLDER_NAME = "sbg-archipelago"
PACK_UID = "sbg_archipelago_tracker"
# PopTracker's schema/packs folder. Set POPTRACKER_SCHEMA_FOLDER to validate the pack; without it validation is skipped.
DEFAULT_SCHEMA_FOLDER = Path(os.environ.get("POPTRACKER_SCHEMA_FOLDER", "poptracker-schema-folder-not-set"))

ICON_SIZE = 48
ITEM_SIZE = "48"
HOLES_PER_ROW = 9
BOXES_PER_ROW = 8
ANGLES_PER_ROW = 7
FONT_FILE = "C:/Windows/Fonts/arialbd.ttf"

# Each course gets its own colour and short label on its hole tiles.
COURSE_STYLE = {
    "Coast": ("CO", (30, 136, 229)),
    "Forest": ("FO", (46, 125, 50)),
    "Desert": ("DE", (230, 150, 20)),
    "Snow": ("SN", (110, 170, 215)),
    "City": ("CI", (110, 110, 120)),
    "Lava": ("LA", (220, 80, 30)),
}
DEFAULT_COURSE_STYLE = ("??", (90, 90, 90))
# Where extract_game_images.py puts the game's own icons, and the few item boxes the game names differently.
GAME_IMAGES = PACK_ROOT / "static" / "game_images"
BOX_GAME_ICON_NAMES = {"Electromagnet": "Magnet", "FlashCamera": "FlashbangCamera", "Fireball": "FireBall", "Wall": "WallStaff"}
UNLOCK_COLOR = (70, 70, 90)
POWER_COLOR = (200, 60, 60)
BOX_COLOR = (150, 90, 170)
RANGE_COLOR = (60, 150, 130)

SPEEDRUN_SLOT = "speedrun"
CHIP_IN_SLOT = "chip_in"
DRIVING_RANGE_CODE = "driving_range"
POWER_CODE = "power_cap"
FREE_AIM_CODE = "free_aim"
# One tile per win condition, in the order the apworld numbers them. The tracker shows the ones the seed chose.
GOAL_COLOR = (200, 150, 30)
GOAL_CODES = {name: f"goal_{name}" for name in GOAL_IDS_BY_NAME}
GOAL_DESCRIPTIONS = {
    "all_holes": "every hole at the goal score",
    "hole_count": "a set number of holes at the goal score",
    "total_under_par": "strokes under par over your best holes",
    "all_checks": "every check on a set number of holes",
}
GOAL_TILE_TEXT = {"all_holes": "ALL", "hole_count": "N", "total_under_par": "-N", "all_checks": "CHK"}
DIVE_CODE = "dive"
JUMP_CODE = "jump"
SPEED_CODE = "player_speed"
WIND_CODE = "wind"


def hole_code(global_index: int) -> str:
    return f"hole_{global_index}"


def course_code(course: str) -> str:
    return f"course_{course}"


def angle_code(angle: int) -> str:
    return f"angle_{angle}"


def box_code(item_type: str) -> str:
    return f"box_{item_type}"


def load_font(size: int) -> ImageFont.FreeTypeFont:
    """Bold Arial when it exists (it does on Windows), otherwise Pillow's built-in font."""
    try:
        return ImageFont.truetype(FONT_FILE, size)
    except OSError:
        return ImageFont.load_default(size)


def text_color_for(background: tuple[int, int, int]) -> tuple[int, int, int]:
    """Dark text on light tiles, white text on dark ones."""
    luminance = 0.299 * background[0] + 0.587 * background[1] + 0.114 * background[2]
    return (20, 20, 20) if luminance > 150 else (255, 255, 255)


def draw_centered(draw: ImageDraw.ImageDraw, text: str, center_y: int, font: ImageFont.FreeTypeFont, fill) -> None:
    """Draw text horizontally centred on the tile, vertically centred on ``center_y``."""
    box = draw.textbbox((0, 0), text, font=font)
    width, height = box[2] - box[0], box[3] - box[1]
    draw.text(((ICON_SIZE - width) / 2 - box[0], center_y - height / 2 - box[1]), text, font=font, fill=fill)


def make_tile(path: Path, background: tuple[int, int, int], top: str, bottom: str = "") -> None:
    """Write a rounded, coloured tile with one or two lines of text."""
    image = Image.new("RGBA", (ICON_SIZE, ICON_SIZE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((1, 1, ICON_SIZE - 2, ICON_SIZE - 2), radius=9, fill=background + (255,), outline=(255, 255, 255, 190), width=2)
    fill = text_color_for(background)
    if bottom:
        draw_centered(draw, top, 14, load_font(13), fill)
        draw_centered(draw, bottom, 32, load_font(22), fill)
    else:
        draw_centered(draw, top, ICON_SIZE // 2, load_font(18 if len(top) <= 4 else 13), fill)
    image.save(path)


def game_icon_path(game_icon_name: str) -> Path:
    return GAME_IMAGES / f"{game_icon_name}.png"


def make_game_tile(path: Path, source: Path) -> None:
    """Scale one of the game's own icons to fit a tile, keeping its proportions."""
    icon = Image.open(source).convert("RGBA")
    icon.thumbnail((ICON_SIZE, ICON_SIZE), Image.LANCZOS)
    image = Image.new("RGBA", (ICON_SIZE, ICON_SIZE), (0, 0, 0, 0))
    image.paste(icon, ((ICON_SIZE - icon.width) // 2, (ICON_SIZE - icon.height) // 2), icon)
    image.save(path)


def box_label(item_type: str) -> str:
    """"RocketLauncher" -> "RL", "Coffee" -> "CO"."""
    capitals = [character for character in item_type if character.isupper()]
    return "".join(capitals) if len(capitals) >= 2 else item_type[:2].upper()


def build_items(images: Path) -> list[dict]:
    """Make every item entry and its icon."""
    items: list[dict] = []

    def add(name: str, code: str, background, top: str, bottom: str = "", game_icon: str = "") -> None:
        source = game_icon_path(game_icon) if game_icon else None
        if source is not None and source.is_file():
            make_game_tile(images / f"{code}.png", source)
        else:
            make_tile(images / f"{code}.png", background, top, bottom)
        items.append({"name": name, "type": "toggle", "img": f"images/{code}.png", "codes": code})

    for angle in UNLOCKABLE_ANGLES:
        add(f"Aim angle {angle} degrees", angle_code(angle), UNLOCK_COLOR, f"{angle}\u00B0")
    add("Free Aim (any angle)", FREE_AIM_CODE, UNLOCK_COLOR, "FREE", "AIM")
    add("Power cap (percent of full power)", POWER_CODE, POWER_COLOR, "PWR")
    for name, code in GOAL_CODES.items():
        add(f"Win condition: {GOAL_DESCRIPTIONS[name]}", code, GOAL_COLOR, GOAL_TILE_TEXT[name])
    add("Player speed (highest allowed)", SPEED_CODE, UNLOCK_COLOR, "SPD")
    add("Wind (highest unlocked setting)", WIND_CODE, UNLOCK_COLOR, "WIND")
    add("Dive", DIVE_CODE, UNLOCK_COLOR, "DIVE")
    add("Jump", JUMP_CODE, UNLOCK_COLOR, "JUMP")
    for course in COURSE_NAMES:
        abbreviation, color = COURSE_STYLE.get(course, DEFAULT_COURSE_STYLE)
        add(f"{course} (holes unlocked)", course_code(course), color, abbreviation, game_icon=f"ICN_Courses_{course}")
    for item_type in ITEM_BOX_TYPES:
        icon_name = BOX_GAME_ICON_NAMES.get(item_type, item_type)
        add(f"Item boxes can give: {item_type}", box_code(item_type), BOX_COLOR, box_label(item_type), game_icon=f"ICN_Items_{icon_name}")
    add("Driving range", DRIVING_RANGE_CODE, RANGE_COLOR, "DR")
    for hole in HOLES:
        abbreviation, color = COURSE_STYLE.get(hole.course, DEFAULT_COURSE_STYLE)
        add(
            f"{hole.course} {hole.course_hole_number} - {hole.name} (par {hole.par})",
            hole_code(hole.global_index),
            color,
            abbreviation,
            str(hole.course_hole_number),
        )
    return items


def item_grid(codes: list[str], per_row: int) -> dict:
    rows = [codes[start:start + per_row] for start in range(0, len(codes), per_row)]
    return {"type": "itemgrid", "item_size": ITEM_SIZE, "rows": rows}


def group(header: str, codes: list[str], per_row: int) -> dict:
    return {"type": "group", "header": header, "content": item_grid(codes, per_row)}


def build_layout() -> dict:
    """Unlocks on the left and the courses (a course tile, then its holes) on the right, all on one screen."""
    unlock_groups = [
        group("Win conditions", list(GOAL_CODES.values()), len(GOAL_CODES)),
        group("Aim angles", [angle_code(angle) for angle in UNLOCKABLE_ANGLES] + [FREE_AIM_CODE], ANGLES_PER_ROW),
        group("Power cap", [POWER_CODE], 1),
        group("Abilities", [DIVE_CODE, JUMP_CODE, SPEED_CODE, WIND_CODE], 2),
        group("Item boxes can give", [box_code(item_type) for item_type in ITEM_BOX_TYPES], BOXES_PER_ROW),
        group("Driving range", [DRIVING_RANGE_CODE], 1),
    ]
    course_groups = []
    for course in COURSE_NAMES:
        codes = [hole_code(hole.global_index) for hole in HOLES if hole.course == course]
        content = {"type": "array", "orientation": "horizontal", "content": [item_grid([course_code(course)], 1), item_grid(codes, HOLES_PER_ROW)]}
        course_groups.append({"type": "group", "header": course, "content": content})
    side_by_side = {
        "type": "array",
        "orientation": "horizontal",
        "content": [
            {"type": "array", "orientation": "vertical", "content": unlock_groups},
            {"type": "array", "orientation": "vertical", "content": course_groups},
        ],
    }
    return {"tracker_default": {"type": "container", "background": "#202026", "content": side_by_side}}


def lua_string(text: str) -> str:
    """A Lua string literal. JSON escaping is also valid Lua for quotes, backslashes and control characters."""
    return json.dumps(text, ensure_ascii=False)


def lua_codes(codes: list[str]) -> str:
    return "{" + ", ".join(lua_string(code) for code in codes) + "}"


def build_tables_lua() -> str:
    """The Lua tables that map Archipelago item names and location IDs onto tracker items."""
    all_codes = (
        [angle_code(angle) for angle in UNLOCKABLE_ANGLES]
        + [FREE_AIM_CODE, POWER_CODE, DIVE_CODE, JUMP_CODE, SPEED_CODE, WIND_CODE, DRIVING_RANGE_CODE]
        + list(GOAL_CODES.values())
        + [course_code(course) for course in COURSE_NAMES]
        + [box_code(item_type) for item_type in ITEM_BOX_TYPES]
        + [hole_code(hole.global_index) for hole in HOLES]
    )
    lines = [
        "-- Generated by generate_pack.py from the apworld. Do not edit by hand.",
        "",
        f"MAX_BONUS_TIERS = {MAX_BONUS_TIERS}",
    ]
    lines.append(f"POWER_ITEM_NAME = {lua_string(POWER_CAP_ITEM_NAME)}")
    lines.append(f"SPEED_ITEM_NAME = {lua_string(PLAYER_SPEED_ITEM_NAME)}")
    lines.append(f"WIND_ITEM_NAME = {lua_string(WIND_ITEM_NAME)}")
    lines.append("GOAL_CODES = {" + ", ".join(f"[{lua_string(name)}] = {lua_string(code)}" for name, code in GOAL_CODES.items()) + "}")
    lines.append("GOAL_NAMES_BY_ID = {" + ", ".join(f"[{goal_id}] = {lua_string(name)}" for name, goal_id in GOAL_IDS_BY_NAME.items()) + "}")
    lines.append(f"SPEEDRUN_SLOT = {lua_string(SPEEDRUN_SLOT)}")
    lines.append(f"CHIP_IN_SLOT = {lua_string(CHIP_IN_SLOT)}")
    lines += ["", "ALL_CODES = {"] + [f"  {lua_string(code)}," for code in all_codes] + ["}", "", "ITEM_TARGETS = {"]

    for angle in UNLOCKABLE_ANGLES:
        lines.append(f"  [{lua_string(angle_item_name(angle))}] = {lua_codes([angle_code(angle)])},")
    lines.append(f"  [{lua_string(FREE_AIM_ITEM_NAME)}] = {lua_codes([FREE_AIM_CODE])},")
    lines.append(f"  [{lua_string(DIVE_ITEM_NAME)}] = {lua_codes([DIVE_CODE])},")
    lines.append(f"  [{lua_string(JUMP_ITEM_NAME)}] = {lua_codes([JUMP_CODE])},")
    for item_type in ITEM_BOX_TYPES:
        lines.append(f"  [{lua_string(box_item_name(item_type))}] = {lua_codes([box_code(item_type)])},")
    for course in COURSE_NAMES:
        # A whole-course item unlocks the course tile and every hole in it.
        codes = [course_code(course)] + [hole_code(hole.global_index) for hole in HOLES if hole.course == course]
        lines.append(f"  [{lua_string(course_item_name(course))}] = {lua_codes(codes)},")
    for hole in HOLES:
        lines.append(f"  [{lua_string(hole_item_name(hole))}] = {lua_codes([hole_code(hole.global_index)])},")
    lines += ["}", "", "-- Which course tile each hole belongs to, and how many holes each course has (for the n/total overlay).", "HOLE_COURSE = {"]
    lines += [f"  [{lua_string(hole_code(hole.global_index))}] = {lua_string(course_code(hole.course))}," for hole in HOLES]
    lines += ["}", "", "COURSE_HOLE_COUNT = {"]
    for course in COURSE_NAMES:
        lines.append(f"  [{lua_string(course_code(course))}] = {sum(1 for hole in HOLES if hole.course == course)},")
    lines += [
        "}",
        "",
        "-- [location id] = { tracker item code, slot }. Slot 0 is the base check, 1.. are the score tiers, and the",
        "-- named slots are the speedrun and chip-in checks.",
        "LOCATION_TARGETS = {",
    ]

    lines.append(f"  [{DRIVING_RANGE_LOCATION_ID}] = {{{lua_string(DRIVING_RANGE_CODE)}, 0}},")
    for hole in HOLES:
        lines.append(f"  [{hole.location_id}] = {{{lua_string(hole_code(hole.global_index))}, 0}},")
        for tier in range(hole.bonus_tier_count):
            tier_id = BONUS_TIER_ID_BASE + tier * BONUS_TIER_ID_STEP + hole.global_index
            lines.append(f"  [{tier_id}] = {{{lua_string(hole_code(hole.global_index))}, {tier + 1}}},")
        lines.append(f"  [{hole.speedrun_location_id}] = {{{lua_string(hole_code(hole.global_index))}, {lua_string(SPEEDRUN_SLOT)}}},")
        lines.append(f"  [{hole.chip_in_location_id}] = {{{lua_string(hole_code(hole.global_index))}, {lua_string(CHIP_IN_SLOT)}}},")
    lines.append("}")
    return "\n".join(lines) + "\n"


def build_manifest() -> dict:
    return {
        "name": "Super Battle Golf (Archipelago)",
        "game_name": "Super Battle Golf",
        "package_uid": PACK_UID,
        "package_version": WORLD_VERSION,
        "author": "Kaosys",
        "platform": "pc",
        "min_poptracker_version": "0.26.2",
        "variants": {"standard": {"display_name": "Archipelago", "flags": ["ap"]}},
    }


def write_json(path: Path, data) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def validate(build: Path, schema_folder: Path) -> list[str]:
    """Check the generated JSON against the schemas PopTracker ships. Returns the problems found."""
    import jsonschema

    if not schema_folder.is_dir():
        return [f"Schema folder not found, skipped validation: {schema_folder}"]
    problems: list[str] = []
    pairs = {"manifest.json": "manifest.json", "items/items.json": "items.json", "layouts/tracker.json": "layouts.json"}
    for pack_file, schema_file in pairs.items():
        schema = json.loads((schema_folder / schema_file).read_text(encoding="utf-8"))
        instance = json.loads((build / pack_file).read_text(encoding="utf-8"))
        for error in jsonschema.Draft202012Validator(schema).iter_errors(instance):
            problems.append(f"{pack_file}: {error.message} at {'/'.join(str(part) for part in error.absolute_path)}")
    return problems


def generate(output_root: Path) -> Path:
    """Write the pack folder and return its path."""
    build = output_root / PACK_FOLDER_NAME
    if build.exists():
        shutil.rmtree(build)
    (build / "images").mkdir(parents=True)

    write_json(build / "manifest.json", build_manifest())
    write_json(build / "items" / "items.json", build_items(build / "images"))
    write_json(build / "layouts" / "tracker.json", build_layout())
    shutil.copytree(PACK_ROOT / "static" / "scripts", build / "scripts")
    (build / "scripts" / "tables.lua").write_text(build_tables_lua(), encoding="utf-8")
    shutil.copy2(PACK_ROOT / "static" / "README.md", build / "README.md")
    return build


def make_zip(build: Path, destination: Path) -> Path:
    """Zip the pack with its manifest at the top level, the layout PopTracker expects."""
    destination.mkdir(parents=True, exist_ok=True)
    archive = destination / f"{PACK_FOLDER_NAME}-{WORLD_VERSION}.zip"
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as zipped:
        for path in sorted(build.rglob("*")):
            if path.is_file():
                zipped.write(path, path.relative_to(build).as_posix())
    return archive


def main() -> int:
    parser = argparse.ArgumentParser(description="Generate the Super Battle Golf PopTracker pack.")
    parser.add_argument("--install", type=Path, help="Copy the pack into this PopTracker packs folder.")
    parser.add_argument("--schemas", type=Path, default=DEFAULT_SCHEMA_FOLDER, help="PopTracker's schema/packs folder.")
    arguments = parser.parse_args()

    build = generate(PACK_ROOT / "build")
    archive = make_zip(build, PACK_ROOT / "dist")
    print(f"Generated {build} ({len(HOLES)} holes, {len(list((build / 'images').glob('*.png')))} icons)")
    print(f"Zipped to {archive}")

    problems = validate(build, arguments.schemas)
    for problem in problems:
        print(f"  schema: {problem}")
    if arguments.install:
        target = arguments.install / PACK_FOLDER_NAME
        if target.exists():
            shutil.rmtree(target)
        shutil.copytree(build, target)
        print(f"Installed to {target}")
    return 1 if [problem for problem in problems if "skipped" not in problem] else 0


if __name__ == "__main__":
    raise SystemExit(main())
