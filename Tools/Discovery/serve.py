"""Own exactly one background game. Offer only keys, rendered frames and a notebook."""
import argparse
import json
import os
import shutil
import socket
import time
from pathlib import Path

from prepare import BRIDGE, backend, check, private

SCREEN = (1280, 800)
RESERVE = 32 * 1024**3


def parse(words, controls, latest):
    if not isinstance(words, list) or not all(isinstance(w, str) and w for w in words):
        raise ValueError
    if words == ["--last"]:
        return "see", latest, []
    if len(words) == 2 and words[0] == "--see":
        number = int(words[1])
        if not 1 <= number <= latest:
            raise ValueError
        return "see", number, []
    if words == ["--break"] or words == ["--notes"]:
        return words[0][2:], None, []
    note = None
    if words[:1] == ["--note"]:
        if len(words) < 2 or len(words[1]) > 4000:
            raise ValueError
        note = words[1]
        words = words[2:]
    if not words:
        return ("note", note, []) if note else ("look", None, [])
    if len(words) > 8:
        raise ValueError
    names = {key.lower(): key for key in controls.KEYS + controls.MODIFIERS}
    names.update({str(i): f"Digit{i}" for i in range(10)})
    names.update({name.lower(): name + "Arrow" for name in ("Left", "Up", "Right", "Down")})
    names.update(shift="LeftShift", ctrl="LeftCtrl", alt="LeftAlt", esc="Escape",
                 **{",": "Comma", ".": "Period", "/": "Slash", "-": "Minus", "=": "Equals"})
    actions = []
    for word in words:
        keys = [names.get(k.lower()) for k in word.split("+")]
        if not 1 <= len(keys) <= 2 or keys[-1] not in controls.KEYS or (
            len(keys) == 2 and keys[0] not in controls.MODIFIERS
        ) or keys[-1] in ("F7", "F8", "F9", "F12"):
            raise ValueError
        actions.append(controls.tap(*keys))
    return "keys", note, actions


def serve(s, bridge, first, folder, seconds):
    from player_sim import controls

    run = bridge.run
    journal = run / "investigator/pad.jsonl"
    notes = []
    frames = {bridge.number: s.digest(first)}
    deadline = time.monotonic() + seconds
    last = time.monotonic()
    with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as server:
        server.bind(str(folder / "pad"))
        server.listen(1)
        server.settimeout(2)
        print("Ready", folder, flush=True)
        while time.monotonic() < min(deadline, last + 1800):
            bridge.owner()
            if (run / "finish").exists() or shutil.disk_usage(run).free < RESERVE:
                break
            try:
                connection, _ = server.accept()
            except TimeoutError:
                continue
            with connection:
                connection.settimeout(5)
                try:
                    raw = connection.makefile("rb").readline(32769)
                    if len(raw) > 32768 or not raw.endswith(b"\n"):
                        raise ValueError
                    verb, obj, actions = parse(json.loads(raw), controls, bridge.number)
                except (ValueError, OSError):
                    connection.sendall(b'{"error":"Invalid input. No key sent."}\n')
                    continue
                last = time.monotonic()
                origin = bridge.number
                s.append(journal, event="request", at=last, after=origin, op=verb,
                         argument=obj, chords=[a["keys"] for a in actions])
                if verb in ("note", "keys") and obj:
                    notes.append({"after": origin, "note": obj})
                if verb == "notes":
                    result = {"notes": notes}
                elif verb in ("note", "break"):
                    result = {"after": origin}
                else:
                    if verb == "look":
                        actions = [None]
                    for action in actions:
                        view = bridge.send(action)
                        frames[bridge.number] = s.digest(view)
                    frame = obj if verb == "see" else bridge.number
                    image = folder / f"{frame}.png"
                    if not s.safe(image).exists():
                        src = s.safe(run / "views" / (frames[frame] + ".png"))
                        s.atomic(image, src.read_bytes())
                    check(s.file_hash(image) == frames[frame], "view changed")
                    result = {"frame": frame}
                s.append(journal, event="issued", origin=origin, end=bridge.number, op=verb,
                         frame=result.get("frame"), at=time.monotonic())
                connection.sendall(json.dumps(result, ensure_ascii=False).encode() + b"\n")
    s.append(journal, event="end", at=time.monotonic(), after=bridge.number)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    parser.add_argument("proof", type=Path)
    parser.add_argument("name")
    parser.add_argument("--product", type=int, default=0)
    parser.add_argument("--seconds", type=int, required=True)
    parser.add_argument("--resume", help="a closed, verified run in this private root")
    args = parser.parse_args()
    os.umask(0o077)
    root, proof = private(args.root), private(args.proof)
    check(root != proof and root.parent == proof.parent, "separate proof required")
    build, mac, s = backend(root)
    from player_sim.checkpoints import checkpoint, identity
    with s.exclusive():
        check(0 < args.seconds <= 24 * 3600 and shutil.disk_usage(root).free > RESERVE,
              "time or disk limit")
        source = s.read(root / "source.json")
        check(source["bridge"] == BRIDGE, "unknown transport")
        cfg = {k: source[k] for k in ("game", "unity")}
        product = s.read(root / "products.json")[args.product]
        # The bridge's isolation evidence is owned by the dedicated proof directory.
        # Only its read-only verification runs under this path.
        try:
            mac.ROOT = proof
            mac.require_isolated(cfg)
        finally:
            mac.ROOT = root
        resume = None
        if args.resume:
            prior = root / s.checked_id(args.resume)
            resume = s.read(prior / "closed.json")["save"]
            check(resume and Path(resume["path"]) == prior / "snapshot", "invalid continuation")
        run = mac.new_run(root, s.checked_id(args.name))
        folder = run / "player"
        check(len(os.fsencode(folder / "pad")) < 104, "socket path too long")
        client = Path(__file__).with_name("play.py")
        s.atomic(folder / "play.py", client.read_bytes())
        s.atomic(run / "operator.json", dict(game=cfg["game"], bridge=BRIDGE,
                                             seconds=args.seconds, started=s.now(), product=args.product,
                                             scripts={p.name: s.file_hash(p) for p in
                                                      (client, Path(__file__).resolve(), client.with_name("prepare.py"))}))
        with mac.game(cfg, product, run, SCREEN, resume) as (bridge, first):
            serve(s, bridge, first, folder, args.seconds)
        events = s.rows(run / "investigator/receipts.jsonl")
        before, end = [row["receipt"] for row in events[-2:]]
        check(identity(before) == identity(end), "shutdown changed the world")
        domain, prefs = build.domain_paths(product["bundle"])
        save = None
        if end["game"] and end["lastGame"] == end["game"]:
            try:
                mac.verify_preference(prefs, end["game"], timeout=15)
                save = checkpoint(domain, end, run / "snapshot")
            except (s.Refused, OSError, ValueError) as exc:
                print("No verified continuation", type(exc).__name__, str(exc)[:100], flush=True)
        s.atomic(run / "closed.json", dict(utc=s.now(), save=save, batches=len(events),
                                          decisions=s.file_hash(run / "decisions.jsonl"),
                                          history=s.file_hash(run / "investigator/pad.jsonl"),
                                          receipts=s.file_hash(run / "investigator/receipts.jsonl")))
        print("Closed", args.name, len(events), "checkpoint", bool(save), flush=True)


if __name__ == "__main__":
    main()
