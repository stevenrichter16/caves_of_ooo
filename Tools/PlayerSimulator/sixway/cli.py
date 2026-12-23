"""Surface only safe operations by default."""

import argparse
from dataclasses import asdict
import json
import os
import sys
from datetime import UTC, datetime
from pathlib import Path
from player_sim.storage import BASE, require, git
from . import sources

from .budget import Ledger
from .design import PLAN, RATES, pairs, preflight, static_order
from .space import free, Capacity, MIB
from .store import locked, HOME


def dry():
    devs = {}
    for path in (HOME.parent, Path.home() / "Library", Path(os.getenv("TMPDIR", "/tmp")).resolve()):
        devs.setdefault(str(path.stat().st_dev), free(path))
    return dict(
        plan=preflight(),
        limits=PLAN["limits"],
        counts={"local": 363, "cloud": 406, "count": 406, "static": 129, "life": 640},
        rates=RATES,
        volumes=devs,
        order=[asdict(d) for d in static_order()],
        pair_order=pairs(),
        holds="No call until measured bounds and block funding",
        study_present=HOME.exists(),
    )


def main(secret):
    parser = argparse.ArgumentParser(allow_abbrev=False)
    parser.add_argument(
        "action",
        choices=[
            "dry",
            "status",
            "enroll",
            "isolate",
            "continue-export",
            "diagnostic",
            "freeze",
            "allocate",
            "independent",
            "unstarted",
            "resume-cloud",
            "checkpoint-local",
            "resume-silent",
            "resume-questions",
            "silent",
            "question",
            "pair",
            "verify",
            "meters",
            "count-fees",
            "choices",
            "compare",
            "answers",
            "grade",
            "grades",
            "visible",
            "observe",
            "join",
            "exhibit",
            "retire",
        ],
    )
    parser.add_argument("--plan", type=Path)
    parser.add_argument("--live-game", action="store_true")
    parser.add_argument("--live-openai", action="store_true")
    parser.add_argument("--live-local", action="store_true")
    parser.add_argument("--without-cloud", action="store_true")
    parser.add_argument("--funding-confirmed", action="store_true")
    parser.add_argument("--review", choices=["qualified", "rejected", "unavailable"])
    parser.add_argument("--unit")
    parser.add_argument("--pair", type=int, choices=[1, 2, 3, 4])
    args = parser.parse_args()
    if args.action == "dry":
        print(json.dumps(dry(), sort_keys=True))
        return 0
    require(
        args.live_game == (args.action in ("isolate", "continue-export", "diagnostic", "pair")),
        "only authorized live commands take --live-game",
    )
    active = args.action not in (
        "status",
        "verify",
        "meters",
        "visible",
        "choices",
        "compare",
        "answers",
        "grades",
    )
    if active:
        require(
            args.plan and args.plan.absolute() == BASE / "plans/six-v4.json", "choose study plan"
        )
        require(
            not git("status", "--porcelain", "--", "Tools/PlayerSimulator"),
            "commit simulator first",
        )
        preflight(paid=args.live_openai)
    require(
        not args.live_openai
        or args.action
        in (
            "allocate",
            "silent",
            "question",
            "pair",
            "independent",
            "unstarted",
            "resume-cloud",
            "resume-silent",
            "resume-questions",
        ),
        "unexpected paid flag",
    )
    require(
        not args.live_local or args.action in ("silent", "question", "pair"),
        "unexpected local flag",
    )
    if args.action == "pair":
        require(
            args.pair
            and ((args.pair in (1, 4)) == args.live_local)
            and sum((args.live_local, args.live_openai, args.without_cloud)) == 1,
            "explicit pair opt-in",
        )
    require(
        args.action != "allocate" or args.without_cloud != args.live_openai,
        "choose availability explicitly",
    )
    require(args.action != "freeze" or args.review, "record visual qualification")
    with locked(enroll=args.action == "enroll") as store:
        book = Ledger(store)
        space = Capacity(store)
        journal = store.journal("assignments")
        print("budget", book.account.summary(), flush=True)
        if args.action == "enroll":
            space.phase("enrollment", builds=0, evidence=128 * MIB)
            sources.enroll(store, json.load(sys.stdin))
            print("enrolled", preflight())
            return 0
        require(journal.items[0]["data"]["protocol"] == preflight(), "wrong registration")
        if active and args.action not in (
            "retire",
            "observe",
            "join",
            "exhibit",
            "grade",
            "count-fees",
        ):
            start = datetime.fromisoformat(journal.items[0]["utc"])
            require(
                0 <= (datetime.now(UTC) - start).total_seconds() < PLAN["limits"]["seconds"],
                "study elapsed limit",
            )
        from . import launcher, build_evidence, export_wait, experiment as xp, static, reconcile
        from .provider import Cloud

        cloud = Cloud(secret, True) if args.live_openai else None

        if args.action == "isolate":
            require(not store.journal("finance").items, "unexpected study activity")
            build_evidence.open_unit(store, "isolation")
            with export_wait.compiler_barrier(space):
                proof = launcher.isolate(store, space)
            build_evidence.close(store, space, "isolation", proof)
        elif args.action == "continue-export":
            proof = export_wait.resume_before_launch(store, space)
            build_evidence.close(store, space, "isolation", proof)
        elif args.action == "diagnostic":
            require(not book.journal.items, "late diagnostic capture")
            from .diagnostic import capture

            with export_wait.compiler_barrier(space):
                capture(store, space)
        elif args.action == "freeze":
            xp.freeze(store, space, args.review)
        elif args.action == "allocate":
            xp.allocate(store, space, book, cloud)
        elif args.action == "checkpoint-local":
            from . import priority

            priority.checkpoint(store, space, book)
        elif args.action == "count-fees":
            require(xp.sealed(store, "question"), "finish static work first")
            store.validate(idle=True)
            preflight(paid=True)
            print("confirmed zero count fee", reconcile.verify_free_counts(store, book))
        elif args.action in ("independent", "unstarted"):
            from . import unstarted

            unstarted.execute(store, space, book, cloud, first_only=args.action == "independent")
        elif args.action.startswith("resume-"):
            from . import resumed

            if args.action == "resume-cloud":
                resumed.restore(store, space, book, cloud, confirmed=args.funding_confirmed)
            else:
                resumed.complete(
                    store,
                    space,
                    book,
                    "silent" if args.action == "resume-silent" else "question",
                    cloud,
                )
        elif args.action in ("silent", "question"):
            static.run(store, space, book, args.action, cloud, args.live_local)
        elif args.action == "pair":
            from .play import run_pair

            run_pair(store, space, book, args.pair - 1, cloud, args.live_local)
        elif args.action in ("visible", "observe", "join"):
            from . import review

            if args.action == "visible":
                print(json.dumps(review.public_index(store), sort_keys=True, indent=2))
            elif args.action == "observe":
                require(args.unit in review.roster(store), "unknown blinded label")
                print("visible seal", review.observe(store, space, args.unit, json.load(sys.stdin)))
            else:
                print("reviewed lives", review.join(store, space, book))
        elif args.action == "exhibit":
            from . import exhibit

            print("private review bytes", exhibit.publish(store, space))
        elif args.action == "compare":
            from . import analysis

            print(json.dumps(analysis.compare(store, book), sort_keys=True))
        elif args.action in ("choices", "answers", "grade", "grades"):
            from . import static_review

            data = json.load(sys.stdin) if args.action == "grade" else None
            print(
                json.dumps(
                    static_review.results(store, book, space, args.action, data), sort_keys=True
                )
            )
        elif args.action == "retire":
            require(
                args.unit
                and any(
                    r["kind"] == "verified" and r["data"]["unit"] == args.unit
                    for r in store.journal("cleanup").items
                ),
                "prior verification required",
            )
            build_evidence.finish(store, space, args.unit)
        elif args.action == "verify":
            for row in store.journal("cleanup").items:
                if row["kind"] == "register":
                    key = row["data"]["unit"]
                    print(key, build_evidence.check(store, key))
            if xp.log(store, "frozen"):
                plan = xp.frozen(store, full=True)
                print("sources", len(plan["sources"]))
                if xp.log(store, "allocated"):
                    a = xp.allocation(store)
                    for stage in ("silent", "question"):
                        if xp.sealed(store, stage):
                            if xp.log(store, "funding-restored"):
                                from . import resumed

                                print(
                                    stage, resumed.audit(store, book, stage, plan, a, partial=True)
                                )
                                continue
                            if (
                                stage == "silent"
                                and xp.log(store, "independent")
                                and not xp.log(store, "extension-sealed")
                            ):
                                from . import unstarted

                                (trial,) = xp.log(store, "independent")
                                base = unstarted.snapshot(book, trial["cut"])
                                require(
                                    [static.stage_results(store, base, "silent", plan, a, False)]
                                    == xp.log(store, "silent-sealed"),
                                    "initial seal differs",
                                )
                                print("unsent work remains")
                                continue
                            print(stage, static.audit(store, book, stage, plan, a))
            else:
                print(
                    "sources", len(sources.registration(store, {}, verify_origins=True)["sources"])
                )
        if args.action in ("verify", "meters"):
            if xp.log(store, "local-checkpoint"):
                from . import priority

                priority.verify(store, book)
                print("local priority checkpoint verified")
            if xp.log(store, "joined"):
                from . import review

                print("joined", review.verify(store))
            if args.action == "verify" and xp.log(store, "review-pages"):
                from . import exhibit

                print("private review bytes", exhibit.verify(store))
            if args.action == "verify" and xp.log(store, "graded"):
                from . import static_review

                probes = static_review.questions(store, xp.frozen(store))
                print("verified ratings", len(static_review.graded(store, probes)))
            billing = reconcile.liabilities(store, book)
            print(
                "account",
                json.dumps(
                    billing if args.action == "meters" else billing["counts"], sort_keys=True
                ),
            )
            if args.action == "meters":
                print("storage", json.dumps(reconcile.storage(store, space), sort_keys=True))
        if xp.log(store, "allocated"):
            xp.announce(book, "status", blocked=sorted(xp.deficit(store, book.account)))
        print("capacity", space.sample(), flush=True)
    return 0
