"""Keep the public projection unchanged and independently check the entire transport."""

import base64
import json
from collections import Counter
from io import BytesIO

from PIL import Image, ImageDraw

from player_sim.controls import tap
from player_sim.origins import Public
from player_sim.storage import BASE, canonical, digest, file_hash, read, require
from sixway import design, provider

PATH = BASE / "plans/astra-subscription-v1.json"
PIN = "97054e8ede7808f0da47b1084b6e364ce3892d1298ec47f2b53a953f2d7c4dee"
PLAN = read(PATH)
MODEL = PLAN["model"]
LIMITS = PLAN["limits"]
PILOT = design.Draw("silent", "pilot", "E", 1, 0, 0)
FIXED = tuple(
    d for d in design.static_order() if d.provider == "X" and d.case not in PLAN["excluded"]
)
LIVES = {
    item["arm"]: tuple(design.life_draw(item["index"], n) for n in range(1, 81))
    for item in PLAN["live"]
}
ALL = (PILOT, *FIXED, *LIVES["E"], *LIVES["F"])
BY_KEY = {draw.key: draw for draw in ALL}
CHANGE_PATH = BASE / "plans/astra-subscription-a1.json"
CHANGE_PIN = "3d8e617219c2b4c261afa74c7cb6ee66b1a24455f829399f9fd9a02a6aa960f3"
CHANGE = read(CHANGE_PATH)
A1 = design.Draw("silent", CHANGE["new_pilot"], "E", 1, 0, 0)
AMENDED = (PILOT, A1, *FIXED, *LIVES["E"][:79], *LIVES["F"][:79])
A1_BY_KEY = {draw.key: draw for draw in AMENDED}
D1_PATH = BASE / "plans/astra-subscription-d1.json"
D1_PIN = "cd6e40881ee7d60c842a144dfb4b44b5403a48efc25356b5b8a58b51630ad26d"
DIAGNOSTIC = read(D1_PATH)
D1 = design.Draw("silent", DIAGNOSTIC["new_pilot"], "E", 1, 0, 0)
PILOTS = (PILOT, A1, D1)
DIAGNOSTIC_ORDER = (*PILOTS, *AMENDED[2:])
D1_BY_KEY = {d.key: d for d in DIAGNOSTIC_ORDER}
D2_PATH = BASE / "plans/astra-subscription-d2.json"
D2_PIN = "4ae8bc48e096b9d7a7ec2d5c39b2d051550e6e1abab6892c5f71f56dc2dfeae1"
READER = read(D2_PATH)
CHECKS = tuple(design.Draw("silent", s["pilot"], "E", 1, 0, 0) for s in READER["checks"])
PILOTS += CHECKS
CHECK_ORDERS = {i: (*PILOTS[: 3 + i], *FIXED, *LIVES["E"], *LIVES["F"]) for i in (1, 2)}
CHECK_BY_KEY = {d.key: d for d in CHECK_ORDERS[2]}


def preflight():
    require(file_hash(PATH) == PIN and PLAN == read(PATH), "changed subscription plan")
    require(
        file_hash(D2_PATH) == D2_PIN
        and READER == read(D2_PATH)
        and READER["parent"] == D1_PIN
        and READER["api_usd"] == 0
        and READER["end_checks_on_first_success"] is True
        and READER["steps_per_life"] == LIMITS["steps"] == 80
        and len(CHECK_ORDERS[1]) == 198
        and len(CHECK_BY_KEY) == len(CHECK_ORDERS[2]) == READER["cumulative_ceiling"] == 199
        and READER["cumulative_ceiling"] <= READER["owner_attempt_ceiling"] == 500,
        "changed reader checks",
    )
    require(
        file_hash(D1_PATH) == D1_PIN
        and read(D1_PATH) == DIAGNOSTIC
        and DIAGNOSTIC["parent"] == CHANGE_PIN
        and DIAGNOSTIC["api_usd"] == 0
        and len(DIAGNOSTIC_ORDER) == len(D1_BY_KEY) == DIAGNOSTIC["cumulative_ceiling"] == 195,
        "changed diagnostic assignment",
    )
    require(
        file_hash(CHANGE_PATH) == CHANGE_PIN
        and read(CHANGE_PATH) == CHANGE
        and CHANGE["parent"] == PIN
        and CHANGE["api_usd"] == 0
        and len(AMENDED) == len(A1_BY_KEY) == CHANGE["cumulative_ceiling"] == 194,
        "changed amendment",
    )
    require(
        PLAN["contract"] == design.preflight()
        and PLAN["game"] == design.PLAN["game"]
        and MODEL == design.PROVIDERS["X"]
        and Counter(d.arm for d in FIXED[:30]) == PLAN["silent"]
        and all(d.stage == "silent" for d in FIXED[:30])
        and all(d.stage == "question" for d in FIXED[30:])
        and sorted(d.case for d in FIXED[30:]) == PLAN["questions"]
        and len(BY_KEY) == len(ALL) == LIMITS["attempts"] == 195
        and all(d.provider == "X" for d in ALL)
        and all(d.arm == arm for arm, draws in LIVES.items() for d in draws)
        and LIMITS["api_usd"] == 0
        and all(
            design.PLAN["limits"][k] == v for k, v in LIMITS.items() if k in design.PLAN["limits"]
        ),
        "reference contract changed",
    )


