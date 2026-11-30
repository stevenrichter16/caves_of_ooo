# A walking estimate for the Gleaners’ porter

The loading marker estimates the clear walk when the porter’s loaded pace
changes the expected time. It uses the scheduler’s existing Speed and the
same item carry modifiers that apply at pickup. The route remains the
shortest clear local walk. The quote keeps the step count, carrying limits,
and payment terms visible. The estimate covers walking at the current pace.
Pickup, handover and interruptions take their own time.

## Matched delivery replay

Both private GameBootstrap runs started from the same pre-booking backup
of the earned Gleaners’ clay delivery at tick 1020. Each received one
authored pair of ironshod boots. The traveler gave them to the actual
porter through Interact in the fitted run. The other traveler spent the
same action waiting. The boots added two armor and changed the porter’s
Speed from 100 to 95. No terrain, cargo or destination was supplied.

Both quotes offered the same 25 steps for seven drams. The addition in
the outfitted quote was about 27 walking turns. Both bookings picked up
the original box by 1040, started walking on the same step and ultimately
placed that box and original clay in the same shelf. The control delivery
settled at 1300 and the fitted delivery at 1310. The player paid seven
drams in both cases, with the porter at 28 HP. Fresh Continue in the
fitted run preserved the boots, box, clay, position and movement energy
while the order was in transit.

[Boots offer](01-fitting-boots.png) · [Control quote](02-control-quote.png) · [Fitted quote](03-fitted-quote.png) · [Fresh Continue](04-fitted-fresh-continue.png) · [View from the loading post after delivery](05-fitted-delivery.png)

## Checks

The prior source failed the two new tests. The existing payment-text
control passed. The candidate passed 197 focused order, carrying, outfit,
shipment and Peat Works checks. The same carry rule was checked with a
supplied test-only box handling penalty. Normal quick saves and unrelated
tracked files matched their starting contents. This slice was verified
in Unity Editor on Apple M5. The last standalone package predates it.

[Observations](observations.json) · [Prior source comparison](red-final.xml.gz) · [Order and carry checks](green.xml.gz) · [Shipment and Peat Works checks](adjacent.xml.gz)
