"""A fake end-to-end live run exercises orchestration without inference or Unity."""

import io
import json
import tempfile
import unittest
from contextlib import contextmanager, redirect_stdout
from pathlib import Path
from unittest.mock import patch
from fake_clock import press, sample

from player_sim import (
    investigator,
    local,
    mac,
    observer,
    player,
    replay,
    reports,
    resources,
    session,
    transport,
)
from player_sim.storage import (
    BASE,
    Refused,
    append,
    atomic,
    config,
    digest,
    new_dir,
    now,
    read,
    rows,
)


class Life(unittest.TestCase):
    @contextmanager
    def environment(self, actions, samples=None):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = Path(tmp.name).resolve()
        frames = list((replay.FIXTURES / "r07/frames").glob("*.png"))
        self.sent = []
        self.requests = []
        self.cfg = config()
        self.cfg["campaign"] = "test-canary"
        self.parent = root / self.cfg["campaign"]

        def fake_provider(cfg, route, body, timeout):
            self.requests.append(json.loads(body))
            return dict(
                model=local.MODEL,
                done=True,
                message=dict(content=json.dumps(next(actions))),
                prompt_eval_count=500,
                eval_count=15,
            )

        @contextmanager
        def fake_game(cfg, descriptor, run, viewport):
            directory = run / "investigator"

            def dispatch(path, data):
                atomic(path, data)
                if not path.name.startswith("command."):
                    return
                self.sent.append(data["kind"])
                n = data["batch"]
                png = frames[n % 2].read_bytes()
                if data["keys"]:
                    press(directory, data, png)
                atomic(directory / f"{n}.png", png)
                atomic(
                    directory / f"done.{n}",
                    dict(
                        **data,
                        **sample(n),
                        sha256=digest(png),
                        stable=True,
                        status="driver_completed",
                        seed=42,
                        tick=n,
                        game="hidden-canary",
                        character="canary",
                        drams=0,
                        hp=3,
                        zone="canary",
                        x=2,
                        y=3,
                        **(samples(n) if samples else dict(inventory=[], pools=[])),
                    ),
                )

            c = transport.Channel(run, directory, "canary", viewport, lambda: None, timeout=0.1)
            with patch.object(transport, "atomic", dispatch):
                try:
                    yield c, c.send()
                finally:
                    if not c.pending:
                        c.send(quit_game=True)

        with (
            patch.object(session, "ROOT", root),
            patch.object(session, "git", return_value=""),
            patch.object(
                session.shutil, "disk_usage", return_value=type("Disk", (), {"free": 10**11})
            ),
            patch.object(mac, "require_isolated", return_value={"sha256": "fixture"}),
            patch.object(local, "endpoint", fake_provider),
            patch.object(local, "verify_local", return_value="stub"),
            patch.object(session.build, "create", return_value=[{"app": "canary"}]),
            patch.object(mac, "game", fake_game),
            redirect_stdout(io.StringIO()),
        ):
            plan = session.dry_plan(self.cfg, "curious", 5)
            plan["viewport"] = [320, 180]
            yield plan

    def test_window_charges_every_choice_and_flags_never_change_behavior(self):
        actions = [
            dict(kind="tap", keys=[key]) for key in ("X", "X", "X", "Q", "Escape", "Q", "Escape")
        ]
        actions.append(dict(kind="stop", keys=[]))
        with self.environment(iter(actions)) as plan:
            plan.update(max_decisions=8, pilot_assignment="a01", sampling_seed=50)
            root = self.parent.parent
            cap = resources.Allocation(8, 8, 1, 30, 128)
            with resources.allocate(self.cfg, "a01", cap, root) as window:
                run = session.play(self.cfg, plan, window=window)
        observer.seal(run / "observer", replay.playback(run), {})
        summary, report = reports.generate(run)
        diagnostics = summary["diagnostics"]
        self.assertEqual(
            (diagnostics["repeats"][0]["count"], diagnostics["alternations"][0]["first"]), (3, 4)
        )
        self.assertIn("replay.html#4", report)
        self.assertEqual([r["action"] for r in rows(run / "calls.jsonl")], actions)
        self.assertEqual(window.calls, 8)
        self.assertEqual(self.sent, ["capture"] + ["tap"] * 7 + ["quit"])
        journal = rows(root / "test-canary-capacity.jsonl")
        self.assertEqual([e["ref"] for e in journal if e["event"] == "call"], [run.name] * 8)
        self.assertTrue(all("a01" not in r["messages"][0]["content"] for r in self.requests))

    def test_life_and_voluntary_stop(self):
        actions = iter(
            [dict(kind="tap", keys=["A"]), dict(kind="pause", keys=[]), dict(kind="stop", keys=[])]
        )
        with self.environment(actions) as plan:
            run = session.play(self.cfg, plan)
        self.assertEqual(self.sent, ["capture", "tap", "pause", "quit"])
        self.assertEqual([len(req["messages"][0]["images"]) for req in self.requests], [1, 2, 2])
        self.assertNotIn("canary", str(self.requests))
        self.assertEqual(read(run / "manifest.json")["exit"], "voluntary_stop")
        observer.seal(run / "observer", replay.playback(run), {})
        summary, _ = reports.generate(run)
        self.assertEqual((summary["actions"], summary["unknown"]), (2, 0))
        self.assertEqual(replay.branch(run, 3).record(), rows(run / "calls.jsonl")[2]["request"])
        path = run / "manifest.json"
        original = read(path)
        for change in (
            dict(sampling=original["sampling"] + 1),
            dict(model_version="other"),
            dict(config_digest="different"),
            dict(max_decisions=2),
        ):
            atomic(path, dict(original, **change), replace=True)
            with self.assertRaises(Refused):
                replay.playback(run)

    def test_experimental_turns_are_labeled_and_replay_without_the_next_action(self):
        actions = iter(
            [dict(kind="tap", keys=["A"]), dict(kind="pause", keys=[]), dict(kind="stop", keys=[])]
        )
        with self.environment(actions) as plan:
            with self.assertRaises(Refused):
                session.dry_plan(self.cfg, "curious", 5, True, "turns")
            with self.assertRaisesRegex(Refused, "context differs"):
                session.play(self.cfg, dict(plan, layout="turns"))
            self.assertFalse(self.sent)
            run = session.play(
                self.cfg, dict(plan, layout="turns", context=player.context("turns"))
            )
        self.assertEqual([len(p["messages"]) for p in self.requests], [1, 3, 3])
        self.assertEqual(
            json.loads(self.requests[2]["messages"][1]["content"]), dict(kind="pause", keys=[])
        )
        self.assertNotIn("canary", str(self.requests))
        observer.seal(run / "observer", replay.playback(run), {})
        summary, report = reports.generate(run)
        self.assertEqual(summary["diagnostics"]["layout"], "turns")
        self.assertIn("experimental turn layout", report)
        manifest = run / "manifest.json"
        atomic(manifest, dict(read(manifest), layout="combined"), replace=True)
        with self.assertRaises(Refused):
            replay.playback(run)
        manifest.unlink()
        (run / "calls.jsonl").unlink()
        self.assertEqual(
            json.loads(local.payload(replay.branch(run, 3), self.requests[2]["options"])),
            self.requests[2],
        )

    def test_failed_model_retains_attempt_and_delivers_nothing(self):
        with self.environment(iter([dict(kind="tap", keys=["../quit"])])) as plan:
            with self.assertRaises(Refused):
                session.play(self.cfg, plan)
        self.assertEqual(self.sent, ["capture", "quit"])
        self.assertEqual(len(rows(self.parent / "roster.jsonl")), 1)
        out = rows(self.parent / "outcomes.jsonl")[0]
        self.assertEqual(out["exit"], "quarantined")
        self.assertEqual(rows(self.parent / out["run"] / "calls.jsonl")[0]["error"], "Refused")

    def test_two_same_keys_in_one_chord_are_not_two_presses(self):
        with self.environment(iter([dict(kind="tap", keys=["A", "A"])])) as plan:
            with self.assertRaisesRegex(Refused, "invalid chord"):
                session.play(self.cfg, plan)
        self.assertEqual(self.sent, ["capture", "quit"])
        run = self.parent / rows(self.parent / "roster.jsonl")[0]["run"]
        (row,) = rows(run / "calls.jsonl")
        self.assertNotIn("action", row)
        self.assertEqual(row["rejected"]["eval_count"], 15)
        with patch.object(local, "endpoint", side_effect=AssertionError):
            replay.excluded_request(run, row)
            row["rejected"]["message"]["content"] = json.dumps(dict(kind="tap", keys=["A"]))
            with self.assertRaisesRegex(Refused, "marked invalid"):
                replay.excluded_request(run, row)

    def test_history_zero_can_still_show_two_images_and_branch_without_an_answer(self):
        actions = iter([dict(kind="tap", keys=["LeftShift", "M"]), dict(kind="stop", keys=[])])
        with self.environment(actions) as plan:
            run = session.play(self.cfg, dict(plan, context=player.context(history=0)))
        self.assertEqual(len(replay.playback(run)), 1)
        frozen = read(run / "player/2.json")
        self.assertEqual(frozen["before"]["recent"], [])
        self.assertIn("previous_view", frozen["before"])
        self.assertNotIn("LeftShift+M", str(frozen))
        (run / "calls.jsonl").unlink()
        (run / "manifest.json").unlink()
        req = replay.branch(run, 2)
        self.assertEqual(len(req.images), 2)
        self.assertEqual(req.fingerprint(), frozen["digest"])
        self.assertIsNone(req.prior_reply)

    def test_timeout_survives_clean_quit_and_read_only_report(self):
        original = sample

        def clock(n):
            if n == 2:
                return original(n, seconds=8, reason="effect", status="timed_out")
            return original(n if n < 2 else n + 8)

        answers = iter([dict(kind="tap", keys=["A"])] * 3)
        with (
            self.environment(answers) as plan,
            patch.object(reports, "ROOT", self.parent.parent),
            patch(__name__ + ".sample", side_effect=clock),
        ):
            with self.assertRaisesRegex(Refused, "timed_out"):
                session.play(self.cfg, plan)
            self.assertEqual(self.sent, ["capture", "tap", "quit"])
            self.assertEqual(len(self.requests), 1)
            name = self.cfg["campaign"]
            text = reports.campaign_report(name)
            self.assertIn("excluded technical failure", text)
            self.assertIn("2/3 settled, 1 timed out", text)
            self.assertEqual(text, reports.campaign_report(name, check=True))
            result = read(self.parent / "metrics.json")["attempts"][0]
            self.assertEqual(result["readiness"]["keyboard"], 1)
            with self.assertRaisesRegex(Refused, "quarantined"):
                replay.playback(self.parent / result["run"])

    def test_stop_call_usage_stays_within_its_reservation(self):
        with self.environment(iter([dict(kind="stop", keys=[])])) as plan:
            run = session.play(self.cfg, plan)
        calls = run / "calls.jsonl"
        row = rows(calls)[0]
        for changes in (dict(usd=1), dict(input=local.CONTEXT), dict(input=-1), dict(output=65)):
            atomic(calls, dict(row, usage=dict(row["usage"], **changes)), replace=True)
            with self.assertRaisesRegex(Refused, "model mismatch"):
                replay.playback(run)

    def test_expired_budget_after_reply_does_not_become_an_input(self):
        def check(budget):
            if len(rows(budget.run / "calls.jsonl")) == 2:
                raise Refused("time_limit")

        actions = iter([dict(kind="tap", keys=["A"]), dict(kind="tap", keys=["Enter"])])
        with self.environment(actions) as plan, patch.object(session.Budget, "check", check):
            run = session.play(self.cfg, plan)
        self.assertEqual(self.sent, ["capture", "tap", "quit"])
        self.assertEqual(len(self.requests), 2)
        sequence = replay.playback(run)
        self.assertEqual([r.action["keys"] for r in sequence], [["A"]])
        observer.seal(run / "observer", sequence, {})
        summary, report = reports.generate(run)
        self.assertEqual(summary["usage"]["calls"], 2)
        self.assertEqual(summary["exit"], "time_limit")
        self.assertIn("Enter at the limit. It was never dispatched.", report)
        manifest = run / "manifest.json"
        data = read(manifest)
        del data["withheld"]
        atomic(manifest, data, replace=True)
        with self.assertRaisesRegex(Refused, "withheld choice"):
            replay.playback(run)

    def test_new_isolation_cannot_mix_proofs_in_the_same_roster(self):
        with self.environment(iter([dict(kind="stop", keys=[])])) as plan:
            session.play(self.cfg, plan)
            original = (self.parent / "roster.jsonl").read_bytes()
            with (
                patch.object(mac, "require_isolated", return_value={"sha256": "new"}),
                patch.object(session.build, "create", side_effect=AssertionError),
                self.assertRaisesRegex(Refused, "isolation"),
            ):
                session.play(self.cfg, plan)
            self.assertEqual((self.parent / "roster.jsonl").read_bytes(), original)
            self.assertEqual(self.sent, ["capture", "quit"])

    def test_rejected_before_build_does_not_wait_for_observer_notes(self):
        with self.environment(iter([])) as plan, patch.object(reports, "ROOT", self.parent.parent):
            with self.assertRaisesRegex(Refused, "authorized"):
                session.play(self.cfg, dict(plan, mode="guided"))
            self.assertFalse(self.parent.exists())
            self.cfg["tokens"] = 1
            with self.assertRaisesRegex(Refused, "inference_limit"):
                session.play(self.cfg, plan)
            text = reports.campaign_report(self.cfg["campaign"])
            self.assertIn("excluded before launch", text)
            self.assertEqual(reports.campaign_report(self.cfg["campaign"], check=True), text)
            self.assertEqual(self.requests, [])
            self.assertEqual(self.sent, [])

    def test_repeat_counts_separate_keys_images_and_effects(self):
        answers = iter([dict(kind="tap", keys=["V"])] * 3 + [dict(kind="stop", keys=[])])
        with self.environment(answers) as plan:
            run = session.play(self.cfg, plan)
        observer.seal(run / "observer", replay.playback(run), {})
        summary, report = reports.generate(run)
        counts = summary["diagnostics"]
        self.assertEqual((counts["input_tokens"], counts["output_tokens"]), (2000, 60))
        self.assertEqual(len(counts["repeats"]), 1)
        group = counts["repeats"][0]
        self.assertEqual((group["first"], group["last"], group["unique_results"]), (1, 3, 2))
        self.assertEqual(group["observed_changes"], 3)
        self.assertEqual((group["position_changes"], group["tick_advances"]), (0, 3))
        self.assertIn("replay.html#1", report)

    def test_uncounted_launch_blocks_the_next_assignment(self):
        with self.environment(iter([dict(kind="stop", keys=[])])) as plan:
            session.play(self.cfg, plan)
            (self.parent / "outcomes.jsonl").unlink()
            with self.assertRaisesRegex(Refused, "no recorded exit"):
                session.play(self.cfg, plan)
        self.assertEqual(len(self.requests), 1)
        self.assertEqual(len(rows(self.parent / "roster.jsonl")), 1)

    def test_call_registration_and_error_record_cannot_be_silently_replaced(self):
        with self.environment(iter([dict(kind="tap", keys=["bad"])])) as plan:
            with self.assertRaises(Refused):
                session.play(self.cfg, plan)
        name = rows(self.parent / "roster.jsonl")[0]["run"]
        run = self.parent / name
        usage = read(run / "manifest.json")["resources"]
        attempts = [dict(run=name, review="excluded technical failure", usage=usage)]
        call, end = rows(self.parent / "budget.jsonl")
        with patch("socket.socket", side_effect=AssertionError):
            reports.check_budget(self.parent, attempts, [call, end])
            for log in (
                [call],
                [end],
                [call, call, end],
                [end, call],
                [call, end, end],
                [dict(call, usd=1), end],
                [dict(call, reserved=1), end],
                [dict(call, run="other"), end],
                [dict(call, utc="2099-01-01T00:00:00+00:00"), end],
            ):
                with self.subTest(log=log), self.assertRaises(Refused):
                    reports.check_budget(self.parent, attempts, log)
            snapshot = run / "player/1.json"
            atomic(snapshot, dict(read(snapshot), wire="different"), replace=True)
            with self.assertRaises(Refused):
                reports.check_budget(self.parent, attempts, [call, end])

    def test_preflight_has_an_independent_recording_and_no_behavioral_assignment(self):
        with self.environment(iter([dict(kind="stop", keys=[])])) as plan:
            run = session.play(self.cfg, plan)
        log = rows(self.parent / "budget.jsonl")
        scratch = new_dir(self.parent.parent / "engineering") / run.name
        run.rename(scratch)
        append(self.parent / "preflight.jsonl", run=run.name)
        with patch("socket.socket", side_effect=AssertionError):
            reports.check_budget(self.parent, [], log)
            (scratch / "player/1.json").unlink()
            with self.assertRaises(OSError):
                reports.check_budget(self.parent, [], log)

    def test_guided_operator_has_no_model_and_rebuilds_the_control(self):
        def samples(n):
            return dict(
                inventory=[f"v|flask|1|water|{4 if n < 11 else 3}|"],
                pools=[] if n < 11 else ["p|water|1|1|3"],
            )

        inputs = [
            "C",
            "LeftArrow",
            "mark context try talking",
            "C",
            "Enter",
            "Escape",
            "C",
            "LeftArrow",
            "mark deliberate pour one",
            "P",
            "RightArrow",
            "Enter",
            "stop",
        ]
        with (
            self.environment(iter([]), samples) as plan,
            patch("builtins.input", side_effect=inputs),
            patch("select.select", return_value=([1], [], [])),
            patch.object(local, "verify_local", side_effect=AssertionError),
        ):
            registered = reports.compare(BASE / "plans/well.json")
            plan.update(
                mode="guided",
                max_decisions=15,
                inference_calls=0,
                study={k: registered[k] for k in ("plan", "sha256")},
            )
            run = session.play(self.cfg, plan, True)
        self.assertFalse(self.requests)
        self.assertFalse((run / "calls.jsonl").exists())
        sequence = replay.playback(run)
        self.assertEqual(len(sequence), 10)
        observer.seal(run / "observer", sequence, {"10": "The tile changed."})
        summary, report = reports.generate(run)
        self.assertEqual(summary["exit"], "operator_stop")
        self.assertEqual(summary["water"]["changes"][0]["step"], 10)
        self.assertIn("| 10 | -1 | +1 | yes |", report)
        self.assertNotIn("pour one", str(read(run / "observer/sealed.json")))
        self.assertIn("pour one", str(summary["water"]["declarations"]))
        self.assertIn(registered["sha256"], report)
        (run / "investigator/operator.jsonl").unlink()
        self.assertEqual(reports.generate(run)[0]["water"]["status"], "not evaluable")
        manifest = read(run / "manifest.json")
        manifest["study"]["plan"]["question"] = "after the fact"
        atomic(run / "manifest.json", manifest, replace=True)
        with self.assertRaisesRegex(Refused, "inconsistent guided"):
            replay.playback(run)

    def test_original_bridge_artifacts_are_required_for_live_evidence(self):
        actions = iter([dict(kind="tap", keys=["V"]), dict(kind="stop", keys=[])])
        with self.environment(actions) as plan:
            run = session.play(self.cfg, plan)
        private = run / "investigator"
        folder = new_dir(private / "canary")
        info = {"launch": "canary"}
        lease = dict(schema=1, utc=now(), run=run.name, keys=str(folder), info=info)
        append(run / "launches.jsonl", event="start", pid=4, **lease)
        append(run / "launches.jsonl", event="exit", pid=4, code=0)
        atomic(folder / "launch.json", lease)
        atomic(folder / "ready", dict(info, pid=4))
        atomic(folder / "background", b"4 canary")
        log = private / "receipts.jsonl"
        receipts = rows(log)
        log.unlink()
        for entry in receipts:
            n = entry["batch"]
            append(log, **entry)
            atomic(folder / f"done.{n}", entry["receipt"])
            for name in (f"command.{n}", f"input.{n}", f"{n}.png", f"before.{n}.png"):
                if (private / name).exists():
                    (private / name).rename(folder / name)
        self.assertEqual(len(investigator.sources(run)), 3)
        with self.assertRaises(Refused):
            atomic(folder / "input.4", {})
            investigator.sources(run)
        (folder / "input.4").unlink()
        atomic(folder / "input.2", dict(read(folder / "input.2"), pressed=False), replace=True)
        with self.assertRaises(Refused):
            investigator.sources(run)

    def test_clock_records_stay_separate_and_wrong_launch_fails(self):
        answers = iter([dict(kind="tap", keys=["R"]), dict(kind="stop", keys=[])])
        with self.environment(answers) as plan:
            run = session.play(self.cfg, plan)
        records = investigator.sources(run)
        records[2].pop("wait")  # Exercise the legacy clock fallback.
        records[2]["clock"] = 10.1
        records[2]["ui"] = "Normal"
        info = dict(launch="canary", width=320, height=180, muted=True, batch=False, bundle="A")
        desc = dict(game=self.cfg["game"], bundle="A")
        m = dict(read(run / "manifest.json"), build=desc)
        append(run / "launches.jsonl", event="start", info=info, build=desc, resume=None)
        folder = new_dir(run / "investigator/canary")
        atomic(folder / "input.2", dict(ui="Menu", tick=1, down=9.5, up=9.6))
        items = [dict(batch=2, step=1)]
        investigator.link_live(run, items, records, m)
        evidence = items[0]["timing"]
        self.assertEqual(evidence["ui_before_queue"], "Menu")
        self.assertEqual(evidence["ui_after"], "Normal")
        self.assertEqual(evidence["unity_capture"], 10.1)
        self.assertEqual(evidence["key_ids"], ["canary.2.0"])
        self.assertIn("presented_utc", evidence)
        for edit in (dict(realized_seed=-1), dict(viewport=[1280, 800]), dict(starting_state="x")):
            with self.assertRaises(Refused):
                investigator.link_live(run, items, records, dict(m, **edit))

    def test_campaign_preserves_failed_retry_pending_and_missing(self):
        answers = iter([dict(kind="tap", keys=["bad"]), dict(kind="stop", keys=[])])
        with self.environment(answers) as plan, patch.object(reports, "ROOT", self.parent.parent):
            with self.assertRaises(Refused):
                session.play(self.cfg, plan)
            original = rows(self.parent / "roster.jsonl")[0]["run"]
            with self.assertRaises(Refused):
                session.assignment(
                    self.parent, dict(plan, retry_of=original, layout="turns"), "retry"
                )
            with self.assertRaises(Refused):
                session.assignment(
                    self.parent, dict(plan, retry_of=original, profile="livelihood"), "retry"
                )
            run = session.play(self.cfg, dict(plan, retry_of=original))
            with self.assertRaises(Refused):
                session.assignment(self.parent, dict(plan, retry_of=run.name), "retry")
            campaign = self.cfg["campaign"]
            pending = reports.campaign_report(campaign)
            self.assertIn("pending visible review", pending)
            self.assertFalse((run / "report.md").exists())
            observer.seal(run / "observer", replay.playback(run), {})
            text = reports.campaign_report(campaign)
            self.assertIn("1 assignments · 2 attempts", text)
            self.assertIn("excluded technical failure", text)
            self.assertIn("reconciled", text)
            self.assertEqual(text, reports.campaign_report(campaign))
            metrics = read(self.parent / "metrics.json")
            self.assertEqual(metrics["assignments"], {original: [original, run.name]})
            self.assertEqual(metrics["reserved_calls"], 2)
            with (
                patch.object(reports, "atomic", side_effect=AssertionError),
                patch("socket.socket", side_effect=AssertionError),
            ):
                self.assertEqual(text, reports.campaign_report(campaign, check=True))
            (run / "report.md").write_text("incorrect")
            with self.assertRaises(Refused):
                reports.campaign_report(campaign, check=True)
            self.assertEqual((run / "report.md").read_text(), "incorrect")
            (run / "manifest.json").unlink()
            self.assertIn("unresolved", reports.campaign_report(campaign))
