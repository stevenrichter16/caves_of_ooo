"""Read-only checks of the closed study. No OAuth or inference code is used here."""

import fcntl
import os
from contextlib import ExitStack, contextmanager
from dataclasses import asdict

from player_sim.controls import tap
from player_sim.storage import (
    LEGACY,
    REPO,
    ROOT,
    canonical,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
)
from sixway import build_evidence, experiment, play, sources, store
from sixway.budget import Ledger

from . import plan


@contextmanager
def locked():
    """Acquire the three previous locks through read-only descriptors, including v4."""
    with ExitStack() as stack:
        locks = []
        for folder in (LEGACY, ROOT, store.HOME):
            f = stack.enter_context(safe(folder / "lock").open("rb"))
            require(os.fstat(f.fileno()).st_uid == os.getuid(), "foreign archive")
            try:
                fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError:
                require(False, "simulator busy")
            locks.append(f)
        old = store.Store(store.HOME, locks, enroll=False)
        old.validate(idle=True)
        yield old
        old.validate(idle=True)


def fixtures():
    """Only the two published repository PNGs. Never used in the network path."""
    base = REPO / "Docs/Verification/FirstTenHours/Reed"
    previous, current = (
        safe(base / ("Roam03-" + stem + ".png")).read_bytes()
        for stem in ("cutcinder", "chestwestg5296")
    )
    history = [
        tap(*keys.split("+"))
        for keys in (
            "Q L Enter Escape LeftShift+Comma LeftArrow LeftShift+Period C Numpad3".split()
        )
    ]
    expected = {
        0: ("0b67632e6484fae", "89fa9f4437b2269"),
        1: ("4181d046ee5faf7", "320c777ac6e6bce"),
        8: ("5a574a1e035f1b9", "0bb3b39e74a191f"),
        9: ("fc321003d0706e4", "5badcb361add9d4"),
    }
    for n, prefixes in expected.items():
        context = play.public_step(previous if n else None, current, history[:n])
        require(context.actions == tuple(history[:n][-8:]), "history mismatch")
        for arm, prefix in zip(("E", "F"), prefixes, strict=True):
            draw = plan.LIVES[arm][n]
            req, _ = plan.checked(context, "curious", draw)
            require(req.fingerprint().startswith(prefix), "fixture mismatch")
            if n:
                other = play.public_step(current, previous, history[:n])
                rev, _ = plan.checked(other, "curious", draw)
                require(rev.fingerprint() != req.fingerprint(), "order insensitive")
    return dict(fixtures=8, reversed=6)


def fixed(old, frozen, draw):
    require(draw in plan.FIXED, "ineligible fixed screen")
    (row,) = [r for r in frozen["draws"] if r["draw"] == asdict(draw)]
    require(row["available"] and draw.case in frozen["sources"], "missing stimulus")
    public, profile = sources.read_case(old.home, draw.case)
    request, wire = plan.checked(
        public, profile, draw, reference=(row["request"], row["operations"]["generate"])
    )
    return public, profile, request, wire


def historical(old):
    plan.preflight()
    old.validate(idle=True)
    frozen = experiment.frozen(old, full=True)
    require(set(frozen["sources"]) == {d.case for d in plan.FIXED}, "changed exclusions")
    cases = {}
    for d in plan.FIXED:
        _, _, req, wire = fixed(old, frozen, d)
        cases[d.key] = [req.fingerprint(), digest(wire)]
    book = Ledger(old)
    matched = {}
    for arm, draws in plan.LIVES.items():
        unit = draws[0].case
        require(build_evidence.check(old, unit) == "verified before removal", "unverified source")
        run, record = play.member(old, unit)
        choices = rows(run / "choices.jsonl")
        _, _, batches = build_evidence.driver(run)
        require(len(choices) == record["cap"] == 80 and len(batches) == 82, "incomplete life")
        actions, receipts = [], []
        for n, (draw, choice) in enumerate(zip(draws, choices, strict=True), 1):
            context = play.public_step(
                batches[n - 2][2] if n > 1 else None, batches[n - 1][2], actions
            )
            name = draw.key + "-generate"
            path = safe(old.home / "requests" / (name + ".json"))
            row = read(path)
            final = book.account.final[name]
            req, wire = plan.checked(
                context, "curious", draw, reference=(row["digest"], row["wire"])
            )
            event = batches[n][0]
            delivered = dict(kind=event["kind"], keys=event["keys"])
            require(
                row["request"] == req.record()
                and final["result"] == file_hash(path)
                and final["wire"] == row["wire"]
                and choice["operation"] == "generate"
                and choice["draw"] == row["draw"] == draw.key
                and choice["batch"] == event["batch"] == n + 1
                and choice["action"] == row["action"] == delivered
                and not row["error"],
                "historical link mismatch",
            )
            receipts.append([draw.key, row["digest"], row["wire"], digest(wire)])
            actions.append(delivered)
        matched[arm] = dict(
            inputs=len(receipts), bodies=len(receipts), proof=digest(canonical(receipts))
        )
    require(sum(row["inputs"] for row in matched.values()) == 160, "incomplete comparison")
    return dict(
        reference=plan.PLAN["reference"],
        registration=file_hash(old.home / "registration.json"),
        fixed=cases,
        matched=matched,
        **fixtures(),
    )
