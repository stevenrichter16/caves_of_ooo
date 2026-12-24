"""Optional macOS launcher for new runs. Preserve all files with copy-on-write.

The bridge still receives, transforms, validates and journals each frame. Only
the second publication of identical PNG bytes changes. No post-processing of
a recorded run. This launcher requires clonefile support at the destination.
"""
from contextlib import contextmanager
import ctypes
import os
from pathlib import Path
import re

from prepare import backend, check
import serve


def publish(s, src, dst, data):
    """clonefile creates a separate file atomically and refuses to replace."""
    s.safe(src)
    s.safe(dst)
    check(src.is_file() and not dst.exists(), "missing source or duplicate publication")
    check(src.read_bytes() == data, "different source bytes")
    clone = ctypes.CDLL(None, use_errno=True).clonefile
    clone.argtypes = [ctypes.c_char_p, ctypes.c_char_p, ctypes.c_int]
    clone.restype = ctypes.c_int
    if clone(os.fsencode(src), os.fsencode(dst), 0):
        err = ctypes.get_errno()
        raise OSError(err, os.strerror(err), dst.name)
    with s.safe(dst).open('rb') as copy:
        check(not os.path.samefile(src, dst) and copy.read() == data, "bad clone")
        os.fsync(copy.fileno())
    s.sync_dir(dst.parent)


class Publications:
    def __init__(self, s):
        self.s, self.run, self.capture = s, None, None

    def __getattr__(self, name):
        return getattr(self.s, name)

    def atomic(self, path, data, **kwargs):
        """Only serve's operator record and delivered views use this adapter."""
        if path.name == "operator.json":
            check(self.run is None, "one run only")
            self.run = path.parent
            data = dict(data, scripts={**data["scripts"], "clone_images.py": self.s.file_hash(Path(__file__).resolve())})
        elif (self.run and path.parent == self.run / "player"
              and re.fullmatch(r"[1-9][0-9]*\.png", path.name)):
            check(not kwargs and isinstance(data, bytes), "expected a new rendered view")
            src = self.run / "views" / (self.s.digest(data) + ".png")
            return publish(self.s, src, path, data)
        return self.s.atomic(path, data, **kwargs)

    def transport_write(self, path, data, **kwargs):
        """Remember the native source for the current batch, even after a duplicate frame."""
        if self.run and path.parent == self.run / "frames":
            check(not kwargs and self.capture is not None and isinstance(data, bytes)
                  and path.name == self.s.digest(data) + ".png", "unexpected raw frame")
            return publish(self.s, self.capture, path, data)
        result = self.s.atomic(path, data, **kwargs)
        if self.run and path.parent.parent == self.run / "investigator":
            match = re.fullmatch(r"command\.([1-9][0-9]*)", path.name)
            if match:
                self.capture = path.with_name(match[1] + ".png")
        return result


@contextmanager
def enable():
    """Scope both publication hooks to this single collector process."""
    previous = serve.backend
    restore = []

    def attach(root):
        build, mac, s = backend(root)
        from player_sim import transport
        check(transport.atomic is s.atomic and not restore, "unexpected bridge writer")
        store = Publications(s)
        restore.append((transport, transport.atomic))
        transport.atomic = store.transport_write
        return build, mac, store

    try:
        serve.backend = attach
        yield
    finally:
        serve.backend = previous
        for transport, original in restore:
            transport.atomic = original


if __name__ == "__main__":
    with enable():
        serve.main()
