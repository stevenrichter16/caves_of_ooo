"""Owner-confirmed one-time enrollment and gating on the registered assignment prefix."""

import os
import shutil
import time
from pathlib import Path
from types import FunctionType

from campaign2 import registration as original
from phase4 import plan as proposal
from player_sim.storage import (
    atomic,
    canonical,
    digest,
    file_hash,
    git,
    read,
    require,
    safe,
)
from sixway.experiment import log
from sixway.space import MIB
from subscription import plan as subscription

from . import budget, engine, instrument, locks, operations, pilot, plan, store
from .vault import AppVault

completed = FunctionType(
    original.completed.__code__, dict(original.completed.__globals__, ORDER=plan.ORDER)
)
CUTOFF = (0, 0, 0, 0, 2, 226, 264)


def specification():
    return {
        "schema": 1,
        "release": plan.PLAN,
        "execution": list(plan.ORDER),
        "products": operations.freeze(),
        "dry": proposal.report(),
        "settling": plan.SETTLING,
        "telemetry": "owner settings confirmed, no inferred percentage",
        "study_seed": "first fresh Classic opening before any autonomous selection",
        "release_at": "verified free exit",
        "final_at": "sealed review and reconciliation",
    }


def qualify():
    plan.check()
    subscription.preflight()
    original.mac()
    binary = shutil.which("tesseract")
    require(
        binary and os.path.isabs(binary) and "OPENAI_API_KEY" not in os.environ,
        "unsupported environment",
    )
    revision = original.current()
    require(
        git("rev-parse", "origin/feature/player-simulator") == revision
        and not git(
            "diff",
            "--name-only",
            plan.GAME,
            revision,
            "--",
            "Assets",
            "Packages",
            "ProjectSettings",
        ),
        "unpublished release or changed game",
    )
    return {
        "revision": revision,
        "code": store.fingerprint(),
        "specification": digest(canonical(specification())),
        "ocr": file_hash(Path(binary).resolve()),
    }


def verify(st, closed, old, *, live=True):
    st.validate(idle=True)
    (qualification,) = log(st, "qualified")
    spec = read(st.home / "protocol.json")
    require(
        qualification == {"archives": original.heads(closed, old), "plan": proposal.report()}
        and spec == specification()
        and digest(canonical(spec)) == st.enrollment["specification"]
        and st.enrollment["ceiling"] == 300
        and st.enrollment["settling"] == plan.SETTLING
        and st.enrollment["code"] == store.fingerprint(),
        "changed registration",
    )
    if live:
        require(all(st.enrollment[k] == v for k, v in qualify().items()), "changed checked release")
    instrument.install(st.home)
    engine.check_seals(st)


def enroll():
    controls = dict(
        credits=False,
        cap="at-most-10",
        source="owner",
        ceiling=300,
        consent_date="2026-12-24",
        settling=plan.SETTLING,
        initial=store.admit_initial(),
        **qualify(),
    )
    require(not any(safe(p).exists() for p in locks.ROOTS), "duplicate enrollment")
    vault = AppVault()
    require(vault.get(budget.WATERMARK) is None, "existing enrollment watermark")
    anchor = {"at": time.time(), "ticks": time.monotonic()}
    with store.open_study(enrollment=controls) as (st, closed, old):
        book = budget.Book(st, vault=vault)
        book.start(anchor)
        space = store.Capacity(st)
        space.check("registration", 64 * MIB)
        instrument.install(st.home, creating=True)
        atomic(st.home / "protocol.json", specification())
        st.journal("assignments").write(
            "qualified", archives=original.heads(closed, old), plan=proposal.report()
        )
        verify(st, closed, old)
        space.check("enrolled", MIB)
        book.reconcile()
        return {
            "enrolled": plan.STUDY,
            "revision": controls["revision"],
            "started": anchor["at"],
            "until": anchor["at"] + plan.LIMITS["seconds"],
            "attempts": 0,
        }


def allow(st, book, stage):
    done, active, blocked = completed(st)
    i = len(done)
    require(
        not active
        and not blocked
        and i < len(plan.ORDER)
        and stage == plan.ORDER[i]
        and book.index == CUTOFF[i]
        and len(book.preflights) == min(i, 2)
        and not book.closure
        and not book.pending
        and not book.fault,
        "wrong stage, incomplete or closed",
    )
    book.reconcile()
    book.check()
    expected = [key for key in done if key in operations.UNITS]
    require(
        [e["unit"] for e in log(st, "closed")] == [e["unit"] for e in log(st, "opened")] == expected
        and [r["data"]["unit"] for r in st.journal("cleanup").items if r["kind"] == "retired"]
        == expected,
        "unreleased build",
    )
    if "isolation" in done:
        engine._core.mac.require_isolated(engine._core.launcher.CFG)
    if "pilot" in done:
        (proof,) = [
            r["data"]["result"]
            for r in st.journal("events").items
            if r["kind"] == "done" and r["data"]["stage"] == "pilot"
        ]
        require(pilot.check(book) == proof, "pilot replay failed")
    if done:
        last = [r["data"] for r in st.journal("events").items if r["kind"] == "done"][-1]
        require(
            all(st.journal(k).head == v for k, v in last["heads"].items()), "changed stage seal"
        )
