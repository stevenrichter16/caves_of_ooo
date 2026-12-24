"""A disposable outer run. Replace native/build services and provider bytes only."""

import plistlib
import time
import unittest
from contextlib import contextmanager, nullcontext
from types import SimpleNamespace as NS
from unittest.mock import patch

from test_p4_v4 import IDEA, LEARN, STOP, Connection, batch, cells, receipt, use
from test_phase4_live import Disk

from campaign2 import engine as base
from campaign2 import fixtures as f
from campaign2 import synthetic
from p4_stage_b import capture, reports, scripts
from p4_stage_b import engine as reviewed
from p4_stage_b_v2 import budget, closeout, dispatch, operations, pilot, plan, play
from phase4 import fixtures
from player_sim import mac
from player_sim.checkpoints import identity
from player_sim.controls import tap
from player_sim.storage import (
    Refused,
    append,
    atomic,
    canonical,
    digest,
    file_hash,
    new_dir,
    read,
    require,
    rows,
    tree_hash,
)
from sixway.experiment import log
from sixway.store import Journal
from starter_b import domain, shutdown, watch
from subscription.network import Halt

bind = closeout._bound
UNIT = closeout.UNIT
PANEL = NS(visible=lambda _book: nullcontext())


class Store(Disk):
    def __init__(self, home):
        super().__init__(home)
        self.binding.update(study=plan.STUDY, slots=plan.PLAN["roster"])
        self.enrollment.update(ceiling=66, settling=plan.SETTLING, revision="fixture")
        self.logs = {
            n: Journal(home, n, self.owner, create=True)
            for n in (*self.logs, "stability")
        }
        new_dir(home / "records")

    def validate(self, *, idle=False):
        super().validate()
        for item in self.logs.values():
            item._check()


