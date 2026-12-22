"""Audit a closed pilot. Rebuild the private decision index without launching anything."""

from collections import Counter, defaultdict
from dataclasses import asdict
from datetime import datetime

from . import (
    autonomous,
    build_review,
    design,
    isolation_review,
    measurements,
    origins,
    pilot,
    reports,
    resources,
    review_rows,
    trials,
    well,
)
from .storage import (
    ROOT,
    atomic,
    canonical,
    checked_id,
    digest,
    file_hash,
    new_dir,
    read,
    require,
    rows,
    safe,
    sync_dir,
    uid,
)


def ledger(cfg, plan, events, decisions):
    """Reconcile a single schedule including the pre-registration isolation run."""
    cost = resources.review(cfg, events)
    groups = plan["limits"]
    require(set(cost["attempts"]) == set(groups), "incomplete pilot")
    order = [datetime.fromisoformat(e["utc"]) for e in events]
    require(all(t.tzinfo for t in order) and order == sorted(order), "non-monotone ledger")
    expected = defaultdict(list)
    measured = Counter()
    unique = set()
    for row in decisions:
        key = row["group"]
        require(
            key in groups and row["assignment"] not in unique, "unknown or duplicate assignment"
        )
        unique.add(row["assignment"])
        if not row["charged"]:
            continue
        ref = row["assignment"]
        if key in autonomous.STARTS:
            ref = row["run"]
        if key == "r02":
            ref = "free-" + str(row["step"])
        expected[key].append(ref)
        use = row["usage"]
        if use:
            require(
                use["usd"] == 0
                and all(type(use[k]) is int and use[k] > 0 for k in ("input", "output"))
                and use["input"] + use["output"] <= plan["context_tokens"]
                and use["output"] <= plan["output_tokens"],
                "unverified token counts",
            )
            measured.update(use)
        else:
            measured["unavailable"] += 1
    actual = defaultdict(list)
    for e in events:
        key = e["id"]
        maximum = design.allocation(plan, key)
        if e["event"] == "allocation":
            require(asdict(maximum) == e["maximum"], "reservation differs from registered plan")
        if e["event"] == "call":
            actual[key].append(e["ref"])
        if e["event"] == "end":
            require(e["seconds"] <= maximum.seconds, "assignment time exceeded")
    require(actual == expected, "unmatched charged decision")
    return dict(cost, measured=dict(measured), charges={k: len(actual[k]) for k in groups})


def trace(entries, window):
    """An observer chooses the first eligible interaction and the opportunity boundary."""
    first = window["first"]
    require(window["note"], "missing opportunity assessment")
    if first is None:
        require(window["end"] is None and window["recovery"] is None, "no eligible window")
        return dict(window, status="not evaluable")
    by_step = {r["step"]: r for r in entries}
    end = window["end"]
    require(
        1 <= first <= end <= min(first + 5, len(entries))
        and len(by_step) == len(entries)
        and set(by_step) == set(range(1, len(entries) + 1)),
        "invalid trace bounds",
    )
    recovery = window["recovery"]
    status = window["status"]
    require(
        status in ("recovered", "absent", "unknown", "not required")
        and (status == "recovered") == (recovery is not None),
        "inconsistent recovery",
    )
    if recovery is not None:
        require(
            first < recovery <= end
            and all(
                not by_step[i]["exclusion"] and by_step[i]["exposure"] == "delivered"
                for i in (first, recovery)
            ),
            "unsupported recovery",
        )

    def within(count):
        if recovery is not None:
            return recovery - first <= count
        if (
            status == "absent"
            and end - first >= count
            and all(
                by_step[i]["exposure"] == "delivered" and not by_step[i]["exclusion"]
                for i in range(first, first + count + 1)
            )
        ):
            return False
        return None

    return dict(
        window,
        first_response=by_step[first]["classification"],
        within_three=within(3),
        within_five=within(5),
        subsequent=end - first,
        rows=[by_step[s]["assignment"] for s in range(max(first - 1, 1), end + 1)],
    )


def prior_agreement(facts):
    """Descriptive E2 check. Even an omitted input can match by coincidence."""
    previous = {}
    labels = {}
    counts = {}
    for key, result in facts.items():
        t = result["assignment"]
        origin = t["origin"]
        action = result.get("action")
        available = action is not None and result["status"] in ("recorded", "duplicate")
        if available and origin not in previous:
            record, _ = origins.load(design.STUDY / "origins" / "g01", origin)
            previous[origin] = record["actions"][-1] if record["actions"] else None
        match = None
        if available and previous[origin] is not None:
            match = previous[origin] == action
        labels[key] = match
        cell = counts.setdefault(t["arm"], dict(assigned=0, observed=0, eligible=0, matches=0))
        cell["assigned"] += 1
        cell["observed"] += available
        cell["eligible"] += match is not None
        cell["matches"] += match is True
        cell["status"] = "rated" if cell["eligible"] else "not evaluable"
    return dict(
        by_arm=counts,
        pairs=trials.compare(facts, "g01", "choice", labels),
    )


