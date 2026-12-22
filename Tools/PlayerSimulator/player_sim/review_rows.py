"""One offline index of choices. No player, sampler or driver imports this module."""

from pathlib import Path

from PIL import Image, ImageChops

from . import design, investigator, pixels, trial_review
from .storage import ROOT, checked_id, read, require, rows, safe


def link(path):
    """Keep reviewer links local even if a recorded string has become invalid."""
    path = safe(Path(path))
    require(path.is_relative_to(ROOT) and path.is_file(), "missing local review link")
    return str(path.relative_to(ROOT))


def submitted_context(request, *, probe=False):
    """Copy only the displayed history and question out of a verified combined request."""
    lines = request["text"].splitlines()
    prefix = "Your recent inputs, oldest first: "
    history = [line.removeprefix(prefix) for line in lines if line.startswith(prefix)]
    require(len(history) == 1 and "messages" not in request, "unexpected pilot layout")
    return dict(submitted_inputs=history[0], question=lines[-1] if probe else None)


def static_rows(cfg, group):
    trial_review.check(cfg, group)
    saved = read(design.STUDY / "review" / (group + ".json"))["data"]
    for row in saved["rows"]:
        result = read(Path(row["result"])) if row["result"] else {}
        paths = [Path(v) for v in row["views"]]
        presented = result.get("request", {}).get("views", [])
        # The origin may also contain an image withheld from this treatment.
        views = paths[-len(presented) :] if presented else []
        require([p.stem for p in views] == presented, "wrong presented pair")
        status = row["status"]
        use = row["usage"]
        if status == "invalid":
            raw = result["raw"]
            use = dict(input=raw["prompt_eval_count"], output=raw["eval_count"], usd=0)
        arm = row["condition"]
        display, history, _ = design.ARMS[group][ord(arm) - ord("a")]
        yield dict(
            **(
                submitted_context(result["request"], probe=row["kind"] == "probe") if result else {}
            ),
            group=group,
            assignment=row["assignment"],
            parent=row["parent"],
            pair=row["pair"],
            arm=arm,
            display=display,
            history_limit=history,
            history_given=row["prior_keys"],
            partners=[
                row["pair"] + contrast.replace(arm, "")
                for contrast in design.CONTRASTS[group]
                if arm in contrast
            ],
            condition=row["kind"] + "-" + arm,
            run=row["run"],
            step=row["step"],
            batch=row["batch"],
            launch=row["launch"],
            source=row["source"],
            views=[link(p) for p in views],
            request=link(row["payload"]) if result else None,
            answer=link(row["result"]) if result else None,
            clock_s=row["response_s"],
            usage=use,
            action=row["action"],
            charged=row["wire"] is not None,
            reused=row["reused"],
            verification=row["verification"],
            exposure=status,
            observer=row["observer"],
            ambiguity=row["observer"]["success"] is None,
            exclusion=row["exclusion"]
            or (status if status in ("invalid", "failed", "missing") else None),
            dispatch=None,
            before_press=None,
            down=None,
            up=None,
            post=None,
            effects=None,
            limitation=row["limitation"],
        )


def observed_input(folder, n, previous, current):
    """Private pre-press capture. A pixel difference alone is not a stale decision."""
    event = read(folder / f"input.{n}")
    require(
        event["pressed"]
        and event["released"]
        and event["batch"] == n
        and event["keys"] == current["keys"]
        and previous["visual"]["at"]
        <= event["before"]["at"]
        <= event["queued"]
        <= event["down"]
        <= event["up"]
        <= current["visual"]["at"],
        "inconsistent input times",
    )
    fields = ("ui", "tick", "guide", "pause", "journal", "readyTurn", "saving", "effect")
    first = previous["visual"]
    pre = event["before"]
    return dict(
        keyboard=link(folder / f"input.{n}"),
        before_press=link(folder / f"before.{n}.png"),
        down=event["down"],
        up=event["up"],
        age_at_down=event["down"] - first["at"],
        pre_gap=event["down"] - pre["at"],
        queued=event["queued"],
        handler=None,
        control_changes={k: [first[k], pre[k]] for k in fields if first[k] != pre[k]},
    )


def views_for_call(run, call):
    return [link(run / "views" / (checked_id(v) + ".png")) for v in call["request"]["views"]]


def change_bounds(view, raw):
    """Compare the image seen by the player with the last private pre-key capture."""
    size, a = pixels.decode(view)
    _, b = pixels.decode(raw, size, delivered=False)
    if a == b:
        return None
    diff = ImageChops.difference(Image.frombytes("RGB", size, a), Image.frombytes("RGB", size, b))
    return list(diff.getbbox())


