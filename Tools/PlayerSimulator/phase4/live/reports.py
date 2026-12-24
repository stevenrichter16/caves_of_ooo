"""Track A consumes only sealed free choices and delivered actions after native replay."""

from types import FunctionType

from campaign2 import viewer
from phase4 import plan as proposal
from player_sim.storage import atomic, canonical, digest, read, require, rows
from Review import life

from . import plan


def recording(book, run, roster):
    require(run.name in proposal.FREE, "unregistered early report")
    events = rows(run / "player/events.jsonl")
    for key in book.attempts:
        slot = roster[key]
        if slot.origin != run.name or slot.block != 4:
            continue
        packet = book.attempts[key]["payload"]
        receipt = read(book.store.home / "receipts" / (key + ".json"))
        require(
            receipt["packet"] == packet
            and digest(canonical(receipt)) == book.receipts[key]["hash"],
            "unverified choice",
        )
        selected = [e for e in events if e["slot"] == key]
        seq = [e["event"] for e in selected]
        action = receipt["result"].get("action")
        if "withheld" in seq:
            require(
                seq in (["view", "withheld"], ["view", "withheld", "refresh"]), "ambiguous failure"
            )
            status, action = "gap", None
        elif action and action["kind"] == "stop":
            require(seq == ["view", "decision"], "unexpected key")
            status, action = "stop", None
        else:
            require(
                seq == ["view", "decision", "select", "settled"]
                and action == selected[2]["action"]
                and selected[-1]["batch"] == selected[0]["batch"] + 1,
                "missing delivery",
            )
            status = "settled"
        yield {
            "decision": slot.step,
            "status": status,
            "input": action,
            "images": viewer.card(book.store, packet)["images"],
        }


def preliminary(book, run):
    # Preserve the original release, seal, alias and count checks. Its old reader
    # presumes contiguous action-only records without an intervening no-key frame.
    fn = life.preliminary
    reader = FunctionType(fn.__code__, dict(fn.__globals__, recording=recording))
    return reader(book, run, plan.BY_ID)


def release(book, run):
    data = preliminary(book, run)
    name = data["session"]
    path = book.store.home / "records" / (name + ".json")
    atomic(path, data)
    book.store.journal("review").write("early", session=name, seal=digest(canonical(data)))
    print("Player-visible cards sealed", name, len(data["cards"]), flush=True)
