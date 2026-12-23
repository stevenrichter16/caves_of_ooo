"""Game-only controlled images. No state-derived text enters a player request."""

from dataclasses import dataclass
from itertools import product

from PIL import ImageChops

from player_sim.controls import tap
from player_sim.origins import Public
from player_sim.storage import atomic, canonical, digest, file_hash, read, require, rows
from sixway.experiment import log

from . import attention, contract, dispatch, engine, plan, scripts

W, H = contract.VIEW
# Map only. Exclude the sidebar, hotbar, guidance and every substituted cue pixel.
MAP = (4, 48, 932, 634)
STATES = ("absent", "present")
BACKGROUND = ("still", "moving")
SLOTS = tuple(s for s in plan.SLOTS if s.block in (1, 2))


@dataclass(frozen=True)
class Input:
    public: Public
    context: dict

    def record(self, st, *, creating):
        p = self.public

        def key(data):
            if not data:
                return None
            if creating:
                return st.blob(data)
            require(st.image(digest(data)) == data, "unavailable registered stimulus")
            return digest(data)

        return dict(
            current=key(p.current),
            previous=key(p.previous),
            history=list(p.actions),
            context=self.context,
        )


def frame(run, n):
    (row,) = [
        e
        for e in rows(run / "decisions.jsonl")
        if e["batch"] == n and e["event"] == "driver_completed"
    ]
    folder = run / "investigator" / row["launch"]
    receipt = read(folder / f"done.{n}")
    detail = read(folder / f"evidence.{n}")
    from player_sim.replay import verified_view

    require(
        receipt["sha256"] == detail["sha256"] == row["frame"] == file_hash(folder / f"{n}.png")
        and detail["readOnly"]
        and detail["ready"],
        "invalid source",
    )
    return scripts.Frame(receipt, detail, verified_view(run, row, contract.VIEW))


def regions(setting, box):
    require(len(box) == 4 and all(type(n) is int for n in box), "non-integral cue")
    x, y, x2, y2 = box
    require(
        0 <= x < x2 <= W
        and 0 <= y < y2 <= H
        and (
            (
                setting == "direction"
                and x >= 932
                and y >= 235
                and 60 <= x2 - x
                and 10 <= y2 - y <= 180
            )
            or (
                setting == "context"
                and x2 <= 948
                and y >= 42
                and x2 - x >= 380
                and 45 <= y2 - y <= 568
            )
        ),
        "unregistered cue region",
    )
    return tuple(box)


def difference(a, b):
    delta = ImageChops.difference(a, b)
    mask = ImageChops.lighter(
        ImageChops.lighter(delta.getchannel(0), delta.getchannel(1)), delta.getchannel(2)
    ).point(lambda v: 255 if v else 0)
    return mask, dict(count=mask.histogram()[255], mask=digest(mask.tobytes()))


def compose(setting, box, before, now, moving):
    """Only two orthogonal pixel operations. The current raster is never edited."""
    box = regions(setting, box)
    current = attention.decode(now)
    prior = attention.decode(before)
    motion = attention.decode(moving)
    absent = current.copy()
    if setting == "direction":
        # Remove only the text of the new log entry. Reflow would leak chronology.
        count, bg = max(current.crop(box).getcolors(maxcolors=W * H))
        if count < 0.40 * (box[2] - box[0]) * (box[3] - box[1]):
            return {}, dict(missing="no uniform cue background")
        absent.paste(bg, box)
    else:
        # Use the earlier view of this same scene underneath the popup.
        absent.paste(prior.crop(box), box)
    changed = current.copy()
    changed.paste(motion.crop(MAP), MAP)
    changed.paste(current.crop(box), box)
    both = changed.copy()
    both.paste(absent.crop(box), box)
    a, cue = difference(current, absent)
    b, weather = difference(current, changed)
    require(
        ImageChops.multiply(a, b).getbbox() is None
        and difference(absent, both)[1] == weather
        and difference(changed, both)[1] == cue,
        "motion, cue or UI confound",
    )
    details = dict(
        cue=cue,
        motion=weather,
        box=list(box),
        map=list(MAP),
        current=digest(now),
        original=digest(before),
        other_phase=digest(moving),
        controlled=True,
        history="C" if setting == "direction" else "Numpad7",
    )
    if cue["count"] < 25 or weather["count"] < 50:
        return {}, dict(details, missing="insufficient separated variation")
    result = {}
    for state, ambient in product(STATES, BACKGROUND):
        prior = {
            ("present", "still"): None,
            ("present", "moving"): changed,
            ("absent", "still"): absent,
            ("absent", "moving"): both,
        }[state, ambient]
        earlier = now if prior is None else attention.png(prior)
        result[f"{setting}-{state}-{ambient}"] = Input(
            Public(earlier, now, (tap(details["history"]),)), {}
        )
    return result, details


