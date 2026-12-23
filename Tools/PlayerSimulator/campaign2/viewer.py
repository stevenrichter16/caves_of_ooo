"""Unlabelled, answer-only and joined review. Self-contained logic, local image links."""

from collections import defaultdict
from pathlib import Path

from player_sim.storage import canonical, checked_id, digest, read, require, rows, safe
from sixway import retire
from sixway.experiment import log

from . import plan, scripts

TEMPLATE = Path(__file__).with_name("viewer.html")
LABELS = ("appeared", "persisted", "other", "uncertain", "unsupported")
NAMES = (*scripts.SPECIES, "other", "abstain")
AGES = ("0", "1", "2", "other", "abstain")


def alias(name):
    return "R" + digest(canonical([plan.SEED, "unlabelled", name]))[:8].upper()


def job_id(slot):
    if slot.block == 4:
        return slot.origin
    if slot.block == 3:
        return slot.cell
    return slot.id


def frame_url(st, path):
    path = safe(path)
    rel = path.relative_to(st.home)
    require(
        path.is_file()
        and path.suffix == ".png"
        and all(checked_id(part) for part in rel.parts[:-1])
        and checked_id(path.stem.removeprefix("before.")),
        "missing image",
    )
    return "../" + rel.as_posix()


def key(action):
    return "+".join(action["keys"]) or action["kind"]


def bundle(data, heading):
    payload = (
        canonical(data)
        .decode()
        .replace("<", "\\u003c")
        .replace(">", "\\u003e")
        .replace("&", "\\u0026")
    )
    return (
        TEMPLATE.read_text()
        .replace("__HEADING__", heading)
        .replace("__RECORDS__", payload)
        .encode()
    )


def card(st, packet, *, detail=False):
    # Public packet in documented chronological order, never the investigator pre-key view.
    inputs = packet["inputs"]
    images = []
    for caption, name in (("Previous", "previous"), ("Current", "current")):
        if sha := inputs[name]:
            st.image(sha)
            images.append([caption, frame_url(st, st.home / "blobs" / (sha + ".png"))])
    require(
        [url.split("/")[-1][:-4] for _, url in images] == packet["request"]["views"], "screen order"
    )
    return dict(caption="", images=images, detail=packet if detail else None)


def launch_index(st):
    index = {}
    for unit in log(st, "closed"):
        if unit["unit"] == "isolation":
            continue
        folder, _ = retire.registered(st, unit["unit"])
        for name in unit["results"]:
            require(name not in index, "duplicate run")
            index[name] = folder / checked_id(name)
    return index


def result(book, slot):
    if slot.id not in book.receipts:
        return None
    val = read(book.store.home / "receipts" / (slot.id + ".json"))
    require(digest(canonical(val)) == book.receipts[slot.id]["hash"], "receipt bytes changed")
    return val


