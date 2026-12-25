"""Optional macOS capture staging, before the controller confirms each new key.

The game still takes both screenshots. Only a byte-identical incoming copy
can share blocks with the preceding final capture. All original published
names, contents, file counts and checks are retained. No archive traversal.
"""
from contextlib import contextmanager
import ctypes
import os
from pathlib import Path
import re
import stat

import clone_images
from prepare import check
import serve


def exchange(a, b):
    swap = ctypes.CDLL(None, use_errno=True).renamex_np
    swap.argtypes = [ctypes.c_char_p, ctypes.c_char_p, ctypes.c_uint]
    swap.restype = ctypes.c_int
    if swap(os.fsencode(a), os.fsencode(b), 2):  # macOS RENAME_SWAP
        error = ctypes.get_errno()
        raise OSError(error, os.strerror(error))


class Incoming:
    def __init__(self, publications, keyboard):
        self.store = publications
        self.verify = keyboard
        self.fresh = None
        self.last = 0
        self.batches = []

    def __getattr__(self, name):
        return getattr(self.store, name)

    def atomic(self, path, data, **kwargs):
        if path.name == "operator.json":
            check(not kwargs and self.fresh is None and not self.safe(path).exists()
                  and not any(self.safe(path.parent / "investigator").iterdir()), "not a fresh capture")
            scripts = {**data["scripts"], "incoming.py": self.file_hash(Path(__file__).resolve())}
            self.store.atomic(path, dict(data, scripts=scripts))
            self.fresh = path.parent
            return
        if path.name == "closed.json":
            check(self.fresh == path.parent, "wrong capture")
            self.fresh = None
            data = dict(data, before_clones=self.batches)
        return self.store.atomic(path, data, **kwargs)

    def keyboard(self, directory, launch, n, keys, viewport, previous, until):
        check(self.fresh and re.fullmatch("[a-f0-9]{32}", launch)
              and directory == self.fresh / "investigator" / launch
              and self.store.capture == directory / f"{n}.png" and n > max(1, self.last)
              and not (self.fresh / "closed.json").exists(), "not the current incoming image")
        self.last = n
        event = self.verify(directory, launch, n, keys, viewport, previous, until)
        prior = self.read(directory / f"done.{n-1}")
        check(prior["launch"] == launch and prior["batch"] == n - 1, "previous capture mismatch")
        if prior["sha256"] == event["before"]["sha256"]:
            self._stage(directory, n, prior["sha256"])
            self.batches.append(n)
        return event

    def _stage(self, directory, n, digest):
        src = self.safe(directory / f"{n-1}.png")
        current = self.safe(directory / f"before.{n}.png")
        scratch = self.safe(directory / (".staging-" + self.uid()))
        original = current.stat()
        check(src.stat().st_uid == original.st_uid == os.getuid()
              and stat.S_IMODE(src.stat().st_mode) == stat.S_IMODE(original.st_mode),
              "different capture ownership or permissions")
        data = current.read_bytes()
        check(self.digest(data) == digest, "incoming file changed")
        clone_images.publish(self.store, src, scratch, data)
        os.utime(scratch, ns=(original.st_atime_ns, original.st_mtime_ns))
        staged = scratch.stat()

        def exact(path, info):
            return os.path.samestat(self.safe(path).stat(), info) and path.read_bytes() == data

        check(exact(current, original) and exact(scratch, staged), "staging changed")
        exchange(scratch, current)
        try:
            self.sync_dir(directory)
            check(exact(current, staged) and exact(scratch, original) and self.safe(src).read_bytes() == data,
                  "incoming publication mismatch")
        except BaseException:
            # Keep both files for inspection on failure. Stop before acknowledging the key.
            exchange(scratch, current)
            self.sync_dir(directory)
            raise
        scratch.unlink()
        self.sync_dir(directory)


@contextmanager
def enable():
    with clone_images.enable():
        attach = serve.backend
        restore = []

        def instrument(root):
            build, mac, publications = attach(root)
            from player_sim import transport
            restore.append((transport, transport.keyboard))
            store = Incoming(publications, transport.keyboard)
            transport.keyboard = store.keyboard
            return build, mac, store

        try:
            serve.backend = instrument
            yield
        finally:
            serve.backend = attach
            for transport, keyboard in restore:
                transport.keyboard = keyboard


if __name__ == "__main__":
    with enable():
        serve.main()
