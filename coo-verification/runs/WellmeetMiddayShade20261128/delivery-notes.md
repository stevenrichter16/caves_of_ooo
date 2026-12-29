# A wayfaring merchant uses an awning

November 28, 2026, America/Chicago. Unity 6000.3.4f1 on Apple M5.

The match used the same earned seed 65 Continue at tick 2930 in
Overworld.19.14.0. The recorded encounter already had a wayfaring merchant
at (44,16). The isolated copies received one authored CampAwning. The
merchant, inventory, clock, terrain and ordinary actors came from the
saved encounter. The player used normal movement, set-down and timed turns.

An idle, bareheaded wayfaring merchant considers reachable shade within two
steps at the Height of the day. It stays within four cells of its usual
post and takes one ordinary step at a time. The same worn head cover,
roof and installed shade used by the glare rule apply to the choice.
The move checks for unsafe cells, signed duties, existing goals and
opponents. Switching goals or adding a hazard during a movement callback
can prevent the step. The reader reports rest only while the actor is
standing in safe shade. Existing trade and conversation operate from the
current position.

Matching saved player and actor receipts restore the capability on active
load or return to an older supported save. They do not spawn a replacement
merchant, regenerate stock or create a saved path. Water and exposure
effects remain separate. The trial does not exercise movement back to a
home cell made hazardous after the player takes the awning up. That leg
uses the original home-return behavior.

The Wellmeet check found a bareheaded salt-master and two installed wells
during Height. The normal fixture placement rule excludes villages. This
trial chose a confirmed wilderness encounter and used ordinary set-down.
Tent-Right’s practical travel knowledge is background for this behavior.
The runtime does not give the traveler a new faction or a tolerance.
