"""Exploratory offline measurements. The scripts never sent a view for inference.

These regions describe the captured interface after observation. They are only
measurement windows. Neither policy receives bounds, tags, private state or scores.
"""

from collections import Counter
from dataclasses import dataclass

from PIL import Image, ImageChops

from campaign2 import attention, capture, recount, scripts
from player_sim import investigator
from player_sim.storage import digest, read, require

WINDOWS = {
    "log": (934, 610, 1280, 800),
    "guide": (0, 0, 932, 42),
    "focus": (934, 126, 1280, 241),
    "map_and_panels": (0, 42, 932, 672),
    "action_bar": (0, 672, 932, 800),
}


def mask(left, right):
    require(left.mode == right.mode == "RGB" and left.size == right.size, "incomparable images")
    r, g, b = ImageChops.difference(left, right).split()
    return ImageChops.lighter(ImageChops.lighter(r, g), b)


def sample(raster):
    histogram = raster.histogram()
    return dict(
        different=sum(histogram[1:]),
        over_eight=sum(histogram[9:]),
        maximum=raster.getextrema()[1],
        bounds=raster.getbbox(),
    )


def difference(before, after, windows=WINDOWS):
    raster = mask(attention.decode(before), attention.decode(after))
    return dict(
        **sample(raster),
        regions={k: sample(raster.crop(box))["different"] for k, box in windows.items()},
    )


def native(boxes, region):
    """Geometric support only. Pixels outside may still be intelligible."""
    area = Image.new("L", attention.VIEW)
    for box in boxes:
        area.paste(1, tuple(box))
    clipped = area.crop(region)
    return [clipped.histogram()[1], clipped.width * clipped.height]


@dataclass
class Script:
    proof: dict
    frames: dict
    marks: dict
    directory: object

    @classmethod
    def open(cls, run):
        pb = capture.Playback(run)
        data = read(run / "handoff.json")["setup"]
        return cls(
            data,
            {
                n: scripts.Frame(
                    pb.receipts[n], read(pb.directory / f"evidence.{n}"), pb.recorded[n][2]
                )
                for n in range(2, len(pb.receipts))
            },
            data["marks"],
            pb.directory,
        )

    def at(self, name):
        return self.frames[self.marks[name]]


def pair(left, right):
    """Exact fingerprint check first. No tolerance, cropping or realignment for scoring."""
    verdict = scripts.witnesses(left.proof, right.proof)
    rows = {}
    for key in ("aligned", "exposure", "after_one", "after_two"):
        offset = {"after_one": 1, "after_two": 2}.get(key, 0)

        def at(script):
            return script.frames[script.marks["exposure"] + offset] if offset else script.at(key)

        a, b = at(left), at(right)
        fields = scripts.differing(scripts.signature(a), scripts.signature(b))
        delta = difference(a.view, b.view)
        rows[key] = dict(
            fields=fields,
            same_raw=a.receipt["sha256"] == b.receipt["sha256"],
            same_view=a.view == b.view,
            ui=[a.ui, b.ui],
            rain=[a.receipt["visual"]["drops"], b.receipt["visual"]["drops"]],
            interrupted=attention.interruption(a.view, b.view)["interrupt"],
            **delta,
        )
    return dict(matched=verdict["matched"], differences=verdict["differences"], probes=rows)


def preview(raw):
    """Apply the frozen initial policy once to the public observation."""
    full, _ = attention.Attention(False).view(raw, [])
    require(full.current == raw and full.previous is None, "baseline projection changed")
    limited, meta = attention.Attention(True).view(raw, [])
    boxes = meta["boxes"]
    return dict(
        boxes=boxes,
        native={k: native(boxes, box) for k, box in WINDOWS.items()},
        reduced=difference(raw, limited.current),
        presented=digest(limited.current),
    )


def key_changes(script):
    """Apply Queue 1 without issuing a queue. Exclude boot and capture-only transitions."""
    data = []
    for n, frame in script.frames.items():
        if n < 3 or not frame.receipt["keys"]:
            continue
        before = script.frames[n - 1]
        flag = attention.interruption(before.view, frame.view)
        if before.ui != frame.ui:
            change = "panel"
        elif before.evidence["cursor"] != frame.evidence["cursor"]:
            change = "selection"
        else:
            change = "other"
        data.append(
            dict(
                step=n - 1,
                group=change,
                key="+".join(frame.receipt["keys"]),
                before=before.ui,
                after=frame.ui,
                **flag,
            )
        )
    return data


