# Cooking a harvested bulb in Wellmeet

A traveler harvested two hearthbulbs at the western allotment, carried them to Wellmeet and helped Orrava Waterkept rebuild the oven. The same raw bulb could then help buy seed or become a meal.

## What the player could do

| Choice | Cost | What came back |
| --- | --- | --- |
| Barter with Orrava beside her house | One hearthbulb valued at 2 and the builder’s guide valued at 8 | Her one knotflax seed, valued at 10. The traveler kept 50 drams and Orrava kept 100. |
| Cook at the rebuilt oven | Walk to the public oven with a raw bulb and take one cooking action | One roasted hearthbulb. The traveler kept the guide, their seed from the harvest and all 50 drams. |
| Take the bulb to Pell near Morrowfast | Bring a raw bulb to his open produce order | His existing one-bulb order pays 8 drams. See the [separate hand-delivery playtest](../WestBankProduceOrder20261129/README.md). |

Orrava’s opening stock really contained a single knotflax seed. The player handed over the bulb and guide at tick 2500. A fresh Continue found bulb 7203 and guide 10263 on her shelf and seed 12639 in the player’s pack. Barter was immediate. Orrava sells baked food through her existing daily consignment too. A lasting repair adds the extra roast to a later consignment, independently of what the traveler sells her. [Earlier consignment and reload evidence](../MerchantConsignments20261123/README.md)

## Route and matched saves

- A private Mac player continued the old allotment save at tick 520. At (61,10) the southeast crop offered both ground and pack harvests. The player selected the pack action and got bulb stack 7203 ×2 and seed 7205. At Sill, the traveler picked up fire clay 10027 from the ground after its merchant fell, then accepted guide 10263 from the elder.
- In Wellmeet the traveler gave the clay to farmer 12553 to rebuild oven 12492. The repair retained the guide. The player dropped one of the two bulbs before the fork. Both alternatives start with the same surviving singleton in the pack and the other bulb on the ground. No items or reputation were supplied.
- The first direct walk from the farmer ended in a fatal sky-sari attack. A second attempt from the private fork used a neighboring atlas tile to return to the village square, then walked west to the oven. On the published baseline at (2,7), tick 2990, the C menu on the repaired oven at (1,8) offered Examine and the other objects on the tile. It offered no cooking action. The candidate opened the same save in a fresh process.
- After the fix the C menu offered the carried bulb once. Cooking at tick 2990 spent bulb 7203 and put one roast, 14836, in the pack at 3000. A separate replay selected Cook from the bulb’s own inventory menu and reached the same result. A fresh Continue retained the roast. Eating it at 3010 raised health from 23/40 to 26/40 and granted +20 cold resistance. Another fresh Continue retained 26 HP, the applied bonus of 20 and its 100-turn duration. The seed, guide, purse and farmer’s special remained with their original owners on the cooking branch.

## Design and checks

The question was what a working public oven offers a traveler who brings their own food. A second contract for a single bulb would duplicate Pell’s order. Wellmeet already has buyers, a finite barter shelf and a communal oven worth fixing. The smallest missing interaction was using the heat at the physical oven. The crop in this run grew near Morrowfast. It took a journey to bring it to Wellmeet. The observed costs make a long trip solely to roast one bulb unattractive. The oven is useful to travelers who already pass through with raw food.

Cooking reads the installed oven’s saved local condition. A temporary mend, lasting repair or caretaker improvement supplies heat for the ordinary cooking action. The offer disappears when the site actually relapses. Existing campfires and burning scenery use their own heat rules. Cooking rechecks the chosen oven before spending the food. Existing village saves need no migration.

Native Unity Edit Mode compared the same 241 cases on published source and on the candidate. Seven oven cases failed on the published source and passed after the change. All twelve new oven cases passed, including five controls. The candidate passed 235 of 241. All six remaining failures also failed on the baseline and expect old standalone cooking-reader sentences. The full project suite was outside this run. A first candidate playtest caught the same bulb offered twice. The verified build presents one cooking action for one carried bulb.

Independent source review caught the possibility of moving the selected oven part to a second fixture before a cook committed. The fix requires the original owner to retain the original part. Independent recorded-gameplay review checked both menu paths, the farmer trade, the exact saved items, the two Continues and the six pre-existing failures.

The actual play used an isolated native Apple silicon Mac player, Unity 6000.3.4f1, ordinary keyboard actions and private copies of earlier saves. The playtest build succeeded with four warnings. No new public Mac app was released. Temporary and caretaker stages were exercised in native tests. The actual village visit used a lasting repair. Combat with the meal active and the full expiry period were outside this trial. The stock and project results for Sill remain in the earlier consignment receipt. The eight pinned source-checkpoint files matched at shutdown.

[Harvest choices](01-harvest.png) · [Orrava’s barter](02-farmer-barter.png) · [The usable oven](03-repaired-oven.png) · [The cooked meal](04-meal.png) · [Matched observations](observations.json)

## Selling a single bulb for cash in Sill

From the same earlier arrival with both bulbs, the traveler walked 20 squares to Sill’s eastern merchant. Starting at (39,11) at tick 730, the traveler reached (59,11) at 930 with all 40 HP. The merchant’s dialogue identifies him as Kess Ballow. He offered 2 drams for one bulb. Selling one left the traveler with the other bulb and 52 drams. The merchant had the purchased unit and 498 drams left. Both inventories and purses matched in a fresh Continue. This is a small cash sale within the usual trade screen. It also shows the practical difference between a convenient buyer and Pell’s better-paying open order. [One-bulb sale](05-sill-cash.png)

The original longer trip west had a separate outcome. At tick 1270 the dropped clay was still recoverable where the western merchant, Nerrel, had died. By 1450 the farmer, Dovrin, had also died. Both saved corpses identify the same soot gremlin as the killer. The eastern merchant and local inn still had living residents in that branch. Whether Sill can still rebuild its own oven after losing Dovrin is an open playtest question. [Sale and casualty evidence](sill-sale.json)
