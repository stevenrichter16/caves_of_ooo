"""Pre-choice public view, controls compatibility, and separate arranged inputs."""

from dataclasses import asdict

from campaign2.scripts import Frame, command
from phase4 import plan as proposal
from player_sim.controls import tap
from player_sim.storage import digest, require

from . import plan

__all__ = ["Frame", "command", "registration", "script"]


def registration(job):
    return {
        "schema": 4,
        "study": plan.STUDY,
        "spec": asdict(job),
        "assignment": proposal.work().get(job.name),
        "seed": "first Classic, no seed search",
        "setup": "closed before autonomous choice",
    }


def script(job, invoke):
    marks, controls, proof = {}, [], {}
    result = {"available": False, "marks": marks, "controls": controls, "proof": proof}

    def take(key=None, *, op="observe", argument=0, sync=False, tag=None):
        action = tap(*key.split("+")) if key else None
        frame = invoke(action, op, argument, sync)
        controls.append(
            {
                "batch": frame.n,
                "action": action,
                "operation": op,
                "argument": argument,
                "matched": sync,
            }
        )
        if tag:
            require(tag not in marks, "duplicate tag")
            marks[tag] = frame.n
        return frame

    if not job.parent:
        take("Digit7", tag="select-classic")
        first = take("Enter", tag="classic")
        require(
            first.ui == "Normal"
            and not first.evidence["boot"]
            and first.receipt["seed"] != 0
            and first.receipt["build"] == "classic",
            "fresh Classic start required",
        )
        proof["first"] = digest(first.view)
        if job.name == "opening":
            checks = {}
            for key, mode in (
                ("F1", "reader"),
                ("C", "AwaitingTalkDirection"),
                ("L", "LookMode"),
                ("Q", "QuestLogOpen"),
            ):
                step = take(key, tag=key)
                checks[key] = {
                    "ui": step.ui,
                    "reader": step.evidence["reader"],
                    "view": digest(step.view),
                    "visual": step.receipt["visual"],
                }
                require(
                    (step.evidence["reader"] if key == "F1" else step.ui == mode),
                    "controls mismatch",
                )
                if key == "Q":
                    take(tag="quest-later")
                out = take("Escape", tag=key + "-exit")
                require(
                    out.ui == "Normal"
                    and not out.evidence["reader"]
                    and out.receipt["tick"] == first.receipt["tick"],
                    "unexpected control consequence",
                )
            proof["checks"] = checks
        else:
            require(job.name == "supply", "unexpected parent")
            prepared = take(op="supplies", tag="supplies")
            proof["supplies"] = prepared.evidence.get("transfer")
        take("F5")
        saved = take(tag="saved")
        result["available"] = (
            saved.ui == "Normal" and saved.receipt["seed"] == first.receipt["seed"]
        )
        return result

    loaded = take("C", tag="continue")
    if loaded.ui != "Normal" or loaded.evidence["boot"]:
        return result
    if job.parent == "opening":
        first = take(op="start", argument=-4, sync=True, tag="exposure")
        proof["first"] = digest(first.view)
        proof["seed"] = first.receipt["seed"]
        result["available"] = (
            first.ui == "Normal" and first.receipt["tick"] == loaded.receipt["tick"]
        )
    else:
        from .transfer import prepare

        prepare(job, take, result, loaded)
    return result