class Runtime:
    """No installed launcher. Use the real guard, filesystem camera and unit controller."""

    play = play
    check_seals = staticmethod(reviewed.check_seals)
    _prior = reviewed._prior

    def __init__(self, store):
        self.root = new_dir(store.home / "export")
        self.ticks = 10.0
        self.apps = []
        self.paths = {}
        for i, token in enumerate(("prior", "child")):
            directory = new_dir(self.root / token)
            bundle = "fixture." + token
            product = "PlayerSim" + token
            app = {
                "bundle": bundle,
                "product": product,
                "sha256": digest(token.encode()),
                "app": str(directory / (product + ".app")),
            }
            atomic(directory / "build.json", app)
            self.apps.append(app)
            self.paths[bundle] = (
                self.root / ("domain" if i else "opening-domain"),
                directory / "preferences",
            )
        self.saved = {
            "state": identity(synthetic.frame(2).receipt),
            "sha256": digest(b"test"),
        }
        host = NS(
            append=append,
            new_run=mac.new_run,
            preflight=lambda *a: None,
            require_isolated=lambda cfg: None,
        )
        launcher = NS(CFG={"fixture": True}, game=self.game, create=self.create)
        build = NS(domain_paths=self.paths.__getitem__, fresh=self.fresh)
        self._core = NS(
            registered=self.registered, mac=host, launcher=launcher, build=build
        )
        self._core.execute = bind(
            base.execute,
            plan=plan,
            operations=operations,
            launcher=launcher,
            mac=host,
            instrument=NS(install=lambda path: None),
            export_wait=NS(compiler_barrier=lambda space: nullcontext()),
            run_one=self.run_one,
            finish=self.finish,
        )
        args = {
            "__package__": play.__package__,
            "__spec__": play.__spec__,
            "capture": capture,
            "compare": reviewed.compare,
            "parent": lambda s, w: self.saved,
            "build": build,
            "launcher": launcher,
            "mac": host,
            "scripts": NS(registration=bind(scripts.registration, plan=plan)),
            "fork": lambda *a: nullcontext(),
            "siblings": lambda *a: {},
            "run_index": bind(base.run_index, plan=plan, operations=operations),
        }
        self.child = bind(base.run_one, **args)
        self.verify = bind(base.verify_run, **args)
        self.sealed = bind(reviewed.sealed, _core=self._core)

    def monotonic(self):
        self.ticks += 0.001
        return self.ticks

    time_ns = staticmethod(time.time_ns)

    def pause(self, dt):
        self.ticks += dt

    @contextmanager
    def for_products(self, st):
        require(self.root.parent == st.home, "wrong fixture")
        domain.unique(self.apps)
        try:
            yield
        finally:
            domain.unique(self.apps)

    def create(self, st, space, unit, count):
        assert count == 2 and st.home == self.root.parent and unit == UNIT
        return self.root, self.apps

    def registered(self, st, unit):
        assert st.home == self.root.parent and unit == UNIT
        return self.root, {"tokens": ["prior", "child"]}

    def fresh(self, bundle, product):
        assert not any(p.exists() for p in self.paths[bundle])

    @contextmanager
    def game(self, space, app, run, resume, *, until):
        host = self._core.mac
        host.preflight(self._core.launcher.CFG, app, resume)
        home, prefs = self.paths[app["bundle"]]
        new_dir(home)
        new_dir(home / "Saves")
        atomic(home / ".sim-owner", app["sha256"].encode())
        fields = {**domain.SCREEN, **dict.fromkeys(domain.SESSION, app["bundle"])}
        fields["unity.player_session_count"] = "1"
        atomic(prefs, plistlib.dumps(fields))
        if run.name == "opening":
            # The opening is a fixture. Only the child is an autonomous actor.
            launch = "opening"
            new_dir(run / "investigator" / launch)
            host.append(
                run / "launches.jsonl",
                event="start",
                run=run.name,
                build=app,
                pid=1,
                resume=None,
                info={"bundle": app["bundle"], "root": str(home), "launch": launch},
            )
            yield None
            append(
                run / "investigator/receipts.jsonl",
                receipt=synthetic.frame(1, launch=launch).receipt,
            )
            host.append(run / "launches.jsonl", event="exit", pid=1, code=0)
        else:
            original = synthetic.frame

            def normal(*a, **kw):
                kw["ui"] = "Normal"
                return original(*a, **kw)

            with (
                patch.object(synthetic, "frame", normal),
                patch.object(synthetic, "append", host.append),
                synthetic.game(self.root, run.name, product=app) as channel,
            ):
                launch = channel.launch
                yield channel, None
        final = rows(run / "investigator/receipts.jsonl")[-1]["receipt"]
        atomic(
            run / "investigator" / launch / "local-settings.json",
            {"launch": launch, "batch": final["batch"], "keys": []},
        )

    def run_one(self, r, unit, folder, apps, job, app):
        if job.playing:
            seal = self.child(r, unit, folder, apps, job, app)
            self.verify(r.store, unit, folder, job, app, seal, r.book)
            reports.release(r.book, folder / job.name)
            return seal
        st = r.store
        run = mac.new_run(folder, job.name)
        st.journal("assignments").write("launch", unit=unit, run=job.name)
        with self._core.launcher.game(
            r.capacity, app, run, until=time.monotonic() + 60
        ):
            atomic(run / "record.json", self.saved)
        seal = {"record": file_hash(run / "record.json"), "run": tree_hash(run)}
        st.journal("assignments").write("exit", unit=unit, run=job.name, seal=seal)
        return seal

    def archive(self, st, unit, book):
        (closed,) = log(st, "closed")
        self.sealed(st, unit, "opening")
        self.verify(
            st,
            unit,
            self.root,
            operations.child,
            self.apps[1],
            closed["results"][plan.LIFE],
            book,
        )
        return shutdown.audit_unit(self._core, st, unit, plan.SETTLING)

    def finish(self, r, unit):
        # There are no build artifacts to retire. Pin the fixture's replay in
        # its own journal at exactly the same boundary as native retirement.
        r.store.journal("cleanup").write(
            "retired", unit=unit, proof=self.archive(r.store, unit, r.book)
        )

    def check(self, st, unit, book):
        (record,) = st.journal("cleanup").items
        require(
            record["kind"] == "retired"
            and self.archive(st, unit, book) == record["data"]["proof"],
            "fixture replay",
        )
        return "verified before removal"


