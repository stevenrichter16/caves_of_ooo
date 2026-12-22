"""Deterministic Markdown and JSON reports from saved records."""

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


def report_text(summary):
    unit = "input" if summary["actions"] == 1 else "inputs"
    result = [
        f"# {summary['run']} · {summary['evidence']}",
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


def generate(run, write=False):
    sequence = replay.playback(run)
    summary = investigator.examine(run, sequence)
    text = report_text(summary)
    if write:
        require(run.is_relative_to(ROOT), "read-only fixtures")
        atomic(run / "replay.html", viewer.render(summary).encode(), replace=True)
        atomic(run / "report.md", text.encode(), replace=True)
        atomic(run / "metrics.json", summary, replace=True)
    return summary, text


def campaign_report(campaign):
    fixture = campaign == "fixture-demo"
    parent = replay.FIXTURES if fixture else safe(ROOT / checked_id(campaign))
    roster = rows(parent / "roster.jsonl")
    require(roster, "unknown campaign")
    lines = [f"# {campaign} · {len(roster)} assigned starts", ""]
    for r in roster:
        run = parent / checked_id(r["run"])
        try:
            _, text = generate(run, write=not fixture)
            lines.append(
                text
                if fixture
                else f"[{run.name}]({run.name}/report.md) · {read(run / 'manifest.json')['exit']}"
            )
        except (OSError, KeyError, ValueError, Refused) as e:
            if fixture:
                raise
            lines.append(f"{run.name} · unresolved · {type(e).__name__}")
    result = "\n".join(lines) + "\n"
    if not fixture:
        atomic(parent / "report.md", result.encode(), replace=True)
    return result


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
