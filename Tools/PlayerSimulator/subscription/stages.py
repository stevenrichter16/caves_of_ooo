"""One pilot, fixed choices, then diagnostic probes. No path from a static reply to a key."""

from player_sim.storage import canonical, digest, file_hash, require
from sixway import experiment as reference
from sixway.experiment import log
from sixway.space import MIB

from . import archive, plan
from .network import Halt
from .runtime.budget import Ledger, operation
from .runtime.static import Runner

BLOCKS = {"pilot": (plan.PILOT,), "silent": plan.FIXED[:30], "question": plan.FIXED[30:]}


def baseline(study, old):
    old.validate(idle=True)
    a = study.reference
    require(
        a["registration"] == file_hash(old.home / "registration.json")
        and a["reference"] == plan.PLAN["reference"]
        and a["fixtures"] == 8
        and a["reversed"] == 6
        and set(a["matched"]) == {"E", "F"}
        and all(x["inputs"] == x["bodies"] == 80 for x in a["matched"].values())
        and set(a["fixed"]) == {d.key for d in plan.FIXED},
        "unverified archive",
    )
    return reference.frozen(old)


def inputs(old, frozen, draw):
    if draw in plan.PILOTS:
        packet = plan.pilot(draw)
        return packet, "curious", *plan.checked(packet, "curious", draw)
    return archive.fixed(old, frozen, draw)


def draws(book, name):
    if name == "pilot" and book.checks:
        return (plan.CHECKS[book.checks - 1],)
    if name == "pilot" and book.diagnostic:
        return (plan.D1,)
    return (plan.A1,) if name == "pilot" and book.amended else BLOCKS[name]


def proof(book, old, frozen, name):
    members = {}
    for draw in draws(book, name):
        _, _, req, wire = inputs(old, frozen, draw)
        row = book.replay(draw, req, wire)
        require(row["error"] is None and row["action"] is not None, "unsuccessful block")
        members[draw.key] = book.final[operation(draw)]["sha"]
    return dict(count=len(members), sha=digest(canonical(members)))


def audited(book, old, frozen, name):
    (seal,) = log(book.store, name + "-sealed")
    require(seal == proof(book, old, frozen, name), "changed static block")
    return seal


def run(study, old, space, connection, name):
    frozen = baseline(study, old)
    book = Ledger(study)
    book.ready()
    for stage in BLOCKS:
        if stage == name:
            break
        audited(book, old, frozen, stage)
    require(name in BLOCKS and not log(study, name + "-sealed"), "unknown or closed block")
    selected = draws(book, name)
    space.phase(name, builds=0, evidence=128 * MIB)
    runner = Runner(book, space, cloud=connection)
    for i, draw in enumerate(selected, 1):
        public, profile, req, wire = inputs(old, frozen, draw)
        if operation(draw) in book.final:
            row = book.replay(draw, req, wire)
        else:
            row = runner.decide(public, profile, draw)
        require(book.replay(draw, req, wire) == row, "unverified generation")
        if name == "pilot":
            print(
                "No game, delivery disabled. Pilot result",
                row["result"],
                "seconds",
                round(row["elapsed"], 3),
                flush=True,
            )
        if row["error"]:
            safe = {
                k: row["result"].get(k)
                for k in (
                    "fault",
                    "status",
                    "code",
                    "param",
                    "echo",
                    "phase",
                    "reason",
                    "mime",
                    "encoding",
                )
            }
            print("Block halted", safe, flush=True)
            raise Halt("generation-failed")
        if i % 5 == 0:
            print(name, i, "of", len(selected), "verified", flush=True)
    seal = proof(Ledger(study), old, frozen, name)
    study.journal("assignments").write(name + "-sealed", **seal)
    space.boundary(name + "-sealed")
    print(name, "sealed", seal, book.summary(), flush=True)
