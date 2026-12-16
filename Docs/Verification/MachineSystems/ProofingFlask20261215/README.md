# Choose a flask for heat-proofing

At two steam vents, the traveler has an ember-fruit and an empty flask marked Garden water. How can they make a coat for the crossing without filling the bottle they set aside for the condenser?

The condenser already showed the marks. Pressing fruit offered ten identical choices. Automatically filling a flask would hide a decision that matters here. The pack now uses the water menu’s names, marks and numbering. Recipes pairs the ingredient with the flask when there is a choice. One eligible flask needs no number. Numbers distinguish matching options in that menu and can change as the pack changes.

![Before, ten empty flasks offered the same choice.](1-same-names.png)
![Press one ember-fruit into the cyan flask and keep Garden water free.](2-marked.png)
![Recipes shows the ingredient and the flask together. The right panel shows the cost.](3-recipe.png)
![The condenser can still fill Garden water. It leaves the heat-proofing alone.](4-water.png)
![Use the coat on the leather cap while wearing it.](5-coat.png)

## What happened in play

* From the same Workshop save at (15,15) in Overworld.10.11.0, eight ember-fruits and fourteen flasks included ten empties. Back kept tick 3630, 343/400 HP, all eight fruits, all flask levels and both vent supplies. The list now showed eight numbered plain flasks and two marked ones.
* Choosing Cyan mark spent one fruit at tick 3640. Only flask 2735 gained a coat. After Continue, the condenser offered Garden water and excluded the coat. Catching one water at 3650 filled flask 2734 to 1/12 and left vent 2105 at 3/4. Vent 2106 stayed untouched.
* After another Continue the cyan flask offered a top-up from 1 to 2. Garden water no longer appeared as a compatible receiver. Back left both bottles alone. On a separate branch from 3630, deliberately choosing Garden water put the coat there. A label never reserves a bottle by force.
* On the book branch, reading the God Recipe Book had brought the clock to 3640. Picking heat-proofing with ember-fruit and Cyan mark in Recipes spent one of eight at 3650. The same flask received one coat. Recipes stayed open on its 1 to 2 preview.
* On the water branch, the worn leather cap offered +35 heat resistance for 100 worn turns. Applying the coat emptied the cyan flask at 3660. A new Continue kept the same cap with all 100 turns, the empty cyan flask, Garden water at 1/12, seven fruits and 3/4 supply at the used vent.

## Checks and limits

The first test run had two expected failures and nine passing controls. Two more tests caught the missing ingredient or element in narrower recipe lists. A further test caught a mismatch when the same label appeared on empty and partly filled flasks. An occupied bottle ahead of two empty ones made the second empty bottle appear as #3 in Recipes. Both menus now use the same number. All 788 focused EditMode tests passed on the final code.

Checks covered all 15 combinations of ingredient and element from the loaded data, including ingredients with two uses, and the liquid flask, clay flask, tonic flask, writing ink vial and greybladder cup when emptied. They included text and color marks, repeated labels, equal fills, a partly full bottle, a single eligible bottle and stale choices. A waterskin or flask of water cannot receive a coat. Very long labels may still shorten in the list. The selected recipe shows the full destination. A large pack still produces many recipe rows.

Private GameBootstrap Mac player on Apple M5, Unity 6000.3.4f1, using keyboard controls and a supplied Workshop loadout. These trials check choices and results, not natural acquisition or how much damage the coat prevents. No change to save data, recipe discovery or liquid compatibility. No whole-suite run, hardware benchmark or new public build.

A separate Continue and resave on an isolated traveler copy matched tick 24337, position (73,8) in Overworld.16.2.0, 11/43 HP, 705 drams, 32 carried entries and three tracked temper effects. All four original save hashes matched. Private build succeeded with four warnings. See gallery sheet 84 and the release test results, play logs and save comparison in ~/coo-verification/runs/ProofingFlask20261215. The earlier play is in the adjacent UnderfootFire20261215 folder under press-prior.

The choice mattered because the second action needed an empty bottle. When one item feeds another action, check the name and remaining capacity at both ends.

Independent design, source and recorded play reviews found no remaining blocker. The compact pack text remains small. The 100-turn expiry and pause while unworn were outside this check.
