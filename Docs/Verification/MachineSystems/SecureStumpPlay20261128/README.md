# Two box placements at the Stump fishing site

The existing fishing site can hold a storage box within reach of its dry ledge. The nearer placement gave the player access to both fixtures from one spot. Moving to a second legal placement exposed the player to another turn of wildlife attacks. This run qualifies the layout for the defense trial.

## GameBootstrap play

Both branches began from the same private seed 65 save at tick 8450, 38 HP, on the ledge at `(44,12)` in `Overworld.2.5.0`. The earned mended trap `71547` already stood at `(45,12)` with one fish. One ordinary empty CampBox was supplied in each branch. Set-down and interaction used normal keyboard actions. Box acquisition, automated defense, and attacker intent were outside this trial.

| Branch | Result |
| --- | --- |
| Farther inland | Walking to `(44,13)` incurred a 9-point sky-sari hit. The player set box `71583` at `(45,14)`. The actual box stood at 14 HP. The sky-sari then killed the player with a 29-point critical hit. |
| Adjacent to the trap | Without leaving the ledge, the player set box `71584` at `(45,13)`. At tick 8460 the player had 38 HP after the sky-sari missed. The player used Open on the exact box and saw that it was empty. The same ledge reached the original trap and its **Take the fish (1)** action. Both inspections left the turn unchanged. |

Ordinary F5 and reload retained the exact box, trap, location, inventory and wet state. A separate fresh Continue matched those fields and opened the box action menu again at tick 8460. The original checkpoint was preserved. The additional step and observed combat rolls differ between branches, so the closer placement reduces required travel and still warrants protection.

The first Editor session did not start the game automatically. A guarded call to the native GameBootstrap start method recovered it and the player continued through the title menu. The fresh verification session started normally. The screenshots show the actual world and object menus. The sidebar in those frames still displays the initial startup values, so the timeline and health use the native game state and archived save.

Independent review decoded the archived player, fixtures and wildlife, checked the receipts, and confirmed the matched reload fields. Unity Editor 6000.3.4f1 ran on Apple Silicon. All four private save files were checked by hash. When the Editor stopped, all 880 ordinary Quick files, 87 pre-existing tracked edits and both preference files matched their starting bytes. Current Mac runtime remains `c216af284`.

[Box actions](02-box-at-dry-shore.png) · [Both fixtures at the ledge](03-open-box.png) · [Trap still holds one fish](04-trap-from-same-ledge.png) · [Observations and hashes](observations.json)