def change_sources(st, layout):
    run, result = engine.record(st, "controls", "cue")
    setup = result["setup"]
    if not setup["available"]:
        return {}, dict(missing="command check unavailable")
    refs = {k: frame(run, n) for k, n in setup["marks"].items()}
    data, info = {}, {}
    for name, earlier, ui in (
        ("direction", "normal", "AwaitingTalkDirection"),
        ("context", "direction", "WorldActionMenuOpen"),
    ):
        if not layout[name]:
            info[name] = dict(missing="cue not separable")
            continue
        now = refs[name + "-24"]
        later = refs[name + "-71"]
        before = refs[earlier + "-24"]
        observed = refs[name]
        comparable = (
            "map",
            "schedule",
            "nearby",
            "state",
            "ui",
            "cursor",
            "target",
            "items",
            "reader",
            "modal",
        )
        values = [scripts.signature(f) for f in (now, later, observed)]
        if not (
            now.ui == ui
            and all(f.receipt["visual"]["drops"] for f in (now, later))
            and now.evidence["weatherSample"] == later.evidence["weatherSample"] >= 0
            and [f.receipt["visual"]["phase"] for f in (now, later)] == [24, 71]
            and all(all(v[k] == values[0][k] for k in comparable) for v in values)
        ):
            info[name] = dict(missing="no comparable animation and command")
            continue
        cases, details = compose(name, layout[name], before.view, now.view, later.view)
        info[name] = dict(
            details,
            simulation_tick=now.receipt["tick"],
            presentation_tick=now.evidence["weatherSample"],
            raw=[f.receipt["sha256"] for f in (before, now, later)],
            checks=[observed.n, refs["verified"].n],
        )
        data.update(cases)
    return data, info


def native_frames(index, setup, fetch):
    marks = setup["marks"]
    sources = {}
    meta = dict(
        expected=[scripts.CROPS[index - 1], scripts.STAGES[index - 1]],
        submitted=[W, H],
        source=[W, H],
        scale=1,
        provider_resize=None,
        conditions={},
    )
    if "native" not in marks:
        return {}, dict(meta, missing="no field")
    first = fetch(marks["native"])
    e = first.evidence
    services = e.get("services") or []
    meta["render"] = services
    if services[:2] != [meta["expected"][0], str(meta["expected"][1])]:
        return {}, dict(meta, missing="missing crop or unverified age")
    if not all(s in services for s in ("visible|True", "flat|True", "owner|True")) or not any(
        field.startswith("foreground|") for field in services
    ):
        return {}, dict(meta, missing="missing paint or occlusion")
    x, y = e["screenX"], e["screenY"]
    if not (8 <= x < W - 8 and 12 <= y < H - 12):
        return {}, dict(meta, missing="offscreen")
    meta["position"] = [x, y]
    tile = attention.decode(first.view).crop((x - 8, y - 12, x + 8, y + 12))
    meta["native_patch"] = digest(tile.tobytes())
    for condition in plan.VIEWS:
        label = f"plant{index:02d}-{condition}"
        if condition not in marks:
            meta["conditions"][condition] = dict(missing="no capture")
            continue
        f = fetch(marks[condition])
        d = f.evidence
        if condition == "focus" and (
            f.ui != "LookMode" or d.get("focus") != f"{e['gridX']},{e['gridY']}"
        ):
            meta["conditions"][condition] = dict(missing="focus misplaced")
            continue
        if condition == "examine":
            menu = fetch(marks["menu"])
            if not (
                d["reader"]
                and scripts.has(menu, "x", "Examine")
                and (menu.evidence.get("target") or "").endswith("|" + services[0])
            ):
                meta["conditions"][condition] = dict(missing="wrong or absent reader")
                continue
        meta["conditions"][condition] = dict(
            raw=f.receipt["sha256"],
            batch=f.n,
            reported_position=[d.get("screenX"), d.get("screenY")],
        )
        sources[label] = Input(Public(None, f.view, ()), dict(position=[x, y]))
    return sources, meta


