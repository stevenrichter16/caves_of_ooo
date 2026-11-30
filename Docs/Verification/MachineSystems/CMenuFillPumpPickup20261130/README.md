# C menu for vessels, pump outlets and pickups

Live offers share a row when more than one choice is available. The
submenu keeps the original action, exact target, preview and turn
cost. An only choice appears directly on the main menu.

| Location | Mac playtest |
| --- | --- |
| Sill well | Fill a vessel showed the empty flask and waterskin. Choosing the flask took one action, filled it to 12/12 and left the skin at 0/3. Draw water and Examine stayed available, and the remaining waterskin choice appeared directly. Fresh Continue kept the carried quantities and direct action. |
| Sodden Causeway intake | Pump liquid showed east, south and west. F1 showed the selected west stroke. Back restored its highlight, and confirming took one action. Pool `17249` went from 40 to 20. Outlet `18122` went from 20 to 40. The neighboring 60-unit pool and the brace's placement serial stayed the same. Fresh Continue matched. |
| Brinna's Cinderhold shop | Arrange pickup showed the one-off 2-dram fire-moss offer and the daily arrangement with its terms. Browsing and scheduling both kept tick 8350. The shop still had the offer and the daily schedule at dawn 8400 after Continue. Stop daily pickup and the lone one-off request appeared directly. The exact moss stayed in the box and both purses kept their balances. |

The Sill trial supplied an empty flask and waterskin and positioned the
traveler next to the original well on a private copy. The pump trial
continued the earlier ordinary installed-brace save. The buyer trial
reused the controlled recurring-pickup setup with the original fire-moss
lot. The buyer trial exercised scheduling and persisted the first due
time. It left dispatch and payment to the existing delivery trials.

The three new tests failed on the previous source. The first broader
run passed 268 of 278. The failing assertions were looking for grouped
actions on the main list. Updated tests open the groups, including the
previously grouped hearth fuel commands, and keep their original
cost, stale-action and refusal checks. All 278 passed on the final run.
Source and recorded play received independent review.

The signed universal Mac build used runtime `1269e5553` and finished
with zero errors and four warnings. Apple Silicon play used guarded
copies. The guard verified 866 normal save files, the source fixtures,
restored playtest preferences and the retained applications.

[Recorded states, test results and screenshot locations](observations.json)