def actor_frames(book, joined=False):
    st = book.store
    index = launch_index(st)
    data = defaultdict(list)
    batches = {}
    for slot in plan.SLOTS:
        if slot.id not in book.attempts:
            continue
        if not joined and slot.block < 3:
            continue
        packet = book.attempts[slot.id]["payload"]
        receipt = result(book, slot)
        row = card(st, packet, detail=joined)
        if joined:
            row["detail"] = dict(receipt=receipt, packet=packet)
        name = job_id(slot)
        if slot.block < 3:
            out = receipt and receipt["result"]
            row["caption"] = str((out or {}).get("action") or "No validated response")
        elif name in index:
            run = index[name]
            if name not in batches:
                events = rows(run / "player/events.jsonl")
                directory = (
                    run
                    / "investigator"
                    / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
                )
                batches[name] = events, directory
            events, directory = batches[name]
            selected = [e for e in events if e["slot"] == slot.id]
            (view,) = [e for e in selected if e["event"] == "view"]
            delivered = [e for e in selected if e["event"] == "select"]
            outcome = [key(e["action"]) for e in delivered]
            row["caption"] = (
                " · ".join(outcome)
                if outcome
                else ("stop" if any(e["event"] == "stop" for e in selected) else "no delivery")
            )
            if joined:
                raw = view["batch"]
                row["images"].append(
                    ["Original at choice", frame_url(st, directory / f"{raw}.png")]
                )
                proof = []
                for choice in delivered:
                    n = choice["batch"]
                    event = None
                    if choice["action"]["keys"]:
                        event = read(directory / f"input.{n}")
                        row["images"].append(
                            [
                                f"Last sample before key · {n}",
                                frame_url(st, directory / f"before.{n}.png"),
                            ]
                        )
                    row["images"].append([f"Result · {n}", frame_url(st, directory / f"{n}.png")])
                    proof.append(
                        dict(
                            input=event,
                            settled=read(directory / f"done.{n}"),
                            observed=read(directory / f"evidence.{n}"),
                        )
                    )
                row["detail"].update(
                    journal=selected,
                    consequences=proof,
                    original=read(directory / f"evidence.{raw}"),
                )
        else:
            row["caption"] = "unavailable lifecycle"
        data[name if joined else alias(name)].append(row)
    if joined:
        for name, run in index.items():
            rec = read(run / "record.json")
            if rec["played"] is not None:
                continue
            directory = (
                run / "investigator" / checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
            )
            for command in rec["setup"]["controls"]:
                n = command["batch"]
                action = command["action"]
                images = []
                event = None
                if action:
                    event = read(directory / f"input.{n}")
                    images.extend(
                        [
                            ["Prior", frame_url(st, directory / f"{n - 1}.png")],
                            [
                                "Last sample before key",
                                frame_url(st, directory / f"before.{n}.png"),
                            ],
                        ]
                    )
                images.append(["Settled", frame_url(st, directory / f"{n}.png")])
                data[name].append(
                    dict(
                        caption=f"Batch {n} · " + (key(action) if action else command["operation"]),
                        images=images,
                        detail=dict(
                            registration=read(run / "registration.json"),
                            command=command,
                            input=event,
                            observed=read(directory / f"evidence.{n}"),
                            settled=read(directory / f"done.{n}"),
                        ),
                    )
                )
    return dict(data)


def answer_index(book):
    data = {}
    for slot in plan.SLOTS:
        if slot.role not in ("change", "crop") or slot.id not in book.receipts:
            continue
        item = result(book, slot)["result"]
        if item["fault"]:
            continue
        tag = alias(slot.id)
        require(tag not in data, "alias collision")
        data[tag] = item["action"]
    return dict(sorted(data.items()))


def answers(book):
    # No condition, slot, source, paired answer, expected key or species label.
    return bundle(
        {
            k: [dict(caption=canonical(v).decode(), images=[])]
            for k, v in answer_index(book).items()
        },
        "Answers · code before joining",
    )


def display(book, joined=False):
    return bundle(
        actor_frames(book, joined),
        "Investigator · complete record" if joined else "Player views · first reading",
    )


def validate_notes(book, data):
    require(
        set(data) == {"access", "answers", "observations"} and data["access"] == "informed builder",
        "reviewer disclosure",
    )
    answers = answer_index(book)
    require(set(data["answers"]) == set(answers), "incomplete answer readings")
    for name, answer in answers.items():
        val = data["answers"][name]
        if "answer" in answer:
            require(val in LABELS, "unsupported change code")
        else:
            require(
                type(val) is list and len(val) == 2 and val[0] in NAMES and val[1] in AGES,
                "unsupported plant code",
            )
    recordings = actor_frames(book)
    require(set(recordings) == set(data["observations"]), "missing visible observations")
    for tag, items in data["observations"].items():
        require(0 < len(items) <= len(recordings[tag]), "no visible reading")
        for item in items:
            require(
                set(item) == {"step", "note"}
                and type(item["step"]) is int
                and 1 <= item["step"] <= len(recordings[tag])
                and type(item["note"]) is str
                and 5 <= len(item["note"]) <= 480
                and item["note"].isprintable(),
                "invalid visible note",
            )
    return data
