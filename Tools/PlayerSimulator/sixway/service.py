"""Start one study-owned loopback service. Never attach to an existing server."""

from contextlib import contextmanager
import os
from pathlib import Path
import subprocess
import time

from player_sim import local, mac
from player_sim.storage import atomic, config, file_hash, new_dir, read, require, safe, uid
from .space import MIB

INSTALL = Path.home() / "coo-verification/sim-inference-d217"
BINARY = "5efe05966431fa3236c272fb8d78268fdad9f7bd0475a6ec4555a25b804829c7"
MANIFEST = "367f8577c5bed4ca5fd016207ce7b069010734f599fd717d8833444373a9a318"


def listeners():
    r = subprocess.run(
        ["/usr/sbin/lsof", "-nP", "-iTCP:19571", "-sTCP:LISTEN", "-Fp"],
        capture_output=True,
        stdin=subprocess.DEVNULL,
        timeout=5,
    )
    require(r.returncode in (0, 1) and not r.stderr.strip(), "cannot verify service port")
    return {int(x[1:]) for x in r.stdout.splitlines() if x.startswith(b"p")}


def installed():
    cli = INSTALL / "cli/ollama"
    manifest = INSTALL / "models/manifests/registry.ollama.ai/library/qwen3-vl/8b-instruct"
    require(
        file_hash(cli) == BINARY
        and file_hash(manifest) == MANIFEST
        and "sha256:" + local.VERSION in [r["digest"] for r in read(manifest)["layers"]],
        "unverified local model or CLI",
    )
    return cli


@contextmanager
def server(store, space):
    cli = installed()
    require(not listeners(), "local endpoint already occupied")
    space.check("service-start", 96 * MIB)
    name = "s" + uid()[:8]
    lease = store.home / "service.json"
    require(not safe(lease).exists(), "unresolved server lease")
    log = store.journal("assignments")
    log.write("local_setup", instance=name, keep=True, purpose="local service records")
    root = new_dir(store.home / name)
    env = dict(
        PATH=os.environ["PATH"],
        HOME=str(root),
        TMPDIR=str(root) + "/",
        OLLAMA_HOST="127.0.0.1:19571",
        OLLAMA_NO_CLOUD="1",
        OLLAMA_NUM_PARALLEL="1",
        OLLAMA_KEEP_ALIVE="90s",
        GGML_METAL_TENSOR_DISABLE="1",
        OLLAMA_MODELS=str(INSTALL / "models"),
    )
    with (root / "service.log").open("xb") as out:
        proc = subprocess.Popen(
            [cli, "serve"],
            cwd=root,
            env=env,
            stdin=subprocess.DEVNULL,
            stdout=out,
            stderr=out,
            start_new_session=True,
        )
    owner = dict(pid=proc.pid, instance=name)
    atomic(lease, owner)

    def verify():
        require(
            proc.poll() is None
            and read(lease) == owner
            and mac.executable(proc.pid) == cli
            and listeners() == {proc.pid},
            "local provider ownership lost",
        )

    def send(body, timeout):
        verify()
        return local.endpoint(config(), "/api/chat", body, timeout)

    try:
        until = time.monotonic() + 30
        while not listeners():
            require(proc.poll() is None and time.monotonic() < until, "local startup failed")
            time.sleep(0.2)
        verify()
        version = local.verify_local(config())
        require(version == "0.40.25", "changed local runtime")
        log.write("local_ready", instance=name, version=version, model=local.VERSION)
        yield send
    finally:
        if proc.poll() is None:
            require(
                read(lease) == owner and mac.executable(proc.pid) == cli,
                "cannot stop foreign process",
            )
            proc.terminate()
            proc.wait(timeout=30)
        require(read(lease) == owner and proc.pid not in listeners(), "service shutdown unverified")
        log.write("local_closed", instance=name, exit=proc.returncode)
        lease.unlink()
