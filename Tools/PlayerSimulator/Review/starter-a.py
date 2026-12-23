"""Explicitly offline review of the interrupted Starter A. No owner operations."""

import argparse
import json
import os
import sys
from pathlib import Path


class Guard:
    """The two explicit index operations can each open only a new target for writing."""

    target = mkdir = None

    def __init__(self, readonly):
        self.readonly = readonly

    def __call__(self, event, args):
        if event == "os.mkdir" and self.mkdir and args == (str(self.mkdir), 0o700, -1):
            return
        if event == "open" and self.target and args[0] == str(self.target):
            flags = os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW
            if args[2] & flags == flags and not args[2] & (os.O_APPEND | os.O_TRUNC | os.O_RDWR):
                return
        self.readonly(event, args)


def boot():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        raise SystemExit("Use python3 -I -B Review/starter-a.py verify --offline")
    os.umask(0o077)
    for key in tuple(os.environ):
        if key not in {"HOME", "USER", "LANG", "LC_ALL", "TMPDIR", "TZ"}:
            del os.environ[key]
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from run_campaign2 import readonly

    guard = Guard(readonly)
    sys.addaudithook(guard)
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument(
        "operation", choices=("verify", "report", "survey", "first", "join", "pages", "screen")
    )
    parser.add_argument("--new-output", choices=("c2-a-review",))
    parser.add_argument("--offline", required=True, action="store_true")
    opts = parser.parse_args()
    if (opts.operation in ("first", "join")) != bool(opts.new_output):
        parser.error("first and join require --new-output c2-a-review exclusively")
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
        if opts.operation in ("first", "join", "pages", "screen"):
            from Review import stop_pages

            result["pages"] = stop_pages.run(
                st, roster, "pages" if opts.operation == "screen" else opts.operation, guard
            )
        if opts.operation == "screen":
            from Review import stop_screen

            result["screen"] = stop_screen.analyze(roster)
            result["measurements"] = digest(canonical(result["screen"]))
    print(json.dumps(result, sort_keys=True, indent=2))


if __name__ == "__main__":
    try:
        boot()
    except Exception as exc:
        print("Cannot verify interrupted evidence.", type(exc).__name__, file=sys.stderr)
        sys.exit(1)
