from pathlib import Path
import hashlib,json,plistlib,subprocess,time
from xml.etree import ElementTree as E
r=Path(__file__).parent
dest=Path('/Users/steven/caves-of-ooo/Docs/Verification/MachineSystems/CartHarness20261128')
for name in ('paint-loose-harness','paint-trimmed-harness','final-editor'):
    assert (r/(name+'.json')).is_file()
def read(name):
    return json.loads((r/(name+'.json')).read_text())['data']['result']
loose,trim=read('paint-loose-harness'),read('paint-trimmed-harness')
assert loose['tile'] and trim['tile']==loose['tile'] and trim['color']!=loose['color'],(loose,trim)
assert not read('final-editor')['playing'] and read('final-editor')['saveRoot'] is None
test=E.parse(r/'final-cue.xml').getroot()
assert int(test.get('passed'))==252 and test.get('failed')=='0' and test.get('skipped')=='1',test.attrib
assert next(c for c in test.iter('test-case') if c.get('name')=='VisibleLooseHarnessTintsTheSameNativeCartArtUntilCut').get('result')=='Passed'
subprocess.run(['python3',str(r/'make-evidence.py')],check=True)
expected_file=Path('/Users/steven/coo-verification/builds/mac-a6534b3a2-20261128/unity.DefaultCompany.caves-of-ooo-initial.plist')
expected=plistlib.loads(expected_file.read_bytes())
domain='unity.DefaultCompany.caves-of-ooo'
current=plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))
changed=sorted(k for k in expected.keys()|current.keys() if expected.get(k)!=current.get(k))
assert set(changed)<={'PT_Run','unity.player_session_count','unity.player_sessionid','unity_connect.session_id','unity_connect.mega_session_id'},changed
if 'PT_Run' in changed:
    stamp=json.loads(current['PT_Run'])['Date']
    assert 1795859000000<stamp<int(time.time()*1000)+1000,stamp
if changed:
    subprocess.run(['defaults','import',domain,str(expected_file)],check=True)
assert plistlib.loads(subprocess.check_output(['defaults','export',domain,'-']))==expected
packaged=Path('/Users/steven/coo-verification/builds/mac-a6534b3a2-20261128')
previous=json.loads((packaged/'player-plist-before.json').read_text())
before_bytes={name:hashlib.sha256(Path(name).read_bytes()).hexdigest()==sha for name,sha in previous.items()}
p=dest/'observations.json'
data=json.loads(p.read_text())
data['cueRed']={'total':1,'passed':0,'failed':1}
data['finalNative']={k:int(test.get(k)) for k in ('total','passed','failed','skipped')}
data['nativeCartPaint']={'loose':loose,'trimmed':trim}
data['preferencePreservation']={'knownTestResultKeysRestored':changed,'exactOriginalPreferenceFiles':before_bytes}
p.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n')
readme=dest/'README.md'
s=readme.read_text()
s=s.replace('The cart,\nletters','The available strap gives the existing cart sprite a warm tint.\nNative inspection recorded the same tile with neutral color after\ntrimming. The cart, letters')
s=s.replace('With the hook restored, the focused native run passed\n137 cases and skipped the explicit saved-part contract regeneration\nhelper.','A separate native case failed before the authored cart accepted\nthe harness tint. The final focused run passed 252 cases and skipped\nthe explicit saved-part contract regeneration helper.')
readme.write_text(s)
print(data['finalNative'],data['nativeCartPaint'],data['preferencePreservation'])
