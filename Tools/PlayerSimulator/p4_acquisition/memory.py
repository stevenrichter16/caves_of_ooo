"""Assertion identities, one prevalidated transaction and existing ranking policy."""

from copy import deepcopy

from campaign2.cognition import memory as m
from phase4 import contract as base
from phase4 import retrieval, review
from phase4.memory import COMMON
from phase4.memory import State as PreviousState
from player_sim.storage import digest, require

from . import evidence

# Snapshot the two legacy exclusion sets separately. Neither gates perceived claims.
INDEX_STOP = frozenset(COMMON)
ALIAS_STOP = frozenset(COMMON)


def assess(state, edits, pair, replay=None):
    """Check *all* references and preconditions before any evidence work or allocation."""
    ids = retrieval.positions(state)
    touched = set()
    for row in edits:
        slot = row["slot"]
        if slot == 0:
            require(row["op"] == "learn", "invalid addition")
            continue
        require(
            1 <= slot <= len(ids) and slot not in touched, "missing or duplicate slot"
        )
        touched.add(slot)
        prior = state.beliefs[ids[slot - 1]]
        if row.get("conflict") == "failed prediction":
            require(
                prior["basis"] == "prediction"
                and row["source"] == "after"
                and m.BANDS.index(row["confidence"])
                < m.BANDS.index(prior["confidence"]),
                "not a weakened prediction",
            )
    if replay is not None:
        require(len(replay) == len(edits), "missing disposition")
    results = []
    for i, row in enumerate(edits):
        saved = None if replay is None else replay[i]["proof"]
        if replay is not None:
            require(
                saved is None if row["op"] == "use" else type(saved) is dict,
                "missing or misplaced receipt",
            )
        proof, reason = evidence.substantiate(row, pair, saved=saved)
        results.append({"id": None, "proof": proof, "reason": reason})
    blocked = bool(touched) and any(r["reason"] for r in results)
    next_id = state.next_belief
    for row, result in zip(edits, results, strict=True):
        if blocked and not result["reason"]:
            result["reason"] = "dependent batch"
        if result["reason"]:
            continue
        if row["slot"]:
            result["id"] = ids[row["slot"] - 1]
        else:
            result["id"] = next_id
            next_id += 1
    if replay is not None:
        require(m.sha(results) == m.sha(replay), "altered disposition")
    return results


def revision(edit, prior, proof, pair, step):
    at = dict(proof, step=step, before=digest(pair[0]), after=digest(pair[1]))
    fields = ("basis", "proposition", "scope", "competing")
    changed = not prior or any(edit[k] != prior[k] for k in fields)
    # Keep the full earlier history in the immutable journal. Rank only
    # endorsements of the current assertion, including after A -> B -> A.
    past = {} if changed else prior
    number = (prior["version"] if prior else 0) + int(changed)
    conflict = edit["conflict"]
    contrary = conflict != "none"
    support = not contrary and edit["source"] != "prior"
    entry = dict(
        step=step,
        version=number,
        assertion=edit["proposition"],
        at=at,
        **{
            k: edit[k]
            for k in ("basis", "scope", "confidence", "competing", "conflict")
        },
    )
    return dict(
        **{k: edit[k] for k in (*fields, "confidence")},
        version=number,
        created=prior["created"] if prior else step,
        speculative=edit["basis"] != "statement",
        origin=past.get("origin", {"basis": edit["basis"], "step": step}),
        first=past.get("first", at),
        latest=at,
        first_support=past.get("first_support") or (at if support else None),
        last_support=at if support else past.get("last_support"),
        contradiction=conflict if contrary else past.get("contradiction"),
        contrary=at if contrary else past.get("contrary"),
        revisions=[*past.get("revisions", ()), entry][-4:],
        last_use=step,
        used_at=past.get("used_at"),
        uses=past.get("uses", 0),
        terms=sorted(
            m.vocabulary(edit["proposition"] + " " + edit["competing"]) - ALIAS_STOP
        ),
    )


class State(PreviousState):
    def apply(self, packet, pair, n):
        """Only called on a copy by the life intent builder."""
        proofs = []
        for edit, result in zip(packet["edits"], packet["results"], strict=True):
            ref = result["id"]
            if ref is None:
                continue
            if edit["slot"] == 0:
                require(
                    ref == self.next_belief and ref not in self.beliefs, "reused id"
                )
                self.next_belief += 1
            else:
                require(ref in self.beliefs, "missing current claim")
            prior = self.beliefs.get(ref)
            if edit["op"] == "use":
                prior["uses"] += 1
                prior["last_use"] = prior["used_at"] = n
                continue
            self.beliefs[ref] = revision(
                edit, prior, deepcopy(result["proof"]), pair, n
            )
            proofs.append(result["proof"])
        while len(self.beliefs) > self.limits.active:
            m.trim(self.beliefs, self.limits.active)
        if type(self.limits) is retrieval.Config:
            self.selection = retrieval.freeze(self, n, {"proofs": proofs}, INDEX_STOP)
        # Fail before committing an unusable projection.
        base.recall(self)


def snapshot(life):
    """For post-play review only. Use counts are updater marks, never causal labels."""
    out = review.snapshot(life)
    out["assertions"] = [
        {
            "id": i,
            "version": b["version"],
            "since": b["origin"]["step"],
            "uses": b["uses"],
            "since_id": b["created"],
            "used_at": b["used_at"],
        }
        for i, b in life.state.beliefs.items()
    ]
    out["settled"] = life.records[-2]["after"] if life.records else None
    out["settled_at"] = (
        life.records[-2]["updates"]["settled_at"] if life.records else None
    )
    out["choice"] = digest(life.ready().current)
    out["choice_at"] = life.at
    return out
