"""Six consecutive alternating starts using the five-start bridge proof and one more cold return."""

import time

from player_sim import investigator, replay, settlement
from player_sim.checkpoints import checkpoint, identity, verify_resume
from player_sim.controls import tap
from player_sim.storage import (
    append,
    atomic,
    checked_id,
    file_hash,
    git,
    read,
    require,
    rows,
    tree_hash,
)

from . import engine, operations
from .runtime import launcher


def keys(n, label):
    if n > 2:
        return ["C"]
    return (["DownArrow"] if label == "B" else []) + ["Enter", "Period", "F5"]


def execute(st, space, folder, apps):
    cfg = launcher.CFG
    ledger = folder / "results.jsonl"
    continuation = folder / "returns.jsonl"
    atomic(
        folder / "assignment.json",
        dict(
            game=cfg["game"],
            mode="scripted",
            simulator=git("rev-parse", "HEAD"),
            sequence="ABABA",
            id=folder.name,
        ),
    )
    atomic(folder / "cycles.json", dict(mode="scripted", sequence=operations.ALTERNATE[:6]))
    saved = {}
    until = time.monotonic() + 750
    for n, label in enumerate(operations.ALTERNATE[:6], 1):
        app = apps[label == "B"]
        other = apps[label == "A"]
        root, prefs = engine.build.domain_paths(app["bundle"])
        sibling = engine.build.domain_paths(other["bundle"])
        before = launcher.sibling_state(*sibling)
        require(bool(before[0]) == bool(before[1]) == (n > 1), "unexpected sibling state")
        run = engine.mac.new_run(folder, f"{n}-{label}")
        with launcher.game(space, app, run, saved.get(label), until=until) as (bridge, _):
            for k in keys(n, label):
                bridge.send(tap(k))
            bridge.send()
        receipt_file = run / "investigator/receipts.jsonl"
        events = [e["receipt"] for e in rows(receipt_file)]
        for r in events:
            settlement.settled(r)
        last = events[-2]
        require(
            identity(last) == identity(events[-1]) == identity(events[-3])
            and last["inventory"]
            and last["character"]
            and last["discovered"] == last["lastGame"] == last["game"],
            "invalid shutdown state",
        )
        engine.mac.verify_preference(prefs, last["game"])
        if n > 2:
            require(identity(last) == saved[label]["state"], "cold resume changed")
            verify_resume(root, saved[label])
        else:
            require(events[-4]["tick"] > events[-5]["tick"], "failed scripted input")
            saved[label] = checkpoint(root, last, run / "snapshot")
        after = launcher.sibling_state(*sibling)
        require(before == after, "sibling bytes changed")
        append(
            ledger if n <= 5 else continuation,
            label=label,
            run=run.name,
            state=identity(last),
            save_path=str(root),
            prefs=str(prefs),
            sibling=before,
            sibling_after=after,
            digest=saved[label]["sha256"],
            capture=last["sha256"],
            receipts_sha256=file_hash(receipt_file),
            launch=last["launch"],
            cold=n > 2,
        )
        if n == 5:
            require(
                all(
                    saved["A"]["state"][k] != saved["B"]["state"][k]
                    for k in ("game", "seed", "build", "character")
                ),
                "shared identity",
            )
            proof = dict(
                pass_check=True,
                ledger=str(ledger),
                sha256=file_hash(ledger),
                sequence="ABABA",
                worlds=[saved[x]["state"]["seed"] for x in "AB"],
                launcher=launcher.fingerprint(cfg),
            )
            proof["pass"] = proof.pop("pass_check")
            atomic(engine.mac.isolation_key(cfg), proof)
            require(launcher.audit_isolation()[1] == proof, "failed initial cycle")
    return dict(
        first=proof,
        additional=file_hash(continuation),
        cycle=file_hash(folder / "cycles.json"),
        runs={name: tree_hash(folder / name) for name in operations.revised("cycles")},
    )


def inspect(st, folder, apps, results):
    launches, proof = launcher.audit_isolation()
    ledger = folder / "results.jsonl"
    extra = folder / "returns.jsonl"
    require(
        results
        == dict(
            first=proof,
            additional=file_hash(extra),
            cycle=file_hash(folder / "cycles.json"),
            runs={name: tree_hash(folder / name) for name in operations.revised("cycles")},
        )
        and proof["ledger"] == str(ledger)
        and read(folder / "cycles.json") == dict(mode="scripted", sequence="AB" * 3),
        "changed validation series",
    )
    records = rows(ledger) + rows(extra)
    require(
        len(records) == 6
        and "".join(r["label"] for r in records) == "AB" * 3
        and [r["run"] for r in records] == operations.revised("cycles"),
        "not three consecutive cycles",
    )
    saved = {}
    starts = []
    total = 0
    for n, r in enumerate(records, 1):
        label = r["label"]
        app = apps[label == "B"]
        run = folder / checked_id(r["run"])
        root, prefs = engine.build.domain_paths(app["bundle"])
        data = investigator.sources(run)
        start = rows(run / "launches.jsonl")[0]
        total += len(data)
        last = data[len(data) - 1]
        require(
            start["build"] == app
            and start["info"]["launch"] == r["launch"]
            and start["resume"] == saved.get(label)
            and start["info"]["muted"]
            and not start["info"]["batch"]
            and (start["info"]["width"], start["info"]["height"]) == launcher.VIEW
            and start["info"]["root"] == r["save_path"] == str(root)
            and r["prefs"] == str(prefs)
            and last["discovered"] == last["game"] == last["lastGame"]
            and r["capture"] == last["sha256"]
            and r["cold"] == (n > 2)
            and file_hash(run / "investigator/receipts.jsonl") == r["receipts_sha256"]
            and [k for f in data.values() for k in f["keys"]] == keys(n, label)
            and r["sibling"] == r["sibling_after"]
            and all(
                identity(data[x]) == r["state"] and not data[x]["pending"]
                for x in range(len(data) - 2, len(data) + 1)
            ),
            "invalid cycle proof",
        )
        frames = [e for e in rows(run / "decisions.jsonl") if e["event"] == "driver_completed"]
        require(len(frames) == len(data) == 3 + len(keys(n, label)), "missing input or extra look")
        for f in frames:
            settlement.settled(data[f["batch"]])
            replay.verified_view(run, f, launcher.VIEW)
        if n <= 2:
            snapshot = run / "snapshot"
            require(
                tree_hash(snapshot) == r["digest"] and not data[1]["discovered"], "initial save"
            )
            saved[label] = dict(path=str(snapshot), sha256=r["digest"], state=r["state"])
        else:
            require(
                saved[label]["sha256"] == r["digest"]
                and saved[label]["state"] == r["state"]
                and last["game"] == data[1]["discovered"] == data[1]["lastGame"],
                "cold resume not identical",
            )
        starts.append(start)
    require(total == 29 and starts[:5] == launches, "missing or changed launch")
    return starts
