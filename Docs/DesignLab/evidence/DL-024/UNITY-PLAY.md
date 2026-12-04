# Unity play comparison

These are directed builder checks. The protected Stormcaller, study profile 0001, and blind-play Editor were left in place. Unity 6000.3.4f1 ran a separate interactive project (`coo-dl024-verify@958ea62a09425908`) and save profile (`CavesOfOooDesignLab/DL024-2401`). Images show the ordinary Game view at its original resolution. Keyboard inputs went through the Input System. There was no video recording.

## Gantry guest-cloth

The baseline was `addb7f550`. I copied [outing 45](../../BlindPlay/runs/01-newcomer/attempt-01/checkpoints/045-forty-fifth-outing/README.txt), asked Nesset about the trouble and accepted. For this fixture I supplied one rough field haft to the private inventory using the normal item factory. I took off the character’s worn cloak using the Equipment screen and saved normally. Both builds start from that same pre-contribution save.

On baseline, I selected the repair and returned to the concern without moving. The log said the cloth provided shade. The repair remained unchecked, and the highlighted first row offered to give up. Continuing from a separate copy of the [actual outing 46 save](../../BlindPlay/runs/01-newcomer/attempt-01/checkpoints/046-forty-sixth-outing/README.txt) produced the same unchecked objective before movement. [Before handing in](complaint-care/baseline-cloth-offer.png) · [After reopening](complaint-care/baseline-cloth-reopened.png) · [After Continue from outing 46](complaint-care/baseline-046-continue-cloth.png)

Revised gameplay is commit `abbedc184`, with the Unity test assembly correction in `51b317498`. On the same pre-contribution save, I handed over the cloak and haft. The quest immediately logged the repair, then Nesset offered a place at the fire when I reopened the concern without moving. After closing the Field Notes notice, F5 wrote an ordinary save (turn 40350, 23:29:54 UTC). I restarted Play, chose Continue and spoke to Nesset again from the same tile. The greeting offered “It’s done: the torn guest-cloth.” and the report remained available. [Revised offer](complaint-care/revised-cloth-offer.png) · [Hand-in and quest credit](complaint-care/revised-cloth-receipt.png) · [Reopened before movement](complaint-care/revised-cloth-reopened.png) · [After save and Continue](complaint-care/revised-cloth-continue.png)

For the named-item comparison on `7f5e089bb`, I restored the pre-contribution save and applied the storage mark “For the next guest” to the previously worn cloak in the disposable pack. The selected row named both “cloak [For the next guest]” and “rough field haft.” I chose it through normal conversation. The immediate objective receipt appeared, and an independent inventory reading found zero remaining cloaks and zero rough field hafts. [Named garment and peg](complaint-care/named-cloth-offer.png) · [After the selected hand-in](complaint-care/named-cloth-hand-in.png)

## Sill oven

I copied the [merchant checkpoint from outing 25](../../BlindPlay/runs/01-newcomer/attempt-01/checkpoints/025a-twenty-fifth-outing-merchant/README.txt), continued and replayed the recorded 85 directional and menu inputs to reach Vellin. I made a normal save beside him before paying. No oven, coin or quest state was injected. Each payment comparison starts from this pre-payment save.

On baseline, the player had 100 drams. I offered the temporary mending rite, opened the quest, and paid 50 drams to commission the rebuild. Returning to the quest without a movement step showed 50 drams remaining and the contract in the log alongside the same highlighted 50-dram payment offer. [Before paying](oven/baseline-oven-offer.png) · [After paying](oven/baseline-oven-reopened.png)

On the revised build I cast the same temporary rite, selected the 50-dram contract and reopened the concern before taking a movement step. The objective credited immediately. The balance fell from 100 to 50. Vellin said the oven now holds its heat through a whole bake and offered “[Glad to help.]”. After closing the notices, F5 wrote turn 31983 at 23:31:53 UTC. I restarted Play, chose Continue and spoke to him. The same report and 50-dram balance persisted. [Revised offer](oven/revised-oven-offer.png) · [After paying](oven/revised-oven-receipt.png) · [Reopened before movement](oven/revised-oven-reopened.png) · [After save and Continue](oven/revised-oven-continue.png)

