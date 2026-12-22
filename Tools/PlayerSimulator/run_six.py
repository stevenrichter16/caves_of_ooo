"""Study-only entry point. Run with .venv/bin/python3 -I -B run_six.py."""

import os
import sys


def boot():
    credential = os.environ.pop("OPENAI_API_KEY", None)
    os.umask(0o077)
    sys.tracebacklimit = 0
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        print("Use python3 -I -B run_six.py", file=sys.stderr)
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
