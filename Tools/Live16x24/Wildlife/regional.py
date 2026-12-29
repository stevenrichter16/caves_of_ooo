"""Additional daylight and twilight drawings used by PeatWorksRelief."""

import re
from pathlib import Path

from PIL import Image

INK = 0x141826


def rgba(value, alpha=255):
    return (value >> 16, (value >> 8) & 255, value & 255, alpha)


def frog(dusk):
    path = (
        Path(__file__).resolve().parents[3]
        / "Assets/Scripts/Presentation/Rendering/PeatWorksPalette.Copse.cs"
    )
    rows = re.findall(
        r'"([.#a-z]+)"', path.read_text().split("Field(Gin,")[1].split(");")[0]
    )
    assert len(rows) == 13
    palette = dict(
        zip(
            "#whomlgsfc",
            [
                INK,
                0xFFF8CB,
                0xFFDA82,
                0xE08434,
                0x99EBCA,
                0x52A9A1,
                0x29616B,
                0x1B293F,
                0x8AB473,
                0xD5925E,
            ]
            if dusk
            else [
                INK,
                0xFFF8CB,
                0xFFDF83,
                0xE08434,
                0xB9F58B,
                0x5AB982,
                0x306D58,
                0x20343A,
                0x99C54C,
                0xE4AA62,
            ],
        )
    )
    body = Image.new("RGBA", (16, 16))
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c != ".":
                body.putpixel((x, y + 3), rgba(palette[c]))
    return body
