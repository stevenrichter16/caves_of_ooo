"""Read-only, post-collection measures. No evidence labels enter either model role."""

from player_sim.storage import require

from . import retrieval
from .memory import COMMON


def snapshot(life):
    """Record a frozen opportunity, including empty and unusable cues, before the choice."""
    life.ready()
    s = life.state
    recent = sorted(s.beliefs, key=lambda i: retrieval.recent(s.beliefs[i], i), reverse=True)[
        : s.limits.recall
    ]
    shown = retrieval.positions(s)
    contextual = getattr(s.limits, "policy", None) == "context"
    cue = s.selection.cue if contextual and s.selection else ()
    candidates = []
    if cue:
        ranking = retrieval.rank(s, life.step, cue, COMMON)
        candidates = [
            r["id"]
            for r in ranking
            if (r["direct"] or r["evidence"]) and s.beliefs[r["id"]]["origin"]["step"] < life.step
        ]
    reason = (
        "recency policy"
        if not contextual
        else "empty cue"
        if not cue
        else "no earlier match"
        if not candidates
        else "same order"
        if recent == shown
        else "reordered"
        if set(recent) == set(shown)
        else "changed membership"
    )
    return {
        "head": life.head,
        "decision": life.step + 1,
        "active": sorted(s.beliefs),
        "last_learned": s.next_belief - 1,
        "shown": shown,
        "recency": recent,
        "same_as_recency": recent == shown,
        "reason": reason,
        "cue_terms": len(cue),
        "matched_older": candidates,
    }


def grade(row, *, relevant, irrelevant):
    """Join sealed labels only. Unknown is neither irrelevant nor evidence of neglect."""
    active = set(row["active"])
    shown = set(row["shown"])
    relevant, irrelevant = set(relevant), set(irrelevant)
    require(
        not relevant & irrelevant
        and irrelevant <= active
        and shown <= active
        and all(type(i) is int and 1 <= i <= row["last_learned"] for i in relevant | irrelevant),
        "inconsistent relevance review",
    )
    return {
        "unavailable": sorted(relevant - active),
        "missed": sorted((relevant & active) - shown),
        "supplied_relevant": sorted(relevant & shown),
        "supplied_irrelevant": sorted(irrelevant & shown),
        "supplied_ungraded": sorted(shown - relevant - irrelevant),
    }
