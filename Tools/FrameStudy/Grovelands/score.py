"""Validate matched trials, then separate the first address load from a revisit.

Usage: python3 -B score.py OUT baseline=/path/to/run1 new=/path/to/run2 ...
Put the hash of the common probe and the product commit above each run.
The same FrameStudy CSV validator also checks the optional forced draws.
"""
import argparse
import csv
from collections import Counter, defaultdict
from pathlib import Path
import sys

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent / "Beating"))
from timings import HEADER, SECTIONS, read_table, stats, study, verify


def files(folder, name, rows):
    with (folder / name).open("w") as file:
        csv.writer(file, delimiter="\t", lineterminator="\n").writerows(rows)


def separate(data, table, folder):
    result = defaultdict(list)
    with (folder / "startup.tsv").open() as file:
        startup, = list(csv.DictReader(file, delimiter="\t"))
    for key, value in startup.items():
        result["all", key].append(float(value))

    visited = set()
    for name, (zone, *_rest) in table.items():
        phase = "return" if zone in visited else "cold"
        visited.add(zone)
        for label, values in (
                (phase, data[name, "cold"]),
                (phase + "SecondFrame", data[name, "entry"][1:]),
                ("idle", data[name, "idle"]),
                ("walk", data[name, "walk"]),
                ("move", data[name, "move"])):
            if not values:
                raise ValueError(f"Empty timing section in {folder} {name} {label}")
            result[name, label].extend(values)
            result["all", label].extend(values)
    return result


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    parser.add_argument("runs", nargs="+")
    parser.add_argument("--table", type=Path, default=here / "timing.tsv")
    parser.add_argument("--compare", action="store_true")
    parser.add_argument("--check-overlap", action="store_true")
    args = parser.parse_args()
    table = read_table(args.table)
    rows = [HEADER]
    costs = [["build", "trial", "route", "tick", "x", "y", "level", "frameMs", *SECTIONS]]
    sources = [["build", "trial", "revision", "probe", "folder"]]
    reference = None
    sums = defaultdict(list)
    count = Counter()
    commits = {}
    paths = set()
    for arg in args.runs:
        label, name = arg.split("=", 1)
        folder = Path(name).absolute()
        if folder.resolve() in paths:
            raise ValueError(f"Duplicate run {name}")
        paths.add(folder.resolve())
        if (folder / "design.txt").exists() or not (folder / "seed.txt").is_file():
            raise ValueError(f"Unverified sight or seed {name}")
        if args.check_overlap and (folder / "exclusive.txt").read_text().strip() != "clear":
            raise ValueError(f"Concurrent benchmark {name}")
        product = (folder.parent / "commit.txt").read_text().strip()
        probe = (folder.parent / "probe.txt").read_text().strip()
        verify(name, product, commits.setdefault(label,product))
        state, data, moves = study(folder, table, args.compare)
        match = (probe, state)
        if reference is None:
            reference = match
        verify(name, match, reference)
        count[label] += 1
        n = count[label]
        sources.append([label, n, product, probe, folder.name])
        if args.compare:
            continue
        for zone, t, x, y, height, frame, *sections in moves:
            costs.append([label,n,zone,t,x,y,height,frame,*sections])
        for (zone, phase), samples in separate(data, table, folder).items():
            rows.append([label,n,zone,phase,*stats(samples)])
            sums[label,zone,phase].extend(samples)
    if len(set(count.values())) != 1:
        raise ValueError(f"Unpaired trials: {count}")
    for (label, zone, phase), samples in sums.items():
        rows.append([label,"all",zone,phase,*stats(samples)])
        if zone=="all":
            print(*rows[-1],sep="\t")
    args.output.mkdir(parents=True,exist_ok=True)
    files(args.output,"runs.tsv",sources)
    system,marks,traces = reference[1]
    (args.output / "system.txt").write_text(system+"\n")
    (args.output / "marks.tsv").write_text("name\tzone\tx\ty\tlevel\ttick\tseason\train\tcamera\txWorld\tyWorld\tscreen\n"+"\n".join(marks)+"\n")
    files(args.output,"steps.tsv",[["name","index","tick","x","y","level"]]+
          [[name,k,*pos] for name,trace in traces.items() for k,pos in enumerate(trace)])
    if not args.compare:
        files(args.output,"frames.tsv",rows)
        files(args.output,"movement.tsv",costs)


if __name__ == "__main__":
    main()