def collect(st, layout):
    require(set(layout) == set(plan.CASES), "missing settings")
    data, change = change_sources(st, layout)
    crops = {}
    for i in range(1, 11):
        name = f"plant{i:02d}"
        run, record = engine.record(st, "field-a" if i <= 5 else "field-b", name)
        cases, meta = native_frames(i, record["setup"], lambda n: frame(run, n))
        data.update(cases)
        crops[name] = meta
    return data, dict(change=change, crops=crops)


def catalog(st, layout, *, creating=False):
    data, details = collect(st, layout)
    sources = {key: item.record(st, creating=creating) for key, item in data.items()}
    order = []
    for s in SLOTS:
        item = data.get(s.origin)
        sha = digest(contract.encode(s, item.public, **item.context)[1]) if item else None
        order.append(dict(slot=s.id, origin=s.origin, wire=sha))
    return data, dict(version=1, layout=layout, details=details, sources=sources, order=order)


def freeze(st, layout):
    require(not log(st, "stimuli"), "cannot refreeze")
    _, record = catalog(st, layout, creating=True)
    path = st.home / "records/stimuli.json"
    atomic(path, record)
    st.journal("assignments").write("stimuli", digest=file_hash(path))
    return dict(available=sum(bool(r["wire"]) for r in record["order"]), registered=len(SLOTS))


def frozen(st):
    path = st.home / "records/stimuli.json"
    (stamp,) = log(st, "stimuli")
    require(stamp == dict(digest=file_hash(path)), "altered registration")
    loaded = read(path)
    data, expected = catalog(st, loaded["layout"])
    require(loaded == expected, "fixed stimulus replay mismatch")
    return data


def fixed(runner, block):
    st, book = runner.store, runner.book
    data = frozen(st)
    for role in ("notice", "change") if block == 1 else ("crop",):
        order = [s for s in SLOTS if s.role == role]
        require(order[0] == book.next, "wrong fixed category")
        for s in order:
            if s.origin not in data:
                book.skip(s, "unavailable")
                continue
            source = data[s.origin]
            runner.decide(s, source.public, **source.context)
        seal = role_proof(book, order)
        st.journal("assignments").write("fixed", role=role, seal=seal)
        print("Sealed", role, len(order), "slots", flush=True)


def role_proof(book, order):
    return digest(canonical([[s.id, book.skips.get(s.id), book.receipts.get(s.id)] for s in order]))


def audit(book):
    checked = []
    first = plan.SLOTS[0]
    if first.id in book.attempts:
        dispatch.replay(book, first, contract.pilot())
        checked.append(first.id)
    if not log(book.store, "stimuli"):
        require(not any(s.id in book.attempts for s in SLOTS), "unregistered objective")
        return checked
    data = frozen(book.store)
    for s in SLOTS:
        if s.id in book.attempts:
            item = data[s.origin]
            dispatch.replay(book, s, item.public, **item.context)
            checked.append(s.id)
        elif s.id in book.skips:
            require(s.origin not in data and book.skips[s.id] == "unavailable", "invalid exclusion")
    for stamp in log(book.store, "fixed"):
        order = [s for s in SLOTS if s.role == stamp["role"]]
        require(order and role_proof(book, order) == stamp["seal"], "fixed response order")
    return checked
