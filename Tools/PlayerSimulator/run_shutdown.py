"""Sealed diagnostics. No account, generation, remote endpoint or API client."""

import os
import sys


def no_provider(event, args):
    if (
        event.startswith("socket.")
        or event == "import"
        and args[0].split(".")[0] in {"Security", "keyring", "objc"}
    ):
        raise RuntimeError("no network or credentials in diagnostics")


def boot(args):
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        sys.exit("Use python3 -I -B run_shutdown.py")
    os.umask(0o077)
    for key in list(os.environ):
        if key not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[key]
    sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))
    import argparse
    import json

    from run_campaign2 import protect, readonly

    sys.addaudithook(no_provider)
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "action",
        nargs="?",
        default="plan",
        choices=(
            "plan",
            "status",
            "incident",
            "retire-incident",
            "measure",
            "stop",
            "verify",
            "report",
        ),
    )
    parser.add_argument("--launch", action="store_true")
    parser.add_argument("--verified", action="store_true")
    parser.add_argument("--offline", action="store_true")
    options = parser.parse_args(args)
    if options.action in ("plan", "status", "verify", "report", "incident"):
        sys.addaudithook(readonly)
    if options.action == "stop":
        sys.addaudithook(protect)
    if (
        options.launch != (options.action == "measure")
        or options.verified != (options.action == "retire-incident")
        or options.offline
        and options.action in ("retire-incident", "measure")
    ):
        parser.error("launch flag only and always for an approved observation")
    from starter_b.lab import continuation, incident, operations, runner, store

    if options.action == "plan":
        data = dict(original=store.definition(), continued=continuation.matrix())
    elif options.action == "stop":
        store.stop()
        data = dict(stop=True)
    else:
        with store.opened(
            readonly=options.action not in ("retire-incident", "measure"),
        ) as st:
            if options.action == "incident":
                data = incident.reference(st)
            elif options.action == "retire-incident":
                data = incident.retire_products(st)
            elif options.action == "status" and not (st.home / continuation.FILENAME).exists():
                data = runner.status(st)
            else:
                work = continuation.Evidence(st, begin=options.action == "measure")
                if options.action == "measure":
                    runner.execute(work, operations.OBSERVE)
                if options.action in ("verify", "report"):
                    runner.audit(work)
                data = runner.status(work)
                if options.action == "report":
                    from starter_b.lab import report

                    data = report.summary(work)
    print(json.dumps(data, indent=2, sort_keys=True))


if __name__ == "__main__":
    try:
        boot(sys.argv[1:])
    except KeyboardInterrupt:
        sys.exit("Interrupted. Keep all records and writer leases.")
    except Exception as exc:
        paths = []
        cursor = exc.__traceback__
        while cursor:
            code = cursor.tb_frame.f_code
            if "PlayerSimulator/" in code.co_filename:
                paths.append((os.path.basename(code.co_filename), code.co_name, cursor.tb_lineno))
            cursor = cursor.tb_next
        sys.exit("Withheld. " + type(exc).__name__ + " " + str(paths[-6:]))