def log_trace(s):
    direction, menu, after = [s.frames[n] for n in (4, 5, 6)]
    group = (direction, menu, after)
    return dict(
        states=[f.ui for f in group],
        keys=[f.receipt["keys"] for f in group],
        turns=[f.receipt["tick"] for f in group],
        guide=[f.receipt["visual"]["guide"] for f in group],
        same_message=len({f.evidence["logs"][-1] for f in group}) == 1,
        menu_change=difference(direction.view, menu.view),
        closed_change=difference(direction.view, after.view),
        interrupted=attention.interruption(direction.view, after.view),
    )


def menu(frame):
    evidence = frame.evidence
    return dict(
        owner=evidence["target"].split("|")[-1],
        shortcuts=[item.split("|")[:2] for item in evidence["items"]],
        water=investigator.volume(frame.receipt),
        selected=evidence["cursor"],
    )


def detail(script):
    start = script.at("exposure")
    page = script.frames[start.n + 1]
    end = script.frames[start.n + 2]
    return dict(
        initial=start.ui,
        count=len(start.evidence["items"]),
        after=page.ui,
        reading=page.evidence["reader"],
        back=end.ui,
        same_items=start.evidence["items"] == end.evidence["items"],
        same_cursor=start.evidence["cursor"] == end.evidence["cursor"],
        same_inventory=start.receipt["inventory"]
        == page.receipt["inventory"]
        == end.receipt["inventory"],
    )


def analyze(roster):
    source = {
        name: Script.open(path) for name, (unit, path) in roster.items() if unit.startswith("test-")
    }
    matches = {
        world: pair(source["test-a-" + world], source["test-b-" + world]) for world in ("w1", "w2")
    }
    present = {
        name: preview(s.at("exposure").view)
        for name, s in source.items()
        if name.endswith(("-w1", "-w2"))
    }
    changes = {k: key_changes(s) for k, s in source.items()}
    by = Counter((v["group"], v["interrupt"]) for rows in changes.values() for v in rows)
    totals = {
        g: dict(triggered=by[g, True], unchanged=by[g, False])
        for g in ("panel", "selection", "other")
    }
    trace = {k: log_trace(v) for k, v in source.items() if k.endswith(("-w1", "-neighbor"))}
    neighbor = source["test-a-neighbor"]
    first, second = neighbor.at("chat"), neighbor.at("exposure")
    shift = dict(
        one=menu(first),
        two=menu(second),
        same_key=first.receipt["keys"] == second.receipt["keys"],
        same_target=first.evidence["target"] == second.evidence["target"],
        inventory_equal=first.receipt["inventory"] == second.receipt["inventory"],
        previous_and_relocated=attention.interruption(
            neighbor.at("previous").view, neighbor.at("relocation").view
        ),
        one_and_two=attention.interruption(first.view, second.view),
    )
    dialog = source["test-a-conversation"]
    opened = dialog.at("exposure")
    n = opened.n + 1
    _, _, info = recount.press(dialog.directory, n)
    shown = opened.evidence["dialogue"]
    observed = dialog.frames[n].evidence["handler"]
    info.update(
        displayed=shown["count"],
        handled=observed["count"],
        total=shown["total"],
        choices=shown["visible"],
    )
    # Do not expose player or conversation content in the terminal.
    for k in ("before", "effective"):
        info.pop(k, None)
    details = {k: detail(v) for k, v in source.items() if k.endswith("-w2")}
    listing = source["test-a-list"]
    choices = [listing.frames[i] for i in range(listing.marks["pile"], max(listing.frames) + 1)]
    list_result = dict(
        cursor=[c.evidence["cursor"] for c in choices],
        item_counts=[len(c.evidence["items"]) for c in choices],
        same_inventory=all(
            c.receipt["inventory"] == choices[0].receipt["inventory"] for c in choices
        ),
    )
    return dict(
        scope="post hoc scripted controls only",
        unsealed="test-b-w2",
        pairs=matches,
        initial_attention=present,
        queue=changes,
        summary=totals,
        log=trace,
        switch=shift,
        withdrawal=info,
        inspection=details,
        list=list_result,
    )
