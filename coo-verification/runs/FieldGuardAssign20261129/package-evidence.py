from pathlib import Path
import hashlib
import json
import shutil
import xml.etree.ElementTree as ET

run = Path(__file__).resolve().parent
outer = run.parent.parent
repo = Path('/Users/steven/caves-of-ooo')
clone = outer/'clone4'
dest = repo/'Docs/Verification/MachineSystems/FieldGuardAssign20261129'

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def receipt(name):
    path = run/f'{name}.json'
    data = json.loads(path.read_text())['data']['result']
    if isinstance(data, dict):
        data.pop('log', None)
    return {'record': data, 'sha256': digest(path)}

start = receipt('before-wood-purchase')
payment = receipt('paid-for-timber')
crafted = receipt('guard-crafted')
frame = next(row for row in crafted['record']['pack'] if row['BlueprintName'] == 'CampGuard')
enrolled = receipt('guard-assigned')
reload = receipt('assigned-after-continue')
assert enrolled == reload
assert start['record']['drams'] == 15 and payment['record']['drams'] == 5
assert frame['count'] == 1 and frame['weight'] == 3
assert crafted['record']['tick'] == payment['record']['tick'] + 10
assert not enrolled['record']['attackPending'] and not enrolled['record']['attackResolved']
assert enrolled['record']['guard'][0]['ID'] == frame['ID']
assert enrolled['record']['guard'][0]['assigned'] == enrolled['record']['box']['ID'] == '71584'
assert set(c['Direction'] for c in enrolled['record']['lanes'] if c['Strength'] == 6) == {'west','southwest','northwest'}

tests={}
for label, name in [('red','field-guard-enrollment-red-20261129'), ('final','field-guard-enrollment-final-20261129'), ('unchangedStill','field-guard-still-baseline-20261129')]:
    path = outer/'results'/f'{name}.xml'
    xml = ET.parse(path).getroot()
    tests[label] = {'file':path.name,'sha256':digest(path),**{key:int(xml.attrib[key]) for key in ('total','passed','failed','skipped','inconclusive')}}
    tests[label]['failures'] = [{'name':row.get('fullname'),'message':row.findtext('failure/message')} for row in xml.iter('test-case') if row.get('result')=='Failed']
    if label == 'final':
        tests[label]['guardCases'] = [row.attrib['name'] for row in xml.iter('test-case') if row.attrib['classname']=='CavesOfOoo.Tests.FieldSiteAssignmentTests' and row.attrib['result']=='Passed']
        tests[label]['ignored'] = [row.attrib['name'] for row in xml.iter('test-case') if 'Skipped' in row.attrib['result']]
assert tests['red']['failed']==5 and tests['final']['passed']==290 and len(tests['final']['guardCases'])==11
assert tests['final']['failures']==tests['unchangedStill']['failures']

archives={}
for label in ('GuardMade','GuardAssigned','GuardMoved'):
    path=run/'archives'/label/'receipt.json'
    if label=='GuardMoved' and not path.is_file(): continue
    data=json.loads(path.read_text())
    assert all(digest(Path(data['archive'])/name)==sha for name,sha in data['files'].items())
    archives[label]={'files':data['files'],'receiptSha256':digest(path)}

images={}
for name in ('01-timber-barter.png','02-camp-guard-recipe.png','03-set-down-guard.png','04-assigned-coverage.png','05-reassigned-south.png'):
    source=run/'screens'/name
    if name.startswith('05-') and 'GuardMoved' not in archives: continue
    target=dest/name
    shutil.copyfile(source,target)
    images[name]=digest(target)

source_paths=(
    'Assets/Resources/Content/Blueprints/Objects.json', 'Assets/Resources/Content/Data/PackableFixtures.json',
    'Assets/Scripts/Gameplay/Installations/FieldSiteAssignments.cs', 'Assets/Scripts/Gameplay/Installations/FieldSitePart.cs',
    'Assets/Scripts/Gameplay/Installations/HeldFixtureActions.cs', 'Assets/Scripts/Gameplay/Installations/PackableFixtures.cs',
    'Assets/Scripts/Gameplay/Preparation/PreparationRecipePart.cs',
    'Assets/Tests/EditMode/Gameplay/Combat/FieldSiteAssignmentTests.cs', 'Assets/Tests/EditMode/Gameplay/World/HeldFixtureActionTests.cs',
)
hashes={str(name):digest(repo/name) for name in source_paths}
assert all(digest(clone/name)==sha for name,sha in hashes.items())
guard=json.loads((run/'guard-after.json').read_text())
assert guard['quick']=={'count':880,'changed':[]} and guard['tracked']=={'count':87,'changed':[]}

evidence={
    'date':'2026-11-28 America/Chicago','baseline':'321c8f592','build':'c216af284','engine':'Unity 6000.3.4f1 on Apple Silicon','seed':65,
    'beforePurchase':start,'tradeOffer':receipt('timber-barter-confirmation'),'paid':payment,'recipe':receipt('guard-recipe'),'crafted':crafted,
    'setDown':receipt('guard-installed'),'assignment':enrolled,'freshContinue':{'matches':'assignment','sha256':reload['sha256']},
    'nativeReader':receipt('continued-examine'),'testRuns':tests,'archives':archives,'screens':images,'sources':hashes,
    'editorRestored':json.loads((run/'final-environment.json').read_text()),'retainedFiles':guard,
    'preferences':json.loads((run/'preference-restoration.json').read_text()),
}
for name in ('before-real-guard-move','guard-moved-inactive','guard-reassigned'):
    if (run/f'{name}.json').is_file(): evidence[name]=receipt(name)
end = json.loads((run/'final-wildlife-interruption.json').read_text())['data']['result']
evidence['wildlifeInterruption'] = {'hp': end['hp'], 'tick': end['tick'],
    'observed': [s for s in end['log'] if 'hits you' in s or 'killed by' in s],
    'sha256': digest(run/'final-wildlife-interruption.json')}
(dest/'observations.json').write_text(json.dumps(evidence,indent=2)+'\n')
