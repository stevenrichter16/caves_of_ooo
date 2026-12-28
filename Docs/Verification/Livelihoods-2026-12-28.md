# Livelihoods · nine ways to begin

[Game revision 2b67a4fa7](https://github.com/stevenrichter16/caves_of_ooo/commit/2b67a4fa702889ad13a2f6949a583e5ab079d90d) follows [Bindery](Bindery-2026-12-28.md). The two additions give a player a reason to compare places and to invest in a place. Both play by the usual rules. Any start can trade, grow crops, learn skills, fight or change direction.

## Review of the seven existing starts

The old menu led with combat, suggested an early purchase and omitted the supplies common to everybody. The revised [starting choices](../../Assets/Resources/Content/Data/Builds/StartingBuilds.json) ask one short question apiece. A question on the card is a hint. Treat it as prior exposure when interpreting later play.

| Key | Start | Decision and change |
| --- | --- | --- |
| 1 | Duelist | A counter after a miss is a chance. The card asks about timing Shank against Flurry. A leather offcut gives the dagger another job. |
| 2 | Breaker | Slam makes the space behind a target matter. The old warning overlooked adjacent crowd control. Two lengths of timber can go into a tool, a repair or a sale. |
| 3 | Stormcaller | The card asks what else Kindle can heat. One mushroom gives a way to try. The elemental combination is left open. |
| 4 | Bombardier | The card asks who else might be caught in a splash. Gas can hurt bystanders. The fixed grenade price went away because prices vary. The original supplies and skills remain. |
| 5 | Warden | The card distinguishes a single guarded hit from ranged attacks. Following through can cost a position. A coil of cord gives another reason to examine broken equipment. |
| 6 | Hurler | Aiming takes time and retrieving a blade means reaching where it landed. All three throwing daggers and the equipped backup stay. |
| 7 | Classic | The original six spells invite an experiment with order. The legacy fallback and gear stay intact. |

## Two ways to make a living

* **8 · Merchant.** Two units of pale-salt, a field satchel and a dagger. [Salt value](../../Assets/Scripts/Gameplay/Economy/RegionalValue.cs) varies with distance from the flats. Ego 22 helps with prices. Persuasion, Recruit and Dismiss let the player seek company on the road. A recruit can refuse. The Merchant has low dodge and no special shop discount, guaranteed buyer or assigned route.
* **9 · Grower.** A hatchet, wooden hoe, empty waterskin and knotflax seed. A bed takes work. The player can choose between food and fiber, commit to a plot or move on. Drying Breeze and Calm are active. Hydromancy opens further study. The watering grimoire still needs reading. No extra irrigated plot or automatic harvest is granted.

All nine have 70 points across four attributes. Each receives 50 drams, two healing tonics and two dried meat. The common seed supply, watering grimoire and recipe book now appear on the [selection screen](../../Assets/Scripts/Presentation/UI/StartingBuildMenuUI.cs). The separate native opening check now expects the recipe book the game already supplies. The shared supplies come from the player blueprint and game startup. Choosing a start does not grant a second copy.

In the main picker a click selects a preview. Click Begin or press Enter to confirm. Numbers 1–9 jump, arrows browse and the controller uses the D-pad and A. The alternate character-grid renderer retains its hover and click controls. The old seven positions and saved identities are unchanged.

## Self-review and verification

* A historical guard assumed Persuasion was prohibitively expensive. [Current rules](../../Assets/Resources/Content/Data/Skills/Persuasion.json) charge one point for the tree, one for Recruit and zero for Dismiss. The new test pins those costs. The other starts still earn the tree.
* Giving the Bombardier Focused Splash immediately broke eight purchase comparisons by supplying the very upgrade being compared. It also removed the choice to invest in a narrower throw. I withdrew that change and preserved the comparison conditions.
* The [new-game tests](../../Assets/Tests/EditMode/Gameplay/Bootstrap/StartingBuildTests.cs) use controlled situations. A Grower tilled a visible adjacent grass tile, planted the supplied knotflax seed through its inventory action and left a knotflax crop. A Merchant compared offers for the same two units of salt from traders placed at different map distances from the flats. The inland offer was higher. I placed the character beside that buyer and gave the buyer a sufficient purse. The sale moved both units and settled both purses at the quoted price. This check does not measure route access or the likelihood of finding buyers.
* All 403 distinct selected cases passed across two overlapping Unity Edit Mode runs. In the broad run, 402 passed and one outdated test in the isolated copy still expected the experimental fourth Bombardier skill. The packaged project had the intended three. I refreshed the test files from Git and verified all 64 game and test files touched across both releases. All 377 cases in the refreshed run passed, including that Bombardier check, 372 other overlapping cases, three crafting checks and a private rendering check. The broad run supplied the other 30 throwing comparisons. I rendered all nine cards twice and checked the layout, inventory counts, controls and final selection screen. All nine starts passed [save and load](../../Assets/Tests/EditMode/Gameplay/Bootstrap/StartingBuildAdversarialTests.cs) with their selected ID, attributes, inventory, drams, skills, primary weapon and hotbar order.
* I checked 28,166 files against the game revision before exporting a separate Apple silicon and Intel Mac application. Its signature verified. The build kept the same three compiler warnings and skipped symbol upload. I checked the rendered picker and closed the application before choosing a character. The same thread and graphics buffer cleanup warnings as Bindery appeared on exit. Both builds have independent save locations.

## How to interpret the next observation

For trade, separate seeing a quote, comparing the same cargo, acting on a difference and applying the idea to another good. An unsold load can be a sensible decision. For fieldwork, separate seeing a tool, choosing a bed, getting a crop and using the harvest in a different activity. Comparing a later wet bed with a dry one can be more informative than repeating the first action.

No blind play resumed. These controlled checks cannot establish that an unaided player will recognize an opportunity or that the starts are equally strong. A player following a question from the card has received a cue. Capture what they go on to try independently before drawing conclusions about transfer.
