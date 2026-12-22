"""Read-only review of the archived isolation trials. No launch or live saves."""

from pathlib import Path

from . import investigator, mac, settlement
from .checkpoints import identity
from .replay import verified_view
from .storage import checked_id, file_hash, read, require, rows, safe, tree_hash


def reference(cfg, campaign=None):
    """Read the isolation evidence pinned to a roster, even after a new live preflight."""
    if campaign is None:
        return mac.require_isolated(cfg)
    parent = safe(mac.ROOT / checked_id(campaign))
    roster = rows(parent / "roster.jsonl")
    require(
        roster and len({entry["isolation"] for entry in roster}) == 1,
        "missing or mixed campaign isolation references",
    )
    expected = roster[0]["isolation"]
    for entry in roster:
        manifest = read(parent / checked_id(entry["run"]) / "manifest.json")
        require(
            manifest["run"] == entry["run"]
            and manifest["game"] == entry["game"] == cfg["game"]
            and manifest["isolation"] == expected,
            "manifest and campaign isolation differ",
        )
    matches = []
    for folder in mac.ROOT.glob("iso-*"):
        ledger = safe(folder / "results.jsonl")
        if ledger.is_file() and file_hash(ledger) == expected:
            matches.append(ledger)
    require(len(matches) == 1, "missing or ambiguous archived isolation ledger")
    ledger = matches[0]
    records = rows(ledger)
    require(
        [r["label"] for r in records] == list("ABABA")
        and len({r["launch"] for r in records}) == 5
        and len({r["save_path"] for r in records}) == 2
        and len({r["prefs"] for r in records}) == 2,
        "invalid archived isolation sequence",
    )
    for index, record in enumerate(records):
        original = records[index % 2]
        require(
            record["cold"] == (index >= 2)
            and all(record[k] == original[k] for k in ("state", "digest", "save_path", "prefs"))
            and file_hash(
                ledger.parent
                / checked_id(record["run"])
                / "frames"
                / (checked_id(record["capture"]) + ".png")
            )
            == record["capture"],
            "inconsistent archived checkpoint",
        )
    # This read-only reference can never substitute for the live launcher's pass record.
    return dict(
        ledger=str(ledger),
        sha256=expected,
        launcher=mac.build.fingerprint(cfg),
        worlds=[r["state"]["seed"] for r in records[:2]],
    )


def review(cfg, campaign=None):
    proof = reference(cfg, campaign)
    ledger = Path(proof["ledger"])
    assignment = read(ledger.parent / "assignment.json")
    require(
        assignment["game"] == cfg["game"] and assignment["mode"] == "scripted", "wrong assignment"
    )
    starts = {}
    result = []
    for r in rows(ledger):
        run = ledger.parent / checked_id(r["run"])
        require((run / "launches.jsonl").is_file(), "missing launch journal")
        require(
            file_hash(run / "investigator/receipts.jsonl") == r["receipts_sha256"],
            "changed isolation receipts",
        )
        data = investigator.sources(run)
        launch = rows(run / "launches.jsonl")[0]
        info, build = launch["info"], launch["build"]
        require(
            info["launch"] == r["launch"]
            and info["root"] == r["save_path"]
            and Path(r["prefs"]).name == info["bundle"] + ".plist"
            and info["bundle"] == build["bundle"] == Path(info["root"]).name
            and info["muted"]
            and not info["batch"]
            and build["launcher"] == proof["launcher"]
            and build["game"] == cfg["game"],
            "launch does not match isolation record",
        )
        frames = [e for e in rows(run / "decisions.jsonl") if e["event"] == "driver_completed"]
        require(len(data) == len(frames), "missing isolation receipt")
        for receipt in data.values():
            settlement.settled(receipt)
        for f in frames:
            verified_view(run, f, (info["width"], info["height"]))
        last = data[len(data) - 1]
        require(
            last["sha256"] == r["capture"]
            and last["discovered"] == last["game"] == last["lastGame"]
            and all(
                identity(data[n]) == r["state"] and not data[n]["pending"]
                for n in range(len(data) - 2, len(data) + 1)
            ),
            "unstable checkpoint",
        )
        keys = [key for n in range(1, len(data) + 1) for key in data[n]["keys"]]
        if r["cold"]:
            require(
                keys == ["C"]
                and launch["resume"] == starts[r["label"]]
                and data[1]["discovered"] == data[1]["lastGame"] == last["game"],
                "different cold checkpoint",
            )
        else:
            snapshot = run / "snapshot"
            require(
                launch["resume"] is None
                and not data[1]["discovered"]
                and keys == (["DownArrow"] if r["label"] == "B" else []) + ["Enter", "Period", "F5"]
                and data[len(data) - 3]["tick"] > data[len(data) - 4]["tick"]
                and tree_hash(snapshot) == r["digest"],
                "invalid initial save",
            )
            starts[r["label"]] = dict(sha256=r["digest"], path=str(snapshot), state=r["state"])
        result.append(
            dict(
                run=r["run"],
                bundle=info["bundle"],
                character=last["build"],
                seed=last["seed"],
                tick=last["tick"],
                batches=len(data),
                readiness=settlement.counts(rows(run / "decisions.jsonl")),
                capture=str(run / "frames" / (r["capture"] + ".png")),
            )
        )
    require(
        [s["state"]["seed"] for s in starts.values()] == proof["worlds"]
        and all(
            starts["A"]["state"][k] != starts["B"]["state"][k]
            for k in ("game", "character", "build", "seed")
        ),
        "shared identities",
    )
    return dict(
        ledger=str(ledger),
        sha256=proof["sha256"],
        launches=result,
        batches=sum(r["batches"] for r in result),
    )
