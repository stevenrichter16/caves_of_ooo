"""Compare fresh worlds across changes to the number of unrelated generated entities."""
import argparse
from pathlib import Path

from verify_benchmark import FILES, STUDY, digest, samples
from verify_decade import DECADE, JOURNALS


def by_opening_account(data):
    # Numeric IDs follow creation order. Freeze that order once per world.
    # Keep every role, row position and later reference to each participant.
    opening = [r["id"] for r in data["accounts"] if r["day"] == 0]
    assert opening and all(isinstance(i, int) and i > 0 for i in opening)
    assert len(set(opening)) == len(opening), "Duplicate opening participant"
    rank = {i: n for n, i in enumerate(sorted(opening), 1)}
    result = dict(data)
    result["accounts"] = [dict(r, id=rank[r["id"]]) for r in data["accounts"]]
    result["routes"] = [
        {k: rank[v] if k in ("seller", "buyer", "porter") and v != "" else v for k, v in r.items()}
        for r in data["routes"]
    ]
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("run", type=Path, help="Directory printed by network.py --benchmark")
    parser.add_argument("--days", type=int, choices=(1095, 3650), required=True)
    args = parser.parse_args()
    archive, files = (DECADE, JOURNALS) if args.days == 3650 else (STUDY, FILES)
    fresh = samples(args.run, files=files)
    reference = samples(archive, files=files)
    assert fresh and fresh.keys() <= reference.keys()
    for seed, actual in fresh.items():
        expected = reference[seed]
        assert digest(by_opening_account(actual)) == digest(by_opening_account(expected)), ("economic mismatch", seed)
        identity = "same IDs" if digest(actual) == digest(expected) else "renumbered IDs"
        print(f"Seed {seed} matched through day {args.days} ({identity})")


if __name__ == "__main__":
    main()
