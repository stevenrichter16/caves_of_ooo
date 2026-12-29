"""Export the two archived 48 pixels per unit studies outside Unity.

Run python3 -B Tools/Live16x24/Wildlife/build_detail.py OUTPUT_DIR with Pillow
installed to export individual 18 x 2 strips and both atlases.
"""

import json
import sys
from pathlib import Path

import detail_frog
import detail_grazer
from PIL import Image

SOURCE = Path(__file__).resolve().parent
ASSETS = (SOURCE.parents[2] / "Assets").resolve()
DRAW = {"ReedbackGrazer": detail_grazer.draw, "GinFrog": detail_frog.draw}
SIZE = 96
COLUMNS = 18
FRAMES = 36


def build(folder, strips=False):
    folder = folder.expanduser().resolve()
    if folder == ASSETS or ASSETS in folder.parents:
        raise SystemExit("Export wildlife studies outside Unity's Assets directory.")
    names = json.loads((SOURCE / "behaviors.json").read_text())
    folder.mkdir(parents=True, exist_ok=True)
    for name, draw in DRAW.items():
        titles = names[name]
        atlas = Image.new("RGBA", (SIZE * COLUMNS, SIZE * len(titles) * 2))
        neutral = draw(0, 0).tobytes()
        sequences = set()
        for i, title in enumerate(titles):
            frames = []
            for j in range(FRAMES):
                image = draw(i, j / (FRAMES - 1))
                assert image.size == (SIZE, SIZE) and image.mode == "RGBA"
                assert image.getbbox(), (title, j)
                data = image.tobytes()
                if j in (0, FRAMES - 1):
                    assert data == neutral, (title, "rest", j)
                frames.append(data)
                atlas.paste(image, (j % COLUMNS * SIZE, (i * 2 + j // COLUMNS) * SIZE))
            assert tuple(frames) not in sequences and len(set(frames)) >= 10, title
            sequences.add(tuple(frames))
            if strips:
                out = folder / name
                out.mkdir(exist_ok=True)
                bounds = (0, i * 2 * SIZE, atlas.width, (i + 1) * 2 * SIZE)
                atlas.crop(bounds).save(
                    out / f"{i + 1:02}-{title.replace(' ', '-')}.png"
                )
            print(name, title, len(set(frames)), "distinct poses")
        assert len(sequences) == 10
        atlas.save(folder / (name + ".png"))


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit("Usage: build_detail.py OUTPUT_DIR")
    build(Path(sys.argv[1]), strips=True)