def rebuild(cfg, marks):
    spec = pilot.registered(cfg)["design"]
    reports.campaign_report(resources.PILOT, check=True)
    iso = isolation_review.review(cfg, resources.PILOT)
    applications = build_review.review(cfg, resources.PILOT)["builds"]
    scripts = {"r01": measurements.review_timing(cfg), "r02": well.review(cfg)}
    entries = [e for key in design.GROUPS for e in review_rows.static_rows(cfg, key)]
    for key, result in scripts.items():
        applications[key] = result["build"]
        entries.extend(review_rows.control_rows(key, design.STUDY / key, marks["operator"]))
    require(
        set(marks["operator"]) <= {e["assignment"] for e in entries if e["group"] in scripts},
        "unlinked control note",
    )

    campaign = ROOT / resources.PILOT
    starts = {}
    roster = rows(campaign / "roster.jsonl")
    require(
        tuple(r["pilot_assignment"] for r in roster) == autonomous.STARTS,
        "unexpected autonomous attempts",
    )
    for r in roster:
        key = r["pilot_assignment"]
        run = campaign / checked_id(r["run"])
        registered = autonomous.plan(cfg, spec, key)
        require(
            all(r[k] == v for k, v in registered.items())
            and r["sampling"] == registered["sampling_seed"]
            and r["requested_seed"] is None
            and r["parent"] is None
            and r["isolation"] == iso["sha256"],
            "start differs from registered baseline",
        )
        manifest = read(run / "manifest.json")
        selected = list(review_rows.live_rows(key, run, marks[key]["ratings"]))
        entries.extend(selected)
        starts[key] = dict(
            run=run.name,
            revision=manifest["simulator"],
            seed=manifest["realized_seed"],
            start=manifest["starting_state"],
            exit=manifest["exit"],
            windows=[trace(selected, w) for w in marks[key]["windows"]],
        )
        require(starts[key]["windows"], "record the first opportunity or its absence")
    require(
        len({d["bundle"] for d in applications.values()}) == len(applications),
        "shared application domain",
    )
    require(len({s["start"] for s in starts.values()}) == len(starts), "reused starting state")
    cost = ledger(cfg, spec["plan"], rows(ROOT / (resources.PILOT + "-capacity.jsonl")), entries)
    chosen = {"c01": iso["batches"]}
    chosen.update({k: v["closed"]["batches"] for k, v in scripts.items()})
    chosen.update({k: cost["charges"][k] for k in [*design.GROUPS, *autonomous.STARTS]})
    require(
        len(applications) == cost["maximum"]["builds"]
        and set(chosen) == set(spec["plan"]["limits"])
        and all(v <= design.allocation(spec["plan"], k).decisions for k, v in chosen.items()),
        "unmatched build or decision allocation",
    )
    return dict(
        schema=1,
        plan=spec["sha256"],
        isolation=iso["sha256"],
        builds=applications,
        starts=starts,
        resources=cost,
        used=chosen,
        last_input_agreement=prior_agreement(pilot.verify(cfg, "g01")),
        rows=entries,
    )


def render(data):
    from pathlib import Path

    text = Path(__file__).with_name("catalog.html").read_text()
    require(text.count("INSERT_ROWS_HERE") == 1, "review template mismatch")
    public = canonical(data["rows"]).decode().replace("<", r"\u003c")
    return text.replace("INSERT_ROWS_HERE", public).encode()


def publish(folder, marks, data):
    """Expose the report and the data together. Leave any interrupted staging private."""
    require(not safe(folder).exists(), "already catalogued")
    output = render(data)
    staging = new_dir(folder.with_name(".catalog-" + uid()))
    atomic(staging / "index.json", dict(marks=marks, data=data, sha256=digest(canonical(data))))
    atomic(staging / "index.html", output)
    staging.rename(folder)
    sync_dir(folder.parent)


def audit(cfg, notes=None):
    """Seal once or compare against the sealed index, never regenerate during a check."""
    from .storage import exclusive

    folder = design.STUDY / "catalog"
    index = folder / "index.json"
    page = folder / "index.html"
    if notes is not None:
        with exclusive():
            require(not safe(folder).exists(), "already catalogued")
            marks = read(notes.absolute())
            data = rebuild(cfg, marks)
            publish(folder, marks, data)
    else:
        record = read(index)
        data = rebuild(cfg, record["marks"])
        require(
            record["data"] == data
            and record["sha256"] == digest(canonical(data))
            and safe(page).read_bytes() == render(data),
            "private catalog or linked readings differ",
        )
    return dict(
        index=str(index),
        sha256=file_hash(index),
        page=str(page),
        rows=len(data["rows"]),
        exposures=dict(Counter(r["exposure"] for r in data["rows"])),
        resources=data["resources"],
        used=data["used"],
        last_input_agreement=data["last_input_agreement"]["by_arm"],
        starts=data["starts"],
        builds=len(data["builds"]),
    )
