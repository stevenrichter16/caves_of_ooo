"""Surface only safe operations by default."""

import argparse
from dataclasses import asdict
import json
import os
from pathlib import Path

from .budget import Ledger
from .design import PLAN, RATES, pairs, preflight, static_order
from .space import free
from .store import locked, HOME


def dry():
    devs = {}
    for path in (HOME.parent, Path.home() / "Library", Path(os.getenv("TMPDIR", "/tmp")).resolve()):
        devs.setdefault(str(path.stat().st_dev), free(path))
    return dict(
        plan=preflight(),
        limits=PLAN["limits"],
        counts={"local": 363, "cloud": 406, "count": 406, "static": 129, "life": 640},
        rates=RATES,
        volumes=devs,
        order=[asdict(d) for d in static_order()],
        pair_order=pairs(),
        holds="No call until measured bounds and block funding",
        study_present=HOME.exists(),
    )


def main(secret):
    parser = argparse.ArgumentParser(allow_abbrev=False)
    parser.add_argument("action", choices=["dry", "status"])
    args = parser.parse_args()
    if args.action == "dry":
        print(json.dumps(dry(), sort_keys=True))
        return 0
    with locked() as store:
        book = Ledger(store)
        print(book.account.summary())
    return 0
