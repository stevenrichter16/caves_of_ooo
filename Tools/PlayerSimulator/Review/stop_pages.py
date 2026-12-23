"""Small, immutable local indices for an interrupted study. Never copy images.

Visible cards show the script key and before/after views. A user inspecting file
paths may infer the source. This is a first reading aid, not an anonymity claim.
"""

import os
import sys

from campaign2 import plan, viewer
from player_sim.storage import canonical, checked_id, digest, read, require, rows, safe
from sixway import space
from subscription.stream import decode

from . import stop_audit

DIRNAME = "c2-a-review"
LIMIT = space.MIB
VISIBLE = "visible.html"
NOTES = "reading.json"
JOINED = "joined.html"
SEAL = "seal.json"
FILES = (VISIBLE, NOTES, JOINED, SEAL)


def link(st, p):
    ref = viewer.frame_url(st, p)
    return "../" + checked_id(st.home.name) + "/" + ref.removeprefix("../")


def steps(st, name, run, joined=False):
    """There are no actors in these scripts. Show passive changes as their own steps."""
    data = rows(run / "decisions.jsonl")
    frames = {r["batch"]: r for r in data if r["event"] == "driver_completed"}
    commands = [r for r in data if r["event"] == "selected"]
    start = rows(run / "launches.jsonl")[0]
    d = run / "investigator" / start["info"]["launch"]
    result = []
    for action in commands[1:-1]:
        n = action["batch"]
        require(n == len(result) + 2, "discontinuous review")
        key = "+".join(action["keys"]) or "No key"
        images = [["Before", link(st, run / "views" / (frames[n - 1]["view"] + ".png"))]]
        row = dict(caption=key, images=images)
        if joined:
            raw = link(st, d / f"{n - 1}.png")
            images.append(["Raw before", raw])
            setup = d / f"setup.{n}"
            command = read(setup)["kind"] if setup.exists() else "isolation"
            first = read(d / f"done.{n - 1}")
            last = read(d / f"done.{n}")
            detail = dict(
                batch=n,
                script_operation=command,
                keys=action["keys"],
                ui=[first["ui"], last["ui"]],
                turn=[first["tick"], last["tick"]],
            )
            if action["keys"]:
                images.append(["Last pre-key sample", link(st, d / f"before.{n}.png")])
                event = read(d / f"input.{n}")
                detail.update(
                    unity=stop_audit.partition(event, first["visual"]["at"]),
                    pre_key_ui=event["before"]["ui"],
                    pressed=event["pressed"],
                    released=event["released"],
                )
            detail["evidence"] = "Unsealed assignment" if name == "test-b-w2" else "Script record"
            row["detail"] = detail
            row["caption"] = (
                f"{key} · {command} · {first['ui']} → {last['ui']} · {detail['evidence']}"
            )
        images.append(["After", link(st, run / "views" / (frames[n]["view"] + ".png"))])
        if joined:
            images.append(["Raw after", link(st, d / f"{n}.png")])
        result.append(row)
    require(result, "empty script")
    return result


def cards(st, roster, joined=False):
    result = {}
    for name, (_, path) in roster.items():
        label = name if joined else viewer.alias(name)
        require(label not in result, "alias collision")
        result[label] = steps(st, name, path, joined)
    if joined:
        receipt = read(st.home / "receipts" / (plan.SLOTS[0].id + ".json"))
        packet = receipt["packet"]
        images = [
            [caption, link(st, st.home / "blobs" / (sha + ".png"))]
            for caption, sha in zip(
                ("Previous", "Current"), packet["request"]["views"], strict=True
            )
        ]
        result["pilot"] = [
            dict(
                caption="Synthetic pilot · "
                + viewer.key(receipt["result"]["action"])
                + " · no delivery",
                images=images,
                detail=dict(input=packet["request"], result=receipt["result"]),
            )
        ]
    return dict(sorted(result.items()))


