"""Separate affirmative operations only. No default model or command."""

import sys

from player_sim.storage import require
from sixway.experiment import log

from . import plan, study


def authorized(store):
    require(not log(store, "pair_closed"), "collection closed")
    from . import network, session
    from .keychain import Keychain

    controls = log(store, "controls")
    if not controls:
        raise network.Halt("check-controls")
    account = session.Session(Keychain(), controls[-1]["label"])
    store.authorized(account)
    return network.Connection(account)


def run(args):
    if args == ["stop"]:
        study.stop()
        print("Stop recorded. Pending operations cannot be recalled.")
        return 0
    registrations = ("register-a1", "register-d1", "register-reader-1", "register-reader-2")
    if len(args) == 1 and args[0] in registrations:
        from .runtime.budget import Ledger
        from .runtime.static import WATERMARK

        with study.locked() as (store, old):
            cloud = authorized(store)
            count = registrations.index(args[0]) + 1
            require(
                cloud.account.vault.get(WATERMARK) == {"owner": store.owner, "attempts": count},
                "unexpected attempt counter",
            )
            if count > 2:
                Ledger(store).register_reader(count - 2)
            elif count == 2:
                Ledger(store).register_diagnostic()
            else:
                Ledger(store).amend()
            print("Registration verified. Earlier attempts retained.", Ledger(store).summary())
        return 0
    stages = ("pilot", "silent", "question", "isolate", "live")
    if len(args) == 2 and args[1] == "--use-plan" and args[0] in stages:
        from . import panel
        from . import stages as blocks
        from .runtime.budget import Ledger

        require(sys.platform == "darwin", "recording Mac required")
        with study.locked() as (store, old):
            Ledger(store).ready()
            space = study.Capacity(store)
            cloud = authorized(store)
            with panel.stop_panel(store, args[0]):
                if args[0] in ("isolate", "live"):
                    from . import lives

                    launch = lives.isolate if args[0] == "isolate" else lives.run
                    launch(store, old, space, cloud)
                else:
                    blocks.run(store, old, space, cloud, args[0])
        return 0
    if len(args) == 1 and args[0] in (
        "answers",
        "compare",
        "visible",
        "report",
        "verify",
        "reference",
    ):
        from player_sim.storage import canonical

        from . import analysis, fixed_review

        with study.inspect() as (store, old):
            action = {
                "answers": fixed_review.masked,
                "compare": fixed_review.compare,
                "visible": lambda s, _: analysis.visible(s),
                "report": analysis.compare_lives,
                "verify": analysis.verify,
                "reference": analysis.reference,
            }[args[0]]
            print(canonical(action(store, old)).decode())
        return 0
    if args in (["grade"], ["join"]) or (len(args) == 2 and args[0] == "observe"):
        from . import analysis, fixed_review, stream

        with study.locked() as (store, old):
            space = study.Capacity(store)
            if args == ["join"]:
                print(analysis.join(store, space))
            else:
                data = stream.decode(sys.stdin.buffer.read(65537))
                if args[0] == "observe":
                    print(analysis.observe(store, space, args[1], data))
                else:
                    print("Graded", fixed_review.grade(store, old, space, data))
        return 0
    if args == ["status"]:
        from .runtime.budget import Ledger

        with study.inspect() as (store, _):
            print(Ledger(store).summary())
            print(
                "Sealed",
                [
                    r["kind"]
                    for r in store.journal("assignments").items
                    if r["kind"].endswith("-sealed")
                ],
                "stop",
                study.stopped(store.home),
            )
        return 0
    if args not in (["enroll"], ["connect"], ["catalog"], ["disconnect"]):
        print(
            "Use parity, reference, verify, status, enroll, connect, catalog, stop, disconnect, "
            "answers, grade, compare, visible, observe CODE, join, report "
            "or pilot|silent|question|isolate|live --use-plan."
        )
        return 2
    require(sys.platform == "darwin", "recording Mac required")
    plan.preflight()
    if args == ["enroll"]:
        study.enroll()
        return 0
    from . import network, panel, session
    from .keychain import Keychain

    with study.local() as store:
        vault = Keychain()
        if args == ["connect"]:
            store.running()
            require(not store.journal("usage").items, "study already started")
            panel.connect(store, vault)
            return 0
        controls = log(store, "controls")
        if not controls:
            raise network.Halt("check-controls")
        account = session.Session(vault, controls[-1]["label"])
        if args == ["disconnect"]:
            if account.disconnect():
                print("Disconnected. Registration retained.")
            else:
                print("Local tokens cleared. Confirm remote revocation in ChatGPT Settings.")
            return 0
        store.authorized(account)
        model = network.Connection(account).discover()
        print("Visible model", model)
    return 0
