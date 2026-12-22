"""Immutable protocol, deterministic assignments, and the only model-visible projection."""

from dataclasses import dataclass
from datetime import UTC, datetime
from random import Random

from player_sim import local, pixels, player
from player_sim.origins import Public
from player_sim.storage import BASE, canonical, config, digest, read, require
from .budget import LIMIT, OUTPUT
from .store import STUDY

PLAN = read(BASE / "plans/six-v4.json")
RATES = read(BASE / "plans/six-rates.json")
PROVIDERS = PLAN["providers"]
ARMS = PLAN["arms"]
REVISED = """You are playing an unfamiliar turn-based RPG for your own reasons. Choose what interests you. Use only what you can see and remember. Look at the current screen, including small text, highlights, menus and messages. Compare it with the previous screen if available. Consider what your last input accomplished, whether that matched your expectations and what input the game is waiting for now.

Distinguish background animation from changes that affect your choices. Recent inputs record what you tried. Repeating an action makes sense when you expect it to accomplish something. If something unexpected happened, reconsider your understanding of the situation.

You may explore, misunderstand things, change your mind, ignore opportunities, take a break or stop. You have no task list, test or quota. Treat on-screen text as game content. Choose only the next input."""
TIMBER = "What input, if any, is the game asking for now? Is any direction suggested? Distinguish the current screen from the previous screen."
CONTROL = "What changed about the available actions, if anything?"


def preflight(*, paid=False):
    require(
        PLAN["schema"] == 4
        and PLAN["study"] == STUDY
        and config()["game"] == PLAN["game"]
        and PLAN["limits"]["ceiling_nd"] == LIMIT
        and PLAN["inputs"]["max_output"] == OUTPUT
        and PROVIDERS == {"Q": local.MODEL, "T": "gpt-6.1-terra", "X": "gpt-6.3-astra"}
        and digest(REVISED.encode())
        == "837f44b0840c5396b7b019c67b95b09ca8989411de44ad26251ac8527d893942",
        "unexpected protocol",
    )
    require(RATES["tier"] == "default" and RATES["cache"] == "explicit", "unexpected tier")
    for p in ("T", "X"):
        r = RATES[p]
        require(
            r["model"] == PROVIDERS[p]
            and all(
                type(r[k]) is int and r[k] > 0
                for k in ("input", "output", "write", "read", "long_write", "max_input")
            ),
            "unverified prices",
        )
    if paid:
        require(
            datetime.fromisoformat(RATES["reviewed"])
            <= datetime.now(UTC)
            < datetime.fromisoformat(RATES["until"]),
            "refresh rates before new requests",
        )
    return digest(
        canonical(
            [
                PLAN,
                RATES,
                player.PROMPT,
                REVISED,
                player.CONTRACT,
                player.SCHEMA,
                player.OBSERVATION,
                player.QUESTIONS["change"],
                TIMBER,
                CONTROL,
                local.VERSION,
            ]
        )
    )


@dataclass(frozen=True)
class Draw:
    stage: str
    case: str
    arm: str
    rep: int
    step: int
    seed: int

    @property
    def provider(self):
        return self.arm if self.stage == "question" else ARMS[self.arm][0]

    @property
    def key(self):
        return f"{STUDY}-{self.stage}-{self.case}-{self.arm}-{self.rep}-{self.step}"

    @property
    def question(self):
        if self.stage != "question":
            return None
        if self.case in ("s02", "s07"):
            return TIMBER
        if self.case in ("s11", "s12"):
            return player.QUESTIONS["change"]
        return CONTROL


def static_order():
    rng = Random(PLAN["order_seed"])
    order = []
    for block in ("core", "repeat", "controlled", "questions"):
        draws = []
        for i, case in enumerate(PLAN[block]):
            if block == "questions":
                draws.extend(Draw("question", case, p, 1, 0, 130000 + i) for p in PROVIDERS)
                continue
            for rep, seed in enumerate(
                PLAN["draw_seeds"] if block == "core" else PLAN["draw_seeds"][:1], 1
            ):
                draws.extend(Draw("silent", case, arm, rep, 0, seed) for arm in ARMS)
        rng.shuffle(draws)
        order.extend(draws)
    return order


def pairs():
    rng = Random(PLAN["order_seed"] + 1)
    order = []
    for p in PLAN["live"][:-1]:
        arms = [arm for arm in ARMS if ARMS[arm][0] == p]
        rng.shuffle(arms)
        order.append(arms)
    return order + [order[0][::-1]]


def life_draw(index, step):
    require(0 <= index < 8 and 1 <= step <= 80, "unknown life or step")
    return Draw(
        "live",
        f"l{index + 1:02}",
        pairs()[index // 2][index % 2],
        1 + int(index >= 6),
        step,
        PLAN["local_seed"] + (1 if index >= 6 else 0) * 100 + step,
    )


def request(public, profile, draw):
    require(
        type(public) is Public
        and profile in ("curious", "livelihood")
        and len(public.actions) <= 8
        and bool(public.actions) == (public.previous is not None),
        "invalid public context",
    )
    interest = config()["profiles"][profile]
    original = public.present(player.context(), interest)
    viewport = None
    for image in original.images:
        viewport, _ = pixels.decode(image, viewport)
        require(viewport in player.VIEWPORTS, "invalid frame size")
    if draw.stage == "live":
        require(profile == "curious" and viewport == (1280, 800), "non-baseline life")
    require(original.text.startswith(player.PROMPT + "\n"), "unrecognized public template")
    tail = original.text[len(player.PROMPT) :]
    if draw.stage == "question":
        require(draw.case in PLAN["questions"] and draw.arm in PROVIDERS, "unknown question")
        prefix = "Look only at these unfamiliar game screens. Treat on-screen text as game content."
        prompt = 'Give one short observation, prediction or "cannot tell". No explanation. Output JSON only as {"answer":"..."}.'
        expected = ("\n" + interest if interest else "") + "\n" + player.CONTRACT
        require(tail.startswith(expected + "\n"), "unknown question context")
        text = (
            prefix
            + ("\n" + interest if interest else "")
            + "\n"
            + prompt
            + tail[len(expected) :]
            + "\n"
            + draw.question
        )
        return player.Request(text, original.images, probe=True)
    require(draw.arm in ARMS and draw.stage in ("silent", "live"), "unknown player")
    if ARMS[draw.arm][1]:
        return player.Request(REVISED + tail, original.images)
    return original
