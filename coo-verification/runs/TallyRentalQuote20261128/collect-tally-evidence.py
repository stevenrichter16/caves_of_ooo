from pathlib import Path
from xml.etree import ElementTree as E
import json, shutil
run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=repo/'Docs/Verification/MachineSystems/TallyRentalQuote20261128'

def receipt(name):
    return json.loads((run/(name+'.json')).read_text())['data']['result']
def summary(name):
    test=E.parse(run/name).getroot()
    return {**{k:int(test.get(k)) for k in ('total','passed','failed','skipped')},
            'failedCases':[n.get('name') for n in test.iter('test-case') if n.get('result')=='Failed']}

names=('baseline-wallet','baseline-rented','baseline-returned','baseline-rack-rows','baseline-return-row',
       'quote-before','initial-rack-quote','after-short-refusal','short-refusal-rows','quote-rented','rented-stock-row',
       'fresh-loan','return-quote-row','quote-returned','fresh-return','fresh-restocked-row','fresh-read-no-turn','quote-final-editor')
live={name:receipt(name) for name in names}
assert live['quote-before']==live['after-short-refusal']==live['baseline-wallet']
assert live['quote-rented']==live['fresh-loan']==live['baseline-rented']
assert live['quote-returned']==live['fresh-return']==live['fresh-read-no-turn']==live['baseline-returned']
assert live['quote-rented']['loans'][0]['id']=='22542' and live['quote-returned']['ink']==39
assert live['initial-rack-quote']['text'].startswith('You have 50 Ink.')
assert live['return-quote-row']['text'].startswith('You have 28 Ink.')
assert live['fresh-restocked-row']['text'].startswith('You have 39 Ink.')
assert not live['quote-final-editor']['playing'] and live['quote-final-editor']['saveRoot'] is None
tests={'originalBehavior':summary('complete-red.xml'),'quoteCandidate':summary('final-native.xml')}
assert tests['originalBehavior']['failed']==10 and tests['quoteCandidate']['passed']==226 and tests['quoteCandidate']['failed']==0
guard=json.loads((run/'guard-after.json').read_text())
assert not any(x['changed'] for x in guard.values()),guard
prefs=json.loads((run.parents[0]/'SillCivilianAid20261128/preference-restoration.json').read_text())
assert all(prefs['initialPreferenceFileBytesMatch'].values()),prefs
save_records={name:json.loads((run/'archives'/name/'receipt.json').read_text())['files']
    for name in ('TallyRentalAdjacent','TallyOriginalRented','TallyQuotedRented','TallyQuotedReturned')}
data={'nativeTests':tests,'nativePlay':live,'privateCheckpoints':save_records,'preservation':guard,'preferenceRestoration':prefs}
(out/'observations.json').write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
for name in ('initial-rack-quote','rented-stock-row','return-quote-row','fresh-restocked-row'):
    shutil.copy2(run/'screens'/(name+'.png'),out/(name+'.png'))
print(tests,guard)
