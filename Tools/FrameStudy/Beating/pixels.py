"""Compare the actual 1080p HUD and scene in two still-only Beating walks.
Use the same probe, seed, rate, view and input sheet. Nothing is written to the runs.
"""
import argparse
import csv
import filecmp
from pathlib import Path

import numpy as np
from PIL import Image


def read_rows(path):
    with path.open() as source:
        return list(csv.DictReader(source, delimiter="\t"))


def evidence(folder, sheet):
    if (folder/"done").read_text().strip() != "ok" or not (folder/"design.txt").exists():
        raise SystemExit(f"{folder} is not a completed full-visibility review")
    marks = read_rows(folder/"marks.tsv")
    clocks = read_rows(folder/"clock.tsv")
    if len(marks) != len(sheet) or len(clocks) != len(sheet):
        raise SystemExit(f"Incorrect number of marks in {folder}")
    traces = []
    images = []
    expected_frame = int(clocks[0]["frame"])
    for mark, clock, (name, zone, x, y, tick, keys, spacing, hold) in zip(marks, clocks, sheet):
        if (clock["name"] != name or clock["rate"] != "24" or int(clock["frame"]) != expected_frame
                or abs(float(clock["seconds"]) - expected_frame / 24) > 1e-6):
            raise SystemExit(f"Capture clock mismatch in {folder}/{name}")
        position = [mark[k] for k in ("name", "zone", "x", "y", "level", "tick", "visible")]
        if position != [name, "Overworld."+zone, x, y, "0", tick, "2000"]:
            raise SystemExit(f"{folder} has a different start or sight at {name}")
        trace = read_rows(folder/(name+".tsv"))
        length = 2*int(hold) + len(keys)*int(spacing)
        expected_frame += length + 24
        if len(trace) != length:
            raise SystemExit(f"Expected {length} 24 Hz samples in {folder}/{name}")
        commands = {int(hold)+i*int(spacing): key for i, key in enumerate(keys)}
        for i, row in enumerate(trace):
            if (row["frame"] != str(i) or row["command"] != commands.get(i, "-")
                    or row["camera"] != "14.3438" or row["screen"] != "1920x1080"):
                raise SystemExit(f"Camera or input mismatch in {folder}/{name} on frame {i}")
        traces.append(trace)
        images += [f"{name}.png", f"{name}-{length//2:04d}.png", f"{name}-{length-1:04d}.png"]
    inventory = read_rows(folder/"inventory.tsv")
    if [row["name"]+".png" for row in inventory] != images:
        raise SystemExit(f"Missing inventory records in {folder}")
    return ((folder/"seed.txt").read_text().strip(), marks, traces, images, clocks,
            (folder/"salt-seed.txt").read_text().strip(), inventory)


def pixels(path):
    with Image.open(path) as source:
        if source.size != (1920, 1080):
            raise SystemExit(f"Unexpected screen size in {path}")
        return np.asarray(source.convert("RGB"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("--sheet", type=Path, default=Path(__file__).with_name("pixel-proof.tsv"))
    args = parser.parse_args()
    with args.sheet.open() as source:
        table = list(csv.reader(source, delimiter="\t"))
    if not table or args.before.samefile(args.after):
        raise SystemExit("Supply distinct runs and a populated input sheet")
    (a_save,) = args.before.glob("save-*/*/BeatingCamera.sav.gz")
    (b_save,) = args.after.glob("save-*/*/BeatingCamera.sav.gz")
    if not filecmp.cmp(a_save, b_save, shallow=False):
        raise SystemExit("Different starting saves")
    first = evidence(args.before, table)
    seed, marks, steps, images, clocks, roll, inventory = first
    other = evidence(args.after, table)
    if first != other:
        for mark, a, b in zip(marks, steps, other[2]):
            for left, right in zip(a, b):
                if left != right:
                    raise SystemExit(f"{mark['name']} diverged at frame {left['frame']}. {left} vs {right}")
        for left, right in zip(inventory, other[6]):
            if left != right:
                raise SystemExit(f"Carried inventory differs. {left} vs {right}")
        raise SystemExit("Seed, salt roll stream, presentation clock or initial camera marks differ")
    print(f"Seed {seed}, salt seed {roll}, {len(marks)} walks, {sum(map(len, steps))} matched samples")
    changed = 0
    for name in images:
        a, b = pixels(args.before/name), pixels(args.after/name)
        count = int(np.count_nonzero(np.any(a != b, axis=2)))
        if count:
            changed += count
            print(f"{name}\t{count} differing pixels")
    print(f"{len(images)} screens, {changed} differing RGB pixels of {len(images)*1920*1080}")
    if changed:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
