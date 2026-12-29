"""Validate frame-study trials and pool timing samples within each scenario."""
import argparse
import csv
import re
import sys
from math import ceil, isfinite
from pathlib import Path
from statistics import mean, median

LEGACY = ("start", "shore", "rain", "night", "repaint", "wade", "walk", "melee")
EXTRA = ("door", "crowd", "stride")
TURNS = {"turn-dagger": "dagger-turn", "turn-sword": "sword-turn"}
PHASES = LEGACY + EXTRA + tuple(TURNS) + ("town", "cellar")
IDLE = ("start", "shore", "rain", "night", "crowd")
ROUTES = {
    "wade": (28, 16, 3620, "RRRRDDLLUULLRRRRDDLL"),
    "walk": (31, 9, 9010, "RRRRRRRRRRLLLLLLLLLL"),
}
EVENTS = {
    "repaint": ("full", "full", 20),
    "melee": ("AttackMs", "hit", 6),
    "door": ("DoorMs", "door-toggle", 12),
    "stride": ("PackMs", "pack-move", 16),
}
COUNTERS = ("cells", "envWrites", "baseCount", "catalogCount", "views",
            "InputMs", "TurnsMs", "ZoneMs", "PaintMs", "FovMs", "LightMs", "BaseCellsMs",
            "EnvironmentMs", "SidebarMs", "HotbarMs", "RainMs", "AirMs", "AmbientMs",
            "AttackMs", "AttackCoreMs", "DamageMs", "ActorsMs", "ReconcileMs",
            "DoorMs", "PackMs", "CatalogMs", "StepMs", "FogMs",
            "CellMs", "SurfaceMs", "UpperMs", "SwingMs", "BodyReadMs")


def read(folder, phase):
    path = folder / (phase + ".csv")
    with path.open(newline="") as stream:
        rows = [{k: float(v) for k, v in row.items()} for row in csv.DictReader(stream)]
    if not rows or any(not isfinite(r["frameMs"]) or r["frameMs"] <= 0 for r in rows):
        raise ValueError(f"Empty or invalid frame timings in {path}")
    return rows


def movement(folder, phase, rows):
    actions = [r for prev, r in zip(rows, rows[1:]) if r["tick"] != prev["tick"]]
    if phase in ("town", "cellar"):
        x, y, tick, route = rows[0]["x"], rows[0]["y"], 4010, "RRRRLLLLRRRRLLLL"
    else:
        x, y, tick, route = ROUTES[phase]
    if len(actions) != len(route):
        raise ValueError(f"{folder}/{phase} did not complete the route")
    for r, key in zip(actions, route):
        x += (key == "R") - (key == "L")
        y += (key == "D") - (key == "U")
        tick += 10
        if (r["x"], r["y"], r["tick"]) != (x, y, tick):
            raise ValueError(f"{folder}/{phase} unexpected position at tick {tick}")
    return actions


def batches(folder, *, comparison=False):
    """Yield phase and event rows. Split first use per trial before pooling."""
    folder = Path(folder)
    comparing = "compare=True" in (folder / "system.txt").read_text()
    if comparing != comparison:
        raise ValueError(f"{folder} requires {'--check-paint' if comparing else 'timing mode'}")

    if (folder / "town.csv").exists():
        for phase in ("town", "cellar"):
            rows = read(folder, phase)
            yield phase, rows
            yield phase + "-step", movement(folder, phase, rows)
        return

    # A new probe missing the last CSVs is incomplete, even if no events ran.
    first = read(folder, "start")
    extended = "views" in first[0] or any((folder / f"{p}.csv").exists() for p in EXTRA)
    phases = LEGACY + EXTRA if extended else LEGACY
    # The late weapon trials may be skipped individually if staging fails.
    phases += tuple(p for p in TURNS if (folder / f"{p}.csv").exists())
    for phase in phases:
        rows = first if phase == "start" else read(folder, phase)
        if phase in EXTRA and any((r["x"], r["y"], r["tick"]) != (31, 9, 9210) for r in rows):
            raise ValueError(f"{folder}/{phase} expected a stationary player at (31,9), tick 9210")
        if phase in ("crowd", "stride") and any(not r.get("views", 0) >= 33 for r in rows):
            raise ValueError(f"{folder}/{phase} expected at least 33 active views throughout")
        yield phase, rows
        if phase in ROUTES:
            label = phase + "-step"
            actions = movement(folder, phase, rows)
        elif phase in TURNS:
            label = TURNS[phase]
            # Match TurnStudy.BumpTurns. Animation frames and the direct
            # melee benchmark cannot count as input that spent a world turn.
            actions = [r for prev, r in zip(rows, rows[1:])
                       if r["tick"] > prev["tick"] and r["InputMs"] > 0
                       and r["TurnsMs"] > 0 and r["AttackCoreMs"] > 0]
            if len(actions) != 5:
                raise ValueError(f"{folder}/{phase} expected 5 paid turns, found {len(actions)}")
        elif phase in EVENTS:
            field, label, count = EVENTS[phase]
            actions = [r for r in rows if r[field] > 0]
            if len(actions) != count:
                raise ValueError(f"{folder}/{phase} expected {count} events, found {len(actions)}")
        else:
            continue
        yield label, actions
        yield "cold-" + label, actions[:1]
        yield "repeat-hit" if phase == "melee" else "steady-" + label, actions[1:]


