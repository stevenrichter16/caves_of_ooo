# Craftable storage and the God Recipe Book

November 30, 2026. Standalone Mac runtime `a9180119e`. The Storage
section in Crafting → Recipes lists the satchel, camp box and wooden
chest. The book adds 84 Tinkering build and modification references
and six existing forge and still methods. Tinkering uses its existing
schematic and ingredient requirements.

## Play

- Cinderhold's private save started with three knotflax cord and an unread
  book. The Recipes list opened empty. Reading the book populated the list.
  Crafting through the Storage section spent two cord and made one empty
  satchel. Stowing silver sand left the total pack weight at 54 pounds.
  The exact satchel and sand survived Continue into the combined build.
  The learned book showed the expanded catalogue without another reading.
- The Peat Works private save started on open ground with seven salvaged
  timber. Crafting spent six. The 20-pound chest could be set down and
  stocked with the remaining timber. Opening it after Continue showed the
  same timber. Taking it up put the 21-pound loaded chest back in the
  pack. The older camp box stayed at its own placement.

## Checks

476 of 478 focused tests passed. The two stale-selection crafting
feedback failures also reproduced on the previous source, `c0b8c081f`.
The storage checks cover overloaded crafting and pickup, exact contents,
original world chests, placement and save restoration. The signed
universal Mac build and native runs used isolated saves.

Full evidence and package paths are recorded at
`/Users/steven/coo-verification/runs/CraftStorageAndRecipeBook20261130/verification.json`.
