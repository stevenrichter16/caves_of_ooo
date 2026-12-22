"""Explicit, separate opt-ins. Offline commands never initialize a live backend."""

import argparse
import json
import os
import sys
from pathlib import Path

from . import (
    autonomous,
    build,
    build_review,
    delivery,
    design,
    isolation_review,
    mac,
    observer,
    pilot,
    replay,
    reports,
    resources,
    session,
    viewer,
)
from .player import LAYOUTS
from .storage import BASE, DEFAULT, ROOT, Refused, atomic, config, exclusive, read, require, rows


def parser():
    root = argparse.ArgumentParser(prog="player_sim", allow_abbrev=False)
    subs = root.add_subparsers(dest="cmd", required=True)

    def command(name):
        p = subs.add_parser(name, allow_abbrev=False)
        p.add_argument("--config", default=DEFAULT, type=Path)
        return p

    command("doctor")
    study = command("pilot")
    study.add_argument("operation", choices=("fixture", "register", "sample", "verify", "review"))
    study.add_argument("--group", choices=design.GROUPS)
    study.add_argument("--offline", action="store_true")
    study.add_argument("--live-model", action="store_true")
    start = command("autonomous")
    start.add_argument("--assignment", choices=autonomous.STARTS, required=True)
    start.add_argument("--live-game", action="store_true", required=True)
    start.add_argument("--live-model", action="store_true", required=True)
    timing = command("instruments")
    timing.add_argument("--scripted", required=True, action="store_true")
    timing.add_argument("--live-game", required=True, action="store_true")
    measures = command("audit-instruments")
    measures.add_argument("--offline", required=True, action="store_true")
    check_water = command("audit-well")
    check_water.add_argument("--offline", required=True, action="store_true")
    check_water.add_argument("--legacy")
    review = command("audit-pilot")
    review.add_argument("--offline", required=True, action="store_true")
    mode = review.add_mutually_exclusive_group(required=True)
    mode.add_argument("--check", action="store_true", help="read and verify the closed pilot")
    mode.add_argument("--seal-notes", type=Path, help="publish the one-time private review")
    well = command("well")
    well.add_argument("--guided", required=True, action="store_true")
    well.add_argument("--live-model", required=True, action="store_true")
    well.add_argument("--live-game", required=True, action="store_true")
    isolation = command("audit-isolation")
    isolation.add_argument("--offline", required=True, action="store_true")
    isolation.add_argument("--campaign", help="verify the ledger recorded by this campaign")
    audit = command("audit-builds")
    audit.add_argument("--offline", required=True, action="store_true")
    audit.add_argument("--campaign")
    iso = command("isolate")
    iso.add_argument("--live-game", action="store_true", required=True)
    iso.add_argument("--scripted", action="store_true", required=True)
    run = command("run")
    run.add_argument("--scenario", choices=["opening"], required=True)
    run.add_argument("--profile", choices=["curious", "livelihood"], required=True)
    run.add_argument("--mode", choices=["silent", "guided"], required=True)
    run.add_argument("--layout", choices=LAYOUTS, default="combined")
    run.add_argument("--viewport", choices=("1280x800", "1024x640"), default="1280x800")
    run.add_argument("--history", type=int, choices=(0, 1, 8), default=8)
    run.add_argument("--previous", action=argparse.BooleanOptionalAction, default=True)
    run.add_argument("--study", choices=["well"], help="register the guided control before launch")
    run.add_argument("--max-decisions", type=int, required=True)
    run.add_argument("--live-game", action="store_true")
    run.add_argument("--live-model", action="store_true")
    run.add_argument("--retry-of")
    run.add_argument("--dry-run", action="store_true")
    fixtures = command("fixtures")
    fixtures.add_argument("operation", choices=["verify"])
    fixtures.add_argument("--suite", choices=["caves"], required=True)
    for name in ("compare", "validate"):
        plan = command(name)
        plan.add_argument("--plan", type=Path, required=True)
        plan.add_argument(
            "--dry-run" if name == "compare" else "--fixtures-only",
            required=True,
            action="store_true",
        )
    for name in ("replay", "probe", "observe", "report", "reconcile", "delivery"):
        p = command(name)
        p.add_argument("--offline", required=True, action="store_true")
        if name == "report":
            p.add_argument("--campaign", required=True)
            p.add_argument("--check", action="store_true")
        else:
            p.add_argument("--run", required=True)
        if name == "probe":
            p.add_argument("--before-step", required=True, type=int)
        if name == "replay":
            display = p.add_mutually_exclusive_group()
            display.add_argument("--visible-html", action="store_true")
            display.add_argument("--before-step", type=int)
        if name == "observe":
            p.add_argument("--notes", type=Path, required=True)
    return root


