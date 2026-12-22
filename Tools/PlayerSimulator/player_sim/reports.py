"""Deterministic Markdown and JSON reports from saved records."""

from collections import Counter

from . import investigator, replay, viewer
from .storage import (
    ROOT,
    Refused,
    atomic,
    canonical,
    checked_id,
    digest,
    read,
    require,
    rows,
    safe,
)


def water_report(case):
    lines = [
        "## Guided comparison of carried and ground water",
        "",
        "[Prior operator statements](investigator/operator.jsonl) · "
        "[Samples and source IDs](metrics.json)",
        "",
    ]
    if case["status"] != "measured":
        return lines + ["Not evaluable. " + case["reason"] + ".", ""]
    samples = case["samples"]
    start = samples[0]
    keys = " → ".join("+".join(e["keys"]) or "pause" for e in case["inputs"])
    lines.extend(
        [
            f"The operator chose the same direction from a fixed location. Target {case['target']}. "
            f"Starting volume was {start['vessel']} in the vessel and {start['ground']} on the tile. "
            f"The contextual input began at step {case['context']}, the deliberate control at "
            f"step {case['deliberate']}.",
            "",
            f"The complete sequence was {keys}.",
            "",
            "| Operator window | Steps | Carried | On target |",
            "|---|---|---|---|",
        ]
    )
    for span in case["intervals"]:
        first, last = span["first"], span["last"]
        carried, ground = span["vessel"], span["ground"]
        lines.append(
            f"| {span['phase']} | [{first}–{last}](replay.html#{first}) | "
            f"{carried[0]} → {carried[1]} | {ground[0]} → {ground[1]} |"
        )
    lines.extend(
        [
            "",
            "These windows follow the declarations. Inspect the frames for menu focus, "
            "prior occupancy and what the keys actually selected. Per-input changes follow.",
            "",
            "| Step | Vessel change | Ground change | Equal loss and gain |",
            "|---|---|---|---|",
        ]
    )
    for delta in case["changes"]:
        lines.append(
            f"| {delta['step']} | {delta['vessel_delta']:+} | {delta['ground_delta']:+} "
            f"| {'yes' if delta['matched_debit'] else 'no'} |"
        )
    lines.extend(
        [
            "",
            f"All other sampled boundaries from step {start['batch']} through "
            f"{case['end']} had no net change to those two quantities. The comparison "
            "does not identify subjective intent, events between samples or a mistake rate.",
            "",
        ]
    )
    return lines


def diagnostics_report(d, usage):
    w, h = d["viewport"]
    lines = [
        f"Game `{d['game'][:9]}` · runner `{d['simulator'][:9]}` · seed {d['seed']} · {w}×{h} · "
        f"{usage['wall_seconds']:.1f} s including build · {d['pauses']} real-time pauses",
        "",
        "[Frame replay](replay.html) · [Manifest](manifest.json) · [Metrics](metrics.json)",
        "",
    ]
    if "model" in d:
        lines.extend(
            [
                f"{d['model']} · {d['profile']} · {usage['calls']} decisions · "
                f"{d['input_tokens']:,} input and {d['output_tokens']:,} output tokens · "
                f"median {d['median_latency']:.2f} s · max {d['max_latency']:.2f} s · "
                f"${usage['usd']} model cost",
                "",
            ]
        )
    if d["repeats"]:
        lines.extend(
            [
                "### Repeated inputs",
                "",
                "Three or more consecutive identical inputs. A run may be intentional movement, "
                "persistence or repetition by the model. Rain and animation can change pixels. "
                "The tracked fields include position, tick and a sampled UI mode, and can "
                "miss menu changes.",
                "",
                "| Steps | Input | Distinct result images | Steps with measured changes | Missing |",
                "|---|---|---|---|---|",
            ]
        )
        for r in d["repeats"]:
            key = "+".join(r["action"]["keys"]) or r["action"]["kind"]
            lines.append(
                f"| [{r['first']}–{r['last']}](replay.html#{r['first']}) | {key} | "
                f"{r['unique_results']} | {r['observed_changes']} | {r['missing']} |"
            )
        lines.append("")
    return lines


