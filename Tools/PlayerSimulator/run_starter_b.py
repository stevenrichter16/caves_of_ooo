"""Owner entry point. No sign-in, browser, generation or game on default invocation."""

import os
import sys


def boot(args):
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        print("Use python3 -I -B run_starter_b.py")
        return 2
    os.umask(0o077)
    for k in list(os.environ):
        if k not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[k]
    sys.tracebacklimit = 0
    sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))
    from run_campaign2 import protect, readonly

    # Any unrecognised operation and every offline reader is read-only by default.
    stage = args[0] if args else ""
    affirmative = {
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
        "enroll",
    }
    if stage not in affirmative or "--offline" in args or "--help" in args or "-h" in args:
        sys.addaudithook(
            protect if stage in ("stop", "rehearse", "publish", "observe", "join") else readonly
        )
    from starter_b import cli
    from subscription.network import Halt

    try:
        return cli.run(args)
    except Halt as error:
        print("Withheld.", error.category)
        return 1


if __name__ == "__main__":
    try:
        sys.exit(boot(sys.argv[1:]))
    except KeyboardInterrupt:
        sys.exit("Interrupted. Preserve all pending operations.")
    except Exception as exc:
        sys.exit("Withheld. " + type(exc).__name__)
