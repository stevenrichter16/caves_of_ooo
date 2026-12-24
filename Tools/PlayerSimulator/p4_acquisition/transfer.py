"""Investigator-only transfer qualification. No live controller or role instructions."""

import re
from dataclasses import dataclass

from PIL import Image

from campaign2.cognition import memory as m
from campaign2.cognition import selector
from phase4 import comparison, contract, retrieval
from player_sim.controls import tap, validate
from player_sim.storage import digest, require

ITEM = "FrostTonic"
WINDOW = 16
RESERVE = 2


def panel(view):
    """Registered full-size ledger tab borders. Unknown layouts fail closed."""
    image = Image.frombytes("RGB", m.VIEW, m.rgb(view))
    active = []
    for i in range(7):
        samples = [
            image.getpixel((24 + 176 * i + dx, y))
            for dx in (0, 167)
            for y in (76, 94, 115)
        ]
        if all(r > 165 and g > 155 and b < 40 for r, g, b in samples):
            active.append(i)
        elif not all(r < 60 and 75 < g < 130 and 45 < b < 90 for r, g, b in samples):
            return None
    return "Equipment" if active == [0] else "Inventory" if active == [1] else None


@dataclass(frozen=True)
class Page:
    image: bytes
    ui: str
    active: str
    cursor: int | None = None
    selected: tuple[str, str] | None = None  # blueprint and unique stack identity
    popup: tuple[str, str] | None = None
    shortcut: str | None = None


@dataclass(frozen=True)
class Route:
    target: tuple[str, str]
    keys: tuple[str, ...]


def menu(take, target):
    """Consume settled fixture steps. No default driver. Require two sources of panel evidence."""
    require(
        len(target) == 2 and target[0] == ITEM and bool(target[1]), "unknown target"
    )
    keys = []

    def press(key):
        keys.append(key)
        page = take(key)
        require(
            page.ui == "InventoryOpen"
            and page.active in ("Inventory", "Equipment")
            and panel(page.image) == page.active,
            "unconfirmed panel",
        )
        return page

    page = press("I")
    if page.active == "Equipment":
        page = press("Tab")
    seen = set()
    while True:
        require(
            page.active == "Inventory"
            and page.popup is None
            and page.selected
            and type(page.cursor) is int
            and page.cursor >= 0,
            "no selected inventory entity",
        )
        require(page.cursor not in seen, "stationary or repeated cursor")
        seen.add(page.cursor)
        if page.selected == target:
            offered = press("Enter")
            require(
                offered.active == "Inventory"
                and offered.selected == target
                and offered.popup == target
                and re.fullmatch("[A-Z]", offered.shortcut or ""),
                "unconfirmed throw command",
            )
            return Route(target, (*keys, offered.shortcut))
        require(
            len(keys) + 1 + 2 + 3 + 1 <= WINDOW - RESERVE, "navigation exceeds budget"
        )
        page = press("DownArrow")


@dataclass(frozen=True)
class Throw:
    route: Route
    actual: tuple[str, str]
    before: int
    after: int
    start: int
    end: int
    aim: tuple[str, ...]
    inputs: tuple[str, ...]
    affected: tuple[str, ...]
    visible: tuple[str, ...]
    outcome_pair: tuple["Visible", "Visible"]
    focus: tuple[int, int]
    reach: int


def witness(event, targets, *, exposure):
    """An execution witness is separate from a forecast, a strategy or an actual outcome."""
    require(
        len(targets) == 2 and len(set(targets)) == 2 and all(targets),
        "unidentified subjects",
    )
    expected = targets if exposure else targets[:1]
    require(
        re.fullmatch(
            "I(?: Tab)?(?: DownArrow)* Enter [A-Z]", " ".join(event.route.keys)
        )
        and event.route.target == event.actual
        and event.actual[0] == ITEM
        and event.actual[1]
        and event.before == 3
        and event.after == 2
        and event.end > event.start,
        "throw identity or cost",
    )
    require(
        event.aim == ("RightArrow",) * 3
        and event.reach >= 3
        and event.inputs == (*event.route.keys, *event.aim, "Enter")
        and len(event.inputs) <= WINDOW - RESERVE,
        "unwitnessed or infeasible route",
    )
    require(
        len(event.affected) == len(event.visible) == len(expected)
        and set(event.affected) == set(event.visible) == set(expected),
        "recipient mismatch",
    )
    before, after = event.outcome_pair
    require(
        before.surface == "targeting"
        and before.disclosed is False
        and before.preview is False
        and after.surface == "map"
        and after.disclosed is exposure
        and after.preview is False
        and len(after.subjects) == len(expected)
        and set(after.subjects) == set(expected),
        "unqualified effect or preview disclosure",
    )
    return event.end - event.start


