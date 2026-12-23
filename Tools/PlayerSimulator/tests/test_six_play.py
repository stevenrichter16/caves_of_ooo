"""A complete separate game unit without launching Unity or any real model."""

import io
import json
from unittest.mock import patch
from PIL import Image

from fake_clock import press, sample
from player_sim import local, replay, viewer
from player_sim.storage import Refused, atomic, append, read, rows, digest, new_dir
from player_sim.controls import tap
from sixway import play, launcher, review, exhibit, analysis
from sixway.engine import transport
from sixway.budget import Ledger
from sixway.space import Capacity
from sixway.provider import Runner
from sixway.design import life_draw
from test_six_budget import Stores
from test_six_provider import response


def frame(n):
    b = io.BytesIO()
    Image.new("RGB", launcher.VIEW, (30, n, 80)).save(b, "PNG", compress_level=3)
    return b.getvalue()


def fake_game(s, run):
    folder = new_dir(run / "investigator/synthetic")
    bundle = launcher.build.PREFIX + "s" + "0" * 32
    info = dict(
        bundle=bundle,
        launch="synthetic",
        width=1280,
        height=800,
        muted=True,
        batch=False,
        root=str(launcher.build.domain_paths(bundle)[0]),
    )
    manifest = dict(run=run.name, info=info, keys=str(folder), resume=None)
    row = append(run / "launches.jsonl", event="start", pid=125, **manifest)
    atomic(folder / "launch.json", {k: v for k, v in row.items() if k not in ("event", "pid")})
    atomic(folder / "ready", dict(**info, pid=125))
    atomic(folder / "background", b"125 synthetic")

    def publish(path, value):
        atomic(path, value)
        if path.name.startswith("command."):
            n = value["batch"]
            visual = dict(
                guide=False,
                journal=0,
                pause=0,
                wet=False,
                drops=0,
                saving=False,
                effect=False,
                readyTurn=True,
            )
            if value["keys"]:
                press(folder, value, frame(n - 1))
                key = folder / f"input.{n}"
                event = read(key)
                event["before"].update(visual)
                atomic(key, event, replace=True)
            png = frame(n)
            atomic(folder / f"{n}.png", png)
            atomic(
                folder / f"done.{n}",
                dict(
                    **value,
                    **sample(n),
                    tick=n,
                    x=n,
                    y=7,
                    zone=3,
                    inventory=[],
                    pools=[],
                    game="fake",
                    character="test",
                    seed=1,
                    hp=4,
                    drams=1,
                    visual=dict(
                        stable=True,
                        at=sample(n)["clock"],
                        ui="Normal",
                        tick=n,
                        sha256=digest(png),
                        **visual,
                    ),
                    stable=True,
                    status="driver_completed",
                    sha256=digest(png),
                ),
            )

    return folder, publish, transport.Channel(run, folder, "synthetic", launcher.VIEW, lambda: None)


