"""One compatibility check, one independent free life, no contingency positions."""

from dataclasses import asdict

from p4_acquisition.contract import VERSION
from phase4 import plan as proposal
from phase4 import retrieval
from phase4.live import plan as prior
from player_sim.storage import canonical, digest, require
from Review import recovery

STUDY = "c2-p4-stage-b-v1"
GRANT = "coo-c2-p4-stage-b-20261224"
SEED, GAME, SCRIPTS, SETTLING = prior.SEED, prior.GAME, prior.SCRIPTS, prior.SETTLING
PILOT, LIFE = proposal.PILOT, proposal.FREE[0]
ORDER = ("preflight-1", "preflight-2", "carry", "pilot", "life-free")
DECISIONS = 32
LIMITS = dict(prior.LIMITS, attempts=66, requests=66, seconds=5400, known_tokens=400000)
# Same role IDs within a new study. Grant, owner, journal and tickets bind every position.
SLOTS = prior.SLOTS[: 2 + 2 * DECISIONS]
BY_ID = {s.id: s for s in SLOTS}
SLOT_HASH = digest(canonical([asdict(s) for s in SLOTS]))
PLAN = {
    "study": STUDY,
    "grant": GRANT,
    "game": GAME,
    "roster": SLOT_HASH,
    "limits": LIMITS,
    "model": prior.PLAN["model"],
    "transport": "A1",
    "effort": "low",
    "detail": "original",
    "boundaries": ["before-pilot", "after-lives"],
    "contract": VERSION,
    "arm": asdict(retrieval.ARMS["A"]),
    "isolation": prior.STUDY,
    "order": list(ORDER),
    "decisions": DECISIONS,
}
PIN = "776cd7f3b4ffdfe28808c87cb36a47b2b472a46ce571825163dace0383f08795"


def check():
    require(
        digest(canonical(PLAN)) == PIN
        and GAME == proposal.GAME
        and len(BY_ID) == len(SLOTS) == LIMITS["attempts"] == LIMITS["requests"] == 66
        and tuple((s.origin, s.role, s.step) for s in SLOTS)
        == tuple(
            (name, role, n)
            for name, count in ((PILOT, 1), (LIFE, DECISIONS))
            for n in range(1, count + 1)
            for role in ("action", "update")
        )
        and all(BY_ID[s.id] == s for s in SLOTS)
        and not any(LIMITS[k] for k in ("retries", "credits", "api_usd", "usd"))
        and LIMITS["known_tokens"] == 400000
        and LIMITS["per_response_tokens"] == 20000
        and LIMITS["seconds"] == 5400
        and PLAN["model"] == "gpt-6.3-astra"
        and retrieval.ARMS["A"] == retrieval.Config(),
        "changed Stage B design",
    )
    return SLOT_HASH


def work():
    return {
        name: dict(proposal.work()[name], bounded_503=False) for name in (PILOT, LIFE)
    }


def report():
    return recovery.prepare(
        dict(
            PLAN,
            live=False,
            requests_sent=0,
            roles={"action": 33, "update": 33},
            launches=2,
            applications=2,
            exports=1,
            gameplay=DECISIONS,
            frozen=0,
        ),
        work(),
        {"routine"},
        {},
    )
