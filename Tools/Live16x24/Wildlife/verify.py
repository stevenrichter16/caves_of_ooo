"""Rebuild native wildlife in a temporary directory and verify what Unity imports.

Run with Python 3, Pillow and optionally --baseline GIT_REV for pixel counts.
Compare all sheets present at the baseline, including regional variants.
"""

import argparse
import contextlib
from io import BytesIO
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

from PIL import Image

import build


def require(ok, message):
    if not ok:
        raise ValueError(message)


def decoded(source, size):
    with Image.open(source) as image:
        require(image.size == size and image.mode == "RGBA", f"{source}: expected {size} RGBA")
        return image.copy()


def check_import(path):
    meta = Path(str(path) + ".meta")
    fields = {s.strip() for s in meta.read_text().splitlines()}
    expected = {
        "enableMipMap: 0", "filterMode: 0", "wrapU: 1", "wrapV: 1",
        "spritePixelsToUnits: 16", "textureCompression: 0",
        "isReadable: 1",
        "spritePivot: {x: 0.5, y: 0.5}",
    }
    require(expected <= fields, f"{meta}: missing {sorted(expected - fields)}")


def at_revision(rev, path):
    spec = f"{rev}:{path.relative_to(build.ROOT).as_posix()}"
    return subprocess.check_output(["git", "show", spec], cwd=build.ROOT)


