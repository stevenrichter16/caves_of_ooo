"""Study-local bindings. Reuse the reviewed code without rebinding older controllers."""

from player_sim.storage import BASE

# As in the preceding grant, relative imports resolve to this study's own slots,
# storage roots, watermark, controls and private launcher. Historical modules are read-only.
__path__.extend(str(BASE / name) for name in ("finish_b", "starter_b", "campaign2"))
