# The way back out of a Grovelands lair

December 18 • Seed 65 • (1,0) • Isolated 1440 × 900 Mac player

At the foot of a stair the light tread is at the top. At the head of the stairs the opening recedes into a dark frame. Walk off either and the stairs are visible again. The ground below is a dark root mat, with no path painted from a surface map. Eight floor variants break up the diagonal repeats we saw on the first walk.

## Matched views

Before is above, after below. These are crops at normal play zoom.

[Return to the entrance](door.png) • [Both stairs in the lower chamber](steps.png) • [The bottom room](below.png) • [Walk across the room](walk.gif)

## Route and limits

- Used Continue on a private surface save from before the change at (44,12), tick 51700. Descended to (36,12), saved, came back up and stepped west. All five pairs of visible surveys matched, including the 233 opening records and 251 on stepping away.
- Also used Continue on an older underground save, tick 51710. Walked eight east, descended to the bottom, stepped away and returned, then climbed. Ended on the middle floor at (44,12), tick 51830, 41 HP. Both runs agreed on the 242 starting records and 197 in the bottom chamber. A moving shambler occupied a different tile on the middle floor. The chamber comparison shows the same stair locations.
- Presentation uses the live selected tile. Occlusion, hidden stairs, changed objects, legacy columns and unrelated locations are covered by tests. Only matching committed Grovelands lairs receive the underground material set. No change to stairs, generation, visibility or save data. No inference about unvisited named depths.
- Seven new checks failed on the previous renderer. The final selected Unity run passed 395 of 395. The first test draft also assumed the generic object portrait knew map visibility. Tests now distinguish the on-map decision from the fallback portrait.

## Paint cost

On the lower floor 216 idle frames gave zero terrain paints and zero fog uploads. Inventory return took one paint and no fog upload. Eight steps checked all 2,000 cells per step, averaging 143 tile writes against 1,649 before. Mean measured paint time rose from 1.49 to 2.32 ms. The descent had one fog upload and cost 7.46 ms against 1.27 in the old view. Different rendering modes limit that comparison. No overall speedup claimed. The existing ComputeBuffer disposal warning at player exit remains.

Private captures use stepOld, stepFinal, stepTunnel2, stepUnder and stepMedia under SoddenShale20261217. The clip joins actual steps at four frames per second. No normal saves or desktop builds were used for play.
