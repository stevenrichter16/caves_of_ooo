"""Pure playback. No Unity, live inference or retries. Fail at the first missing link."""

from dataclasses import dataclass
from datetime import datetime
from itertools import groupby
from math import isfinite

from . import pixels, player, settlement
from .controls import validate
from .local import CONTEXT, MODEL, VERSION, rejected, settings
from .player import LAYOUTS, Recorded, Request, present
from .session import packet_digest, state
from .storage import BASE, ROOT, Refused, canonical, checked_id, digest, read, require, rows, safe

FIXTURES = BASE / "fixtures/fixture-demo"


def resolve(run_id, campaign):
    checked_id(run_id)
    if run_id == "r07":
        return FIXTURES / run_id
    return safe(ROOT / checked_id(campaign) / run_id)


@dataclass(frozen=True)
class Visible:
    step: int
    action: dict
    before: str
    after: str
    batch: int


def _stored(run, key, folder):
    require(len(checked_id(key)) == 64, "invalid digest")
    with safe(run / folder / (key + ".png")).open("rb") as f:
        png = f.read(pixels.MAX_BYTES + 1)
    require(len(png) <= pixels.MAX_BYTES, "oversize " + folder)
    require(digest(png) == key, "altered " + folder)
    return png


def image(run, key, folder="views"):
    png = _stored(run, key, folder)
    pixels.decode(png, delivered=folder == "views")
    return png


def verified_view(run, record, viewport):
    try:
        raw = _stored(run, record["frame"], "frames")
        view = _stored(run, record["view"], "views")
        pixels.verify(raw, view, viewport, version=record.get("transform", pixels.VERSION))
        return view
    except Refused as e:
        raise Refused(f"{run.name} batch {record['batch']} / {record['choice']}: {e}") from e


def batches(run, viewport):
    events = rows(run / "decisions.jsonl")
    stamps = [datetime.fromisoformat(e["utc"]) for e in events]
    require(all(t.tzinfo for t in stamps) and stamps == sorted(stamps), "journal clock divergence")
    # A choice with no delivery precedes the runner's own four-event shutdown batch.
    stops = [i for i, r in enumerate(events) if r["event"] in ("stop", "withheld")]
    terminal = None
    if stops:
        require(
            stops == [len(events) - 5] and events[-4].get("kind") == "quit",
            "stop outside final decision boundary",
        )
        terminal = events.pop(stops[0])
        require(terminal["step"] == events[-4]["batch"] - 1, "wrong final step")
    result = []
    for n, (_, group) in enumerate(groupby(events, lambda r: r["batch"]), 1):
        items = list(group)
        first, last = items[0], items[-1]
        keys = first["keys"]
        kind = first["kind"]
        names = (
            ["selected", "queued", "dispatched"]
            + (["consumed"] if keys else [])
            + ["driver_completed"]
        )
        require([item["event"] for item in items] == names, f"incomplete batch {n}")
        launch = first["launch"]
        require(not result or launch == result[0][0]["launch"], "mixed launch")
        require(
            all(
                r["schema"] == 1
                and r["batch"] == n
                and r["choice"] == f"c{n - 1}"
                and r["launch"] == launch
                and r["key_ids"] == [f"{launch}.{n}.{i}" for i in range(len(keys))]
                for r in items
            ),
            f"journal mismatch {n}",
        )
        require(last["effect"] == "unknown", "bridge cannot attest a gameplay effect")
        if "protocol" in first or "readiness" in last or "gate" in last:
            require(
                first.get("protocol") == 2
                and last.get("transform") == pixels.VERSION
                and last.get("late") is False
                and last.get("readiness") == "settled"
                and settlement.classify(last.get("gate", {})) == "settled",
                f"{run.name} unsettled or incomplete evidence at batch {n}",
            )
        if keys:
            receipt = items[-2]
            require(
                receipt["level"] == "Unity keyboard only"
                and 0 <= receipt["down"] <= receipt["up"]
                and isfinite(receipt["up"]),
                f"invalid key observation at batch {n}",
            )
        require(
            (n == 1 and kind == "capture" and not keys)
            or (n > 1 and kind in ("tap", "pause"))
            or (kind == "quit" and not keys and last == events[-1]),
            "invalid event order",
        )
        view = verified_view(run, last, viewport)
        result.append((first, last, view))
    require(len(result) >= 2 and result[-1][0]["kind"] == "quit", "unclosed trace")
    return result, terminal


