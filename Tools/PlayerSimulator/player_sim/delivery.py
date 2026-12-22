"""Read the last delivery after an interruption. Never resume or publish an input."""

from .storage import checked_id, read, require, rows, safe
from . import settlement
from .transport import completion, keyboard


def inspect(run):
    launch_log = rows(run / "launches.jsonl")
    starts = [e for e in launch_log if e["event"] == "start"]
    require(len(starts) == 1 and starts[0]["run"] == run.name, "unknown launch")
    start = starts[0]
    launch = checked_id(start["info"]["launch"])
    folder = safe(run / "investigator" / launch)
    require(
        start["keys"] == str(folder)
        and read(folder / "ready") == dict(start["info"], pid=start["pid"]),
        "handshake mismatch",
    )
    return check(
        rows(run / "decisions.jsonl"),
        folder,
        launch,
        (start["info"]["width"], start["info"]["height"]),
    )


def check(events, folder, launch, viewport):
    choices = [e for e in events if e["event"] == "selected"]
    require(choices, "no selected operation")
    require(
        [e["batch"] for e in choices] == list(range(1, len(choices) + 1)), "duplicate selection"
    )
    last = choices[-1]
    n, keys = last["batch"], last["keys"]
    require(
        n == len(choices)
        and last["launch"] == launch
        and last["choice"] == f"c{n - 1}"
        and last["key_ids"] == [f"{launch}.{n}.{i}" for i in range(len(keys))],
        "invalid final operation",
    )
    summary = dict(
        launch=launch,
        batch=n,
        choice=last["choice"],
        kind=last["kind"],
        status="unknown",
        gameplay_effect="unknown",
        readiness="unknown",
        counts=settlement.counts(events),
        quarantine=[
            {k: r.get(k) for k in ("batch", "delivery", "readiness", "late")}
            for r in events
            if r["event"] == "quarantined"
        ],
        resend=False,
    )
    summary["keys"] = [
        dict(id=k, key=key, state="unknown") for k, key in zip(last["key_ids"], keys, strict=True)
    ]
    command = safe(folder / f"command.{n}")
    if not command.is_file():
        if events[-1].get("delivery") == "not_sent" and events[-1]["batch"] == n:
            summary["status"] = "not sent"
            for entry in summary["keys"]:
                entry["state"] = "not sent"
        return summary
    require(
        read(command)
        == dict(
            launch=launch,
            batch=n,
            keys=keys,
            kind=last["kind"],
            **({"diagnostic": last["diagnostic"]} if "diagnostic" in last else {}),
        ),
        "different published command",
    )
    if keys and safe(folder / f"input.{n}").is_file():
        ev = read(folder / f"input.{n}")
        require(
            ev["batch"] == n
            and ev["launch"] == launch
            and ev["keys"] == keys
            and ev["pressed"]
            and ev["released"]
            and 0 <= ev["down"] <= ev["up"],
            "ambiguous keyboard receipt",
        )
        for entry in summary["keys"]:
            entry.update(state="Unity keyboard", down=ev["down"], up=ev["up"])
        summary["status"] = "keyboard only"
    if safe(folder / f"done.{n}").is_file():
        done, _, _ = completion(folder, launch, n, keys, viewport)
        if not keys or summary["status"] == "keyboard only":
            if keys and last.get("protocol") == 2:
                keyboard(folder, launch, n, keys, viewport, 0, done["clock"])
            summary.update(
                status="driver completed", frame=done["sha256"], readiness=settlement.classify(done)
            )
    return summary
