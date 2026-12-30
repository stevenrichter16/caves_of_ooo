"""Pool comparable Grovelands day/night trials. Refuse any route deviation."""
import csv
import math
import statistics
import sys
from pathlib import Path

# Tile transitions are the same ones validated by check_grove.py in the film.
def route(location):
    if location == "4.7.0":
        return "R"*11 + "U"*3 + "L"*11 + "D"*3
    return "13RRR9RU99R9ULLLLLLLLLLLD33D"


delta = {"1":(-1,1), "3":(1,1), "9":(1,-1), "R":(1,0), "L":(-1,0), "U":(0,-1), "D":(0,1)}
origins = {"6.5.0": (35,13), "2.8.0": (39,12), "0.0.0": (17,10),
           "7.5.0": (42,15), "1.1.0": (34,16), "4.0.0": (10,13), "4.7.0": (6,13)}


def site(folder):
    # Old archives predate site.txt. They only used the 6.5.0 spring.
    marker = folder / "site.txt"
    name = marker.read_text().strip() if marker.is_file() else "6.5.0"
    if name not in origins:
        raise ValueError(f"{folder} unknown Grovelands location {name!r}")
    return name


def trial(folder, period, phase):
    start = 3010 if period == "day" else 9010
    location = site(folder)
    positions = [(start, *origins[location])]
    if phase == "walk":
        for key in route(location):
            t, x, y = positions[-1]
            dx, dy = delta[key]
            positions.append((t+10, x+dx, y+dy))
    frames, steps = [], []
    index = 0
    with (folder/f"{period}-{phase}.csv").open() as f:
        for row in csv.DictReader(f):
            frame = tuple(float(row[c]) for c in ("frameMs","AirMs","lastGpuMs","ZoneMs","TurnsMs"))
            if not all(math.isfinite(t) for t in frame) or frame[0] <= 0:
                raise ValueError(f"{folder} {period} {phase}, invalid timing")
            actual = tuple(int(row[c]) for c in ("tick","x","y"))
            if actual != positions[index]:
                index += 1
                if index >= len(positions) or actual != positions[index]:
                    raise ValueError(f"{folder} {period} {phase}, unexpected move {index} to {actual}")
                steps.append(frame)
            frames.append(frame)
    if index+1 != len(positions) or not frames:
        raise ValueError(f"{folder} {period} {phase}, incomplete run")
    return frames, steps


def pct(values, p):
    return round(sorted(values)[math.ceil(len(values)*p)-1], 3) if values else ""


def main(paths):
    if not paths:
        raise SystemExit("supply one or more trial directories")
    if not all((path/"done").is_file() for path in paths):
        raise ValueError("unfinished trial")
    if len({(path/"system.txt").read_text() for path in paths}) != 1:
        raise ValueError("different hardware or settings")
    if len({site(path) for path in paths}) != 1:
        raise ValueError("different Grovelands locations")
    report = []
    report.append("period phase frames fps median_ms p95_ms p99_ms max_ms over_60fps_budget over_20ms over_33ms air_p95_ms idle_gpu_p95_ms zone_p95_ms turns_p95_ms".split())
    for period in ("day","night"):
        samples = {"idle": [], "walk": [], "step": []}
        for path in paths:
            for phase in ("idle","walk"):
                frames,steps = trial(path, period, phase)
                samples[phase].extend(frames)
                samples["step"].extend(steps)
        for phase, rows in samples.items():
            frames, air, gpu, zone, turns = zip(*rows)
            fps = round(1000/statistics.mean(frames),2) if phase != "step" else ""
            report.append([period, phase, len(rows), fps, pct(frames,.5), pct(frames,.95), pct(frames,.99),
                          max(frames), *(sum(v>budget for v in frames) for budget in (1000/60,20,1000/30)),
                          pct(air,.95), pct([v for v in gpu if v>0],.95) if phase=="idle" else "",
                          pct(zone,.95), pct(turns,.95)])
    csv.writer(sys.stdout, lineterminator="\n").writerows(report)


if __name__ == "__main__":
    main([Path(p) for p in sys.argv[1:]])
