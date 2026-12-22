"""Visible sequence review. The observer accepts only the public timeline and notes."""

from dataclasses import asdict

from .storage import atomic, canonical, digest, now, read, require


def observe(sequence, notes):
    index = {str(e.step) for e in sequence}
    require(
        type(notes) is dict
        and all(k in index and type(v) is str and len(v) <= 1200 for k, v in notes.items()),
        "unlinked observation",
    )
    return [
        dict(
            **asdict(e),
            changed=e.before != e.after,
            observation=notes.get(str(e.step), ""),
            intent="unknown",
        )
        for e in sequence
    ]


def seal(folder, sequence, notes):
    path = folder / "sealed.json"
    evidence = observe(sequence, notes)
    atomic(
        path,
        dict(
            utc=now(),
            scope="views and inputs only",
            evidence=evidence,
            sha256=digest(canonical(evidence)),
        ),
    )


def verify(folder, sequence):
    sealed = read(folder / "sealed.json")
    notes = {str(r["step"]): r["observation"] for r in sealed["evidence"]}
    require(
        observe(sequence, notes) == sealed["evidence"]
        and digest(canonical(sealed["evidence"])) == sealed["sha256"],
        "observer seal mismatch",
    )
    return sealed
