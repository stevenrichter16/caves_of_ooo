"""Explain publication in the exiting product. Never authorize a sibling transition."""

import re
import struct

from player_sim.storage import read, require

from . import domain

REVISION = "strict-mac-1"
DYNAMIC = {
    "unity.player_session_count",
    "unity.player_sessionid",
    "unity_connect.mega_session_id",
    "unity_connect.session_id",
}
INSTALL = domain.SESSION - DYNAMIC
COUNT = "unity.player_session_count"
INTEGER = {
    "CrtEnabled",
    "InventoryIcons",
    "WorldPresentation",
    "SpriteEnvironmentEnabled",
    "Fx.Mode",
    "Village3D",
    "Village3D.LowDetail",
    "Village3D.Shadows",
}
FLOAT = {
    "Audio.Music",
    "Audio.Ambience",
    "Audio.Sfx",
    "Fx.Speed",
    "Fx.Flash",
    "Fx.Shake",
    "Fx.SoundVolume",
    "Village3D.WorldResolutionScale",
}


def controls(path, launch, batch):
    data = read(path)
    require(
        data == dict(launch=launch, batch=batch, keys=data["keys"]) and type(data["keys"]) is list,
        "shutdown settings receipt",
    )
    result = {}
    for encoded in data["keys"]:
        name, kind, value = encoded.split("|")
        require(
            name.startswith("CavesOfOoo.") and name not in result and kind in ("i", "f"),
            "unrecognized or duplicate game setting",
        )
        key = name.removeprefix("CavesOfOoo.")
        if kind == "i":
            require(key in INTEGER and str(int(value)) == value, "invalid integer setting")
            actual = int(value)
        else:
            require(key in FLOAT and re.fullmatch("[A-F0-9]{8}", value), "invalid float setting")
            actual = struct.unpack(">f", bytes.fromhex(value))[0]
        result[name] = domain.hashed(actual)
    return result


class Expected:
    """Independently derived game settings, a single per-launch session and fixed installation."""

    def __init__(self, receipt, prior):
        require(
            "settings" in receipt and bool(receipt["restored"]) == bool(prior),
            "missing private settings or wrong resume",
        )
        self.extra, self.last = receipt["settings"], receipt["last"]
        self.prior = prior["state"]["pref"]["fields"] if prior else {}
        self.seen = {}
        self.published = set()
        self.number = 1
        if self.prior:
            # Three AB cycles at most. Each cold return has exactly one new launch.
            require(
                self.prior[COUNT] in {domain.hashed("1"), domain.hashed("2")},
                "unverified preceding session",
            )
            self.number = 2 if self.prior[COUNT] == domain.hashed("1") else 3

    def __call__(self, pref, last, *, final=False):
        require(last == self.last, "changed exit preference")
        if pref is None:
            require(not self.seen and not self.prior and not final, "missing preferences")
            return
        fields = pref["fields"]
        require(
            domain.hashed(fields) == pref["decoded"]
            and not pref["mode"] & 0o077
            and self.seen.keys() <= fields.keys(),
            "changed protection or preference loss",
        )
        base = {k: v for k, v in fields.items() if k not in self.extra}
        domain.expected(dict(pref, fields=base, decoded=domain.hashed(base)), last, final=final)
        for key, value in fields.items():
            if key in self.extra:
                require(value == self.extra[key], "unexpected game setting")
            if key in INSTALL and self.prior:
                require(self.prior[key] == value, "installation changed")
            if key in self.seen and value != self.seen[key]:
                require(
                    key in DYNAMIC
                    and self.prior.get(key) == self.seen[key]
                    and key not in self.published,
                    "unexplained preference mutation",
                )
                self.published.add(key)
        if COUNT in fields:
            require(
                fields[COUNT] == domain.hashed(str(self.number))
                or not final
                and self.prior.get(COUNT) == fields[COUNT],
                "wrong session counter",
            )
        if final:
            require(self.extra.items() <= fields.items(), "game settings not persisted")
            require(
                not self.prior
                or self.prior["unity.player_sessionid"] != fields["unity.player_sessionid"],
                "previous session persisted",
            )
        self.seen = dict(fields)


def validator(policy, receipt, previous):
    if policy.get("protocol") == REVISION:
        return Expected(receipt, previous)
    require("protocol" not in policy, "unknown shutdown policy")
    return domain.expected


def distinct(records):
    values = [r["state"]["pref"]["fields"] for r in records.values()]
    for k in INSTALL:
        require(len({v[k] for v in values}) == len(values), "shared Unity installation")
