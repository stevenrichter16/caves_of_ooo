"""Grade neutral answers before showing the new actions or comparison. Never feed grades back."""

from player_sim.storage import canonical, digest, read, require
from sixway import analysis, score, sources, static_review

from . import plan, stages
from .runtime.budget import Ledger


def checked(study, old):
    frozen = stages.baseline(study, old)
    book = Ledger(study)
    for name in stages.BLOCKS:
        stages.audited(book, old, frozen, name)
    return frozen, book


def probes(study, old):
    frozen, book = checked(study, old)
    salt = study.reference["registration"]
    order = sorted(stages.BLOCKS["question"], key=lambda d: digest(canonical([salt, d.key])))
    result = {}
    for n, d in enumerate(order, 1):
        _, _, req, wire = stages.inputs(old, frozen, d)
        row = book.replay(d, req, wire)
        result[f"p{n:02}"] = dict(
            case=d.case, answer=row["action"]["answer"], error=row["error"], provider=d.provider
        )
    return result


def masked(study, old):
    return static_review.masked(probes(study, old))


def grade(study, old, space, ratings):
    data = probes(study, old)
    static_review.grade(study, space, data, ratings)
    require(static_review.graded(study, data) == ratings, "changed grades")
    return len(data)


def validated(study, old):
    data = probes(study, old)
    ratings = static_review.graded(study, data)
    require(set(ratings) == set(data), "ungraded probes")
    return {v["case"]: ratings[k] for k, v in data.items()}


def compare(study, old):
    grades = validated(study, old)
    frozen, book = checked(study, old)
    baseline = static_review.cells(old, frozen)
    historic = static_review.questions(old, frozen)
    earlier = static_review.graded(old, historic)
    previous = {v["case"]: earlier.get(q) for q, v in historic.items() if v["provider"] == "X"}
    rules = read(old.home / "scoring.json")
    by_case = {}
    for case, row in baseline.items():
        last = sources.read_case(old.home, case)[0].actions[-1]
        arms = {"api-" + a: row["arms"][a] for a in plan.LIVES}
        for arm in plan.LIVES:
            scores = []
            draws = [d for d in stages.BLOCKS["silent"] if d.arm == arm and d.case == case]
            for draw in sorted(draws, key=lambda d: d.rep):
                _, _, req, wire = stages.inputs(old, frozen, draw)
                reply = book.replay(draw, req, wire)
                label = score.classify(rules[case], reply["action"])
                scores.append(
                    dict(
                        **label,
                        error=reply["error"],
                        rep=draw.rep,
                        copy=label["key"] == score.notation(last),
                    )
                )
            arms["plan-" + arm] = scores
        by_case[case] = dict(last=row["last"], controls=row["controls"], arms=arms)
    names = ("api-E", "api-F", "plan-E", "plan-F")
    matched = analysis.complete(by_case, names)
    return dict(
        probes={"api": previous, "plan": grades},
        table=static_review.table(by_case),
        individual={n: analysis.arm_summary(by_case, rules, n) for n in names},
        matched_contexts=list(matched),
        matched={n: analysis.arm_summary(matched, rules, n) for n in names},
        within_prompt={
            a: static_review.compare(by_case, "api-" + a, "plan-" + a) for a in plan.LIVES
        },
    )