def delivered(run, n, records, views, call):
    before, after = records[n - 1], records[n]
    launch = checked_id(after["launch"])
    folder = run / "investigator" / launch
    pair = [link(run / "views" / (views[i] + ".png")) for i in (n - 1, n)]
    history = views_for_call(run, call) if call else pair[:1]
    require(before["launch"] == launch and history[-1] == pair[0], "different exposure")
    timing = (
        observed_input(folder, n, before, after)
        if after["keys"]
        else dict(before_press=None, down=None, up=None)
    )
    if timing["before_press"]:
        timing["pre_press_bounds"] = change_bounds(
            (ROOT / history[-1]).read_bytes(), (ROOT / timing["before_press"]).read_bytes()
        )
    return dict(
        **(submitted_context(call["request"]) if call else {}),
        run=run.name,
        step=n - 1,
        batch=n,
        launch=launch,
        exposure="delivered",
        views=history,
        request=link(run / "player" / f"{n - 1}.json") if call else None,
        answer=link(run / "calls.jsonl") if call else None,
        charged=bool(call),
        clock_s=call["latency"] if call else None,
        usage=call["usage"] if call else None,
        dispatch=link(folder / f"command.{n}"),
        post=pair[1],
        verification=[link(folder / f"done.{i}") for i in (n - 1, n)],
        effects=investigator.effects(before, after),
        **timing,
    )


def control_rows(group, root, notes):
    """Call after the relevant operator audit. No silent label inferred from operator setup."""
    for chunk in rows(root / "sessions.jsonl"):
        run = root / checked_id(chunk["run"])
        recordings = {
            r["receipt"]["batch"]: r["receipt"] for r in rows(run / "investigator/receipts.jsonl")
        }
        frames = {
            e["batch"]: e["view"]
            for e in rows(run / "decisions.jsonl")
            if e["event"] == "driver_completed"
        }
        calls = {r["step"]: r for r in rows(run / "calls.jsonl")}
        for e in rows(run / "exposures.jsonl"):
            n = e["batch"]
            key = f"{group}-{run.name}-{n - 1}"
            call = calls.get(n - 1)
            require((e["role"] == "silent") == bool(call), "crossed control and model roles")
            window = e["declaration"]
            label = window["label"] if window else e["role"]
            observation = notes.get(key)
            if window or call:
                require(observation, "missing control reading")
            yield dict(
                **delivered(run, n, recordings, frames, call),
                group=group,
                assignment=key,
                parent=run.name,
                condition=label,
                action=e["action"] or dict(kind="capture", keys=[]),
                source=e["role"],
                protocol=e["diagnostic"],
                declaration=window,
                observer=observation or "operator preparation",
                ambiguity=bool(call),
                exclusion=None if call else "operator-staged input",
                limitation="Unknown intent" if call else "No player inference",
            )


def undelivered(run, call, state):
    """Never use a shutdown receipt as evidence that a model decision was dispatched."""
    return dict(
        **submitted_context(call["request"]),
        run=run.name,
        step=call["step"],
        batch=None,
        launch=None,
        exposure=state,
        views=views_for_call(run, call),
        request=link(run / "player" / f"{call['step']}.json"),
        answer=link(run / "calls.jsonl"),
        charged=True,
        clock_s=call["latency"],
        usage=call.get("usage"),
        dispatch=None,
        post=None,
        effects=None,
        verification=None,
        before_press=None,
        down=None,
        up=None,
    )


def live_rows(group, run, readings):
    summary = read(run / "metrics.json")
    facts = {r["step"]: r for r in summary["timeline"]}
    records = {
        r["receipt"]["batch"]: r["receipt"] for r in rows(run / "investigator/receipts.jsonl")
    }
    frames = {
        e["batch"]: e["view"]
        for e in rows(run / "decisions.jsonl")
        if e["event"] == "driver_completed"
    }
    calls = rows(run / "calls.jsonl")
    require(set(readings) == {str(r["step"]) for r in calls}, "incomplete classification")
    for c in calls:
        s = c["step"]
        r = facts.get(s)
        grade = readings[str(s)]
        require(
            set(grade) == {"label", "freshness", "uncertainty"}
            and grade["label"]
            and grade["freshness"] in ("stable", "changed", "stale", "unknown", "unpressed"),
            "missing review classification",
        )
        if r:
            require(
                r["batch"] == s + 1 and r["evidence"] == "verified" and r["action"] == c["action"],
                "incomplete live join",
            )
            entry = delivered(run, s + 1, records, frames, c)
            require(
                entry["effects"] == r["effects"] and r["observation"],
                "missing visible reading or mismatched effects",
            )
            require(
                (grade["freshness"] == "unpressed") == (entry["down"] is None),
                "incorrectly classified press",
            )
            if entry.get("control_changes"):
                require(grade["freshness"] != "stable", "changed cue classified as unchanged")
            observer = r["observation"]
        else:
            require(s == len(calls) and grade["freshness"] == "unpressed", "missing dispatch")
            entry = undelivered(run, c, summary["exit"])
            observer = summary["exit"]
        yield dict(
            **entry,
            group=group,
            assignment=f"{group}-{s}",
            parent=run.name,
            condition="combined",
            source="autonomous",
            action=c["action"],
            observer=observer,
            classification=grade,
            ambiguity=bool(grade["uncertainty"]),
            exclusion=grade["freshness"] if grade["freshness"] in ("unknown", "stale") else None,
        )
