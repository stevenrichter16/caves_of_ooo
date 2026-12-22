"""Pure playback. No Unity, live inference or retries. Fail at the first missing link."""

from dataclasses import dataclass
from datetime import datetime
from itertools import groupby
from math import isfinite

from .controls import normalize, validate
from .local import CONTEXT, MODEL, VERSION, settings
from .player import LAYOUTS, Recorded, Request, present
from .session import packet_digest, state
from .storage import BASE, ROOT, canonical, checked_id, digest, read, require, rows, safe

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


def image(run, key, folder="views"):
    require(len(checked_id(key)) == 64, "invalid digest")
    png = safe(run / folder / (key + ".png")).read_bytes()
    require(digest(png) == key, "altered " + folder)
    return png


def batches(run, viewport):
    events = rows(run / "decisions.jsonl")
    stamps = [datetime.fromisoformat(e["utc"]) for e in events]
    require(all(t.tzinfo for t in stamps) and stamps == sorted(stamps), "journal clock divergence")
    # A voluntary stop precedes the runner's own four-event shutdown batch.
    stops = [i for i, r in enumerate(events) if r["event"] == "stop"]
    stopped = bool(stops)
    if stopped:
        require(
            stops == [len(events) - 5] and events[-4].get("kind") == "quit",
            "stop outside final decision boundary",
        )
        stop = events.pop(stops[0])
        require(stop["step"] == events[-4]["batch"] - 1, "wrong stop step")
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
        raw = image(run, last["frame"], "frames")
        view = image(run, last["view"])
        require(normalize(raw, viewport) == view, f"image mismatch {n}")
        result.append((first, last, view))
    require(len(result) >= 2 and result[-1][0]["kind"] == "quit", "unclosed trace")
    return result, stopped


def verify_decision(row, frozen, req, step, history, interest, before, selected):
    require(
        row["schema"] == 1
        and row["step"] == step
        and set(frozen)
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
        and row["before"] == state(history, interest)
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
    stream, stopped = batches(run, manifest["viewport"])
    guided = manifest["mode"] == "guided"
    layout = manifest.get("layout", "combined")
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
    expected = 0 if guided else len(stream) - 2 + int(stopped)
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
            and len(stream) - 2 + int(stopped) <= manifest["max_decisions"]
            and (guided or manifest["model_version"] == VERSION),
            "manifest mismatch",
        )
        if manifest["exit"] == "decision_limit":
            require(len(stream) - 2 == manifest["max_decisions"], "early cutoff")
    provider = Recorded(calls)
    interest = manifest["config"]["profiles"][manifest["profile"]]
    history = []
    visible = []
    for i in range(len(stream) - 2 + int(stopped)):
        step = i + manifest.get("first_step", 1)
        _, before, view = stream[i]
        selected, after, _ = stream[i + 1]
        action = (
            {"kind": "stop", "keys": []}
            if selected["kind"] == "quit"
            else validate(dict(kind=selected["kind"], keys=selected["keys"]))
        )
        if not guided:
            req = present(view, history, interest, layout)
            row = calls[i]
            frozen = read(run / "player" / f"{step}.json")
            verify_decision(row, frozen, req, step, history, interest, before, selected)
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
                row["after"] == state(history + [(view, action)], interest),
                f"history divergence {step}",
            )
        if action["kind"] != "stop":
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
    req = present(current, history, before["interest"], layout)
    require(
        frozen["step"] == step
        and not frozen["memories"]
        and frozen["role"] == "player"
        and frozen["purpose"] == "silent input"
        and before == state(history, before["interest"])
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
