from note import *
assert len(records('final'))==656 and set(records('final').values())=={'Passed'}
assert (p/'heat-save-compatibility.json').is_file()
assert set(k for k,v in records('heat').items() if v=='Failed') <= set(records('final'))
record(['vent','full','short','continued','oil'],'''# Does this timber buy more firelight?

## Start with the ground

The Workshop offered a free unlit campfire on a steam vent. Would that cost the traveler their water source? Starting at (15,15) at 3630, I built south on steam in one branch and east on grass in another. The tray to the north occupied its tile and offered no build. The new fire on either surface started empty. Stoking at 3650 spent three timber and one strike, leaving 29.5/30 and an estimated 59 turns in both. Through the fire's C menu I drew one water into Garden water. Moving west still gave access. Continue at 3660 kept the south fire, 29 fuel, a 3/4 supply and the filled flask. I left placement alone. This shows coexistence, not safety on every surface.

## What the traveler can decide

The older prompt offered up to ten fuel when only half a unit fit. It spent one timber, left the same 29.5 after that turn's burn and told me to light the fire that was already burning. I expected to wait for ten units of space. Play changed that recommendation.

* At 3650 the new prompt shows +0.5 fuel and 9.5 lost. I could still feed. Back kept both stacks and time. A confirmation took one timber from 2267, left 2287 alone and reported the actual credit.
* Nineteen ordinary waits brought the fire to 20/30 at 3840. Adding the full ten and waiting both gave **39 estimated turns** at 3850, with 29.5 and 19.5 fuel respectively. The flame was cooling. By 4240 the early payment had left ten fuel in reserve while the other branch had none. The already hot coals had reached zero estimated turns but were still above cooking heat. I waited once more for the actual relight action. The flint spent one strike, yielding 9.5 fuel and about 19 turns at 4260.
* From that second lighting, the menu forecast about **20 extra turns**. Feeding and waiting gave 19 versus 9 fuel and 38 versus 18 estimated turns at 4270. Fresh Continue preserved the fed result. This is a matched comparison of the reader, not a timed burn to extinction. Heat changes, cooking and weather can change the outcome. No rest or healing benefit measured.

Preview the capped amount and lost fraction on ordinary timber, full loads, stoking and boxed timber. Fired coals no longer ask for a flame and residual heat does not quote a strike. For timber, combustible ingredients and liquid oil, compare the same passive cooling calculation with and without the added fuel. No simulation is advanced. Unlit, capped, indefinite and unknown horizons get no numerical comparison. Ordinary timber still recalculates at activation. No new retained-price guarantee.

## Lamp oil had lost its fuel action

At Sill I loaded the [earned ward oil branch](../WardOil20261214/README.md) and built on grass north of (39,11). Two packaged lamp oils showed Unavailable, despite the existing fuel guide and a separate working pour from tonic flask 7165. The new recipe permission on lamp oil was absent from the fire's list of accepted Parts. Admit exactly the sealed recipe permission. It adds no contents, heat or yield. Keep restrictions on stateful payloads, unstable mixtures and changed inventory. No broad exception for unknown Parts.

From 27767, Back was free. Using the package left one original lamp oil, all four liquid measures and 15 fuel at 27777. The alternate pour took three of four measures, left two packages and added three fuel. Both were cold. Continue preserved the first payment. Fire-moss, pale-salt, timber and ward oil were untouched.

## Scope

Private Mac GameBootstrap, Unity 6000.3.4f1 on Apple M5. The Workshop had supplied equipment and health. Sill reused the earned supplies. Timber tests cover FieldCampfire, CampHearth and SpreadCookingCoals with ordinary Campfire excluded. The five authored combustible reagents cover pitchpod resin, dry knotflax chaff, dried peat brick, lamp oil and the excluded volatile blastcap spore. Measured oil retains whole-unit payment. Permanent cooking sources gain no fuel action.

Nine red cases and three controls. The first 593/594 run exposed the lamp oil issue, repeated on the unchanged parent at 64/65. The second red run failed 11 of 24. The first 649/656 forecast pass used seven test cases with an uninstalled kit instead of an active fire. Corrected the fixtures and reran all 656 focused tests. Independent design, source and recorded-play reviews. Continued a separate copy of the current traveler's save at 24337, with the same compared location, HP, money, 32 pack entries and tracked effects. Four production hashes matched. No complete regression, public build, performance or Deck claim.

The useful question proved to be how long this flame lasts, not how much room the fire has. Keep the option of storing fuel early for a second lighting. Recheck if feeding ever adds heat as well as fuel.''',
'**December 15 • What a timber buys.** The steam vent and fire coexist. Adding ten fuel gave no extra time before cooling, then an estimated 20 extra turns after relighting. Packaged lamp oil again supplied 15 fuel while three liquid measures supplied three. All 656 final focused checks passed. Private Mac only.',
'**December 15 • Fire and reserve fuel.** Compare current and proposed fuel at the same temperature with the existing bounded clock. A recipe-only permission cannot disqualify a stable combustible ingredient. Preserve thermal state, partial loss and separate liquid custody.',
'**Fuel choice in the field.** Extra fuel can matter now or after relighting. Distinguish that from wasted capacity. C on a new fire over steam still reaches the shared catch.',
'Compare the selected timber, combustible reagent and liquid oil with C on a nearby fire. Preserve the selected stack even with two supplies and more than one fire.',
'Decide whether to feed a fire',
'The forecast now shows actual timber gain, overflow and estimated extra flame time where known. A new recipe had also made packaged lamp oil unusable at fires. Its 15 fuel action is restored.')
