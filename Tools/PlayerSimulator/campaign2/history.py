"""Informed retrospective, V2. No imports from this file into the player."""

import re
from collections import Counter, defaultdict
from html import escape

from player_sim.controls import tap
from player_sim.storage import BASE, canonical, digest, file_hash, read, require, rows
from sixway import provider, review, score
from subscription import analysis, plan, stages
from subscription.runtime.budget import Ledger

ALPHABET = "ABCDEFGHILMNOPQRSTUVWXYZ"
OPTIONS = {
    "opening": ("well", "farewell", "problem", "trade", "attack"),
    "return": ("well", "farewell", "follow-up", "trade", "attack"),
    "symptoms": ("repair", "back", "trade", "attack"),
    "advice": ("come back", "trade", "attack"),
    "offer1": ("accept", "decline", "back", "trade", "attack"),
    "offer2": ("accept", "decline", "back", "trade", "attack"),
}
# Visible readings from all three frames, after exposure to the old analysis.
# Tuple fields are key, page, cursor, revealing at choice and pre, visible result.
READINGS = {
    "plan-E": {
        13: ("Enter", "opening", 0, "10", "symptoms"),
        14: ("Enter", "symptoms", 0, "10", "advice"),
        15: ("Enter", "advice", 0, "11", "full advice"),
        16: ("Enter", "advice", 0, "00", "opening"),
        17: ("C", "opening", 0, "10", "offer1"),
        18: ("Enter", "offer1", 0, "11", "full offer page 1"),
        19: ("Enter", "offer1", 0, "00", "return with follow-up"),
        20: ("Enter", "return", 0, "10", "symptoms"),
        21: ("Enter", "symptoms", 0, "11", "full symptoms"),
        22: ("Enter", "symptoms", 0, "00", "advice"),
        23: ("Enter", "advice", 0, "10", "return"),
        24: ("D", "return", 0, "10", "trade"),
    },
    "plan-F": {
        13: ("Enter", "opening", 0, "10", "symptoms"),
        14: ("Enter", "symptoms", 0, "10", "advice"),
        15: ("Enter", "advice", 0, "11", "full advice"),
        16: ("DownArrow", "advice", 0, "00", "highlight trade"),
        17: ("Enter", "advice", 1, "00", "trade"),
    },
    "api-E": {
        19: ("Enter", "opening", 0, "10", "symptoms"),
        20: ("Enter", "symptoms", 0, "10", "advice"),
        21: ("Enter", "advice", 0, "11", "full advice"),
        22: ("Enter", "advice", 0, "00", "opening"),
        23: ("Escape", "opening", 0, "10", "exit"),
        42: ("C", "opening", 0, "10", "offer1"),
        43: ("RightArrow", "offer1", 0, "11", "offer2"),
        44: ("Enter", "offer2", 0, "10", "return with follow-up"),
        45: ("B", "return", 0, "10", "exit"),
    },
}


def binding(
    key,
    choices,
    cursor,
    revealing,
    *,
    first=0,
    visible=None,
    open_panel=True,
    offer=False,
    reviewing=False,
    esc=True,
    page=1,
    pages=1,
):
    """Versioned keyboard-only interpretation of the pinned ledger dialogue."""
    if not open_panel or not choices or not 0 <= cursor < len(choices):
        return None
    if key == "F1" and offer:
        return "inspect", choices[cursor]
    if key == "Escape":
        return ("withdraw", "review" if reviewing else "dialogue") if esc or reviewing else None
    if key in ("RightArrow", "PageDown", "LeftArrow", "PageUp"):
        target = page + (1 if key in ("RightArrow", "PageDown") else -1)
        return ("page", str(target)) if 1 <= target <= pages else None
    if key in ("K", "UpArrow", "J", "DownArrow"):
        target = cursor + (1 if key in ("DownArrow", "J") else -1)
        return ("highlight", choices[target]) if 0 <= target < len(choices) else None
    index = cursor if key in ("Enter", "Space") else ALPHABET.find(key) if len(key) == 1 else -1
    if not 0 <= index < len(choices):
        return None
    # Use the addressable response as the target reference even while the key only
    # completes text. A switch in function need not mean that a response moved.
    if revealing:
        return "finish", choices[index]
    if not first <= index < first + (visible if visible is not None else len(choices)):
        return None
    return "select", choices[index]


def classify(left, right, *, sample=True):
    if not sample:
        return "uncertain"
    if not left or not right:
        return "unavailable"
    return ("stable", "changed action", "changed target", "both changed")[
        int(left[0] != right[0]) + 2 * int(left[1] != right[1])
    ]