def report_text(summary):
    unit = "input" if summary["actions"] == 1 else "inputs"
    result = [
        f"# {summary['run']} · {viewer.label(summary)}",
        "",
        f"{summary['actions']} {unit} · {summary['unknown']} missing receipt pairs · {summary['exit']}",
        "",
        "Only the frames show what was presented. Each row uses adjacent private receipts. "
        "A change between frames alone cannot establish intent, attention or cause. "
        "Human validity untested.",
        "",
        "[Journal](decisions.jsonl) · [Sealed visible observations](observer/sealed.json) · "
        "[Private receipts](investigator/receipts.jsonl)",
        "",
        *(
            diagnostics_report(summary["diagnostics"], summary["usage"])
            if "diagnostics" in summary
            else []
        ),
        *(
            [
                f"Registered plan digest `{summary['study']['sha256']}` in [manifest](manifest.json).",
                "",
            ]
            if "study" in summary
            else []
        ),
        *(water_report(summary["water"]) if "water" in summary else []),
        *(["## Timeline", ""] if "diagnostics" in summary else []),
        "| Step | Before | Input | After | Tick | Observations and measured changes |",
        "|---|---|---|---|---|---|",
    ]
    for row in summary["timeline"]:
        action = row["action"]
        key = "+".join(action["keys"]) or action["kind"]
        text = [row["observation"], row["conclusion"]]
        for effect in row["effects"]:
            text.append(
                effect["kind"]
                + (f" {effect['before']} → {effect['after']}" if "before" in effect else "")
            )
        if row["evidence"] == "unknown":
            text.append("missing receipt")
        summary_text = " · ".join(filter(None, text)).replace("|", "/").replace("\n", " ")
        result.append(
            f"| {row['step']} | [view](views/{row['before']}.png) | {key} | "
            f"[view](views/{row['after']}.png) | {row['tick']} | {summary_text} |"
        )
    if summary["evidence"] == "synthetic fixture":
        result.extend(
            [
                "",
                "A disposable probe expected dialogue. The original choice could also "
                "have been deliberate. Compare a declared payment with carrying the notice "
                "from the same verified starting point. This synthetic example supports no "
                "game or human claim.",
            ]
        )
    return "\n".join(result) + "\n"


def generate(run, write=False, check=False):
    require(not (write and check), "choose rebuild or read-only verification")
    sequence = replay.playback(run)
    summary = investigator.examine(run, sequence)
    text = report_text(summary)
    if check:
        require(
            read(run / "metrics.json") == summary
            and safe(run / "report.md").read_text() == text
            and safe(run / "replay.html").read_text() == viewer.render(summary),
            "stored run reports differ",
        )
    if write:
        require(run.is_relative_to(ROOT), "read-only fixtures")
        atomic(run / "replay.html", viewer.render(summary).encode(), replace=True)
        atomic(run / "report.md", text.encode(), replace=True)
        atomic(run / "metrics.json", summary, replace=True)
    return summary, text


