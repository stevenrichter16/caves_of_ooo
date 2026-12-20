"""Audit ten years of trade across the benchmark worlds, with or without reloads."""
import argparse
from collections import Counter, defaultdict
from pathlib import Path
import re
import shutil
from xml.etree import ElementTree as ET

from collect_benchmark import write
from verify_benchmark import (ARCHIVE, COUNTS, FILES, FOOD, FUEL, IRON, OIL, PRICES, SALT, SEEDS,
                              STUDY, SWAP, balances, check_world, compare_pilot, digest, index,
                              read, samples, without)

DECADE = ARCHIVE / "Decade"
END = 3650
JOURNALS = FILES + ("stocks",)
# First measurement is the work stopped by a booking suspension. Others
# describe downstream uses which must recover at the same rate.
WORK = {
    OIL: ("oil", "ink"), IRON: ("spikes", "blanks", "reclaimed"),
    FUEL: ("fuel", "lunch", "roasts"), FOOD: ("rations", "supper"),
    SWAP: ("barter", "meals"), SALT: ("salt", "preserved"),
}


def check_late(seed, data, groups):
    """Compare at equal points of the two-day cycle, including odd anniversaries."""
    visits = index(data["routes"], "day", "service")
    wallets = defaultdict(list)
    for person in data["accounts"]:
        wallets[person["day"]].append(person)
    assert [s["day"] for s in data["stocks"]] == [w["day"] for w in data["worlds"]], seed
    settled = {}
    for w, s in zip(data["worlds"], data["stocks"]):
        day = w["day"]
        detail = seed, day
        by_line = {name: visits[day, name] for name in PRICES}
        # Counter income includes local stock used before the first trip.
        # The 18-dram records fee is independent of the landed ink quote.
        oil, iron, fuel, salt = (by_line[k] for k in (OIL, IRON, FUEL, SALT))
        fees = (oil["used"] * 12 + oil["backUsed"] * 18 + iron["used"] * 12
                + (fuel["completed"] or 0) * 20 + salt["used"] * 14 - w["discounts"])
        assert s["customerFees"] == fees, (detail, s["customerFees"], fees)
        assert s["cancellations"] == 0 and s["unfilledTickets"] >= 0, detail
        assert 0 < s["active"] <= w["appointments"], detail
        assert s["waitingRations"] == by_line[FOOD]["accepted"] - by_line[FOOD]["used"], detail
        if groups[FOOD] == "no outlet" and day:
            assert s["heldByTally"] == 1, detail
        if day < 130:
            continue
        if day % 2 == 0:
            assert s["changedBalances"] == s["netUnits"] == s["inputChanges"] == 0, detail
            assert w["travelling"] == 0, detail
        state = (balances(wallets[day]), without(s, {"day", "customerFees"}),
                 tuple(w[k] for k in ("live", "travelling", "appointments", "fruitHeld")),
                 [(r["seller"], r["buyer"], r["porter"], r["stock"], r["retain"], r["target"], r["returnsDue"])
                  for r in by_line.values()])
        assert state == settled.setdefault(day % 2, state), ("phase drift", detail)
        # Compare every count, not just trip starts, over entire two-year
        # intervals. This also tests all the annual cutoffs mid-journey.
        for name, r in by_line.items():
            if groups[name] == "sustained":
                assert r["windows"] == r["dispatch"], (detail, name)
            if r["porter"] and day % 2 == 0:
                assert r["windows"] == day // 2, (detail, name)
            if day == END:
                before = visits[day - 10, name]
                expected = 5
            elif day % 365 == 0 and day > 730:
                before = visits[day - 730, name]
                expected = 365
            else:
                continue
            delta = expected if groups[name] == "sustained" else 0
            assert all(r[k] - before[k] == delta for k in COUNTS), (detail, name)


def analyze(data):
    prior = samples(STUDY)
    assert set(data) == set(SEEDS) and len(data) == 32
    summary = []
    for seed in SEEDS:
        rows = data[seed]
        shared = {name: [r for r in rows[name] if r["day"] <= 1095] for name in FILES}
        assert digest(shared) == digest(prior[seed]), ("changed three-year history", seed)
        result = check_world(seed, rows, END)
        check_late(seed, rows, {r["service"]: r["result"] for r in result})
        summary.extend(result)
    compare_pilot(data[64], mode="continuous")
    assert [(r["seed"], r["service"], r["result"]) for r in summary] == [
        (r["seed"], r["service"], r["result"]) for r in read(STUDY / "summary.csv")]
    return summary


