"""Freeze assignments before launch, reserve costs before calls, retain every attempt."""

import secrets
import select
import shutil
import sys
import time

from . import build, local, mac, player, resources
from .controls import tap, validate
from .player import HISTORY, LAYOUTS, Provider, present
from .storage import (
    ROOT,
    Refused,
    append,
    atomic,
    canonical,
    checked_id,
    digest,
    git,
    new_dir,
    now,
    read,
    require,
    rows,
    safe,
    uid,
)

MIB = 1024**2
# Two full color PNGs + the file in the command directory, logs, one final capture.
RESERVE = 48 * MIB  # Includes a bounded pre-dispatch image and shutdown.
BUILD_MIB = 15 * 1024


def usage(path):
    return sum(p.stat().st_size for p in path.rglob("*") if p.is_file())


class Budget:
    def __init__(self, cfg, run, window=None):
        self.window = window
        self.cfg = cfg
        self.run = run
        self.log = run.parent / "budget.jsonl"
        self.start = time.monotonic()

    def remaining(self):
        cfg = self.cfg
        elapsed = time.monotonic() - self.start
        used = sum(r["seconds"] for r in rows(self.log) if r["event"] == "end")
        t = min(cfg["seconds"] - elapsed, cfg["campaign_seconds"] - used - elapsed)
        return min(t, self.window.remaining()) if self.window else t

    def check(self):
        require(self.remaining() > 1, "time_limit")
        if self.window:
            self.window.check(usage(self.run), RESERVE)
        require(
            usage(self.run) + RESERVE < self.cfg["disk_mib"] * MIB
            and usage(self.run.parent) + RESERVE < self.cfg["campaign_disk_mib"] * MIB
            and shutil.disk_usage(self.run).free > RESERVE,
            "disk_limit",
        )

    def admit(self, guided):
        """Reserve a full decision window and build allowance, even for failed starts."""
        self.check()
        roster = rows(self.run.parent / "roster.jsonl")
        require(roster and roster[-1]["run"] == self.run.name, "unregistered attempt")
        require(
            sum(r["max_decisions"] for r in roster) <= self.cfg["campaign_decisions"],
            "decision_reservation_limit",
        )
        require(
            len(roster) * BUILD_MIB <= self.cfg["campaign_build_mib"]
            and shutil.disk_usage(self.run).free > BUILD_MIB * MIB,
            "build_space_limit",
        )
        if not guided:
            self.inference_capacity()

    def inference_capacity(self):
        all_calls = [r for r in rows(self.log) if r["event"] == "call"]
        own = [r for r in all_calls if r["run"] == self.run.name]
        for group, prefix in ((own, ""), (all_calls, "campaign_")):
            require(
                len(group) < self.cfg[prefix + "calls"]
                and sum(r["reserved"] for r in group) + local.CONTEXT
                <= self.cfg[prefix + "tokens"],
                "inference_limit",
            )

    def reserve(self):
        self.check()
        self.inference_capacity()
        if self.window:
            self.window.reserve(self.run.name)
        append(self.log, run=self.run.name, event="call", reserved=local.CONTEXT, usd=0)

    def end(self):
        append(self.log, run=self.run.name, event="end", seconds=time.monotonic() - self.start)