def campaign_report(campaign, check=False):
    fixture = campaign == "fixture-demo"
    parent = replay.FIXTURES if fixture else safe(ROOT / checked_id(campaign))
    roster = rows(parent / "roster.jsonl")
    require(roster, "unknown campaign")
    if fixture:
        if check:
            verify_fixture()
        return "\n".join(generate(parent / checked_id(r["run"]))[1] for r in roster)

    attempts = []
    assignments = {}
    seen = set()
    bundles = set()
    outcomes = rows(parent / "outcomes.jsonl")
    exits = {r["run"]: r["exit"] for r in outcomes}
    require(len(exits) == len(outcomes), "duplicate run outcome")
    for r in roster:
        run = safe(parent / checked_id(r["run"]))
        origin = checked_id(r["assignment"])
        require(run.name not in seen, "duplicate attempt")
        seen.add(run.name)
        if r.get("parent"):
            require(r["parent"] in assignments.get(origin, ()), "broken retry chain")
        else:
            require(origin == run.name, "unlinked assignment")
        assignments.setdefault(origin, []).append(run.name)
        status = dict(
            run=run.name,
            assignment=origin,
            parent=r.get("parent"),
            mode=r["mode"],
            profile=r["profile"],
            layout=r.get("layout", "combined") if r["mode"] == "silent" else None,
            exit=exits.get(run.name, "unknown"),
            review="unresolved",
        )
        attempts.append(status)
        try:
            m = read(run / "manifest.json")
            require(
                all(m[k] == v for k, v in r.items() if k not in ("utc", "exit")), "roster mismatch"
            )
            require(m["exit"] == status["exit"], "outcome mismatch")
            status.update(usage=m["resources"])
            if "bundle" in m.get("build", {}):
                bundle = m["build"]["bundle"]
                require(bundle not in bundles, "reused save domain")
                bundles.add(bundle)
                status.update(bundle=bundle, seed=m.get("realized_seed"), isolation=m["isolation"])
            if m["exit"] == "quarantined":
                status.update(review="excluded technical failure", error=m.get("error"))
            elif not safe(run / "observer/sealed.json").is_file():
                status.update(review="pending visible review")
            else:
                result, _ = generate(run, write=not check, check=check)
                status.update(
                    review="reconciled", inputs=result["actions"], unknown=result["unknown"]
                )
        except (OSError, KeyError, ValueError, TypeError, Refused) as e:
            if check:
                raise Refused(f"cannot verify {run.name}: {e}") from e
            status.update(error=type(e).__name__)
    require(exits.keys() <= seen, "unregistered outcome")

    log = rows(parent / "budget.jsonl")
    calls = [r for r in log if r["event"] == "call"]
    seconds = sum(r["seconds"] for r in log if r["event"] == "end")
    if check:
        preflights = {e["run"] for e in rows(parent / "preflight.jsonl")}
        require(
            Counter(e["run"] for e in log if e["event"] == "end") == Counter(seen | preflights),
            "missing or duplicate budget closure",
        )
        registered = Counter(e["run"] for e in calls)
        require(registered.keys() <= (seen | preflights), "unregistered calls")
        for a in attempts:
            require(
                a["review"] in ("reconciled", "excluded technical failure"),
                "pending review for " + a["run"],
            )
            require(
                registered[a["run"]]
                == a["usage"]["calls"]
                == len(rows(parent / a["run"] / "calls.jsonl")),
                "call count mismatch",
            )
    metrics = dict(
        schema=1,
        scoring="functional-v1",
        assignments=assignments,
        attempts=attempts,
        reserved_calls=len(calls),
        engineering_calls=sum(r["run"] not in seen for r in calls),
        reserved_tokens=sum(r["reserved"] for r in calls),
        closed_seconds=seconds,
        usd=sum(r["usd"] for r in calls),
    )
    lines = [
        f"# {campaign} · {len(assignments)} assignments · {len(attempts)} attempts",
        "",
        "Technical retries stay with their original assignment. Guided sessions are controls. "
        "No human validation. [Counts and grouping](metrics.json) · [Original roster](roster.jsonl)",
        "",
        "| Attempt | Mode | Exit | Review | Inputs | Missing pairs |",
        "|---|---|---|---|---|---|",
    ]
    for a in attempts:
        name = a["run"]
        link = (
            f"[{name}]({name}/replay.html) · [report]({name}/report.md)"
            if a["review"] == "reconciled"
            else name
        )
        if a["parent"]:
            link += f" (retry of {a['parent']})"
        suffix = " · experimental turns" if a["layout"] == "turns" else ""
        lines.append(
            f"| {link} | {a['mode']} · {a['profile']}{suffix} | {a['exit']} | {a['review']} "
            f"| {a.get('inputs', '—')} | {a.get('unknown', '—')} |"
        )
    lines.extend(
        [
            "",
            f"{len(calls)} reserved calls including {metrics['engineering_calls']} outside "
            f"play · {seconds:.1f} seconds in closed trials · ${metrics['usd']} provider cost.",
        ]
    )
    text = "\n".join(lines) + "\n"
    if check:
        require(
            read(parent / "metrics.json") == metrics
            and safe(parent / "report.md").read_text() == text,
            "stored campaign report differs",
        )
        return text
    atomic(parent / "metrics.json", metrics, replace=True)
    atomic(parent / "report.md", text.encode(), replace=True)
    return text


def verify_fixture():
    run = replay.FIXTURES / "r07"
    summary, text = generate(run)
    require(
        summary == read(run / "metrics.json") and text == (run / "report.md").read_text(),
        "fixture report diverged",
    )
    require(
        replay.probe(run, 31)["source"] == "synthetic"
        and summary["timeline"][0]["conclusion"] == "payment confirmed, intent unknown",
        "probe contamination",
    )
    return "fixture-demo / r07 · recorded request, views, receipt, probe and report verified"


def compare(path, heldout=False):
    plan = read(path)
    require(plan["schema"] == 1, "unsupported plan")
    if heldout:
        require(
            plan["split"] == "heldout"
            and plan["fixtures_only"] is True
            and plan["families"] == ["equipment-maintenance"]
            and plan["worlds"] == ["unseen-synthetic-01"],
            "overlap or unregistered holdout",
        )
    else:
        require(
            plan["split"] == "development"
            and len(set(plan["conditions"])) == 2
            and plan["budget"]["usd"] == 0,
            "invalid comparison",
        )
    return dict(plan=plan, sha256=digest(canonical(plan)), status="plan only")
