# Development design laboratory

Status: the local continuation has executed production actions, implemented a
visible-station selection fix, and run core/native experiments. Start with
[the local campaign record](LOCAL-CAMPAIGN.md) and its receipts; the initial
cloud environment section below is historical, not the current blocker.


## Purpose and authority

The owner authorized this work on December 1, 2026: use the Unity game on a new
branch from `main`, formalize the previously discussed process for discovering
the agent's upper limits as a game designer, and systematically perform it.
This is development-time research. The shipped game must not require an LLM.

- Repository: `stevenrichter16/caves_of_ooo`.
- Lab branch: `lab/designer-capability-2026-12-01`.
- Frozen baseline: `608e2b088bd088307d8af740f754f91ae8248304`.
- Baseline title: `Verify the cold-ground pour choice and its saved ice in Mac play`.
- Main remains separate. Publish lab work to the lab branch; do not merge the
  research into main as an incidental part of an experiment.

Read [the protocol](PROTOCOL.md), [initial findings and experiments](INITIAL-FINDINGS.md),
and [the continuation handoff](CODEX-HANDOFF.md). Register each new experiment
using [the template](EXPERIMENT-TEMPLATE.md). Maintain results in
[the capability ledger](CAPABILITY-LEDGER.md).

## What this program is trying to discover

Investigate interaction discovery, reusable mechanical abstractions,
computational design, searching and comparing alternative designs, causal world
generation, player understanding, development-tool invention, and transferring
design principles into original mechanics. Include open discovery rounds so the
program can reveal useful abilities absent from the initial checklist.

Use working artifacts, independent review and fresh cases. Record the strongest
demonstration separately from repeatability and assistance. Never infer enjoyment
from test counts, assign an unsupported expert rating, or call a tool outage a
capability ceiling. Technical correctness, design usefulness, discoverability,
presentation and human experience are distinct conclusions.

## Project requirements retained

[PROJECT-IDENTITY](../PROJECT-IDENTITY.md) defines a persistent RPG with
recoverable death. [SYSTEMS-DESIGN-PRINCIPLES](../SYSTEMS-DESIGN-PRINCIPLES.md)
requires composable Parts/capabilities/events, finite resources and physical
custody, multiple useful approaches and understandable consequences. Weather
primarily creates optional opportunities. Ordinary exploration and services
must remain comfortable. Do not add mandatory exposure upkeep to justify a tool.

Existing tools and recent gameplay work are the baseline, not discoveries to
claim again. Respect protected lore, approved art, existing saves and other
people's work. The cancelled graphics program and parked culture/capstan work
are not reopened by this lab plan. Broader rendering work requires a current
gameplay need and appropriate authorization.

## Verification

The latest machine handoff requires native tests in isolated verification
clones, never the owner's open Editor. Inspect the clone and actual process
before running it. Unity MCP access does not by itself establish the active
project, branch, compiled revision or permission to reset an active play session.

The existing [EditModeRunner](../../Tools/EditModeRunner/README.md) compiles
production core C# against Unity stubs. It can provide useful prechecks, but it
does not establish native engine correctness, exact Unity seed parity, input,
visuals, performance, or player enjoyment. Select explicit fixtures and retain
raw receipts and compiler logs. A process exit code alone is insufficient.

## Initial environment

The source checkout is available and the remote lab branch has been created.
Both configured Unity MCP services returned HTTP 404 during preflight. The
owner said they would reconnect them. No Unity state was modified.

This cloud environment has no discoverable `dotnet`, `mono`, `mcs` or Unity
executable. An attempt to retrieve the official .NET installer timed out.
Production C# and Unity tests have therefore not been run here. Python and shell
tests of development tooling are possible and must be labelled as such.

The owner subsequently asked whether to hand the work to Codex. The recommended
continuation is a local session with the repository, Unity installation and
isolated verification clones available. The handoff preserves this same program
and baseline; it does not certify experiments that remain unrun.
