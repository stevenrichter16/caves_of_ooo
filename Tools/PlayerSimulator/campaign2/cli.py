"""Separate offline inspection from explicit, single-purpose owner operations."""

import argparse
import json
import platform

from . import plan


def run(args):
    parser = argparse.ArgumentParser(
        description="Campaign 2 · Starter A · dry by default", allow_abbrev=False
    )
    commands = parser.add_subparsers(dest="cmd")
    for cmd in ("doctor", "plan"):
        sub = commands.add_parser(cmd, allow_abbrev=False)
        sub.add_argument("--study", default=plan.STUDY, choices=[plan.STUDY])
        sub.add_argument(
            "--dry-run" if cmd == "plan" else "--offline", action="store_true", required=True
        )
    opts = parser.parse_args(args)
    if opts.cmd == "doctor":
        result = dict(
            offline=True,
            python=platform.python_version(),
            slots=len(plan.SLOTS),
            roster=plan.check(),
        )
    else:
        result = plan.summary()
    print(json.dumps(result, sort_keys=True, indent=2))
    return 0
