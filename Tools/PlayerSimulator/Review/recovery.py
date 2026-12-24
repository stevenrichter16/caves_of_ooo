"""Prospective Campaign 2 planning and read-only recovery. No enrollment or dispatch."""

import re
from copy import deepcopy

from campaign2 import store, viewer
from player_sim.replay import image
from player_sim.storage import Refused, canonical, digest, require, rows
from Review.life import recording, registration
from sixway.experiment import log

SAFETY = (
    "ownership",
    "isolation",
    "account",
    "permission",
    "allocation",
    "stop",
    "time",
    "storage",
    "spend",
    "pending",
    "continuity",
)
MATERIAL = {"campaign", "saves", "isolation", "authorization", "accounting", "delivery"}


def verification(work, name, changes, checks, *, difference=None):
    """Assess one preassigned item. True means current evidence passed, never permission to run."""
    item = work.get(name, {})
    mode = item.get("mode")
    changes = set(changes)
    material = sorted(changes & MATERIAL)
    failed = [k for k in SAFETY if checks.get(k) is not True]
    unclear = (
        name not in work
        or any(
            w.get("mode") not in ("controlled", "autonomous")
            or not w.get("arm")
            or not set(w.get("depends", ())) <= work.keys()
            or (w["mode"] == "controlled" and not w.get("match"))
            or (w["mode"] == "autonomous" and w.get("exact"))
            for w in work.values()
        )
        or not changes
        or changes - MATERIAL - {"outage", "phase", "routine"}
        or (
            difference is not None
            and (
                len(difference) != 2
                or difference[0] not in work
                or difference[1] not in ("cosmetic", "consequence")
            )
        )
    )
    if "outage" in changes:
        if item.get("bounded_503") is not True or checks.get("outage") is not True:
            failed.append("verified interruption")
        if checks.get("release") is not True:
            failed.append("approved release")
    quick = "outage" in changes and not (failed or unclear)
    if material:
        level, reason = "Comprehensive", "Changed " + ", ".join(material)
        required = ["full validation of " + ", ".join(material)]
    elif "routine" in changes or not quick:
        level = "Standard"
        reason = (
            "Routine simulator change"
            if "routine" in changes
            else "Same campaign, reuse unchanged checks"
            if changes == {"phase"}
            else "No proven unchanged, supported interruption"
        )
        required = ["affected tests", "short offline recovery", "changed boundary"]
    else:
        level, reason = "Quick", "Supported outage with unchanged approved release"
        required = ["reuse release", "bounded cooldown", "same account", "fresh no-key view"]

    affected, blocker = [name], None
    if unclear or failed:
        affected = list(work)
        blocker = "Clarify mode or scope" if unclear else "Failed or missing: " + ", ".join(failed)
    elif difference:
        source, kind = difference
        broken = kind == "consequence" or work[source].get("exact") is True
        impacted = {source} if broken else set()
        for _ in work:
            impacted.update(
                k for k, v in work.items() if impacted.intersection(v.get("depends", ()))
            )
        affected = [k for k in work if k in impacted]
        if name in affected:
            blocker = "Changed consequence" if kind == "consequence" else "Required pixels differ"
    if not blocker and level != "Quick" and checks.get("validated") != level:
        blocker = level + " validation outstanding"
    if mode == "controlled":
        required += list(item.get("match") or ()) + (["exact pixels"] if item.get("exact") else [])
    elif mode == "autonomous":
        required += ["intended view", "delivered input", "visible consequences"]
    return {
        "level": level,
        "reason": reason,
        "required": [*SAFETY, *required],
        "affected": affected,
        "blocker": blocker,
    }


def prepare(summary, work, changes, checks, *, embargo=None):
    """Extend a dry plan before collection. Freeze the result in the existing qualification."""
    require(summary["live"] is False and work, "offline plan required")
    return dict(
        summary,
        work=deepcopy(work),
        reports={"early": embargo or "exit", "formal": "join"},
        verification={name: verification(work, name, changes, checks) for name in work},
    )


def identity(book, item, name):
    return {
        "study": book.store.binding["study"],
        "life": name,
        "arm": item["arm"],
        "revision": book.store.enrollment["revision"],
    }


