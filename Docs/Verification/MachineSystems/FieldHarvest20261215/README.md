# Is the reedfrog worth carrying?

December 15, 2026 · Outdoor action audit · Peat bank

The traveler stood beside raw meat and a ten-pound reedfrog corpse. Both the ground and the pack offered **harvest**. Examine listed flesh and weight. Nothing told the player they might recover oil or lose the body for nothing.

## The choice

A first-time visitor can leave the remains, someone collecting oil can harvest on the spot, and a traveler ready to move on can take the body and decide later. We expected the player who wanted oil to skip a pickup once they could see the odds. If the forecast changes just from picking the body up, or checking it consumes a turn, the advice fails.

A new confirmation would slow down every harvest. An Examine-only warning is easy to miss on the one action that spends the source. Highlighting **harvest** now shows the material, quantity, any chance of failure and the cost to the remains. Examine also explains where anything too heavy goes. Both readers use the saved terms on that body without creating output, guessing from a species name or rolling the result.

[Ground action](ground.png) · [Examine](examine.png) · [Carried action](pack.png)

## What happened in play

On a private copy the traveler walked from (73,8) to (68,16). At tick 24427, **C → southwest → everything here → reedfrog corpse** selected body 71870. The two branches started at this same point. Both previews said there was an 80% chance of one or two frog oils and that the remains would be spent either way. Examine and Back kept the tick, position, body and oil unchanged.

| Choice | Result | New launch and Continue |
| --- | --- | --- |
| Harvest where it lay | One action, tick 24437. One new frog oil, 78577. | Same turn, position and oil. The body was gone. Raw meat remained. |
| Pick up, inspect, then harvest in the pack | Pickup moved 71870 into the pack at 24437. Harvest added two oils, 78577 and 78578, at 24447. | Both new oils remained. No second harvest. The meat was still on the bank. |

Original oil 74449, raw meat 71869 and the distant maw-toad body 78576 survived both branches. The extra oil in the second roll is **not** a pickup bonus. The only predictable difference was one turn and carrying ten pounds in between. Neither live attempt rolled a miss or overflowed the pack. A zero-chance native case checks that the attempt spends the remains and cannot be repeated.

## Coverage and limits

The tests resolve every creature blueprint with a corpse harvest product, create its remains via the death event and compare ground, pack and Examine. The current 21 sources yield nine kinds of goods.

| Product | Sources |
| --- | --- |
| Bog sap | CaveSlime |
| Raw meat | CaveBear, SandWurm, JungleApe, SunStriker |
| Ember-fruit | Glowmaw |
| Venom gland | Scorpion, GiantSpider, Viper, SariSnake, SpreadLatchcoil (inherited) |
| Bone | SkeletalSentry, CharredHusk |
| Glow-quartz | StoneGolem, ObsidianBrute, VaultSentinel |
| Mendleaf sprig | Mosshulk |
| Shambler spore-sac | SporeShambler, Shambler |
| Frog oil | Reedfrog, MawToad |

Only ordinary disclosed remains or the viewer's own carried body get this forecast. The tests cover past harvest values, bad products and ranges, absent viewer, another pack, missing tag, hidden cells and occupants, living targets, spent remains, containers and currency. Other types of harvesting retain their own rules. The reusable lesson is to put the irreversible cost at the moment of choice, and read it from the actual object.

- Independent design, source and recorded play reviews found no blocking issues. The pack hint is smaller than the ground hint and remains complete.
- Before the fix, 19 passed and two preview checks failed. All 374 focused EditMode tests passed on the final source. The earlier 74 checks overlap.
- The copied current traveler continued and saved again at tick 24337, 11/43 HP, 705 drams, 32 inventory entries and the same three effects on item 2075. All four production file hashes matched. No change to saved data or harvesting rules.
- Private GameBootstrap Mac player on Apple M5 using keyboard controls, Unity 6000.3.4f1. Four build warnings. The Editor logged thread cleanup messages on shutdown. No public package, full regression, performance benchmark or Deck test.
- Local evidence in `~/coo-verification/runs/FieldHarvest20261215`. See `pile.log`, `field.log` for the ground branch, `carried.log` for the completed pack branch, `release.xml` and `release-save-compatibility.json`. The first pack trial stopped at a check for a typographic dash. The pack uses a plain hyphen. Only the comparison in the private harness changed for the retry.