## Sill well

I copied [outing 30](../../BlindPlay/runs/01-newcomer/attempt-01/checkpoints/030-thirtieth-outing/README.txt) and continued beside the fouled well. On baseline, interacting west gave the player a highlighted “draw water” action. Choosing it immediately added “You drink. The well water is cool.” to the log. The copied save already contained a drink message from the original outing. The result screenshot shows the new occurrence after the new interaction. [Action menu](well/baseline-well-action.png) · [After choosing it](well/baseline-well-result.png)

On the revised build at that same saved location, the highlighted row read “drink water” and explained “The cracked filter leaves the water bitter. Drink here to relieve thirst.” I deliberately chose it. The new line read “You drink. The water tastes bitter.” These frames verify the drinking choice for this fouled site. This menu showed drinking, examining and inspecting the tile. [Revised menu](well/revised-well-action.png) · [After drinking](well/revised-well-result.png)


## Stillleaf return to the green box

On `b0cc8aa22`, I copied [outing 41](../../BlindPlay/runs/01-newcomer/attempt-01/checkpoints/041-forty-first-outing/README.txt) into the verification profile and chose Continue. I replayed every recorded key from 20:04:10 through 20:05:15 UTC in [the original input ledger](../../BlindPlay/runs/01-newcomer/attempt-01/INPUTS.tsv). That interval contains 13 keypresses including Continue. Reading the Game view between actions did not advance the turn.

The traveler took four steps west. Shattered Rime found no brittle target, Ground Surge stunned the pale matriarch, and Jet Blast drenched the matriarch and a pale stalker. Arc Bolt hit the stalker for 8, electrified it and stunned it. The settled log said the stalker could not act. Three seconds after paying for the cast, a fresh frame showed the player alive at 43/44 HP. The historical outing's lethal response did not recur. I stopped Play there without another gameplay key. No death prompt appeared on this replay.

[Return at the stairs](stillleaf/041-return.png) · [West approach](stillleaf/041-west-approach.png) · [Rime](stillleaf/041-rime.png) · [Ground Surge](stillleaf/041-ground-surge.png) · [Jet Blast](stillleaf/041-jet-blast.png) · [Settled Arc Bolt response](stillleaf/041-settled-arc.png)

## Native Unity verification

The first directed run at `7f5e089bb` finished with 365 passes, four failures and two inconclusive results across 371 cases. Three world-log navigation assertions still assumed the menu order from before the Route journal was added. The machine-use text export could not write into the missing Docs directory in this separate project. Two pointer fixtures reported that the legacy pointer was outside the current render bounds. The MCP job tracker timed out during discovery, but the Unity Test Runner proceeded and wrote the full XML. [First native XML, gzip](native/focused-7f5e089bb.xml.gz)

After updating the navigation tests, supplying the clone’s Docs output directory and placing the pointer inside the verification Game view, the `b0cc8aa22` run passed **397 of 397** cases in 15 EditMode suites. It included the selected two-ingredient pack brew details, the marked and substituted garment checks, the well menu and metered hydration, the conversational receipts, the death-log controls and the native pointer cases. Unity ran the cases from 23:40:56 to 23:41:24 UTC on December 4. [Final native XML, gzip](native/focused-b0cc8aa22.xml.gz)


### Slip household testimony

The first native run at `f82ec3cb2` passed 10 of 18 cases. Eight failed when a local resident treated a known Maren as a descriptive match or forgot the relative’s workplace. On the same Editor, a direct Unity JsonUtility round trip showed that a null `HeardAt` value saved and loaded as an empty string. The corrected implementation derives provenance from the saved note key. Both household suites passed **19 of 19** on `e8941621a`, including recruited Holt returning to a different household after travel and reload. [First native XML, gzip](native/slip-f82ec3cb2.xml.gz) · [Corrected native XML, gzip](native/slip-e8941621a.xml.gz)
