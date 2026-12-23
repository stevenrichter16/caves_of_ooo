"""One new grant. Bind the original interruption, shutdown qualification and gameplay-first order."""

from player_sim.storage import BASE, atomic, canonical, digest, file_hash, git, read, require, safe
from sixway.space import MIB

from . import instrument, locks, operations, plan, rehearsal, store
from .inherit import reviewed
from .lab import validation

_core = reviewed("registration")
mac, current, heads = _core.mac, _core.current, _core.heads
completed, next_stage, allow = _core.completed, _core.next_stage, _core.allow
SETUP = operations.PREREQUISITES + operations.CONTROLS
PLAY = operations.LIVES + operations.HABITS
ORDER = _core.ORDER = (
    "preflight-1",
    "preflight-2",
    "pilot",
    "isolation",
    *operations.PREREQUISITES,
    *operations.LIVES,
    *operations.CONTROLS,
    "stimuli",
    "notice",
    "crop",
    *operations.HABITS,
)
_core.GRANT = BASE / "Docs/Campaign-2-Starter-B-Authorization.md"
STOP_DIGEST = "d628005ca4427a8703aae0380a6322e0aebd7563cb16b8a783bb535fe37282b6"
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


def release(a, diag, closed, old, *, full):
    if full:
        from Review import stop_audit

        data, _ = stop_audit.verify(a, closed, old)
        require(digest(canonical(data)) == STOP_DIGEST, "changed Starter A incident")
    result = validation.verified(diag, full=full)
    require(
        result["attempts"] == 32
        and result["protected_failures"] == 0
        and result["alternating_cycles"] == 3
        and result["cold_resumes"] == 4
        and result["arrangements"] == 3
        and result["status"] == "verified",
        "incomplete shutdown validation",
    )
    return dict(
        incident=STOP_DIGEST,
        prior=heads(a, diag),
        diagnostic=digest(canonical(result)),
        settling=result["correction"],
    )


def check_rehearsal(proof):
    require(
        proof["replay"] == rehearsal.PACKETS
        and proof["ordered"] == rehearsal.ORDERED
        and proof["assignments"] == 499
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
    with locks.prior() as (a, diag, closed, old):
        provenance = release(a, diag, closed, old, full=True)
        initial = store.admit_initial(store.diagnostic_bytes(diag))
        history = _core.history_files(closed, old)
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
    evidence = release(st.interrupted, st.diagnostic, closed, old, full=full)
    require(all(st.enrollment[k] == v for k, v in evidence.items()), "changed release")
    check_rehearsal(read(st.home / "records" / "rehearsal.json"))
