import argparse
import os
import sys

from . import build, mac
from .storage import DEFAULT, Refused, config, exclusive, require


def main():
    os.umask(0o077)
    parser = argparse.ArgumentParser(prog="player_sim", allow_abbrev=False)
    p = parser.add_subparsers(dest="cmd", required=True)
    iso = p.add_parser("isolate", allow_abbrev=False)
    iso.add_argument("--config", default=DEFAULT)
    iso.add_argument("--live-game", action="store_true", required=True)
    iso.add_argument("--scripted", action="store_true", required=True)
    args = parser.parse_args()
    cfg = config(args.config)
    if args.cmd == "isolate":
        require(sys.platform == "darwin" and build.unity(cfg).is_file(), "missing pinned Unity")
        with exclusive():
            print(mac.isolate(cfg))


if __name__ == "__main__":
    try:
        main()
    except (OSError, ValueError, Refused) as e:
        sys.exit(f"Stopped: {e}")
