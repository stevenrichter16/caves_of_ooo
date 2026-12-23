"""Offline examination of the interrupted B study only. Never launches, renews or enrolls."""

import argparse
import json
import os
import sys
from pathlib import Path
from runpy import run_path


def boot():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        raise SystemExit("Use python3 -I -B Review/starter-b.py verify --offline")
    os.umask(0o077)
    for key in tuple(os.environ):
        if key not in {"HOME", "USER", "LANG", "LC_ALL", "TMPDIR", "TZ"}:
            del os.environ[key]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    guard = run_path(str(Path(__file__).with_name("starter-a.py")))["Guard"](readonly)
    sys.addaudithook(guard)
    from player_sim.storage import canonical, digest
    from Review import b_interruption as audit
    from Review import b_review as pages
    from starter_b import store

    p = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    p.add_argument("operation", choices=("verify", "report", "first", "join", "pages", "analysis"))
    p.add_argument("--offline", action="store_true", required=True)
    p.add_argument("--new-output", choices=(pages.DIR,))
    options = p.parse_args()
    cmd = options.operation
    if (cmd in ("first", "join")) != bool(options.new_output):
        p.error("first and join require --new-output c2-b-review exclusively")
    with store.open_study(readonly=True) as (st, closed, previous):
        data, book, actors = audit.verify(st, closed, previous)
        result = dict(
            report=digest(canonical(data)),
            whole_study_verified=False,
            attempted=data["budget"]["spent"],
            remaining=data["budget"]["remaining"],
            sealed_launches=data["releases"],
            tail_sealed=False,
            delivered=sum(v["delivered"] for v in data["actors"].values()),
        )
        if cmd == "report":
            result["record"] = data
        if cmd in ("first", "join", "pages"):
            result["pages"] = pages.run(book, actors, cmd, guard, result["report"])
        if cmd == "analysis":
            from Review import b_behavior

            result["pages"] = pages.run(book, actors, "pages", guard, result["report"])
            result["observations"] = b_behavior.analyze(st, actors)
            result["measurements"] = digest(canonical(result["observations"]))
    print(json.dumps(result, sort_keys=True, indent=2))


if __name__ == "__main__":
    try:
        boot()
    except Exception as err:
        print("Cannot verify B interruption.", type(err).__name__, file=sys.stderr)
        sys.exit(1)
