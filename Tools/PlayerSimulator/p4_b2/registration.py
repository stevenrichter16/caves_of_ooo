"""Publish and pin the reviewed code and controls before spending the new allowance."""

import time
from datetime import UTC, datetime

from campaign2 import registration as original
from p4_stage_b import store as old_store
from player_sim.storage import atomic, canonical, digest, read, require, safe
from Review import p4_stage_b as historical
from sixway.experiment import log
from sixway.space import MIB

from . import budget, carry, engine, instrument, locks, plan, private, store
from .vault import AppVault

_base = private("registration")
_base.proposal = plan
_base.CUTOFF = (0, 0, 0, 0, 2)
_spec = _base.specification
completed, allow, qualify = _base.completed, _base.allow, _base.qualify


def specification():
    return dict(
        _spec(),
        schema=4,
        isolation=carry._prior._base.HEADS,
        restart=carry._prior.restart.HEADS,
        previous={
            "release": historical.RELEASE,
            "heads": historical.HEADS,
            "closed": True,
            "post_exit": "missing",
        },
        telemetry="owner confirmed blocked credits and weekly cap, unknown percentage",
    )


_base.specification = specification


def verify(st, closed, old, *, live=True):
    st.validate(idle=True)
    carry.anchor(st.previous)
    (approval,) = log(st, "qualified")
    spec = read(st.home / "protocol.json")
    require(
        st.selected == st.previous.selected
        and approval == {"archives": original.heads(closed, old), "plan": plan.report()}
        and spec == specification()
        and digest(canonical(spec)) == st.enrollment["specification"]
        and st.enrollment["ceiling"] == 66
        and st.enrollment["settling"] == plan.SETTLING
        and st.enrollment["code"] == store.fingerprint(),
        "changed registration",
    )
    if live:
        require(
            all(st.enrollment[k] == v for k, v in qualify().items()),
            "changed live release",
        )
    instrument.install(st.home)
    engine.check_seals(st)


def enroll(*, owner_confirmed):
    require(
        owner_confirmed is True and not any(safe(p).exists() for p in locks.ROOTS),
        "missing current owner controls or existing enrollment",
    )
    # Check the pinned partial audit under its own read-only lock chain.
    result = historical.verify()
    require(
        result["shutdown_verified"]
        and result["ledger_closed"]
        and not result["completed"]
        and result["post_exit"] == "missing"
        and result["remaining"] == 0,
        "predecessor audit unavailable",
    )
    with old_store.open_study(readonly=True) as (prev, _, _):
        carry.previous(prev)
    controls = dict(
        credits=False,
        cap="at-most-10",
        source="owner",
        ceiling=plan.LIMITS["attempts"],
        consent_date=datetime.now(UTC).date().isoformat(),
        settling=plan.SETTLING,
        initial=store.admit_initial(),
        **qualify(),
    )
    vault = AppVault()
    require(vault.get(budget.WATERMARK) is None, "existing protected watermark")
    anchor = {"at": time.time(), "ticks": time.monotonic()}
    with store.open_study(enrollment=controls) as (st, closed, old):
        book = budget.Book(st, vault=vault)
        book.start(anchor)
        space = store.Capacity(st)
        space.check("registration", 64 * MIB)
        instrument.install(st.home, creating=True)
        atomic(st.home / "protocol.json", specification())
        st.journal("assignments").write(
            "qualified", archives=original.heads(closed, old), plan=plan.report()
        )
        verify(st, closed, old)
        space.check("enrolled", MIB)
        book.reconcile()
        return {
            "study": plan.STUDY,
            "revision": controls["revision"],
            "game": plan.GAME,
            "started": anchor["at"],
            "until": anchor["at"] + plan.LIMITS["seconds"],
            "attempts": 0,
        }
