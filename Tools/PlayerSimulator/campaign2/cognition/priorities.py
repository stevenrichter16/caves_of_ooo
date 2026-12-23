"""Player-owned options, bounded agendas and a single active trait for fixtures."""

from dataclasses import dataclass

from player_sim.storage import require

from .memory import BANDS, evidence, exact, grounded, number, trim, vocabulary

PROFILES = ("Explorer", "Optimizer", "Casual story player", "Experimenter")
VALUES = {
    "Curiosity": (9, 6, 5, 10),
    "Reading patience": (7, 8, 3, 6),
    "Risk tolerance": (7, 3, 4, 9),
    "Efficiency": (3, 10, 4, 5),
    "NPC attachment": (7, 3, 9, 5),
    "Ambiguity tolerance": (9, 5, 3, 10),
    "Progression": (5, 10, 7, 6),
    "Experimentation": (8, 6, 3, 10),
}
ACTIVE = "Reading patience"
EXTRA = (
    "familiarity",
    "loss tolerance",
    "persistence",
    "planning horizon",
    "preference for guidance",
    "collecting",
    "combat comfort",
    "revisiting",
)
STATUS = {
    **{k: "wired separately" if k == ACTIVE else "inactive" for k in VALUES},
    **{k: "inactive" for k in EXTRA},
    "attention": "separate pixel policy",
}
PREVIOUS = {
    "newcomer": "I have little experience with games like this.",
    "mixed": "Past games sometimes rewarded me for trying things in different ways.",
    "mistaken": "I tend to expect similar-looking objects to behave alike. I could be wrong.",
}
REASONS = (
    "uncertain",
    "cost",
    "risk",
    "another priority",
    "lost sight",
    "enough",
    "not interested",
    "no opportunity",
)
LEVELS = ("unknown", "low", "medium", "high")


@dataclass(frozen=True)
class Disposition:
    patience: int | None = None
    experience: str | None = None

    def __post_init__(self):
        require(
            self.patience is None or (type(self.patience) is int and 1 <= self.patience <= 10),
            "trait scale",
        )
        require(self.experience is None or self.experience in PREVIOUS, "invalid experience")

    @classmethod
    def profile(cls, name):
        require(name is None or name in PROFILES, "unknown profile")
        return cls() if name is None else cls(VALUES[ACTIVE][PROFILES.index(name)])

    def public(self):
        out = []
        if self.patience is not None:
            out.append(
                f"My patience for reading in games is {self.patience} on a scale from 1 (little) to 10 (a lot)."
            )
        if self.experience:
            out.append(PREVIOUS[self.experience])
        return out


def change_option(state, entry, pair, n):
    ref = number(entry["ref"])
    op = entry["op"]
    if op == "notice":
        exact(entry, "op ref evidence option need expectation confidence effort risk related")
        require(ref == state.next_option, "option already used")
        related = entry["related"]
        require(
            type(related) is list
            and len(related) <= 2
            and all(number(i) in state.beliefs for i in related),
            "missing belief",
        )
        require(
            all(entry[k] in LEVELS for k in ("effort", "risk"))
            and entry["confidence"] in BANDS[:2],
            "unsupported certainty",
        )
        witness = evidence(entry["evidence"], *pair, n)
        terms = vocabulary(witness["quote"])
        for i in related:
            terms.update(state.beliefs[i]["terms"])
        # An actual visible referent is required. A proposal is the player's own
        # possible use of it, never an investigator's list of valid commands.
        title = grounded(entry["option"], terms)
        require(vocabulary(title).intersection(vocabulary(witness["quote"])), "unseen option")
        state.options[ref] = dict(
            option=title,
            need=grounded(entry["need"], terms),
            expectation=grounded(entry["expectation"], terms),
            confidence=entry["confidence"],
            effort=entry["effort"],
            risk=entry["risk"],
            origin=witness,
            latest=witness,
            last_use=n,
            related=list(related),
            disposition="noticed",
            reason=None,
            terms=sorted(terms),
        )
        state.next_option += 1
        # Preserve active goals. Displace the least recently used non-goal.
        if len(state.options) > state.limits.options:
            candidates = {k: o for k, o in state.options.items() if k not in state.goals}
            victim = trim(candidates, len(candidates) - 1)
            require(victim != ref, "no capacity for option")
            del state.options[victim]
        return
    require(ref in state.options, "unseen or forgotten option")
    option = state.options[ref]
    if op in ("pursue", "return", "inspect"):
        exact(entry, "op ref")
        if op != "inspect":
            require(
                ref not in state.goals and len(state.goals) < state.limits.goals, "too many goals"
            )
            require(
                (op == "return" and option["disposition"] == "postpone")
                or (op == "pursue" and option["disposition"] in ("noticed", "inspect")),
                "invalid goal transition",
            )
            state.goals[ref] = dict(since=n, origin=option["origin"], need=option["need"])
        else:
            require(
                ref not in state.goals and option["disposition"] in ("noticed", "inspect"),
                "not browsable",
            )
        option.update(disposition=op, last_use=n, reason=None)
        return
    exact(entry, "op ref reason")
    require(
        op in ("postpone", "abandon", "reject") and entry["reason"] in REASONS, "goal disposition"
    )
    if op == "reject":
        require(
            ref not in state.goals and option["disposition"] in ("noticed", "inspect"),
            "not a new option",
        )
    else:
        require(ref in state.goals, "not an active goal")
        del state.goals[ref]
    option.update(disposition=op, reason=entry["reason"], last_use=n)
