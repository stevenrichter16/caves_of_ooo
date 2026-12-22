"""Peak admission is per volume. Retained bytes include all primary evidence."""

import os
import stat
import time
from collections import Counter
from pathlib import Path

from player_sim.storage import require, safe

MIB = 1 << 20
GIB = 1 << 30
FLOOR, MARGIN, CAP, TARGET = 25 * GIB, 2 * GIB, 40 * GIB, 6 * GIB
BUILD = 15 * GIB
LIFE = 512 * MIB


def free(path):
    info = os.statvfs(path)
    return info.f_bavail * info.f_frsize


def measure(folder, known=None):
    """Count logical or allocated bytes, whichever is larger, without traversing links."""
    totals = Counter()
    known = known or {}
    stack = [(folder, "records")]
    while stack:
        path, category = stack.pop()
        try:
            with os.scandir(path) as entries:
                for e in entries:
                    p = Path(e.path)
                    key = category
                    if path == folder:
                        if e.name in ("quarantine", "service"):
                            key = e.name
                        elif e.name.startswith(("build-", "iso-")):
                            key = "builds"
                        elif e.name.startswith("life-") or e.name == "diagnostic":
                            key = "gameplay"
                        elif e.name in ("static", "cases", "requests"):
                            key = "model"
                    if p in known:
                        totals[key] += known[p]
                        continue
                    try:
                        s = e.stat(follow_symlinks=False)
                    except FileNotFoundError:
                        continue  # ephemeral file during a monitored build
                    totals[key] += max(s.st_blocks * 512, s.st_size)
                    if stat.S_ISDIR(s.st_mode):
                        stack.append((p, key))
        except FileNotFoundError:
            continue
    return dict(totals)


def admit(volumes, current, additional, *, retained=0):
    require(
        type(additional) is int and additional >= 0 and 0 <= retained <= TARGET,
        "invalid growth or retention target at risk",
    )
    require(current + additional + MARGIN <= CAP, "40 GiB peak would be exceeded")
    for available in volumes.values():
        require(available >= FLOOR + additional + MARGIN, "free space floor at risk")


class Capacity:
    def __init__(self, store, *, volumes=None, read_free=free):
        self.store = store
        self.log = store.journal("capacity")
        self.volumes = {}
        # Build, quarantine and compiler temp all reside on the study volume.
        paths = volumes or [
            store.home,
            Path.home() / "Library",
            Path(os.getenv("TMPDIR", "/tmp")).resolve(),
        ]
        for p in paths:
            self.volumes.setdefault(str(p.stat().st_dev), p)
        self.read_free = read_free
        self.known = {}
        self.external = set()
        self.peak = self.start = self.reserved = 0
        self.minimum = {}
        self.last = 0
        for row in self.log.items:
            self.update(row["data"]["used"], row["data"]["free"])
        for row in store.journal("cleanup").items:
            if row["kind"] == "register":
                from player_sim.build import PREFIX, domain_paths

                for token in row["data"]["spec"]["tokens"]:
                    self.external.update(domain_paths(PREFIX + token))

    def update(self, used, avail):
        self.peak = max(self.peak, used)
        for dev, v in avail.items():
            self.minimum[dev] = min(v, self.minimum.get(dev, v))

    def sample(self):
        amounts = measure(self.store.home, self.known)
        for p in self.external:
            if safe(p).exists():
                amounts["protected_domains"] = amounts.get("protected_domains", 0) + (
                    sum(measure(p).values())
                    if p.is_dir()
                    else max(p.stat().st_size, p.stat().st_blocks * 512)
                )
        return amounts, {dev: self.read_free(path) for dev, path in self.volumes.items()}

    def check(self, label, additional=0, *, persistent=0, announce=False, monitor=False):
        self.store.validate()
        amounts, avail = self.sample()
        used = sum(amounts.values())
        self.update(used, avail)
        if monitor:
            additional = max(additional, self.reserved - max(0, used - self.start))
        entry = dict(
            free=avail,
            peak=self.peak,
            minimum=self.minimum,
            by_category=amounts,
            used=used,
            additional=additional,
            margin=MARGIN,
            persistent=persistent,
        )
        self.log.write(label, **entry)
        self.last = time.monotonic()
        if announce:
            print(label, entry, flush=True)
        admit(avail, used, additional, retained=persistent)
        return used

    def phase(self, label, *, builds, evidence, overhead=256 * MIB):
        require(builds in (0, 1, 2) and (builds < 2 or label == "isolation"), "concurrent builds")
        require(evidence >= 0 and overhead >= 0, "invalid capacity request")
        current = sum(self.sample()[0].values())
        self.reserved = builds * BUILD + evidence + overhead
        self.start = self.check(label, self.reserved, persistent=current + evidence, announce=True)

    def boundary(self, label):
        self.known.clear()
        return self.check(label, announce=True)
