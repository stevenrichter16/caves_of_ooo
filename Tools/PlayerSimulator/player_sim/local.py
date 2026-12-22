"""Stateless local vision. No redirects, proxy, authentication, remote or tool fallback."""

import base64
import http.client
import json

from . import pixels
from .player import Reply, Request, validate_reply
from .storage import Refused, canonical, require

MODEL = "qwen3-vl:8b-instruct"
VERSION = "70e58e37beb15464e19aa903dedb2cba828b89c0fb186f75ff2738c7347b96eb"
CONTEXT = 8192


def endpoint(cfg, route, body=None, timeout=5):
    require(
        cfg["destination"] == "http://127.0.0.1:19571"
        and cfg["model"] == MODEL
        and cfg["max_cost_usd"] == 0,
        "unsupported provider or cost",
    )
    conn = http.client.HTTPConnection("127.0.0.1", 19571, timeout=timeout)
    try:
        conn.request(
            "GET" if body is None else "POST",
            route,
            body=body,
            headers={"Content-Type": "application/json"},
        )
        resp = conn.getresponse()
        require(resp.status == 200, "local provider failed")
        return json.loads(resp.read(65536))
    finally:
        conn.close()


def verify_local(cfg):
    models = endpoint(cfg, "/api/tags")["models"]
    require(
        any(
            m["name"] == MODEL and m["digest"] == VERSION and "vision" in m["capabilities"]
            for m in models
        ),
        "missing pinned local vision model",
    )
    return endpoint(cfg, "/api/version")["version"]


def settings(seed):
    return {"num_ctx": CONTEXT, "num_predict": 64, "temperature": 0.6, "seed": seed}


def payload(request: Request, options):
    messages = []
    for role, content, images in request.messages():
        message = {"role": role, "content": content}
        if images:
            message["images"] = [base64.b64encode(png).decode("ascii") for png in images]
        messages.append(message)
    return canonical(
        {
            "model": MODEL,
            "stream": False,
            "options": options,
            "format": request.schema,
            "messages": messages,
        }
    )


def parsed(request, options, result):
    """Use the same grammar on a live response and on a rejected response during audit."""
    require(
        result.get("done") and result["model"] == MODEL and not result["message"].get("tool_calls"),
        "unsupported response",
    )
    action = validate_reply(request, json.loads(result["message"]["content"]))
    usage = dict(input=result["prompt_eval_count"], output=result["eval_count"], usd=0)
    require(
        all(type(usage[k]) is int and usage[k] > 0 for k in ("input", "output"))
        and usage["input"] + usage["output"] <= CONTEXT
        and usage["output"] <= options["num_predict"],
        "token limit exceeded",
    )
    return Reply(action, MODEL, usage)


def rejected(request, options, raw, error):
    require(
        isinstance(raw, dict)
        and raw.get("model") == MODEL
        and not raw.get("message", {}).get("tool_calls"),
        "unexpected response origin",
    )
    try:
        parsed(request, options, raw)
    except (Refused, KeyError, ValueError, TypeError) as exc:
        require(type(exc).__name__ == error, "different rejection")
        return
    raise Refused("a valid action was marked invalid")


class LocalVision:
    def __init__(self, cfg, options, timeout):
        self.cfg, self.options, self.timeout = cfg, options, timeout
        self.raw = None

    def decide(self, request):
        viewport = None
        for png in request.images:
            viewport, _ = pixels.decode(png, viewport)
        result = endpoint(self.cfg, "/api/chat", payload(request, self.options), self.timeout)
        self.raw = result
        return parsed(request, self.options, result)