def pilot(draw=PILOT):
    """Two generated, non-game RGB images in the real viewport, without any metadata."""

    def frame(x):
        im = Image.new("RGB", (1280, 800), "#252935")
        brush = ImageDraw.Draw(im)
        for pos in range(200, 1100, 160):
            brush.rectangle((pos, 340, pos + 120, 460), outline="#f3ecd5", width=4)
        brush.ellipse((x, 365, x + 70, 435), fill=color)
        output = BytesIO()
        im.save(output, "PNG", compress_level=3)
        return output.getvalue()

    require(draw in PILOTS, "unregistered fixture")
    color = "#8ac6b3"
    left, right = DIAGNOSTIC["fixture_positions"] if draw == D1 else (225, 385)
    if draw in CHECKS:
        spec = READER["checks"][CHECKS.index(draw)]
        color = spec["color"]
        left, right = spec["fixture_positions"]
    return Public(frame(left), frame(right), (tap("RightArrow"),))


def encode(req):
    """No thread, count endpoint, max_output_tokens, tool, or hidden context."""
    require(req.prior_reply is None and len(req.images) in (1, 2), "unapproved context")
    parts = [{"type": "input_text", "text": req.text}]
    for image in req.images:
        parts.append(
            {
                "type": "input_image",
                "detail": "original",
                "image_url": "data:image/png;base64," + base64.b64encode(image).decode("ascii"),
            }
        )
    return canonical(
        {
            "input": [{"role": "user", "content": parts}],
            "model": MODEL,
            "service_tier": "default",
            "store": False,
            "stream": True,
            "prompt_cache_options": {"mode": "explicit"},
            "reasoning": {"effort": "low"},
            "text": {
                "format": {
                    "type": "json_schema",
                    "name": "observation" if req.probe else "action",
                    "schema": req.schema,
                    "strict": True,
                }
            },
        }
    )


def provider_cache(wire):
    original = json.loads(wire)
    require(
        original.pop("prompt_cache_options") == {"mode": "explicit"}, "wrong parent cache policy"
    )
    result = canonical(original)
    require(
        canonical(dict(original, prompt_cache_options={"mode": "explicit"})) == wire,
        "noncanonical parent",
    )
    return result


def checked(public, profile, draw, *, reference=None):
    require(BY_KEY.get(draw.key) == draw or draw in PILOTS, "unassigned choice")
    if draw in PILOTS:
        require(public == pilot(draw) and profile == "curious", "unexpected pilot")
    req = design.request(public, profile, draw)
    old = provider.encode(req, draw, "generate")
    if reference is not None:
        require(reference == (req.fingerprint(), digest(old)), "historical request mismatch")
    expected = json.loads(old)
    require(
        expected.pop("max_output_tokens") == 1024 and "stream" not in expected,
        "unexpected reference transport",
    )
    wire = encode(req)
    require(wire == canonical(dict(expected, stream=True)), "transport drift")
    del expected["prompt_cache_options"]
    require(provider_cache(wire) == canonical(dict(expected, stream=True)), "A1 transport drift")
    return req, wire
