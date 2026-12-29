from pathlib import Path
import hashlib,json,shutil
from xml.etree import ElementTree as E
run=Path(__file__).resolve().parent
docs=Path('/Users/steven/caves-of-ooo/Docs')
def result(name):
 return json.loads((run/(name+'.json')).read_text())['data']['result']
def count(name):
 root=E.parse(run/(name+'.xml')).getroot()
 return {k:int(root.get(k)) for k in ('passed','failed','skipped')}
final=count('final-exact')
red=count('old-menu')
assert final=={'passed':445,'failed':1,'skipped':0},final
exact=E.parse(run/'final-exact.xml').getroot()
failure=[(n.get('fullname'),n.findtext('failure/message').strip()) for n in exact.findall('.//test-case[@result="Failed"]')]
assert len(failure)==1 and failure[0][0].endswith('RegisteredMagic_EveryCastAndRetortHasValidArt')
assert 'Expected: 49' in failure[0][1] and 'But was:  51' in failure[0][1]
assert red=={'passed':0,'failed':6,'skipped':0}, red
keys=('continued','world-menu','gather-highlight','world-reader','world-menu-restored','quest-journal','faction-standing',
      'world-log','abilities','controls','spell-effects','pause','graphics','audio','after-pause','pickup-open','pickup-reader-open',
      'pickup-restored','pickup-closed')
screens={k:result(k) for k in keys}
assert screens['gather-highlight']['selected']==screens['world-menu-restored']['selected']=='GatherTray'
assert screens['continued']['tick']==screens['world-menu-restored']['tick']==3610
assert screens['pickup-open']['tick']==screens['pickup-restored']['tick']==3620
assert screens['pickup-closed']['tick']==3630
gather=result('gathered-from-new-menu')
assert gather['tick']==3620 and gather['hp']==343
assert any(x['BlueprintName']=='VentScale' and x['n']==1 for x in gather['loot'])
custody=result('pickup-restored-custody')
assert sorted(x['ID'] for x in custody['loot'] if x['BlueprintName'] in ('Scraper','CampSettlingTray'))==['2135','2144']
proof=docs/'Verification/MachineSystems/LegacyMenuPolish20261128'
proof.mkdir(exist_ok=False)
names=('01-world-actions.png','02-object-reader.png','03-abilities.png','04-graphics.png','05-pickup.png')
for n in names: shutil.copy2(run/'screens'/n,proof/n)
receipt={'native':final,'previousMenuOnly':red,'spellCatalogFailure':failure,'played':screens,'exactGather':{'tick':3620,'hp':343,'stock':gather['sources'],
          'loot':gather['loot']}, 'exactPickup':{'tick':custody['tick'],'loot':custody['loot']},
    'preservation':json.loads((run/'editor-preservation.json').read_text())}
(proof/'observations.json').write_text(json.dumps(receipt,indent=2)+'\n')
(proof/'README.md').write_text(f"""# Polished menus and popups

The existing World Actions, container picker, pickup, ability list,
quest journal, faction standings, world log, field notes and readers,
pause and its graphics/audio pages, starting build, spell effects,
throw picker, and attack confirmation use the same styled card.
The shared view lays out text, state, rows and key badges inside
the gameplay area. The menu controllers still own the choices, target
identities, ledgers, action authorization and timing.

The real settled catch was visible on the same original tray. The new
World Actions menu opened its field notes, restored the same Gather
selection on return and added one vent scale through ordinary input
at tick 3620. Browsing menus held at the current tick. I also dropped
the carried scraper and tray, opened Pickup, inspected one, and took
both with the normal one-turn operation at 3630. Cargo identities and
the exact vent catch remained observable in the native receipt.

Native {final['passed']} cases passed, including all 444 menu and action
checks. The adjacent spell-art catalog checks still report the registered
spell count difference (expect 49, see 51). The six new tests failed on the
old menu configuration and passed after the change. Coverage includes
native positioning, pointer and keyboard agreement, exact actions,
disabled rows and item choice behavior. Four older assertions used
outdated reflection arguments. Their fixtures now invoke the current
trade and visible-surface readers with their explicit parameters.
The native performance audits now read the painted key badge.

The Editor left Play Mode. All 880 normal Quick files and 87 unrelated
tracked files matched their pins. The spell settings trial wrote default
preferences on close. The original values were restored. One preference
file was serialized differently. With the final change, opening and
closing Spell effects without adjustment does not save preferences.

[New world actions](01-world-actions.png) · [Field notes](02-object-reader.png) ·
[Abilities](03-abilities.png) · [Graphics settings](04-graphics.png) ·
[Pickup](05-pickup.png) · [Live receipts and native counts](observations.json)
""")
execution=docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
execution.write_text(f"""**Remaining legacy menus use the shared styled card — November 28, 2026, America/Chicago.**
World Actions, pickers, readers, log, journal, factions, abilities, pause
settings, new build, spell effects and confirmations share the green
and gold presentation. Actual World Actions preserved the highlighted
Gather across a reader and paid one turn; ordinary Pickup restored exact
carried tools. {final['passed']} focused tests passed.
[Live menus and verification](Verification/MachineSystems/LegacyMenuPolish20261128/README.md)

"""+execution.read_text())