def recovery(
    book, run, roster, checks, *, watermark, changes, checkpoint=None, memory=None, difference=None
):
    """Read a fresh locked Book and a verified checkpoint reference, never a saved budget."""
    st = book.store
    st.validate()
    book = type(book)(st, clock=book.clock)
    plan, launch = registration(st, run)
    name, work = run.name, plan["work"]
    item = work[name]
    who = identity(book, item, name)
    limits = plan["limits"]
    usage = book.summary()
    stopped = store.stopped(st.home)
    exited = any(e["run"] == name for e in log(st, "exit")) or any(
        r["event"] == "exit" for r in rows(run / "launches.jsonl")
    )
    until = launch["until"]
    deadline = book.started["at"] + limits["seconds"]
    margin = limits["operation_seconds"]
    confirmed = []
    last = memory_ref = gap = None
    active = None
    continuous = True
    try:
        for card in recording(book, run, roster):
            if card["input"] is None:
                gap = card["status"]
                if gap == "fresh":
                    active = card["views"]
                continue
            last = card
            gap = None
            confirmed.append({"decision": last["decision"], "action": last["input"]})
        # There may be no subsequent packet to witness the last consequence.
        if last:
            (end,) = [
                r
                for r in rows(run / "decisions.jsonl")
                if r["batch"] == last["source"]["batch"] and r["event"] == "driver_completed"
            ]
            require(end["view"] == last["after"]["raw"] and not end["late"], "unbound result")
            image(run, end["view"])
            last["source"]["frame"] = end["view"]
    except (Refused, OSError, KeyError, ValueError, TypeError, IndexError):
        continuous = False
    attention = last and last["after"]
    context = last and {
        "previous": attention["previous"],
        "current": attention["presented"],
        "history": [c["action"] for c in confirmed[-8:]],
    }
    try:
        if memory is not None:
            public = memory.ready()
            require(
                context
                and memory.origin.life == digest(canonical(who))
                and memory.step == len(confirmed)
                and list(public.actions) == context["history"]
                and digest(public.current) == context["current"]
                and digest(public.previous) == context["previous"],
                "memory mismatch",
            )
            memory_ref = {
                "head": memory.head,
                "update": memory.records[-1]["previous"],
                "state": memory.records[-1]["state"],
            }
        require(not item.get("memory") or memory_ref, "missing memory")
    except (Refused, KeyError, TypeError, IndexError):
        continuous = False

    # An older save narrows the physical replay only. It never moves the ledger or memory head.
    point = checkpoint or launch.get("restore") or {}
    step = point.get("decision")
    valid = (
        point.get("verified") is True
        and point.get("identity") == who
        and isinstance(point.get("sha256"), str)
        and re.fullmatch("[a-f0-9]{64}", point.get("sha256", ""))
        and type(step) is int
        and (step == 0 or any(c["decision"] == step for c in confirmed))
    )
    replay = [c for c in confirmed if c["decision"] > step] if valid and continuous else None
    try:
        timely = (
            book.elapsed() + margin + limits["shutdown_seconds"] < limits["seconds"]
            and book.clock.ticks() + margin + 30 < until
        )
    except Refused:
        timely = False
    available = (
        usage["spent"] < usage["limit"]
        and book.known + limits["per_response_tokens"] <= limits["known_tokens"]
        and watermark == book.watermark()
    )
    current = {
        "stop": not stopped and not book.fault and not book.closure,
        "time": timely,
        "spend": available,
        "pending": book.pending is None,
        "continuity": continuous and (last is not None or gap == "fresh"),
        "outage": gap == "fresh",
    }
    proofs = checks | {k: ok and checks.get(k, True) is True for k, ok in current.items()}
    if active:
        changes = set(changes) | {"outage"}
    result = verification(work, name, changes, proofs, difference=difference)
    reason = result["blocker"]
    if gap == "fresh":
        gap = None
    if not reason and (exited or gap or not book.next or viewer.job_id(book.next) != name):
        reason = (
            "Game exited, live restoration unproven" if exited else gap or "No assigned position"
        )
    return dict(
        **who,
        mode=item["mode"],
        decision=last and last["decision"],
        settled=confirmed[-1] if confirmed else None,
        source=last and last["source"],
        spending_head=book.log.head,
        views=last and last["views"],
        context=context,
        attention=attention,
        memory=memory_ref,
        fresh_views=active,
        last_spent=next(reversed(book.attempts), None),
        checkpoint=point["sha256"] if valid else None,
        checkpoint_decision=step if valid else None,
        replay=replay,
        replay_length=len(replay) if replay is not None else None,
        automatic_restore=False,
        exited=exited,
        usage=usage,
        pending=book.pending,
        stopped=stopped,
        grant_deadline=deadline,
        life_deadline=until,
        verification=result,
        next_position=None if reason else book.next.id,
        withheld=reason,
        live=False,
    )
