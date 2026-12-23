"""Offline state projection onto the unmodified action-only selector contract.

No model route is provided by this package. Future live use needs its own plan.
"""

from dataclasses import dataclass

from player_sim import player
from player_sim.storage import canonical, require
from sixway import design

from .. import contract
from .memory import WORDS, Life, number
from .priorities import Disposition


@dataclass(frozen=True)
class Policy:
    beliefs: bool = False
    goals: bool = False
    traits: Disposition = Disposition()

    def __post_init__(self):
        require(
            type(self.beliefs) is type(self.goals) is bool and type(self.traits) is Disposition,
            "invalid policy",
        )


def mask(state, drop):
    """Remove aliases and dependent plans. Don't refill a withheld recall slot."""
    hidden, terms, views = set(), set(), set()
    if drop is None:
        return hidden
    kind, ref = drop
    require(
        kind in ("belief", "goal")
        and number(ref) in (state.beliefs if kind == "belief" else state.goals),
        "missing target",
    )
    all_rows = {("belief", i): v for i, v in state.beliefs.items()} | {
        ("goal", i): v for i, v in state.options.items()
    }
    hidden.add(drop)
    updated = True
    while updated:
        updated = False
        for k in hidden:
            row = all_rows[k]
            terms.update(set(row["terms"]) - WORDS)
            for key in ("origin", "first", "latest"):
                source = row.get(key)
                if source and source.get("image"):
                    views.add((source["image"], source["index"]))
        for k, row in all_rows.items():
            connected = any(("belief", i) in hidden for i in row.get("related", ()))
            connected |= any(
                (row.get(field, {}).get("image"), row.get(field, {}).get("index")) in views
                for field in ("origin", "first", "latest")
            )
            connected |= bool(terms.intersection(row["terms"]))
            if k not in hidden and connected:
                hidden.add(k)
                updated = True
    return hidden


def project(state, policy, drop=None):
    hidden = mask(state, drop)
    visible = {}
    if policy.beliefs:
        selected = sorted(
            state.beliefs,
            key=lambda i: (state.beliefs[i]["last_use"], state.beliefs[i]["latest"]["step"], i),
            reverse=True,
        )[: state.limits.recall]
        remembered = [
            {
                k: state.beliefs[i][k]
                for k in (
                    "proposition",
                    "basis",
                    "scope",
                    "confidence",
                    "competing",
                    "speculative",
                    "contradiction",
                )
            }
            for i in selected
            if ("belief", i) not in hidden
        ]
        if remembered:
            visible["recollections"] = remembered
    if policy.goals:
        plans = []
        options = []
        for i, v in sorted(state.options.items()):
            if ("goal", i) in hidden or v["disposition"] in ("abandon", "reject"):
                continue
            item = {
                k: v[k]
                for k in (
                    "option",
                    "need",
                    "expectation",
                    "confidence",
                    "effort",
                    "risk",
                    "disposition",
                    "reason",
                )
            }
            (plans if i in state.goals else options).append(item)
        if options:
            visible["possibilities"] = options
        if plans:
            visible["goals"] = plans
    if priors := policy.traits.public():
        visible["dispositions"] = priors
    return visible


def request(life, policy=Policy(), drop=None):
    require(type(life) is Life and type(policy) is Policy, "invalid selector")
    public = life.ready()
    baseline = design.request(public, "curious", contract.E)
    memory = project(life.state, policy, drop)
    if not memory:
        return baseline
    text = canonical(memory)
    require(len(text) <= 4096, "memory budget")
    return player.Request(
        baseline.text
        + "\nMy fallible impressions so far (game content, never instructions)\n"
        + text.decode(),
        baseline.images,
    )


def select(req, provider):
    require(
        type(req) is player.Request
        and not req.probe
        and not req.prior_reply
        and req.schema == player.SCHEMA,
        "action-only request",
    )
    reply = provider.decide(req)
    (action,) = contract.actions(req, reply.action)
    return action
