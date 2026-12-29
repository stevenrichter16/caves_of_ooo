"""Build the game's pixel animation sheets. Run with Python 3 and Pillow."""

import json
import sys
from functools import partial
from pathlib import Path

import bodies
import grazer
import marsh
import pack
import regional
import wings
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
SPRITES = ROOT / "Assets/Resources/Sprites"
SHEETS = SPRITES / "Live16x24/Wildlife"
ACTORS = {
    "ReedbackGrazer": (grazer, "Live16x24/reedback-grazer"),
    "Furrowstalker": (pack, "Environment/furrowstalker"),
    "GinFrog": (marsh, "Environment/gin_frog"),
    "Riverwarden": (marsh, "Environment/riverwarden"),
    "PrickleBrowGecko": (marsh, "Environment/pricklebrow_gecko"),
    "BrittleHound": (pack, "Environment/brittle_hound"),
    "SimaSteward": (pack, "Environment/sima_steward"),
    "GroveLanternMoth": (wings, "Environment/grove_lantern_moth"),
    "CaveBat": (wings, "Environment/cave_bat"),
    "GiantSpider": (wings, "Environment/giant_spider"),
}


def pond(draw, local, i, t):
    image = Image.new("RGBA", (32, 32))
    pen = ImageDraw.Draw(image)
    # Follow the sideways step. The vertical jump keeps its takeoff shadow.
    dx = round(marsh.shuffle_x(t)) if i == 9 else 0
    for y, (x, w, a) in enumerate(
        [(3, 10, 82), (1, 14, 148), (2, 12, 194), (4, 10, 125)]
    ):
        pen.line(
            (8 + x + dx, 24 + y, 7 + x + w + dx, 24 + y),
            fill=regional.rgba(regional.INK, a),
        )
    image.alpha_composite(draw("GinFrog", i, t, local), (0, 3))
    return image


def sheets():
    for species, (kit, path) in ACTORS.items():
        name = Path(path).name
        if name in bodies.BODIES:
            body = bodies.draw(name)
        else:
            body = Image.open(SPRITES / (path + ".png")).convert("RGBA")
        yield species, partial(kit.draw, species, body=body)
        if kit == grazer:
            for dusk in (False, True):
                yield (
                    species + "-Field" + ("-Night" if dusk else ""),
                    partial(kit.draw, species, body=None, dusk=dusk),
                )
        if species == "GinFrog":
            for dusk in (False, True):
                local = regional.frog(dusk)
                yield (
                    species + "-Marsh" + ("-Night" if dusk else ""),
                    partial(pond, kit.draw, local),
                )
        if species == "GroveLanternMoth":
            local = wings.lantern_body()
            yield species + "-Grove", partial(kit.draw, species, body=local)


def build(folder):
    folder.mkdir(exist_ok=True, parents=True)
    rest = folder / "Bodies"
    rest.mkdir(exist_ok=True)
    for name in bodies.BODIES:
        bodies.draw(name).save(rest / ("wild_" + name + ".png"), optimize=True)
    for name, draw in sheets():
        atlas = Image.new("RGBA", (576, 640))
        seen = set()
        rest = draw(0, 0)
        diversity = []
        for i in range(10):
            poses = []
            for j in range(36):
                frame = rest if j in (0, 35) else draw(i, j / 35)
                assert frame.mode == "RGBA" and frame.size == (32, 32)
                poses.append(frame.tobytes())
                atlas.paste(frame, ((j % 18) * 32, (i * 2 + j // 18) * 32))
            signature = tuple(poses)
            assert signature not in seen, (name, i)
            seen.add(signature)
            diversity.append(len(set(poses)))
        assert min(diversity) >= 8, (name, diversity)
        atlas.save(folder / (name + ".png"), optimize=True)
        print(name, diversity)
    titles = {k: m.BEHAVIORS[k] for k, (m, _) in ACTORS.items()}
    assert all(len(set(row)) == 10 for row in titles.values())
    path = (
        folder / "behaviors.json"
        if folder != SHEETS
        else Path(__file__).with_name("behaviors.json")
    )
    path.write_text(json.dumps(titles, ensure_ascii=False, indent=2) + "\n")


if __name__ == "__main__":
    build(Path(sys.argv[1]) if len(sys.argv) > 1 else SHEETS)
