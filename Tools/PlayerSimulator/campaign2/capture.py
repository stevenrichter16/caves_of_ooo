"""One-way handoff and a second reader for the machine and game journals."""

from datetime import datetime
from itertools import groupby

from player_sim import investigator, pixels, replay, settlement
from player_sim.controls import validate
from player_sim.storage import atomic, digest, read, require, rows, safe

from . import scripts
from .contract import VIEW


def evidence(directory, rec, setup, frozen):
    n = rec["batch"]
    path = directory / f"setup.{n}"
    require((read(path) if safe(path).exists() else None) == setup, "unexpected setup command")
    e = read(directory / f"evidence.{n}")
    require(
        all(rec[k] == e[k] for k in ("batch", "launch", "tick", "ui", "sha256"))
        and e["ready"] is True
        and e["readOnly"] is True
        and e["frozen"] == frozen
        and (e.get("setup") or "") == (setup["kind"] if setup else ""),
        "invalid investigator receipt",
    )
    if e["hasHandler"]:
        event = read(directory / f"input.{n}")
        require(event["queued"] <= e["handler"]["at"] <= event["down"], "handler outside press")
    if e["hasDialogue"]:
        d = e["dialogue"]
        require(
            0 <= d["count"] <= d["total"] and rec["visual"]["at"] <= d["at"] <= rec["clock"],
            "invalid dialogue sample",
        )
    return e


class Trace:
    def __init__(self, job, channel, *, recorded=None):
        self.job, self.channel = job, channel
        self.frames = {}
        self.used = self.observations = 0
        self.frozen = False
        self.index = 1
        self.recorded = recorded

    def take(self, action=None, kind=None, argument=0, matched=False):
        require(self.frozen == (kind is None), "wrong side of handoff")
        self.used += int(action is not None)
        self.observations += int(action is None)
        require(
            self.used <= self.job.keys and self.observations <= self.job.observations,
            "operation budget",
        )
        if action is not None:
            require(validate(action)["kind"] != "stop", "stop is never dispatched")
        else:
            require(kind, "no extra look")
        if kind == "start":
            require(self.job.playing and matched, "unauthorized player handoff")
            self.frozen = True
        self.index += 1
        n = self.index
        channel = self.channel
        setup = scripts.command(n, channel.launch, kind, argument, matched) if kind else None
        if self.recorded is None:
            require(channel.number + 1 == n, "bridge index")
            channel.owner()
            if setup:
                atomic(channel.directory / f"setup.{n}", setup)
            view = channel.send(action)
            receipt = read(channel.directory / f"done.{n}")
        else:
            actual, receipt, view = self.recorded[n]
            require(actual == action, "physical action differs from selection")
        info = evidence(channel.directory, receipt, setup, self.frozen)
        settlement.settled(receipt)
        frame = scripts.Frame(receipt, info, view)
        self.frames[n] = frame
        return frame

    def frame(self, n):
        return self.frames[n]

    def finish(self):
        if self.recorded is None:
            return
        require(len(self.recorded) == self.index + 1, "unused or missing physical event")
        n = self.index + 1
        receipt = self.recorded[n][1]
        evidence(self.channel.directory, receipt, None, self.frozen)


class Playback:
    def __init__(self, run):
        self.run = run
        self.start = rows(run / "launches.jsonl")[0]
        info = self.start["info"]
        self.launch = info["launch"]
        self.directory = safe(run / "investigator" / self.launch)
        require(
            info["muted"] is True and not info["batch"] and (info["width"], info["height"]) == VIEW,
            "unverified viewport or mute",
        )
        self.receipts = investigator.sources(run)
        events = rows(run / "decisions.jsonl")
        stamps = [datetime.fromisoformat(r["utc"]) for r in events]
        require(stamps == sorted(stamps) and all(t.tzinfo for t in stamps), "bridge clock drift")
        self.recorded = {}
        self.completed = {}
        self.selected = {}
        for n, (_, block) in enumerate(groupby(events, key=lambda e: e["batch"]), 1):
            records = list(block)
            self.consume(n, records)
        require(len(self.recorded) == len(self.receipts) and self.recorded, "missing batch")
        for prefix in ("setup", "evidence", "before"):
            actual = {f.name for f in self.directory.glob(prefix + ".*")}
            if prefix == "before":
                expected = {f"before.{n}.png" for n, r in self.receipts.items() if r["keys"]}
            elif prefix == "evidence":
                expected = {f"evidence.{n}" for n in range(2, len(self.receipts) + 1)}
            else:
                expected = set()
                for n in range(2, len(self.receipts)):
                    expected.add(f"setup.{n}")
                    if read(self.directory / f"setup.{n}")["kind"] == "start":
                        break
            require(actual == expected, "missing or hidden private measurement")

    def consume(self, n, records):
        first, last = records[0], records[-1]
        r = self.receipts[n]
        names = (
            ["selected", "queued", "dispatched"]
            + (["consumed"] if r["keys"] else [])
            + ["driver_completed"]
        )
        ids = [f"{self.launch}.{n}.{i}" for i in range(len(r["keys"]))]
        require(
            [e["event"] for e in records] == names
            and all(
                e["schema"] == 1
                and e["launch"] == self.launch
                and e["batch"] == n
                and e["choice"] == f"c{n - 1}"
                and e["key_ids"] == ids
                for e in records
            )
            and "diagnostic" not in first
            and last["transform"] == pixels.VERSION
            and last["gate"] == settlement.gate(r)
            and last["effect"] == "unknown",
            "invalid press or settlement order",
        )
        kind = first["kind"]
        if n in (1, len(self.receipts)):
            require(
                kind == ("capture" if n == 1 else "quit") and not r["keys"],
                "invalid launch or shutdown",
            )
            action = None
        elif kind == "capture":
            require(not r["keys"], "camera pressed key")
            action = None
        else:
            action = validate(dict(kind=kind, keys=r["keys"]))
            require(kind != "stop", "invalid stop delivery")
        if r["keys"]:
            require(records[-2]["level"] == "Unity keyboard only", "unverified key")
        view = replay.verified_view(self.run, last, VIEW)
        require(digest(view) == last["view"], "changed view")
        self.recorded[n] = (action, r, view)
        self.selected[n], self.completed[n] = first, last

    def trace(self, job):
        return Trace(job, self, recorded=self.recorded)


def scripted(job, trace, saved=None):
    result = scripts.script(job, trace.take)
    if saved:
        r = trace.frames[result["marks"]["continue"]].receipt
        # Fresh identities have no preference. Game discovery must resolve
        # the copied single slot. A different world is never eligible.
        fields = (
            "game",
            "seed",
            "build",
            "character",
            "tick",
            "inventory",
            "zone",
            "x",
            "y",
            "hp",
            "drams",
            "settings",
            "slot",
        )
        delta = [k for k in fields if r[k] != saved["state"][k]]
        result["restored"] = dict(snapshot=saved["sha256"], differences=delta)
        if delta:
            result["available"] = False
    return result