def annual_totals(data):
    """Sum cumulative counters, then take year-on-year differences."""
    totals = defaultdict(Counter)
    for rows in data.values():
        for name, columns in [
            ("routes", (*COUNTS, "price", "returnPrice", "wages", "returnWages")),
            ("stocks", ("customerFees",)),
            ("worlds", ("discounts", "roasts", "reclaimed", "oilHarvest", "pulpHarvest", "resinHarvest",
                        "meatHarvest", "saltHarvest", "fruitHarvest")),
        ]:
            for r in rows[name]:
                if r["day"] % 365 == 0:
                    totals[r["day"]].update({k: r[k] for k in columns})
    # The opening snapshot already includes some dispatches at tick zero.
    previous = Counter()
    result = []
    for day in range(365, END + 1, 365):
        now = totals[day]
        result.append({"year": day // 365, **{k: now[k] - previous[k] for k in now}})
        previous = now
    return result


def recovery_checks(rows, data, summary):
    """Only the continuous runs receive interventions, after the last sample."""
    active = defaultdict(list)
    for result in summary:
        if result["result"] == "sustained":
            active[result["seed"]].append(result["service"])
    by_seed = defaultdict(list)
    for row in rows:
        by_seed[row["seed"]].append(row)
    assert by_seed.keys() == data.keys()
    for seed, samples_after in by_seed.items():
        before = samples_after[0]
        terminal = data[seed]["worlds"][-1]
        assert len(samples_after) == 1 + 4 * len(active[seed])
        assert before["closed"] == "none" and before["day"] == terminal["day"]
        assert all(r["drams"] == terminal["drams"] for r in samples_after), seed
        for r in data[seed]["routes"][-6:]:
            line = r["service"]
            main, back = WORK[line][:2]
            assert before[main] == (r["back"] if line == SWAP else r["used"]), (seed, line)
            assert before[back] == (r["used"] if line == SWAP else r["backUsed"]), (seed, line)
        assert before["roasts"] == terminal["roasts"] and before["reclaimed"] == terminal["reclaimed"]
        for i, service in enumerate(active[seed]):
            period = samples_after[1 + i * 4:5 + i * 4]
            early, stopped, warm, stable = period
            assert [r["day"] - before["day"] for r in period] == [10, 30, 50, 80], (seed, service)
            assert [r["closed"] for r in period] == [service, service, "open", "open"]
            key = WORK[service][0]
            assert before[key] == early[key] == stopped[key], (seed, service)
            for line, columns in WORK.items():
                for column in columns:
                    values = [r[column] for r in [before, *period]]
                    assert values == sorted(values), (seed, service, column, values)
                    if line in active[seed]:
                        assert stable[column] - warm[column] == 15, (seed, service, column, values)
                    else:
                        assert stable[column] == before[column], (seed, service, column, values)
            before = stable
    return active


def effects(rows, active):
    """Count work when the other line was itself operating before the test."""
    by_seed = defaultdict(list)
    for row in rows:
        by_seed[row["seed"]].append(row)
    observed = defaultdict(list)
    for seed, services in active.items():
        for i, closed in enumerate(services):
            before, _, held, warm, stable = by_seed[seed][4 * i:4 * i + 5]
            for line in services:
                # For Wellmeet count meals consumed, as in the main journal.
                work = WORK[line][1 if line == SWAP else 0]
                observed[closed, line].append((held[work] - before[work], warm[work] - held[work],
                                               stable[work] - warm[work]))
    result = []
    for (closed, line), counts in sorted(observed.items()):
        stopped, restarted, recovered = zip(*counts)
        result.append(dict(closed=closed, measured=line, worlds=len(counts),
                           minDuring30=min(stopped), maxDuring30=max(stopped),
                           minFirst20=min(restarted), maxFirst20=max(restarted),
                           minNext30=min(recovered), maxNext30=max(recovered)))
    return result


def check_native(folder, native, baseline):
    """Native output must match both at load and after ten more days."""
    observed = []
    for xml in sorted(folder.glob("*.xml")):
        report = ET.parse(xml).getroot()
        assert report.get("result") == "Passed" and report.get("passed") == report.get("total")
        for case in report.iter("test-case"):
            hit = re.fullmatch(r"BenchmarkUnityContinue\((-?\d+)\)", case.get("name"))
            assert hit and case.get("result") == "Passed", case.attrib
            observed.append(int(hit[1]))
    assert sorted(observed) == sorted(SEEDS) and native.keys() == baseline.keys()
    for seed, rows in native.items():
        expected = {k: [r for r in items if r["day"] >= END - 10] for k, items in baseline[seed].items()}
        assert digest(rows) == digest(expected), ("native divergence", seed)


def collect(destination, compact, continuous, unity):
    baseline = samples(compact, files=JOURNALS)
    summary = analyze(baseline)
    recovery = read(continuous / "recovery.csv")
    active = recovery_checks(recovery, baseline, summary)
    native = {s: samples(unity / str(s), files=JOURNALS)[s] for s in SEEDS}
    check_native(unity, native, baseline)
    runs = ET.Element("decade")
    for mode, directory in [("compact", compact), ("continuous", continuous)]:
        rows = samples(directory, files=JOURNALS) if mode == "continuous" else baseline
        assert rows.keys() == baseline.keys()
        for seed in SEEDS:
            report = ET.parse(directory / str(seed) / "result.xml").getroot()
            case, = report.iter("test-case")
            assert report.get("result") == "Passed" and case.get("methodname") == "BenchmarkEndurance"
            measured = digest(rows[seed])
            assert measured == digest(baseline[seed]), ("save divergence", seed)
            ET.SubElement(runs, "run", mode=mode, world=str(seed), sha256=measured).append(case)
    destination.mkdir(parents=True, exist_ok=False)
    editor = destination / "native"
    editor.mkdir()
    for xml in unity.glob("*.xml"):
        shutil.copyfile(xml, editor / xml.name)
    shutil.copyfile(continuous / "recovery.csv", destination / "recovery.csv")
    for name in JOURNALS:
        shutil.copyfile(compact / f"{name}.csv", destination / f"{name}.csv")
        write(editor / f"{name}.csv", [r for s in SEEDS for r in native[s][name]])
    write(destination / "summary.csv", summary)
    write(destination / "annual.csv", annual_totals(baseline))
    write(destination / "effects.csv", effects(recovery, active))
    ET.indent(runs)
    (destination / "runs.xml").write_text(ET.tostring(runs, encoding="unicode") + "\n")


def verify(directory, replay):
    data = samples(directory, files=JOURNALS)
    summary = analyze(data)
    annual = annual_totals(data)
    recovery = read(directory / "recovery.csv")
    active = recovery_checks(recovery, data, summary)
    assert read(directory / "effects.csv") == effects(recovery, active)
    editor = directory / "native"
    check_native(editor, samples(editor, files=JOURNALS), data)
    assert read(directory / "summary.csv") == summary and read(directory / "annual.csv") == annual
    runs = ET.parse(directory / "runs.xml").getroot()
    reports = {(r.get("mode"), int(r.get("world"))): r for r in runs}
    assert len(reports) == len(runs) == 2 * len(SEEDS)
    for seed, rows in data.items():
        measured = digest(rows)
        assertions = {}
        for mode in ("compact", "continuous"):
            node = reports[mode, seed]
            case, = node.findall("test-case")
            assert case.get("methodname") == "BenchmarkEndurance" and case.get("result") == "Passed"
            assert node.get("sha256") == measured, (mode, seed)
            assertions[mode] = int(case.get("asserts"))
        # Reload runs add two checks per session round trip. Continuous
        # runs add an initial snapshot and nine checks per later closure.
        assert assertions["compact"] - 26 == assertions["continuous"] - 1 - 9 * len(active[seed]), seed
    if replay:
        fresh = samples(replay, files=JOURNALS)
        assert fresh and fresh.keys() <= data.keys()
        for seed, rows in fresh.items():
            assert digest(rows) == digest(data[seed]), ("replay mismatch", seed)
        print(len(fresh), "fresh runs matched")
    print(len(SEEDS), "seeds,", sum(len(d["worlds"]) for d in data.values()), "world checkpoints")
    print(Counter(r["result"] for r in summary))
    print("Annual outward uses", [r["used"] for r in annual])
    print("Post-benchmark recovery checks passed", sum(map(len, active.values())))
    print("Outward uses", sum(r["used"] for r in annual), "Return uses", sum(r["backUsed"] for r in annual))
    print("All ten years matched between continuous runs and annual reloads.")
    print("Unity matched all 32 worlds on days 3640 and 3650.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, nargs="?", default=DECADE)
    parser.add_argument("--record", type=Path, nargs=3, metavar=("COMPACT", "CONTINUOUS", "UNITY"),
                        help="Collect two benchmark runs and the native comparison into a new directory")
    parser.add_argument("--replay", type=Path, help="Also compare a fresh run of any benchmark seed subset")
    args = parser.parse_args()
    if args.record:
        collect(args.directory, *args.record)
    verify(args.directory, args.replay)


if __name__ == "__main__":
    main()
