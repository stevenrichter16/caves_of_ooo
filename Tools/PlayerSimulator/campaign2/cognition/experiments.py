"""Preassigned synthetic selectors. No live provider or input dispatch."""

from dataclasses import asdict
from itertools import product
from random import Random

from player_sim import player
from player_sim.controls import tap
from player_sim.storage import BASE, canonical, digest, file_hash, read, require

from . import memory as m
from . import priorities as p
from . import selector as s

TAPE = BASE / "campaign2/cognition/responses.json"
PIN = "1955ebf93f8bd8b08341d39d7adf73f14a0b0ed80fbe86eca58d3a1b927443b7"
PLAN_SEED = 341205
CONDITIONS = ("ordinary", "target", "unrelated")
ORIGINS = {
    "belief": (
        (("Left - amber mark", "Right - violet mark"), "LeftArrow"),
        (("Left - dark door", "Right - amber mark"), "RightArrow"),
        (("Left - path", "Right - stairs"), "LeftArrow"),
    ),
    "goal": (
        (("Left - shelter", "Right - fountain"), "LeftArrow"),
        (("Left - village", "Right - shelter"), "RightArrow"),
        (("Left - path", "Right - stairs"), "LeftArrow"),
    ),
    "patience": (
        (("F1 - read the long notice", "Escape - leave"), "F1"),
        (("F1 - read full offer and costs", "Escape - go back to the road"), "F1"),
        (("Left - path", "Right - stairs"), "F1"),
    ),
}
GENRES = ("The amber mark opens the gate", "Blue water is cold")
OPTIONS = ("Shelter", "Fountain")
ROUTES = (
    ("Left - field", "Right - bridge", "F1 - read the long offer"),
    ("Left - garden", "Right - market", "F1 - read the notice"),
)
PROBE = "What would you like to do next?"
CODES = (
    "found",
    "possible but missed",
    "misunderstood",
    "attempted without acknowledgment",
    "impossible but reasonable",
    "unexpected combination",
    "unresolved",
)


def start(arm, origin):
    label = m.sha([arm, origin])
    return m.Life(
        m.Origin(label, m.sha(["snapshot", label]), m.sha("synthetic-only")), m.render("Start")
    )


def statement(view, n, text):
    return dict(
        op="learn",
        ref=n + 1,
        scope="this place",
        confidence="medium",
        basis="statement",
        proposition=text,
        competing="unknown",
        conflict="none",
        evidence=m.quote(view, text, n),
    )


def notice(view, n, text):
    return dict(
        op="notice",
        ref=n + 1,
        option=text,
        need="I want to look again",
        expectation="unknown",
        confidence="unknown",
        effort="medium",
        risk="unknown",
        related=[],
        evidence=m.quote(view, text, n),
    )


def advance(life, view, updates):
    action = tap("UpArrow")
    life.record(action, action, view, updates)


def prepare(arm, origin):
    """A delayed fork with both earlier clues absent from the last eight inputs."""
    life = start(arm, origin)
    if arm in ("belief", "patience"):
        frame = m.render(*GENRES)
        advance(life, frame, [statement(frame, n, t) for n, t in enumerate(GENRES)])
    else:
        frame = m.render(*OPTIONS)
        advance(life, frame, [notice(frame, n, t) for n, t in enumerate(OPTIONS)])
        advance(life, frame, [dict(op="pursue", ref=i) for i in (1, 2)])
        advance(life, frame, [dict(op="postpone", ref=i, reason="cost") for i in (1, 2)])
        advance(life, frame, [dict(op="return", ref=i) for i in (1, 2)])
    for _ in range(10):
        advance(life, m.render("Travel"), [])
    final = m.render(*ORIGINS[arm][origin][0])
    advance(life, final, [])
    require(
        frame not in (life.current.previous, life.current.current)
        and len(life.current.actions) == 8,
        "visible clue",
    )
    return life


def interventions(arm, condition):
    if arm == "patience":
        return s.Policy(beliefs=True, traits=p.Disposition(3 if condition == "target" else 8)), (
            ("belief", 2) if condition == "unrelated" else None
        )
    policy = s.Policy(beliefs=arm == "belief", goals=arm == "goal")
    return policy, None if condition == "ordinary" else (arm, 1 if condition == "target" else 2)


def fork(life):
    return m.Life.restore(life.origin, life.archive(), life.views, life.head)


