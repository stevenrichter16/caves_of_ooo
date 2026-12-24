"""Private export only. The standalone game's source and all old pins stay intact."""

from pathlib import Path

from . import plan
from .inherit import baseline

_prior = baseline("instrument")
_prior._builder.SCRIPTS = {plan.GAME: plan.SCRIPTS}


def __getattr__(key):
    return getattr(_prior, key)


def source():
    data = _prior.source().decode()
    once = _prior.once
    data = once(
        data,
        'if (alignment == 0) throw new Exception("Uninitialized fork");',
        'if (alignment == 0 && (setup.argument != -4 || c.kind != "capture" || Ui != "Normal")) throw new Exception("Uninitialized fork");',
    )
    data = once(
        data,
        'case "observe": break;',
        """case "observe": break;
            case "supplies": case "encounter": case "later":
                if (c.kind != "capture" || Ui != "Normal") throw new Exception("Invalid arrangement");
                ArrangeStudy(setup);
                break;""",
    )
    data = once(
        data,
        "public string[] items, services, notes, logs;",
        "public string[] items, services, notes, logs, transfer;",
    )
    data = once(
        data,
        "            ObserveFixture(data);",
        "            ObserveFixture(data);\n            MeasureStudy(data);",
    )
    data = once(
        data,
        "            SettingsReceipt(c);",
        '            SettingsReceipt(c);\n            if (frozen && c.kind != "quit") issuedState = GuardState(r);',
    )
    data = once(
        data,
        "                if (!pre.stable) yield break;",
        """                if (!pre.stable) yield break;
                if (frozen && GuardState(Inspect(c)) != issuedState)
                    throw new Exception("Stale choice withheld before press");""",
    )
    return (data + "\n" + Path(__file__).with_name("Transfer.cs").read_text()).encode()


_prior._builder.source = source
