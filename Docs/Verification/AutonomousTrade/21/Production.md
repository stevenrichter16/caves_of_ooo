# 21 · Local paid production

[LocalSupplyTests](../../../../Assets/Tests/EditMode/Gameplay/Economy/LocalSupplyTests.cs) passed [9 checks](production.log) in the isolated edit-mode runner. The fixture places a real provisioner or scribe with the correct settlement stock profile in a small ground zone. The merchant receives one opening purse and a worker with one finite allotment. An adjacent test recipient takes the exact new output each day. This isolates batch production from long-distance deliveries and the separate customer service.

| 30 funded days | Worker starts with | Per unit | Output | Worker earns |
|---|---|---|---|---|
| Provisioner | 60 frog oil, 60 lb | 2 × 8 plus 2 labor | 30 lamp oil | 540 drams |
| Scribe | 60 sootroot pulp and 30 pitchpod resin, 90 lb | 3 × 3 plus 3 labor | 30 ink vials | 360 drams |

The real inventory checks accept the opening loads. The oil maker now has a 210 lb limit to cover a funded 100-day run. The ink maker still has a 150 lb limit. No further opening grant is allowed. An attempt to load 153 lb on the ink maker rolls back the new workshop. Refunding one batch from earnings on day 31 cannot replace depleted materials. A future delivery of suitable physical inputs can resume work.

The test also covers insufficient cash, a competing calendar booking, absent bench, dead worker, protected ingredients, blocked establishment, full destination, open player view, and moving a worker before commit. Rollback restores the original stacks, order, cash and batch counters. The newly made unit keeps its own identity for handoff. The fixture grants no player knowledge or free daily refill.

[LocalSupplyPart](../../../../Assets/Scripts/Gameplay/Economy/LocalSupplyPart.cs) assigns the stationary worker and a dedicated walkable bench together beside the counter. Pass both established walks as excluded cells. [LocalRecipe](../../../../Assets/Scripts/Gameplay/Economy/LocalRecipe.cs) uses the existing oil and botanical preparation checks. Existing public furniture and player commands retain their behavior.

This is a finite business. The isolated 30-day test does not establish a renewable source, a month of freight, or the economics of the complete route. Those require separate integration evidence.
