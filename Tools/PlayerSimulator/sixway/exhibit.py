"""Private, offline review of *closed* lives. No copies of the game images."""

import json
from pathlib import Path

from player_sim.storage import atomic, checked_id, digest, file_hash, read, require, rows, safe
from . import experiment as xp, review
from .design import ARMS, PROVIDERS
from .score import notation
from .space import MIB, TARGET

LIMIT = 4 * MIB


def visible_page(runs):
    """A separate document containing no arm, notes, clocks, ledger or operator facts."""
    links = "".join(
        f'<li><a href="../{checked_id(folder.name)}/visible.html">Open {checked_id(code)}</a></li>'
        for code, folder in runs.items()
    )
    return (
        """<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline';
base-uri 'none'; form-action 'none'">
<title>Visible play · Caves of Ooo</title>
<style>
body{max-width:42rem;margin:12vh auto;padding:0 1rem;background:#11191b;color:#eff3ec;font:17px/1.6 system-ui}
h1{font:2.5rem Georgia,serif;margin:0}small{color:#9ac4be}ul{display:grid;grid-template-columns:repeat(auto-fit,minmax(8rem,1fr));gap:12px;list-style:none;padding:0}
a{display:block;background:#1e2c2e;color:#8de0ce;padding:12px 16px;border-radius:6px;text-align:center}
a:is(:hover,:focus){background:#325052;color:white}
</style>
<main><small>CAVES OF OOO &nbsp; / &nbsp; PRIVATE REVIEW</small><h1>Visible play</h1>
<p>Inspect the screens and inputs in each recording. Note the step where a control appears,
how the player responds, and what you can see next. Keep your own notes separately.
Review the measurements only after this pass.</p><ul>"""
        + links
        + "</ul></main></html>\n"
    ).encode()


def project(run, seal, facts):
    """Join only validated positions, without embedding engine receipts or model replies."""
    base = "../" + checked_id(run.name) + "/"
    launch = checked_id(rows(run / "launches.jsonl")[0]["info"]["launch"])
    source = "investigator/" + launch + "/"
    steps = []
    require(facts["notes"] == seal["sha256"], "unmatched visible observations")
    for i, (v, m) in enumerate(zip(seal["evidence"], facts["detail"], strict=True), 1):
        n = i + 1
        require(
            v["step"] == m["step"] == i
            and v["batch"] == m["batch"] == n
            and notation(v["action"]) == m["key"]
            and (i == 1 or v["before"] == seal["evidence"][i - 2]["after"]),
            "inconsistent step",
        )
        timing = m["timing"]
        pre = None
        if v["action"]["keys"]:
            pre = source + f"before.{n}.png"
            receipt = read(run / source / f"input.{n}")
            require(
                receipt["batch"] == n
                and receipt["keys"] == v["action"]["keys"]
                and file_hash(run / pre) == receipt["before"]["sha256"]
                and "age" in timing,
                "unmatched last pre-key view",
            )
        else:
            require("age" not in timing, "spurious key-down")
        steps.append(
            dict(
                before="views/" + checked_id(v["before"]) + ".png",
                after="views/" + checked_id(v["after"]) + ".png",
                pre=pre,
                key=m["key"],
                note=v["observation"],
                timing=timing,
                mode=m["mode"],
                result=m["after"],
                ticks=m["tick"],
                moved=m["moved"],
                changed=m["panels"],
                effects=m["effects"],
                wet=m["wet"],
            )
        )
    arm = facts["arm"]
    provider, revised = ARMS[arm]
    choices = rows(run / "choices.jsonl")
    terminal = choices[-1]["step"] if choices and choices[-1]["batch"] is None else None
    require(
        len(choices) == len(steps) + int(terminal is not None)
        and (terminal is None or terminal == len(steps) + 1)
        and all(c["batch"] == i + 2 for i, c in enumerate(choices[: len(steps)])),
        "terminal input was not withheld",
    )
    return dict(
        code=checked_id(facts["code"]),
        base=base,
        source=source,
        arm=arm,
        model=PROVIDERS[provider],
        revised=revised,
        rep=facts["rep"],
        cap=facts["cap"],
        stop=facts["stop"],
        terminal=terminal,
        steps=steps,
    )


def html(lives):
    data = json.dumps(lives, allow_nan=False, ensure_ascii=True, separators=(",", ":"))
    template = Path(__file__).with_name("exhibit.html").read_text(encoding="utf-8")
    require(template.count("REVIEW_DATA") == 1, "invalid template")
    return template.replace("REVIEW_DATA", data.replace("<", "\\u003c")).encode()


def pages(store):
    # The checked join must already exist. Never create or edit an observation here.
    require(xp.log(store, "joined") and review.verify(store), "finish the joined review first")
    runs = review.roster(store)
    lives = []
    for code, run in runs.items():
        seal = read(run / "observer/sealed.json")
        facts = read(store.home / "records" / (code + ".json"))
        require(facts["code"] == code, "wrong life")
        lives.append(project(run, seal, facts))
    return {"visible.html": visible_page(runs), "index.html": html(lives)}


def verify(store, expected=None):
    (record,) = xp.log(store, "review-pages")
    if expected is None:
        expected = pages(store)
    require(
        record["size"] == sum(len(data) for data in expected.values())
        and record["hashes"] == {name: digest(data) for name, data in expected.items()}
        and all(file_hash(store.home / "records" / k) == v for k, v in record["hashes"].items()),
        "changed review pages",
    )
    return record["size"]


def publish(store, space):
    store.validate(idle=True)
    content = pages(store)
    if xp.log(store, "review-pages"):
        return verify(store, content)
    size = sum(len(data) for data in content.values())
    require(size <= LIMIT, "optional review too large")
    current = sum(space.sample()[0].values())
    require(current + LIMIT <= TARGET, "preserve space for evidence")
    space.check("review-pages", LIMIT, persistent=current + LIMIT)
    files = {key: safe(store.home / "records" / key) for key in content}
    for key, path in files.items():
        require(
            not path.exists() or file_hash(path) == digest(content[key]), "existing file conflict"
        )
    for key, path in files.items():
        if not path.exists():
            atomic(path, content[key])
    store.journal("assignments").write(
        "review-pages", hashes={k: digest(v) for k, v in content.items()}, size=size
    )
    space.boundary("review-published")
    return verify(store, content)
