import hashlib
import json
import shutil
from pathlib import Path
from xml.etree import ElementTree

run = Path(__file__).resolve().parent
repository = Path('/Users/steven/caves-of-ooo')
results = run.parents[1] / 'results'
evidence = repository / 'Docs/Verification/MachineSystems/SillHearthField20261127'


def read(path):
    return json.loads(path.read_text())


def receipt(name):
    return read(run / f'{name}.json')['data']['result']


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


relevant_ids = {'7132', '7187', '9872', '9886', '2144', '15178', '15283',
                'regional:65:cinderhold-iron:source'}
relevant_blueprints = {'CampHearth', 'SalvagedTimber', 'FireMoss', 'Emberwheat',
                       'ToastedEmberwheat', 'FireClay', 'ChoirIron', 'DriedMeat'}
log_fragments = ('you trade ', 'receive 50 drams', 'quest complete', 'you set camp',
                 'can\'t afford', 'gather the grain', 'camp hearth', 'toasted emberwheat',
                 'add fuel first', 'delivered: iron', 'salvaged timber')


def stage(name):
    live = receipt(name)
    output = {key: live[key] for key in ('zone', 'x', 'y', 'tick', 'hp', 'drams')}
    output['pack'] = [item for item in live['pack'] if item['BlueprintName'] in relevant_blueprints]
    output['targets'] = [
        {**item, 'stock': [stock for stock in item['stock'] if stock['BlueprintName'] in relevant_blueprints]}
        if item.get('stock') is not None else item
        for item in live.get('targets', []) if item['ID'] in relevant_ids
    ]
    output['actionMessages'] = [line for line in live.get('log', []) if any(fragment in line.lower() for fragment in log_fragments)]
    return output


def native_test(label):
    path = results / f'empty-hearth-cue-{label}-20261127.xml'
    root = ElementTree.parse(path).getroot()
    totals = {key: root.attrib[key] for key in ('total', 'passed', 'failed', 'skipped', 'inconclusive')}
    failures = []
    for test in root.findall('.//test-case[@result="Failed"]'):
        failures.append({'case': test.attrib['fullname'], 'message': test.findtext('failure/message')})
    return {'totals': totals, 'failures': failures, 'xmlSha256': sha256(path)}


names = ('sill-hearth-refusal', 'earned-four-clay', 'earned-two-iron', 'clay-seal-paid',
         'iron-job-paid', 'paid-timber', 'looted-exact-fire-moss', 'bought-the-exact-hearth',
         'earned-one-cooking-grain', 'set-down-paid-hearth', 'empty-hearth-free-refusal',
         'one-timber-in-owned-hearth', 'lit-the-owned-hearth', 'portable-toasted-grain',
         'packed-with-remaining-fuel', 'fresh-owned-packed-hearth')
quotes = ('owned-hearth-quote', 'earned-hearth-payment')
archive_names = ('AtSill', 'Quoted', 'EarnedClay', 'ClayPaid', 'IronPaid', 'PaidTimber',
                 'FuelAndKindling', 'PurchasedHearth', 'GrainCarried', 'LitOwnedHearth',
                 'CookedOnOwnedHearth', 'PackedAfterCooking')
archives = {}
for label in archive_names:
    record = read(run / 'archives' / label / 'receipt.json')
    folder = Path(record['archive'])
    files = {name: sha256(folder / name) for name in record['files']}
    assert files == record['files'], label
    meta = read(folder / 'Quick.json')
    archives[label] = {'tick': meta['Turn'], 'zone': meta['ActiveZoneID'], 'files': files}

payload = {'seed': 65, 'baseCommit': '6049809cbaef5d40bd9e3bfa8ef90ed4d2de21f7',
           'quotes': {name: {k: receipt(name)[k] for k in ('summary', 'drams')} for name in quotes},
           'stages': {('earned-one-choir-iron' if name == 'earned-two-iron' else name): stage(name) for name in names},
           'fuelHint': next(row for row in receipt('empty-owned-hearth-menu')['rows'] if row['DisabledCode'] == 'no_fuel' and row['Display'] == 'relight coals from flame'),
           'archives': archives, 'nativeTests': {label: native_test(label) for label in ('red', 'green')},
           'preservation': read(run / 'guard-after.json'),
           'editorState': receipt('earned-hearth-fresh-continue-environment'),
           'savedArchiveRoot': str(run / 'archives')}

# Keep the decision and counts for each vendor without including unrelated trade stock.
post_trade = next(item for item in receipt('bought-the-exact-hearth')['targets'] if item['ID'] == '9872')
payload['sellerAfterTrade'] = {'hearthInStock': any(item['ID'] == '9886' for item in post_trade['stock'])}
evidence.mkdir(parents=True, exist_ok=True)
for name in ('02-unaffordable-exact-hearth', '03-earned-hearth-purchase', '04-owned-hearth-fuel-hint', '05-meal-from-the-owned-hearth'):
    shutil.copyfile(run / 'screens' / f'{name}.png', evidence / f'{name}.png')
(evidence / 'observations.json').write_text(json.dumps(payload, indent=2, ensure_ascii=False) + '\n')
