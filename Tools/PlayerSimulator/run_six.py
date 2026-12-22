"""Study-only entry point. Run with .venv/bin/python3 -I -B run_six.py."""

import os
import sys


def refresh(stream):
    """Read one literal export only. Do not source the file or run shell expansions."""
    import re

    assignment = re.compile(
        r"""\s*(?:export\s+)?OPENAI_API_KEY\s*=\s*(['"]?)(sk-[a-zA-Z0-9_-]+)\1\s*(?:#.*)?"""
    )
    result = None
    for line in stream:
        if re.match(r"\s*(?:export\s+)?OPENAI_API_KEY\s*=", line):
            item = assignment.fullmatch(line)
            if not item or result:
                return None
            result = item.group(2)
    return result


def boot():
    credential = os.environ.pop("OPENAI_API_KEY", None)
    os.umask(0o077)
    sys.tracebacklimit = 0
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        print("Use python3 -I -B run_six.py", file=sys.stderr)
        return 2
    if "--refresh-zshrc" in sys.argv:
        if "--live-openai" not in sys.argv or sys.argv[1] not in (
            "independent",
            "unstarted",
            "silent",
            "question",
            "allocate",
            "pair",
            "resume-cloud",
            "resume-silent",
            "resume-questions",
        ):
            return 2
        sys.argv.remove("--refresh-zshrc")
        credential = None
        try:
            with open(os.path.expanduser("~/.zshrc"), encoding="utf-8") as source:
                if os.fstat(source.fileno()).st_uid == os.getuid():
                    credential = refresh(source)
        except (OSError, UnicodeError):
            return 2
        if not credential:
            print("Withheld: refreshed credential unavailable", file=sys.stderr)
            return 2
    sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))
    from sixway.provider import clean_environment

    clean_environment()
    from sixway.cli import main
    from player_sim.storage import Refused

    try:
        return main(credential)
    except Refused as err:
        print(
            "Withheld:",
            str(err) if not credential or credential not in str(err) else "sensitive failure",
            file=sys.stderr,
        )
        return 1
    except KeyboardInterrupt:
        print("Interrupted. Check the journal before resuming.", file=sys.stderr)
        return 130
    except Exception as err:
        # Do not interpolate network exceptions, command lines or environment.
        print("Stopped safely:", type(err).__name__, file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(boot())