@contextmanager
def fixture(*replies):
    with f.folders() as root:
        st = Store(root)
        runtime = Runtime(st)
        b = budget.Book(st, vault=f.Vault())
        f.start(b)
        space = NS(store=st, check=lambda *a: None, phase=lambda *a, **kw: None)
        channel = Connection(b, [tap("Enter"), cells(use(1), use(2)), *replies])
        runner = dispatch.Runner(b, space, channel)
        st.journal("assignments").write(
            "qualified", plan={**plan.prior.report(), **plan.PLAN}
        )
        events = st.journal("events")
        for stage in plan.ORDER[:-1]:
            events.write("begin", stage=stage)
            result = pilot.check(b, runner) if stage == "pilot" else {"fixture": True}
            events.write(
                "done",
                stage=stage,
                result=result,
                heads={k: v.head for k, v in st.logs.items() if k != "events"},
            )
        fast = watch.observe
        with (
            patch.object(domain, "domain_paths", runtime.paths.__getitem__),
            patch.object(shutdown, "time", runtime),
            patch.object(watch, "time", runtime),
            patch.object(
                watch,
                "observe",
                lambda *a: fast(*a, clock=runtime.monotonic, pause=runtime.pause),
            ),
        ):
            yield runner, runtime


FAULT = [tap("RightArrow"), batch(LEARN, IDEA), tap("DownArrow"), cells(use(1), use(1))]
VALID = cells(use(1), use(2), LEARN)


def final_clock(runner, seconds):
    """Advance only the private dispatcher clock during the last fixture request."""
    now = int(time.monotonic()) + 1
    sent = runner.connection.inner.sent
    clock = NS(monotonic=lambda: now + (seconds if len(sent) >= 6 else 0))
    return patch.object(dispatch._impl, "time", clock)


