"""Fit Morrowfast's existing painted props to their flat-map collision footprints."""
import json
from pathlib import Path

from PIL import Image, ImageChops, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SCENE = ROOT / "Assets/Resources/SceneArt/Morrowfast"
OUTPUT = ROOT / "Assets/Resources/Sprites/Live16x24/morrowfast-furniture.png"
W, H = 16, 24


def cut_tiles(prop):
    points = [(p["x"], p["y"]) for p in prop["footprint"]]
    left, top = min(x for x, y in points), min(y for x, y in points)
    width = (max(x for x, y in points) - left + 1) * W
    height = (max(y for x, y in points) - top + 1) * H
    shape = Image.new("L", (width + 8, height + 8))
    for x, y in points:
        u, v = 4 + (x - left) * W, 4 + (y - top) * H
        shape.paste(255, (u, v, u + W, v + H))
    # Inset only the outside of the joined silhouette. Open cells keep their turf.
    rim = shape.filter(ImageFilter.MinFilter(3))
    face = shape.filter(ImageFilter.MinFilter(7))
    stone = prop["kind"] in ("oven", "cistern") or prop["id"] == "inn-outdoor-stove"
    base, lip, dark = ((91, 85, 72), (151, 139, 111), (43, 43, 36)) if stone else (
        (104, 78, 49), (169, 130, 77), (51, 39, 32))
    board = Image.new("RGBA", shape.size)
    board.paste(dark, mask=rim)
    top_edge = ImageChops.subtract(rim, ImageChops.offset(rim, 0, 2))
    left_edge = ImageChops.subtract(rim, ImageChops.offset(rim, 1, 0))
    board.paste(lip, mask=ImageChops.lighter(top_edge, left_edge))
    board.paste(base, mask=face)

    with Image.open(SCENE / "Art/sprites" / (prop["id"] + "-sprite.png")) as original:
        # Keep the original cloth, boards, pots and masonry recognizable at play scale.
        art = original.convert("RGBA").resize((width, height), Image.Resampling.LANCZOS)
    surface = Image.new("RGBA", shape.size)
    surface.paste(art, (4, 4))
    board.paste(surface, mask=ImageChops.multiply(face, surface.getchannel("A")))
    for x, y in points:
        u, v = 4 + (x - left) * W, 4 + (y - top) * H
        yield board.crop((u, v, u + W, v + H))


def main():
    definition = json.loads((SCENE / "definition.json").read_text())
    tiles = [tile for prop in definition["owners"]
             if prop["blocksMovement"] and not prop.get("roomId") and len(prop["footprint"]) > 1
             for tile in cut_tiles(prop)]
    atlas = Image.new("RGBA", (W * len(tiles), H))
    for index, tile in enumerate(tiles):
        atlas.paste(tile, (index * W, 0))
    atlas.save(OUTPUT, optimize=True)


if __name__ == "__main__":
    main()