def verify_decision(row, frozen, req, step, history, interest, before, selected, policy=None):
    require(
        row["schema"] == 1
        and row["step"] == step
        and frozen.get("context") == row.get("context") == policy
        and set(frozen) - ({"context"} if policy is not None else set())
        == {
            "step",
            "request",
            "digest",
            "wire",
            "options",
            "before",
            "presented",
            "memories",
            "role",
            "purpose",
        }
        and all(row[k] == v for k, v in frozen.items())
        and row["role"] == "player"
        and row["purpose"] == "silent input"
        and not row["memories"]
        and row["modeled_delay"] == 0
        and datetime.fromisoformat(before["utc"])
        <= datetime.fromisoformat(row["presented"])
        <= datetime.fromisoformat(row["utc"])
        <= datetime.fromisoformat(selected["utc"])
        and isfinite(row["latency"])
        and row["latency"] >= 0
        and row["before"] == state(history, interest, policy)
        and row["wire"] == packet_digest(req, row["options"]),
        f"divergence before step {step}",
    )


def playback(run):
    manifest = read(run / "manifest.json")
    require(
        manifest["schema"] == 1
        and manifest["run"] == run.name
        and manifest["exit"]
        in (
            "decision_limit",
            "voluntary_stop",
            "operator_stop",
            "disk_limit",
            "time_limit",
            "inference_limit",
        ),
        "incomplete or quarantined run",
    )
    stream, terminal = batches(run, manifest["viewport"])
    stopped = terminal is not None and terminal["event"] == "stop"
    withheld = terminal if terminal and not stopped else None
    require(withheld == manifest.get("withheld"), "withheld choice mismatch")
    if withheld:
        require(
            withheld["reason"] == manifest["exit"] in ("disk_limit", "time_limit")
            and withheld["view"] == stream[-2][1]["view"]
            and validate(withheld["action"])["kind"] != "stop",
            "invalid withheld choice",
        )
    decisions = len(stream) - 2 + int(terminal is not None)
    guided = manifest["mode"] == "guided"
    layout = manifest.get("layout", "combined")
    policy = manifest.get("context")
    ctx = player.checked_context(policy) if policy is not None else player.context(layout)
    require(ctx["layout"] == layout, "inconsistent layout")
    require(layout in LAYOUTS and (not guided or layout == "combined"), "invalid request layout")
    require(manifest["mode"] in ("guided", "silent"), "unknown run mode")
    if "study" in manifest:
        study = manifest["study"]
        require(
            guided
            and digest(canonical(study["plan"])) == study["sha256"]
            and manifest["max_decisions"] <= study["plan"]["budget"]["decisions"],
            "inconsistent guided comparison",
        )
    calls = rows(run / "calls.jsonl")
    expected = 0 if guided else decisions
    require(len(calls) == expected, "missing or extra recordings")
    require(stopped == (manifest["exit"] in ("voluntary_stop", "operator_stop")), "stop mismatch")
    if "config_digest" in manifest:
        require(
            manifest["config_digest"] == digest(canonical(manifest["config"]))
            and manifest["evidence"] == ("guided" if guided else "live model")
            and (
                not stopped or manifest["exit"] == ("operator_stop" if guided else "voluntary_stop")
            )
            and manifest["resources"]["calls"] == len(calls)
            and decisions <= manifest["max_decisions"]
            and (guided or manifest["model_version"] == VERSION),
            "manifest mismatch",
        )
        if manifest["exit"] == "decision_limit":
            require(len(stream) - 2 == manifest["max_decisions"], "early cutoff")
    provider = Recorded(calls)
    interest = manifest["config"]["profiles"][manifest["profile"]]
    history = []
    visible = []
    for i in range(decisions):
        step = i + manifest.get("first_step", 1)
        _, before, view = stream[i]
        selected, after, _ = stream[i + 1]
        delivered = selected["kind"] != "quit"
        if delivered:
            action = validate(dict(kind=selected["kind"], keys=selected["keys"]))
        else:
            action = withheld["action"] if withheld else {"kind": "stop", "keys": []}
        if not guided:
            req = present(
                view, history, interest, layout, limit=ctx["history"], previous=ctx["previous"]
            )
            row = calls[i]
            frozen = read(run / "player" / f"{step}.json")
            verify_decision(
                row,
                frozen,
                req,
                step,
                history,
                interest,
                before,
                selected if delivered else terminal,
                policy,
            )
            if "sampling" in manifest:
                usage = row["usage"]
                require(
                    row["options"] == settings(manifest["sampling"] + step)
                    and row["model"] == manifest["config"]["model"] == MODEL
                    and usage["usd"] == 0
                    and all(type(usage[k]) is int and usage[k] > 0 for k in ("input", "output"))
                    and usage["input"] + usage["output"] <= CONTEXT
                    and usage["output"] <= row["options"]["num_predict"],
                    f"model mismatch at step {step}",
                )
            require(provider.decide(req).action == action, f"action divergence at {step}")
            require(
                row["after"] == state(history + [(view, action)], interest, policy),
                f"history divergence {step}",
            )
        if delivered:
            visible.append(Visible(step, action, before["view"], after["view"], selected["batch"]))
            history.append((view, action))
    return visible


