"""Separate no-key service refreshes and the reconstruction from player behavior."""

from collections import defaultdict

from player_sim.storage import checked_id, read, require, rows, safe

from .inherit import reviewed

_core = reviewed("recount")
press, spread, host = _core.press, _core.spread, _core.host
calls, accounting = _core.calls, _core.accounting


def __getattr__(name):
    return getattr(_core, name)


def native_run(run, results):
    """Count from original commands, separate the public prefix from controlled setup."""
    start, end = rows(run / "launches.jsonl")
    require(end["code"] == 0 and start["pid"] == end["pid"], "unclean launch")
    directory = safe(run / "investigator" / checked_id(start["info"]["launch"]))
    n = len(list(directory.glob("command.*")))
    delivered, planned, dialogs = [], [], []
    scripted = 0
    handoff = None
    refreshes = []
    for i in range(2, n):
        cmd, timing, d = press(directory, i)
        path = directory / f"setup.{i}"
        if path.exists():
            require(not handoff, "scripting after exposure")
            if read(path)["kind"] == "start":
                handoff = i
            scripted += int(cmd["kind"] == "tap")
        elif cmd["kind"] == "capture":
            require(handoff and not cmd["keys"], "invalid service frame")
            refreshes.append(i)
        else:
            require(handoff and cmd["kind"] in ("pause", "tap"), "unassigned dispatch")
            delivered.append(dict(batch=i, kind=cmd["kind"], keys=cmd["keys"], intervals=timing))
        if d:
            dialogs.append(dict(batch=i, scripted=not handoff or i <= handoff, **d))
    if not handoff:
        return dict(scripted=scripted, dialogue=dialogs, delivered=0, physical=0, pauses=0, stops=0)
    decisions = rows(run / "player/events.jsonl")
    require(
        refreshes == [e["batch"] for e in decisions if e["event"] == "refresh"],
        "unassigned service frame",
    )
    intervals = defaultdict(list)
    calls = []
    control = []
    stops = 0
    interruptions = 0
    position = 0
    for event in decisions:
        name = event["event"]
        if name == "view":
            slot = event["slot"]
            require(
                slot in results
                and results[slot]["packet"]["inputs"]["history"] == event["history"],
                "missing call association",
            )
            calls.append(slot)
            begin = event
            intervals["inference"].append(results[slot]["duration"])
        elif name == "decision":
            answer = results[event["slot"]]["result"]["action"]
            selected = [dict(kind=answer["kind"], keys=answer["keys"]), *answer.get("then", [])]
            require(
                event["commitment"] == selected and answer.get("intention") == event["intention"],
                "commitment changed",
            )
            planned.extend(selected)
            control = selected.copy()
            intervals["total_decision"].append(host(begin, event))
        elif name == "select":
            require(control.pop(0) == event["action"], "unexpected selection")
            actual = delivered[position]
            position += 1
            require(
                actual["batch"] == event["batch"]
                and actual["keys"] == event["action"]["keys"]
                and actual["kind"] == event["action"]["kind"],
                "dispatch and selected key differ",
            )
            actual["matched"] = True
            for k, v in actual["intervals"].items():
                intervals[k].append(v)
        elif name == "stop":
            require(control == [dict(kind="stop", keys=[])], "unrecorded stop")
            stops += 1
        elif name == "interrupt":
            require(control == event["discarded"], "discarded tail")
            interruptions += 1
            control = []
    require(all(x.get("matched") for x in delivered), "extra key")
    values = [(results[s]["result"].get("usage") or {}).get("total_tokens") for s in calls]
    return dict(
        scripted=scripted,
        dialogue=dialogs,
        attempts=len(calls),
        service_frames=refreshes,
        calls=calls,
        delivered=len(delivered),
        physical=sum(x["kind"] == "tap" for x in delivered),
        pauses=sum(x["kind"] == "pause" for x in delivered),
        stops=stops,
        elapsed_seconds=host(start, end),
        selected=len(planned),
        interruptions=interruptions,
        usage_known=sum(v for v in values if v is not None),
        unknown=sum(v is None for v in values),
        intervals={k: spread(v) for k, v in intervals.items()},
    )


_core.native_run = native_run
