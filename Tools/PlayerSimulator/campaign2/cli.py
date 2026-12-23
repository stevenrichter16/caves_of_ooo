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
    for cmd in ("doctor", "plan", "status", "history"):
        sub = commands.add_parser(cmd, allow_abbrev=False)
        sub.add_argument("--study", default=plan.STUDY, choices=[plan.STUDY])
        sub.add_argument(
            "--dry-run" if cmd == "plan" else "--offline", action="store_true", required=True
        )
    cancel = commands.add_parser("stop", allow_abbrev=False)
    cancel.add_argument("--study", choices=[plan.STUDY], required=True)
    opts = parser.parse_args(args)
    if opts.cmd == "history":
        from player_sim.storage import canonical, digest
        from subscription.study import inspect

        from . import history

        with inspect() as (closed, old):
            data = history.audit(closed, old)
            result = dict(
                counts=data["counts"],
                fixed=data["fixed"]["summary"],
                agreement=data["fixed"]["same"],
                first_divergence=data["first_divergence"],
                digest=digest(canonical(data)),
                page=digest(history.display(data)),
            )
    elif opts.cmd == "stop":
        from .store import stop

        stop()
        result = {"stop": True}
    elif opts.cmd == "status":
        from player_sim.storage import safe

        from . import locks, store
        from .budget import Book

        if not safe(locks.HOME).exists():
            result = dict(enrollment="absent", counters="unverified offline")
        else:
            with store.open_study(readonly=True) as (st, _, _):
                result = dict(Book(st).summary(), stopped=store.stopped(st.home))
    elif opts.cmd == "doctor":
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
