"""A complete, bounded SSE body becomes at most one validated result. No raw logs."""

import json
import re

from player_sim import player
from player_sim.storage import Refused, canonical, digest, require
from sixway.provider import unique

from . import plan

MAX = 4 * 1024 * 1024
# Local validation identifiers only. Never put parser exceptions or event payloads on disk.
GUARDS = {
    "invalid response size",
    "unfinished stream",
    "unknown event field",
    "duplicate SSE field",
    "trailing event",
    "duplicate SSE id",
    "event type disagreement",
    "sequence gap",
    "missing sequence",
    "duplicate or excessive events",
    "event after completion",
    "duplicate event",
    "mixed streams",
    "premature terminal",
    "invalid delta",
    "invalid end",
    "mixed output",
    "conflicting final text",
    "unexpected output item",
    "refusal",
    "missing terminal",
    "usage disagreement",
    "invalid token counters",
    "invalid cache counters",
    "invalid reasoning counters",
    "object expected",
    "invalid metadata",
}
EVENT_WORDS = frozenset(
    """response created metadata usage limits rate updated added done text output item
    instructions delta content part reasoning summary annotation safety message model
    moderation statistics encrypted reasoning signature state client server headers
    progress in queued completed incomplete error failed cancelled cancellation refusal
    input token tokens cache prompt cached details result end start openai chatgpt
    subscription sharing plan notification processing api event limit value status
    tool function call arguments audio id index type sequence number data detail
    metrics info service tier trace restricted request context completion format
    buffer buffering released blocked terminal text finished snapshot rate_limits
    web search code interpreter file mcp pause paused final turn codex backend
    stop stopping instructions tool custom quota stats generated debug""".split()
)


def structure(name):
    """Map remote names into a fixed protocol vocabulary. No values or untrusted labels."""
    if type(name) is not str or len(name) > 90:
        return "other"
    words = re.split("[._]", name)
    return "-".join(word if word in EVENT_WORDS else "other" for word in words[:8])


def metadata(event):
    # Response metadata notifications are out of band. They cannot carry output,
    # change the selected model or replace an answer.
    allowed = {"sequence_number", "type", "metadata", "headers", "response_id", "obfuscation"}
    require(
        set(event) <= allowed and any(k in event for k in ("metadata", "headers")),
        "invalid metadata",
    )
    for field in ("metadata", "headers"):
        obj = event.get(field) or {}
        require(type(obj) is dict, "invalid metadata")
        for k, value in obj.items():
            if k.lower() in ("openai-model", "x-openai-model", "model"):
                require(value in (plan.MODEL, [plan.MODEL]), "invalid metadata")
            require(
                k.lower()
                not in (
                    "output",
                    "error",
                    "refusal",
                    "status",
                    "action",
                    "delta",
                    "response",
                    "retry_model",
                ),
                "invalid metadata",
            )


def diagnostic(req, body):
    """No action path. Report shape, errors and counters even when the reader vetoed input."""
    seen = []
    structure_map = {}
    final = []
    info = {"outline": seen, "shapes": structure_map}
    try:
        for kind, event in events(body):
            tag = structure(kind)
            if len(seen) < 64:
                seen.append(tag)
            if tag not in structure_map and len(structure_map) < 32:
                structure_map[tag] = sorted({structure(k) for k in event})[:16]
            if kind == "response.completed":
                final.append(event["response"])
        info["terminals"] = len(final)
        if len(final) == 1 and final[0].get("status") == "completed":
            info["echo"] = echoes(req, final[0])
            info["usage"] = counters(final[0].get("usage"))
            info["items"] = [
                structure(item.get("type")) for item in (final[0].get("output") or [])[:12]
            ]
    except (Refused, ValueError, TypeError, AttributeError, KeyError, RecursionError):
        info["incomplete"] = True
    return info


