"""Compare earlier map positions with SampleTraffic snapshots. No game or model.
Each crossing gets every sample in each world, without synchronizing clocks.
The caller must have audited the closed recordings separately.
"""
from argparse import ArgumentParser
from collections import defaultdict
import json
from pathlib import Path
import re

from sample_traffic import read, require, stations, TICKS


def surface(area):
    return re.fullmatch(r"Overworld\.\d+\.\d+\.0", area or "")


def address(row):
    x, y = row["x"] - 30, row["y"] - 3
    require(0 <= x < 20 and 0 <= y < 20, "outside the studied map")
    return f"Overworld.{x}.{y}.0"


def locations(recordings):
    steps, landings = [], []
    remembered = None
    for records in recordings:
        prior = None
        for row in records:
            old, prior = prior, row
            if not old or not row.get("keys"):
                continue
            a, b = old["zone"], row["zone"]
            if surface(a) and b == "WorldMap":
                require(address(row) == a, "unexpected ascent")
                remembered = a, old["x"], old["y"]
            elif a == b == "WorldMap" and address(row) != address(old):
                here = address(row)
                # Nominal landing. Earlier play cannot tell us which squares
                # a different world would block, or about a special arrival.
                steps.append(remembered if remembered and remembered[0] == here else (here, 40, 12))
            elif a == "WorldMap" and surface(b):
                require(address(old) == b, "unexpected descent")
                landings.append((b, row["x"], row["y"]))
    return steps, landings


def stream(root):
    require((root / "closed.json").is_file(), "use a closed recording")
    with (root / "investigator" / "receipts.jsonl").open() as file:
        for row in file:
            yield json.loads(row)["receipt"]


def overlap(worlds, points, radius):
    hits = between = road_samples = 0
    for routes, _, samples, _ in worlds.values():
        road = stations(routes)
        active = defaultdict(list)
        for (tick, _), (role, area, x, y, result) in samples.items():
            if role in {"freight", "traveler"} and result in {"Moved", "Arrived"}:
                active[area].append((tick, x, y))
        for area, x, y in points:
            count = len({tick for tick, i, j in active.get(area, ())
                         if max(abs(i-x), abs(j-y)) <= radius})
            hits += count
            if area in road:
                between += count
                road_samples += len(TICKS)
    schedules = len(worlds) * len(TICKS)
    return dict(positions=len(points), pairs=len(points) * schedules, hits=hits,
                expected=round(hits / schedules, 4), road_pairs=road_samples,
                road_hits=between, road_expected=round(between / schedules, 4))


if __name__ == "__main__":
    args = ArgumentParser(description=__doc__)
    args.add_argument("off")
    args.add_argument("on")
    args.add_argument("--life", nargs="+", action="append", required=True, type=Path,
                      help="Chronological closed sessions for one player. Repeat for another player.")
    opts = args.parse_args()
    roots = [p.resolve() for life in opts.life for p in life]
    require(len(set(roots)) == len(roots), "duplicate recording")
    off, on = read(opts.off), read(opts.on)
    require(all(off[seed][0] == on[seed][0] for seed in off), "unmatched roads")
    journeys = [locations(map(stream, life)) for life in opts.life]
    for index, cohort in enumerate([*journeys, tuple(sum(group, []) for group in zip(*journeys))]):
        for kind, points in zip(("map", "descent"), cohort):
            for radius in (6, 10):
                print(json.dumps(dict(life=index+1 if index < len(journeys) else "all", kind=kind,
                                      radius=radius, off=overlap(off, points, radius),
                                      on=overlap(on, points, radius))))
