import hashlib
import json
from pathlib import Path
import shutil
import xml.etree.ElementTree as Xml

run = Path(__file__).resolve().parent
root = Path('/Users/steven/caves-of-ooo')
docs = root / 'Docs'
relative = 'Verification/MachineSystems/DialogueLedgerPopup20261128'
destination = docs / relative
screens = ('01-original-rack','02-modern-greeting','03-modern-rack','04-modern-highlight','05-trade-after-chat')

def read(name):
    return json.loads((run/f'{name}.json').read_text())['data']['result']

def test_result(name):
    path = run / f'{name}.xml'
    suite = Xml.parse(path).getroot()
    return {key:int(suite.get(key)) for key in ('total','passed','failed','skipped')} | {'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}

before = read('modern-tally-before')
after = read('modern-tally-after')
assert before == after and before['ink']==50
green = test_result('green')
red = test_result('red-complete')
assert red['failed']==7 and green['passed']==239
actual = ('original-greeting','original-rack','modern-greeting','modern-rack','modern-moved-highlight','trade-after-dialogue','closed-after-trade')
stages = dict((stage,read(stage)) for stage in actual)
assert all(stages[k]['open'] and stages[k]['portrait'] for k in ('modern-greeting','modern-rack','modern-moved-highlight'))
assert not stages['trade-after-dialogue']['chatCanvasActive'] and not stages['closed-after-trade']['ledger']
for stage in ('modern-greeting','modern-rack','modern-moved-highlight'):
    for label in stages[stage]['labels']:
        assert label['preferredWidth'] <= label['width']+1 and label['preferredHeight'] <= label['height']+1, label
guard = json.loads((run/'guard-after.json').read_text())
assert all(not v['changed'] for v in guard.values())
prefs = json.loads((run/'preference-restoration.json').read_text())
environment = read('final-environment')
assert not environment['playing'] and environment['saveRoot'] is None and not environment['ownedKeyboard']

destination.mkdir()
for name in screens:
    shutil.copy2(run/'screens'/f'{name}.png',destination/f'{name}.png')
clip=run/'conversation-popup-playtest.mp4'
assert clip.stat().st_size>10000
record = {'originalRevision':'9d8123aff691254b0a9d81f11315561109d23a44',
          'sevenPresentationCasesAgainstOriginal':red, 'focusedEditorTests':green,
          'earnedTally':before,'conversations':stages,'preservation':guard,'preferences':prefs,
          'editorAfterPlayback':environment,
          'video':{'path':str(clip),'sha256':hashlib.sha256(clip.read_bytes()).hexdigest(), 'capture': read('conversation-popup-playtest-video-receipt')}}
(destination/'observations.json').write_text(json.dumps(record,indent=2)+'\n')
(destination/'README.md').write_text("""# Conversation popup

The conversation card uses the inventory and trade colors and the
same proportional type. It gives the speaker, optional existing portrait,
faction and disposition their own header. Speech and response choices
have separate space. Each response shows its available shortcut, and
the important actions use plain labels and distinct colors.

The card measures and pages long speech. The visible reply window grows
or shrinks with wrapped choice height. Arrow keys, a controller and the
mouse wheel reach further replies. Clicking uses the same rows the card
draws. Full-screen trade opens through the usual conversation action.

## Actual play

The same earned Tally save opened Darret at tick 5480 before and after
the change. The new greeting shows the complete **Saccharine Concord**
name and lists Trade and Attack once each. The rack shows all three
prices and the longsword's 36-Ink shortfall. Moving the highlight,
opening Trade and closing it return control to the world. The
before and after receipts match for the rental stock, loans, Ink, HP and time.

[Old rack](01-original-rack.png) · [New greeting](02-modern-greeting.png) ·
[New rack](03-modern-rack.png) · [Moved highlight](04-modern-highlight.png) ·
[Trade opened from chat](05-trade-after-chat.png)

Seven new native presentation cases failed on the original. The final
focused run passed 239 tests, including long speech paging, pointer
scroll and selection, keyboard shortcuts and controller selection.
The report audit now reads actual Canvas speech and choice rows.
Independent review checked source, state transitions and the measured
view. The actual Tally route here was played in the Editor.

[Observed labels, preserved state and test totals](observations.json)
""")
continuation = docs/'MACHINE-SYSTEMS-EXECUTION-PLAN.md'
continuation.write_text(
    '**Conversation popup uses the inventory and trade style — November 28, 2026, America/Chicago.**\n'
    'The current dialogue renderer shows the existing speaker portrait, full\n'
    'faction name, measured speech and clearly separated replies. Ordinary\n'
    'Tally greeting, rack, highlighting, trade and return to the world\n'
    'kept 5480, 40 HP, 50 Ink and exact stock. Mouse, keyboard, controller\n'
    'and long-report checks passed in 239 focused tests.\n'
    f'[Before, after, and exact Tally dialogue]({relative}/README.md)\n\n'
    +continuation.read_text())
historic=docs/'GRAPHICS-G3-DIALOGUE-FOOTER.md'
prior=historic.read_text()
anchor='# Dialogue footer backing\n\n'
assert prior.startswith(anchor)
historic.write_text(anchor
    +'The ordinary game now opens the proportional conversation card.\n'
    +f'[Current design and verification]({relative}/README.md)\n\n'
    +prior[len(anchor):])
