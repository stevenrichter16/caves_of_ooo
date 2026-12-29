from note import *
from hashlib import sha256
assert list(records('red').values()).count('Failed')==21
tests=records('resumed')
assert len(tests)==1094 and set(tests.values())=={'Passed'}
compat=json.loads((p/'last-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'proof-back-verified (2640' in (p/'play-proof.log').read_text()
assert 'brine-back-again (2640' in (p/'play-direct.log').read_text()
doc="""# How much water is left under the steam?

At a bed of hot ash, steam replaced the wet surface. One measure of water remained in a separate puddle. Previously a traveler had to open Fill to learn the amount. A traveler without a suitable vessel could miss it entirely.

C and Examine now show how much liquid the selected pool holds. Check that line before deciding whether to make room in a flask. Steam and other short-lived surface effects keep their own line. Ice or mixing can prevent drawing even when liquid remains. Reading costs no turn.

## Matched walks in the private Mac game

Used the supplied workshop from ScraperChoice20261215, standing at 47,6 in 10,11. The earlier C pours each spent one water and one action. Resumed both saved outcomes at tick 2630 from RopeAnchor20261215. The traveler, short distances and equipment were controlled.

| Action | What the player could see | What changed |
| --- | --- | --- |
| Inspect hot ash northeast | One measure of water and one turn of steam | Backing out of the flask left time, all eleven flask quantities and the puddle unchanged. |
| Fill from the pack | The preview quoted one water and zero left | Flask 2233 went from 1/12 to 2/12 at 2640. Fresh Continue kept the water. C and the flask offered no second draw. |
| Inspect plain grass west | One measure of water and a water coating | Cancel preserved the same starting quantities. C offered three choices. Selecting the empty flask put one water into 2232 at 2640 and removed the puddle. |
| Pour the full brine flask west | C and Examine showed four measures | Flask 2235 went from 4/12 to empty at 2630. After Continue the single compatible choice filled 2232 to 4/12 at 2640. A second Continue kept the transfer and bare grass. |

The first brine run stopped for the requested pause. The next check expected a grouped menu. C correctly offered a direct action for the single choice, which the completed run used. Neither interruption establishes a gameplay defect. The captures support choosing to recover the last drink even when steam covers the ground. They do not establish evaporation rates or long-term weather behavior.

## Shared rule and limits

Read the existing volume of one visible, adjacent or underfoot owner. The near edge of a broad pool reports its shared stock once. Never add the surrounding film or another pool. The draw point keeps drinks, oil seeps distinguish fuel from the film, and wells and trays keep their own readers. A thin contact film supplies no generic measures. A hidden, distant, stale or covered source supplies no new count. No liquid transfer, timing, save schema or reaction changed.

The native tests began with 21 expected failures and 32 controls passing. Eight later checks could not build Examine documents because the old test double replaced the authored puddle and the wide test pool lacked Examine. The tests now use the shipped puddle and an examinable wide fixture. The completed rerun passed all 1,094 focused Unity EditMode cases in 50.5 seconds on Apple M5. It covers the resolved pool blueprints, five vessel types across all 30 registered liquids, partial and final draws, visibility, special supplies, frozen and mixed water, and missing or unsuitable vessels. Only water and brine were exercised here in real private play.

Independent design, source and recorded gameplay reviews completed. The 1280 × 800 pack text is small. The private build succeeded with four warnings. On an isolated traveler copy, Continue and resave preserved tick 24337, position, 11/43 HP, money, 32 carried entries and the checked equipment effects. All four original save and backup hashes matched. No public build, full regression, Intel or Deck run.

Local evidence is in ~/coo-verification/runs/HaulRequirements20261215. See play-proof.log, play-resumed.log, play-direct.log, resumed.xml and last-save-compatibility.json. The before image comes from RopeAnchor20261215. The useful distinction for later readers is between what remains in the world and what the current equipment can take."""
plan="""## December 15 · Count the liquid beneath the steam

C and Examine now show the selected nearby pool's remaining liquid. At the workshop the same single measure could be reclaimed from hot ash through the pack or from grass through C. A separate four-measure brine pour and refill survived Continue. The focused rerun passed 1,094 cases. Private Mac and traveler-copy checks only. Public build stays at 88e44dbb4."""
design="""## December 15 · Read the pool separately from the surface

A visible pool reports its own finite amount even without a suitable flask. The C menu keeps vessel requirements separate. Examine and C distinguish the physical amount from frozen or mixed conditions. Steam can replace a surface coating without emptying the pool. Existing oil, well, draw point and tray units remain local to their sources. No machine or recipe requirements changed."""
mapnote="""## December 15 · Decide whether a return trip for liquid is worthwhile

Before collecting, read the nearby pool's remaining amount. The pack and C draw from the same stock. A visible film alone supplies no extra measures. Water under steam and brine on grass confirmed the distinction. No machine acceptance or route status changed."""
following="""At 72,7 in the field save from HaulRequirements20261215/field-walk-coffer, compare the stone coffer with the chest at 30,3. The chest has Open. The solid coffer describes a lid but only offers Haul. Check what the player can tell about storage, grip and strength on other heavy loads. A scorpion and a bandit interrupted the first move. Do not count it as successful displacement."""
head='December 15 · How much is left in a puddle?'
quick="""A single wet square can have both a physical supply and a short-lived surface. Look before opening Fill. Hot ash held one retrievable measure during steam. A separate brine puddle held four and stayed gone after the final draw and Continue."""
record(['01-before','02-ash','03-return','04-brine'],doc,plan,design,mapnote,following,head,quick)
