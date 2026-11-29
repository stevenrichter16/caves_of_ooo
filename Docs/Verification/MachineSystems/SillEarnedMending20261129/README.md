# Foraged mending for Kesset in Sill

The wounded Sill scribe can accept a plain mending brew through his
existing treatment action. The crafted dose and the standard tonic
each appear as separate choices. The current wound, safe approach and
one-dose payment checks apply to both.

## Ordinary play

The same traveler left Sill while Kesset Lowbank had 13 of 20 HP.
Ordinary travel reached a patch at Overworld.2.6.0. One harvest from
plant 7130 yielded two mendleaf sprigs. A sari-snake encounter on the
approach left the traveler at 24 of 40 HP.

Sill's original public still 9990 took the two sprigs for one measure
of concentrated mendleaf. The traveler brewed it into one plain
2d4 mending dose. Both starter healing tonics stayed in the pack.
The same wounded Kesset still had 13 HP on return. The prior menu
offered only the starter tonic from this exact save.

After the change, opening the menu and reading the wound spent no
turns. Choosing the mending tonic healed Kesset to 20 HP on this roll.
The single action used the exact brewed dose and kept both starter
tonics. The traveler's HP stayed at 24. Fresh Continue at tick 3090
retained the same patient and HP, spent brew and untouched stock.
The trial used earned materials and ordinary controls.

[Wild harvest](01-harvest-mendleaf.png) · [Concentrate the sprigs](02-concentrate-mendleaf.png) · [Choose the brewed dose](04-earned-aid-choice.png) · [Treatment result](05-kesset-treated.png)

## Checks

The original implementation withheld five real brewed samples and
failed the test that changes a valid grade after selection. The
updated admission covers the shipped 1d4 and 2d4 pure drink payloads,
including the same effect from different recipes and brew forms.
Tests cover mixed and unsupported payloads, a full-health patient,
active pursuit, late changes and exact stock. The ordinary starter
tonic, antidote and field dressing retain their existing receipt paths.

All 419 targeted tests passed. Independent source and gameplay
reviews are recorded with the observations. The Editor playtest used
Unity 6000.3.4f1. Treatment in additional settlements and new qualities
of brewed medicine have separate acceptance gates.

[Exact outcomes and test receipts](observations.json)

## Mac standalone

The universal Mac app from `5f370b7ed` runs on Apple M5. The same
earned dose healed Kesset from 13 to 18 HP on this roll. Fresh
standalone Continue displayed 18 HP and the remaining ordinary
tonic option. The saved records match both starter units, the spent
brewed dose and the current turn. Six binaries include arm64 and
x86_64. Physical play was on Apple Silicon. The 22 previous apps,
862 files in the two normal save roots and both preferences matched
their preflight checks.

[Fresh standalone Continue](mac-mending-fresh.png) · [Mac build and saved-state receipt](mac-package.json)
