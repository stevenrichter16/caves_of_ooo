# Dress a point with the hammer in hand

The current anvil keeps the point-dressing action available when the
player already wields a suitable hammer. It uses the same blank and
produces the same spike. The quote keeps the exact grip and checks it
again while committing the action.

## Cinderhold setup

The old signed app continued the existing Cinderhold workshop save at
9880. The player took released tool `33120` and used the public
forge to reclaim blank `33215` and timber. Ordinary preparation
shaped the timber into a field haft and braided an existing knotflax
cord into a binding. The public forge used them and the carried Peat
Works head `15129` to make mallet `33219`.

At `(59,6)`, the old signed app showed **Dress iron point** at the
anvil while the mallet was loose. Equipping the same mallet in the
left hand removed that choice. The private save at 10080 kept the
same anvil at `(60,5)`, mallet, blank, 42 HP and 12 drams.

The earlier Cinderhold archive still had a live sari-snake. A
separate guided approach from that archive ended in death in the
private replay. The matched test uses the later workshop checkpoint,
with no newly supplied items, enemies or changed terrain.

## Mac playtest

On the signed universal Mac build `9a92aa961`, the same worn
setup offered **Dress iron point**. The details named the mallet,
one blank and one resulting spike. Opening the details and coming
back kept the quote, tick 10080 and the exact original blank.
One action at the anvil moved the clock to 10090, used blank
`33215` and put spike `33220` in the pack. Fresh Continue kept
the original mallet wielded and the same spike in the pack. The
traveler kept their position, health and 12 drams.

[Old equipped view](01-old-equipped.png) · [New action preview](02-wielded-action.png) ·
[One spike produced](03-spike-result.png)

## Native checks

Both equipped hammer cases failed on the old source. Both loose
controls passed. The final 282 focused checks cover the two hammer
families, ordinary forge work, either valid loose tool, and the
transaction rollback when the player loses the quoted grip. The
existing blade and equipment hand checks govern a two-handed grip.
The state receipt also matches the exact inventory, hand slots and IDs.

The actual trial used the assembled mallet on Apple M5. The warhammer
was verified in native tests. Both baseline trials and the candidate
closed with the original checkpoints and retained apps, 866 normal
saves and both preference files verified. The local run directory is
`/Users/steven/coo-verification/runs/AnvilWieldedHammer20261201`.
