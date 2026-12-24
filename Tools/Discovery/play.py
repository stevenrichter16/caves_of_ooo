"""A local keyboard and screenshot viewer. Never retries an input."""
import json
import socket
import sys
from pathlib import Path


def play(folder, args):
    with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as client:
        client.settimeout(100)
        client.connect(str(folder / "pad"))
        client.sendall(json.dumps(args, ensure_ascii=False).encode() + b"\n")
        response = json.loads(client.makefile("rb").readline())
    if "error" in response:
        raise SystemExit(response["error"])
    if "frame" in response:
        response["image"] = str(folder / f"{response['frame']}.png")
    return response


if __name__ == "__main__":
    try:
        print(json.dumps(play(Path(__file__).resolve().parent, sys.argv[1:]), ensure_ascii=False))
    except (OSError, ValueError):
        raise SystemExit("No confirmed response. Stop and ask the operator before any further keys.")
