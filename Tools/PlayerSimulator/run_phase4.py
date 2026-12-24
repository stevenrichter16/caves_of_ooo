"""Isolated, read-only offline Phase 4 entry point. No live mode."""

import os
import sys


def main():
    if not sys.flags.isolated or not sys.dont_write_bytecode:
        sys.exit("Use python3 -I -B run_phase4.py")
    os.umask(0o077)
    for key in list(os.environ):
        if key not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[key]
    sys.path.insert(0, os.path.dirname(os.path.realpath(__file__)))
    from run_campaign2 import readonly

    sys.addaudithook(readonly)
    import argparse
    import json

    from phase4 import fixtures

    def control_report():
        from phase4 import controls

        return controls.report()

    def comparison_report():
        from phase4 import comparison

        return comparison.report()

    def discovery_report():
        from phase4 import discovery

        return discovery.report()

    def capacity_report():
        from phase4 import competition

        return competition.report()

    def proposal():
        from phase4 import plan

        return plan.report()

    operations = {
        "plan": proposal,
        "capacity": capacity_report,
        "cases": discovery_report,
        "memory": fixtures.example,
        "controls": control_report,
        "choices": comparison_report,
    }
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("operation", choices=operations)
    parser.add_argument("--offline", action="store_true", required=True)
    args = parser.parse_args()
    print(json.dumps(operations[args.operation](), sort_keys=True, indent=2))


if __name__ == "__main__":
    main()
