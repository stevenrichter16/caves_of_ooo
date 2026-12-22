"""Operator-side joins. A trial runner only needs its sealed stimuli."""

from . import design, displays, origins, pixels, player, replay
from .storage import LEGACY, canonical, checked_id, digest, file_hash, read, require, safe

STATE = ("game", "seed", "character", "zone", "tick", "x", "y", "ui", "inventory", "pools")


def preceding(run, launch, batch, view, viewport):
    """Join the specific completed batch without scanning a journal past the cutoff."""
    require(type(batch) is int and batch > 0, "invalid pre-choice batch")
    path = safe(run / "investigator" / checked_id(launch))
    receipt = read(path / f"done.{batch}")
    raw = safe(path / f"{batch}.png").read_bytes()
    require(
        receipt["batch"] == batch
        and receipt["launch"] == launch
        and receipt["status"] == "driver_completed"
        and not receipt["pending"]
        and receipt["stable"]
        and receipt["sha256"] == digest(raw),
        "ineligible source batch",
    )
    pixels.verify(raw, view, viewport)
    return receipt


def historical(run, step, viewport, profile, cfg):
    public, interest, fingerprint = origins.from_recording(run, step)
    launches = [p for p in safe(run / "investigator").iterdir() if safe(p).is_dir()]
    require(len(launches) == 1, "ambiguous historical launch")
    launch = launches[0].name
    current = preceding(run, launch, step, public.current, viewport)
    if public.previous is not None:
        prior = preceding(run, launch, step - 1, public.previous, viewport)
        require(prior["game"] == current["game"], "cross-game pair")
    require(
        interest == cfg["profiles"][profile]
        and public.present(player.context(), interest).fingerprint() == fingerprint,
        "different archived baseline",
    )
    source = dict(
        kind="archive",
        run=run.name,
        step=step,
        batch=step,
        launch=launch,
        sha256=file_hash(run / "player" / f"{step}.json"),
        original_request=fingerprint,
        start={k: current[k] for k in STATE},
    )
    return public, source


def recheck(cfg, group):
    """Re-link saved packets to the pre-action cutoff and raw launches, separately from scoring."""
    from . import measurements

    require(group in design.GROUPS, "unknown group")
    folder = design.STUDY / "origins" / group
    seeds = {}
    for entry in sorted(safe(folder).iterdir()):
        if entry.name == "excluded.json":
            continue
        packet, r = displays.supplied(folder, entry.name)
        src = r["source"]
        viewport = r["viewport"]
        if src["kind"] == "archive":
            raw = LEGACY / "functional-v1" / checked_id(src["run"])
            actual, basic = historical(raw, src["step"], viewport, r["profile"], cfg)
        elif src["kind"] == "operator-staged":
            run = design.STUDY / checked_id(src.get("group", "r01")) / checked_id(src["run"])
            actual, basic = measurements.exposure(run, src["batch"])
            path = run / "investigator" / checked_id(src["launch"])
        else:
            require(False, "unverified source kind")
        require(
            actual == packet and all(src[k] == v for k, v in basic.items()),
            "different pre-action evidence",
        )
        if group == "g02":
            spec = src["mockup"]
            prior, current = r["frames"]["cue"]
            require(
                prior == r["frames"]["normal"][0]
                and spec["original"] == digest(packet.current)
                and spec["alternate"] == current,
                "cue changed the wrong image",
            )
            alt = replay.image(entry, current)
            details = displays.verify_cue(packet.current, alt, spec["region"])
            require(canonical(details) == canonical(spec["difference"]), "cue bounds differ")
            if "copy" in spec:
                require(
                    displays.raster(packet.current).crop(spec["copy"]).tobytes()
                    == displays.raster(alt).crop(spec["region"]).tobytes(),
                    "different footer",
                )
        if group == "g03":
            require(src["kind"] == "operator-staged", "no live render")
            meta = src["renderings"]
            arms, details = displays.weather_pair(
                path,
                src["batch"],
                viewport,
                packet,
                split_x=meta["split_x"],
                changed=meta["changed"],
            )
            require(meta == details, "unmatched weather draws")
            for arm, pair in arms.items():
                for sha, png in zip(r["frames"][arm], pair, strict=True):
                    pixels.verify(png, replay.image(entry, sha), viewport)
        if group == "g04":
            require(src["kind"] == "operator-staged", "no measured refresh")
            meta = src["refresh"]
            prior, current = r["frames"]["refresh"]
            require(
                meta["batch"] == src["batch"] + 1
                and prior == r["frames"]["normal"][0]
                and file_hash(path / f"before.{meta['batch']}.png") == meta["raw"],
                "wrong refresh boundary",
            )
            pixels.verify(
                displays.refresh(path, meta["batch"], viewport),
                replay.image(entry, current),
                viewport,
            )
        seeds[entry.name] = src["start"]["seed"]
    return seeds