CODES = {
    "subscription_sharing_user_not_eligible": "ineligible",
    "subscription_sharing_usage_limit_exceeded": "quota",
    "subscription_sharing_usage_unavailable": "usage-unavailable",
    "subscription_sharing_unsupported_capability": "unsupported",
    "subscription_sharing_route_not_supported": "route",
    "subscription_sharing_invalid_user": "auth",
    "subscription_sharing_user_unavailable": "auth-unavailable",
    "invalid_grant": "invalid-grant",
    "invalid_refresh_token": "invalid-grant",
    "refresh_token_expired": "invalid-grant",
    "refresh_token_invalidated": "invalid-grant",
    "refresh_token_reused": "invalid-grant",
    "token_expired": "auth",
    "insufficient_quota": "quota",
    "rate_limit_exceeded": "throttle",
    "unsupported_parameter": "unsupported",
    "unsupported_value": "unsupported",
    "invalid_request_error": "unsupported",
}
PARAMETER = re.compile(
    r"(?:service_tier|model|store|stream|prompt_cache_options(?:\.mode)?|reasoning(?:\.effort)?"
    r"|text(?:\.format(?:\.(?:type|name|schema|strict))?)?|input(?:\[0\]\.content\[[012]\]"
    r"(?:\.(?:detail|image_url|type|text))?)?)"
)


def reject_number(_):
    raise ValueError("invalid JSON number")


def decode(raw):
    if isinstance(raw, bytes):
        raw = raw.decode("utf-8")
    value = json.loads(raw, object_pairs_hook=unique, parse_constant=reject_number)
    require(type(value) is dict, "object expected")
    canonical(value)  # also reject invalid escapes and non-finite values
    return value


def failure(status, obj):
    """Allow-list error metadata. Never retain provider messages, IDs or headers."""
    error = obj.get("error") or obj
    if type(error) is str:
        error = {"code": error}
    if type(error) is not dict:
        error = {}
    code = error.get("code")
    param = error.get("param")
    if not isinstance(code, str) or code not in CODES:
        code = None
    if not isinstance(param, str) or not PARAMETER.fullmatch(param):
        param = None
    fallback = {400: "request", 401: "auth", 403: "permission", 429: "limit"}.get(status)
    return dict(
        fault=CODES.get(code, fallback or ("http" if status != 200 else "stream-error")),
        status=status,
        code=code,
        param=param,
    )


def events(body):
    """Require complete SSE frames, unique IDs and contiguous provider sequence numbers."""
    require(0 < len(body) <= MAX, "invalid response size")
    text = body.decode("utf-8-sig").replace("\r\n", "\n")
    require("\r" not in text and text.endswith("\n\n"), "unfinished stream")
    seq, ids, prior, done = None, set(), set(), False
    for frame in text.split("\n\n"):
        fields = {}
        parts = []
        for line in frame.split("\n"):
            if not line or line.startswith(":"):
                continue
            name, sep, value = line.partition(":")
            require(sep and name in ("event", "data", "id"), "unknown event field")
            value = value.removeprefix(" ")
            if name == "data":
                parts.append(value)
            else:
                require(name not in fields, "duplicate SSE field")
                fields[name] = value
        if not (parts or fields):
            continue
        require(not done and parts, "trailing event")
        if "id" in fields:
            require(fields["id"] and fields["id"] not in ids, "duplicate SSE id")
            ids.add(fields["id"])
        data = "\n".join(parts)
        if data == "[DONE]":
            done = True
            continue
        obj = decode(data)
        kind = obj["type"]
        require(fields.get("event", kind) == kind, "event type disagreement")
        number = obj.get("sequence_number")
        if number is not None:
            require(
                type(number) is int
                and number >= 0
                and (not prior or (seq is not None and number == seq + 1)),
                "sequence gap",
            )
            seq = number
        else:
            require(seq is None, "missing sequence")
        key = digest(canonical(obj))
        require(key not in prior and len(prior) < 8192, "duplicate or excessive events")
        prior.add(key)
        yield kind, obj


