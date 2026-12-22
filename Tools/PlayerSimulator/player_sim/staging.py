"""Operator-side joins. A trial runner only needs its sealed stimuli."""

from . import origins, pixels, player
from .storage import checked_id, digest, file_hash, read, require, safe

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
