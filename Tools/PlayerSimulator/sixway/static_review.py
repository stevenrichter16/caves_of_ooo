"""Static scoring only after closure. Source labels and raw answers remain private."""

from collections import Counter
from player_sim.storage import canonical, digest, file_hash, read, require
from . import experiment as xp, score, sources, static
from .design import PLAN, ARMS, static_order


def answer(home, d):
    f = home / "requests" / (d.key + "-generate.json")
    if not f.exists():
        return None, "missing"
    row = read(f)
    return row["action"], row["error"]


def cells(store, plan):
    """All draws in chronological replicate order, including unpaired and invalid cells."""
    rules = read(store.home / "scoring.json")
    by_case = {}
    for case in PLAN["core"] + PLAN["repeat"] + PLAN["controlled"]:
        if case not in plan["sources"]:
            continue
        last = sources.read_case(store.home, case)[0].actions[-1]
        control = score.controls(rules[case], last)
        by_case[case] = dict(
            controls=control, arms={k: [] for k in ARMS}, last=score.notation(last)
        )
        selected = [d for d in static_order() if d.stage == "silent" and d.case == case]
        for d in sorted(selected, key=lambda d: d.rep):
            action, error = answer(store.home, d)
            label = score.classify(rules[case], action)
            by_case[case]["arms"][d.arm].append(
                dict(**label, error=error, rep=d.rep, copy=label["key"] == score.notation(last))
            )
    return by_case


def compare(by_case, x, y):
    """A repeated stimulus is a single paired context, with its own paired denominator."""
    counts = {}
    for case, row in by_case.items():
        joint = Counter()
        for a, b in zip(row["arms"][x], row["arms"][y], strict=True):
            if a["error"] or b["error"]:
                joint["unscored"] += 1
                continue
            joint["paired"] += 1
            joint["same"] += int(a["key"] == b["key"])
            for name in ("compatible", "match", "exact", "copy"):
                joint[name + "-" + x] += int(a[name])
                joint[name + "-" + y] += int(b[name])
        counts[case] = dict(joint)
    return counts


def table(by_case):
    return {
        case: dict(
            last=row["last"],
            choices={
                arm: [x["error"] or x["key"] for x in entries]
                for arm, entries in row["arms"].items()
            },
            controls={k: v["category"] for k, v in row["controls"].items()},
        )
        for case, row in by_case.items()
    }


def questions(store, plan):
    """Mix providers with a pre-outcome registration digest. Never use answer text to order."""
    registered = file_hash(store.home / "registration.json")
    opaque = lambda d: digest(canonical([registered, d.key]))
    samples = sorted(
        [d for d in static_order() if d.question and d.case in plan["sources"]], key=opaque
    )
    result = {}
    for i, d in enumerate(samples, 1):
        act, err = answer(store.home, d)
        result[f"p{i:02}"] = dict(
            case=d.case, answer=act["answer"] if act else None, error=err, provider=d.provider
        )
    return result


def masked(questions):
    return {k: {n: v[n] for n in ("case", "answer", "error")} for k, v in questions.items()}


def grade(store, space, questions, ratings, *, event="graded"):
    """Human/observer ratings with the answer and the registered scenes available."""
    require(not xp.log(store, event), "responses already graded")
    require(
        set(ratings) == {k for k, v in questions.items() if not v["error"]}, "incomplete grading"
    )
    for code, marks in ratings.items():
        timber = questions[code]["case"] in ("s02", "s07")
        required = {"active", "bearing", "separated"} if timber else {"change"}
        require(
            set(marks) == required | {"note"}
            and type(marks["note"]) is str
            and 0 < len(marks["note"]) <= 400,
            "unlinked rating",
        )
        if timber:
            require(
                all(marks[k] in ("correct", "wrong", "unclear") for k in required), "unknown grade"
            )
        else:
            require(marks["change"] in ("onset", "same", "other", "unclear"), "unknown change")
    space.check("question-observer", 1024 * 1024)
    store.journal("assignments").write(
        event, masked=digest(canonical(masked(questions))), ratings=ratings
    )


def graded(store, probes):
    (record,) = xp.log(store, "graded")
    prior = probes
    if xp.log(store, "funding-restored"):
        prior = {
            k: v if v["provider"] == "Q" else dict(v, answer=None, error="missing")
            for k, v in probes.items()
        }
    require(record["masked"] == digest(canonical(masked(prior))), "different original answers")
    result = dict(record["ratings"])
    if xp.log(store, "additional-grades"):
        (add,) = xp.log(store, "additional-grades")
        subset = {k: v for k, v in probes.items() if v["provider"] != "Q"}
        require(
            add["masked"] == digest(canonical(masked(subset)))
            and not result.keys() & add["ratings"].keys(),
            "changed or repeated probe grading",
        )
        result.update(add["ratings"])
    return result


def results(store, book, space, mode, grades=None):
    a, plan = xp.allocation(store), xp.frozen(store, full=True)
    for stage in ("silent", "question"):
        static.audit(store, book, stage, plan, a)
    probes = questions(store, plan)
    if mode == "answers":
        if xp.log(store, "funding-restored"):
            return masked({k: v for k, v in probes.items() if v["provider"] != "Q"})
        return masked(probes)
    if mode == "grade":
        if xp.log(store, "funding-restored"):
            graded(store, probes)
            grade(
                store,
                space,
                {k: v for k, v in probes.items() if v["provider"] != "Q"},
                grades,
                event="additional-grades",
            )
        else:
            grade(store, space, probes, grades)
        return len(grades)
    if mode == "grades":
        ratings = graded(store, probes)
        return {
            k: dict(
                provider=v["provider"],
                case=v["case"],
                rating=ratings.get(k),
                error=v["error"],
            )
            for k, v in probes.items()
        }
    cases = cells(store, plan)
    return table(cases)