def check_atlas(atlas, name, roots, compact=False):
    # A long reach stays available with a neighbor behind the actor.
    # Only Beetle Stalk checks both sides in Watch.CloseRow.
    rightward = name == "Furrowstalker" or name.startswith("ReedbackGrazer-Field")
    reaches = {
        "Furrowstalker": (2,), "Riverwarden": (2,), "PrickleBrowGecko": (3,),
        "ReedbackGrazer": (0, 8), "ReedbackGrazer-Field": (0, 8),
        "ReedbackGrazer-Field-Night": (0, 8),
    }
    for row, rest in enumerate(roots):
        for j in range(36):
            x, y = 32 * (j % 18), 64 * row + 32 * (j // 18)
            frame = atlas.crop((x, y, x + 32, y + 32))
            label = f"{name}, row {row}, pose {j}"
            box = frame.getchannel("A").getbbox()
            require(box, f"{label}: empty")
            if j in (0, 35):
                require(frame.tobytes() == rest, f"{label}: rest mismatch")
            if name.startswith("ReedbackGrazer") and row == 2:
                # Swat a Fly needs room for the insect behind the tail, on
                # either facing. Keep both wingtips inside the active row.
                require(box[0] > 0 and box[2] < 32 and box[1] >= 4, f"{label}: clipped fly {box}")
            if (compact or name.startswith("GroveLanternMoth")
                    or name.partition("-")[0] in build.RESIDENTS
                    or name in ("GiantSpider", "SimaSteward", "BrittleHound", "CaveBat")):
                l, t, r, b = box
                require(l >= 8 and r <= 24 and t >= 4 and b <= 28, f"{label}: outside cell {box}")
            elif row in reaches.get(name, ()):
                require(box[0] >= 8 if rightward else box[2] <= 24, f"{label}: crosses rear boundary")


def verify(export, rev):
    root = build.SHEETS
    manifest = Path(build.__file__).with_name("behaviors.json")
    names = json.loads(manifest.read_bytes())
    require((export / manifest.name).read_bytes() == manifest.read_bytes(), "Manifest differs")
    require(len(build.ACTORS) == 10 and len(build.RESIDENTS) == 5, "Unexpected cast size")
    require(list(names) == [*build.ACTORS, *build.RESIDENTS], "Unexpected cast or order")
    for species, actions in names.items():
        require(len(actions) == len(set(actions)) == 10, f"{species}: expected ten unique gestures")
    if rev:
        prior_names = json.loads(at_revision(rev, manifest))
        require(len(prior_names) in (10, 15)
                and list(prior_names.items()) == list(names.items())[:len(prior_names)],
                "Baseline behavior order changed")

    expected = {p.relative_to(export) for p in export.rglob("*.png")}
    installed = {p.relative_to(root) for p in root.rglob("*.png")}
    require(installed == expected, f"Generated / installed mismatch: {installed ^ expected}")
    for file in sorted(expected):
        check_import(root / file)
        with Image.open(export / file) as source:
            current = decoded(root / file, source.size)
            require(source.mode == "RGBA" and source.tobytes() == current.tobytes(),
                    f"{file}: installed pixels differ from generator")
            if file.parent.name == "Bodies":
                size = {"wild_sari_snake.png": (16, 24), "wild_magpie.png": (16, 24),
                        "wild_scorpion.png": (80, 24)}.get(file.name, (16, 16))
                require(source.size == size, f"{file}: unexpected body size")
                if file.name == "wild_scorpion.png":
                    frames = [source.crop((x, 0, x+16, 24)) for x in range(0, 80, 16)]
                    require(len({c.tobytes() for c in frames}) == 5, "Missing scorpion stand cel")
                    for x in (5, 8):
                        require(len({c.getpixel((x, 15)) for c in frames}) == 1 and
                                frames[0].getpixel((x, 15))[3] == 255, "Drifting scorpion eye")

    sheets = sorted(p for p in expected if len(p.parts) == 1)
    regional = {"GinFrog-Marsh", "GinFrog-Marsh-Night", "GroveLanternMoth-Grove",
                "ReedbackGrazer-Field", "ReedbackGrazer-Field-Night",
                "Viper-Field", "Viper-Field-Night", "Reedfrog-Marsh",
                "Reedfrog-Marsh-Night", "SariSnake-Field"}
    require({p.stem for p in sheets} == set(names) | regional, "Unexpected primary or regional sheets")
    rest = {}
    native = dict(build.resident_bodies())
    for file in sheets:
        name = file.stem
        atlas = decoded(root / file, (576, 640))
        rest[name] = atlas.crop((0, 0, 32, 32)).tobytes()
        if name.partition("-")[0] in build.RESIDENTS:
            centered = Image.new("RGBA", (32, 32))
            centered.paste(native[name], (8, 4))
            require(rest[name] == centered.tobytes(), f"{name}: standing body differs")
        check_atlas(atlas, name, [rest[name]] * 10)
        if rev and name.partition("-")[0] in prior_names:
            prior = decoded(BytesIO(at_revision(rev, root / file)), atlas.size)
            # Each gesture occupies two consecutive rows of 18 frames.
            counts = []
            for row in range(10):
                box = (0, 64 * row, 576, 64 * (row + 1))
                a, b = prior.crop(box).tobytes(), atlas.crop(box).tobytes()
                counts.append(sum(a[i:i + 4] != b[i:i + 4] for i in range(0, len(a), 4)))
            print(name, sum(counts), "changed RGBA pixels by gesture", *counts)

    close = ["Furrowstalker", "PrickleBrowGecko", "PrickleBrowGecko", "Riverwarden"]
    contexts = {"CloseQuarters": close}
    contexts.update({n + "-Herd": [n, n] for n in rest if n.startswith("ReedbackGrazer")})
    for key, owners in contexts.items():
        atlas = decoded(root / "Context" / (key + ".png"), (576, 64 * len(owners)))
        check_atlas(atlas, key, [rest[n] for n in owners], compact=True)
    compact = {Path("Context") / (n + ".png") for n in contexts}
    bodies = {Path("Bodies") / ("wild_" + n + ".png") for n in build.bodies.BODIES}
    bodies.update(Path("Bodies") / ("wild_" + n + ".png") for n in ("sari_snake", "magpie", "scorpion"))
    require(set(sheets) | compact | bodies == expected, "Unexpected context or body textures")
    print(f"Verified {len(expected)} textures, {len(names)*10} gestures, "
          f"{len(sheets)*360:,} regular and 360 compact poses.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--baseline", help="Local Git revision to compare with the installed sheets")
    args = parser.parse_args()
    if args.baseline is not None:
        args.baseline = subprocess.check_output(
            ["git", "rev-parse", "--verify", "--end-of-options", args.baseline + "^{commit}"],
            cwd=build.ROOT, text=True,
        ).strip()
    with TemporaryDirectory() as tmp:
        with contextlib.redirect_stdout(sys.stderr):
            build.build(Path(tmp))
        verify(Path(tmp), args.baseline)