def dry_plan(
    cfg,
    profile,
    limit,
    guided=False,
    layout="combined",
    *,
    viewport=(1280, 800),
    history=HISTORY,
    previous=True,
):
    require(cfg["campaign"] != "fixture-demo", "fixture campaign is read-only")
    require(cfg["campaign"] != "functional-v1", "historical campaign is read-only")
    require(layout in LAYOUTS and (not guided or layout == "combined"), "invalid request layout")
    require(
        tuple(viewport) in player.VIEWPORTS and all(type(v) is int for v in viewport),
        "invalid viewport",
    )
    settings = player.context(layout, history, previous)
    require(not guided or settings == player.context(), "guided play has no history treatment")
    require(
        profile in cfg["profiles"]
        and 0 < limit <= cfg["guided_max_decisions" if guided else "max_decisions"],
        "invalid profile or decision limit",
    )
    return dict(
        schema=1,
        scenario="opening",
        mode="guided" if guided else "silent",
        profile=profile,
        layout=layout,
        max_decisions=limit,
        config=cfg,
        build_reservation_mib=BUILD_MIB,
        inference_calls=0 if guided else min(limit, cfg["calls"], cfg["tokens"] // local.CONTEXT),
        root=str(ROOT),
        viewport=list(viewport),
        context=settings,
        save="~/Library/Application Support/com.cavesofooo.playersim.s<uuid>/Saves",
        data="game-only PNGs and public controls to local vision" if not guided else "local only",
        cost_usd=0,
        retries=0,
    )


def state(history, interest, policy=None):
    policy = player.checked_context(policy) if policy is not None else player.context()
    recent = player.recent_inputs(history, policy["history"])
    result = {
        "interest": interest,
        "recent": [{"view": digest(v), "action": a} for v, a in recent],
    }
    if history and policy["previous"] and not recent:
        result["previous_view"] = digest(history[-1][0])
    return result


def packet_digest(request, options):
    """In-memory providers consume the public request. The network adapter adds an envelope."""
    if options is None:
        return request.fingerprint()
    return digest(local.payload(request, options))


def decide(
    run,
    step,
    view,
    history,
    interest,
    budget,
    provider: Provider,
    options=None,
    layout="combined",
    policy=None,
):
    p = player.checked_context(policy) if policy is not None else player.context(layout)
    require(p["layout"] == layout, "context differs from layout")
    request = present(view, history, interest, layout, limit=p["history"], previous=p["previous"])
    before = state(history, interest, p)
    path = run / "player" / f"{step}.json"
    # The exact visible request is immutable before inference. No receipt enters this path.
    frozen = dict(
        step=step,
        request=request.record(),
        digest=request.fingerprint(),
        wire=packet_digest(request, options),
        options=options,
        before=before,
        presented=now(),
        memories=[],
        role="player",
        purpose="silent input",
    )
    if policy is not None:
        frozen["context"] = p
    atomic(path, frozen)
    budget.reserve()
    start = time.monotonic()
    try:
        reply = provider.decide(request)
        action = validate(reply.action)
    except Exception as e:
        raw = getattr(provider, "raw", None)
        append(
            run / "calls.jsonl",
            **frozen,
            error=type(e).__name__,
            latency=time.monotonic() - start,
            **({"rejected": raw} if raw is not None else {}),
        )
        raise
    append(
        run / "calls.jsonl",
        **frozen,
        action=action,
        model=reply.model,
        usage=reply.usage,
        latency=time.monotonic() - start,
        modeled_delay=0,
        after=state(history + [(view, action)], interest, p),
    )
    return action


def manual(step, run, view, budget=None):
    print("Presented", step, run / "views" / (digest(view) + ".png"), flush=True)
    while True:
        print("Single chord, mark, pause or stop > ", end="", flush=True)
        if budget:
            require(select.select([sys.stdin], [], [], max(0, budget.remaining()))[0], "time_limit")
        raw = input().split()
        if raw[:1] == ["mark"]:
            require(len(raw) >= 3 and len(" ".join(raw)) < 500, "use mark LABEL STATEMENT")
            append(
                run / "investigator/operator.jsonl",
                run=run.name,
                step=step,
                label=checked_id(raw[1]),
                statement=" ".join(raw[2:]),
                view=digest(view),
            )
            continue
        if raw in (["stop"], ["pause"]):
            return {"kind": raw[0], "keys": []}
        return tap(*raw)


def assignment(parent, plan, run_id):
    retry = plan.get("retry_of")
    if retry is None:
        return run_id
    prior = read(parent / checked_id(retry) / "manifest.json")
    require(
        prior["run"] == retry
        and prior["exit"] == "quarantined"
        and prior["mode"] == plan["mode"]
        and prior["profile"] == plan["profile"]
        and prior.get("layout", "combined") == plan.get("layout", "combined")
        and prior.get("context") == plan.get("context")
        and prior.get("study") == plan.get("study")
        and prior["viewport"] == plan["viewport"],
        "not a matching failed trial",
    )
    return prior["assignment"]


def play(cfg, plan, guided=False, *, window=None):
    policy = player.checked_context(plan["context"])
    require(
        policy["layout"] == plan["layout"] and (not guided or policy == player.context()),
        "context differs from assignment",
    )
    require(
        cfg["campaign"] != resources.PILOT or window is not None,
        "use a registered pilot assignment",
    )
    if window:
        require(
            window.limits.decisions == plan["max_decisions"] and window.limits.builds == 1,
            "assignment budget mismatch",
        )
    require(
        cfg["campaign"] not in ("fixture-demo", "functional-v1")
        and plan["config"] == cfg
        and plan["mode"] == ("guided" if guided else "silent")
        and (guided or "study" not in plan)
        and 0 < plan["max_decisions"] <= cfg["guided_max_decisions" if guided else "max_decisions"],
        "plan differs from authorized run",
    )
    proof = mac.require_isolated(cfg)
    require(
        not git("status", "--porcelain", "--", "Tools/PlayerSimulator"), "commit simulator first"
    )
    campaign = safe(ROOT / checked_id(cfg["campaign"]))
    if not campaign.exists():
        new_dir(campaign)
    else:
        roster = rows(campaign / "roster.jsonl")
        require(
            roster
            and all(
                r["config"]["campaign"] == campaign.name and r["game"] == cfg["game"]
                for r in roster
            ),
            "foreign campaign",
        )
        require(
            all(r["isolation"] == proof["sha256"] for r in roster),
            "isolation changed, use a new campaign for the new proof",
        )
        require(
            {r["run"] for r in roster} == {r["run"] for r in rows(campaign / "outcomes.jsonl")},
            "prior run has no recorded exit",
        )
    run_id = ("guided-" if guided else "life-") + uid()
    manifest = dict(
        **plan,
        run=run_id,
        assignment=assignment(campaign, plan, run_id),
        parent=plan.get("retry_of"),
        game=cfg["game"],
        simulator=git("rev-parse", "HEAD"),
        config_digest=digest(canonical(cfg)),
        started=now(),
        clock="UTC, monotonic durations and separate engine ticks",
        privacy="local only",
        exposure="fresh",
        requested_seed=None,
        sampling=plan.get("sampling_seed", secrets.randbits(30)),
        isolation=proof["sha256"],
        evidence="guided" if guided else "live model",
        exit="incomplete",
    )
    append(campaign / "roster.jsonl", **manifest)
    run = mac.new_run(campaign, run_id)
    print("Assignment", run, flush=True)
    budget = Budget(cfg, run, window)
    atomic(run / "manifest.json", manifest)
    history = []
    try:
        budget.admit(guided)
        if not guided:
            manifest.update(server=local.verify_local(cfg), model_version=local.VERSION)
        dest = new_dir(ROOT / ("build-" + uid()))
        (descriptor,) = (
            build.create(cfg, dest, 1, deadline=window.until)
            if window
            else build.create(cfg, dest, 1)
        )
        manifest["build"] = descriptor
        atomic(run / "manifest.json", manifest, replace=True)
        budget.check()
        with mac.game(cfg, descriptor, run, plan["viewport"]) as (bridge, view):
            for step in range(1, plan["max_decisions"] + 1):
                budget.check()
                if guided:
                    action = manual(step, run, view, budget)
                else:
                    options = local.settings(manifest["sampling"] + step)
                    provider = local.LocalVision(cfg, options, min(90, budget.remaining()))
                    action = decide(
                        run,
                        step,
                        view,
                        history,
                        cfg["profiles"][plan["profile"]],
                        budget,
                        provider,
                        options,
                        layout=plan.get("layout", "combined"),
                        policy=plan.get("context"),
                    )
                if action["kind"] == "stop":
                    append(run / "decisions.jsonl", event="stop", step=step)
                    manifest["exit"] = "operator_stop" if guided else "voluntary_stop"
                    break
                try:
                    budget.check()
                except Refused as error:
                    if str(error) not in ("disk_limit", "time_limit"):
                        raise
                    # The response consumed a reservation, but no command was queued.
                    manifest["exit"] = str(error)
                    manifest["withheld"] = append(
                        run / "decisions.jsonl",
                        event="withheld",
                        step=step,
                        action=action,
                        reason=str(error),
                        view=digest(view),
                    )
                    break
                history.append((view, action))
                view = bridge.send(action)
                print(step, action, digest(view)[:10], flush=True)
            else:
                manifest["exit"] = "decision_limit"
    except BaseException as error:
        reason = str(error)
        manifest["exit"] = (
            reason if reason in ("disk_limit", "inference_limit", "time_limit") else "quarantined"
        )
        manifest["error"] = type(error).__name__
        raise
    finally:
        budget.end()
        receipts = rows(run / "investigator/receipts.jsonl")
        if receipts:
            first = receipts[0]["receipt"]
            manifest.update(realized_seed=first["seed"], starting_state=digest(canonical(first)))
        manifest.update(
            ended=now(),
            resources=dict(
                measured_bytes=usage(run),
                wall_seconds=time.monotonic() - budget.start,
                usd=0,
                calls=len(rows(run / "calls.jsonl")),
            ),
        )
        atomic(run / "manifest.json", manifest, replace=True)
        append(campaign / "outcomes.jsonl", run=run.name, exit=manifest["exit"])
    return run
