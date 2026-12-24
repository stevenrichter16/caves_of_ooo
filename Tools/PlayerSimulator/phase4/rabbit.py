"""Private visit controls and two explicitly hypothetical Focus refresh policies."""

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from campaign2.cognition.cases import Visit, contrast
from player_sim.controls import tap
from player_sim.storage import require

from . import contract
from .fixtures import note, recorded, start, step

PAUSE = {"kind": "pause", "keys": []}


def branches():
    intact = {"after": 3, "rack": 0, "visit": False}
    return (
        Visit("timely", "delivered", demand=False, after=3, rack=0),
        Visit("held", "kept"),
        Visit("signed", "promised"),
        Visit("blocked", "none", reached=False, next_round="cleared", **intact),
        Visit("cleared", "none", tick=2),
        Visit("absent", "none", worker=False, **intact),
        Visit("no job", "none", job=False, **intact),
        Visit("no demand", "none", demand=False, **intact),
        Visit("no market", "none", worker=False, market=False, job=False, **intact),
        Visit("too late", "too late"),
        Visit("away", "none", seen=False),
        Visit("young", "none", eligible=False, after=3, rack=0),
    )


def presentation(visit, *, refresh, clue=False):
    """Only invented visible readings. No actual held-open Focus result is available."""
    count = "Three rabbits" if visit.after == 3 else "Two rabbits"
    order = {
        "delivered": "Delivery paid",
        "promised": "Order signed",
        "kept": "One serving",
        "too late": "Order signed",
        "none": "At the pen",
    }[visit.order]
    held = (count if refresh else "Three rabbits") if visit.seen else "A road"
    return order, held, count, "Empty rack" if not visit.rack else "One portion", clue


def exposure(alias, visible, *, later=False):
    """Synthetic replies use only visible alternatives. No Visit or cause enters this function."""
    order, held, count, rack, clue = visible
    p = start(alias, m.render("A pen"))
    trace = []

    def show(action, frame, *edits):
        select, update = step(p, action, frame, *edits)
        trace.append((select.fingerprint(), update.fingerprint()))

    show(
        tap("Enter"),
        m.render("Three rabbits"),
        note("Three rabbits", basis="observation", confidence="low"),
    )
    prediction = []
    if order in ("Order signed", "Delivery paid"):
        prediction = [
            note(
                order,
                op="revise",
                slot=1,
                basis="prediction",
                confidence="low",
                proposition=("A signed order" if order == "Order signed" else "Delivery")
                + " might keep three rabbits",
                competing="unknown",
            )
        ]
    show(tap("Enter"), m.render(order), *prediction)
    show(PAUSE, m.render(held))
    open_request = contract.decision(p.life).fingerprint()
    show(tap("Escape"), m.render("A path"))
    changes = []
    if prediction and count == "Two rabbits":
        changes.append(
            note(
                count,
                op="revise",
                slot=1,
                basis="inference",
                confidence="unknown",
                conflict="failed prediction",
                proposition="A signed order may not keep three rabbits",
                competing="I might be too late",
            )
        )
    elif clue:
        changes.append(
            note(
                "Blocked path",
                op="revise",
                slot=1,
                basis="inference",
                confidence="low",
                proposition="A blocked path might keep three rabbits",
                competing="unknown",
            )
        )
    elif count == "Two rabbits":
        changes.append(
            note(
                count,
                op="revise",
                slot=1,
                basis="observation",
                confidence="low",
                conflict="exception",
            )
        )
    elif prediction:
        changes.append(
            note(
                count,
                op="revise",
                slot=1,
                basis="inference",
                confidence="low",
                proposition="Delivery might keep three rabbits",
                competing="It might be something different",
            )
        )
    show(tap("Enter"), m.render(count, *(["Blocked path"] if clue else [])), *changes)
    req = contract.decision(p.life)
    next_action = selector.select(req, recorded(req, PAUSE))
    selected = p.life.state.beliefs[1]
    show(next_action, m.render(rack))
    result = {
        "open": open_request,
        "reopened": req.fingerprint(),
        "pair": req.record()["views"],
        "next_input": next_action,
        "belief": selected["proposition"],
        "confidence": selected["confidence"],
        "contradiction": selected["contradiction"],
        "trace": m.sha(trace),
        "final": contract.decision(p.life).fingerprint(),
    }
    if later:
        show(PAUSE, m.render("Another day", "Open path"))
        show(
            tap("Enter"),
            m.render("Two rabbits"),
            note(
                "Two rabbits",
                op="revise",
                slot=1,
                basis="inference",
                confidence="low",
                proposition="The path might matter",
                competing="It might be the time",
            ),
        )
        show(PAUSE, m.render("One portion"))
        result["later"] = {
            "belief": p.life.state.beliefs[1]["proposition"],
            "selector": contract.decision(p.life).fingerprint(),
            "head": p.life.head,
        }
    return result


def report():
    visits = branches()
    give, hold, sign = visits[:3]
    require(
        contrast(give, hold)
        and contrast(give, sign)
        and not any(contrast(give, b) for b in visits[3:]),
        "ineligible comparison",
    )
    rows = {}
    for i, visit in enumerate(visits):
        status = visit.check()
        if visit.name == "no demand":
            status = "no demand"
        seen = [
            exposure([i, refresh], presentation(visit, refresh=refresh))
            for refresh in (False, True)
        ]
        stale, fresh = seen
        require(stale["reopened"] == fresh["reopened"], "cause after matched reopening")
        rows[visit.name] = {
            "status": status,
            "count": visit.after,
            "rack": visit.rack,
            "on_screen": visit.seen,
            "held_changes": stale["open"] != fresh["open"],
            "stale": stale,
            "refreshed": fresh,
        }
    same = ["blocked", "absent", "no job", "no demand", "no market", "young"]
    for condition in ("stale", "refreshed"):
        require(len({m.sha(rows[key][condition]) for key in same}) == 1, "private cause leak")
    base = rows["blocked"]["refreshed"]
    other = exposure("one clue", presentation(visits[3], refresh=True, clue=True), later=True)
    require(
        other["pair"][0] == base["pair"][0]
        and other["pair"][1] != base["pair"][1]
        and other["open"] == base["open"]
        and other["reopened"] != base["reopened"],
        "failed clue contrast",
    )
    return {
        "branches": rows,
        "equal_visible": same,
        "distinct_player_payloads": 1,
        "clue": {
            "before": base["belief"],
            "after": other["belief"],
            "changed_choice": base["next_input"] != other["next_input"],
        },
        "later": other["later"],
        "actual_focus_refresh": None,
        "live_contrast": False,
        "evidence": "synthetic Focus fixtures",
    }
