"""Read-only review of the archived isolation trials. No launch or live saves."""

from pathlib import Path

from . import investigator, mac
from .checkpoints import identity
from .controls import normalize
from .replay import image
from .storage import checked_id, read, require, rows, tree_hash


def review(cfg):
    proof = mac.require_isolated(cfg)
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
        for f in frames:
            require(
                normalize(image(run, f["frame"], "frames"), (info["width"], info["height"]))
                == image(run, f["view"]),
                "isolation view mismatch",
            )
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
