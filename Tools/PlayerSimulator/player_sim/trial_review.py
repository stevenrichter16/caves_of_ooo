"""Reviewer-only ratings and reconstructible paired counts for static choices and probes."""

from collections import Counter

from . import design, origins, pilot, staging, trials
from .storage import atomic, canonical, digest, file_hash, new_dir, now, read, require, safe


def score(facts, group, ratings):
    require(set(ratings) == set(facts), "ratings do not cover assigned trials")
    results = {}
    labels = {}
    for key, r in facts.items():
        mark = ratings[key]
        require(
            set(mark) == {"category", "success", "note"}
            and type(mark["category"]) is str
            and mark["category"]
            and type(mark["note"]) is str
            and type(mark["success"]) in (bool, type(None)),
            "invalid review",
        )
        if r["status"] not in ("recorded", "duplicate") or r.get("action") is None:
            require(mark["success"] is None and mark["note"], "scored missing response")
        if r["status"] == "duplicate":
            require(
                mark["success"] == ratings[r["parent"]]["success"], "reused wire scored differently"
            )
        labels[key] = mark["success"]
    for role in sorted({r["assignment"]["role"] for r in facts.values()}):
        members = {k: r for k, r in facts.items() if r["assignment"]["role"] == role}
        cases = sorted({v["assignment"]["origin"] for v in members.values()})
        summary = {}
        for case in [*cases, "all"]:
            bucket = {
                k: v for k, v in members.items() if case in ("all", v["assignment"]["origin"])
            }
            eligible = [k for k in bucket if labels[k] is not None]
            observed = [k for k in bucket if bucket[k]["status"] in ("recorded", "duplicate")]
            summary[case] = dict(
                assigned=len(bucket),
                observed=len(observed),
                eligible=len(eligible),
                exposed=sum("wire" in v for v in bucket.values()),
                successful=sum(labels[k] is True for k in bucket),
                ambiguous=sum(labels[k] is None for k in observed),
                states=dict(Counter(v["status"] for v in bucket.values())),
                categories=dict(Counter(ratings[k]["category"] for k in observed)),
                pairs=trials.compare(bucket, group, role, labels),
                status="rated" if eligible else "not evaluable",
            )
        results[role] = summary
    return results


def evidence(cfg, group, ratings):
    facts = pilot.verify(cfg, group)
    root = design.STUDY / group
    folder = design.STUDY / "origins" / group
    result = score(facts, group, ratings)
    ledger = []
    for entry in read(root / "registration.json")["order"]:
        t = entry["assignment"]
        key = t["id"]
        f = facts[key]
        record = None
        if "excluded" not in entry:
            record, _ = origins.load(folder, t["origin"])
        source = record["source"] if record else {}
        actual = f.get("parent", key)
        path = root / actual
        result_path = path / "result.json"
        data = read(result_path) if safe(result_path).exists() else {}
        request = path / "before.json"
        ledger.append(
            dict(
                assignment=key,
                parent=t["origin"],
                pair=t["pair"],
                condition=t["arm"],
                kind=t["role"],
                run=source.get("run"),
                step=source.get("step"),
                batch=source.get("batch"),
                launch=source.get("launch"),
                source=source.get("kind"),
                start=f.get("start"),
                payload=str(request) if data else None,
                request=entry.get("request"),
                wire=f.get("wire"),
                prior_keys=entry.get("kept_keys"),
                views=[
                    str(folder / t["origin"] / "views" / (sha + ".png"))
                    for sha in record["frames"][t["display"]]
                    if sha
                ]
                if record
                else [],
                action=f.get("action"),
                result=str(result_path) if data else None,
                status=f["status"],
                observer=ratings[key],
                exclusion=f.get("reason"),
                response_s=f.get("latency"),
                usage=f.get("usage"),
                cache=data.get("raw", {}).get("prompt_eval_cached_count")
                if data.get("raw")
                else None,
                verification=entry.get("origin_sha"),
                reused=f.get("parent"),
                down=None,
                up=None,
                post=None,
                effect=None,
                limitation="stateless, no delivery or subsequent result",
            )
        )
    return dict(
        schema=1, group=group, closed=file_hash(root / "closed.json"), rows=ledger, summary=result
    )


def seal(cfg, group, ratings):
    data = evidence(cfg, group, ratings)
    folder = design.STUDY / "review"
    if not safe(folder).exists():
        new_dir(folder)
    atomic(folder / (group + ".json"), dict(utc=now(), sha256=digest(canonical(data)), data=data))
    return data


def check(cfg, group):
    require(group in design.GROUPS, "unregistered rating group")
    record = read(design.STUDY / "review" / (group + ".json"))
    original = record["data"]
    ratings = {r["assignment"]: r["observer"] for r in original["rows"]}
    rebuilt = evidence(cfg, group, ratings)
    if group != "g05":
        staging.recheck(cfg, group)
    require(
        rebuilt == original and record["sha256"] == digest(canonical(original)),
        "rating or comparison changed",
    )
    return {k: v["all"] for k, v in rebuilt["summary"].items()}
