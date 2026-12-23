"""Keep the existing stop form and consent recovery for the same simulator only."""

import html

from subscription import panel

from . import plan, store
from .inherit import reviewed

_core = reviewed("panel")
STOP = _core.STOP = "python3 -I -B run_finish_b.py stop --study finish-b"
visible, recover = _core.visible, _core.recover


class Controller(_core.Controller):
    def homepage(self):
        s = self.book.summary()
        disabled = store.stopped(self.store.home) or s["closed"]
        profile = html.escape(self.store.selected.label)
        return panel.page(
            "Starter B completion · " + plan.STUDY,
            f"<p>Selected simulator profile <b>{profile}</b></p>"
            f"<p>Authorized for {s['limit']} subscription requests. Additional credits off by owner confirmation. API spending $0.</p>"
            f"<p>{s['spent']} spent · {s['outstanding']} outstanding · {s['skipped']} skipped · {s['remaining']} remaining</p>"
            + (
                "<strong>Stopped</strong>"
                if disabled
                else panel.form(self.root + "/stop", "Stop study", extra='class="stop"')
            )
            + f"<p>Independent stop command</p><code>{STOP}</code>",
        )


_core.Controller = Controller
