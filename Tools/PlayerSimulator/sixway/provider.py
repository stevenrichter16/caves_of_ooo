"""One stateless request per logical operation. Only Cloud sees the credential."""

import base64
import http.client
import json
import os
import ssl
import time

from player_sim import local, player
from player_sim.storage import Refused, atomic, canonical, digest, file_hash, read, require, safe
from .budget import OUTPUT, price
from .design import PLAN, PROVIDERS, RATES, preflight, request
from .space import MIB

HOST = "api.openai.com"
ROUTES = {"count": "/v1/responses/input_tokens", "generate": "/v1/responses"}
MAX_REPLY = 256 * 1024


def rejection(response):
    """Never record an error body, message, headers, identifiers or arbitrary server strings."""
    status = int(response.status)
    fault = {"fault": "http", "status": status}
    if status != 429:
        return fault
    try:
        error = json.loads(response.read(MAX_REPLY + 1), object_pairs_hook=unique)["error"]
        code = error.get("code")
        if code in (
            "insufficient_quota",
            "credit_balance_exhausted",
            "organization_spend_limit_exceeded",
            "project_spend_limit_exceeded",
            "api_key_spend_limit_exceeded",
            "organization_usage_limit_exceeded",
            "billing_hard_limit_reached",
        ):
            fault["category"] = "quota"
            fault["reason_code"] = code
        elif (
            code in ("slow_down", "rate_limit_exceeded") or error.get("type") == "rate_limit_error"
        ):
            fault["category"] = "throttle"
    except Exception:
        pass
    return fault


def encode(req, draw, operation):
    p = draw.provider
    if p == "Q":
        require(operation == "generate", "Ollama does not count")
        return local.payload(req, local.settings(draw.seed))
    require(operation in ROUTES and p in ("T", "X") and not req.prior_reply, "invalid operation")
    body = dict(
        model=PROVIDERS[p],
        input=[
            dict(
                role="user",
                content=[
                    dict(type="input_text", text=req.text),
                    *(
                        dict(
                            type="input_image",
                            image_url="data:image/png;base64,"
                            + base64.b64encode(image).decode("ascii"),
                            detail="original",
                        )
                        for image in req.images
                    ),
                ],
            )
        ],
        reasoning={"effort": "low"},
        text={
            "format": dict(
                type="json_schema",
                name="observation" if req.probe else "action",
                strict=True,
                schema=req.schema,
            )
        },
    )
    if operation == "generate":
        body.update(
            service_tier="default",
            store=False,
            max_output_tokens=OUTPUT,
            prompt_cache_options={"mode": "explicit"},
        )
    return canonical(body)


def unique(pairs):
    data = dict(pairs)
    require(len(data) == len(pairs), "duplicate JSON keys")
    return data


def clean_environment():
    """Remove optional configuration before creating children, network or logs."""
    for k in list(os.environ):
        if k not in ("HOME", "USER", "LOGNAME", "PATH", "TMPDIR", "LANG", "LC_ALL", "TZ"):
            del os.environ[k]


class Cloud:
    def __init__(self, secret, live):
        require(
            live and secret and "\r" not in secret and "\n" not in secret,
            "missing cloud opt-in or credential",
        )
        require("OPENAI_API_KEY" not in os.environ, "credential still in environment")
        self.__secret = secret

    def __call__(self, operation, wire, timeout, public, profile, draw):
        require(operation in ROUTES and 0 < timeout <= 120, "unapproved route")
        require(
            draw.provider in RATES
            and draw.provider in ("T", "X")
            and wire == encode(request(public, profile, draw), draw, operation),
            "noncanonical request",
        )
        require(self.__secret.encode() not in wire, "sensitive input")
        preflight(paid=True)
        # Fixed HTTPSConnection, ignoring environment proxies. Never follow a redirect.
        conn = http.client.HTTPSConnection(
            HOST, 443, timeout=timeout, context=ssl.create_default_context()
        )
        try:
            conn.set_debuglevel(0)
            conn.request(
                "POST",
                ROUTES[operation],
                body=wire,
                headers={
                    "Content-Type": "application/json",
                    "Authorization": "Bearer " + self.__secret,
                },
            )
            response = conn.getresponse()
            if response.status != 200:
                # No response headers, error body or transport trace ever enters evidence.
                return rejection(response)
            raw = response.read(MAX_REPLY + 1)
            require(len(raw) <= MAX_REPLY and self.__secret.encode() not in raw, "invalid reply")
            answer = json.loads(raw, object_pairs_hook=unique)
            require(self.__secret.encode() not in canonical(answer), "sensitive reply")
            if operation == "count":
                return {k: answer[k] for k in ("object", "input_tokens")}
            # Deliberately exclude any reasoning text, echoed prompts or service metadata.
            result = {
                k: answer.get(k)
                for k in ("status", "model", "service_tier", "usage", "max_output_tokens", "store")
                if k in answer
            }
            result["output"] = []
            for item in answer.get("output", []):
                if item["type"] == "reasoning":
                    continue
                content = [
                    {"type": x["type"], "text": x["text"] if x["type"] == "output_text" else None}
                    for x in item.get("content", [])
                ]
                result["output"].append(
                    dict(type=item["type"], role=item.get("role"), content=content)
                )
            return result
        except Exception:
            return {"fault": "transport"}
        finally:
            conn.close()


