# Pack one screened measure for the Gleaners’ well

Use **Pack one measure** on the steward’s empty sale box when carrying
an exact pair of fire clay or prepared lining clay. One measure goes
into the box and the original stack keeps the other. The handling is
free, just like splitting and packing by hand. At the loading marker,
the steward offers 16 drams for the one measure needed to complete
the well’s repair bill. The player can also carry clay straight to
the well.

## Mac playtest

The original pair came from harvesting and screening Dry Clay Spoil in
the Stump. That earlier controlled trial supplied an empty camp box
and set a hard carry limit. It kept the exact coarse grit separately.
The Gleaners trial continued that save. Its private fork ran the
standard installer for the missing steward, one-measure box, stocked
clay and 16-dram account. The traveler then walked and traveled to
the Gleaners with the original pair. No geometry was edited for this
run. The earlier Mac showed Open, Take and Examine on the same box
before the packing option was added.

| Native action | Observed result |
| --- | --- |
| Pack one at tick 15660 | Split one fire clay into sale box 11857 and kept one in original stack 11850. The budget, purse and clock held. |
| Put the other measure in the public parcel | Original stack 11850 stayed in that parcel through the rest of the trial. |
| Book at tick 15670 | The steward reserved 16 drams and quoted 24 steps each way with the crossing wall intact. |
| Wait for collection and choose Continue | At tick 16030, steward 11856 carried the exact box and its clay at (27,17). Fresh Continue kept the cargo and the 16-dram payout. |
| Collect payment | The purse went from 50 to 66 and the payout went to zero at the same tick. |
| Walk to the well and take the two measures | At tick 16420, the steward handed over the sold measure and original stock 11858. |
| Patch the well and choose Continue again | At tick 16430, both handed-over measures were spent and original well 2689 was usable. The traveler drew and drank cool water in the fresh launch. The unsold measure and the original separately stored grit 11852 stayed in their containers. |

Three RED cases reached the missing packing action. The final focused
run passed all 179 cases, including distinct provenance, weight,
stale quotes and a late transaction veto. One intermediate test’s
generated fixture could pack the clay but had no sale route from its
position. The final test isolates its packing and provenance checks.
Actual travel and both legs of the paid sale were verified in the Mac
run. Independent reviewers checked the source, menus and exact saved
custody. The trial covers a loaded local one-off purchase.

Source `6da58f2a4` adds the packing action. The full run used signed
universal Mac runtime `a92374602` on Apple Silicon. The app included
the verified C-menu changes. The controlled launches preserved 866
normal saves and matched the original private checkpoints and
retained apps. They restored both preference domains.

[Pack one measure](01-pack-one.png) · [Funded quote](02-quote.png) ·
[Payment after Continue](03-payment.png) · [Restored well](04-water.png) ·
[Exact saves and test accounting](observations.json)
