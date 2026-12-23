"""Allow the existing scripted tile camera three lead frames on new habit arms only."""

from .inherit import baseline

_prior = baseline("instrument")


def __getattr__(name):
    return getattr(_prior, name)


def source():
    data = _prior.source().decode()
    data = _prior.once(data, "public bool matched;", "public bool matched, warmTiles;")
    data = _prior.once(
        data,
        "Time.frameCount - startFrame < 15 || !input.ZoneRenderer",
        "Time.frameCount - startFrame < (operation.warmTiles ? 12 : 15) || !input.ZoneRenderer",
    )
    return data.encode()


_prior._builder.source = source