class Closeout(unittest.TestCase):
    def test_colliding_product_stops_before_game(self):
        with fixture(*FAULT) as (r, engine):
            # Both identities are independently valid, but point at one domain.
            engine.paths[engine.apps[1]["bundle"]] = engine.paths[
                engine.apps[0]["bundle"]
            ]
            with self.assertRaisesRegex(Refused, "shared identity"):
                closeout.collect(r, engine=engine, panel=PANEL)
            self.assertFalse(log(r.store, "opened"))
            self.assertFalse(log(r.store, "post-exit"))
            self.assertEqual(len(r.connection.inner.sent), 2)
            self.assertEqual(r.book.summary()["remaining"], 0)

    def test_second_update_halt_through_exit_and_read_only_audit(self):
        self.check_second_update(FAULT[-1], "invalid", 100)
        # A response error still takes priority over missing usage and timeout.
        self.check_second_update(fixtures.completed(FAULT[-1]), "invalid", None, 91)

    def test_second_update_with_missing_usage(self):
        self.check_second_update(fixtures.completed(VALID), "usage-monitor", None)

    def test_second_update_over_response_limit(self):
        total = plan.LIMITS["per_response_tokens"] + 1
        reply = fixtures.completed(
            VALID,
            usage={
                "input_tokens": total - 10,
                "output_tokens": 10,
                "total_tokens": total,
            },
        )
        # The usage stop also wins when both limits are exceeded.
        for seconds in (1, 91):
            with self.subTest(seconds=seconds):
                self.check_second_update(reply, "usage-monitor", total, seconds)

    def test_second_update_timeout(self):
        self.check_second_update(VALID, "timeout", 100, 91)

    def check_second_update(self, final, cause, tokens, seconds=1):
        with fixture(*FAULT[:-1], final) as (runner, engine):
            st, b = runner.store, runner.book
            with final_clock(runner, seconds), self.assertRaises(Halt) as halted:
                closeout.collect(runner, engine=engine, panel=PANEL)
            self.assertEqual(halted.exception.category, cause)
            self.assertEqual(b.closure["reason"], cause)
            self.assertEqual(b.fault, cause)
            self.assertEqual(b.summary()["remaining"], 0)
            self.assertEqual(b.reconcile(), b.watermark())
            self.assertEqual(len(log(st, "post-exit")), 1)
            self.assertEqual(st.journal("events").items[-1]["kind"], "halt")
            sealed = receipt(runner, 5)
            self.assertEqual(sealed["duration"], seconds)
            summary = b.receipts[plan.SLOTS[5].id]
            self.assertEqual(summary["hash"], digest(canonical(sealed)))
            self.assertEqual(summary["tokens"], tokens)
            if cause == "invalid":
                self.assertEqual(
                    sealed["result"]["rejection"],
                    {"code": "duplicate-slot", "index": 2, "slot": 1},
                )
            else:
                self.assertIsNone(summary["fault"])
                self.assertIsNone(sealed["result"]["fault"])
                self.assertEqual(sealed["result"]["update"], VALID)
                self.assertNotIn("rejection", sealed["result"])
            with self.assertRaises(Refused):
                closeout.collect(runner, engine=engine, panel=PANEL)
            original = tree_hash(st.home)
            with (
                patch.object(b.vault, "get", side_effect=AssertionError),
                patch.object(runner.connection, "generate", side_effect=AssertionError),
            ):
                report = closeout.halted(st, engine)
            self.assertEqual(tree_hash(st.home), original)
            self.assertEqual(
                report,
                {
                    "completed": False,
                    "ledger_closed": True,
                    "remaining": 0,
                    "attempts": 6,
                    "known_tokens": 500 + (tokens or 0),
                    "unknown_usage": int(tokens is None),
                    "choice_attempts": 2,
                    "decisions": 2,
                    "delivered": 2,
                    "commits": 1,
                    "failed_role": "update",
                    "shutdown_verified": True,
                    "post_exit": "verified",
                },
            )
            run, _ = engine.sealed(st, UNIT, plan.LIFE)
            tape = rows(run / "player/events.jsonl")
            (after,) = [row["after"] for row in tape if row["event"] == "memory"]
            self.assertEqual(after["active"], [1, 2])
            self.assertEqual([r["event"] for r in tape[-2:]], ["view", "withheld"])
            self.assertEqual(
                [e["slot"] for e in log(st, "memory-intent")], [plan.SLOTS[3].id]
            )
            self.assertEqual(len(runner.connection.inner.sent), 6)
            physical = rows(run / "investigator/receipts.jsonl")
            self.assertEqual(
                [r["receipt"]["keys"] for r in physical if r["receipt"]["keys"]],
                [["C"], ["RightArrow"], ["DownArrow"]],
            )
            cards = reports.preliminary(b, run)
            self.assertTrue(cards["incomplete"])
            self.assertNotIn("rejection", canonical(cards).decode())
            self.assertNotIn("glowed", canonical(cards).decode())

    def test_close_reason_cannot_create_a_stop_at_the_limits(self):
        total = plan.LIMITS["per_response_tokens"]
        valid = fixtures.completed(VALID, usage={"total_tokens": total})
        with fixture(*FAULT[:-1], valid) as (r, engine):
            settle = r.book.settle

            def wrong_stop(slot, reply):
                settle(slot, reply)
                if slot == plan.SLOTS[5]:
                    self.assertIsNone(r.book.fault)
                    # Force matching halt and closure records even though
                    # the sealed receipt exceeded neither limit.
                    r.book.fault = "timeout"

            with (
                final_clock(r, plan.LIMITS["operation_seconds"]),
                patch.object(r.book, "settle", wrong_stop),
                self.assertRaises(Halt),
            ):
                closeout.collect(r, engine=engine, panel=PANEL)
            self.assertEqual(r.book.closure["reason"], "timeout")
            self.assertEqual(r.book.summary()["remaining"], 0)
            self.assertEqual(len(log(r.store, "post-exit")), 1)
            with self.assertRaisesRegex(Refused, "incomplete or changed halted prefix"):
                closeout.halted(r.store, engine)
            self.assertEqual(len(r.connection.inner.sent), 6)

    def test_usage_halt_requires_the_original_final_receipt(self):
        with fixture(*FAULT[:-1], fixtures.completed(VALID)) as (r, engine):
            with self.assertRaises(Halt):
                closeout.collect(r, engine=engine, panel=PANEL)
            self.assertEqual(r.book.closure["reason"], "usage-monitor")
            path = r.store.home / "receipts" / (plan.SLOTS[5].id + ".json")
            changed = read(path)
            changed["result"]["usage"] = {"total_tokens": 100}
            atomic(path, changed, replace=True)
            with self.assertRaises(Refused):
                closeout.halted(r.store, engine)
            path.rename(path.with_suffix(".held"))
            with self.assertRaises((Refused, FileNotFoundError)):
                closeout.halted(r.store, engine)
            self.assertFalse(path.exists())
            self.assertEqual(r.book.summary()["remaining"], 0)
            self.assertEqual(len(r.connection.inner.sent), 6)

    def test_success_stays_distinct_from_safety_stop(self):
        with fixture(tap("L"), batch(LEARN), STOP) as (r, engine):
            result = closeout.collect(r, engine=engine, panel=PANEL)
            self.assertEqual(result["stage"], UNIT)
            self.assertEqual(r.store.journal("events").items[-1]["kind"], "done")
            self.assertEqual(len(log(r.store, "post-exit")), 1)
            self.assertEqual(len(r.book.skips), 61)
            r.book.close("complete")
            with self.assertRaises(Refused):
                closeout.halted(r.store, engine)
            _, played, cards = closeout.exit_evidence(r.book, engine)
            self.assertEqual(played["end"], "voluntary-stop")
            self.assertFalse(cards["incomplete"])

    def test_exit_or_retirement_interruption_never_releases(self):
        for missing in ("checked", "retired"):
            with self.subTest(missing=missing), fixture(*FAULT) as (r, engine):
                logbook = r.store.journal(
                    "stability" if missing == "checked" else "cleanup"
                )
                write = logbook.write

                def drop_final(kind, *, missing=missing, write=write, **data):
                    if kind == missing and len(r.book.attempts) == 6:
                        return
                    write(kind, **data)

                with (
                    patch.object(logbook, "write", drop_final),
                    self.assertRaises(Refused),
                ):
                    closeout.collect(r, engine=engine, panel=PANEL)
                self.assertTrue(r.book.closure)
                self.assertEqual(r.book.summary()["remaining"], 0)
                self.assertEqual(len(r.connection.inner.sent), 6)
                self.assertFalse(log(r.store, "post-exit"))
                with self.assertRaises(Refused):
                    closeout.halted(r.store, engine)
                with self.assertRaises(Refused):
                    closeout.collect(r, engine=engine, panel=PANEL)
                self.assertFalse(log(r.store, "post-exit"))

    def test_damaged_exit_or_seal_refuses_readback(self):
        with fixture(*FAULT) as (r, engine):
            with self.assertRaises(Halt):
                closeout.collect(r, engine=engine, panel=PANEL)
            st = r.store
            usage = st.journal("usage").path
            original = usage.read_bytes()
            changed = original.replace(b'"invalid"', b'"INVALID"', 1)
            self.assertNotEqual(changed, original)
            self.assertEqual(len(changed), len(original))
            usage.write_bytes(changed)
            with self.assertRaises(Refused):
                closeout.halted(st, engine)
            usage.write_bytes(original)
            release = st.journal("assignments")
            with (
                patch.object(release, "items", release.items[:-1]),
                self.assertRaises(Refused),
            ):
                closeout.halted(st, engine)
            run, _ = engine.sealed(st, UNIT, plan.LIFE)
            path = run / "launches.jsonl"
            before = rows(path)
            self.assertEqual(before[-1]["event"], "exit")
            atomic(path, canonical(before[0]) + b"\n", replace=True)
            with self.assertRaises(Refused):
                closeout.halted(st, engine)
            self.assertEqual(len(r.connection.inner.sent), 6)
            self.assertEqual(len(rows(path)), 1)

    def test_bad_action_keeps_zero_deliveries(self):
        with fixture(fixtures.completed({"kind": "tap", "keys": ["unsupported"]})) as (
            r,
            engine,
        ):
            with self.assertRaises(Halt):
                closeout.collect(r, engine=engine, panel=PANEL)
            report = closeout.halted(r.store, engine)
            self.assertEqual(report["unknown_usage"], 1)
            self.assertEqual(report["choice_attempts"], 1)
            self.assertEqual(
                (report["decisions"], report["delivered"], report["commits"]), (0, 0, 0)
            )
            self.assertEqual(
                receipt(r, 2)["result"]["rejection"],
                {"code": "action-shape", "index": None, "slot": None},
            )
            self.assertNotIn("unsupported", str(receipt(r, 2)["result"]))
            path = engine.root / plan.LIFE / "record.json"
            self.assertEqual(read(path)["played"]["end"], "safety-stop")
