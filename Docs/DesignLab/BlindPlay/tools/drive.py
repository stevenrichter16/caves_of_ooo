#!/usr/bin/env python3
"""Coordinator control for the marked verification clone. Returns only the rendered frame path for play inputs."""
import argparse
import json
import os
import shutil
import sys
import time
import uuid
from pathlib import Path

STORE = Path("/Users/steven/coo-verification/blind-level20")
CLONE = Path("/private/tmp/coo-design-verification-20261201/clone")
TOOLS = Path(__file__).resolve().parent
DURABLE = Path("/Users/steven/coo-verification/blind-level20-tools")


def install():
    if not (CLONE / ".design-lab-verification").is_file():
        raise SystemExit("The verification marker is missing.")
    dest = CLONE / "Assets/Editor/DesignLabLocal/BlindLevel20Bridge.cs"
    if not (CLONE / "ProjectSettings/ProjectSettings.asset").is_file():
        raise SystemExit("No Unity project at the designated clone.")
    data = (TOOLS / "BlindLevel20Bridge.cs").read_bytes()
    if not dest.exists() or dest.read_bytes() != data:
        temp = dest.with_suffix(".incoming")
        temp.write_bytes(data)
        os.replace(temp, dest)
    DURABLE.mkdir(parents=True, exist_ok=True)
    for name in ("drive.py", "BlindLevel20Bridge.cs", "README.md"):
        src = TOOLS / name
        if src.is_file() and src.resolve() != (DURABLE / name).resolve():
            shutil.copy2(src, DURABLE / name)
    print(f"Installed editor adapter in {CLONE}. It remains idle until a command arrives.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("operation", choices=("install", "configure", "launch", "frame", "press", "stop", "restore", "record", "end-recording", "recording-status"))
    parser.add_argument("attempt", nargs="?")
    parser.add_argument("keys", nargs="*")
    args = parser.parse_args()
    if args.operation == "install":
        return install()
    if args.attempt is None or not args.attempt.isascii() or not args.attempt.isdigit() or not 4 <= len(args.attempt) <= 8:
        parser.error("Use an explicit numeric attempt ID of 4–8 digits, such as 0001.")
    if (args.operation == "press") != bool(args.keys):
        parser.error("Only press accepts a chord, for example press 0001 LeftShift Comma.")
    if len(args.keys) > 3 or any(not k.isascii() or not k.isalnum() for k in args.keys):
        parser.error("Use one physical game key and at most two modifiers.")
    os.umask(0o077)
    queue = STORE / "commands"
    queue.mkdir(parents=True, exist_ok=True)
    token = uuid.uuid4().hex
    payload = {"id": token, "attempt": args.attempt, "operation": args.operation, "keys": args.keys}
    tmpfile = queue / (token + ".writing")
    pending = queue / (token + ".pending")
    tmpfile.write_text(json.dumps(payload))
    os.replace(tmpfile, pending)
    result = queue / (token + ".result")
    deadline = time.monotonic() + 55
    while not result.is_file():
        if time.monotonic() >= deadline:
            try:
                pending.unlink()
                raise SystemExit("The clone did not claim this command. The pending request was withdrawn.")
            except FileNotFoundError:
                raise SystemExit(f"Command {token} was claimed, probably during an editor reload. Inspect its .result or take a fresh frame before resending a key.")
        time.sleep(.15)
    response = json.loads(result.read_text())
    if not response["ok"]:
        raise SystemExit(response["message"])
    print(response.get("image") or response["message"])


if __name__ == "__main__":
    main()
