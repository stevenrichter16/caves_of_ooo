# The Gleaners’ steward waits for the agreed loading square

The 16-dram clay offer now names the square where the steward will load.
It quotes both legs before booking. The steward can take another walk
to the same square. If it is blocked, the clay and escrow stay reserved.
At pickup the steward checks their carry capacity and the loaded walk
back to the well before taking the box and making payment available.

## Ordinary play

This private GameBootstrap run continued the seed 65 Gleaners’ booked save
at tick 1070. The earlier trial had placed the steward, one-measure sale
box and finite account through the normal generation installer. The current
trial added no actors, materials, obstructions or currency to the saved world.

1. The old booking opened with no fixed loading square. The player
   cancelled it through the post. The steward recovered the 16-dram
   escrow and the same measure of fire clay stayed in box 7222.
2. The new offer named the square northwest of the post, (28,18),
   with 24 steps quoted in each direction. The player booked at tick 1080,
   then stepped onto the named square and waited. Examine reported the
   blocked loading spot. At 1150 the steward remained at (40,8), the clay
   was in its box, and all 16 drams were still in escrow.
3. Fresh Continue kept the same order and blocked square. A read-only path
   check found a 27-step walk to the alternate west side at (28,19).
   The steward still waited through three ordinary waits. The player stepped
   off the agreed square and the steward walked to it, reaching it at 1430.
4. The steward took the exact box and clay at 1440. The player collected the
   16 drams once at the post, moving from 43 to 59. The steward returned to
   (40,8) with the original box and clay by 1690. The public porter used
   its separate order and parcel throughout.
5. A second fresh Continue kept the paid delivery. The traveler walked to
   the well, received both original measures from the steward, and spent
   them to restore well 2689 at 2030. The box remained with the steward
   and the repaired well offered drinking water.

## Checks and scope

The previous runtime passed nine of eleven focused cases. It gathered the
box from another reachable square and its quote omitted the landing side.
The final candidate passed all 257 focused checks, including twelve buyer
cases. Cases cover a blocked landing with another approach available,
stale coordinates, a steward standing on the marker, older orders, escrow
and cancellation, exact cargo, and the ordinary loaded return. Independent
review checked the source, on-screen state, and archived custody.

Live play used Unity Editor 6000.3.4f1 on Apple M5. This verifies the existing
Gleaners’ sale and arrival rule. A buyer for a producing field machine still
needs a site, receiving use and an ordinary funded order.

- [Quote for the northwest square](01-exact-booking-quote.png)
- [Examine while standing on the square](02-loading-spot-occupied.png)
- [Payment after the exact pickup](03-payment-after-exact-pickup.png)
- [The working well](04-well-uses-the-paid-clay.png)
- [Exact observations and saved file checksums](observations.json)
