# One piece of mine ore, two swords

At Cinderhold a smith can buy choir-iron from the traveler and use it on one long sword in the next day's specials. A traveler who already has a suitable weapon can take the same ore to the public forge and put the edge on that weapon. Both blades use the forge's existing enhancement and gain six damage on a damaging hit against a fungal enemy.

## What the shop actually made

The traveler began with 44 drams and the ore recovered by sieving one wash basket from the temporarily repaired mine pump. Brinna Lowbank already had a different piece from the older mine cache. Opening her shop on tick 11680 used that older ore for her first special. The earlier build kept the cache ore and made an ordinary blade. The pump ore was still in the traveler's pack in both games. [Mine pump and wash basket](../../WorkshopShift-2026-12-13/README.md)

Two visits started from the same save after Brinna spent her cache ore. The player either sold her the pump ore for six drams or kept it. The sale raised the purse to 50 and made the pump ore the only piece on Brinna's shelf. Her counter forecast the fungal bonus on her next sword. The edged sword already on this screen came from the earlier cache. [Brinna's forecast](next-sword.png)

After 120 ordinary wait turns in each game, the player reopened her shop at the same position on tick 12880. The sale produced an edged long sword and a battleaxe. Keeping the ore produced an ordinary long sword and the same battleaxe. Both versions of the special cost 68 drams, and the staple long sword remained available at 68. The ore was gone from Brinna's stock once her new sword appeared. [Ordinary lot](ordinary-lot.png) · [Smith's sword, price and fungal bonus](smiths-sword.png)

The traveler was 18 drams short. Selling a tepuibone for 11, grove-red for six and fire clay for one covered the difference. The purchase left zero drams. A fresh Continue retained blade 115800 in the traveler's pack with its +6 enhancement, the ordinary staple on the shelf, and the pump ore spent.

## When it makes sense to keep the ore

On a separate trip from the original basket save, the traveler walked to Cinderhold's public forge carrying the same ore and wearing long sword 2699. Standing at (55,6), the player unequipped the sword and chose **Infuse long sword at forge** from the ore's inventory menu. By tick 11840 the original sword had the same +6 edge. The traveler kept all 44 drams and spent one enhancement slot and the one ore. A fresh Continue retained that exact sword and the original buckler. [Traveler's sword after Continue](travelers-sword.png)

For this traveler, who already owned a sword and was short of cash, visiting the forge was the better way to get the edge. Selling to Brinna instead pays immediately and makes a second blade available on her next consignment. The specific buyer matters. On the prior trip, Orrit paid more for his one-time order and kept the ore on his shelf. [Orrit's delivery](../PumpOreRequest20261213/README.md)

## Verification

Two new tests failed against the previous stock rule. Two unsuitable-material controls passed there. All 372 cases passed in the final workshop and trade selection. A separate 63-case selection covered mineral infusion, fungal and ordinary targets, and hits that deal zero primary damage. The stock checks cover exact custody, one unit per lot, quench priority, outstanding deliveries, changes during consignment and reload. An independent reviewer checked the source and the matched Mac recordings.

The private Mac player on Apple M5 ran GameBootstrap with ordinary movement, waiting, inventory and trade controls. It used separate copies of the earned save and added no items or money. The four source fixture files matched their original hashes. Both daily lots were observed on opening trade. Live combat, an ore porter contract and unattended production remain outside this playtest. [Exact saves, item identities, native counts and fixture hashes](receipts.json)
