"""Synthetic domains only. No real launch, credentials or deliberate interference outside temp."""

import copy
import os
import plistlib
import tempfile
import time
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch

from player_sim.storage import Refused, atomic, rows, tree_hash
from sixway import space
from sixway.store import Journal
from starter_b import domain, shutdown, watch
from starter_b.lab import operations, store

ID = "a" * 32
P = {"minimum": 10, "quiet": 5, "timeout": 40, "max_gap": 1.5, "step": 1}


class Fixture(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.base = Path(self.temp.name).resolve()
        self.root = self.base / "support"
        self.root.mkdir()
        self.saves = self.root / "Saves"
        self.saves.mkdir()
        self.saved = self.saves / "save"
        atomic(self.saved, b"original")
        self.p = self.base / "private.plist"
        self.app = dict(
            bundle="com.example.test",
            sha256="d" * 64,
            app=str(self.base / "test/PlayerSimtest.app"),
            product="PlayerSimtest",
        )
        atomic(self.root / ".sim-owner", self.app["sha256"].encode())
        self.data = {**domain.SCREEN, **{k: "2" for k in domain.SESSION}}
        self.folder = self.base / "samples"
        self.mock = patch.object(domain, "domain_paths", return_value=(self.root, self.p))
        self.mock.start()
        self.addCleanup(self.mock.stop)
        self.t = 0

    def persist(self, items=None, *, xml=False):
        raw = plistlib.dumps(
            self.data if items is None else items,
            fmt=plistlib.FMT_XML if xml else plistlib.FMT_BINARY,
        )
        atomic(self.p, raw, replace=True)

    def run_series(self, changes, *, last="", check=lambda: None):
        def clock():
            return self.t

        def wait(amount):
            self.t += amount
            if self.t in changes:
                changes[self.t]()

        result = watch.observe(
            self.folder, self.app, 0, watch.Window(P, last), check, clock=clock, pause=wait
        )
        self.assertEqual(result, watch.replay(self.folder, P, dict(last=last)))
        return result

    def test_immediate(self):
        self.persist()
        rec = self.run_series({})
        self.assertEqual((rec["seconds"], rec["changes"]), (10, []))
        self.assertEqual(rec["state"]["tree"]["tree"], tree_hash(self.root))
        self.assertEqual(rec["state"]["tree"]["save"], tree_hash(self.saves))

    def test_first_later_than_initial_quiet(self):
        rec = self.run_series({8: self.persist})
        self.assertEqual(rec["seconds"], 13)
        self.assertEqual(rec["changes"][0]["kind"], "created")

    def test_multiple_delayed_semantic_atomic_and_serial(self):
        self.persist({"unity.cloud_userid": "2"})
        result = self.run_series(
            {4: self.persist, 8: lambda: self.persist(xml=True), 12: lambda: self.persist(xml=True)}
        )
        self.assertEqual(result["seconds"], 17)
        self.assertEqual(
            [c["kind"] for c in result["changes"]], ["content", "serialization", "metadata"]
        )
        self.assertTrue(all(c["replaced"] for c in result["changes"]))
        self.assertIn("Screenmanager Resolution Height", result["changes"][0]["keys"])

    def test_persistent_rewrites(self):
        self.persist()
        with self.assertRaisesRegex(Refused, "timeout"):
            self.run_series({t: self.persist for t in range(1, 50, 2)})

    def test_missing(self):
        with self.assertRaisesRegex(Refused, "timeout"):
            self.run_series({})

    def test_malformed(self):
        atomic(self.p, b"wrong")
        with self.assertRaises(plistlib.InvalidFileException):
            self.run_series({})

    def test_wrong_or_incomplete_state(self):
        self.persist({**self.data, domain.LAST: ID})
        with self.assertRaises(Refused):
            self.run_series({}, last="b" * 32)
        with self.assertRaises(Refused):
            domain.expected(domain.plist(self.p), "")
        self.persist({"unity.cloud_userid": "2"})
        with self.assertRaises(Refused):
            domain.expected(domain.plist(self.p), "", final=True)
        self.persist({**self.data, "unknown": "x"})
        with self.assertRaises(Refused):
            domain.expected(domain.plist(self.p), "")

    def test_replaced_save(self):
        self.persist()
        with self.assertRaisesRegex(Refused, "support changed"):
            self.run_series({3: lambda: atomic(self.saved, b"original", replace=True)})

    def test_save_change(self):
        self.persist()
        with self.assertRaisesRegex(Refused, "support changed"):
            self.run_series({3: lambda: atomic(self.saved, b"foreign", replace=True)})

    def test_tampered_archive(self):
        self.persist()
        self.run_series({})
        content = rows(self.folder)
        content.pop(3)
        from player_sim.storage import canonical

        atomic(self.folder, b"".join(canonical(row) + b"\n" for row in content), replace=True)
        with self.assertRaisesRegex(Refused, "insufficient"):
            watch.replay(self.folder, P, dict(last=""))

    def test_hard_links_and_symbolic_links(self):
        self.persist()
        os.link(self.p, self.base / "alias")
        with self.assertRaises(Refused):
            domain.read_domain(self.app)
        (self.base / "alias").unlink()
        (self.saves / "alias").symlink_to(self.saved)
        with self.assertRaises(Refused):
            domain.read_domain(self.app)

    def test_foreign_and_shared_ownership(self):
        self.persist()
        with self.assertRaises(Refused):
            domain.unique([self.app, self.app])
        with self.assertRaises(Refused):
            domain.read_domain({**self.app, "product": "PlayerSimother"})
        with self.assertRaises(Refused):
            domain.read_domain({**self.app, "sha256": "0" * 64})

    def test_sibling_replacement_never_rebased(self):
        self.persist()
        st = {self.app["bundle"]: dict(app=self.app, state=domain.read_domain(self.app))}
        domain.protect(st)
        self.persist()
        for _ in range(2):
            with self.assertRaisesRegex(Refused, "sealed sibling"):
                domain.protect(st)

    def test_interrupted_measurement(self):
        self.persist()

        def interrupt():
            if self.t >= 3:
                raise KeyboardInterrupt

        with self.assertRaises(KeyboardInterrupt):
            self.run_series({}, check=interrupt)
        with self.assertRaisesRegex(Refused, "insufficient"):
            watch.replay(self.folder, P, dict(last=""))
        with self.assertRaisesRegex(Refused, "overlapping"):
            self.run_series({})

    def test_stop_during_observation(self):
        self.persist()

        def stop():
            if self.t >= 5:
                raise Refused("owner stop")

        with self.assertRaisesRegex(Refused, "owner stop"):
            self.run_series({}, check=stop)

    def test_storage_during_observation(self):
        self.persist()

        def limit():
            space.admit({"disk": (28 if self.t < 2 else 26) * space.GIB}, 0, 0)

        with self.assertRaisesRegex(Refused, "free space floor"):
            self.run_series({}, check=limit)

    def test_prelaunch_incomplete_and_interrupted_seal(self):
        journal = Journal(self.base, "stability", "unit", create=True)
        fake = SimpleNamespace(journal=lambda _: journal)
        journal.write("reserve", unit="isolation", trials=[])
        with self.assertRaisesRegex(Refused, "interrupted shutdown"):
            shutdown.Guard(None, fake, None, "isolation", P)
        journal.write("sealed", exits=[])
        with self.assertRaisesRegex(Refused, "interrupted shutdown"):
            shutdown.recover(Journal(self.base, "stability", "unit"))

    def test_wrong_restore_and_sibling_pins(self):
        self.persist()
        state = domain.read_domain(self.app)
        pin = shutdown.fingerprint({self.app["bundle"]: dict(app=self.app, state=state)})
        job = dict(app=self.app, run="1-A", resume=None)
        result = dict(receipt=dict(restored=None), result=dict(state=state))
        records = [
            dict(
                kind="reserve",
                data=dict(unit="isolation", trials=[job], protected=domain.hashed({}), delay=None),
            ),
            dict(kind="sealed", data=dict(protected=domain.hashed({}), exits=[result])),
            dict(kind="checked", data=dict(protected=pin)),
        ]
        self.assertEqual(len(shutdown.recover(SimpleNamespace(items=records))[0]), 1)
        for idx in range(3):
            altered = copy.deepcopy(records)
            altered[idx]["data"]["protected"] = "0" * 64
            with self.assertRaises(Refused):
                shutdown.recover(SimpleNamespace(items=altered))
        result["receipt"]["restored"] = "changed"
        with self.assertRaises(Refused):
            shutdown.recover(SimpleNamespace(items=records))

    def test_complete_transaction_and_reconstruction(self):
        from contextlib import contextmanager
        from unittest.mock import Mock

        from player_sim.storage import append

        self.persist()
        home = self.base / "home"
        home.mkdir()
        (home / "records").mkdir()
        run = home / "1-A"
        run.mkdir()
        (run / "investigator").mkdir()
        token = home / "test"
        token.mkdir()
        self.app["app"] = str(token / "PlayerSimtest.app")
        atomic(token / "build.json", self.app)
        mac = SimpleNamespace(append=append)

        @contextmanager
        def player(space, app, run, resume, *, until):
            mac.append(
                run / "launches.jsonl",
                event="start",
                pid=12,
                build=app,
                run=run.name,
                resume=resume,
                info=dict(launch=ID, bundle=app["bundle"], root=str(self.root)),
            )
            yield None, None
            append(
                run / "investigator/receipts.jsonl",
                receipt=dict(pending=False, launch=ID, lastGame="", game=ID),
            )
            mac.append(run / "launches.jsonl", event="exit", pid=12, code=0)

        engine = SimpleNamespace(
            mac=mac,
            launcher=SimpleNamespace(game=player),
            registered=lambda st, u: (home, dict(tokens=["test"])),
            build=SimpleNamespace(fresh=Mock()),
        )
        journal = Journal(self.base, "stability", "owner", create=True)
        st = SimpleNamespace(
            home=home,
            admit_launch=Mock(),
            journal=lambda _: journal,
            validate=Mock(),
            running=Mock(),
        )
        capacity = SimpleNamespace(check=Mock())
        protocol = dict(minimum=0.06, quiet=0.02, timeout=3, max_gap=1, step=0.01)
        guard = shutdown.Guard(engine, st, capacity, "isolation", protocol)
        with guard.install():
            with engine.launcher.game(capacity, self.app, run, until=100):
                self.assertEqual([x["kind"] for x in journal.items], ["reserve"])
                with self.assertRaises(Refused):
                    guard.reserve([])
        shutdown.audit_unit(engine, st, "isolation", protocol)
        shutdown.order_check(journal, [("isolation", "1-A")])
        self.assertEqual([x["kind"] for x in journal.items], ["reserve", "sealed", "checked"])
        self.persist()
        with self.assertRaisesRegex(Refused, "sealed sibling"):
            shutdown.audit_unit(engine, st, "isolation", protocol)


class Matrix(unittest.TestCase):
    def test_independent_namespace(self):
        from campaign2 import engine as prior
        from starter_b.lab import engine

        self.assertIsNot(prior.mac, engine.mac)
        self.assertIsNot(prior.launcher, engine.launcher)
        self.assertNotEqual(prior.build.HELPERS, engine.build.HELPERS)
        self.assertEqual(engine.plan.LIMITS["attempts"], 0)

    def test_matrix_is_finite(self):
        self.assertEqual(operations.freeze()["budgets"]["launches"], 59)
        prior = []
        for key in operations.UNITS:
            names = operations.order(key)
            while names:
                n = 2 if key in ("samples", "gaps") and not names[0].startswith("solo-") else 1
                delay = operations.GAPS[names[0].split("-")[0]] if n == 2 else None
                store.check_roster(key, names[:n], delay, prior)
                prior.extend((dict(unit=key), dict(run=name), {}) for name in names[:n])
                names = names[n:]
        with self.assertRaises(Refused):
            store.check_roster("isolation", ["1-A"], None, prior)
        for inputs in (["1-A", "2-B"], ["2-B"]):
            with self.assertRaises(Refused):
                store.check_roster("isolation", inputs, 0, [])
        self.assertEqual(sum(len(operations.order(k)) for k in operations.OBSERVE), 17)

    def test_clock_and_lease(self):
        for wall, ticks in (
            (time.time() - 14401, time.monotonic()),
            (time.time(), time.monotonic() - 14401),
            (time.time(), time.monotonic() + 86400),
        ):
            with self.assertRaises(Refused):
                store.validate_time(dict(wall=wall, ticks=ticks))
        self.assertEqual(store.definition()["limits"]["seconds"], 14400)


class Amended(unittest.TestCase):
    def test_time_and_trials_carry_forward(self):
        from starter_b.lab import continuation

        policy = continuation.matrix()
        self.assertEqual(policy["ceiling"], 56)
        self.assertEqual(policy["inherited_starts"], 3)
        self.assertEqual(sum(map(len, policy["series"].values())) + 3, 56)
        self.assertNotIn("render-check", policy["series"])
        self.assertEqual(policy["requests"], 0)
        self.assertEqual(continuation.Evidence.prior_attempts, 3)

    def test_exact_observed_delay_outlives_short_horizon(self):
        from starter_b.lab import continuation

        for policy, expected in ((operations.SAMPLE, 18), (continuation.OBSERVATION, 32)):
            window = watch.Window(policy, "", validator=lambda *args, **kwargs: None)
            for i in range(50):
                state = {
                    "tree": "fixed",
                    "pref": dict(fields={}, sha="same", inode=1, ctime=1 if i <= 18 else 2),
                }
                if window.feed(i, state):
                    break
            result = window.finish()
            self.assertEqual(result["seconds"], expected)
            self.assertEqual(len(result["changes"]), int(expected == 32))

    def test_refuse_cumulative_budget_or_stop(self):
        from starter_b.lab import continuation

        st = object.__new__(continuation.Evidence)
        st.enrollment = dict(matrix=continuation.matrix())
        st.journal = lambda _: SimpleNamespace(
            items=[dict(kind="begin", data=dict(unit="isolation"))]
        )
        st.running = lambda: None
        with self.assertRaisesRegex(Refused, "cumulative"):
            st.admit_launch("isolation", ["1-A"], None, [None] * 53)
        st.first = dict(wall=time.time() - 14401, ticks=time.monotonic())
        with self.assertRaises(Refused):
            st.admit_launch("isolation", ["1-A"], None, [])
        with self.assertRaises(Refused):
            st.admit_launch("render-check", ["render1-w1"], None, [])