def expand(line):
    output = []
    for group in line.strip().split(" · "):
        interval, key = group.split()
        ends = [int(i) for i in interval.split("-")]
        require(
            len(ends) <= 2 and ends[0] == len(output) + 1 and ends[-1] >= ends[0],
            "published sequence gap",
        )
        output.extend([key] * (ends[-1] - ends[0] + 1))
    return output


def sequences():
    data = {}
    for route, file in (("api", "Six-Way-Live.md"), ("plan", "Astra-Subscription-Live.md")):
        content = (BASE / "Docs" / file).read_text().split("## Delivered input")[-1]
        if route == "api":
            for arm, sequence in re.findall(r"^\*\*([CDEF])1\*\* &ensp; (.+)$", content, re.M):
                data[route + "-" + arm] = expand(sequence)
        else:
            for arm, sequence in re.findall(
                r"<summary>[^\n]* · ([EF]) · 80 deliveries</summary>\s*\n(1 Digit3 .+)", content
            ):
                data[route + "-" + arm] = expand(sequence)
    require(len(data) == 6 and all(len(v) == 80 for v in data.values()), "missing published lives")
    return data


def dialogue(route, code, base, run, n, choice, prev, result, folder):
    ref = f"{route}/{code}/{n}"
    key, page, cursor, flags, outcome = READINGS[route][n]
    item = read(folder / f"input.{n + 1}")
    req = read(base / "requests" / (choice["draw"] + "-generate.json"))
    images = [run / "views" / (v + ".png") for v in req["request"]["views"]]
    pre = folder / f"before.{n + 1}.png"
    raw = folder / f"{n + 1}.png"
    require(
        req["action"] == choice["action"] == tap(key)
        and choice["source"] == images[-1].stem
        and all(file_hash(p) == p.stem for p in images)
        and file_hash(pre) == item["before"]["sha256"]
        and file_hash(raw) == result["sha256"]
        and item["before"]["ui"] == prev["ui"] == "DialogueOpen"
        and item["pressed"]
        and item["released"]
        and item["batch"] == result["batch"] == n + 1
        and item["keys"] == result["keys"] == [key]
        and item["launch"] == prev["launch"] == result["launch"]
        and prev["visual"]["at"]
        <= item["before"]["at"]
        <= item["queued"]
        <= item["down"]
        <= item["up"]
        <= result["visual"]["at"],
        "dialogue evidence mismatch",
    )
    require(
        result["ui"] == {"trade": "TradeOpen", "exit": "Normal"}.get(outcome, "DialogueOpen"),
        "after-state mismatch",
    )
    left, right = [
        binding(
            key,
            OPTIONS[page],
            cursor,
            f == "1",
            offer=page.startswith("offer"),
            page=2 if page == "offer2" else 1,
            pages=2 if page.startswith("offer") else 1,
        )
        for f in flags
    ]
    return dict(
        id=ref,
        route=route,
        step=n,
        batch=n + 1,
        keys=item["keys"],
        context=page,
        rows=OPTIONS[page],
        highlight=OPTIONS[page][cursor],
        revealing=[x == "1" for x in flags],
        decision=left,
        pre=right,
        verdict=classify(left, right),
        result=outcome,
        family="Enter" if key == "Enter" else "shortcut" if len(key) == 1 else "other",
        host=dict(generation=req["elapsed"], decision=choice["elapsed"]),
        unity=dict(
            age=item["down"] - prev["visual"]["at"],
            gap=item["down"] - item["before"]["at"],
            queued=item["queued"],
            down=item["down"],
            up=item["up"],
            result=result["visual"]["at"],
        ),
        inputs=req["request"]["views"],
        before=file_hash(pre),
        after=file_hash(raw),
        links=[p.as_uri() for p in [*images, pre, raw]],
        consumption=None,
        intent=None,
    )


