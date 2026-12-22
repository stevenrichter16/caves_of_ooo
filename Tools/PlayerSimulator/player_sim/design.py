"""Prospective assignments. This module never imports a game, frame or model client session."""

import random
from dataclasses import asdict

from . import local, player, resources
from .storage import BASE, ROOT, canonical, checked_id, digest, read, require

PLAN = BASE / "plans/pilot-v15.json"
STUDY = ROOT / "study-v15"
GROUPS = ("g01", "g02", "g03", "g04", "g05")
DISPLAYS = ("normal", "cue", "fixed", "hidden", "ambient", "refresh")
ARMS = {
    "g01": [("normal", k, p) for p in (True, False) for k in (8, 1, 0)],
    "g02": [("normal", 8, True), ("cue", 8, True)],
    "g03": [(a, 8, True) for a in ("normal", "fixed", "hidden", "ambient")],
    "g04": [("normal", 8, True), ("refresh", 8, True)],
    "g05": [("normal", 8, True)],
}
# Each contrast changes exactly one factor. Across the rain controls, compare to fixed.
CONTRASTS = {
    "g01": ["ab", "ac", "bc", "de", "df", "ef", "ad", "be", "cf"],
    "g02": ["ab"],
    "g03": ["ab", "bc", "bd"],
    "g04": ["ab"],
    "g05": [],
}


def assignments(plan, group):
    require(group in GROUPS, "unknown diagnostic group")
    trials = []
    for origin in plan["origin_sets"][group]:
        checked_id(origin)
        roles = ("choice", "probe") if group in ("g03", "g05") else ("choice",)
        for role in roles:
            seeds = plan["seeds"][group]
            for index, seed in enumerate(seeds[:1] if role == "probe" else seeds):
                pair = f"{group}-{origin}-{role[0]}{index + 1}"
                for i, (display, history, previous) in enumerate(ARMS[group]):
                    arm = chr(97 + i)
                    trials.append(
                        dict(
                            id=pair + arm,
                            group=group,
                            pair=pair,
                            arm=arm,
                            origin=origin,
                            role=role,
                            display=display,
                            profile="livelihood" if origin in plan["livelihood"] else "curious",
                            viewport=[1024, 640]
                            if origin in plan["narrow_viewport"]
                            else [1280, 800],
                            context=player.context(history=history, previous=previous),
                            options=local.settings(seed + (10000 if role == "probe" else 0)),
                        )
                    )
    order = random.Random(f"{plan['order_seed']}/{group}")
    order.shuffle(trials)
    return trials


def factors(cfg):
    rows = []
    for profile in cfg["profiles"]:
        for size in player.VIEWPORTS:
            rows.append(
                dict(
                    profile=profile,
                    interest=cfg["profiles"][profile],
                    viewport=list(size),
                    context=player.context(),
                    presentation="normal",
                    sampling=local.settings(1),
                )
            )
    contrasts = {}
    for a, b in ((0, 1), (2, 3), (0, 2), (1, 3)):
        difference = [k for k in rows[a] if rows[a][k] != rows[b][k]]
        require(
            difference == (["viewport"] if b - a == 1 else ["profile", "interest"]),
            "confounded pair",
        )
        contrasts[f"{a}-{b}"] = difference
    return dict(rows=rows, differences=contrasts)


def allocation(plan, group):
    require(group in plan["limits"], "unknown assignment")
    return resources.Allocation(*plan["limits"][group])


def expand(cfg, plan):
    require(
        plan == read(PLAN)
        and cfg["campaign"] == plan["name"] == resources.PILOT
        and plan["request_version"] == 1
        and plan["schema"] == 1
        and plan["model"] == cfg["model"] == local.MODEL
        and plan["digest"] == local.VERSION
        and plan["context_tokens"] == local.CONTEXT
        and plan["output_tokens"] == local.settings(0)["num_predict"]
        and plan["temperature"] == local.settings(0)["temperature"]
        and plan["comparison_model"] is None,
        "unregistered pilot",
    )
    groups = []
    ids = set()
    for group in plan["limits"]:
        lim = allocation(plan, group)
        row = dict(id=group, limits=asdict(lim), destination=str(STUDY / group))
        if group in GROUPS:
            trials = assignments(plan, group)
            require(len(trials) == lim.calls == lim.decisions, "assignment size differs")
            for trial in trials:
                require(trial["id"] not in ids, "duplicate assignment")
                ids.add(trial["id"])
            row.update(
                members=trials,
                comparisons=CONTRASTS[group],
                world="pre-action evidence only",
                acceleration="none",
                timing="stateless, no imposed reply delay",
            )
        else:
            auto = group in ("a01", "a02")
            row.update(
                world="ordinary generation, realized seed recorded at run time",
                context=player.context(),
                viewport=[1280, 800],
                profile="curious",
                mode="silent"
                if auto
                else "scripted"
                if group != "r02"
                else "guided and one independent choice",
                sampling_base=plan["seeds"].get(group, [None])[0],
                presentation="normal",
                timing="live"
                if group != "r01"
                else "registered timed and presentation diagnostics",
            )
            if group == "c01":
                row.update(destination=str(ROOT / "iso-<fresh-id>"), sequence="ABABA")
                require(lim == resources.ISOLATION, "wrong isolation allowance")
            if auto:
                row.update(destination=str(ROOT / resources.PILOT / "life-<fresh-id>"))
        groups.append(row)
    maximum = resources.forecast(cfg, [allocation(plan, g) for g in plan["limits"]])
    return dict(
        plan=plan,
        sha256=digest(canonical(plan)),
        config=digest(canonical(cfg)),
        game=cfg["game"],
        split="development",
        groups=groups,
        factors=factors(cfg),
        maximum=maximum,
        order="within group, deterministic independent shuffle",
        world_sampling="no seed override",
        status="registered design only",
    )