def reading(data, visible):
    require(
        set(data) == {"observations", "access"}
        and data["access"] == "informed builder"
        and set(data["observations"]) == set(visible),
        "missing reading or disclosure",
    )
    for alias, obs in data["observations"].items():
        require(type(obs) is list and 1 <= len(obs) <= len(visible[alias]), "observation count")
        previous = 0
        for note in obs:
            require(
                set(note) == {"step", "note"}
                and type(note["step"]) is int
                and previous < note["step"] <= len(visible[alias])
                and type(note["note"]) is str
                and 5 <= len(note["note"]) <= 480
                and note["note"].isprintable(),
                "invalid reading",
            )
            previous = note["step"]
    return data


def contents(st, roster, visible, observations):
    joined = cards(st, roster, True)
    for name in roster:
        for item in observations["observations"][viewer.alias(name)]:
            joined[name][item["step"] - 1]["detail"]["informed_first_reading"] = item["note"]
    page = viewer.bundle(joined, "Scripted controls and synthetic pilot · study stopped")
    seal = canonical(
        dict(
            scope="interrupted",
            heads=stop_audit.HEADS,
            files={
                VISIBLE: digest(visible),
                NOTES: digest(canonical(observations)),
                JOINED: digest(page),
            },
        )
    )
    return {JOINED: page, SEAL: seal}


def ensure(root, expected):
    require(
        safe(root).is_dir()
        and root.stat().st_uid == os.getuid()
        and not root.stat().st_mode & 0o077
        and {p.name for p in root.iterdir()} == set(expected),
        "incorrect companion directory",
    )
    for name, content in expected.items():
        p = safe(root / name)
        require(
            p.is_file()
            and p.stat().st_uid == os.getuid()
            and not p.stat().st_mode & 0o077
            and p.stat().st_size == len(content)
            and p.read_bytes() == content,
            "altered companion",
        )


def save(root, items, guard):
    """Only new, named private files. No temp file, replacement, link or deletion."""
    size = sum(len(b) for b in items.values())
    require(0 < size <= LIMIT, "index budget")
    for name, content in items.items():
        require(name in FILES and not safe(root / name).exists(), "existing index")
        path = root / name
        guard.target = path
        try:
            fd = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW, 0o600)
        finally:
            guard.target = None
        try:
            require(os.write(fd, content) == len(content), "short index write")
            os.fsync(fd)
        finally:
            os.close(fd)
    fd = os.open(root, os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW)
    try:
        os.fsync(fd)
    finally:
        os.close(fd)


def run(st, roster, cmd, guard):
    root = st.home.with_name(DIRNAME)
    index = cards(st, roster)
    first = viewer.bundle(index, "First reading · scripted controls only")
    files = {VISIBLE: first}
    if cmd in ("first", "join"):
        # Required evidence indices only. Refuse growth past the emergency cap.
        # Preserve the over-target finding and avoid generating any derivatives.
        categories, available = stop_audit.store.Capacity(st).sample()
        space.admit(available, sum(categories.values()), 2 * LIMIT)
    if cmd == "first":
        require(not safe(root).exists(), "private review already exists")
        guard.mkdir = root
        try:
            root.mkdir(mode=0o700)
        finally:
            guard.mkdir = None
        ensure(root, {})
        save(root, files, guard)
    else:
        if cmd == "join":
            ensure(root, files)
            notes = sys.stdin.buffer.read(65537)
            require(0 < len(notes) <= 65536, "reading size")
            observed = reading(decode(notes), index)
            save(root, {NOTES: canonical(observed)}, guard)
        else:
            require(cmd == "pages" and safe(root / NOTES).stat().st_size <= 65536, "unknown review")
            observed = reading(read(root / NOTES), index)
        files[NOTES] = canonical(observed)
        if cmd == "join":
            ensure(root, files)
        more = contents(st, roster, first, observed)
        require(sum(map(len, [*files.values(), *more.values()])) <= LIMIT, "index cap")
        if cmd == "join":
            save(root, more, guard)
        files.update(more)
    ensure(root, files)
    return dict(
        scripts=len(index),
        steps=sum(map(len, index.values())),
        bytes=sum(map(len, files.values())),
        files={k: digest(v) for k, v in files.items()},
    )
