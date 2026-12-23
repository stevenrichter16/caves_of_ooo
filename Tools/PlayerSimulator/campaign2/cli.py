"""Separate offline inspection from explicit, single-purpose owner operations."""

import argparse
import json
import platform

from . import plan

OWNER = (
    "enroll",
    "preflight",
    "pilot",
    "isolate",
    "setup",
    "register-images",
    "fixed",
    "play",
    "recover",
    "unlocked",
    "settle-stop",
    "disconnect",
)


def box(value):
    if value == "unavailable":
        return []
    values = [int(v) for v in value.split(",")]
    if len(values) != 4:
        raise argparse.ArgumentTypeError("four pixel boundaries required")
    return values


def owner_flags(commands):
    for cmd in OWNER:
        sub = commands.add_parser(cmd, allow_abbrev=False)
        sub.add_argument("--study", choices=[plan.STUDY], required=True)
        flags = {
            "enroll": ["owner-credits-off", "owner-cap-at-most-10", "authorize-starter-a"],
            "preflight": ["use-plan"],
            "pilot": ["use-plan", "dispatch"],
            "isolate": ["use-plan", "launch"],
            "setup": ["use-plan", "launch"],
            "register-images": ["use-plan", "seal"],
            "fixed": ["use-plan", "dispatch"],
            "play": ["use-plan", "launch", "dispatch"],
            "recover": ["use-plan", "interactive"],
            "unlocked": ["use-plan"],
            "settle-stop": ["close"],
            "disconnect": ["revoke-simulator"],
        }
        for flag in flags[cmd]:
            sub.add_argument("--" + flag, action="store_true", required=True)
        if cmd in ("setup", "play"):
            from . import registration

            sub.add_argument(
                "--unit", choices=registration.SETUP if cmd == "setup" else registration.PLAY
            )
        if cmd == "register-images":
            for name in plan.CASES:
                sub.add_argument("--" + name, type=box, required=True)


def run(args):
    parser = argparse.ArgumentParser(
        description="Campaign 2 · Starter A · dry by default", allow_abbrev=False
    )
    commands = parser.add_subparsers(dest="cmd")
    owner_flags(commands)
    for cmd, flag in (("publish", "first-reading"), ("observe", "seal"), ("join", "publish")):
        step = commands.add_parser(cmd, allow_abbrev=False)
        step.add_argument("--study", choices=[plan.STUDY], required=True)
        step.add_argument("--" + flag, action="store_true", required=True)
    for cmd in (
        "doctor",
        "plan",
        "status",
        "history",
        "verify",
        "report",
        "state-fixtures",
        "case-fixtures",
    ):
        sub = commands.add_parser(cmd, allow_abbrev=False)
        sub.add_argument("--study", default=plan.STUDY, choices=[plan.STUDY])
        sub.add_argument(
            "--dry-run" if cmd == "plan" else "--offline", action="store_true", required=True
        )
    rehearse = commands.add_parser("rehearse", allow_abbrev=False)
    rehearse.add_argument("--fixture", choices=["synthetic"], required=True)
    rehearse.add_argument("--offline", action="store_true", required=True)
    cancel = commands.add_parser("stop", allow_abbrev=False)
    cancel.add_argument("--study", choices=[plan.STUDY], required=True)
    opts = parser.parse_args(args)
    if opts.cmd in OWNER:
        from . import owner

        result = owner.run(opts)
    elif opts.cmd in ("publish", "observe", "join", "verify", "report"):
        from . import publication

        result = publication.run(opts.cmd)
    elif opts.cmd == "case-fixtures":
        from .cognition import cases

        result = cases.run()
    elif opts.cmd == "state-fixtures":
        from .cognition import experiments

        result = experiments.run()
    elif opts.cmd == "rehearse":
        from .rehearsal import full

        result = full()
    elif opts.cmd == "history":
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
