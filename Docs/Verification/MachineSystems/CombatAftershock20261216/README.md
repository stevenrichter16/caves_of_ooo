# Where did the other two HP go?

December 16, 2026 · Private Mac GameBootstrap

[With Kesset back on Follow](../CombatPeace20261216/README.md), a traveler sent Arc Bolt northeast. The snake began at 14/14 HP. The log said 5 damage and then reported a stun. The snake ended its opportunity at 7/14. It was reasonable to wonder whether the stun had done the other two points of damage.

The two injuries happen at different times. A stronger direct-hit label would have given the wrong answer if the creature died before acting, resisted the second effect or lost the condition. The existing log can show the result of each injury where it happened. A traveler deciding to wait can now see what the ongoing effect accomplished.

## Shared rule

Only report the HP that this individual condition took after protection and any veto, capped at the HP left. Record a positive loss before a lethal result. Keep the effect's damage type, source, stage, duration and cloud check intact. A cloud still supplies its own dose, so lingering gas poisoning skips the turn while the patient occupies a matching cloud. No extra entry for an inactive or completely prevented loss from these three conditions. Earlier reports for fire, bleeding, acid and ordinary poison retain their existing zero feedback.

An onset, a stage change, a loss and a recovery are separate observations. The player can see their own condition. The log cannot identify a hidden patient through these messages.

## Play comparisons


**Arc Bolt.** From the same saved encounter at tick 2310, the traveler cast northeast at the same 14 HP sari-snake. The hit broke Calm and did 5 damage. At the start of the snake's turn it lost 2 more to shock, then missed its action to stun. The snake had 7 HP on Continue. One wait later it took another 2, leaving 5 HP, and both conditions ended. The first shock explained the original discrepancy. The damage and the stun each have their own line.

![The world log shows the bolt, shock and missed action in order](1-arc.png)

**Lingering gas poisoning.** In a separate private copy at tick 2270, we supplied four turns of gas poisoning outside a cloud. Two ordinary waits took the traveler from 40 to 38 to 36 HP. Each wait showed one loss of 2 HP. Continue preserved 36 HP and the active condition. One more wait left 34 HP.

![Two separate waits each cost 2 HP from gas poisoning](2-gas.png)

**Fungal infection.** From the same 40 HP start we supplied an infection already nine turns old. The next wait showed a change in the skin and 1 point of damage. The following wait cost 1 more without repeating the change in symptoms. Continue preserved 38 HP, then one further wait left 37 HP.

![The first wait changes the symptoms and both waits show an injury](3-fungus.png)

The two illness branches check what happens once the traveler has the condition. Acquiring either illness naturally was outside this comparison. In all three branches the traveler opened the world log through the usual controls.

Independent review of the three recordings confirmed the log amounts against the saved actor states. A second snake nearby shared the first snake's name. Its exchanges with the smith did not cause the shock damage. These recordings show the player and a visible creature. The hidden and lethal cases were covered by tests. Neither illness was played all the way to recovery.

## Checks and limits

The original checks reproduced 20 failures with 101 passes. Extending them to lethal order and hidden lifecycle reports gave 26 failures with the same 101 passes. All 1,158 final focused EditMode cases passed, including 127 effect damage tests. They cover immunity, absorption, vetoes, death, hidden contacts, gas inside and outside its matching cloud, different levels of charge and all stages of infection. Existing credited gas reactions still receive the right source. No new source attribution was added to fungal or electrical damage.

The three encounter comparisons each used a new private process, Continue and a re-save. The separate traveler-copy comparison kept tick 24337, 11/43 HP, 32 carried entries, 705 drams and three saved temper effects. All four original save files matched their pre-run hashes. No save format changed.

Independent design and source review separated lingering gas from a cloud's immediate dose. Direct contact with gas, liquid coatings and a grappler's squeeze have different rules and remain separate checks. Evidence is under `~/coo-verification/runs/CombatAftershock20261216` with the starting comparison in `CombatPeace20261216/hit`. Unity 6000.3.4f1 on Apple silicon. This was a private Mac test, with no new public package, full regression or performance claim.
