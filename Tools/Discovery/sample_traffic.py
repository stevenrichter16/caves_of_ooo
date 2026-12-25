"""Count physical travelers from SampleTraffic's EditMode XML. Never interprets proximity as sight."""
from collections import Counter, defaultdict
from hashlib import sha256
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET

TICKS = range(50, 72000, 100)
SEEDS = {6, 9, 17, 18, 64, 938721}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def points(cells):
    for cell in cells:
        area, x, y = cell.split(",")
        require(area and 0 <= int(x) < 80 and 0 <= int(y) < 25, "bad route point")
        yield area, int(x), int(y)


def read(path):
    tests = {}
    for case in ET.parse(path).iter("test-case"):
        match = re.fullmatch(r"SampleTraffic\((\d+)\)", case.get("name", ""))
        if not match:
            continue
        seed = int(match[1])
        require(case.get("result") == "Passed" and seed not in tests, f"invalid case {seed}")
        tests[seed] = parse(case.findtext("output") or "")
    require(tests.keys() == SEEDS, f"unexpected set of seeds {sorted(tests)}")
    return tests


def parse(log):
    roads, roster, samples, days = {}, {}, {}, {}
    census = {}
    for line in log.splitlines():
        row = line.split()
        if not row:
            continue
        kind = row[0]
        if kind in ("OUT", "BACK"):
            key = (kind, row[1])
            require(key not in roads, "duplicate road")
            path = list(points(row[2:]))
            require(len(path) > 1, "empty road")
            roads[key] = path
        elif kind == "SAMPLE":
            tick, walkers = map(int, row[1:])
            require(tick not in census, "duplicate census")
            census[tick] = walkers
        elif kind == "WHO":
            require(row[1] not in roster, "duplicate actor")
            roster[row[1]] = " ".join(row[2:])
        elif kind == "AT":
            _, t, actor, role, area, x, y, seq, when, result, cursor, suspended = row
            t = int(t)
            require(suspended in ("False", "True") and int(cursor) >= 0, "invalid trip")
            require((t, actor) not in samples and t in TICKS, "duplicate or out-of-range sample")
            require(0 <= int(x) < 80 and 0 <= int(y) < 25, "impossible position")
            require(int(when) <= t and int(seq) >= 0, "future or invalid journey action")
            samples[t, actor] = (role, area, int(x), int(y), result)
        elif kind == "ORPHAN":
            raise ValueError(f"missing traveler or position at {row[1]}")
        elif kind == "DAY":
            day = int(row[1])
            require(day not in days, "duplicate day")
            days[day] = (int(row[2]), " ".join(row[3:]))
    out = {name for leg, name in roads if leg == "OUT"}
    require(bool(out) and out == {name for leg, name in roads if leg == "BACK"}, "incomplete roads")
    counts = Counter(t for t, a in samples)
    require(census == {tick: counts[tick] for tick in TICKS}, "missing census or incomplete sample")
    require(days.keys() == set(range(11950, 72000, 12000)), "incomplete run")
    require({a for t, a in samples} == roster.keys(), "roster mismatch")
    return roads, roster, samples, days


def stations(roads):
    # Any terminal settlement is excluded, even when another road passes through.
    ends = {path[0][0] for path in roads.values()}
    markers = {}
    for leg, road in sorted(roads, key=lambda key: (key[0] != "OUT", key[1])):
        path = roads[leg, road]
        reverse = roads["BACK" if leg == "OUT" else "OUT", road]
        require(path[0] == reverse[-1] and path[-1] == reverse[0], "open circuit")
        first = 0
        while first < len(path):
            area = path[first][0]
            last = first + 1
            while last < len(path) and path[last][0] == area:
                last += 1
            if area not in ends:
                markers.setdefault(area, path[(first + last) // 2][1:])
            first = last
    return markers


def count(trial):
    roads, roster, samples, days = trial
    markers = stations(roads)
    seen = Counter()
    moving = Counter()
    along = set()
    central = set()
    by_role = Counter()
    people = set()
    nearby = set()
    hit = Counter()
    peak = 0
    longest = defaultdict(int)
    failures = Counter()
    streaks = Counter()
    stationary = Counter()
    still = Counter()
    for (tick, actor), row in sorted(samples.items()):
        role, area, x, y, result = row
        if role == "traveler" and roster[actor].startswith("GleanersPorter "):
            role = "porter"
        prev = samples.get((tick - 100, actor))
        moved = prev is not None and row[1:4] != prev[1:4]
        if result == "Blocked":
            failures[role] += 1
            consecutive = prev and prev[1:4] == row[1:4] and prev[4] == result
            streaks[actor] = streaks[actor] + 1 if consecutive else 1
            longest[role] = max(longest[role], streaks[actor])
        if area not in markers:
            continue
        stationary[actor] = stationary[actor] + 1 if prev and not moved else 1
        still[role] = max(still[role], stationary[actor])
        slot = (tick, area)
        seen[slot] += 1
        peak = max(peak, seen[slot])
        mx, my = markers[area]
        close = max(abs(x - mx), abs(y - my)) <= 6
        if close:
            nearby.add(slot)
        if not moved:
            continue
        moving[slot] += 1
        by_role[role] += 1
        people.add(actor)
        if close:
            along.add(slot)
        if max(abs(x - 40), abs(y - 12)) <= 6:
            central.add(slot)
    for _, area in moving:
        hit[area] += 1
    return dict(
        roads=len(roads) // 2, road_hash=sha256(repr(sorted(roads.items())).encode()).hexdigest(),
        areas=len(markers), area_samples=len(markers) * len(TICKS), actors_in_motion=len(people),
        present=len(seen), near=len(nearby), moving=len(moving), near_moving=len(along),
        center_moving=len(central), moving_person_samples=by_role, max_together=peak,
        any_moving_times=len({t for t, _ in moving}), blocked_last_action=failures,
        longest_blocked_run=longest, longest_same_position=still,
        moving_by_area={k: hit[k] for k in sorted(markers)},
        balance_deltas=[days[t][0] for t in sorted(days)], services=days[max(days)][1],
    )


def compare(paths):
    reference = {}
    service = {}
    freight = {}
    for path in paths:
        for seed, trial in sorted(read(path).items()):
            stats = count(trial)
            require(reference.setdefault(seed, stats["road_hash"]) == stats["road_hash"],
                    f"road mismatch for seed {seed}")
            # A changed freight report warrants inspection, even when more
            # occupied cells are present and no money went missing.
            days = trial[3]
            baseline = service.setdefault(seed, days)
            changed = {t: days[t] for t in sorted(days) if days[t] != baseline[t]}
            positions = defaultdict(list)
            for (t, who), (role, area, x, y, _) in trial[2].items():
                if role == "freight":
                    positions[t].append((trial[1][who], area, x, y))
            original = freight.setdefault(seed, positions)
            differences = sum(sorted(positions[t]) != sorted(original[t]) for t in TICKS)
            print(json.dumps(dict(test=Path(path).parent.name, seed=seed, changed_days=changed,
                                  changed_freight_times=differences, **stats), sort_keys=True))


if __name__ == "__main__":
    if not sys.argv[1:]:
        raise SystemExit("Provide one or more SampleTraffic result.xml files.")
    compare(sys.argv[1:])
