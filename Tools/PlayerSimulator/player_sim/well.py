"""A bounded operator console. The only model copy has no declarations or task."""

from dataclasses import asdict
from datetime import datetime

from . import design, instruments, local, measurements, player, replay, session, water
from .controls import tap
from .storage import (
    BASE,
    ROOT,
    Refused,
    atomic,
    checked_id,
    digest,
    file_hash,
    read,
    require,
    rows,
    safe,
)

PLAN = BASE / "plans/well-v2.json"


def declaration(receipt, words):
    require(len(words) == 6, "need label intent bearing source occupied departed")
    label, intent, bearing, source, occupied, departed = words
    require(intent in ("chat", "pour", "cancel") and bearing in water.OFFSETS, "invalid comparison")
    source = None if source == "-" else checked_id(source)
    candidates = water.vessels_v2(receipt)
    require(
        source in candidates if intent == "pour" else source is None,
        "unknown or unnecessary source",
    )
    occupied, departed = int(occupied), int(departed)
    require(
        occupied == departed == 0 or 1 <= occupied < departed <= receipt["batch"],
        "link the earlier occupancy and departure, or use zero for both",
    )
    dx, dy = water.OFFSETS[bearing]
    return dict(
        version=2,
        label=checked_id(label),
        intent=intent,
        source=source,
        amount=int(intent == "pour"),
        bearing=bearing,
        first=receipt["batch"],
        occupied=occupied,
        departed=departed,
        origin={k: receipt[k] for k in water.FIXED},
        target=[receipt["x"] + dx, receipt["y"] + dy],
        vessels={k: int(item[4]) for k, item in candidates.items()},
    )


def request(words, active):
    """Validate all proposed operator keys before dispatching any. Never advance a pour for them."""
    require(words and len(words) <= 16, "need 1 to 16 controls")
    commit = words[0] == "commit"
    if commit:
        require(
            active
            and active["intent"] == "pour"
            and len(words) == 2
            and words[1] in ("P", "Enter"),
            "ambiguous committing input",
        )
        words = words[1:]
    keys = [tap(*word.split("+")) for word in words]
    require(
        len(keys) == 1 or not any("P" in key["keys"] for key in keys), "inspect P independently"
    )
    if active:
        require(len(keys) == 1 or words == ["C", active["bearing"]], "one marked key at a time")
    return keys, commit


def free_choice(exposure, occupied, bearing):
    """Use exactly the ordinary request contract. Record the operator context separately."""
    rig = exposure.rig
    step = exposure.bridge.number
    run = exposure.run
    rig.check(1, 95)
    require(
        1 <= occupied < step and bearing in water.OFFSETS and not rig.window.calls,
        "unavailable free choice",
    )
    options = local.settings(read(design.PLAN)["seeds"]["r02"][0])
    public = player.present(exposure.view, exposure.history)
    path = run / "investigator"
    atomic(
        path / "opportunity.json",
        dict(
            occupied=occupied,
            bearing=bearing,
            step=step,
            origin="operator-staged",
            intent="unknown",
            view=digest(exposure.view),
        ),
    )
    version = local.verify_local(rig.cfg)
    atomic(path / "wire.json", local.payload(public, options))
    provider = local.LocalVision(rig.cfg, options, min(90, rig.window.remaining() - 35))

    class Reservation:
        def reserve(self):
            rig.window.reserve("free-" + str(step))

    try:
        action = session.decide(
            run, step, exposure.view, exposure.history, "", Reservation(), provider, options
        )
    finally:
        atomic(path / "response.json", dict(version=version, model=local.VERSION, raw=provider.raw))
    if action["kind"] != "stop":
        exposure.send(action, role="silent")
    return action


def operate(exposure):
    active = None
    labels = set()
    while True:
        words = instruments.command(exposure.rig.window)
        try:
            if words == ["finish"]:
                return
            if words == ["end"]:
                require(active, "no active comparison")
                active = None
                continue
            if words and words[0] == "begin":
                require(active is None, "end the current window first")
                mark = declaration(exposure.receipt(), words[1:])
                require(mark["label"] not in labels, "label already registered")
                labels.add(mark["label"])
                active = mark
                print("Declared", mark["label"], mark["first"], flush=True)
                continue
            free = words and words[0] == "free"
            if free:
                require(
                    not active
                    and len(words) == 3
                    and not exposure.rig.window.calls
                    and words[2] in water.OFFSETS
                    and 1 <= int(words[1]) < exposure.bridge.number,
                    "need an unused free choice and earlier occupied view",
                )
            else:
                keys, commit = request(words, active)
                exposure.rig.check(len(keys))
        except (ValueError, Refused) as error:
            print(str(error), flush=True)
            continue
        # The input validation loop must never catch a delivery or inference failure.
        if free:
            outcome = free_choice(exposure, int(words[1]), words[2])
            print("Returned", outcome, flush=True)
            continue
        for key in keys:
            exposure.send(
                key,
                role="operator",
                declaration=(dict(active, commit=commit) if active is not None else None),
            )
        if commit:
            active = None