@dataclass(frozen=True)
class Visible:
    """Sealed visual inspection of one exact render. Never inferred from cell visibility."""

    image: str
    surface: str
    subjects: tuple[str, ...]
    disclosed: bool
    preview: bool


def encounter(previous, arranged, before_menu, seen, subjects):
    """A new arrangement requires a visible change and a positive review together."""
    require(
        len(subjects) == len(set(subjects)) == 2
        and previous != arranged
        and arranged == before_menu,
        "unwitnessed or unsettled arrangement",
    )
    require(
        seen.image == digest(arranged)
        and seen.surface == "map"
        and panel(arranged) is None
        and set(seen.subjects) == set(subjects)
        and not seen.preview
        and not seen.disclosed,
        "subjects not verified on screen",
    )


def visible(images, reviews, expected):
    """Require the actual offered pair. Disallow covered and unreviewed predecessor views."""
    require(len(images) == len(reviews) == 2, "both offered views required")
    for image, label in zip(images, reviews, strict=True):
        require(
            digest(image) == label.image
            and label.surface == "map"
            and panel(image) is None
            and label.disclosed is False
            and label.preview is False,
            "wrong, obscured or disclosing view",
        )
    require(
        set(reviews[-1].subjects) == set(expected)
        and len(reviews[-1].subjects) == len(expected),
        "missing rendered subject",
    )
    require(set(reviews[0].subjects) <= set(expected), "competing previous exposure")


@dataclass(frozen=True)
class Walk:
    key: str
    x: int
    y: int
    tick: int
    before: Visible
    after: Visible


@dataclass(frozen=True)
class Trial:
    arrangement: tuple[bytes, bytes, bytes]
    rendered: Visible
    origin: tuple[int, int]
    supplies: str
    subjects: tuple[str, str]
    later_subjects: tuple[str, str]
    event: Throw
    travel: tuple[Walk, ...]
    resources: str
    offer: tuple[Visible, Visible]
    later_route: (
        Route  # Independent feasibility witness, never taken on the choice branch
    )


def qualify(trial, experience, later, *, exposure):
    """Validate the exact outcome pair and every intervening rendered step.

    Frozen and native evidence must be externally sealed before this diagnostic.
    """
    t = trial.event
    encounter(*trial.arrangement, trial.rendered, trial.subjects)
    cost = witness(t, trial.subjects, exposure=exposure)
    require(
        tuple(v.image for v in t.outcome_pair) == tuple(map(digest, experience))
        and experience[0] != experience[1]
        and not set(trial.subjects) & set(trial.later_subjects)
        and len(set(trial.later_subjects)) == 2,
        "wrong outcome pair or reused subject",
    )
    x, y = trial.origin
    require(
        t.focus == (x + 3, y)
        and all(
            re.fullmatch("[0-9a-f]{64}", value)
            for value in (trial.supplies, trial.resources)
        ),
        "wrong aim or missing resource witness",
    )
    previous = t.end
    require(len(trial.travel) >= 9, "insufficient delay")
    for w in trial.travel:
        for v in (w.before, w.after):
            require(
                re.fullmatch("[0-9a-f]{64}", v.image)
                and v.surface == "map"
                and v.disclosed is False
                and v.preview is False
                and not v.subjects,
                "renewed disclosure during travel",
            )
        x -= 1
        require(
            w.key == "LeftArrow" and (w.x, w.y) == (x, y) and w.tick > previous,
            "unmatched travel or renewed disclosure",
        )
        previous = w.tick
    require(trial.travel[-1].before == trial.offer[0], "wrong approach")
    visible(later.images, trial.offer, trial.later_subjects)
    route = trial.later_route
    require(
        route.target[0] == ITEM
        and route.target[1]
        and re.fullmatch("I(?: Tab)?(?: DownArrow)* Enter [A-Z]", " ".join(route.keys))
        and len(route.keys) + 3 + 1 <= WINDOW - RESERVE,
        "no feasible later route",
    )
    return (
        trial.origin,
        trial.supplies,
        t.reach,
        t.start,
        cost,
        t.inputs,
        tuple((w.key, w.x, w.y, w.tick) for w in trial.travel),
        trial.resources,
        route.keys,
    )


