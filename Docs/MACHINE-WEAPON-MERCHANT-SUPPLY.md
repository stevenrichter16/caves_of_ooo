**Box or counter.** The marked workshop verge names the goods for porter pickup and directs choir-iron ore to the weaponsmith. One earned piece paid six drams at the counter. The loaded-box alternative still required the fourteen-square walk to Brinna. [Cinderhold playtest](Verification/MachineSystems/WorkshopOrePickup20261213/README.md)

# Weapon merchant standard stock and specials — November 23, 2026

## Choir-iron for a daily special

A weaponsmith who owns a usable piece of choir-iron ore can work it into one long sword in the next daily lot. The ordinary forge infusion gives the sword +6 damage on damaging hits against fungal targets. It occupies one regular special slot and carries the same base price as the ordinary long sword. The other slot and any project stock still follow their own rotation.

The counter can buy ore, and Cinderhold's existing iron request can supply it. A carrier booked for a quench still collects the agreed reagent. Held fire-moss, frost lichen and spark-root go first. When an agreed quench is still in transit, the smith keeps the ore. Without another usable unit, a later lot returns to its ordinary selection. A traveler can also keep the ore and choose which of their own weapons to infuse at a forge.

In matched Cinderhold play, Brinna paid six drams for the pump ore and made a 68-dram edged sword. Keeping the ore left an ordinary 68-dram special. Using it at the public forge gave the traveler's existing long sword the same edge. [Two shop lots, purchase and personal forge](Verification/MachineSystems/CinderholdWorkedOre20261213/README.md)

## Fire-moss for the smith’s next lot

Weaponsmiths can now use delivered fire-moss from their own stock. One
tradeable unit and the shop's dry knotflax chaff temper one ordinary long sword
in the next daily consignment. The blade occupies one of the two regular
special slots. The other special, staple floors and any project stock
keep their existing rules. The standard fire brew and weapon quench
give the blade a chance to burn a target and the ordinary temper wear.

Selling moss fills the smith's shelf immediately. The special changes at
the next normal rotation. The smith can make one flame-quenched special
per eligible lot while the physical moss lasts. A rejected consignment
uses no moss. The current lot and unused material persist through
Continue. The trade screen shows whether moss is on hand for the next
lot. Hand sales and Cinderhold’s paid local pickups both supply the
same workshop stock.

## A finite field source near the workshop

The first local supply site is a patch on the warm stone at the far end
of Cinderhold’s workshop yard. The workshop notice points to it. Gathering
uses the ordinary harvest action and supplies three fire-moss at once.
The patch is exhausted after gathering. Ordinary visits and Continue do
not replace it. Only newly generated Cinderhold yards receive this patch.
Other tradeable fire-moss remains useful to the same workshop.

Three units support three separate daily lots if the smith keeps them.
The player can instead save some for kindling or alchemy or stage the
batch in a camp box. The yard has a permanent public approach and does
not require a fitting, a road project or a new tool to gather from it.

## A paid pickup from a camp box

Newly generated Cinderhold pairs a workshop porter with Brinna. Put one
stack of up to three tradeable fire-moss from any source in an installed
camp box. Use Brinna's interaction menu to agree to the sale. The quote
names the box and its location, the normal hand-sale price, the walk,
and the fee Brinna pays the porter. The porter takes the exact stack.
The camp box and its other contents stay in place.

In Cinderhold, set a camp box on the marked grass just west of the
well square’s southwest corner. The noticeboard points it out while
Brinna and her workshop porter are available. The spot leaves the road
open and follows the ordinary checks for space, hazards and camp limits.
Hand sales to Brinna are available. Moving an installed box pauses its
existing daily agreement. Stop it with Brinna and make a new one from
the new position.

