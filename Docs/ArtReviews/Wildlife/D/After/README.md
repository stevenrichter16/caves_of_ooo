# Wildlife D · Gameplay on D5

[Original encounters](../Before/Field.mp4) · [D5 at recorded speed](Field.mp4) · [Synchronized comparison](../Comparison/Field/Aligned.mp4) · [D5 at quarter speed](Paid/Slow4x.mp4) · [At the mark](../Comparison/Field/Foot.png)

The three scenes show an eagle dive that hurts the traveler, a sidestep, and a Maw-Toad bite. These are real paid actions on `1c3007a6c` at normal zoom. The silent film contains all 468 submitted frames, with their Unity timestamps. The comparison places the original on the left, D5 on the right. Both views remain at 1280 × 800. The comparison uses the union of their clocks relative to the event. Each side holds its most recent submitted frame.

| Scene | Before | D5 | What to watch |
| --- | --- | --- | --- |
| Stay on the mark | 40 → 2 HP | 40 → 16 HP | The original left its tile after damage. D5 starts its approach about 392 ms before resolution, during the final warning. The foot reaches the hood on the Hurt frame. |
| Leave the mark | 40 → 40 HP | 40 → 40 HP | Both travelers step west. The new bird closes over bare ground at the right time. Its rear wing still brushes the escape side. |
| Enter the toad's reach | 40 → 36 HP | 40 → 38 HP | Watch the jaw close and the front hand reset. A direct bite, one strike, no bleed. |

Positions, input turns, world seed, marked cell and starting HP matched. NPC rolls are independent. Damage comparisons above describe individual events. In ten D5 runs holding the mark, four rolls missed, five hits killed the traveler and one left the traveler alive. The paired film uses that first surviving hit so both frames show a complete recovery. The [attempt log](../Checks/Rolls.csv) and [all ten trace files](../Checks/Rolls.zip) retain the full distribution.

- The first [occupied miss](Occupied/RealTime.mp4) is different from a sidestep. The attack actually ran, the traveler held position and the fist stopped high. The first [fatal hit](Fatal/RealTime.mp4) includes the camera change. No recovery is inferred from it.
- [Contact close-up](../Comparison/Field/Foot.png) · [Source indices](../Comparison/Field/Foot.csv) · [Full flight paths](FieldKeyframes.png) · [Detailed frames](Paid/Keyframes-2x.png)
- [Turn log](FieldTurns.csv) · [Strike rolls](Paid/Strikes.csv) · [Event receipts](FieldEvents.csv) · [Clocks](FieldTimeline.csv) · [Paired settings](../Comparison/Field/Matched.csv) · [Aligned sample indices](../Comparison/Field/Alignment.csv) · [Decoded frames](FieldRealTime-verified.json)
- [D4 release discrepancy](../Studies/Retirement.csv) · [D5 on the hit, occupied miss and dodge](../Checks/Retirement.csv). Each tested D5 action retired with its last visible pose. This is a timing check. The trailing wing still needs a spatial correction.

## Staged resolver

[Hits](Melee.mp4) · [West misses](Miss.mp4) · [All directions at quarter speed](../Comparison/Angles.mp4) · [Matched side actions](../Comparison/Compare.mp4) · [Frame sheet](Contact.png)

Staging put each animal next to the traveler. These clips exercise the game’s combat resolver, including the otherwise passive animals. They make no claim that all five attack unprovoked. For ordinary behavior, see the unforced controls in [the trace archive](Actions.zip). The real-time hit film has 920 samples and the west misses 460. Each has a [hit index](Melee.csv) or [miss index](Miss.csv).

- [Hits in all eight directions](../Comparison/Hit.png) · [Corresponding misses](../Comparison/Miss.png) · [Video index](../Comparison/Angles.csv) · [Contact sheet index](Contact.csv)
- [Action receipts](Directions.csv) include all 80 direction tests and three supplemental actions for the common toad. [Phase timings](../Checks/Cadence.csv) include one repeated capture. [Rim and cue estimate](../Checks/MissClearance.csv) measures the moving shapes before the final two settling drawings. Read the [timing caveat](../Checks/README.md) before interpreting a gap.
- [Native residents](Residents.png) · [Coordinates and submitted textures](Residents.txt) · [Same maps before and after](../Comparison/Residents.png)

The 5×, 4× and other detail enlargements in these review files use nearest-neighbor sampling. The actual game uses the existing native grid.