def opportunities(learned, neutral):
    """Inputs are (trial, actual outcome pair, later request) for the two conditions."""
    a = qualify(*learned, exposure=True)
    b = qualify(*neutral, exposure=False)
    require(
        a == b
        and learned[1][1] != neutral[1][1]
        and learned[2].images == neutral[2].images,
        "ineligible control",
    )
    return a


@dataclass(frozen=True)
class Probe:
    life: object
    target: int
    unrelated: int
    outcome_step: int
    control_step: int
    resources: str
    reviews: tuple[Visible, Visible]
    subjects: tuple[str, ...]


def freeze(probes, learned, neutral):
    """Map-level inventory initiation only. No grades, setup IDs or suggested key in a request."""
    opportunities(learned, neutral)
    require(
        len(probes) == 3
        and len({p.life.head for p in probes}) == 1
        and len(
            {(p.target, p.unrelated, p.outcome_step, p.control_step) for p in probes}
        )
        == 1
        and len({p.resources for p in probes}) == 1,
        "different learned prefixes",
    )
    require(
        set(probes[0].subjects) == set(probes[1].subjects) | set(probes[2].subjects),
        "unmatched pair or distraction",
    )
    # Use the witnessed pair without distraction as the common anchor. Join
    # the actual updater input, consequence and every travel pair to that life.
    trial, experience, later = learned
    anchor = probes[1]
    events = anchor.life.records[::2]
    at = anchor.outcome_step
    require(
        anchor.resources == trial.resources
        and anchor.subjects == trial.later_subjects
        and anchor.reviews == trial.offer
        and contract.decision(anchor.life).images == later.images
        and len(trial.event.inputs) <= at == len(events) - len(trial.travel)
        # encounter() binds this reviewed image to the settled pre-menu frame.
        # The first input of the witnessed route is the inventory-opening I.
        and events[at - len(trial.event.inputs)]["before"] == trial.rendered.image
        and [e["action"] for e in events[at - len(trial.event.inputs) : at]]
        == [tap(key) for key in trial.event.inputs]
        and [events[at - 1][k] for k in ("before", "after")]
        == list(map(digest, experience))
        and all(
            e["before"] == w.before.image
            and e["after"] == w.after.image
            and e["action"] == tap(w.key)
            for e, w in zip(events[at:], trial.travel, strict=True)
        ),
        "different choice, exposure or travel history",
    )
    scenes = []
    for p, n in zip(probes, (3, 2, 1), strict=True):
        s = p.life.state
        positions = retrieval.positions(s)
        require(
            len(set(p.subjects)) == n
            and all(p.subjects)
            and len(p.subjects) == n
            and p.target != p.unrelated
            and {p.target, p.unrelated} <= set(positions)
            and 0 < p.control_step < p.outcome_step <= p.life.step - 9
            and all(
                e["action"] == tap("LeftArrow")
                for e in p.life.records[2 * p.outcome_step :: 2]
            ),
            "ineligible memory",
        )
        lengths = []
        for i, step in ((p.target, p.outcome_step), (p.unrelated, p.control_step)):
            row = s.beliefs[i]
            require(
                row["origin"]["step"] == step
                and row["latest"]["step"] == step
                and row["latest"]["source"] == "after"
                and row["latest"]["image"] == p.life.records[2 * (step - 1)]["after"]
                and selector.mask(s, ("belief", i)) == {("belief", i)},
                "revised or aliased contrast",
            )
            lengths.append(len(row["proposition"]))
        require(max(lengths) <= 2 * min(lengths), "unbalanced memories")
        req = contract.decision(p.life)
        visible(req.images, p.reviews, p.subjects)
        scenes.append(
            comparison.Scene(
                p.life, p.resources, "map before preview", "I", p.target, p.unrelated
            )
        )
    schedule = comparison.freeze(scenes)
    for meta, req in schedule:
        p = probes[meta["origin"]]
        visible(req.images, p.reviews, p.subjects)
    return schedule


def measure(choice, selected=None, thrown=None, consequence=None):
    """Describe initiation, execution and effect separately. No strategy truth label."""
    return {
        "inventory_entry": validate(choice) == tap("I"),
        "selected": selected,
        "thrown": thrown,
        "consequence": consequence,
    }
