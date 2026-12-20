"""Collect fresh private runs in a new directory. Never overwrite recorded evidence."""
import argparse
import csv
from pathlib import Path
import shutil
from xml.etree import ElementTree as ET

from verify_benchmark import EXTRA, FILES, NO_OIL, SEEDS, check_world, digest, read, samples


def write(path, rows):
    with path.open("x", newline="") as handle:
        writer = csv.DictWriter(handle, fieldnames=list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for arg in ("destination", "compact", "extra", "approaches", "fuel"):
        parser.add_argument(arg, type=Path)
    parser.add_argument("continuous", nargs="+", type=Path, help="One or more disjoint runs totaling 32 seeds")
    args = parser.parse_args()
    results = ET.Element("benchmark")
    baseline = samples(args.compact)
    assert set(SEEDS) == baseline.keys()
    summary = [row for seed in SEEDS for row in check_world(seed, baseline[seed])]
    later = {name: [] for name in FILES}
    for mode, folders in (("compact", [args.compact]), ("continuous", args.continuous), ("extra", [args.extra])):
        seen = set()
        for folder in folders:
            for seed, data in samples(folder).items():
                assert seed not in seen, (mode, seed)
                seen.add(seed)
                root = ET.parse(folder / str(seed) / "result.xml").getroot()
                case, = root.iter("test-case")
                assert root.get("result") == "Passed" and case.get("methodname") == "BenchmarkEndurance"
                ET.SubElement(results, "run", mode=mode, world=str(seed), sha256=digest(data)).append(case)
                shared = {name: [r for r in rows if r["day"] <= 1095] for name, rows in data.items()}
                assert digest(shared) == digest(baseline[seed]), (mode, seed)
                for name in FILES:
                    after = [r for r in data[name] if r["day"] > 1095]
                    assert bool(after) == (mode == "extra")
                    later[name].extend(after)
        assert seen == (EXTRA if mode == "extra" else set(SEEDS))
    probes = [r for seed in sorted(NO_OIL | {11}) for r in read(args.approaches / f"approaches-{seed}.csv")]
    dest = args.destination
    dest.mkdir(parents=True, exist_ok=False)
    for name in FILES:
        shutil.copyfile(args.compact / f"{name}.csv", dest / f"{name}.csv")
        write(dest / f"extra-{name}.csv", later[name])
    write(dest / "summary.csv", summary)
    write(dest / "approaches.csv", probes)
    for directory, name in [(args.approaches, "BenchmarkApproaches.xml"),
                            (args.fuel, "BenchmarkLocalFuel.xml"), (args.fuel, "local-fuel.csv")]:
        shutil.copyfile(directory / name, dest / name)
    ET.indent(results)
    (dest / "runs.xml").write_text(ET.tostring(results, encoding="unicode") + "\n")


if __name__ == "__main__":
    main()
