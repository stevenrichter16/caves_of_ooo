"""Read one registered single-action life. Never open another life or an answer key for Track A."""

from itertools import groupby, zip_longest

from campaign2 import recount, viewer
from player_sim import settlement
from player_sim.controls import validate
from player_sim.storage import (
    checked_id,
    file_hash,
    read,
    require,
    rows,
    safe,
    tree_hash,
)
from sixway.experiment import log

LABEL = "Preliminary · player-visible evidence only"


def registration(st, run):
    """Only future plans which prospectively registered both tracks can release early."""
    require(safe(run).is_relative_to(st.home), "foreign life")
    records = st.journal("assignments").items
    (qualified,) = [e for e in records if e["kind"] == "qualified"]
    plan = qualified["data"].get("plan")
    require(
        plan
        and plan["study"] == st.binding["study"]
        and plan["roster"] == st.binding["slots"]
        and plan["reports"]["formal"] == "join"
        and all(e["index"] > qualified["index"] for e in records if e["kind"] == "launch")
        and run.name in plan["work"],
        "unregistered life",
    )
    (launch,) = [e for e in log(st, "launch") if e["run"] == run.name]
    return plan, launch


def recording(book, run, roster):
    """Pair original packets with settled physical deliveries. A choice alone proves nothing."""
    events = rows(run / "player/events.jsonl")
    groups = groupby(events, key=lambda e: e["slot"])
    slots = (roster[k] for k in book.attempts if viewer.job_id(roster[k]) == run.name)
    start = rows(run / "launches.jsonl")[0]
    directory = safe(run / "investigator" / checked_id(start["info"]["launch"]))
    history, after, refresh, batch = [], None, None, None
    for slot, entry in zip_longest(slots, groups):
        require(entry, "missing action journal")
        key, group = entry
        view, *tail = group
        meta = view["attention"]
        views = [meta["previous"], meta["presented"]]
        require(
            view["event"] == "view"
            and history[-8:] == view["history"]
            and (batch is None or view["batch"] == batch),
            "discontinuous journal",
        )
        if refresh is not None:
            require(views != refresh, "stale service view")
        if slot is None:
            # The controller journals the fresh observation before reserving the NEXT slot.
            require(
                refresh
                and not tail
                and book.next
                and key == book.next.id
                and viewer.job_id(book.next) == run.name,
                "ambiguous outstanding input",
            )
            yield {"status": "fresh", "input": None, "views": views}
            continue
        packet = book.attempts[key]["payload"]
        receipt = viewer.result(book, slot)
        require(
            key == slot.id == packet["inputs"]["slot"]
            and receipt
            and receipt["packet"] == packet
            and slot.block == 4,
            "unbound life decision",
        )
        inputs = packet["inputs"]
        require(
            view["history"] == inputs["history"]
            and views == [inputs["previous"], inputs["current"]]
            and (after is None or after == meta or refresh is not None),
            "discontinuous view",
        )
        refresh = None
        card = viewer.card(book.store, packet)
        data = {"decision": slot.step, "views": views, "images": card["images"], "input": None}
        result = receipt["result"]
        sequence = [e["event"] for e in tail]
        if result["fault"]:
            require(
                sequence in (["withheld"], ["withheld", "refresh"]) and "action" not in result,
                "action after failure",
            )
            if len(tail) == 2:
                n = tail[1]["batch"]
                cmd, _, _ = recount.press(directory, n)
                require(
                    key in book.interruptions
                    and n == view["batch"] + 1
                    and cmd["kind"] == "capture"
                    and not cmd["keys"],
                    "uncertain refresh",
                )
                settlement.settled(read(directory / f"done.{n}"))
                batch, refresh = n, views
            else:
                batch = -1  # a refusal without a fresh observation is terminal
            yield dict(data, status="gap")
            continue
        action = validate(result["action"])
        if action["kind"] == "stop":
            require(sequence == ["decision", "stop"], "unconfirmed stop")
            batch = -1
            yield dict(data, status="stop")
            continue
        require(sequence == ["decision", "select", "settled"], "ambiguous delivery")
        decision, choice, end = tail
        n = end["batch"]
        cmd, _, _ = recount.press(directory, n)
        settlement.settled(read(directory / f"done.{n}"))
        require(
            n == choice["batch"] == view["batch"] + 1
            and choice["before"] == meta
            and decision["commitment"] == [action]
            and choice["action"] == action
            and cmd["kind"] == action["kind"]
            and cmd["keys"] == action["keys"]
            and end["after"]["step"] == meta["step"] + 1
            and end["after"]["presented"]
            and end["after"]["previous"] == meta["presented"],
            "input or consequence mismatch",
        )
        history.append(action)
        batch, after = n, end["after"]
        source = {"batch": n, "slot": key, "receipt": book.receipts[key]["hash"]}
        yield dict(data, status="settled", input=action, after=after, source=source)


def preliminary(book, run, roster):
    """A per-run exit seal suffices. Do not wait for the whole export to close."""
    plan, launch = registration(book.store, run)
    release = plan["reports"]["early"]
    require(release == "exit", f"Embargo: {release}. Release with the sealed formal join.")
    exits = [e for e in log(book.store, "exit") if e["run"] == run.name]
    require(len(exits) == 1 and exits[0]["unit"] == launch["unit"], "life still open")
    require(
        exits[0]["seal"] == {"record": file_hash(run / "record.json"), "run": tree_hash(run)},
        "life recording changed",
    )
    played = read(run / "record.json")["played"]
    cards = []
    for row in recording(book, run, roster):
        require(row["status"] != "fresh", "life still open")
        caption = viewer.key(row["input"]) if row["input"] else row["status"]
        cards.append({"decision": row["decision"], "images": row["images"], "caption": caption})
    require(
        cards
        and len(cards) == played["attempted"]
        and sum(c["caption"] not in ("gap", "stop") for c in cards) == played["delivered"],
        "incomplete input record",
    )
    return {
        "label": LABEL,
        "session": viewer.alias(run.name),
        "cards": cards,
        "incomplete": played["end"] in ("censored", "safety-stop", "early-end")
        or any(c["caption"] == "gap" for c in cards),
    }


def compare(book, stats, publication, original, corrections):
    """Track B is downstream of the existing verified collection and three publication seals."""
    require(book.closure and not book.pending, "collection open")
    require(publication.check_pages(book, stats)[1] == len(publication.PHASES), "review locked")
    require(
        original
        and corrections
        and all(
            status in ("confirmed", "revised", "unresolved") and decisions and finding
            for status, decisions, finding in corrections
        ),
        "reference each correction",
    )
    return {
        "original": original,
        "corrections": corrections,
        "join": book.store.journal("review").head,
    }
