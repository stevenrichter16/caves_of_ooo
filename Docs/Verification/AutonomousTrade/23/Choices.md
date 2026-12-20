# 23 · Loaded alternatives

Run `python3 -B Tools/TradeRouteStudy/survey_safety.py --phase 23`. [Recorded measurements](choices.jsonl) from [the isolated probe](../../../../Tools/TradeRouteStudy/SurveySafetyChoices.cs) use live eligibility, footing, extra item mass and hazard policies with both endpoints loaded ahead of inspection. The probe verifies the player’s world state stays unchanged. `index` 2 is Sill–Tally and 3 is Tally–Wellmeet. Crossing controls apply only to Sill.

| Seed | Sill’s first exit and steps with 2 lb | Opposite exit with same endpoints | Wellmeet merchant vs eligible quartermaster, 1 lb |
|---|---|---|---|
| 64 | West, 178 | East, 226 | 193 steps and six exposed vs 229 and zero |
| 1 | East, 175 | West, 223 | 278 and zero vs 273 and zero |
| 10 | East, 219 | West, 205 | 235 and eight vs 186 and zero |
| 16 | West, 170 | East, 226 | 204 and six vs 204 and six |
| 20 | No legal path | Hold | 174 and zero vs 225 and zero |
| 1729 | West, 179 | East, 219 | 229 and zero vs 226 and zero |

Denying the first exit left the opposite route. Closing both authorized exits left no departure. On seed 10 both Sill approaches include a shared exposed tile. Seed 16’s Wellmeet approaches share six. Flexible commercial booking holds for exposure. Any shared exposure count describes only these two candidates, never a claim about all possible paths.

The quartermaster had barter tender and at least one pale salt. Before agreeing on a buyer the approach can change. Pinning the accepted arrival prevented switching to a different desk on all seeds. This checks candidate eligibility, not an executed barter order.

[WalkComparison](../../../../Assets/Scripts/Gameplay/World/Travel/WalkComparison.cs) reads explicitly offered routes. [Trade service selection](../../../../Assets/Scripts/Gameplay/Economy/TradeServicePart.Roads.cs) needs an authorized alternate road with matching endpoints to use a second approach before departure. It does not materialize neighboring terrain, publish a report, change the price or discover a shortcut.
