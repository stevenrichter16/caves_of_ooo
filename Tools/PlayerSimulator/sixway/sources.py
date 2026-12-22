"""Seal development contexts from exact pre-choice cutoffs, without sampling or outcome access."""

from dataclasses import asdict

from player_sim import displays, local, measurements, origins, player, staging
from player_sim.storage import (
    LEGACY,
    ROOT,
    atomic,
    canonical,
    checked_id,
    config,
    digest,
    file_hash,
    new_dir,
    read,
    require,
    rows,
)
from .design import PLAN, preflight, static_order, request
from .provider import encode

PRIOR = ROOT / "study-v15"


def source(pair):
    group, key = pair
    cfg = config()
    if group == "a01":
        lives = [
            ROOT / "pilot-v15" / checked_id(x["run"])
            for x in rows(ROOT / "pilot-v15/roster.jsonl")
            if x["pilot_assignment"] == group
        ]
        require(len(lives) == 1 and key in (18, 47), "unregistered repetition source")
        public, meta = staging.historical(lives[0], key, [1280, 800], "curious", cfg)
        return public, meta, [1280, 800], "curious"
    require(group in ("g01", "g03", "g05"), "unknown prior source")
    folder = PRIOR / "origins" / group
    public, rec = displays.supplied(folder, checked_id(key))
    src = rec["source"]
    viewport, profile = rec["viewport"], rec["profile"]
    req = public.present(player.context(), cfg["profiles"][profile])
    if group == "g01":
        run = LEGACY / "functional-v1" / checked_id(src["run"])
        actual, meta = staging.historical(run, src["step"], viewport, profile, cfg)
        for rep in (1, 2, 3):
            prior = PRIOR / group / (group + "-" + key + f"-c{rep}a")
            record = read(prior / "before.json")
            require(
                record["request"] == req.record()
                and record["digest"] == req.fingerprint()
                and record["wire"] == digest(local.payload(req, record["options"]))
                and canonical(read(prior / "wire.json")) == local.payload(req, record["options"]),
                "g01 baseline changed",
            )
    else:
        run = PRIOR / "r01" / checked_id(src["run"])
        actual, meta = measurements.exposure(run, src["batch"])
        for i, img in enumerate((public.previous, public.current)):
            staging.preceding(run, src["launch"], src["batch"] - 1 + i, img, viewport)
    require(actual == public and all(meta[k] == src[k] for k in meta), "pre-choice join mismatch")
    return public, meta, viewport, profile


def audit_old(key):
    require(set(key) == {f"s{i:02}" for i in range(1, 13)}, "incomplete private key")
    packets = {}
    for name, rule in sorted(key.items()):
        if name in PLAN["controlled"]:
            continue
        packets[name] = source(rule["source"])
    require(
        len({digest(p.current) for p, _, _, _ in packets.values()}) == len(packets),
        "duplicate context",
    )
    return packets


def enroll(store, key):
    preflight()
    checked = audit_old(key)
    folder = new_dir(store.home / "cases")
    new_dir(store.home / "requests")
    atomic(store.home / "scoring.json", key)
    seals = {}
    for case, (public, src, dimensions, profile) in checked.items():
        seals[case] = origins.seal(folder, case, public, dimensions, profile, src)
    store.journal("assignments").write(
        "enrolled", protocol=preflight(), seals=seals, score=file_hash(store.home / "scoring.json")
    )


def read_case(home, case):
    public, info = displays.supplied(home / "cases", case)
    return public, info["profile"]


def registration(store, controlled, *, verify_origins=False):
    entry = store.journal("assignments").items[0]
    record = entry["data"]
    home = store.home
    require(
        entry["kind"] == "enrolled"
        and record["score"] == file_hash(home / "scoring.json")
        and record["protocol"] == preflight(),
        "study definition changed",
    )
    seals = dict(record["seals"])
    if controlled:
        seals.update(controlled)
    if verify_origins:
        for name, (pkt, src, vp, profile) in audit_old(read(home / "scoring.json")).items():
            current, info = displays.supplied(home / "cases", name)
            require(
                current == pkt
                and info["source"] == src
                and info["viewport"] == vp
                and info["profile"] == profile,
                "historical source changed",
            )
    packets = {}
    for case, seal in seals.items():
        require(origins.load(home / "cases", case)[1] == seal, "unsealed inputs")
        packets[case] = read_case(home, case)
    draws = []
    for draw in static_order():
        if draw.case not in packets:
            require(draw.case in PLAN["controlled"], "required case absent")
            draws.append(dict(draw=asdict(draw), available=False))
            continue
        public, profile = packets[draw.case]
        req = request(public, profile, draw)
        methods = ["generate"] if draw.provider == "Q" else ["generate", "count"]
        draws.append(
            dict(
                draw=asdict(draw),
                available=True,
                request=req.fingerprint(),
                operations={op: digest(encode(req, draw, op)) for op in methods},
            )
        )
    return dict(protocol=record["protocol"], score=record["score"], sources=seals, draws=draws)