class Assigned(Stores):
    def test_pair_increment(self):
        self.assertEqual(play.admission(0, "Q", 0, 0), 80)
        self.assertEqual(play.admission(39, "T", 2, 50), 50)
        self.assertEqual(play.admission(40, "X", 2, 50), 60)
        self.assertEqual(play.admission(160, "X", 2, 50), 80)
        self.assertEqual(play.admission(199, "T", 2, 0), 0)
        self.assertEqual(play.admission(200, "T", 2, 0), 50)

    def test_cloud(self):
        self.rehearse(2)

    def test_local(self):
        self.rehearse(0)

    def rehearse(self, index):
        with self.lock(True) as s:
            new_dir(s.home / "requests")
            run = launcher.mac.new_run(s.home, "fixture")
            folder, publish, bridge = fake_game(s, run)
            d = life_draw(index, 1)
            block = "live-" + play.PAIRS[index // 2]
            s.journal("assignments").write("pair", index=index // 2, cap=80)
            s.journal("assignments").write("life", index=index, unit=d.case, name=run.name, cap=80)
            actions = iter(
                [
                    tap("W"),
                    tap("W"),
                    dict(kind="pause", keys=[]),
                    tap("LeftCtrl", "M"),
                    dict(kind="stop", keys=[]),
                ]
            )

            def cloud(op, *unused):
                if op == "count":
                    return dict(object="response.input_tokens", input_tokens=3100)
                return response(d.provider, next(actions))

            def send(*unused):
                return dict(
                    message=dict(content=json.dumps(next(actions))),
                    done_reason="stop",
                    done=True,
                    model=local.MODEL,
                    prompt_eval_count=3200,
                    eval_count=15,
                )

            book = Ledger(s)
            book.fund(block, 80000000 if index else 0)
            runner = Runner(book, Capacity(s), cloud=cloud, local_send=send)
            with patch.object(transport, "atomic", publish):
                first = bridge.send()
                reason = play.drive(
                    runner,
                    run,
                    index,
                    dict(cap=80, block=block),
                    dict(limits={"T": 3500}),
                    bridge,
                    first,
                    float("inf"),
                )
                bridge.send(quit_game=True)
            append(run / "launches.jsonl", event="exit", pid=125, code=0)
            book.close(block)
            batches, _ = replay.batches(run, launcher.VIEW)
            atomic(run / "visible.html", viewer.blind(play.timeline(batches)).encode())
            outcome = play.summary(run, reason)
            atomic(run / "outcome.json", outcome)
            self.assertEqual(play.audit(s, d.case, Ledger(s))[1], outcome)
            self.assertEqual(reason, "stop")
            self.assertEqual(len(batches), 6)
            self.assertEqual(len(rows(run / "choices.jsonl")), 5)
            self.assertNotIn("step", read(folder / "command.3"))
            self.assertNotIn(d.key, (run / "visible.html").read_text())
            with self.assertRaises(Refused):
                review.public_index(s)
            for i in range(4):
                if i != index // 2:
                    s.journal("assignments").write("pair", index=i, cap=70)
                s.journal("assignments").write("pair_closed", index=i)
            for i in range(7):
                s.journal("assignments").write("omitted", unit=f"n{i}")
            blind = review.public_index(s)["r01"]
            self.assertEqual(blind["keys"], "1-2 W | 3 pause | 4 LeftCtrl+M")
            self.assertNotIn("arm", blind)
            self.assertFalse(blind["sealed"])
            with self.assertRaises(Refused):
                review.observe(s, Capacity(s), "r01", {"6": "unknown"})
            review.observe(s, Capacity(s), "r01", {"1": "visible repeat"})
            self.assertEqual(
                review.reviewed(s)["r01"]["evidence"][0]["observation"], "visible repeat"
            )
            with self.assertRaises(Refused):
                review.observe(s, Capacity(s), "r01", {"1": "other"})
            space = Capacity(s)
            with self.assertRaises(Refused):
                exhibit.publish(s, space)
            self.assertIsNone(analysis.outcomes(s))
            self.assertEqual(analysis.spend(s, book, include_live=False), {})
            self.assertEqual(review.join(s, space, Ledger(s)), 1)
            self.assertEqual(
                analysis.spend(s, book, include_live=True)["live-" + d.arm]["valid"], 5
            )
            windows = analysis.outcomes(s)
            self.assertEqual(windows["common_cap"], 70)
            self.assertEqual(list(windows["latency"]), [d.provider])
            timing = windows["latency"][d.provider]
            self.assertEqual(timing["inference_s"]["n"], 4)
            self.assertEqual(timing["key_wait_s"]["n"], 3)
            if d.provider == "Q":
                self.assertIsNone(timing["count_s"])
            else:
                self.assertEqual(timing["count_s"]["n"], 4)
            record = windows["lives"][d.arm + "1"]
            self.assertEqual((record["decisions"], record["ending"]), (5, "stop"))
            self.assertEqual(record["full"]["delivered"], 4)
            self.assertEqual(record["common"]["pre_key"]["sampled"], 3)
            self.assertEqual(record["common"]["longest"], dict(key="W", start=1, end=2))
            size = exhibit.publish(s, space)
            self.assertEqual(exhibit.verify(s), size)
            self.assertEqual(exhibit.publish(s, space), size)
            mask = (s.home / "records/visible.html").read_text()
            self.assertIn("../fixture/visible.html", mask)
            for text in ("visible repeat", "model", "inference", "pre-key", "data:image"):
                self.assertNotIn(text, mask)
            dest = s.home / "records/index.html"
            page = dest.read_text()
            linked = json.loads(page.split('type="application/json">')[1].split("</script>")[0])
            self.assertEqual(linked[0]["terminal"], 5)
            self.assertEqual(len(linked[0]["steps"]), 4)
            for text in ("visible repeat", "before.2.png", "before.3.png", "before.5.png"):
                self.assertIn(text, page)
            for text in ("before.4.png", "data:image", "innerHTML", "https://"):
                self.assertNotIn(text, page)
            dest.write_text("changed")
            with self.assertRaises(Refused):
                exhibit.verify(s)
            with self.assertRaises(Refused):
                exhibit.publish(s, space)
            (folder / "before.3.png").write_bytes(frame(8))
            with self.assertRaises(Refused):
                play.audit(s, d.case, Ledger(s))

    def test_review_content_is_data(self):
        dangerous = "</script><img src=x onerror=alert(1)>"
        page = exhibit.html([dict(note=dangerous)]).decode()
        self.assertNotIn(dangerous, page)
        self.assertEqual(page.count("</script>"), 2)
        self.assertIn("default-src 'none'", page)
