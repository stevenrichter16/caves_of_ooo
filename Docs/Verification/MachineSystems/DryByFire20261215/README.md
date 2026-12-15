# Drying gear from the pack

When I look at this damp torch, can I choose a nearby fire without dropping it or closing the pack? The fire in Cinderhold already offered to dry gear. [The torch did not](before.png). An automatic dry would spend a turn the traveler might prefer to save. At 27% this torch is already dry enough to light, but still above the threshold for stronger shocks.

## The choice in play

At (36,11), the fire was two cells away and the item had no drying option. One step west brought it within reach. The pack offered [dry by campfire west](pack.png) with the same 27% to 2% preview as [the fire's menu](fire.png). Back and saving kept the checked state at 7550. Using either option on branches of that same save took one turn, to 7560. Both kept the same carried torch at 2% moisture and 42 fuel. Fire 25611 retained 200 fuel and cooled from 368.8039 to 361.9279 on both branches. The [reloaded torch](continued.png) still showed 2%. A second dry would be optional.

The first comparison tripped the full snapshot assertion because bleeding had already changed HP differently on the approaches. We replayed C directly from the pack branch's saved position before choosing. Even starting with the same 9 HP, the pack branch bled to 7 and the C branch stopped bleeding at 9. Drying, elapsed time and fuel agree. HP and the world as a whole are not claimed equivalent. Both branches retained their individual results through fresh Continue.

## Boundaries

- One directly carried, wet, unfrozen object. A visible hearth within normal reach, including a diagonal or underfoot, can remove up to 25 percentage points. A burning prop is not a cooking hearth. A packed fixture is not installed. The item keeps other work, including an awning in a shower. The pack choice retains its selected surface and moisture. The original fire-side command resolves the selected item at dispatch.
- Both paths recheck the actual item, effect, position, custody and usable heat during settlement. If a partial dry is interrupted, a replacement effect is left alone. If complete removal itself triggers new wet exposure and fails, the removed amount is merged back into the new exposure.
- Before implementation, 13 new cases failed and nine controls passed. The broader run passed 751 of 752 cases. A turn-cost fixture had set moisture to 100 in a field whose maximum is 1. After constructing a fully wet item at 1 and adding a separate out-of-range refusal test, 82/82 focused cases passed in the overlapping rerun, including the turn-cost check. No player code changed for that rerun. Coverage includes campfire, built field campfire, installed camp hearth, cooking coals and the permanent oven rule. A rain comparison kept both the awning and hearth choices usable on one item.
- The private Mac GameBootstrap player on Apple M5 used an earlier Cinderhold checkpoint. The additional surfaces, depletion, diagonal and underfoot choices, weather alternatives, complete drying and interruptions were checked natively. No new public app, full regression, or performance benchmark. Independent source and recorded-play reviews completed.
- A separate copy of the traveler's save continued and saved at 24337 with the same HP, location, purse, 32 inventory entries and three equipment effects. Four original save file hashes matched. No new persisted fields.

Keep the direction and expected result on the item. If the source itself is hidden or cold, do not suggest it. Private receipts in `~/coo-verification/runs/DryByFire20261215` include before.log, compare.log, same.log, red.xml, release.xml, proof.xml and release-save-compatibility.json.