The workers' usual local pathfinding governs both legs. A blocked
loading stance suspends pickup with the goods still in the box.
The seller can cancel before pickup. The box is free to move once the
porter leaves with the cargo. A death before delivery closes the sale
and surviving cargo remains recoverable. The porter earns their fee
at receipt. Collect your payment from Brinna after the delivery.
The workshop uses the same received stock that it uses after a hand sale.
One booking may be active at a time. A new one requires real stock and
funds after the last one clears.

### Daily pickups

With an eligible stack in the box, ask Brinna to schedule daily pickup.
The quote shows the exact box, the first Dawn, and the minimum sale
price per unit. The schedule can wait for stock, room at the workshop,
funds, or a clear path. It never sends more than one scheduled order for
missed days. A successful dispatch sets the next attempt for the following
Dawn. The ordinary manual sale and pickup remain available.

Each delivery still carries a real lot using the loaded area's turns.
The porter can travel up to 32 steps to collect it and search up to
64 steps for a clear return to the buyer. The return uses the same
footing and hazard checks as ordinary local freight. The fare uses
the full quoted walk. A carrier who cannot find a path waits with
the reserved lot or holds the cargo they already collected.
Sales from completed deliveries accumulate at the counter and can be
collected together. Taking that payment during a later trip leaves the
current cargo and its funding intact. Moving the box suspends collection
at the old placement. Stop or set a new schedule at the counter. Stopping
the schedule leaves any existing order in force. Longer routes and
off-area carriage are separate work.

## Earlier standard-stock work

User-requested extension now qualified in the Editor after independent source
and gameplay-evidence review with0remainingP1/P2. It extends the earlier
Cinderhold-only profile to every genuine WeaponsmithStock declaration. See the
[native and actual receipt](Verification/MachineSystems/WeaponMerchants20261123/README.md).
Current Mac7cpredates this extension and UI1fda; coherent new packaging follows.

Extend the same saved consignment rules to every genuine matching
WeaponsmithStock declaration. Weaponsmith and the authored town Smithy use that
table. Do not opt in general merchants, tinkers or quartermasters solely because
they sometimes carry a weapon. Preserve their existing services and supplies.

Dependable weapons: one dagger, short sword and spear. Dependable components:
one oak haft and leather binding. Cinderhold retains its two iron spikes for
the already qualified pump-repair alternative; regional/sold/ordinary goods
stay intact. The two saved special slots cycle the nine other original optional
goods: split-haft token, mace, hatchet, long sword, battleaxe, warhammer, steel
blade, serrated edge and stun grenade. No new prices, reward, route, one-off
relic, Part or save field. Use the existing1200-tick consignment window and
strictly greater-than300-tick staple top-up, custody and callback guards.

Migration needs an explicit rule: a saved short sword or spear special stays
the exact same current offer until normal rotation. At rotation, retain any
now-core physical good as ordinary stock while replacing special membership.
Never withdraw/recreate that unit. Counting it toward the floor and then
retiring it would stall reconciliation or manufacture duplicates. Qualify both
clocks due, staple-only and special-only, modified/escaped promoted goods and
save/reload. Keep the existing profile ID so old state remains compatible.

Independent bounded critique and final source/gameplay-evidence review accept
this scope. Native220total/219pass/0fail/1Explicit utilityskip/0CS includes49new
cases, full8fresh weapon fields and saved promotion counters. Actual Sill17366
shop11410sold17369for41drams,67to26; fresh11410kept bought/currentlot. Native
300tickboundary11710didnotrefill;310boundary11720supplied30418. Fullwindow12210
rotated to30427Token/30428Mace while old ordinary goods/player17369survived;
fresh12210retained exactlot/purse26/HP412. Provided strong fixture and read-only
scouting are disclosed. Legacy promoted-special migration is native-only. These
checks do not establish ordinary affordability/discovery, packaged play, routes
or the full machine program.

This supports the user's broader aim: familiar equipment and unusual finds
should suggest more useful things to attempt throughout the world. Stock
variety alone does not implement those interactions. All12 complete-machine
gates and the original failed full regression remain open.
