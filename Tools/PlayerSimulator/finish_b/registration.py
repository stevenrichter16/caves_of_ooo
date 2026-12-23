"""One new enrollment gated on the specific, permanently closed B record."""

from player_sim.storage import BASE, atomic, canonical, digest, file_hash, git, read, require, safe
from Review import b_interruption, b_review
from sixway.space import MIB
from starter_b import budget as old_budget
from starter_b import contract as prior_contract
from starter_b import dispatch as prior_dispatch
from starter_b import engine as prior_engine
from starter_b import registration as previous

from . import instrument, locks, operations, plan, rehearsal, store
from .inherit import reviewed

_core = reviewed("registration")
mac, current, heads = _core.mac, _core.current, _core.heads
completed, next_stage = _core.completed, _core.next_stage
SETUP = operations.CONTROLS
PLAY = operations.LIVES + operations.HABITS
ORDER = _core.ORDER = (
    "preflight-1",
    "preflight-2",
    "isolation",
    *operations.LIVES,
    *operations.CONTROLS,
    "stimuli",
    "notice",
    "crop",
    *operations.HABITS,
)
_core.GRANT = BASE / "Docs/Campaign-2-Finish-B.md"
STOP_DIGEST = "5f8a7b024b1c53ab998bd261c68e380a3cb05517f0034d266f5ac7a30be440c3"
_original_spec = _core.spec


def spec():
    return dict(
        _original_spec(),
        revision=file_hash(BASE / "Docs/Campaign-2-Starter-B-Revision.md"),
        protocol=file_hash(BASE / "Docs/Campaign-2-Starter-B-Protocol.md"),
        blocks=plan.PLAN["blocks"],
        original_slots=plan.original.SLOT_HASH,
        order_proof=rehearsal.ORDERED,
        exploratory="eligible autonomous starts differing only in raw or normalized image hashes, never paired",
    )


_core.spec = spec


def release(baseline, closed, old, *, full):
    if full:
        data, book, actors = b_interruption.verify(baseline, closed, old)
        require(digest(canonical(data)) == STOP_DIGEST, "changed B interruption")
        b_review.run(book, actors, "pages", None, STOP_DIGEST)
    else:
        book = old_budget.Book(baseline)
        b_interruption.boundary(baseline, book)
        previous.verify(b_interruption.Released(baseline, 11), closed, old)
    pilot = prior_dispatch.replay(book, plan.original.SLOTS[0], prior_contract.pilot())
    require(
        not pilot["result"]["fault"]
        and book.known == plan.KNOWN
        and book.unknown == 1
        and len(book.attempts) == plan.SPENT
        and not set(book.attempts).intersection(plan.BY_ID),
        "unverified original pilot or spending",
    )
    return dict(
        incident=STOP_DIGEST,
        review=b_review.SEALED,
        prior=heads(baseline, baseline.interrupted, baseline.diagnostic),
        pilot=digest(canonical(pilot)),
        worlds=prior_engine.worlds(baseline),
        snapshots={w: prior_engine.parent(baseline, w)["sha256"] for w in ("w1", "w2")},
        settling=baseline.enrollment["settling"],
    )


def allow(st, book, stage):
    require(
        not book.closure and not book.pending and not book.fault and next_stage(st) == stage,
        "stage gate",
    )
    if stage.startswith("preflight"):
        require(
            not book.attempts and len(book.preflights) == int(stage[-1]) - 1, "preflight counter"
        )
        return
    require(
        len(book.preflights) == 2 and st.enrollment["incident"] == STOP_DIGEST,
        "missing return check or historical release",
    )
    prior_book = old_budget.Book(st.baseline)
    pilot = prior_dispatch.replay(prior_book, plan.original.SLOTS[0], prior_contract.pilot())
    require(
        not pilot["result"]["fault"] and digest(canonical(pilot)) == st.enrollment["pilot"],
        "changed pilot",
    )
    if stage != "isolation":
        from .runtime import launcher

        launcher.mac.require_isolated(launcher.CFG)


def check_rehearsal(proof):
    require(
        proof["replay"] == rehearsal.PACKETS
        and proof["ordered"] == rehearsal.ORDERED
        and proof["assignments"] == 328
        and proof["real_attempts"] == 0,
        "changed rehearsal",
    )


def enroll():
    revision = current()
    require(
        not safe(locks.HOME).exists()
        and git("rev-parse", "origin/feature/player-simulator") == revision,
        "duplicate or unpublished enrollment",
    )
    plan.check()
    proof = rehearsal.full()
    check_rehearsal(proof)
    with locks.prior() as (baseline, closed, old):
        provenance = release(baseline, closed, old, full=True)
        initial = store.admit_initial(baseline.diagnostic_bytes)
        history = _core.history_files(closed, old)
    registration = spec()
    controls = dict(
        credits=False,
        cap="at-most-10",
        source="owner",
        ceiling=328,
        revision=revision,
        code=store.fingerprint(),
        initial=initial,
        consent_date="2026-12-23",
        specification=digest(canonical(registration)),
        **provenance,
    )
    require(current() == revision, "changed before freeze")
    with store.open_study(enrollment=controls) as (st, closed, old):
        space = store.Capacity(st)
        space.check("registration", 64 * MIB)
        for name, content in history.items():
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
    from . import engine

    _core.verify(st, closed, old, full=full)
    engine.check_seals(st)
    evidence = release(st.baseline, closed, old, full=full)
    require(all(st.enrollment[k] == v for k, v in evidence.items()), "changed release")
    check_rehearsal(read(st.home / "records" / "rehearsal.json"))
