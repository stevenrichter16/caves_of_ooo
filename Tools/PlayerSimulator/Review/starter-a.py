"""Explicitly offline review of the interrupted Starter A. No owner operations."""

import argparse
import json
import os
import sys
from pathlib import Path


def boot():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        raise SystemExit("Use python3 -I -B Review/starter-a.py verify --offline")
    os.umask(0o077)
    for key in tuple(os.environ):
        if key not in {"HOME", "USER", "LANG", "LC_ALL", "TMPDIR", "TZ"}:
            del os.environ[key]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("operation", choices=("verify", "report", "survey"))
    parser.add_argument("--offline", required=True, action="store_true")
    opts = parser.parse_args()
    from campaign2 import store
    from player_sim.storage import canonical, digest
    from Review import stop_audit as audit

    with store.open_study(readonly=True) as (st, closed, old):
        data, roster = audit.verify(st, closed, old)
        result = dict(
            scope="interrupted record only",
            whole_study_verified=False,
            verified_prefix=audit.CLOSED,
            tail=data["tail"],
            remaining=data["budget"]["remaining"],
            pending=data["budget"]["outstanding"],
            spent=data["budget"]["spent"],
            launches=data["launches"],
            scripted=data["taps"],
            retained_above_target=data["storage"]["last_exceeds_target"],
            report=digest(canonical(data)),
        )
        if opts.operation == "report":
            result["record"] = data
        if opts.operation == "survey":
            result["current"] = audit.survey(st, roster)
    print(json.dumps(result, sort_keys=True, indent=2))


if __name__ == "__main__":
    try:
        boot()
    except Exception as exc:
        print("Cannot verify interrupted evidence.", type(exc).__name__, file=sys.stderr)
        sys.exit(1)
