"""Explicit c2-p4-stage-b-v1 entry point. Default invocation has no live authority."""

import json
import os
import sys


def boot(args):
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        print("Use python3 -I -B run_p4_stage_b.py")
        return 2
    os.umask(0o077)
    for k in list(os.environ):
        if k not in (
            "HOME",
            "USER",
            "LOGNAME",
            "PATH",
            "TMPDIR",
            "LANG",
            "LC_ALL",
            "TZ",
        ):
            del os.environ[k]
    sys.tracebacklimit = 0
    sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))
    from p4_stage_b import plan
    from run_campaign2 import protect, readonly

    stage = args[0] if args else ""
    if stage == "stop":
        sys.addaudithook(protect)
    elif stage not in (*plan.ORDER, "enroll", "close") or set(args) & {"--help", "-h"}:
        sys.addaudithook(readonly)
    from campaign2.owner import fault
    from p4_stage_b import cli

    try:
        print(json.dumps(cli.run(args), sort_keys=True), flush=True)
        return 0
    except (Exception, KeyboardInterrupt) as exc:  # noqa: BLE001 - sanitize all errors at the secret boundary
        print("Withheld", json.dumps(fault(exc)), flush=True)
        return 1


if __name__ == "__main__":
    sys.exit(boot(sys.argv[1:]))
