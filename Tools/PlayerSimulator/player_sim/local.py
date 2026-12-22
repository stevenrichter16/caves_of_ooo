"""Stateless local vision. No redirects, proxy, authentication, remote or tool fallback."""

import base64
import http.client
import json

from . import pixels
from .controls import validate
from .player import SCHEMA, Reply, Request
from .storage import canonical, require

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
            "format": SCHEMA,
            "messages": messages,
        }
    )


class LocalVision:
    def __init__(self, cfg, options, timeout):
        self.cfg, self.options, self.timeout = cfg, options, timeout

    def decide(self, request):
        viewport = None
        for png in request.images:
            viewport, _ = pixels.decode(png, viewport)
        result = endpoint(self.cfg, "/api/chat", payload(request, self.options), self.timeout)
        require(
            result.get("done")
            and result["model"] == MODEL
            and not result["message"].get("tool_calls"),
            "unsupported response",
        )
        action = validate(json.loads(result["message"]["content"]))
        usage = dict(input=result["prompt_eval_count"], output=result["eval_count"], usd=0)
        require(usage["input"] + usage["output"] <= CONTEXT, "token limit exceeded")
        return Reply(action, MODEL, usage)
