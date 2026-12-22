"""Generate a new synthetic r07 under an empty parent for protocol development."""

import io
import sys
from pathlib import Path
from unittest.mock import patch

from PIL import Image, ImageDraw

from player_sim import local, mac, observer
from player_sim.controls import tap
from player_sim.player import Reply
from player_sim.replay import playback
from player_sim.session import Budget, decide
from player_sim.storage import append, atomic, config, digest, read, rows
from player_sim.transport import Channel


def fixture(parent):
    run = mac.new_run(parent, "r07")
    atomic(
        run / "manifest.json",
        dict(
            schema=1,
            run="r07",
            assignment="demo-01",
            parent=None,
            game="synthetic",
            simulator="v1",
            mode="silent",
            profile="curious",
            viewport=[320, 180],
            config={"profiles": {"curious": ""}},
            first_step=31,
            exit="decision_limit",
            evidence="synthetic fixture",
            privacy="synthetic",
            realized_seed=None,
            requested_seed=None,
        ),
    )
    append(parent / "roster.jsonl", assignment="demo-01", run="r07", evidence="synthetic fixture")
    append(parent / "outcomes.jsonl", run="r07", exit="decision_limit")
    folder = run / "investigator"
    n = 1

    def fake():
        nonlocal n
        path = folder / f"command.{n}"
        if not path.exists():
            return
        cmd = read(path)
        im = Image.new("RGB", (320, 180), "#102232")
        draw = ImageDraw.Draw(im)
        draw.text((16, 15), "SYNTHETIC   /   r07", fill="#8CC9DA")
        draw.text((16, 67), "Notice taken." if n == 1 else "Debt settled.", font_size=20)
        draw.text((16, 104), "Purse 50" if n == 1 else "Purse 25", font_size=15)
        draw.text((16, 142), "Enter" if n == 1 else "Back")
        f = io.BytesIO()
        im.save(f, "PNG")
        atomic(folder / f"{n}.png", f.getvalue())
        if cmd["keys"]:
            atomic(folder / f"input.{n}", dict(**cmd, pressed=True, released=True, down=1, up=1.1))
        atomic(
            folder / f"done.{n}",
            dict(
                **cmd,
                sha256=digest(f.getvalue()),
                stable=True,
                status="driver_completed",
                drams=50 if n == 1 else 25,
                hp=8,
                tick=90,
                zone="demo",
                x=1,
                y=2,
                inventory=[],
                pools=[],
                game="fake",
                character="fake",
                seed=0,
                events=[dict(kind="debt_settled", drams_delta=-25)] if n == 2 else [],
            ),
        )
        n += 1

    class Script:
        def decide(self, request):
            return Reply(tap("Enter"), "synthetic", {"usd": 0})

    c = Channel(run, folder, "fixture-r07", (320, 180), fake)
    first = c.send()
    budget = Budget(config(), run)
    choice = decide(run, 31, first, [], "", budget, Script(), local.settings(1))
    c.send(choice)

    def publish(path, data):
        atomic(path, data)
        if path.name == "command.3":
            fake()

    with patch("player_sim.transport.atomic", publish):
        c.send(quit_game=True)
    budget.end()
    observer.seal(
        run / "observer", playback(run), {"31": "The displayed purse changed after Enter."}
    )
    atomic(
        run / "observer/probe-31.json",
        dict(
            source="synthetic",
            parent="r07",
            before_step=31,
            request=rows(run / "calls.jsonl")[0]["digest"],
            question="What do you expect to happen next?",
            expected="The elder finishes speaking",
            confidence="medium",
            basis="visible footer",
            role="disposable probe",
            clock="synthetic",
            stream=42,
        ),
    )
    # Keep only the durable bundle. Raw bridge files are private in actual runs.
    for name in folder.iterdir():
        if name.name != "receipts.jsonl":
            name.unlink()


if __name__ == "__main__":
    fixture(Path(sys.argv[1]).resolve())
