"""One-time owner grant and stage transitions. Readback needs no vault or process."""

import sys
from pathlib import Path

from player_sim.storage import BASE, atomic, canonical, digest, file_hash, git, read, require, safe
from sixway.experiment import log
from sixway.space import MIB
from subscription.study import ENV

from . import history, instrument, locks, operations, plan, rehearsal, store

HISTORY = "de14434fd38639308afb41a57275e3dda1951f6443d0c0f16b68c98bf43988bc"
HISTORY_PAGE = "174bd0a6d4e4c3fa57d64ce9e2be6eb9f7f54be1720e14cd0d82bd40404457a7"
PINS = (HISTORY, HISTORY_PAGE)
SETUP = tuple(operations.UNITS)[1:10]
PLAY = tuple(operations.UNITS)[10:]
ORDER = (
    "preflight-1",
    "preflight-2",
    "pilot",
    "isolation",
    *SETUP,
    "stimuli",
    "notice",
    "crop",
    *PLAY,
)
GRANT = BASE / "Docs/Campaign-2-Astra-Implementation-Prompt.md"
SCORING = BASE / "Docs/Campaign-2-Starter-A.md"


def mac():
    require(
        sys.platform == "darwin"
        and Path(sys.prefix) == ENV
        and ENV.is_dir()
        and Path(sys.executable).parent == ENV / "bin",
        "use the registered app environment",
    )


def current():
    mac()
    require(
        git("branch", "--show-current") == "feature/player-simulator"
        and not git("status", "--porcelain", "--", "Tools/PlayerSimulator"),
        "commit the simulator first",
    )
    return git("rev-parse", "HEAD")


def spec():
    return dict(
        schema=2,
        order=list(ORDER),
        registration=operations.freeze(),
        selection=plan.SLOT_HASH,
        authorization=file_hash(GRANT),
        scoring=file_hash(SCORING),
        settings=plan.PIN,
        parent=plan.GRANT,
        history=list(PINS),
        rehearsal=rehearsal.PACKETS,
        policies=["attention-1", "queue-1"],
        reserved=["two unseen worlds", "fishing"],
    )


def history_files(closed, old):
    result = history.audit(closed, old)
    data = canonical(result)
    page = history.display(result)
    require((digest(data), digest(page)) == PINS, "historical annotation drift")
    return {"history-v2.json": data, "history-v2.html": page}


def heads(*stores):
    return digest(
        canonical([{k: v.head for k, v in archive.journals.items()} for archive in stores])
    )


def enroll():
    revision = current()
    require(not safe(locks.HOME).exists(), "one enrollment only")
    initial = store.admit_initial()
    proof = rehearsal.full()
    require(
        proof["replay"] == rehearsal.PACKETS and proof["real_attempts"] == 0, "rehearsal changed"
    )
    registration = spec()
    controls = dict(
        credits=False,
        cap="at-most-10",
        source="owner",
        ceiling=499,
        revision=revision,
        code=store.fingerprint(),
        initial=initial,
        consent_date="2026-12-23",
        specification=digest(canonical(registration)),
    )
    with store.open_study(enrollment=controls) as (st, closed, old):
        space = store.Capacity(st)
        space.check("registration", 64 * MIB)
        for name, content in history_files(closed, old).items():
            atomic(st.home / "records" / name, content)
        instrument.install(st.home, creating=True)
        atomic(st.home / "protocol.json", registration)
        atomic(st.home / "records" / "rehearsal.json", proof)
        st.journal("assignments").write(
            "qualified", archives=heads(closed, old), rehearsal=digest(canonical(proof))
        )
        verify(st, closed, old)
        space.check("enrolled", MIB)
    return dict(enrolled=plan.STUDY, revision=revision, offline=True, real_attempts=0)


def verify(st, closed, old, *, full=False):
    st.validate(idle=True)
    (qualification,) = log(st, "qualified")
    registration = read(st.home / "protocol.json")
    proof = read(st.home / "records/rehearsal.json")
    require(
        qualification == dict(archives=heads(closed, old), rehearsal=digest(canonical(proof)))
        and proof["replay"] == rehearsal.PACKETS
        and registration == spec()
        and st.enrollment["specification"] == digest(canonical(registration))
        and st.enrollment["code"] == store.fingerprint()
        and tuple(file_hash(st.home / "records" / f"history-v2.{ext}") for ext in ("json", "html"))
        == PINS,
        "eligibility or code changed",
    )
    instrument.install(st.home)
    if full:
        for name, content in history_files(closed, old).items():
            require((st.home / "records" / name).read_bytes() == content, "changed retrospective")


def completed(st):
    events = st.journal("events").items
    done = []
    active = None
    blocked = None
    for e in events:
        action = e["kind"]
        d = e["data"]
        require(len(done) < len(ORDER) and d["stage"] == ORDER[len(done)], "out of order")
        if action == "begin":
            require(active is None and blocked is None, "unfinished stage")
            active = d["stage"]
        elif action == "recovery-needed":
            require(active and active.startswith("preflight-"), "unregistered recovery")
            blocked = d["category"]
            active = None
        elif action == "recovered":
            require(blocked and not active, "no recovery required")
            blocked = None
        elif action == "done":
            require(active and not blocked, "unexpected completion")
            done.append(active)
            active = None
        elif action == "halt":
            require(active and e is events[-1], "operation after safety stop")
        else:
            require(False, "unknown stage")
    return done, active, blocked


def next_stage(st):
    done, active, blocked = completed(st)
    require(not active and not blocked and len(done) < len(ORDER), "interrupted or closed study")
    return ORDER[len(done)]


def allow(st, book, stage):
    require(
        not book.closure and not book.pending and not book.fault and next_stage(st) == stage,
        "stage gate",
    )
    if stage.startswith("preflight"):
        require(
            not book.attempts and len(book.preflights) == int(stage[-1]) - 1, "preflight counter"
        )
    else:
        require(len(book.preflights) == 2, "missing return check")
        if stage == "pilot":
            require(book.next == plan.SLOTS[0], "pilot unavailable")
        else:
            pilot = book.receipts.get(plan.SLOTS[0].id)
            require(pilot and not pilot["fault"], "pilot gate")
            from . import contract, dispatch

            dispatch.replay(book, plan.SLOTS[0], contract.pilot())
            if stage != "isolation":
                from .runtime import launcher

                launcher.mac.require_isolated(launcher.CFG)