def check_paint(folder, log):
    """Require the exact ordered sequence of zero-mismatch full-paint checks."""
    labels = {label for label, _ in batches(folder, comparison=True)}
    phases = [("wade", 20), ("walk", 20)]
    if "door" in labels:
        phases.extend([("door", 12), ("stride", 16)])
    expected = [(phase, i + 1) for phase, count in phases for i in range(count)]
    observed = []
    cells = 0
    for line in Path(log).read_text(errors="replace").splitlines():
        if "[ComparePaint]" not in line:
            continue
        match = re.search(r"\[ComparePaint\] phase=(\w+) step=(\d+) maps=(\d+) cells=(\d+) mismatches=0$", line)
        if not match:
            raise ValueError(f"Unexpected comparison result in {log}: {line}")
        phase, step, maps, count = match.groups()
        if int(maps) == 0 or int(count) != int(maps) * 80 * 25:
            raise ValueError(f"Invalid world coverage in {log}: {line}")
        observed.append((phase, int(step)))
        cells += int(count)
    if observed != expected:
        raise ValueError(f"{log} expected {len(expected)} ordered checks {phases}, saw {observed}")
    print(f"{len(observed)} comparisons, {cells} tilemap cells, 0 mismatches")


def summaries(folders):
    """Yield CSV-ready summary dictionaries. Missing legacy counters stay blank."""
    samples = {}
    for folder in folders:
        for label, rows in batches(folder):
            samples.setdefault(label, []).extend(rows)
    for label, rows in samples.items():
        times = sorted(r["frameMs"] for r in rows)
        n = len(times)
        result = dict(scenario=label, frames=n,
                      fps=1000 / mean(times) if label in PHASES else None,
                      medianMs=median(times), p95Ms=times[ceil(n * .95) - 1],
                      p99Ms=times[ceil(n * .99) - 1], maxMs=times[-1],
                      over60Hz=sum(t > 1000/60 for t in times),
                      over20ms=sum(t > 20 for t in times),
                      over30Hz=sum(t > 1000/30 for t in times))
        for k in COUNTERS:
            result[k] = median(r[k] for r in rows) if all(k in r for r in rows) else None
        # FrameTimingManager returns the last available GPU observation,
        # which can lag input by several frames. Only summarize steady scenes.
        gpu = [r["lastGpuMs"] for r in rows
               if r.get("lastGpuMs", 0) > 0 and isfinite(r["lastGpuMs"])] if label in IDLE else []
        result["lastGpuMs"] = median(gpu) if gpu else None
        yield result


def report(folders, as_csv=False):
    records = list(summaries(folders))
    if as_csv:
        writer = csv.DictWriter(sys.stdout, fieldnames=list(records[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)
        return
    print("scenario            frames   fps   med   p95   p99   max >16.67 >20 >33.33   medians")
    for row in records:
        fps = f"{row['fps']:5.1f}" if row["fps"] is not None else "    -"
        detail = " ".join(f"{k}={row[k]:.2f}" for k in (*COUNTERS, "lastGpuMs") if row[k])
        print(f"{row['scenario']:19} {row['frames']:5} {fps}",
              *(f"{row[k]:5.2f}" for k in ("medianMs", "p95Ms", "p99Ms", "maxMs")),
              *(f"{row[k]:5}" for k in ("over60Hz", "over20ms", "over30Hz")), detail)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--csv", action="store_true", help="write pooled summaries as CSV to stdout")
    mode.add_argument("--check-paint", type=Path, metavar="LOG", help="validate a comparison log and its trial")
    parser.add_argument("trials", type=Path, nargs="+")
    args = parser.parse_args()
    try:
        if args.check_paint:
            if len(args.trials) != 1:
                parser.error("--check-paint requires one comparison trial")
            check_paint(args.trials[0], args.check_paint)
        else:
            report(args.trials, args.csv)
    except (OSError, KeyError, ValueError) as exc:
        parser.error(str(exc))
