"""Paired stateless sampling. Public inputs, exposure records and reviewer scores stay separate."""

import json
import time
from collections import Counter
from datetime import datetime

from . import design, local, origins, player
from .session import MIB, usage
from .storage import (
    Refused,
    append,
    atomic,
    checked_id,
    digest,
    file_hash,
    new_dir,
    now,
    read,
    require,
    rows,
    safe,
)


def freeze(folder, group, trials, cfg, plan_digest, provider, excluded):
    """Resolve every available packet before the first exposure. Don't open a response here."""
    require(set(excluded) <= {t["origin"] for t in trials}, "unknown missing member")
    manifest = []
    for t in trials:
        if t["origin"] in excluded:
            why = excluded[t["origin"]]
            require(type(why) is str and why, "missing exclusion reason")
            manifest.append(dict(assignment=t, excluded=why))
            continue
        req, facts = origins.prepare(folder, t, cfg)
        manifest.append(
            dict(
                assignment=t,
                **facts,
                request=req.fingerprint(),
                wire=digest(local.payload(req, t["options"])),
            )
        )
    return dict(schema=1, plan=plan_digest, provider=provider, group=group, order=manifest)


def check_packet(record, folder, cfg):
    t = record["assignment"]
    req, facts = origins.prepare(folder, t, cfg)
    wire = local.payload(req, t["options"])
    require(
        all(record[k] == v for k, v in facts.items())
        and record["request"] == req.fingerprint()
        and record["wire"] == digest(wire),
        f"changed condition {t['id']}",
    )
    return req, wire


def run(destination, folder, cfg, registry, provider_factory, window):
    """One irreversible pass. A new call always owns a reservation, even if it fails."""
    attempts = destination / "attempts.jsonl"
    require(not safe(attempts).exists(), "group already started")
    atomic(destination / "registration.json", registry)
    delivered = {}
    for index, record in enumerate(registry["order"]):
        t = record["assignment"]
        key = checked_id(t["id"])
        if "excluded" in record:
            append(attempts, id=key, status="excluded", reason=record["excluded"])
            continue
        window.check(usage(destination), 8 * MIB)
        req, wire = check_packet(record, folder, cfg)
        directory = new_dir(destination / key)
        if record["wire"] in delivered:
            append(attempts, id=key, status="duplicate", parent=delivered[record["wire"]])
            continue
        # The persisted wire is the exact local request, including the original encoded PNGs.
        atomic(directory / "wire.json", wire)
        presented = now()
        before = dict(
            id=key,
            index=index,
            request=req.record(),
            digest=req.fingerprint(),
            options=t["options"],
            wire=record["wire"],
            presented=presented,
        )
        atomic(directory / "before.json", before)
        provider = provider_factory(t["options"], min(90, window.remaining()))
        window.reserve(key)
        start = time.monotonic()
        reply = None
        try:
            reply = provider.decide(req)
            value = player.validate_reply(req, reply.action)
            outcome = dict(status="recorded", action=value, model=reply.model, usage=reply.usage)
        except (Refused, json.JSONDecodeError, KeyError, TypeError, ValueError, OSError) as error:
            outcome = dict(
                status="invalid" if getattr(provider, "raw", None) is not None else "failed",
                error=type(error).__name__,
            )
        elapsed = time.monotonic() - start
        raw = getattr(provider, "raw", None)
        result = dict(**before, **outcome, utc=now(), latency=elapsed, raw=raw)
        atomic(directory / "result.json", result)
        append(
            attempts, id=key, status=outcome["status"], sha256=file_hash(directory / "result.json")
        )
        delivered[record["wire"]] = key
        if outcome["status"] == "failed":
            break
        if raw is not None:
            require(
                raw.get("model") == local.MODEL and not raw.get("message", {}).get("tool_calls"),
                "unexpected provider identity or tools",
            )
        print(
            f"{index + 1}/{len(registry['order'])} {key} {outcome['status']} {elapsed:.2f}s",
            flush=True,
        )
    window.check(usage(destination))
    atomic(
        destination / "closed.json",
        dict(
            sha256=file_hash(attempts),
            registration=file_hash(destination / "registration.json"),
            calls=window.calls,
        ),
    )