def parse(req, raw, p, seed):
    if raw.get("fault"):
        return None, raw["fault"]
    try:
        if p == "Q":
            require(raw["done_reason"] == "stop", "truncated")
            json.loads(raw["message"]["content"], object_pairs_hook=unique)
            result = local.parsed(req, local.settings(seed), raw)
            return result.action, None
        if raw.get("status") != "completed":
            return None, "incomplete"
        (only,) = raw["output"]
        (part,) = only["content"]
        if part["type"] == "refusal":
            return None, "refused"
        require(
            only["type"] == "message"
            and only["role"] == "assistant"
            and part["type"] == "output_text",
            "unexpected reply",
        )
        action = json.loads(part["text"], object_pairs_hook=unique)
        return player.validate_reply(req, action), None
    except (Refused, KeyError, TypeError, ValueError, AttributeError):
        return None, "invalid"


def costs(p, operation, raw, limit):
    """Return confirmed generation charges and a separate cautious hold for counting."""
    if p == "Q":
        return 0, 0
    r = RATES[p]
    if operation == "count":
        n = raw["input_tokens"]
        require(
            raw["object"] == "response.input_tokens"
            and type(n) is int
            and 0 < n <= min(limit, 272000),
            "count outside admission",
        )
        return 0, n * r["write"]
    require(
        raw["model"] == PROVIDERS[p]
        and raw["service_tier"] == "default"
        # These are required on the outgoing body. The Responses return type does
        # not require a store echo. Reject contradictory echoes, including null.
        and raw.get("store", False) is False
        and raw.get("max_output_tokens", OUTPUT) == OUTPUT,
        "unverified model, tier, retention or cap",
    )
    amount = price(raw["usage"], r)
    require(raw["usage"]["input_tokens"] == limit, "count and usage disagree")
    return amount, 0


def record(req, draw, op, wire, raw, elapsed, limit):
    p = draw.provider
    parsed, error = (None, None) if op == "count" else parse(req, raw, p, draw.seed)
    paid = hold = None
    if "fault" in raw:
        error = raw["fault"]
    else:
        try:
            paid, hold = costs(p, op, raw, limit)
        except (Refused, KeyError, ValueError, TypeError, AttributeError):
            error = "accounting"
    return dict(
        draw=draw.key,
        operation=op,
        provider=p,
        seed=draw.seed,
        wire=digest(wire),
        limit=limit,
        request=req.record(),
        digest=req.fingerprint(),
        elapsed=elapsed,
        raw=raw,
        action=parsed if error is None else None,
        error=error,
        paid=paid,
        hold=hold,
    )


def replay_operation(home, account, public, profile, draw, op):
    key = draw.key + "-" + op
    path = home / "requests" / (key + ".json")
    row = read(path)
    req = request(public, profile, draw)
    body = encode(req, draw, op)
    require(
        row == record(req, draw, op, body, row["raw"], row["elapsed"], row["limit"])
        and 0 <= row["elapsed"]
        and row["wire"] == digest(body),
        "reply replay mismatch",
    )
    if row["paid"] is None:
        entry = account.inflight[key]
        require(row["error"] in ("http", "transport", "accounting"), "unreconciled operation")
    else:
        entry = account.final[key]
        require(
            entry["result"] == file_hash(path)
            and row["paid"] == entry["paid"]
            and row["hold"] == entry["hold"],
            "receipt changed",
        )
    require(entry["wire"] == row["wire"], "operation payload changed")
    return row


class Runner:
    def __init__(self, ledger, capacity, *, cloud=None, local_send=None):
        self.ledger = ledger
        self.home = ledger.store.home
        self.capacity = capacity
        self.cloud = cloud
        self.local_send = local_send

    def dispatch(self, public, profile, draw, op, block, limit, *, first_count=False, timeout=90):
        p = draw.provider
        require(
            (self.cloud is not None if p != "Q" else self.local_send is not None),
            "provider unavailable",
        )
        req = request(public, profile, draw)
        body = encode(req, draw, op)
        key = draw.key + "-" + op
        dest = safe(self.home / "requests" / (key + ".json"))
        require(not dest.exists(), "already recorded")
        maximum = 0
        if p != "Q":
            rate = RATES[p]
            if op == "count":
                require(0 < limit <= rate["max_input"], "invalid count ceiling")
                maximum = limit * rate["long_write" if first_count else "write"]
            else:
                count = replay_operation(
                    self.home, self.ledger.account, public, profile, draw, "count"
                )
                require(
                    not count["error"] and count["raw"]["input_tokens"] == limit,
                    "missing exact count",
                )
                maximum = limit * rate["input"] + OUTPUT * rate["output"]
        self.capacity.check("upload", 8 * MIB)
        used = self.ledger.account.final.keys() | self.ledger.account.inflight.keys()
        require(
            sum(k.endswith("-" + op) for k in used)
            < PLAN["limits"]["counts" if op == "count" else "calls"],
            "operation limit",
        )
        self.ledger.start(block, key, maximum, digest(body))
        start = time.monotonic()
        if p == "Q":
            try:
                raw = self.local_send(body, timeout)
            except Exception:
                raw = {"fault": "transport"}
        else:
            raw = self.cloud(op, body, timeout, public, profile, draw)
        elapsed = time.monotonic() - start
        row = record(req, draw, op, body, raw, elapsed, limit)
        # A crash here leaves a funded, nonrepeatable intent, never a dispatched key.
        atomic(dest, row)
        if row["paid"] is not None:
            self.ledger.receipt(block, key, row["paid"], row["hold"], file_hash(dest))
        else:
            self.ledger.store.journal("assignments").write("uncertain", op=key, sha=file_hash(dest))
        return row
