from play_helpers import *

def current(name,**expected):
    r=call('current',name)
    for k,v in expected.items():
        assert r[k]==v,(name,k,r[k],v)
    print(name,{k:r[k] for k in ('zone','x','y','tick','hp','effects','mode')},flush=True)
    return r

def batch(key,count):
    subprocess.run([sys.executable,str(ROOT/'key.py'),*([key]*count)],check=True,capture_output=True,text=True)
    time.sleep((count-1)*.205+.35)
    for _ in range(14):
        if not call('key-job'):
            return
        time.sleep(.25)
    raise RuntimeError('Key sequence still pending')

def archive(label,start_receipt):
    import shutil
    result=json.loads((ROOT/f'{start_receipt}.json').read_text())['data']['result']
    source=Path(result['target'])
    destination=Path('/Users/steven/coo-verification/checkpoints/CutbankRaisedBanks20261127')/label/source.name
    destination.mkdir(parents=True,exist_ok=False)
    for path in source.glob('Quick.*'):
        shutil.copy2(path,destination/path.name)
    assert len(list(destination.iterdir()))==4
    return destination
