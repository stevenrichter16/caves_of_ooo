"""Summarize one or more player trials, pooling frames within each scenario."""
import argparse
import csv
from math import ceil
from pathlib import Path
from statistics import mean, median

PHASES = ("start", "shore", "rain", "night", "repaint", "wade", "walk", "melee")


def read(folder, phase):
    with (folder / (phase + ".csv")).open() as stream:
        return [{k: float(v) for k, v in row.items()} for row in csv.DictReader(stream)]


def batches(folder):
    if "compare=True" in (folder / "system.txt").read_text():
        raise ValueError("Reference redraws invalidate timings")
    for phase in PHASES:
        rows = read(folder, phase)
        yield phase, rows
        if phase in ("walk", "wade"):
            actions = [r for prev, r in zip(rows, rows[1:]) if r["tick"] != prev["tick"]]
            x, y, tick, route = {
                "wade": (28, 16, 3620, "RRRRDDLLUULLRRRRDDLL"),
                "walk": (31, 9, 9010, "RRRRRRRRRRLLLLLLLLLL"),
            }[phase]
            if len(actions) != len(route):
                raise ValueError(f"{folder}/{phase} did not complete the route")
            for r, key in zip(actions, route):
                x += (key == "R") - (key == "L")
                y += (key == "D") - (key == "U")
                tick += 10
                if (r["x"], r["y"], r["tick"]) != (x, y, tick):
                    raise ValueError(f"{folder}/{phase} unexpected position at {tick}")
            yield phase + "-step", actions
        if phase == "repaint":
            actions = [r for r in rows if r["full"]]
            if len(actions) != 20:
                raise ValueError(f"{folder} did not complete redraws")
            yield "full", actions
        if phase == "melee":
            actions = [r for r in rows if r["AttackMs"]]
            if len(actions) != 6:
                raise ValueError(f"{folder} did not complete attacks")
            yield "cold-hit", actions[:1]
            yield "repeat-hit", actions[1:]


def report(folders):
    samples = {}
    for folder in folders:
        for label, rows in batches(folder):
            samples.setdefault(label, []).extend(rows)
    columns = ["cells", "InputMs", "TurnsMs", "ZoneMs", "FovMs", "LightMs",
               "BaseCellsMs", "EnvironmentMs", "SidebarMs", "RainMs", "AirMs", "AttackMs"]
    print("scenario    frames   fps   med   p95   p99   max >16.67 >20 >33   medians")
    for label, rows in samples.items():
        times = sorted(r["frameMs"] for r in rows)
        n = len(rows)
        fps = f"{1000 / mean(times):5.1f}" if label in PHASES else "    -"
        ranks = [times[ceil(n*p)-1] for p in (.95, .99, 1)]
        counts = [sum(t > limit for t in times) for limit in (1000/60, 20, 1000/30)]
        detail = " ".join(f"{k}={median(r[k] for r in rows):.2f}" for k in columns
                          if any(r[k] > 0 for r in rows))
        print(f"{label:11} {n:5} {fps} {median(times):5.2f}",
              *(f"{x:5.2f}" for x in ranks), *(f"{x:4}" for x in counts), detail)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trials", type=Path, nargs="+")
    report(parser.parse_args().trials)
