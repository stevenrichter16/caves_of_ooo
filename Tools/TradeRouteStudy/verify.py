"""Audit the checked-in trade evidence, including absent-player and native results.

python3 -B Tools/TradeRouteStudy/verify.py
python3 -B Tools/TradeRouteStudy/verify.py --replay /path/from/network.py
"""
import argparse
import csv
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET


DOCS = Path(__file__).resolve().parents[2] / "Docs/Verification"
RECORD = DOCS / "AutonomousTrade"
UNITY = RECORD / "Unity"
LINES = {"sill-quillhold", "cinderhold-gantry", "sill-gantry", "sill-tally",
         "tally-wellmeet", "tally-marrowstye"}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as handle:
        return list(csv.DictReader(handle))


def census(path):
    seeds = {row["seed"] for row in rows(DOCS / "TradeRouteStudy/dispatch.csv")}
    require(len(seeds) == 32, "The original study must supply 32 distinct seeds")
    expected = {(seed, line) for seed in seeds for line in LINES}
    actual = {}
    towns = {}
    live = Counter()
    reached = {seed: set() for seed in seeds}
    for row in rows(path):
        seed, line = key = row["seed"], row["service"]
        require(key in expected and key not in actual, f"{path}: duplicate or unknown {key}")
        for site, field in zip(line.split("-"), ("from", "to")):
            require(row[field] and towns.setdefault(site, row[field]) == row[field],
                    f"{key}: endpoint moved")
        departures, delivered, returned, used, ink = (int(row[k]) for k in
            ("departures", "delivered", "homes", "used", "ink"))
        require(0 <= returned <= delivered <= departures and 0 <= used <= delivered,
                f"{key}: inconsistent custody counts")
        require(0 <= ink <= returned and (not ink or line == "sill-quillhold"),
                f"{key}: unexpected return cargo")
        require(int(row["balance"]) == 0, f"{key}: aggregate funds changed")
        require(delivered or row["hold"] not in ("", "None"), f"{key}: unexplained missing service")
        if delivered:
            live[seed] += 1
            reached[seed].update(line.split("-"))
        actual[key] = {k: v for k, v in row.items()
                       if k not in ("watchBookings", "weekMS", "openingMS")}
    require(set(actual) == expected, f"{path}: missing {expected - set(actual)}")
    require(len(set(towns.values())) == 7, "Expected seven distinct settlements")
    for seed in seeds:
        require(live[seed] >= 3, f"{seed}: fewer than three services delivered")
        rations, swaps, salt = (int(actual[seed, name]["delivered"]) for name in
            ("sill-tally", "tally-wellmeet", "tally-marrowstye"))
        require(salt <= swaps <= rations, f"{seed}: more outputs than inputs")
    for line in LINES:
        require(any(int(actual[seed, line]["delivered"]) >= 2 for seed in seeds),
                f"{line}: never repeated")
    print(path.name, "active", sum(live.values()), "of", len(expected),
          "deliveries", sum(int(r["delivered"]) for r in actual.values()),
          "home", sum(int(r["homes"]) for r in actual.values()),
          "worlds per town count", dict(Counter(map(len, reached.values()))))
    return actual


def endurance(folder):
    def read(kind):
        table = rows(folder / (kind + ".csv"))
        require([int(r["day"]) for r in table] == [0, 6, 30, 100, 365, 730, 1095],
                f"{kind}: missing endurance checkpoint")
        for field in ("zones", "drams"):
            require(len({r[field] for r in table}) == 1, f"{kind}: unexpected change in {field}")
        require(int(table[3]["uses"]) == 300 and int(table[3]["returns"]) == 50
                and int(table[3]["ink"]) == 50, f"{kind}: incomplete 100-day proof")
        require(table[-1]["bytes"] == table[-3]["bytes"], f"{kind}: growth after exhaustion")
        return table

    full, compact = read("full"), read("compact")
    for before, after in zip(full, compact):
        for key in set(before) - {"ms", "bytes", "liveOrders", "reduced"}:
            require(after[key] == before[key], f"day {after['day']}: changed {key}")
        require(int(before["liveOrders"]) == int(after["liveOrders"]) + int(after["reduced"]),
                f"day {after['day']}: lost receipts")
    print("Three years matched. Raw bytes saved", int(full[-1]["bytes"]) - int(compact[-1]["bytes"]))


def native():
    def cases(name):
        root = ET.parse(UNITY / name).getroot()
        tests = list(root.iter("test-case"))
        require(len(tests) == int(root.get("total")) and tests, f"{name}: incomplete test result")
        return {t.get("fullname"): t.get("result") for t in tests}

    previous = cases("releaseE.xml")
    checked = {}
    for name in ("final0.xml", "final1.xml", "final2.xml"):
        current = cases(name)
        require(not set(current).intersection(checked), f"{name}: cases counted twice")
        checked.update(current)
    require(set(previous) <= set(checked), f"Missing previous tests: {set(previous) - set(checked)}")
    failed = [name for name, result in checked.items() if result != "Passed"]
    require(not failed, f"Non-passing native cases: {failed}")
    print("Native checks passed", len(checked), "including all", len(previous), "earlier cases")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--replay", type=Path, default=RECORD / "52/editor-inputs")
    args = parser.parse_args()
    baseline = census(UNITY / "census3.csv")
    for mode in ("absent", "watches"):
        path = args.replay / (mode + ".csv")
        other = census(path)
        diff = [k for k in baseline if baseline[k] != other[k]]
        require(not diff, f"{mode} differs from native trade outcomes: {diff}")
        roster = {}
        for row in rows(path):
            seed, count = row["seed"], int(row["watchBookings"])
            require(roster.setdefault(seed, count) == count, f"{seed}: inconsistent watch roster")
        if mode == "absent":
            require(set(roster.values()) == {-1}, "Watches present in unstaffed control")
        else:
            require(roster["64"] == 3 and roster["17"] > 0, "Missing benchmark watch")
            require(all(n == -1 or 1 <= n <= 3 for n in roster.values()), "Unfunded opening desk")
            print("Watch commissions by world", dict(Counter(roster.values())))
    endurance(args.replay)
    native()


if __name__ == "__main__":
    main()