def execute(a):
    cfg = config(a.config)
    if a.cmd == "pilot":
        return pilot.execute(cfg, a)
    if a.cmd == "audit-pilot":
        from . import pilot_review

        return pilot_review.audit(cfg, a.seal_notes)
    if a.cmd == "autonomous":
        require(
            a.live_game
            and a.live_model
            and sys.platform == "darwin"
            and build.unity(cfg).is_file(),
            "explicit local Unity and model required",
        )
        return str(autonomous.run(cfg, a.assignment))
    if a.cmd == "instruments":
        from . import instruments

        require(sys.platform == "darwin" and build.unity(cfg).is_file(), "missing pinned Unity")
        return instruments.timing(cfg)
    if a.cmd == "audit-instruments":
        from . import measurements

        return measurements.review_timing(cfg)
    if a.cmd == "audit-well":
        from . import water, well
        from .storage import LEGACY, checked_id

        if a.legacy:
            return water.legacy_control(LEGACY / "functional-v1" / checked_id(a.legacy))
        return well.review(cfg)
    if a.cmd == "well":
        from . import well

        require(sys.platform == "darwin" and build.unity(cfg).is_file(), "missing pinned Unity")
        return well.live(cfg)
    if a.cmd == "doctor":
        return dict(
            offline=reports.verify_fixture(),
            root=str(ROOT),
            unity=str(build.unity(cfg)),
            unity_installed=build.unity(cfg).is_file(),
            mac=sys.platform == "darwin",
            game=cfg["game"],
            isolation_record=mac.isolation_key(cfg).is_file(),
            live_model="unverified offline, requires pinned local vision service",
            paid=False,
        )
    if a.cmd == "fixtures":
        return reports.verify_fixture()
    if a.cmd == "audit-isolation":
        return isolation_review.review(cfg, a.campaign)
    if a.cmd == "audit-builds":
        return build_review.review(cfg, a.campaign)
    if a.cmd == "run":
        guided = a.mode == "guided"
        plan = session.dry_plan(
            cfg,
            a.profile,
            a.max_decisions,
            guided,
            a.layout,
            viewport=tuple(map(int, a.viewport.split("x"))),
            history=a.history,
            previous=a.previous,
        )
        if a.study:
            require(guided, "study registration is for guided runs only")
            study = reports.compare(BASE / "plans" / (a.study + ".json"))
            require(
                a.max_decisions <= study["plan"]["budget"]["decisions"], "study budget exceeded"
            )
            plan["study"] = {"plan": study["plan"], "sha256": study["sha256"]}
        if a.retry_of:
            plan["retry_of"] = a.retry_of
        if a.dry_run:
            require(not (a.live_game or a.live_model), "dry run cannot opt into live services")
            return plan
        require(a.live_game and a.live_model != guided, "explicit live flags required")
        with exclusive():
            return str(session.play(cfg, plan, guided))
    if a.cmd == "isolate":
        require(sys.platform == "darwin" and build.unity(cfg).is_file(), "missing pinned Unity")
        with exclusive(), resources.allocate(cfg, "c01", resources.ISOLATION) as window:
            return mac.isolate(cfg, window)
    if a.cmd in ("compare", "validate"):
        if a.cmd == "compare" and a.plan.resolve() == design.PLAN:
            return design.expand(cfg, read(design.PLAN))
        return reports.compare(a.plan.absolute(), a.cmd == "validate")
    if a.cmd == "report":
        return reports.campaign_report(a.campaign, check=a.check)
    run = replay.resolve(a.run, cfg["campaign"])
    if a.cmd == "delivery":
        return delivery.inspect(run)
    if a.cmd == "probe":
        return replay.probe(run, a.before_step)
    if a.cmd == "observe":
        require(run.is_relative_to(ROOT), "read-only fixtures")
        observer.seal(run / "observer", replay.playback(run), read(a.notes.absolute()))
        return "Sealed visible timeline"
    if a.cmd == "reconcile":
        return reports.generate(run, write=True)[1]
    if a.before_step is not None:
        req = replay.branch(run, a.before_step)
        return dict(
            public_contract=req.text,
            **({"messages": req.record()["messages"]} if req.prior_reply is not None else {}),
            response_format=req.record()["response_format"],
            context_sha256=req.fingerprint(),
            local_image_references=[
                str(run / "views" / (v + ".png")) for v in req.record()["views"]
            ],
        )
    sequence = replay.playback(run)
    if a.visible_html:
        require(run.is_relative_to(ROOT), "read-only fixtures")
        path = run / "visible.html"
        atomic(path, viewer.blind(sequence).encode(), replace=True)
        return str(path)
    first = next(r for r in rows(run / "decisions.jsonl") if r["event"] == "driver_completed")
    return "\n".join(
        [
            f"{run.name} · {len(sequence)} verified input links · offline playback",
            f"Initial  {run}/views/{first['view']}.png",
            *[
                f"{e.step}  {'+'.join(e.action['keys']) or e.action['kind']}  "
                f"{run}/views/{e.after}.png"
                for e in sequence
            ],
        ]
    )


def main():
    os.umask(0o077)
    result = execute(parser().parse_args())
    output = result if isinstance(result, str) else json.dumps(result, indent=2)
    print(output, end="" if output.endswith("\n") else "\n")


if __name__ == "__main__":
    try:
        main()
    except (OSError, KeyError, ValueError, Refused) as e:
        sys.exit(f"Stopped: {e}")
