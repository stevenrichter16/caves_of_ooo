"""A read-only, grant-specific reference to the five original Controls V2 cold starts."""

import platform
import time
from contextlib import contextmanager

from phase4.live import budget as previous_budget
from phase4.live import engine as previous
from phase4.live import store as previous_store
from player_sim.storage import canonical, digest, file_hash, require, tree_hash
from Review.phase4_first import HEADS, JOURNALS, RELEASE

from . import engine, instrument, plan

FINGERPRINT = "65884ab3d8ce381adab690ff746e2def082375bed16820c941117bbf7a1b6a3c"
CODE = "46cd185cb5ed3ab8d7031fcc0cf9bfdd4ca58b7a5b223c3e38505f05c25b35dc"


def identity(prior):
    prior.validate(idle=True)
    frozen = prior.enrollment
    require(
        frozen["code"] == CODE
        and frozen["revision"] == RELEASE
        and frozen["settling"] == plan.SETTLING
        and digest(canonical({k: prior.journal(k).head for k in JOURNALS})) == HEADS,
        "changed predecessor",
    )
    require(
        frozen["source"] == "owner"
        and frozen["credits"] is False
        and frozen["cap"] == "at-most-10"
        and frozen["consent_date"] == "2026-12-24",
        "different owner controls",
    )
    book = previous_budget.Book(prior)
    require(
        book.closure
        and book.closure["reason"] == "infrastructure"
        and len(book.attempts) == len(book.receipts) == 2
        and not book.pending,
        "previous grant not closed",
    )
    return book


def host(prior):
    book = identity(prior)
    old, new = previous._core, engine._core
    cfg = new.launcher.CFG
    editor = new.build.unity(cfg)
    require(
        new.mac is not old.mac
        and cfg == old.launcher.CFG
        and cfg["game"] == plan.GAME
        and cfg["unity"] == "6000.3.4f1"
        and (platform.system(), platform.machine(), platform.mac_ver()[0])
        == ("Darwin", "arm64", "26.0")
        and editor.stat().st_ctime < book.started["at"]
        and time.monotonic() >= book.closure["ticks"]
        and previous_store.fingerprint() == CODE
        and old.build.fingerprint(cfg) == FINGERPRINT
        and file_hash(old.build.HELPERS / "SimulatorDriver.cs") == digest(instrument.source()),
        "different host, build or driver",
    )
    return book


def verified(st, *, archive=False):
    """Never manufacture an isolation file. Verify the actual proof inside the locked prior root."""
    prior = st.prior
    book = host(prior)
    old, new = previous._core, engine._core
    cfg = new.launcher.CFG
    require(
        st.selected == prior.selected
        and st.home != prior.home
        and tree_hash(new.build.HELPERS) == tree_hash(old.build.HELPERS)
        and new.build.fingerprint(cfg) == FINGERPRINT,
        "different controls",
    )
    proof = old.mac.require_isolated(cfg)
    require(proof["launcher"] == FINGERPRINT, "different isolation launcher")
    if archive:
        require(
            previous.check(prior, "isolation", book) == "verified before removal",
            "unverified original isolation archive",
        )
    sealed, trials = previous._prior.shutdown.recover(prior.journal("stability"))
    require(len(sealed) == 2 and len(trials) == 5, "unverified protected products")
    protected = previous._prior.shutdown.domain.protect(sealed)
    result = {
        "study": plan.PLAN["isolation"],
        "release": RELEASE,
        "heads": HEADS,
        "launcher": FINGERPRINT,
        "proof": digest(canonical(proof)),
        "protected": protected,
        "original_launches": len(trials),
        "new_launches": 0,
        "inference": 0,
    }
    return result, proof, sealed


def confirmed(st):
    (saved,) = [
        e["data"]["result"]
        for e in st.journal("events").items
        if e["kind"] == "done" and e["data"]["stage"] == "carry"
    ]
    result, proof, sealed = verified(st)
    require(saved == result, "unsealed isolation reference")
    return proof, sealed


@contextmanager
def for_products(st):
    # Rebind only the fresh controller's check, for this unit and no other operation.
    core = engine._core
    previous_check, previous_run = core.mac.require_isolated, core.run_one
    proof, sealed = confirmed(st)
    domain = previous._prior.shutdown.domain
    original = [s["app"] for s in sealed.values()]

    def check(cfg):
        require(cfg == core.launcher.CFG and confirmed(st)[0] == proof, "unmatched isolation proof")
        return proof

    def run(runner, unit, folder, apps, job, app):
        require(runner.store is st and unit in ("life-free", "transfer"), "unregistered product")
        domain.protect(sealed)
        domain.unique([*original, *apps])
        result = previous_run(runner, unit, folder, apps, job, app)
        domain.protect(sealed)
        return result

    try:
        core.mac.require_isolated, core.run_one = check, run
        yield
    finally:
        core.mac.require_isolated, core.run_one = previous_check, previous_run
