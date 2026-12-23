"""Two local, write-once review pages. The first contains only the public play sequence."""

import sys

from player_sim.storage import canonical, checked_id, digest, read, require, rows, safe
from sixway import space
from starter_b import plan, recount, store, viewer
from subscription.stream import decode

from . import b_interruption as audit
from . import stop_pages as files

DIR = "c2-b-review"
SEALED = "a887dd25d9e829c366498939db8aaa1591ba40f77509b52d3111aae71a31f90b"


def public_card(st, packet, events):
    (view,) = [e for e in events if e["event"] == "view"]
    selected = [e for e in events if e["event"] == "select"]
    require(
        len(selected) == 1 or not selected and events[-1]["event"] == "withheld", "delivery count"
    )
    card = viewer.card(st, packet)
    for image in card["images"]:
        image[1] = "../" + checked_id(st.home.name) + "/" + image[1].removeprefix("../")
    prior = [viewer.key(entry) for entry in packet["inputs"]["history"]]
    require(packet["inputs"]["history"] == view["history"], "action history")
    caption = viewer.key(selected[0]["action"]) if selected else "No delivery"
    card["caption"] = caption + "  ·  Recent inputs  " + ("  ".join(prior) or "none")
    return card


def append_result(st, card, run, events, receipt, packet, note):
    start = rows(run / "launches.jsonl")[0]
    folder = run / "investigator" / checked_id(start["info"]["launch"])
    (view,) = [e for e in events if e["event"] == "view"]
    n = view["batch"]
    before = read(folder / f"done.{n}")
    selected = [e for e in events if e["event"] == "select"]
    label = "Sealed life" if run.name == audit.ACTORS[0] else "Interrupted life · exit unsealed"
    extra = dict(
        scope=label,
        first_reading=note,
        request=packet["request"],
        history=packet["inputs"]["history"],
        slot=view["slot"],
        camera=view["attention"],
        duration=receipt["duration"],
        tokens=(receipt["result"].get("usage") or {}).get("total_tokens"),
        fault=receipt["result"]["fault"],
    )
    card["caption"] += "  ·  " + label
    card["images"].append(["Original at decision", files.link(st, folder / f"{n}.png")])
    if selected:
        (event,) = selected
        k = event["batch"]
        require(k == n + 1, "unrecorded action")
        cmd, timing, dialogue = recount.press(folder, k)
        after = read(folder / f"done.{k}")
        if cmd["kind"] == "tap":
            card["images"].append(
                ["Last sample before key", files.link(st, folder / f"before.{k}.png")]
            )
            key = read(folder / f"input.{k}")
            timing.update(audit.stop_audit.partition(key, before["visual"]["at"]))
        card["images"].append(["Settled result", files.link(st, folder / f"{k}.png")])
        extra.update(
            batch=k,
            action=event["action"],
            timing=timing,
            dialogue=dialogue,
            changes={
                name: [before[name], after[name]]
                for name in ("ui", "tick", "x", "y", "hp", "drams")
                if name in before and name in after
            },
            inventory_changed=before["inventory"] != after["inventory"],
        )
    card["detail"] = extra


def cards(book, actors, observations=None):
    joined = observations is not None
    result = {}
    for name, run in actors.items():
        alias = viewer.alias(name)
        records = result[name if joined else alias] = []
        notes = (
            {v["step"]: v["note"] for v in observations["observations"][alias]} if joined else {}
        )
        events = rows(run / "player/events.jsonl")
        for s in plan.SLOTS:
            if s.origin != name or s.id not in book.attempts:
                continue
            selected = [e for e in events if e["slot"] == s.id]
            packet = book.attempts[s.id]["payload"]
            row = public_card(book.store, packet, selected)
            if joined:
                append_result(
                    book.store,
                    row,
                    run,
                    selected,
                    viewer.result(book, s),
                    packet,
                    notes.get(s.step),
                )
            records.append(row)
    require(sorted(map(len, result.values())) == [70, 100], "missing public frame")
    return dict(sorted(result.items()))


def run(book, actors, cmd, guard, proof):
    st = book.store
    root = st.home.with_name(DIR)
    index = cards(book, actors)
    first = viewer.bundle(index, "Player views · first reading")
    expected = {files.VISIBLE: first}
    if cmd in ("first", "join"):
        sizes, available = store.Capacity(st).sample()
        space.admit(available, sum(sizes.values()), 2 * files.LIMIT)
    if cmd == "first":
        require(
            not safe(root).exists() and len(first) < files.LIMIT,
            "existing review or oversized page",
        )
        guard.mkdir = root
        try:
            root.mkdir(mode=0o700)
        finally:
            guard.mkdir = None
        files.ensure(root, {})
        files.save(root, expected, guard)
    else:
        if cmd == "join":
            files.ensure(root, expected)
            raw = sys.stdin.buffer.read(65537)
            require(0 < len(raw) <= 65536, "reading size")
            review = files.reading(decode(raw), index)
            files.save(root, {files.NOTES: canonical(review)}, guard)
        else:
            require(
                cmd == "pages" and safe(root / files.NOTES).stat().st_size <= 65536, "invalid input"
            )
            review = files.reading(read(root / files.NOTES), index)
        expected[files.NOTES] = canonical(review)
        if cmd == "join":
            files.ensure(root, expected)
        expected[files.JOINED] = viewer.bundle(
            cards(book, actors, review), "Interrupted Starter B · exploratory only"
        )
        expected[files.SEAL] = canonical(
            dict(heads=audit.HEADS, report=proof, files={k: digest(v) for k, v in expected.items()})
        )
        require(digest(expected[files.SEAL]) == SEALED, "different informed review")
        require(sum(map(len, expected.values())) <= files.LIMIT, "review cap")
        if cmd == "join":
            files.save(root, {k: expected[k] for k in (files.JOINED, files.SEAL)}, guard)
    files.ensure(root, expected)
    return dict(
        scope="exploratory",
        aliases={k: len(v) for k, v in index.items()},
        bytes=sum(map(len, expected.values())),
        files={k: digest(v) for k, v in expected.items()},
    )
