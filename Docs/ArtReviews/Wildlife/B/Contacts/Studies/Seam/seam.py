"""Common lantern moth study. Run with python3 -B seam.py and Pillow.

Source.png holds both native source rows. Control.png is the unmodified
screen reference. Only the two study sheets in this directory are written.
"""
from pathlib import Path
from statistics import mean

from PIL import Image

HERE = Path(__file__).resolve().parent
INK = (22, 27, 24, 255)
OLD = {"v": (153, 160, 140, 255), "b": (129, 119, 87, 255)}

# Common moth, Bump only. Each run is (x, y, expected old letters).
# The original labels are from Profiles/nocturne.py. Offsets are measured
# from the top left of each unmirrored 32 x 32 attack drawing.
DARK = {
    0: [(11, 14, "v"), (10, 15, "bvvb")],
    1: [(11, 14, "v"), (10, 15, "bvvb")],
    2: [(14, 13, "vv")],
    5: [(15, 13, "vv"), (15, 14, "bvvv")],
    6: [(15, 14, "vv"), (15, 15, "bvvv")],
}


def common_bump(poses):
    """Apply to a copy of the common moth's take 0, before _paint."""
    adjusted = list(poses)
    for idx, changes in DARK.items():
        ox, oy, rows = poses[idx]
        lines = rows.split()
        for x, y, old in changes:
            i, j = y - oy, x - ox
            assert lines[i][j:j + len(old)].lower() == old
            lines[i] = lines[i][:j] + "#" * len(old) + lines[i][j + len(old):]
        adjusted[idx] = ox, oy, "\n".join(lines)
    return adjusted


def plates():
    source = Image.open(HERE / "Source.png").convert("RGBA")
    assert source.size == (352, 64)
    common = source.crop((0, 0, 352, 32))
    trial = common.copy()
    control = []
    expected = set()
    for i in range(10):
        left = (i + 1) * 32  # First column is the rest body.
        control.append(common.crop((left, 0, left + 32, 32)))
        for x, y, old in DARK.get(i, ()):
            for offset, symbol in enumerate(old):
                p = left + x + offset, y
                assert trial.getpixel(p) == OLD[symbol]
                trial.putpixel(p, INK)
                expected.add(p)
    assert trial.getchannel("A").tobytes() == common.getchannel("A").tobytes()
    changed = {(x, y) for y in range(32) for x in range(352)
               if common.getpixel((x, y)) != trial.getpixel((x, y))}
    assert changed == expected
    plate = Image.new("RGBA", (352, 96))
    plate.paste(common, (0, 0))
    plate.paste(trial, (0, 32))
    plate.paste(source.crop((0, 32, 352, 64)), (0, 64))
    plate.save(HERE / "Plates.png")
    print("Changed source pixels", len(changed))
    return control


def screen(row, column, x, y):
    # Gameplay has a horizontal reflection in 08CE and a one-pixel retreat
    # in the first three attack drawings of 08CM.
    u = 31 - x if row == 1 else x
    return column * 80 + 24 + u + int(row == 2), row * 66 + 17 + y


def projection(reference, control):
    # Interpolate the screen color of existing outline ink at either end
    # of the same source row. The resulting appearance is an estimate.
    result = reference.copy()
    for row, sequence in enumerate(((0, 1, 2), (0, 1, 2), (5, 6, 2))):
        for col, pose in enumerate(sequence, 1):
            cel = control[pose]
            for x, y, old in DARK[pose]:
                end = x + len(old)
                left = max(a for a in range(x) if cel.getpixel((a, y)) == INK)
                right = min(a for a in range(end, 32) if cel.getpixel((a, y)) == INK)
                lc = reference.getpixel(screen(row, col, left, y))
                rc = reference.getpixel(screen(row, col, right, y))
                for u in range(x, end):
                    color = tuple(round((a * (right - u) + b * (u - left)) / (right - left))
                                  for a, b in zip(lc, rc))
                    result.putpixel(screen(row, col, u, y), color)
    return result


def compare():
    reference = Image.open(HERE / "Control.png").convert("RGB")
    assert reference.size == (560, 264)
    result = projection(reference, plates())
    panel = Image.new("RGB", (560, 66 * 7))
    for row, shot in enumerate(("08CW", "08CE", "08CM")):
        box = 0, row * 66, 560, (row + 1) * 66
        panel.paste(reference.crop(box), (0, 132 * row))
        panel.paste(result.crop(box), (0, 132 * row + 66))
        # Difference between adjacent rows at the last two seam pixels.
        x, y, _ = DARK[5 if row == 2 else 0][-1]
        values = []
        for frame in (reference, result):
            gray = frame.convert("L")
            gaps = [gray.getpixel(screen(row, 1, u, y + 1)) -
                    gray.getpixel(screen(row, 1, u, y)) for u in (x + 2, x + 3)]
            values.append(mean(gaps))
        print(shot, "captured and estimated differences", *values)
    panel.paste(reference.crop((0, 198, 560, 264)), (0, 396))
    panel.save(HERE / "Dust.png")


if __name__ == "__main__":
    compare()
