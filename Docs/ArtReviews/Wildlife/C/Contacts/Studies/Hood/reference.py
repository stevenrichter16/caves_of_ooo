"""Optional rebuild of the included trace and unmodified native gameplay crops."""
from pathlib import Path
from PIL import Image
import csv
import json
import sys

ROUTES = (("bsouth", "15S"), ("bse", "15SE"), ("bsw", "15SW"), ("bagain1-south", "15S"))
SAMPLES = (-25, 0, 55, 90, 140, 195, 256, 360)
SIZE = (64, 64)
OUT = Path(__file__).resolve().parent


def pick(track, ms):
    return max((r for r in track if float(r["ms"]) <= ms), key=lambda r: float(r["ms"]),
               default=track[0])


def main(folder):
    trace = []
    w, h = SIZE
    panel = Image.new("RGB", (w * len(SAMPLES), h * len(ROUTES)))
    for j, (route, label) in enumerate(ROUTES):
        p = folder / route / label
        info = json.loads(p.with_suffix(".json").read_text())
        meta = info["meta"]
        assert (meta["scale"], meta["width"], meta["height"]) == (1, 1280, 800)
        assert (meta["tx"] - meta["ax"], meta["ty"] - meta["ay"]) == (meta["dx"], 1)
        assert meta["ay"] == 6 and meta["ty"] == 7
        frames = info["frames"]
        time = frames[18]["unity"]
        track = []
        for f in frames:
            ms = round((f["unity"] - time) * 1000, 4)
            if ms < -350 or ms > 585:
                continue
            tile, wearer = f["tile"], f["traveler"]
            cel = int(tile["name"].split()[-1]) if tile["name"].startswith("Wild strike 21 ") else -1
            held = wearer["body"]["sprite"]
            assert held in ("Peat Works traveler 0", "Peat Works traveler 4")
            assert not wearer["flip"]
            track.append(dict(route=route, shot=label, dx=meta["dx"], sample=f["sample"],
                              ms=ms, step=f["step"] % 16, cel=cel, flip=int(tile["m00"] < 0),
                              x=round(tile["m03"] * 16), y=round(-tile["m13"] * 16),
                              hurt=int(held.endswith("4")), hoodX=(wearer["x"]-meta["tx"]-.5)*16,
                              hoodUp=(wearer["y"]-25.5)*16))
        trace.extend(track)
        with Image.open(p.with_suffix(".cells.png")) as source:
            for k, ms in enumerate(SAMPLES):
                i = pick(track, ms)["sample"]
                x = (i % 10)*96 + 48 + meta["dx"]*8
                y = (i // 10)*96 + 60
                panel.paste(source.crop((x-w//2, y-h//2, x+w//2, y+h//2)), (k*w, j*h))
    panel.save(OUT / "Reference.png")
    with (OUT / "Trace.csv").open("w", newline="") as f:
        out = csv.DictWriter(f, fieldnames=trace[0], lineterminator="\n")
        out.writeheader()
        out.writerows(trace)


if __name__ == "__main__":
    main(Path(sys.argv[1]))