def verify(destination, folder, cfg, registry, *, live=False):
    """Offline byte and response reconstruction. Never asks for a fresh answer."""
    require(read(destination / "registration.json") == registry, "unmatched registration")
    attempts = destination / "attempts.jsonl"
    end = read(destination / "closed.json")
    require(
        end["sha256"] == file_hash(attempts)
        and end["registration"] == file_hash(destination / "registration.json"),
        "trial journal changed",
    )
    sequence = rows(attempts)
    require(len(sequence) <= len(registry["order"]), "extra attempts")
    facts = {}
    called = 0
    seen = {}
    for i, record in enumerate(registry["order"]):
        t = record["assignment"]
        key = checked_id(t["id"])
        base = dict(
            id=key, assignment=t, start=record.get("start"), origin_sha=record.get("origin_sha")
        )
        require(key not in facts, "duplicate member")
        if i >= len(sequence):
            facts[key] = dict(**base, status="missing")
            continue
        entry = sequence[i]
        require(entry["id"] == key, "wrong assignment order")
        if "excluded" in record:
            require(
                entry["status"] == "excluded" and entry["reason"] == record["excluded"],
                "changed exclusion",
            )
            facts[key] = dict(**base, status="excluded", reason=entry["reason"])
            continue
        req, wire = check_packet(record, folder, cfg)
        if entry["status"] == "duplicate":
            parent = entry["parent"]
            require(seen.get(record["wire"]) == parent, "nonidentical reuse")
            facts[key] = dict(
                **base, status="duplicate", parent=parent, action=facts[parent].get("action")
            )
            continue
        require(record["wire"] not in seen, "duplicate fresh wire")
        seen[record["wire"]] = key
        directory = destination / key
        before = read(directory / "before.json")
        result = read(directory / "result.json")
        require(
            file_hash(directory / "result.json") == entry["sha256"]
            and safe(directory / "wire.json").read_bytes() == wire
            and before
            == dict(
                id=key,
                index=i,
                request=req.record(),
                digest=req.fingerprint(),
                options=t["options"],
                wire=digest(wire),
                presented=before["presented"],
            )
            and all(result[k] == v for k, v in before.items())
            and result["status"] == entry["status"] in ("recorded", "invalid", "failed")
            and datetime.fromisoformat(before["presented"]) <= datetime.fromisoformat(result["utc"])
            and 0 <= result["latency"],
            f"broken trial {key}",
        )
        called += 1
        if live and result["status"] == "invalid":
            local.rejected(req, t["options"], result["raw"], result["error"])
            require("action" not in result, "invalid reply became a choice")
        if result["status"] == "recorded":
            reply = player.Recorded([result]).decide(req)
            require(reply.usage["usd"] == 0, "unexpected charge")
            if live:
                raw = result["raw"]
                require(
                    raw["done"]
                    and not raw["message"].get("tool_calls")
                    and json.loads(raw["message"]["content"]) == reply.action
                    and raw["model"] == reply.model == local.MODEL
                    and reply.usage["input"] == raw["prompt_eval_count"] > 0
                    and reply.usage["output"] == raw["eval_count"] > 0
                    and reply.usage["output"] <= t["options"]["num_predict"]
                    and reply.usage["input"] + reply.usage["output"] <= local.CONTEXT,
                    f"provider mismatch {key}",
                )
        facts[key] = dict(
            **base,
            status=result["status"],
            action=result.get("action"),
            usage=result.get("usage"),
            latency=result["latency"],
            wire=record["wire"],
        )
    require(end["calls"] == called, "trial count mismatch")
    return facts


def compare(facts, group, role, labels):
    """Score only matching origins, starting states, seeds and eligible exposures."""
    by_pair = {}
    for key, r in facts.items():
        t = r["assignment"]
        if t["group"] != group or t["role"] != role:
            continue
        arms = by_pair.setdefault(t["pair"], {})
        require(t["arm"] not in arms, "duplicate arm")
        arms[t["arm"]] = key
    result = {}
    for contrast in design.CONTRASTS[group]:
        counts = Counter()
        links = []
        for pair, arms in by_pair.items():
            a, b = (facts.get(arms.get(c)) for c in contrast)
            if (
                not a
                or not b
                or any(x["status"] in ("missing", "excluded", "failed") for x in (a, b))
            ):
                outcome = "missing"
            elif (
                not a["start"]
                or a["start"] != b["start"]
                or a["origin_sha"] != b["origin_sha"]
                or any(
                    a["assignment"][k] != b["assignment"][k]
                    for k in ("origin", "options", "profile", "viewport")
                )
            ):
                outcome = "unmatched"
            else:
                left, right = (labels.get(r["id"]) for r in (a, b))
                if (
                    left not in (True, False)
                    or right not in (True, False)
                    or any(r["status"] == "invalid" or r.get("action") is None for r in (a, b))
                ):
                    outcome = "ambiguous"
                else:
                    outcome = (
                        ("both" if right else "first")
                        if left
                        else ("second" if right else "neither")
                    )
            counts[outcome] += 1
            links.append([pair, outcome])
        totals = {
            k: counts[k]
            for k in ("both", "first", "second", "neither", "ambiguous", "unmatched", "missing")
        }
        totals["eligible"] = sum(totals[k] for k in ("both", "first", "second", "neither"))
        result[contrast] = dict(
            **totals, links=links, status="paired" if totals["eligible"] else "not evaluable"
        )
    return result
