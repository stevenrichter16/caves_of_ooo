# Stepping into water while burning

December 16, 2026 · GameBootstrap · Private Mac player

## The decision

When a burning traveler is one step from water, is it worth saving a flask for the next emergency? The old run at (37,9) began at 40 HP and 0.65 intensity. At 2270 after moving east into the puddle, the traveler was wet with 39 HP, steam and a burning effect at −0.35. After Continue, the next wait cost another HP. The same fire had risen to 0.15. No new ignition was needed. See the earlier `CombatDouse20261216/self-wade-probe` and matched dry wait.

The reaction subtracted one point but left the old effect attached. Fire still rolled at least its lowest damage tier and could still consume fuel. A later material reaction could strengthen it again. A reader that looked for positive intensity could correctly refuse a rescue and still leave the victim taking fire damage.

## The shared rule

A weakening reaction now detaches a spent fire at the point its intensity reaches zero. The water reaction finishes, including steam. Heat and unrelated material reactions continue. Higher intensity can survive. Removal does not char the target, cool it for free, or undo the pulse paid before the reaction. A new ignition owns its own intensity, source and duration. A restored save discards only the spent fire, without replaying a removal event.

## What happened

The same isolated checkpoint in Overworld.10.10.0 began at tick 2260. I supplied the burn, the nearby puddle, three measures of water in the empty flask and a nearby crop. I gave the existing scribe at (37,8) a party link and a short wait order. This tests a controlled encounter. The actions used ordinary movement, waiting, the pack and the C menu. The inventory, last full brine flask and earlier progress came from the checkpoint.

| Action from the same weak fire | HP at 2270 | HP at 2280 after waiting | Water left | What the player could see |
|---|---:|---:|---:|---|
| Wait on dry ground | 39 | 38 | 3 | Still burning |
| Step east into the puddle | 39 | 39 | 3 | The flames go out. Steam remains. |
| Choose Drench yourself in the pack | 40 | 40 | 2 | Wet and cool. No steam. |

The traveler in the puddle still had 555.1875 heat immediately after the reaction. The next steam pulse took the scribe from 13 to 11 HP. The scribe stayed at 13 in both other branches. Spending one water early prevented the first fire hit and avoided exposing the scribe. The flask with 12 brine stayed full. The first inventory attempt selected that flask, which correctly had no self-drench action. The successful attempt selected the water flask. Its folder is called `drink-paid` and its action was Drench yourself.

With the starting intensity raised to 1.65, stepping into water left 0.65 and the next wait cost another HP. In a separate pair of trials Kesset started wet and burning. The weaker flame went out at 12 HP. C showed no rescue. The stronger flame survived at 11 HP with four turns remaining, and C offered one water to put it out. Both outcomes showed steam.

The most useful test was the person next to the water. Saving a measure can be worth a step, and an exposed companion can make immediate dousing worth the cost. Keep the distinction visible when reviewing other rescues.

![The traveler steps east into water. Burning ends at 39 HP and hot steam remains.](1-after.png)
![Waiting twice in the starting square leaves 38 HP and one turn of fire.](2-later.png)
![Drench yourself spends one water. The traveler stays at 40 HP without steam.](3-after.png)
![The stronger fire survives the step into water. Burning, wet and steam are all visible.](4-after.png)
![Kesset still has four turns of fire. The nearby traveler can spend one water to help.](5-rescue-menu.png)

## Verification

The initial setup failed to ignite some synthetic targets. I used Organic material for the comparison and checked ignition before counting failures. The old implementation then failed seven cases in `baseline.xml`. Independent review exposed two more failures in `edge.xml`. Stopping the entire reaction pass suppressed heat-only cooking. Leaving the spent effect attached until the steam callback let a new ignition stack into it. The final checks include both exceptions.

The final focused run passed 352 of 352 in Unity 6000.3.4f1 on Apple M5. I stopped an earlier run when a broad filter also selected unrelated optional Steam Deck probes. It has no reported verdict. The final run named the steam suites explicitly. The private Mac build took 20.832 seconds with four warnings and no errors. This was a focused check with independent design, source and gameplay review. Full regression, other hardware, natural ignition and a new public build remain outside this run.

Six fresh Continue comparisons matched the recorded player, actors, effects, heat, steam, stock and items. Wading, stronger fire and direct dousing also matched the following turn. The older checkpoint with the saved negative flame loaded without it, kept heat, wetness, steam, time and HP, then stayed at 39 HP through the wait. Saving that result and continuing again preserved it.

A separate isolated copy of the user’s save retained tick 24337, location (73,8) in Overworld.16.2.0, 11/43 HP, 705 drams, all 32 inventory entries and the three effects on item 2075. The four original file hashes still matched. Local evidence lives in `~/coo-verification/runs/CombatQuench20261216`, including `assertions.py`, `proof.xml`, `proof-filters`, the branch logs and `direction-save-compatibility.json`.