def counters(data):
    """Token counters do not reveal remaining plan allowance or dollars."""
    if data is None:
        return None
    fields = {k: data.get(k) for k in ("input_tokens", "output_tokens", "total_tokens")}
    for category, keys in (
        ("input_tokens_details", ("cached_tokens", "cache_write_tokens")),
        ("output_tokens_details", ("reasoning_tokens",)),
    ):
        details = data.get(category) or {}
        for k in keys:
            fields[k] = details.get(k)
    require(
        all(n is None or (type(n) is int and 0 <= n < 10**10) for n in fields.values()),
        "invalid token counters",
    )
    i, o, total = (fields[k] for k in ("input_tokens", "output_tokens", "total_tokens"))
    if None not in (i, o, total):
        require(i + o == total, "usage disagreement")
    if i is not None:
        require(
            (fields["cached_tokens"] or 0) + (fields["cache_write_tokens"] or 0) <= i,
            "invalid cache counters",
        )
    if o is not None:
        require((fields["reasoning_tokens"] or 0) <= o, "invalid reasoning counters")
    return fields if any(n is not None for n in fields.values()) else None


def echoes(req, reply):
    """Record only directly checkable fields. Image fidelity cannot be inferred from usage."""
    expected = decode(plan.encode(req))
    result = {}
    for path in (
        "model",
        "store",
        "service_tier",
        "reasoning.effort",
        "text.format",
        "prompt_cache_options.mode",
        "input",
    ):
        want, got = expected, reply
        for k in path.split("."):
            want = want[k]
            got = got.get(k) if isinstance(got, dict) else None
        # The documented completed event can include an empty input list.
        # It supplies no echo of either image or the prompt.
        if path == "input" and got == []:
            got = None
        if path == "reasoning.effort" and reply.get("reasoning_effort") is not None:
            if got not in (None, reply["reasoning_effort"]):
                result[path] = "different"
                continue
            got = reply["reasoning_effort"]
        if got is None and path != "model":
            result[path] = "unknown"
        else:
            if path == "text.format" and isinstance(got, dict):
                got = {k: got.get(k) for k in want}
            result[path] = "match" if canonical(want) == canonical(got) else "different"
    return result


def finish(req, reply, deltas, done_text, count, provider_cache, *, validator=None):
    if reply.get("error"):
        return failure(200, reply)
    info = dict(
        completed=reply.get("status") == "completed",
        events=count,
        usage=counters(reply.get("usage")),
        echo=echoes(req, reply),
    )
    if provider_cache:
        info["echo"].pop("prompt_cache_options.mode")
        mode = (reply.get("prompt_cache_options") or {}).get("mode")
        info["cache_mode"] = mode if mode in ("implicit", "explicit") else "unknown"
    model = reply.get("model")
    if isinstance(model, str) and re.fullmatch(r"gpt-[a-z0-9.\-]{1,50}", model):
        info["model"] = model
    if not info["completed"] or reply.get("incomplete_details"):
        return dict(info, fault="incomplete")
    if (
        "different" in info["echo"].values()
        or reply.get("previous_response_id")
        or reply.get("tools")
    ):
        return dict(info, fault="settings")
    part_check = "output"
    try:
        items = reply["output"]
        require(type(items) is list, "invalid output")
        part_check = "message-count"
        (message,) = [it for it in items if it["type"] != "reasoning"]
        part_check = "message-part"
        (part,) = message["content"]
        if part["type"] == "refusal":
            return dict(info, fault="refused")
        require(
            message["type"] == "message"
            and message["role"] == "assistant"
            and message.get("status", "completed") == "completed"
            and part["type"] == "output_text",
            "not a completed assistant result",
        )
        text = part["text"]
        part_check = "text-agreement"
        require(
            isinstance(text, str)
            and (not deltas or "".join(deltas) == text)
            and done_text in (None, text),
            "stream disagreement",
        )
        info["text_sha"] = digest(text.encode())
        part_check = "output-json"
        value = decode(text)
        part_check = "player-grammar"
        validate = player.validate_reply if validator is None else validator
        info["action"] = validate(req, value)
    except (Refused, KeyError, TypeError, ValueError, AttributeError):
        return dict(info, fault="invalid", phase=part_check)
    # Only validated public output survives. Reasoning and event metadata never do.
    return dict(info, fault=None)


