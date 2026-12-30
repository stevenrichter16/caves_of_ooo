"""Build the game's pixel animation sheets. Run with Python 3 and Pillow."""

import json
import sys
from functools import partial
from pathlib import Path

import banks
import bodies
import close
import grazer
import marsh
import pack
import regional
import serpents
import shore
import sting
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
RESIDENTS = {
    "Viper": serpents, "SariSnake": serpents, "Scorpion": sting,
    "Magpie": shore, "Reedfrog": shore,
}


def resident_bodies():
    """Use the same native cells as the field, including the actual local shadows."""
    def cell(path, x=0):
        with Image.open(SPRITES / (path + ".png")) as source:
            return source.crop((x, 0, x + 16, 24)).convert("RGBA")

    yield "Viper", cell("Live16x24/north-works", 96)
    yield "SariSnake", serpents.sari_body()
    yield "Scorpion", sting.stand().crop((0, 0, 16, 24))
    yield "Magpie", shore.magpie_body()
    yield "Reedfrog", cell("Live16x24/reedfrog")
    yield "SariSnake-Field", serpents.bands_body()
    for dusk in (False, True):
        suffix = "-Night" if dusk else ""
        yield "Viper-Field" + suffix, banks.bank_body("Viper", dusk)
        yield "Reedfrog-Marsh" + suffix, banks.bank_body("Reedfrog", dusk)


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
    for name, body in resident_bodies():
        species = name.partition("-")[0]
        yield name, partial(RESIDENTS[species].draw, species, body=body)


def close_quarters(folder):
    # Keep these in the same order as FieldBehaviorArt.Watch.CloseRow.
    context = folder / "Context"
    context.mkdir(exist_ok=True)
    strips = (
        (close.pounce, "furrowstalker", pack.Stage),
        (close.lure, "pricklebrow_gecko", marsh.Pen),
        (close.stalk, "pricklebrow_gecko", marsh.Pen),
        (close.silver_catch, "riverwarden", marsh.Pen),
    )
    atlas = Image.new("RGBA", (576, 64 * len(strips)))
    for row, (act, species, stage) in enumerate(strips):
        body = bodies.draw(species)
        seen = set()
        for j in range(36):
            pen = stage()
            if j in (0, 35):
                pen.im.paste(body, (8, 8))
            else:
                act(pen, body, j / 35)
            x0, y0, x1, y1 = pen.im.getbbox()
            assert 8 <= x0 and x1 <= 24 and 4 <= y0 and y1 <= 28, (act.__name__, j)
            seen.add(pen.im.tobytes())
            atlas.paste(pen.im, (32 * (j % 18), 64 * row + 32 * (j // 18)))
        assert len(seen) >= 8, act.__name__
    atlas.save(context / "CloseQuarters.png", optimize=True)


def herd_sheet(folder, name, draw, rest):
    """Two actions can pass through a neighbor directly in front of a grazer."""
    atlas = Image.new("RGBA", (576, 128))
    for row, index in enumerate((0, 8)):
        poses = set()
        for j in range(36):
            frame = rest if j in (0, 35) else draw(index, j / 35, herd=True)
            x, y, right, bottom = frame.getbbox()
            assert x >= 8 and right <= 24 and y >= 4 and bottom <= 28, (name, index, j)
            poses.add(frame.tobytes())
            atlas.paste(frame, (32 * (j % 18), 64 * row + 32 * (j // 18)))
        assert len(poses) >= 8, (name, index)
    atlas.save(folder / "Context" / (name + "-Herd.png"), optimize=True)


def build(folder):
    folder.mkdir(exist_ok=True, parents=True)
    rest = folder / "Bodies"
    rest.mkdir(exist_ok=True)
    for name in bodies.BODIES:
        bodies.draw(name).save(rest / ("wild_" + name + ".png"), optimize=True)
    serpents.sari_body().save(rest / "wild_sari_snake.png", optimize=True)
    shore.magpie_body().save(rest / "wild_magpie.png", optimize=True)
    sting.stand().save(rest / "wild_scorpion.png", optimize=True)
    close_quarters(folder)
    for name, draw in sheets():
        atlas = Image.new("RGBA", (576, 640))
        seen = set()
        rest = draw(0, 0)
        if name.startswith("ReedbackGrazer"):
            herd_sheet(folder, name, draw, rest)
        diversity = []
        for i in range(10):
            poses = []
            for j in range(36):
                frame = rest if j in (0, 35) else draw(i, j / 35)
                assert frame.mode == "RGBA" and frame.size == (32, 32)
                if name.startswith("GinFrog") and i == 5 and 10 <= j <= 26:
                    # Sleepy Pile. No strip of scenery between the brood
                    # and the adult as the eyes close under their weight.
                    alpha = frame.getchannel("A")
                    _, top, _, bottom = alpha.getbbox()
                    assert all(alpha.getprojection()[1][top:bottom]), (name, i, j)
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
    titles.update({k: m.BEHAVIORS[k] for k, m in RESIDENTS.items()})
    assert all(len(set(row)) == 10 for row in titles.values())
    path = (
        folder / "behaviors.json"
        if folder != SHEETS
        else Path(__file__).with_name("behaviors.json")
    )
    path.write_text(json.dumps(titles, ensure_ascii=False, indent=2) + "\n")


if __name__ == "__main__":
    build(Path(sys.argv[1]) if len(sys.argv) > 1 else SHEETS)
