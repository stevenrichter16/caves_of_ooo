# Two coils at the western allotment

Before spending harvested knotflax, the traveler can see three different uses in the pack. One coil replaces a snapped well line. Two make a cast net for fishing at visible rings. Three make a trap to set beside a fishable pond and check later. The fishing lines use the costs and permissions of the actual cord in hand, including older saved cord. The reader gives no pond location. [Cord in the pack](cord-choices.png)

## The starting choice

This private Mac replay began from the earlier field save after Nell headed for Morrowfast. The traveler had just harvested two lengths from the dry bundle, had four fire clay, and held 50 drams. I walked from (65,15) around the vine walls to (65,10). A mosshulk searched for the traveler during the walk. Both choices below began at the same well-side save on tick 2090 with 40 HP. Repairing a source provides water. It offers no protection from nearby wildlife. [Earlier harvest and delivery](../../WorkshopShift-2026-12-13/README.md)

The old cord reader mentioned a three-coil trap. The action menu already offered a two-coil cast net and correctly disabled the trap. The old notice called the hoist well sound while the actual well offered only repair and Examine. The revised notice explains how to replace the snapped line and what the other well accepts. Existing saved notices pick up that correction when read. [Allotment notice](well-repairs.png)

| Choice at the hoist | What happened | What remained after Continue |
| --- | --- | --- |
| Repair the line | One coil restored the bucket. **Draw water** appeared, and the traveler drank immediately. | One cord, four fire clay, a working hoist and a broken catch well at tick 2100. |
| Weave the net | Both coils made a cast net. The traveler walked six squares west, spent two fire clay to patch the catch well, and drank there. | The net, two fire clay, a working catch well and a broken hoist at tick 2170. |

Both travelers kept all 50 drams. For a fisher carrying clay, drinking here and taking a net to the next pond are compatible choices. For a traveler without clay, one length of cord opens a permanent water source and leaves a length for other work. Reading the repair menu shows the clay bill before either measure is spent. [Catch-well repair](lining-offer.png)

The five new cases failed on the preceding version. All 319 cases passed after the reader changes, including legacy permissions, separately authorized fishing recipes, and an unrelated sign carrying the old words. An independent reviewer checked the source, recorded actions and saved item identities. The original four files from the earned field save matched their starting hashes. The private Apple M5 player used ordinary GameBootstrap controls with separate saves and preferences. The traveler drank at full health in both branches. Casting this net, relieving thirst, and repairing with a mixed bill were outside this run. Earlier play followed a different two-cord net to a Stump catch and on to Sella. [Fishing trip](../../WorkshopShift-2026-12-13/README.md#from-two-lengths-of-cord-to-supper-at-the-second-bowl) · [Exact saves and tests](receipts.json)

## After the last cord is spent

The traveler came back from the clay-lined well carrying the new net and two clay. On the previous build **Replace the well line** looked available. Trying it left the well broken. The new menu shows **Unavailable** and explains “Your pack can supply 0 of 1 knotflax cord.” Pressing the repair key kept the menu open. The tick stayed at 2230, the purse held 50 drams, and the pack and both wells retained their states. [Empty-pack repair](no-cord.png)

From the other save, two earned coils covered the one-coil bill. Repair spent one from the original stack and the traveler drank. A fresh Continue offered **Draw water** at the same well and retained the spare cord. The hint shows the amount available toward the bill, up to its cost. [Stocked repair](enough-cord.png)

This change covers visible, adjacent fixed structures with an exact material bill. The same payment selection powers the quote and checks the pack again when the player confirms. A cord booked for freight stays with its shipment. The gate's two-timber bill also distinguishes one timber from two in native tests. The gate and freight cases were tested in code. The well was tested in the standalone Mac player.

The three new payment cases reproduced the old behavior. Independent review identified a hidden fixture in a visible square as another case, which failed before adding the visibility check. All 443 checks in the final repair and allotment selection passed. The final Mac recordings show both pack counts and the restored water action after Continue.