def parse(req, body, *, provider_cache=False, validator=None):
    """Parse only after a clean transport EOF. A second terminal or a late error vetoes input."""
    final = done_text = None
    deltas = []
    count = 0
    singleton = set()
    response_id = None
    output_id = None
    notifications = 0

    def output(identity):
        nonlocal output_id
        if identity is not None:
            require(
                type(identity) is str and identity and output_id in (None, identity), "mixed output"
            )
            output_id = identity

    def end(text):
        nonlocal done_text
        require(type(text) is str, "invalid end")
        require(done_text in (None, text), "conflicting final text")
        done_text = text

    try:
        for kind, event in events(body):
            count += 1
            if kind in ("error", "response.failed", "response.incomplete", "response.cancelled"):
                source = event.get("response") or event
                result = failure(200, source)
                if kind == "response.incomplete" and not source.get("error"):
                    result["fault"] = "incomplete"
                result["usage"] = counters(source.get("usage"))
                return result
            require(final is None, "event after completion")
            if kind in (
                "response.created",
                "response.queued",
                "response.in_progress",
                "response.completed",
                "response.output_text.done",
            ):
                require(kind not in singleton, "duplicate event")
                singleton.add(kind)
            if kind in (
                "response.created",
                "response.queued",
                "response.in_progress",
                "response.completed",
            ):
                r = event["response"]
                if r.get("id") is not None:
                    require(response_id in (None, r["id"]), "mixed streams")
                    response_id = r["id"]
                if kind == "response.completed":
                    final = r
                    for item in r.get("output") or []:
                        if item.get("type") == "message":
                            output(item.get("id"))
                else:
                    require(
                        not r.get("error") and r.get("status") in ("queued", "in_progress"),
                        "premature terminal",
                    )
            elif kind == "response.metadata":
                metadata(event)
                notifications += 1
            elif kind == "response.output_text.delta":
                output(event.get("item_id"))
                require(done_text is None and type(event["delta"]) is str, "invalid delta")
                deltas.append(event["delta"])
            elif kind == "response.output_text.done":
                output(event.get("item_id"))
                end(event["text"])
            elif kind in ("response.output_item.added", "response.output_item.done"):
                item = event["item"]
                require(
                    item["type"] in ("message", "reasoning")
                    and not any(x["type"] == "refusal" for x in item.get("content") or []),
                    "unexpected output item",
                )
                if item["type"] == "message":
                    output(item.get("id"))
                    require(kind not in singleton and item["role"] == "assistant", "mixed output")
                    singleton.add(kind)
                    if kind == "response.output_item.done":
                        (part,) = item["content"]
                        require(
                            item.get("status", "completed") == "completed"
                            and part["type"] == "output_text",
                            "unexpected output item",
                        )
                        end(part["text"])
            elif kind in ("response.content_part.added", "response.content_part.done"):
                require(event["part"]["type"] in ("output_text", "reasoning_text"), "refusal")
                if event["part"]["type"] == "output_text":
                    output(event.get("item_id"))
                    require(kind not in singleton, "duplicate event")
                    singleton.add(kind)
                    if kind == "response.content_part.done":
                        end(event["part"]["text"])
            elif kind.startswith("response.refusal."):
                return {"fault": "refused"}
            elif kind not in (
                "response.reasoning_text.delta",
                "response.reasoning_text.done",
                "response.reasoning_summary_text.delta",
                "response.reasoning_summary_text.done",
                "response.reasoning_summary_part.added",
                "response.reasoning_summary_part.done",
            ):
                return {"fault": "unexpected-event", "events": count}
        require(final is not None, "missing terminal")
        result = finish(req, final, deltas, done_text, count, provider_cache, validator=validator)
        result["metadata_events"] = notifications
        return result
    except (Refused, ValueError, TypeError, AttributeError, KeyError, RecursionError) as exc:
        reason = str(exc) if isinstance(exc, Refused) and str(exc) in GUARDS else "invalid-data"
        return dict(
            fault="malformed-stream", reason=reason, events=count, terminal=final is not None
        )
