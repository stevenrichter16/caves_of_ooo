"""Native poses from the Peat Works field painter. Top left, including shadow."""
import re
from pathlib import Path

from PIL import Image

from regional import INK, rgba


def bank_body(species, dusk):
    slot = {"Reedfrog": "ReedFrog", "Viper": "Adder"}[species]
    path = Path(__file__).resolve().parents[3] / (
        "Assets/Scripts/Presentation/Rendering/PeatWorksPalette.East.cs"
    )
    marks = path.read_text().split(f"Field({slot},")[1].split(");")[0]
    rows = re.findall(r'"([.#a-z]+)"', marks)
    assert len(rows) == (12 if species == "Reedfrog" else 17)
    assert all(len(row) == 16 for row in rows)
    ink = {
        "#": INK, "w": 0xFFF8CB, "o": 0xE08434,
        "h": 0xFFDA82 if dusk else 0xFFDF83,
        "m": 0x99EBCA if dusk else 0xB9F58B,
        "l": 0x52A9A1 if dusk else 0x5AB982,
        "g": 0x29616B if dusk else 0x306D58,
        "s": 0x1B293F if dusk else 0x20343A,
        "f": 0x8AB473 if dusk else 0x99C54C,
        "r": 0xFF575B if dusk else 0xE33849,
        "c": 0xD5925E if dusk else 0xE4AA62,
    }
    im = Image.new("RGBA", (16, 24))
    for y, (left, width, alpha) in enumerate(((3, 10, 82), (1, 14, 148),
                                               (2, 12, 194), (4, 10, 125)), 20):
        im.paste(rgba(INK, alpha), (left, y, left + width, y + 1))
    for y, row in enumerate(rows, 23 - len(rows)):
        for x, value in enumerate(row):
            if value != ".":
                im.putpixel((x, y), rgba(ink[value]))
    return im
