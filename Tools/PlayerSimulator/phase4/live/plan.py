"""The exact accepted offline roster, including all unused positions."""

from dataclasses import asdict

from phase4 import plan as proposal
from player_sim.storage import canonical, digest, require

STUDY = proposal.STUDY
GRANT = "coo-campaign2-p4-first-20261224"
SEED = 44031
LIMITS = dict(proposal.LIMITS, attempts=300, api_usd=0, preflights=2, missing_success_usage=0)
SLOTS = tuple(proposal.roster())
BY_ID = {s.id: s for s in SLOTS}
SLOT_HASH = "a5bcf50d6ded1435d2bfb056607f75fb46d6df9a4ac5a139bd173487d6236e2f"
DESIGN = "91c1de5a46bb17e317b91ce172e7ca9d9368b3c248ef610a3a2e51483e4da65e"
GAME = "6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8"
SCRIPTS = "f1354ac79939fd1df0c3f7d1da40850829dc8780458e2184438979c9d27d7bf1"
PLAN = {
    "study": STUDY,
    "grant": GRANT,
    "model": "gpt-6.3-astra",
    "game": GAME,
    "limits": LIMITS,
    "boundaries": ["before-pilot", "between-lives", "after-lives", "after-pair", "after-final"],
    "roster": SLOT_HASH,
    "design": DESIGN,
    "policy_seed": SEED,
    "transport": "A1",
}
PIN = "8b57d54e3c9ae6976a7248fdebe441c0cb51d12b28bdef80aa1dde9c5b02222b"
ORDER = ("preflight-1", "preflight-2", "isolation", "pilot", "life-free", "transfer", "frozen")
SETTLING = {
    "protocol": "strict-mac-1",
    "minimum": 26,
    "quiet": 6,
    "timeout": 50,
    "step": 0.20,
    "max_gap": 1.5,
}


def check():
    dry = proposal.report()
    require(
        STUDY == "c2-p4-first-v1"
        and GAME == dry["game"]
        and PLAN["model"] == dry["model"]
        and digest(canonical(PLAN)) == PIN
        and dry["design"] == DESIGN
        and dry["roster"] == digest(canonical([asdict(s) for s in SLOTS])) == SLOT_HASH
        and len(BY_ID) == len(SLOTS) == LIMITS["attempts"] == LIMITS["requests"] == 300
        and all(not LIMITS[k] for k in ("credits", "retries", "usd", "api_usd"))
        and LIMITS["seconds"] == 28800
        and LIMITS["known_tokens"] == 1_600_000,
        "changed Phase 4 limits or positions",
    )
    return SLOT_HASH