def branch(run, step):
    """Reconstruct the permitted context from the pre-action snapshot alone."""
    frozen = read(run / "player" / f"{step}.json")
    before = frozen["before"]
    history = [(image(run, e["view"]), validate(e["action"])) for e in before["recent"]]
    current = image(run, frozen["request"]["views"][-1])
    layout = "turns" if "messages" in frozen["request"] else "combined"
    ctx = (
        player.checked_context(frozen["context"]) if "context" in frozen else player.context(layout)
    )
    if "previous_view" in before:
        require(not history and ctx["history"] == 0 and ctx["previous"], "ambiguous image history")
        history = [(image(run, before["previous_view"]), None)]
    req = present(
        current,
        history,
        before["interest"],
        ctx["layout"],
        limit=ctx["history"],
        previous=ctx["previous"],
    )
    require(
        frozen["step"] == step
        and not frozen["memories"]
        and frozen["role"] == "player"
        and frozen["purpose"] == "silent input"
        and before == state(history, before["interest"], ctx)
        and req.record() == frozen["request"]
        and req.fingerprint() == frozen["digest"]
        and packet_digest(req, frozen["options"]) == frozen["wire"],
        "invalid probe context",
    )
    return req


def excluded_request(run, row, engineering=False):
    """Verify the archived bytes of a non-play call. Never infer an action from a failure."""
    step = row["step"]
    frozen = read(run / "player" / f"{step}.json")
    if engineering:
        # The synthetic provider preflight predated the baseline's two-frame limit.
        packet = frozen["request"]
        req = Request(packet["text"], tuple(image(run, key) for key in packet["views"]))
    else:
        req = branch(run, step)
    require(
        all(row[k] == v for k, v in frozen.items())
        and req.record() == row["request"]
        and req.fingerprint() == row["digest"]
        and packet_digest(req, row["options"]) == row["wire"],
        "non-play request mismatch",
    )
    if "rejected" in row:
        require("action" not in row, "rejected reply became a choice")
        rejected(req, row["options"], row["rejected"], row["error"])


def probe(run, step):
    """Open a recorded disposable branch. No live provider, later views or original action."""
    req = branch(run, step)
    answer = read(run / "observer" / f"probe-{step}.json")
    require(
        answer["parent"] == run.name
        and answer["before_step"] == step
        and answer["request"] == req.fingerprint()
        and answer["role"] == "disposable probe"
        and answer["clock"]
        and type(answer["stream"]) is int,
        "unmatched probe",
    )
    return answer
