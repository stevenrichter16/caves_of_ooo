"""Dedicated owner-only entry point. Never load a shell profile or API credential."""

import os
import sys


def offline(event, args):
    if event.startswith("socket.") or event in ("os.system", "os.posix_spawn", "subprocess.Popen"):
        raise RuntimeError("offline")
    if event == "open" and args[2] & (
        os.O_WRONLY | os.O_RDWR | os.O_APPEND | os.O_CREAT | os.O_TRUNC
    ):
        raise RuntimeError("read only")
    if event in (
        "os.link",
        "os.mkdir",
        "os.remove",
        "os.rename",
        "os.rmdir",
        "os.chmod",
        "os.truncate",
        "os.utime",
        "os.symlink",
    ):
        raise RuntimeError("read only")


def boot():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        print("Use python3 -I -B run_subscription.py")
        return 2
    os.umask(0o077)
    for k in list(os.environ):
        if k not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[k]
    sys.tracebacklimit = 0
    sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))
    if len(sys.argv) == 2 and sys.argv[1] in (
        "parity",
        "reference",
        "verify",
        "visible",
        "answers",
        "compare",
        "report",
        "status",
    ):
        sys.addaudithook(offline)
    if sys.argv[1:] == ["parity"]:
        from subscription import archive

        with archive.locked() as old:
            result = archive.historical(old)
            print(
                "Historical parity",
                result["matched"],
                "fixed",
                len(result["fixed"]),
                "fixtures",
                result["fixtures"],
                "reversed",
                result["reversed"],
            )
        return 0
    from subscription import cli, network

    try:
        return cli.run(sys.argv[1:])
    except network.Halt as fault:
        print("Withheld.", fault.category)
        return 1


if __name__ == "__main__":
    try:
        sys.exit(boot())
    except KeyboardInterrupt:
        sys.exit("Interrupted. Preserve all pending attempts.")
    except Exception as exc:
        sys.exit("Withheld. " + type(exc).__name__)
