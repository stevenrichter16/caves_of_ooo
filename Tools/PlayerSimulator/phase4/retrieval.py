"""A bounded, one-turn index. No images, OCR, prompts, evaluator or world interface."""

from dataclasses import dataclass

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from player_sim.storage import require

MAX_STORED = 64
MAX_RECALLED = 8
MAX_BYTES = 4096


@dataclass(frozen=True)
class Config:
    active: int = 8
    recall: int = 3
    policy: str = "recency"
    version: int = 2

    def __post_init__(self):
        require(
            type(self.version) is int
            and self.version == 2
            and type(self.active) is int
            and type(self.recall) is int
            and 1 <= self.recall <= min(self.active, MAX_RECALLED)
            and self.active <= MAX_STORED
            and self.policy in ("recency", "context"),
            "invalid retrieval configuration",
        )


ARMS = {
    "A": Config(),
    "B": Config(32),
    "C": Config(8, 3, "context"),
    "D": Config(32, 3, "context"),
    "E": Config(32, 6, "context"),
}


def normalize(limits):
    require(type(limits) in (Config, m.Limits), "unknown configuration")
    # Preserve the original header, journal, schema, ranking and wire for A.
    if type(limits) is Config and limits == Config():
        return m.Limits()
    return limits


@dataclass(frozen=True)
class Selection:
    step: int
    cue: tuple[str, ...]
    slots: tuple[int, ...]


def recent(row, index):
    return row["last_use"], row["latest"]["step"], index


def positions(state):
    if type(state.limits) is Config:
        if state.selection is None:
            require(not state.beliefs, "missing selection")
            return []
        return list(state.selection.slots)
    return sorted(state.beliefs, key=lambda i: recent(state.beliefs[i], i), reverse=True)[
        : state.limits.recall
    ]


def words(text, common):
    return {w for w in m.vocabulary(text) - common if len(w) >= 3 and w.isalpha()}


def rank(state, step, cue, common):
    """Return inspectable private scores. Bonuses only resolve a perceived association."""
    ranked = []
    for i, b in state.beliefs.items():
        age = step - b["last_use"]
        points = {"recency": 3 if age == 0 else 2 if age <= 2 else 1 if age <= 8 else 0}
        direct = evidence = set()
        if cue and state.limits.policy == "context":
            direct = set(cue) & words(b["proposition"], common)
            # A link is an actual phrase this player cited in support of this assertion.
            # No synonyms, invented related subjects or traversal into forgotten notes.
            related = [
                r["at"]
                for r in b["revisions"]
                if r["assertion"] == b["proposition"] and r["conflict"] == "none"
            ]
            evidence = (
                set(cue) & words(" ".join(r.get("quote", "") for r in related), common)
            ) - direct
            if direct or evidence:
                repeat = len({r["image"] for r in related if r.get("image")})
                points.update(
                    overlap=6 if direct else 0,
                    association=4 if evidence and not direct else 0,
                    use=min(2, b["uses"]),
                    support=max(0, min(2, repeat - 1)),
                    consequence=int(b["basis"] == "observation"),
                    confidence={"high": 1, "medium": 1, "low": 0, "unknown": -1}[b["confidence"]],
                    conflict=-2 if b["contradiction"] else 0,
                )
        ranked.append(
            {
                "id": i,
                "direct": sorted(direct),
                "evidence": sorted(evidence),
                "points": points,
                "score": sum(points.values()),
            }
        )
    return sorted(
        ranked, key=lambda r: (r["score"], *recent(state.beliefs[r["id"]], r["id"])), reverse=True
    )


def freeze(state, step, packet, common):
    # Only exact after-phrases actually proposed by the updater and accepted in this
    # batch. Prior guesses, the earlier view, blank turns and ignored text give no cue.
    cue = ()
    if state.limits.policy == "context":
        phrases = [p["quote"] for p in packet["proofs"] if p and p["source"] == "after"]
        cue = tuple(sorted(words(" ".join(phrases), common)))
    top = rank(state, step, cue, common)[: state.limits.recall]
    return Selection(step, cue, tuple(r["id"] for r in top))


def project(state, policy, drop):
    """Only the public fields of already chosen slots. A deletion never causes backfill."""
    hidden = None if drop is None else ("belief", drop)
    if type(state.limits) is m.Limits:
        return selector.project(state, policy, hidden)
    masked = selector.mask(state, hidden)
    fields = (
        "proposition",
        "basis",
        "scope",
        "confidence",
        "competing",
        "speculative",
        "contradiction",
    )
    items = [
        {field: state.beliefs[i][field] for field in fields}
        for i in positions(state)
        if ("belief", i) not in masked
    ]
    return {"recollections": items} if items else {}
