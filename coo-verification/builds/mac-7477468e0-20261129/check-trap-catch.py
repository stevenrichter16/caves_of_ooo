from pathlib import Path
import hashlib,json,subprocess,sys,time

root=Path(__file__).resolve().parent
label='stump-retry'
save=root/'private-home/Library/Application Support/com.DefaultCompany.2D-URP/Saves/50e670c30b6d48feb82756df64bd1cbc/Quick.json'
overview=root/'mac-stump-trap-overview.png'
def run(script,*args):
    subprocess.run([sys.executable,str(root/script),*args],check=True)
def keys(*args):
    run('packaged_ui.py',label,'keys',*args)
def meta():
    return json.loads(save.read_text())
def fresh(previous,tick):
    for _ in range(36):
        try:
            current=meta()
        except (OSError,ValueError):
            time.sleep(.2)
            continue
        if current['SaveTimestampUtc']!=previous['SaveTimestampUtc']:
            assert current['Turn']==tick and current['ActiveZoneID']=='Overworld.2.5.0',current
            return current
        time.sleep(.25)
    raise TimeoutError('No changed private save after F5')

assert 'Holds 1 fish' in (root/'mac-stump-overview-ocr.txt').read_text()
assert 'Dusk' in (root/'mac-stump-overview-ocr.txt').read_text()
base=meta()
keys('Escape','Escape','F5')
after_reader=fresh(base,8450)
assert after_reader['HPSummary']=='38/40',after_reader
keys('C','Right','Down','Enter','F5')
after_catch=fresh(after_reader,8460)
result={'continued':'FishActivity20261127/Due8450','privateSaveAfterReader':after_reader,
        'privateSaveAfterCatch':after_catch,'overview':'mac-stump-trap-overview.png',
        'overviewSha256':hashlib.sha256(overview.read_bytes()).hexdigest()}
run('packaged_ui.py',label,'capture','mac-stump-action-check.png')
text=subprocess.check_output(['swift',str(root/'recognize.swift'),str(root/'mac-stump-action-check.png')],text=True)
(root/'mac-stump-action-ocr.txt').write_text(text)
assert 'take 1 fish' in text.lower(),text
result['observedAction']='You lift the weir and take 1 fish.'
(root/'mac-stump-play.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps({'readerTick':after_reader['Turn'],'catchTick':after_catch['Turn'],'catchHP':after_catch['HPSummary']}),flush=True)