def fixed(st, old):
    rules = read(old.home / "scoring.json")
    frozen = stages.baseline(st, old)
    book = Ledger(st)
    table = []
    paired = same = 0
    by_arm = defaultdict(dict)
    for d in plan.FIXED[:30]:
        public, _, req, wire = stages.inputs(old, frozen, d)
        api = read(old.home / "requests" / (d.key + "-generate.json"))
        sub = book.replay(d, req, wire)
        require(
            api["request"] == req.record()
            and api["wire"] == digest(provider.encode(req, d, "generate")),
            "historical packet mismatch",
        )
        if api["error"]:
            require(
                d.case == "s01" and d.arm == "F" and d.rep == 1 and api["raw"]["status"] == 429,
                "unexplained absence",
            )
        else:
            paired += 1
            same += int(api["action"] == sub["action"])
        context = rules[d.case]
        for route, reply in (("plan", sub), ("api", api)):
            name = route + "-" + d.arm
            action = reply["action"]
            label = score.classify(context, action)
            table.append(
                dict(
                    case=d.case,
                    route=name,
                    rep=d.rep,
                    valid=not reply["error"],
                    target=context.get("bearing"),
                    interpretation=None,
                    executed=None,
                    **label,
                )
            )
            if action:
                require(by_arm[name].setdefault(d.case, action) == action, "within-case variation")
        for control in score.controls(context, public.actions[-1]):
            action = (
                public.actions[-1]
                if control == "copy"
                else dict(kind="stop", keys=[])
                if control == "stop"
                else tap(control)
            )
            by_arm[control][d.case] = action
    require((same, paired) == (29, 29), "different agreement count")
    summary = {}
    for arm, actions in by_arm.items():
        pairs = [(rules[k], a) for k, a in sorted(actions.items())]
        require(len(pairs) == 7, "incomplete contexts")
        summary[arm] = dict(
            broad=sum(score.classify(r, a)["compatible"] for r, a in pairs),
            strict=score.screen(pairs),
        )
    require(
        summary["DownArrow"]["broad"] == 6 and not any(v["strict"] for v in summary.values()),
        "control scoring drift",
    )
    return dict(paired=paired, same=same, unpaired=1, summary=summary, table=table)


def audit(st, old):
    seq = sequences()
    first = next(
        n for n, items in enumerate(zip(*seq.values(), strict=True), 1) if len(set(items)) > 1
    )
    require(first == 10, "changed opening")
    traces = []
    validated = {}
    for prefix, base, mapping in (
        ("api", old, review.roster(old)),
        ("plan", st, analysis.roster(st)),
    ):
        for code, run in mapping.items():
            details = read(base.home / "records" / (code + ".json"))
            route = prefix + "-" + details["arm"]
            folder = run / "investigator" / rows(run / "launches.jsonl")[0]["info"]["launch"]
            journal = rows(run / "investigator/receipts.jsonl")
            choices = rows(run / "choices.jsonl")
            keys = []
            for n, step in enumerate(details["detail"], 1):
                prev, result = (e["receipt"] for e in journal[n - 1 : n + 1])
                choice = choices[n - 1]
                key = score.notation(choice["action"])
                require(
                    step["step"] == n == choice["step"]
                    and step["mode"] == prev["ui"]
                    and result["keys"] == choice["action"]["keys"]
                    and step["key"] == key
                    and step["batch"] == result["batch"] == choice["batch"] == n + 1,
                    "step misalignment",
                )
                keys.append(key)
                if prev["ui"] == "DialogueOpen":
                    traces.append(
                        dialogue(route, code, base.home, run, n, choice, prev, result, folder)
                    )
            if route in seq:
                require(keys == seq[route], "published record disagrees with receipts")
                validated[route] = digest(canonical(keys))
    require(
        set(validated) == set(seq) and len(traces) == sum(map(len, READINGS.values())),
        "incomplete review",
    )
    counts = defaultdict(Counter)
    for row in traces:
        counts[row["route"].split("-")[0] + "-" + row["family"]][row["verdict"]] += 1
    require(
        [counts[k + "-Enter"]["changed action"] for k in ("plan", "api")] == [6, 3],
        "Enter count mismatch",
    )
    return dict(
        version=2,
        review="informed",
        dialogue=traces,
        counts=counts,
        fixed=fixed(st, old),
        sequences=validated,
        first_divergence=first,
        choices={k: v[:first] for k, v in seq.items()},
    )


def display(data):
    items = []
    for row in data["dialogue"]:
        left, right = row["decision"], row["pre"]
        items.append(
            "<article><h2>"
            + escape(row["id"])
            + " · "
            + row["keys"][0]
            + " · "
            + row["verdict"]
            + "</h2>"
            + "<p>"
            + " / ".join(left)
            + " → "
            + " / ".join(right)
            + " → "
            + row["result"]
            + "</p>"
            + "<p>Unity sample gap %.1f ms. Consumption and intention unknown.</p>"
            % (row["unity"]["gap"] * 1000)
            + "".join(
                f'<a href="{escape(uri)}"><img width="460" alt="{label}" src="{escape(uri)}"></a>'
                for uri, label in zip(
                    row["links"], ("Previous", "Current", "Before", "After"), strict=True
                )
            )
            + "</article>"
        )
    return (
        "<!doctype html><meta charset=utf-8><title>Informed retrospective · V2</title>"
        "<h1>Informed retrospective · Previous, current, before key, result</h1>" + "".join(items)
    ).encode()
