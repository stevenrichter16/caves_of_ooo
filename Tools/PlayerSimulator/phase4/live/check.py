"""Rebind the existing type check within a single offline process. No Unity start."""

import sys
from importlib.util import module_from_spec, spec_from_file_location
from types import SimpleNamespace

from player_sim import build_review
from player_sim.storage import BASE, config, require

from . import instrument, plan


def main():
    import campaign2

    require(not sys.argv[1:], "unexpected switches")
    spec = spec_from_file_location("phase4_typecheck", BASE / "Review/check-campaign2.py")
    mod = module_from_spec(spec)
    spec.loader.exec_module(mod)
    mod.build_review = SimpleNamespace(
        scripts=build_review.scripts, SCRIPTS={plan.GAME: plan.SCRIPTS}
    )
    mod.config = lambda: dict(config(), game=plan.GAME)
    prior = getattr(campaign2, "instrument", None)
    try:
        campaign2.instrument = instrument
        mod.check()
    finally:
        if prior is not None:
            campaign2.instrument = prior
        else:
            del campaign2.instrument


if __name__ == "__main__":
    main()