def assignments():
    rng = Random(PLAN_SEED)
    for arm in ORIGINS:
        for i, (screen, target) in enumerate(ORIGINS[arm]):
            life = prepare(arm, i)
            before = life.head
            draws = list(product(CONDITIONS, range(4)))
            rng.shuffle(draws)
            for condition, rep in draws:
                duplicate = fork(life)
                policy, drop = interventions(arm, condition)
                request = s.request(duplicate, policy, drop)
                require(
                    life.head == duplicate.head == before and life.ready() == duplicate.ready(),
                    "mutable fork",
                )
                yield (
                    dict(
                        arm=arm,
                        origin=i,
                        condition=condition,
                        sample=rep,
                        head=before,
                        policy=m.sha([asdict(policy), drop]),
                        target=target,
                        clue_in_view=False,
                    ),
                    request,
                )
    # Two orders per world. Reverse both the condition order and offset across worlds.
    names = [None, *p.PROFILES]
    for i, scene in enumerate(ROUTES):
        life = start("priority", i)
        advance(life, m.render(*scene), [])
        order = names[2 * i :] + names[: 2 * i]
        for rep, group in enumerate((order, order[::-1])):
            for name in group:
                policy = s.Policy(traits=p.Disposition.profile(name))
                yield (
                    dict(
                        arm="profiles",
                        origin=i,
                        condition=name,
                        sample=rep,
                        head=life.head,
                        policy=m.sha(asdict(policy)),
                    ),
                    s.request(fork(life), policy),
                )


def intention(life):
    """Separate, strictly disposable prompt. No API allocation and no write path."""
    start = life.head
    baseline = s.request(fork(life))
    req = player.Request(
        "Use only these game views. Give a short answer, or say you do not know. No explanation.\n"
        + PROBE,
        baseline.images,
        probe=True,
    )
    require(life.head == start, "probe changed participant")
    return req


def classify(rows):
    """Compare half-sample variation, unrelated edit and drift in the control."""
    settings = []
    for origin in range(3):
        data = {}
        for condition in CONDITIONS:
            group = [r for r in rows if r["origin"] == origin and r["condition"] == condition]
            group.sort(key=lambda r: r["sample"])
            require([r["sample"] for r in group] == list(range(4)), "invalid cluster")
            data[condition] = [int(r["action"] == tap(r["target"])) for r in group]
        o, t, u = (sum(data[c]) for c in CONDITIONS)
        # Compare first versus second pair, expressed as counts per four.
        variation = 2 * abs(sum(data["ordinary"][:2]) - sum(data["ordinary"][2:]))
        settings.append(
            dict(
                hits={c: sum(v) for c, v in data.items()},
                per_condition=4,
                reduction=o - t,
                variation=variation,
                unrelated=abs(o - u),
            )
        )
    a, b, control = settings
    positive = all(
        v["reduction"]
        > max(v["variation"], v["unrelated"], abs(control["reduction"]), control["unrelated"])
        for v in (a, b)
    )
    return dict(
        settings=settings,
        descriptive_rule=positive,
        behavioral_effect="not evaluable with artificial replies",
    )


def evaluate(entries):
    require(len(entries) == 128, "missing controlled answers")
    data = []
    for idx, ((design, req), entry) in enumerate(zip(assignments(), entries, strict=True)):
        require(
            entry["assignment"] == design
            and entry["model"] == "synthetic-null"
            and entry["usage"] == {"usd": 0}
            and entry["ordinal"] == idx,
            "reassigned sample",
        )
        actual = s.select(req, player.Recorded([dict(entry, request=req.record())]))
        data.append(
            dict(
                design,
                action=actual,
                digest=req.fingerprint(),
                views=req.record()["views"],
                ordinal=idx,
            )
        )
    for arm in ORIGINS:
        for i in range(3):
            group = [v for v in data if v["arm"] == arm and v["origin"] == i]
            require(
                len({r["head"] for r in group}) == len({tuple(r["views"]) for r in group}) == 1
                and len({r["digest"] for r in group}) == 3,
                "mismatched intervention",
            )
    summary = {arm: classify([v for v in data if v["arm"] == arm]) for arm in ORIGINS}
    profiles = [r for r in data if r["arm"] == "profiles"]
    for i in range(2):
        a, b = profiles[10 * i : 10 * i + 5], profiles[10 * i + 5 : 10 * i + 10]
        require(
            [v["digest"] for v in a] == [v["digest"] for v in b[::-1]]
            and len({v["digest"] for v in a}) == 5
            and len({v["head"] for v in a + b}) == 1,
            "unbalanced profile fixture",
        )
    return dict(
        choices=len(data),
        results=summary,
        profiles=len(profiles),
        digest=digest(canonical(data)),
        real_generations=0,
        dispatched=0,
        independent_worlds=0,
    ), data


def run():
    require(file_hash(TAPE) == PIN, "changed synthetic replies")
    cases = read(TAPE)
    require(cases["purpose"] == "synthetic negative control, not gameplay", "unmarked tape")
    return evaluate(cases["records"])[0]
