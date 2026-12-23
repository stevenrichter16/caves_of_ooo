"""One operator-requested change of timing. Never suspend or resume a running game."""

from player_sim.storage import canonical, checked_id, digest, file_hash, git, require, safe
from . import build_evidence, experiment as xp, reconcile
from .design import life_draw
from .space import MIB

FIRST = life_draw(0, 1).case
DEFERRED = life_draw(1, 1).case


def plan_order(store):
    return [1, 2, 0, 3] if xp.log(store, "local-checkpoint") else [0, 1, 2, 3]


def before_pair(store, index):
    order = plan_order(store)
    require(
        [v["index"] for v in xp.log(store, "pair_closed")] == order[: order.index(index)],
        "wrong pair order",
    )


def unopened(store, book, slot):
    """The existing launcher stopped after naming a run but before registering a build."""
    store.validate(idle=True)
    require(not safe(store.home / "service.json").exists(), "server in use")
    require(
        slot["index"] == 1
        and slot["unit"] == DEFERRED
        and slot["cap"] == 80
        and not safe(store.home / checked_id(slot["name"])).exists(),
        "wrong or previously used slot",
    )
    require(
        [e for e in xp.log(store, "life") if e["unit"] == DEFERRED] == [slot]
        and sum(e["unit"] == DEFERRED for e in xp.log(store, "opened")) == 1
        and not any(
            e["unit"] == DEFERRED for event in ("closed", "omitted") for e in xp.log(store, event)
        )
        and not any(e["data"]["unit"] == DEFERRED for e in store.journal("cleanup").items)
        and not any(
            f"-live-{DEFERRED}-" in op
            for op in book.account.final.keys() | book.account.inflight.keys()
        )
        and "live-Q1" in book.account.blocks,
        "deferred member already used or missing",
    )


def checkpoint(store, space, book):
    require(
        not xp.log(store, "local-checkpoint")
        and not xp.log(store, "funding-restored")
        and not xp.log(store, "pair_closed")
        and not xp.log(store, "omitted")
        and xp.log(store, "graded"),
        "wrong checkpoint boundary",
    )
    (pair,) = xp.log(store, "pair")
    first, slot = xp.log(store, "life")
    require(
        (pair["index"], pair["provider"], pair["cap"], pair["block"]) == (0, "Q", 80, "live-Q1")
        and (first["index"], first["unit"], first["cap"]) == (0, FIRST, pair["cap"]),
        "changed assigned pair",
    )
    unopened(store, book, slot)
    reconcile.liabilities(store, book)
    registration = xp.frozen(store, full=True)
    require(
        build_evidence.check(store, FIRST) == "verified before removal", "first life incomplete"
    )
    (closed,) = [e for e in xp.log(store, "closed") if e["unit"] == FIRST]
    require(closed["data"]["name"] == first["name"], "wrong first playthrough")
    log = store.journal("assignments")
    space.check("operator-checkpoint", 2 * MIB)
    log.write(
        "local-checkpoint",
        authority="operator requested cloud priority",
        order=[1, 2, 0, 3],
        prior=digest(canonical(closed)),
        protocol=registration["protocol"],
        pending=slot,
        finance=book.journal.head,
        registration=file_hash(store.home / "registration.json"),
    )
    verify(store, book)
    print("Local checkpoint verified. Next member has no build, launch, decision or input.")


def verify(store, book):
    (record,) = xp.log(store, "local-checkpoint")
    (closed,) = [e for e in xp.log(store, "closed") if e["unit"] == FIRST]
    head = record["finance"]
    require(
        record["order"] == plan_order(store)
        and record["prior"] == digest(canonical(closed))
        and record["protocol"] == xp.preflight()
        and record["registration"] == file_hash(store.home / "registration.json")
        and (head == book.journal.head or any(r["previous"] == head for r in book.journal.items))
        and [r for r in xp.log(store, "life") if r["index"] == 1] == [record["pending"]],
        "checkpoint changed",
    )
    resumed = xp.log(store, "local-continued")
    if resumed:
        require(
            len(resumed) == 1
            and resumed[0]["unit"] == DEFERRED
            and resumed[0]["pending"] == record["pending"],
            "wrong deferred allocation",
        )
    else:
        unopened(store, book, record["pending"])
    return record["pending"]


def take(store, book):
    """Consume the unlaunched allocation once, and only after both cloud blocks."""
    before_pair(store, 0)
    require(
        xp.log(store, "local-checkpoint") and not xp.log(store, "local-continued"), "not pending"
    )
    slot = verify(store, book)
    require(build_evidence.check(store, FIRST) == "verified before removal", "lost first member")
    store.journal("assignments").write(
        "local-continued", unit=DEFERRED, pending=slot, revision=git("rev-parse", "HEAD")
    )
    return slot
