"""Load only private copies of the bridge. No rebind of historical globals."""

from player_sim.storage import BASE, atomic

from ... import instrument
from ...locks import HOME

__path__ = [str(BASE / "player_sim")]
from . import storage  # noqa: E402

storage.ROOT = HOME
from . import build, build_review  # noqa: E402

build.HELPERS = HOME / "helpers"
export_game = build.export
original_scripts = build_review.scripts


def export(cfg, dest):
    clone = export_game(cfg, dest)
    dialogue = clone / "Assets/Scripts" / instrument.DIALOGUE
    atomic(dialogue, instrument.overlay(dialogue.read_bytes()), replace=True)
    instrument.restored_scripts(clone, build.HELPERS)
    return clone


def scripts(folder, driver=False):
    if driver:
        return instrument.restored_scripts(folder, build.HELPERS)
    return original_scripts(folder)


build.export = export
build_review.scripts = scripts