def live(cfg):
    protocol = read(PLAN)
    cap = design.allocation(read(design.PLAN), "r02")
    require(
        protocol["schema"] == 2
        and protocol["id"] == "r02"
        and protocol["limits"] == dict(asdict(cap), usd=0),
        "different control assignment",
    )
    with instruments.equipment(cfg, "r02", protocol) as rig:
        with rig.launch("sequence") as exposure:
            operate(exposure)
        paths = [
            "calls.jsonl",
            "investigator/wire.json",
            "investigator/response.json",
            "investigator/opportunity.json",
        ]
        atomic(
            rig.folder / "free.json",
            {key: file_hash(exposure.run / key) for key in paths} if rig.window.calls else {},
        )
    return dict(group="r02", batches=rig.total, calls=rig.window.calls)


def controls(exposures, receipts):
    windows = {}
    for e in exposures:
        d = e["declaration"]
        if d:
            require(e["role"] == "operator", "declaration leaked across roles")
            windows.setdefault(d["label"], []).append(e)
    result = {}
    for label, items in windows.items():
        m = items[0]["declaration"]
        fields = {k: str(m[k]) for k in ("label", "intent", "bearing", "occupied", "departed")}
        words = [
            fields["label"],
            fields["intent"],
            fields["bearing"],
            m["source"] or "-",
            fields["occupied"],
            fields["departed"],
        ]
        start = m["first"]
        expected = declaration(receipts[start], words)
        require(
            all(
                e["batch"] == start + i + 1
                and type(e["declaration"]["commit"]) is bool
                and e["declaration"] == dict(expected, commit=e["declaration"]["commit"])
                for i, e in enumerate(items)
            ),
            "changed or late water declaration",
        )
        commits = [e["batch"] - 1 for e in items if e["declaration"]["commit"]]
        require(len(commits) <= 1, "multiple declared commits")
        evaluated = water.compare_v2(
            receipts,
            start,
            items[-1]["batch"] - 1,
            m["bearing"],
            m["intent"],
            source=m["source"],
            commit=commits[0] if commits else None,
        )
        # A matched position supports a human visual check. No actor IDs are in the receipt.
        prior = matched_visits(receipts, m["occupied"], m["departed"], start)
        result[label] = dict(
            evaluated,
            declaration=expected,
            prior_origin_matches=prior,
            occupancy="needs visual review" if prior else "empty-tile only",
        )
    return result


def matched_visits(records, occupied, departed, first):
    return 1 <= occupied < departed <= first and all(
        n in records and all(records[n][f] == records[first][f] for f in water.FIXED)
        for n in range(occupied, first + 1)
    )


def verify_choice(run, cfg, exposures, receipts):
    marked = read(run.parent / "free.json")
    actual = rows(run / "calls.jsonl")
    silent = [e for e in exposures if e["role"] == "silent"]
    paths = [
        "calls.jsonl",
        "investigator/wire.json",
        "investigator/response.json",
        "investigator/opportunity.json",
    ]
    capacity = rows(ROOT / (cfg["campaign"] + "-capacity.jsonl"))
    reserved = [e["ref"] for e in capacity if e["id"] == "r02" and e["event"] == "call"]
    if not marked:
        require(not (actual or silent or reserved), "unmarked free call")
        return dict(status="not evaluable", reason="missing opportunity")
    require(
        marked == {key: file_hash(run / key) for key in paths} and len(actual) == 1,
        "unmatched free call",
    )
    path = run / "investigator"
    o = read(path / "opportunity.json")
    step = o["step"]
    public, _ = measurements.exposure(run, step)
    req = replay.branch(run, step)
    opts = local.settings(read(design.PLAN)["seeds"]["r02"][0])
    result = actual[0]
    reply = player.Recorded(actual).decide(req)
    response = read(path / "response.json")
    raw = response["raw"]
    import json

    require(
        reserved == ["free-" + str(step)]
        and public.present(player.context(), "") == req
        and req.record()["views"][-1] == o["view"]
        and result["step"] == step
        and all(result[k] == v for k, v in read(run / "player" / f"{step}.json").items())
        and result["options"] == opts
        and result["wire"] == file_hash(path / "wire.json")
        and safe(path / "wire.json").read_bytes() == local.payload(req, opts)
        and response["model"] == local.VERSION
        and raw["model"] == reply.model == local.MODEL
        and json.loads(raw["message"]["content"]) == reply.action
        and raw["done"]
        and not raw["message"].get("tool_calls")
        and reply.usage == dict(usd=0, input=raw["prompt_eval_count"], output=raw["eval_count"]),
        "free choice differs from recording",
    )
    stop = reply.action["kind"] == "stop"
    require(
        (stop and not silent)
        or (
            len(silent) == 1
            and silent[0]["batch"] == step + 1
            and silent[0]["action"] == reply.action
            and not silent[0]["declaration"]
            and datetime.fromisoformat(result["utc"]) <= datetime.fromisoformat(silent[0]["utc"])
        ),
        "inconsistent silent receipt",
    )
    return dict(
        status="stop" if stop else "delivered",
        opportunity=o,
        prior_origin_matches=matched_visits(receipts, o["occupied"], step, step),
        action=reply.action,
        usage=reply.usage,
        latency=result["latency"],
    )


def review(cfg):
    report, raw = measurements.review_group(cfg, "r02")
    run = design.STUDY / "r02/sequence"
    require(
        read(PLAN) == read(run.parent / "assignment.json")["protocol"]
        and list(raw) == ["sequence"],
        "wrong control plan",
    )
    exposures = rows(run / "exposures.jsonl")
    report["controls"] = controls(exposures, raw["sequence"])
    report["free"] = verify_choice(run, cfg, exposures, raw["sequence"])
    return report
